using inventory_rice_mill;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace Millventory.Pages.LoginPage
{
    public partial class AdminPage : Page
    {
        public AdminPage()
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

            // Hash the entered password using SHA-256
            string hashedPassword = HashPassword(password);

            try
            {
                using (MySqlConnection connection = new MySqlConnection(Data.ConnectionString))
                {
                    connection.Open();

                    // 1. Try admin table (superadmin)
                    string adminQuery = "SELECT Password FROM Admin WHERE UserName = @UserName";
                    using (MySqlCommand adminCmd = new MySqlCommand(adminQuery, connection))
                    {
                        adminCmd.Parameters.AddWithValue("@UserName", userName);
                        object adminResult = adminCmd.ExecuteScalar();
                        if (adminResult != null)
                        {
                            string dbPassword = adminResult.ToString();
                            if (string.Equals(hashedPassword, dbPassword, StringComparison.Ordinal))
                            {
                                MessageBox.Show("Superadmin login successful!");
                                SessionManager.LoginSuperAdmin(userName);
                                UserLogger.Log("Login (Superadmin)");
                                NavigationService.Navigate(new Admin.AdminMain());
                                return;
                            }
                        }
                    }

                    // 2. Fallback: Try UserList (regular admin)
                    string userQuery = "SELECT Password FROM UserList WHERE UserName = @UserName";
                    using (MySqlCommand userCmd = new MySqlCommand(userQuery, connection))
                    {
                        userCmd.Parameters.AddWithValue("@UserName", userName);
                        object userResult = userCmd.ExecuteScalar();
                        if (userResult != null)
                        {
                            string dbPasswordHash = userResult.ToString();
                            if (BCrypt.Net.BCrypt.Verify(password, dbPasswordHash))
                            {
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
                                // Fetch role_id
                                int? roleId = null;
                                string roleQuery = "SELECT role_id FROM UserList WHERE UserName = @UserName";
                                using (MySqlCommand roleCmd = new MySqlCommand(roleQuery, connection))
                                {
                                    roleCmd.Parameters.AddWithValue("@UserName", userName);
                                    object roleIdResult = roleCmd.ExecuteScalar();
                                    if (roleIdResult != null && roleIdResult != DBNull.Value)
                                        roleId = Convert.ToInt32(roleIdResult);
                                }
                                // Only allow access if role_id == 1 (admin) or role name is Admin
                                if (RolePermissionManager.IsAdminRole(roleId ?? 0))
                                {
                                    // Get permissions from hardcoded system (developer-side)
                                    var permissions = RolePermissionManager.GetPermissionsForRoleId(roleId ?? 0);
                                    SessionManager.Login(userName, roleId, RolePermissionManager.ROLE_NAME_ADMIN, permissions);
                                    SessionManager.CurrentUserFirstName = firstName;
                                    // Removed debug MessageBox showing permissions
                                    MessageBox.Show($"Welcome, {firstName ?? userName}!");
                                    UserLogger.Log("Login (Admin)");
                                    NavigationService.Navigate(new Admin.AdminMain());
                                }
                                else
                                {
                                    MessageBox.Show("You do not have admin privileges.");
                                }
                                return;
                            }
                        }
                    }
                    MessageBox.Show("Invalid username or password.");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error: {ex.Message}");
            }
        }

        // Helper method to hash a password using SHA-256
        private static string HashPassword(string password)
        {
            using (var sha256 = System.Security.Cryptography.SHA256.Create())
            {
                byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                StringBuilder builder = new StringBuilder();
                foreach (byte b in bytes)
                    builder.Append(b.ToString("x2"));
                return builder.ToString();
            }
        }

        private void ButtonClose(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new WelcomePage());
        }
    }
}
