using System;
using System.Collections.Generic;

namespace inventory_rice_mill
{
    public static class SessionManager
    {
        public static bool IsUserLoggedIn { get; set; } = false;
        public static string CurrentUserName { get; set; } = null;
        public static string CurrentUserFirstName { get; set; } = null;
        public static int? CurrentUserRoleId { get; set; } = null;
        public static string CurrentUserRoleName { get; set; } = null;
        public static HashSet<string> CurrentUserPermissions { get; set; } = new HashSet<string>();
        public static bool IsSuperAdmin { get; set; } = false;

        public static void Login(string username, int? roleId = null, string roleName = null, IEnumerable<string> permissions = null)
        {
            IsUserLoggedIn = true;
            CurrentUserName = username;
            CurrentUserRoleId = roleId;
            CurrentUserRoleName = roleName;
            CurrentUserPermissions = permissions != null ? new HashSet<string>(permissions) : new HashSet<string>();
        }

        public static void LoginSuperAdmin(string username)
        {
            IsUserLoggedIn = true;
            CurrentUserName = username;
            CurrentUserFirstName = "Super Admin";
            IsSuperAdmin = true;
            // No need to set role or permissions, HasPermission will grant all access
        }

        public static void Logout()
        {
            IsUserLoggedIn = false;
            CurrentUserName = null;
            CurrentUserRoleId = null;
            CurrentUserRoleName = null;
            CurrentUserPermissions.Clear();
            IsSuperAdmin = false;
        }

        public static bool HasPermission(string permissionName)
        {
            if (IsSuperAdmin) return true;
            return CurrentUserPermissions.Contains(permissionName);
        }
    }
} 