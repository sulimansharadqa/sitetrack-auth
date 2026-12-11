namespace SiteTrack.Core.DTOs
{
    /// <summary>Payload to add a user to a project.</summary>
    /// <param name="UserId">ID of an existing active user.</param>
    /// <param name="ProjectRole">Member's role on this project (e.g., Site Engineer, Project Manager, Civil Engineer).</param>
    public record AddProjectMemberRequestDto
    (
         int UserId,
         string ProjectRole
    );

    public record ProjectMemberResponseDto
    (
         int ProjectId,

         int UserId,

         string FullName,

         string Email,

         string? PhotoUrl,

         string ProjectRole,

         DateTime JoinedAt
    );
}
