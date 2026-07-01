using System;
using System.Collections.Generic;
using System.Linq;

namespace inventory_rice_mill
{
    /// <summary>
    /// Hardcoded role and permission system with 3 predefined roles:
    /// - Admin: Full access to everything
    /// - Cashier/Sales: View/edit price list, access POS, view sales
    /// - Warehouse Manager: Access operations (palay, rice, milling) except POS, view inventory
    /// </summary>
    public static class RolePermissionManager
    {
        // Role IDs (must match database)
        public const int ROLE_ADMIN = 1;
        public const int ROLE_CASHIER_SALES = 3;  // Updated: Database has Cashier/Sales as ID 3
        public const int ROLE_WAREHOUSE_MANAGER = 4;  // Updated: Database has Warehouse Staff as ID 4

        // Role Names (must match database)
        public const string ROLE_NAME_ADMIN = "Admin";
        public const string ROLE_NAME_CASHIER_SALES = "Cashier/Sales";
        public const string ROLE_NAME_WAREHOUSE_MANAGER = "Warehouse Manager";

        // Permission names
        public const string PERM_USER_MANAGEMENT = "user_management";
        public const string PERM_USER_EDIT = "user_edit";
        public const string PERM_USER_DELETE = "user_delete";
        public const string PERM_VIEW_INVENTORY = "inventory_view";
        public const string PERM_VIEW_PRICE_LIST = "price_list_view";
        public const string PERM_EDIT_PRICE_LIST = "price_list_edit";
        public const string PERM_DELETE_PALAY = "palay_delete";
        public const string PERM_EDIT_PALAY = "palay_edit";
        public const string PERM_DELETE_RICE = "rice_delete";
        public const string PERM_EDIT_RICE = "rice_edit";
        public const string PERM_PALAY_BUYING = "palay_buying";
        public const string PERM_RICE_BUYING = "rice_buying";
        public const string PERM_MILLING = "milling";
        public const string PERM_POS = "pos_access";
        public const string PERM_VIEW_SALES = "sales_view";
        public const string PERM_EXPORT_DATA = "export_data";
        public const string PERM_MILLING_RECOVERY_ANALYTICS = "milling_recovery_analytics";
        public const string PERM_SALES_ANALYTICS = "sales_analytics_view";

        /// <summary>
        /// Gets all permissions for a given role name
        /// </summary>
        public static List<string> GetPermissionsForRole(string roleName)
        {
            if (string.IsNullOrEmpty(roleName))
                return new List<string>();

            // Normalize role name (case-insensitive)
            roleName = roleName.Trim();

            if (roleName.Equals(ROLE_NAME_ADMIN, StringComparison.OrdinalIgnoreCase))
            {
                // Admin has ALL permissions (including all variations used in codebase)
                return new List<string>
                {
                    PERM_USER_MANAGEMENT,
                    PERM_USER_EDIT,
                    PERM_USER_DELETE,
                    PERM_VIEW_INVENTORY,
                    PERM_VIEW_PRICE_LIST,
                    PERM_EDIT_PRICE_LIST,
                    "price_view", "price_edit", "price_delete", // Variations used in MainNav
                    PERM_DELETE_PALAY,
                    PERM_EDIT_PALAY,
                    PERM_DELETE_RICE,
                    PERM_EDIT_RICE,
                    PERM_PALAY_BUYING,
                    "palay_input", // Variation used in MainNav
                    PERM_RICE_BUYING,
                    "rice_input", // Variation used in MainNav
                    PERM_MILLING,
                    "milling_input", // Variation used in MainNav
                    PERM_POS,
                    PERM_VIEW_SALES,
                    PERM_EXPORT_DATA,
                    "data_export", // Variation
                    PERM_MILLING_RECOVERY_ANALYTICS,
                    "milling_recovery_analytics_view", // Variation used in MainNav
                    PERM_SALES_ANALYTICS
                };
            }
            else if (roleName.Equals(ROLE_NAME_CASHIER_SALES, StringComparison.OrdinalIgnoreCase))
            {
                // Cashier/Sales: View/edit price list, access POS, view sales
                return new List<string>
                {
                    PERM_VIEW_PRICE_LIST,
                    PERM_EDIT_PRICE_LIST,
                    "price_view", "price_edit", // Variations used in MainNav
                    PERM_POS,
                    PERM_VIEW_SALES
                };
            }
            else if (roleName.Equals(ROLE_NAME_WAREHOUSE_MANAGER, StringComparison.OrdinalIgnoreCase) ||
                     roleName.Equals("Warehouse Manager", StringComparison.OrdinalIgnoreCase) ||
                     roleName.Equals("Warehouse Staff", StringComparison.OrdinalIgnoreCase)) // Legacy support
            {
                // Warehouse Manager/Warehouse Staff: Access operations (palay, rice, milling) except POS, view inventory
                return new List<string>
                {
                    PERM_VIEW_INVENTORY,
                    PERM_PALAY_BUYING,
                    "palay_input", // Variation used in MainNav
                    PERM_RICE_BUYING,
                    "rice_input", // Variation used in MainNav
                    PERM_MILLING,
                    "milling_input" // Variation used in MainNav
                };
            }

            return new List<string>();
        }

        /// <summary>
        /// Gets all permissions for a given role ID
        /// </summary>
        public static List<string> GetPermissionsForRoleId(int roleId)
        {
            switch (roleId)
            {
                case ROLE_ADMIN:
                    return GetPermissionsForRole(ROLE_NAME_ADMIN);
                case ROLE_CASHIER_SALES:
                    return GetPermissionsForRole(ROLE_NAME_CASHIER_SALES);
                case ROLE_WAREHOUSE_MANAGER:  // This is ID 4 (Warehouse Staff)
                    return GetPermissionsForRole(ROLE_NAME_WAREHOUSE_MANAGER);
                default:
                    return new List<string>();
            }
        }

        /// <summary>
        /// Gets the list of roles that can be assigned when creating new users
        /// Only Cashier/Sales and Warehouse Manager can be assigned (not Admin)
        /// </summary>
        public static List<(int Id, string Name)> GetAssignableRoles()
        {
            return new List<(int Id, string Name)>
            {
                (ROLE_CASHIER_SALES, ROLE_NAME_CASHIER_SALES),
                (ROLE_WAREHOUSE_MANAGER, ROLE_NAME_WAREHOUSE_MANAGER)
            };
        }

        /// <summary>
        /// Checks if a role name is Admin
        /// </summary>
        public static bool IsAdminRole(string roleName)
        {
            return !string.IsNullOrEmpty(roleName) && 
                   roleName.Trim().Equals(ROLE_NAME_ADMIN, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Checks if a role ID is Admin
        /// </summary>
        public static bool IsAdminRole(int roleId)
        {
            return roleId == ROLE_ADMIN;
        }
    }
}

