using System.Security.Claims;

namespace Web_Final_Project_sem_5.Models.ViewModels
{
    public class AdminUserListItemViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public bool IsLockedOut { get; set; }
        public IList<string> Roles { get; set; } = new List<string>();
        public int ClaimCount { get; set; }
    }

    public class AdminUserDetailsViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public bool EmailConfirmed { get; set; }
        public bool IsLockedOut { get; set; }
        public IList<string> AssignedRoles { get; set; } = new List<string>();
        public IList<string> AllRoles { get; set; } = new List<string>();
        public IList<Claim> Claims { get; set; } = new List<Claim>();
        public int FarmCount { get; set; }
        public int CropCount { get; set; }
    }

    public class AdminRoleItemViewModel
    {
        public string RoleId { get; set; } = string.Empty;
        public string RoleName { get; set; } = string.Empty;
        public int UserCount { get; set; }
    }

    public class AdminRolesPageViewModel
    {
        public IList<AdminRoleItemViewModel> Roles { get; set; } = new List<AdminRoleItemViewModel>();
        public IList<AdminUserListItemViewModel> Users { get; set; } = new List<AdminUserListItemViewModel>();
    }
}
