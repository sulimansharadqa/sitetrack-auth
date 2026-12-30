using FluentValidation;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Entities;
using SiteTrack.Core.Exceptions;
using SiteTrack.Core.Mappings;
using SiteTrack.Core.Repository;
using SiteTrack.Core.Service;
using System.Net;
using TaskStatus = SiteTrack.Core.Enums.TaskStatus;

namespace SiteTrack.Infra.Service
{
    public class TaskService(
        ITaskRepository taskRepository,
        IProjectRepository projectRepository,
        IProjectService projectService,
        IUserRepository userRepository,
        INotificationService notificationService,
        IEmailService emailService,
        IValidator<CreateTaskDto> createValidator,
        IValidator<UpdateTaskDto> updateValidator,
        IAuditService auditService) : ITaskService
    {
        public async Task<List<TaskResponseDto>> GetByProjectAsync(
            int projectId,
            TaskFilterDto filters,
            int currentUserId,
            string currentUserRole)
        {
            // Verify project exists & caller has access (403 for non-members)
            await projectService.EnsureMemberOrAdminAsync(projectId, currentUserId, currentUserRole);

            var tasks = await taskRepository.GetByProjectAsync(projectId, filters);
            return tasks.Select(t => t.ToResponseDto()).ToList();
        }

        public async Task<List<TaskResponseDto>> GetMyTasksAsync(int currentUserId)
        {
            var tasks = await taskRepository.GetMyTasksAsync(currentUserId);
            return tasks.Select(t => t.ToResponseDto()).ToList();
        }

        public async Task<TaskResponseDto> GetByIdAsync(
            int id,
            int currentUserId,
            string currentUserRole)
        {
            var task = await taskRepository.GetByIdAsync(id)
                ?? throw new NotFoundException($"Task with ID {id} was not found.");

            await projectService.EnsureMemberOrAdminAsync(task.ProjectId, currentUserId, currentUserRole);

            return task.ToResponseDto();
        }

        public async Task<TaskResponseDto> CreateAsync(
            int projectId,
            CreateTaskDto dto,
            int currentUserId,
            string currentUserRole)
        {
            await createValidator.ValidateAndThrowAsync(dto);

            var project = await projectRepository.GetByIdAsync(projectId)
                ?? throw new NotFoundException($"Project with ID {projectId} was not found.");

            // Verify project is not Completed (Read-Only Rule)
            await projectService.EnsureProjectNotCompletedAsync(projectId);

            // Only the Project Manager of the project or an Admin can create tasks
            var isAdmin = string.Equals(currentUserRole, "Admin", StringComparison.OrdinalIgnoreCase);

            if (!isAdmin && project.ManagerId != currentUserId)
                throw new ForbiddenException("Only the project manager or an Admin can create tasks for this project.");

            // Verify AssigneeId is an active member of ProjectId
            var isAssigneeMember = await projectRepository.IsUserMemberOrManagerAsync(projectId, dto.AssigneeId);

            if (!isAssigneeMember)
                throw new BadRequestException("The assignee must be an assigned member of this project.");

            var assignee = await userRepository.GetByIdAsync(dto.AssigneeId);
            if (assignee is null || !assignee.IsActive)
                throw new BadRequestException("The assigned user account is not active.");

            // Initial status is ToDo (handled in TaskMapping)
            var task = dto.ToEntity(projectId);
            var createdTask = await taskRepository.CreateAsync(task);

            // Trigger Notification Hook
            await NotifyAssigneeOnTaskCreatedAsync(createdTask, assignee, project);

            return createdTask.ToResponseDto();
        }

        public async Task UpdateAsync(
            int id,
            UpdateTaskDto dto,
            int currentUserId,
            string currentUserRole)
        {
            await updateValidator.ValidateAndThrowAsync(dto);

            var task = await taskRepository.GetByIdAsync(id)
                ?? throw new NotFoundException($"Task with ID {id} was not found.");

            // Verify project is not Completed
            await projectService.EnsureProjectNotCompletedAsync(task.ProjectId);

            var isAdmin = string.Equals(currentUserRole, "Admin", StringComparison.OrdinalIgnoreCase);

            if (!isAdmin && task.Project?.ManagerId != currentUserId)
                throw new ForbiddenException("Only the project manager or an Admin can edit task details.");

            if (task.Status == TaskStatus.Done)
                throw new BadRequestException("Done tasks cannot be edited.");

            // If assignee changed, verify new assignee is an active member of the project
            var assigneeChanged = task.AssigneeId != dto.AssigneeId;
            User? newAssignee = null;

            if (assigneeChanged)
            {
                var isAssigneeMember = await projectRepository.IsUserMemberOrManagerAsync(task.ProjectId, dto.AssigneeId);
                if (!isAssigneeMember)
                {
                    throw new BadRequestException("The new assignee must be an assigned member of this project.");
                }

                newAssignee = await userRepository.GetByIdAsync(dto.AssigneeId);
                if (newAssignee is null || !newAssignee.IsActive)
                {
                    throw new BadRequestException("The assigned user account is not active.");
                }
            }

            task.UpdateFromDto(dto);
            await taskRepository.UpdateAsync(task);

            if (assigneeChanged && newAssignee is not null && task.Project is not null)
            {
                await NotifyAssigneeOnTaskCreatedAsync(task, newAssignee, task.Project);
            }
        }

        // Enforce Task Lifecycle Transitions
        public async Task TransitionAsync(
            int id,
            TaskTransitionRequestDto transition,
            int currentUserId,
            string currentUserRole)
        {
            if (string.IsNullOrWhiteSpace(transition.Action))
                throw new BadRequestException("Transition action is required.");

            var task = await taskRepository.GetByIdAsync(id)
                ?? throw new NotFoundException($"Task with ID {id} was not found.");

            await projectService.EnsureMemberOrAdminAsync(task.ProjectId, currentUserId, currentUserRole);

            // Verify project is not Completed
            await projectService.EnsureProjectNotCompletedAsync(task.ProjectId);

            // Done is final — cannot transition out of Done
            if (task.Status == TaskStatus.Done)
                throw new BadRequestException("Task is already Done and cannot be transitioned to any other status.");

            var isAdmin = string.Equals(currentUserRole, "Admin", StringComparison.OrdinalIgnoreCase);
            var isManager = isAdmin || task.Project?.ManagerId == currentUserId;
            var isAssignee = task.AssigneeId == currentUserId;
            var action = transition.Action.Trim().ToLowerInvariant();

            switch (action)
            {
                // Start: ToDo -> InProgress (Allowed: Assignee only)
                case "start":
                    if (task.Status != TaskStatus.ToDo)
                        throw new BadRequestException($"Cannot start task. Current status is '{task.Status}', but must be 'ToDo'.");
                    if (!isAssignee)
                        throw new ForbiddenException("Only the assigned engineer can start this task.");
                    task.Status = TaskStatus.InProgress;
                    break;

                // SendForReview: InProgress -> InReview (Allowed: Assignee only)
                case "sendforreview":
                case "submitforreview":
                case "review":
                    if (task.Status != TaskStatus.InProgress)
                        throw new BadRequestException($"Cannot submit task for review. Current status is '{task.Status}', but must be 'InProgress'.");
                    if (!isAssignee)
                        throw new ForbiddenException("Only the assigned engineer can submit this task for review.");
                    task.Status = TaskStatus.InReview;
                    await NotifyManagerOnReviewSubmittedAsync(task);
                    break;

                // Approve: InReview -> Done (Allowed: Project Manager or Admin)
                case "approve":
                    if (task.Status != TaskStatus.InReview)
                        throw new BadRequestException($"Cannot approve task. Current status is '{task.Status}', but must be 'InReview'.");
                    if (!isManager)
                        throw new ForbiddenException("Only the project manager or an Admin can approve this task.");

                    task.Status = TaskStatus.Done;
                    task.CompletedAt = DateTime.UtcNow;

                    await NotifyAssigneeOnTaskApprovedAsync(task);
                    break;

                // Return: InReview -> InProgress (Allowed: Project Manager or Admin)
                case "return":
                    if (task.Status != TaskStatus.InReview)
                        throw new BadRequestException($"Cannot return task. Current status is '{task.Status}', but must be 'InReview'.");
                    if (!isManager)
                        throw new ForbiddenException("Only the project manager or an Admin can return this task.");
                    if (string.IsNullOrWhiteSpace(transition.Reason))
                        throw new BadRequestException("A reason is required when returning a task.");
                    if (transition.Reason.Trim().Length > 1000)
                        throw new BadRequestException("The reason cannot exceed 1000 characters.");

                    task.Status = TaskStatus.InProgress;
                    task.ReturnReason = transition.Reason.Trim();

                    await NotifyAssigneeOnTaskReturnedAsync(task, transition.Reason);
                    break;

                // Block: ToDo or InProgress -> Blocked
                case "block":
                    if (task.Status != TaskStatus.ToDo && task.Status != TaskStatus.InProgress)
                        throw new BadRequestException($"Cannot block task. Current status is '{task.Status}', but must be 'ToDo' or 'InProgress'.");
                    if (!isAssignee && !isManager)
                        throw new ForbiddenException("Only the assignee, project manager, or an Admin can block this task.");
                    if (string.IsNullOrWhiteSpace(transition.Reason))
                        throw new BadRequestException("A reason is required when blocking a task.");
                    if (transition.Reason.Trim().Length > 1000)
                        throw new BadRequestException("The reason cannot exceed 1000 characters.");

                    task.Status = TaskStatus.Blocked;
                    task.ReturnReason = transition.Reason.Trim();

                    await NotifyManagerOnTaskBlockedAsync(task, transition.Reason);
                    break;

                // Unblock: Blocked -> InProgress
                case "unblock":
                    if (task.Status != TaskStatus.Blocked)
                        throw new BadRequestException($"Cannot unblock task. Current status is '{task.Status}', but must be 'Blocked'.");
                    if (!isManager)
                        throw new ForbiddenException("Only the project manager or an Admin can unblock this task.");

                    task.Status = TaskStatus.InProgress;
                    task.ReturnReason = null;

                    await NotifyAssigneeOnTaskUnblockedAsync(task);
                    break;

                default:
                    throw new BadRequestException($"Invalid transition action '{transition.Action}'. Allowed actions: Start, SendForReview, Approve, Return, Block, Unblock.");
            }

            await taskRepository.UpdateAsync(task);

            // Record audit events only after a successful database update.
            if (action == "approve")
            {
                await auditService.LogAsync(
                    currentUserId,
                    "Task Approved",
                    "Task",
                    id,
                    $"Task '{task.Title}' was approved and moved to Done.");
            }
            else if (action == "return")
            {
                await auditService.LogAsync(
                    currentUserId,
                    "Task Returned",
                    "Task",
                    id,
                    $"Task '{task.Title}' was returned to InProgress. Reason: {task.ReturnReason}");
            }
        }

        public async Task DeleteAsync(
            int id,
            int currentUserId,
            string currentUserRole)
        {
            var task = await taskRepository.GetByIdAsync(id)
                ?? throw new NotFoundException($"Task with ID {id} was not found.");

            await projectService.EnsureProjectNotCompletedAsync(task.ProjectId);

            var isAdmin = string.Equals(currentUserRole, "Admin", StringComparison.OrdinalIgnoreCase);

            if (!isAdmin && task.Project?.ManagerId != currentUserId)
                throw new ForbiddenException("Only the project manager or an Admin can delete this task.");

            if (task.Status == TaskStatus.Done)
                throw new BadRequestException("Done tasks cannot be deleted.");

            await taskRepository.DeleteAsync(id);

            await auditService.LogAsync(
                currentUserId,
                "Task Deleted",
                "Task",
                id,
                $"Task '{task.Title}' was deleted from project '{task.Project?.Name}'.");
        }

        // Notification Hooks
        private async Task NotifyAssigneeOnTaskCreatedAsync(ProjectTask task, User assignee, Project project)
        {
            await notificationService.CreateAsync(
                assignee.Id,
                "New Task Assigned",
                $"You have been assigned to '{task.Title}' in project '{project.Name}'.",
                $"/tasks/{task.Id}");

            await emailService.SendEmailAsync(
                assignee.Email,
                "SiteTrack: New Task Assigned",
                $"<p>You have been assigned to task <strong>{WebUtility.HtmlEncode(task.Title)}</strong> in project <strong>{WebUtility.HtmlEncode(project.Name)}</strong>.</p>");

        }

        private async Task NotifyManagerOnReviewSubmittedAsync(ProjectTask task)
        {
            if (task.Project is { ManagerId: > 0 } project)
            {
                await notificationService.CreateAsync(
                    project.ManagerId,
                    "Task Ready for Review",
                    $"Task '{task.Title}' has been submitted for review.",
                    $"/tasks/{task.Id}");

                var manager = project.Manager ?? await userRepository.GetByIdAsync(project.ManagerId);
                if (!string.IsNullOrWhiteSpace(manager?.Email))
                {
                    await emailService.SendEmailAsync(
                        manager.Email,
                        "SiteTrack: Task Ready for Review",
                        $"<p>Task <strong>{WebUtility.HtmlEncode(task.Title)}</strong> has been submitted for review.</p>");

                }
            }
        }

        private static Task NotifyAssigneeOnTaskApprovedAsync(ProjectTask task)
        {
            // Brief Table 5.1: Approve side effects are CompletedAt & project progress only.
            return Task.CompletedTask;
        }

        private async Task NotifyAssigneeOnTaskReturnedAsync(ProjectTask task, string reason)
        {
            await notificationService.CreateAsync(
                task.AssigneeId,
                "Task Returned",
                $"Task '{task.Title}' was returned: {reason.Trim()}",
                $"/tasks/{task.Id}");

            var assignee = task.Assignee ?? await userRepository.GetByIdAsync(task.AssigneeId);
            if (!string.IsNullOrWhiteSpace(assignee?.Email))
            {
                await emailService.SendEmailAsync(
                    assignee.Email,
                    "SiteTrack: Task Returned",
                    $"<p>Task <strong>{WebUtility.HtmlEncode(task.Title)}</strong> was returned.</p><p>Reason: {WebUtility.HtmlEncode(reason.Trim())}</p>");

            }
        }

        private async Task NotifyManagerOnTaskBlockedAsync(ProjectTask task, string reason)
        {
            if (task.Project is { ManagerId: > 0 } project)
            {
                var trimmedReason = reason.Trim();

                await notificationService.CreateAsync(
                    project.ManagerId,
                    "Task Blocked",
                    $"Task '{task.Title}' was blocked: {trimmedReason}",
                    $"/tasks/{task.Id}");

                var manager = project.Manager ?? await userRepository.GetByIdAsync(project.ManagerId);
                if (!string.IsNullOrWhiteSpace(manager?.Email))
                {
                    await emailService.SendEmailAsync(
                        manager.Email,
                        "SiteTrack: Task Blocked",
                        $"<p>Task <strong>{WebUtility.HtmlEncode(task.Title)}</strong> was blocked.</p>" +
                        $"<p>Reason: {WebUtility.HtmlEncode(trimmedReason)}</p>");
                }
            }
        }

        private static Task NotifyAssigneeOnTaskUnblockedAsync(ProjectTask task)
        {
            // Brief Table 5.1: Unblock has no required notification side effects.
            return Task.CompletedTask;
        }
    }
}
