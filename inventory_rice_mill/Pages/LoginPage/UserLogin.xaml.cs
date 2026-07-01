using inventory_rice_mill;
using MySql.Data.MySqlClient;
using System;
using System.Windows;
using System.Windows.Controls;
using BCrypt.Net;

namespace Millventory.Pages.LoginPage
{
    public partial class UserLogin : Page
    {
        public UserLogin()
        {
            InitializeComponent();
        }

        private void ButtonSubmit(object sender, RoutedEventArgs e)
        {
            string userName = UserName.Text;
            string password = PasswordBox.Password;

            if (string.IsNullOrEmpty(userName) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Please enter both username and password.");
                return;
            }

            try
            {
                using (MySqlConnection connection = new MySqlConnection(Data.ConnectionString))
                {
                    connection.Open();

                    // Fetch the password hash for the given username
                    string query = "SELECT Password FROM UserList WHERE UserName = @UserName";

                    using (MySqlCommand command = new MySqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@UserName", userName);
                        object result = command.ExecuteScalar();
                        if (result != null)
                        {
                            string dbPasswordHash = result.ToString();
                            if (BCrypt.Net.BCrypt.Verify(password, dbPasswordHash))
                            {
                                // Regular user login successful
                                // Fetch first name
                                string firstName = null;
                                string firstNameQuery = "SELECT FirstName FROM UserList WHERE UserName = @UserName";
                                using (MySqlCommand firstNameCmd = new MySqlCommand(firstNameQuery, connection))
                                {
                                    firstNameCmd.Parameters.AddWithValue("@UserName", userName);
                                    object firstNameResult = firstNameCmd.ExecuteScalar();
                                    if (firstNameResult != null)
                                        firstName = firstNameResult.ToString();
                                }
                                // Fetch role_id and role name
                                int? roleId = null;
                                string roleName = null;
                                string roleQuery = @"SELECT r.id, r.name 
                                                     FROM userlist u 
                                                     LEFT JOIN roles r ON u.role_id = r.id 
                                                     WHERE u.UserName = @UserName";
                                using (MySqlCommand roleCmd = new MySqlCommand(roleQuery, connection))
                                {
                                    roleCmd.Parameters.AddWithValue("@UserName", userName);
                                    using (var reader = roleCmd.ExecuteReader())
                                    {
                                        if (reader.Read())
                                        {
                                            roleId = reader["id"] != DBNull.Value ? Convert.ToInt32(reader["id"]) : (int?)null;
                                            roleName = reader["name"]?.ToString();
                                        }
                                    }
                                }
                                // Get permissions from hardcoded system (developer-side)
                                var permissions = new System.Collections.Generic.List<string>();
                                if (!string.IsNullOrEmpty(roleName))
                                {
                                    permissions = RolePermissionManager.GetPermissionsForRole(roleName);
                                }
                                else if (roleId.HasValue)
                                {
                                    permissions = RolePermissionManager.GetPermissionsForRoleId(roleId.Value);
                                }
                                // Login with role and permissions
                                SessionManager.Login(userName, roleId, roleName, permissions);
                                SessionManager.CurrentUserFirstName = firstName;
                                MessageBox.Show($"Welcome, {firstName ?? userName}!");
                                UserLogger.Log("Login");
                                var mainWindow = Application.Current.MainWindow as inventory_rice_mill.MainWindow;
                                if (mainWindow != null)
                                {
                                    mainWindow.mainFrame.NavigationService.Navigate(new inventory_rice_mill.Pages.HomePage());
                                    // Refresh sidebar user profile
                                    mainWindow.SidebarContainer.LoadUserProfile();
                                }
                                return;
                            }
                        }

                        // If regular user login fails, try superadmin login
                        string adminQuery = "SELECT Password FROM admin WHERE UserName = @UserName";
                        using (MySqlCommand adminCommand = new MySqlCommand(adminQuery, connection))
                        {
                            adminCommand.Parameters.AddWithValue("@UserName", userName);
                            object adminResult = adminCommand.ExecuteScalar();
                            if (adminResult != null)
                            {
                                string dbAdminPasswordHash = adminResult.ToString();
                                string enteredPasswordHash = HashPassword(password); // You'll need to add the HashPassword method
                                if (string.Equals(enteredPasswordHash, dbAdminPasswordHash, StringComparison.OrdinalIgnoreCase))
                                {
                                    // Superadmin login successful
                                    SessionManager.LoginSuperAdmin(userName);
                                    UserLogger.Log("Login (Superadmin)");
                                    var mainWindow = Application.Current.MainWindow as inventory_rice_mill.MainWindow;
                                    if (mainWindow != null)
                                    {
                                        mainWindow.mainFrame.NavigationService.Navigate(new inventory_rice_mill.Pages.HomePage());
                                        mainWindow.SidebarContainer.LoadUserProfile();
                                    }
                                    return;
                                }
                            }
                        }

                        // If both fail
                        MessageBox.Show("Invalid username or password.");
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error: {ex.Message}");
            }
        }

        private void ButtonClose(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new WelcomePage());
        }

        // Event handler for the new close button (top right)
        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            inventory_rice_mill.MainWindow.ForceClose = true;
            Application.Current.Shutdown();
        }

        // Event handler for the new minimize button (top right)
        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        {
            Window mainWindow = Application.Current.MainWindow;
            if (mainWindow != null)
            {
                mainWindow.WindowState = WindowState.Minimized;
            }
        }

        private string HashPassword(string password)
        {
            using (var sha256 = System.Security.Cryptography.SHA256.Create())
            {
                var hashedBytes = sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(password));
                return BitConverter.ToString(hashedBytes).Replace("-", "").ToLower();
            }
        }
    }
}
