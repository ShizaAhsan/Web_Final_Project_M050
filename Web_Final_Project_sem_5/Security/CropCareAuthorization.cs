using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Web_Final_Project_sem_5.Models;

namespace Web_Final_Project_sem_5.Security
{
    public static class CropCareClaims
    {
        public const string AccountStatus = "AccountStatus";
        public const string AccessLevel = "AccessLevel";
        public const string Permission = "Permission";
        public const string FullName = "FullName";

        public static class Permissions
        {
            public const string ManageUsers = "CanManageUsers";
            public const string ManageRoles = "CanManageRoles";
            public const string ManageCropCatalog = "CanManageCropCatalog";
            public const string ManageFarms = "CanManageFarms";
            public const string ManageFinances = "CanManageFinances";
        }
    }

    public static class CropCarePolicies
    {
        public const string AdminOnly = "AdminOnlyPolicy";
        public const string ManageUsers = "ManageUsersPolicy";
        public const string ManageRoles = "ManageRolesPolicy";
        public const string ManageCropCatalog = "ManageCropCatalogPolicy";
        public const string ActiveFarmer = "ActiveFarmerPolicy";
        public const string FinanceAccess = "FinanceAccessPolicy";
    }

    public static class IdentityClaimHelper
    {
        public static async Task EnsureDefaultClaimsAsync(
            UserManager<ApplicationUser> userManager,
            ApplicationUser user,
            IList<string> roles)
        {
            var existingClaims = await userManager.GetClaimsAsync(user);
            var desiredClaims = new List<Claim>();

            bool isLocked = await userManager.IsLockedOutAsync(user);
            if (!existingClaims.Any(c => c.Type == CropCareClaims.AccountStatus))
            {
                desiredClaims.Add(new Claim(CropCareClaims.AccountStatus, isLocked ? "Disabled" : "Active"));
            }

            if (!string.IsNullOrWhiteSpace(user.FullName) && !existingClaims.Any(c => c.Type == CropCareClaims.FullName))
            {
                desiredClaims.Add(new Claim(CropCareClaims.FullName, user.FullName));
            }

            if (roles.Contains("Admin"))
            {
                if (!existingClaims.Any(c => c.Type == CropCareClaims.AccessLevel))
                {
                    desiredClaims.Add(new Claim(CropCareClaims.AccessLevel, "Administrator"));
                }

                AddIfMissing(existingClaims, desiredClaims, CropCareClaims.Permission, CropCareClaims.Permissions.ManageUsers);
                AddIfMissing(existingClaims, desiredClaims, CropCareClaims.Permission, CropCareClaims.Permissions.ManageRoles);
                AddIfMissing(existingClaims, desiredClaims, CropCareClaims.Permission, CropCareClaims.Permissions.ManageCropCatalog);
            }

            if (roles.Contains("Farmer"))
            {
                if (!existingClaims.Any(c => c.Type == CropCareClaims.AccessLevel))
                {
                    desiredClaims.Add(new Claim(CropCareClaims.AccessLevel, "StandardFarmer"));
                }

                AddIfMissing(existingClaims, desiredClaims, CropCareClaims.Permission, CropCareClaims.Permissions.ManageFarms);
                AddIfMissing(existingClaims, desiredClaims, CropCareClaims.Permission, CropCareClaims.Permissions.ManageFinances);
            }

            if (desiredClaims.Count > 0)
            {
                await userManager.AddClaimsAsync(user, desiredClaims);
            }
        }

        private static void AddIfMissing(IList<Claim> existing, List<Claim> toAdd, string type, string value)
        {
            if (!existing.Any(c => c.Type == type && c.Value == value))
            {
                toAdd.Add(new Claim(type, value));
            }
        }
    }
}
