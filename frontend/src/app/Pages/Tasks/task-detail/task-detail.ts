import { Component, computed, inject, input, OnInit, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { errorMessage } from '../../../Core/Services/api-error';
import { AuthService } from '../../../Core/Services/auth-service';
import { ProjectService } from '../../../Core/Services/project-service';
import { TaskService } from '../../../Core/Services/task-service';
import { ToastService } from '../../../Core/Services/toast-service';
import { ProjectDetail } from '../../../Models/project';
import { TaskAction, TaskDto } from '../../../Models/task';
import { Dialog } from '../../../Shared/Components/dialog/dialog';
import { TaskForm } from '../../../Shared/Components/task-form/task-form';
import { EnumLabelPipe } from '../../../Shared/Pipes/enum-label-pipe';
import { SiteDatePipe } from '../../../Shared/Pipes/site-date-pipe';

@Component({
  imports: [ReactiveFormsModule, RouterLink, Dialog, TaskForm, EnumLabelPipe, SiteDatePipe],
  selector: 'app-task-detail',
  styleUrl: './task-detail.css',
  templateUrl: './task-detail.html',
})
export class TaskDetail implements OnInit {
  private taskService = inject(TaskService);
  private projectService = inject(ProjectService);
  private toast = inject(ToastService);
  private router = inject(Router);
  private auth = inject(AuthService);

  readonly taskId = input.required<string>();

  task = signal<TaskDto | null>(null);
  project = signal<ProjectDetail | null>(null);
  error = signal('');
  busy = signal(false);
  editOpen = signal(false);
  // Return and Block need a reason first.
  reasonFor = signal<TaskAction | null>(null);
  reason = new FormGroup({
    text: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(1000)] }),
  });

  private isBoss = computed(() => this.auth.isAdmin() || this.project()?.managerId === this.auth.userId());
  private isAssignee = computed(() => this.task()?.assigneeId === this.auth.userId());
  isReadOnly = computed(() => this.project()?.status === 'Completed');
  canEdit = computed(() => this.isBoss() && !this.isReadOnly() && this.task()?.status !== 'Done');

  // Same rules as the API (brief, table 5.1).
  actions = computed<TaskAction[]>(() => {
    const status = this.task()?.status;
    if (!status || this.isReadOnly()) return [];
    const list: TaskAction[] = [];
    if (status === 'ToDo' && this.isAssignee()) list.push('Start');
    if (status === 'InProgress' && this.isAssignee()) list.push('SendForReview');
    if (status === 'InReview' && this.isBoss()) list.push('Approve', 'Return');
    if ((status === 'ToDo' || status === 'InProgress') && (this.isAssignee() || this.isBoss())) list.push('Block');
    if (status === 'Blocked' && this.isBoss()) list.push('Unblock');
    return list;
  });

  ngOnInit(): void {
    this.load();
  }

  load() {
    this.taskService.getById(Number(this.taskId())).subscribe({
      next: (task) => {
        this.task.set(task);
        this.projectService.getById(task.projectId).subscribe((project) => this.project.set(project));
      },
      error: (error) => this.error.set(errorMessage(error, 'Could not load the task.')),
    });
  }

  run(action: TaskAction) {
    if (action === 'Return' || action === 'Block') {
      this.reason.reset();
      this.reasonFor.set(action);
      return;
    }
    this.send(action, null);
  }

  sendReason() {
    if (this.reason.invalid || !this.reason.controls.text.value.trim()) {
      this.reason.markAllAsTouched();
      return;
    }
    this.send(this.reasonFor()!, this.reason.controls.text.value.trim());
  }

  private send(action: TaskAction, reason: string | null) {
    this.busy.set(true);
    this.taskService
      .transition(Number(this.taskId()), action, reason)
      .pipe(finalize(() => this.busy.set(false)))
      .subscribe({
        next: () => {
          this.reasonFor.set(null);
          this.toast.success('Task updated.');
          this.load();
        },
        error: (error) => this.toast.error(errorMessage(error)),
      });
  }

  onSaved() {
    this.editOpen.set(false);
    this.load();
  }

  remove() {
    if (!confirm('Delete this task?')) return;
    this.taskService.delete(Number(this.taskId())).subscribe({
      next: () => this.router.navigate(['/projects', this.task()!.projectId, 'tasks']),
      error: (error) => this.toast.error(errorMessage(error)),
    });
  }
}