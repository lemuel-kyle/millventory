using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using inventory_rice_mill.Pages.Admin;
using Millventory.Pages.Admin;

namespace inventory_rice_mill.Pages.Admin
{
    public partial class UserRoleManagementPage : Page
    {
        public ObservableCollection<UserViewModel> Users { get; set; }
        public ObservableCollection<Role> Roles { get; set; }
        public List<PermissionViewModel> AllPermissions { get; set; }

        public UserRoleManagementPage()
        {
            InitializeComponent();
            this.DataContext = this;
            LoadUsers();
            LoadRolesAndPermissions();
        }

        private void LoadUsers()
        {
            Users = new ObservableCollection<UserViewModel>();
            using (var conn = new MySqlConnection(Data.ConnectionString))
            {
                conn.Open();
                // Exclude admin users (role_id = 1) from the list for security - admin users can only be managed in database
                string query = "SELECT u.ID, u.UserName, u.FirstName, u.LastName, u.MiddleName, u.Address, u.ContactNo, u.Gender, r.Name as RoleName FROM UserList u LEFT JOIN roles r ON u.role_id = r.ID WHERE u.role_id != 1 OR u.role_id IS NULL ORDER BY u.LastName, u.FirstName";
                using (var cmd = new MySqlCommand(query, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        string roleName = reader.GetString("RoleName");
                        // Map "Warehouse Staff" to "Warehouse Manager" for display
                        if (roleName.Equals("Warehouse Staff", StringComparison.OrdinalIgnoreCase))
                        {
                            roleName = "Warehouse Manager";
                        }
                        
                        Users.Add(new UserViewModel
                        {
                            Id = reader.GetInt32("ID"),
                            UserName = reader["UserName"].ToString(),
                            LastName = reader.GetString("LastName"),
                            FirstName = reader.GetString("FirstName"),
                            MiddleName = reader.GetString("MiddleName"),
                            Address = reader.GetString("Address"),
                            ContactNo = reader.GetString("ContactNo"),
                            Gender = reader.GetString("Gender"),
                            RoleName = roleName
                        });
                    }
                }
            }
            UsersDataGrid.ItemsSource = Users;
        }

        private void LoadRolesAndPermissions()
        {
            Roles = new ObservableCollection<Role>();
            AllPermissions = new List<PermissionViewModel>();

            using (var conn = new MySqlConnection(Data.ConnectionString))
            {
                conn.Open();
                // Load all roles
                string rolesQuery = "SELECT ID, Name FROM roles";
                using (var cmd = new MySqlCommand(rolesQuery, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        Roles.Add(new Role { Id = reader.GetInt32("ID"), Name = reader.GetString("Name") });
                    }
                }
                RolesComboBox.ItemsSource = Roles;

                // Load all permissions
                string permsQuery = "SELECT ID, Name, Description FROM permissions";
                using (var cmd = new MySqlCommand(permsQuery, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        AllPermissions.Add(new PermissionViewModel
                        {
                            Id = reader.GetInt32("ID"),
                            Name = reader.GetString("Name"),
                            Description = reader.GetString("Description"),
                            IsGranted = false
                        });
                    }
                }
            }
            if (Roles.Any())
            {
                RolesComboBox.SelectedIndex = 0;
            }
        }

        private void RolesComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (RolesComboBox.SelectedItem is Role selectedRole)
            {
                // Reset all permissions
                foreach (var p in AllPermissions)
                {
                    p.IsGranted = false;
                }

                // Load permissions for the selected role
                using (var conn = new MySqlConnection(Data.ConnectionString))
                {
                    conn.Open();
                    string query = "SELECT permission_id FROM role_permissions WHERE role_id = @RoleID";
                    using (var cmd = new MySqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@RoleID", selectedRole.Id);
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                int permId = reader.GetInt32("permission_id");
                                var perm = AllPermissions.FirstOrDefault(p => p.Id == permId);
                                if (perm != null)
                                {
                                    perm.IsGranted = true;
                                }
                            }
                        }
                    }
                }

                // Group permissions by category for display
                var groupedPermissions = AllPermissions
                    .GroupBy(p => GetCategoryFromPermissionName(p.Name))
                    .Select(g => new PermissionCategoryViewModel
                    {
                        Category = g.Key,
                        Permissions = new ObservableCollection<PermissionViewModel>(g.ToList())
                    })
                    .OrderBy(g => g.Category)
                    .ToList();

