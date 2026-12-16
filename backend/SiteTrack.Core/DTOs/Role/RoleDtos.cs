using System;
using System.Collections.Generic;
using System.Text;

namespace SiteTrack.Core.DTOs
{
    /// <summary>Admin payload to change a user's system role.</summary>
    /// <param name="RoleId">Seeded role ID: 1 = Admin, 2 = Project Manager, 3 = Site Engineer.</param>
    public record ChangeUserRoleRequestDto(int RoleId);



    /// <summary>Role option for pickers.</summary>
    /// <param name="Id">Role ID used in create-user and change-role requests.</param>
    /// <param name="Name">Role name: Admin, Project Manager or Site Engineer.</param>
    public record RoleResponseDto(int Id, string Name);


}
