namespace SiteTrack.Core.DTOs
{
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