                PermissionsItemsControl.ItemsSource = groupedPermissions;
            }
        }

        private void SaveRolePermissions_Click(object sender, RoutedEventArgs e)
        {
            if (RolesComboBox.SelectedItem is Role selectedRole)
            {
                var grantedPermissionIds = new List<int>();
                var grantedPermissionNames = new List<string>();
                foreach (var category in PermissionsItemsControl.ItemsSource as IEnumerable<PermissionCategoryViewModel>)
                {
                    foreach (var permission in category.Permissions)
                    {
                        if (permission.IsGranted)
                        {
                            grantedPermissionIds.Add(permission.Id);
                            grantedPermissionNames.Add(permission.Name);
                        }
                    }
                }

                using (var conn = new MySqlConnection(Data.ConnectionString))
                {
                    conn.Open();
                    var transaction = conn.BeginTransaction();
                    try
                    {
                        // Delete old permissions for this role
                        string deleteQuery = "DELETE FROM role_permissions WHERE role_id = @RoleID";
                        using (var cmd = new MySqlCommand(deleteQuery, conn, transaction))
                        {
                            cmd.Parameters.AddWithValue("@RoleID", selectedRole.Id);
                            cmd.ExecuteNonQuery();
                        }

                        // Insert new permissions
                        if (grantedPermissionIds.Any())
                        {
                            string insertQuery = "INSERT INTO role_permissions (role_id, permission_id) VALUES (@RoleID, @PermissionID)";
                            foreach (int permId in grantedPermissionIds)
                            {
                                using (var cmd = new MySqlCommand(insertQuery, conn, transaction))
                                {
                                    cmd.Parameters.AddWithValue("@RoleID", selectedRole.Id);
                                    cmd.Parameters.AddWithValue("@PermissionID", permId);
                                    cmd.ExecuteNonQuery();
                                }
                            }
                        }
                        transaction.Commit();
                        // Log the permission change
                        string user = SessionManager.CurrentUserName ?? "Unknown";
                        string logMsg = $"User '{user}' updated permissions for role '{selectedRole.Name}': [{string.Join(", ", grantedPermissionNames)}]";
                        UserLogger.Log("Role Permissions Updated", logMsg);
                        MessageBox.Show($"Permissions for '{selectedRole.Name}' saved successfully.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        MessageBox.Show($"An error occurred: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
        }

        private void EditUser_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.DataContext is UserViewModel user)
            {
                var editModal = new UserEditModal(user.Id);
                editModal.Owner = Application.Current.MainWindow;
                if (editModal.ShowDialog() == true)
                {
                    LoadUsers(); // Refresh the user list on this page

                    // Also refresh the user list on the AdminMain page
                    var adminMain = NavigationService.Content as AdminMain;
                    if (adminMain != null)
                    {
                        adminMain.LoadUserData();
                    }
                }
            }
        }

        private void DeleteUser_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.DataContext is UserViewModel user)
            {
                if (MessageBox.Show($"Are you sure you want to delete user '{user.FirstName} {user.LastName}'?", "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
                {
                    using (var conn = new MySqlConnection(Data.ConnectionString))
                    {
                        conn.Open();
                        string query = "DELETE FROM UserList WHERE ID = @ID";
                        using (var cmd = new MySqlCommand(query, conn))
                        {
                            cmd.Parameters.AddWithValue("@ID", user.Id);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    LoadUsers(); // Refresh the user list
                }
            }
        }
        
        private string GetCategoryFromPermissionName(string name)
        {
            // Operations: palay_input, rice_input, milling_input, pos_access
            if (name == "palay_input" || name == "rice_input" || name == "milling_input" || name == "pos_access")
                return "Operations";

            // Management: inventory_view, price_view, price_edit, palay_edit, palay_delete, rice_edit, rice_delete
            if (name == "inventory_view" || name == "price_view" || name == "price_edit" ||
                name == "palay_edit" || name == "palay_delete" || name == "rice_edit" || name == "rice_delete")
                return "Management";

            // Analytics & Reports: milling_recovery_analytics_view, sales_analytics_view, sales_view, data_export
            if (name == "milling_recovery_analytics_view" || name == "sales_analytics_view" ||
                name == "sales_view" || name == "data_export")
                return "Analytics & Reports";

            // User Administration: user_management, user_edit, user_delete
            if (name == "user_management" || name == "user_edit" || name == "user_delete")
                return "User Administration";

            // Default fallback
            return "Other";
        }

        private void GoBackButton_Click(object sender, RoutedEventArgs e)
        {
            if (NavigationService.CanGoBack)
                NavigationService.GoBack();
            else
                NavigationService.Navigate(new AdminMain());
        }
    }

    public class UserViewModel
    {
        public int Id { get; set; }
        public string UserName { get; set; }
        public string LastName { get; set; }
        public string FirstName { get; set; }
        public string MiddleName { get; set; }
        public string Address { get; set; }
        public string ContactNo { get; set; }
        public string Gender { get; set; }
        public string RoleName { get; set; }
    }

    public class Role
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }

    public class PermissionViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public bool IsGranted { get; set; }
    }

    public class PermissionCategoryViewModel
    {
        public string Category { get; set; }
        public ObservableCollection<PermissionViewModel> Permissions { get; set; }
    }
} 