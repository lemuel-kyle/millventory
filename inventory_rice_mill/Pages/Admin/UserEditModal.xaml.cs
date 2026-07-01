using System.Windows;
using System.Windows.Controls;
using System.Collections.Generic;
using System;
using MySql.Data.MySqlClient;

namespace inventory_rice_mill.Pages.Admin
{
    public partial class UserEditModal : Window
    {
        public string UserName { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string MiddleName { get; set; }
        public string Address { get; set; }
        public string ContactNo { get; set; }
        public string Gender { get; set; }
        public string NewPassword { get; set; }
        public int SelectedRoleId { get; set; }
        private List<(int Id, string Name)> availableRoles = new List<(int, string)>();
        private int UserId;

        public UserEditModal()
        {
            InitializeComponent();
            this.Loaded += UserEditModal_Loaded;
        }

        public UserEditModal(int userId) : this()
        {
            this.UserId = userId;
            // Load user data from database
            using (var conn = new MySql.Data.MySqlClient.MySqlConnection(Data.ConnectionString))
            {
                conn.Open();
                string query = "SELECT UserName, FirstName, LastName, MiddleName, Address, ContactNo, Gender, role_id FROM UserList WHERE ID = @ID";
                using (var cmd = new MySql.Data.MySqlClient.MySqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@ID", userId);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            SetUserData(
                                reader["UserName"].ToString(),
                                reader["FirstName"].ToString(),
                                reader["LastName"].ToString(),
                                reader["MiddleName"].ToString(),
                                reader["Address"].ToString(),
                                reader["ContactNo"].ToString(),
                                reader["Gender"].ToString()
                            );
                            SelectedRoleId = reader["role_id"] != System.DBNull.Value ? Convert.ToInt32(reader["role_id"]) : 0;
                        }
                    }
                }
                // Load only assignable roles (Cashier/Sales and Warehouse Manager)
                // Admin role cannot be assigned when editing users
                var roles = RolePermissionManager.GetAssignableRoles();
                SetRoles(roles, SelectedRoleId);
            }
        }

        public void SetUserData(string userName, string firstName, string lastName, string middleName, string address, string contactNo, string gender)
        {
            UserName = userName;
            FirstName = firstName;
            LastName = lastName;
            MiddleName = middleName;
            Address = address;
            ContactNo = contactNo;
            Gender = gender;
        }

        public void SetRoles(List<(int Id, string Name)> roles, int selectedRoleId)
        {
            availableRoles = roles;
            RoleComboBox.Items.Clear();
            foreach (var role in roles)
            {
                var item = new ComboBoxItem { Content = role.Name, Tag = role.Id };
                RoleComboBox.Items.Add(item);
                if (role.Id == selectedRoleId)
                {
                    RoleComboBox.SelectedItem = item;
                }
            }
            SelectedRoleId = selectedRoleId;
        }

        private void UserEditModal_Loaded(object sender, RoutedEventArgs e)
        {
            UserNameBox.Text = UserName;
            FirstNameBox.Text = FirstName;
            LastNameBox.Text = LastName;
            MiddleNameBox.Text = MiddleName;
            AddressBox.Text = Address;
            ContactNoBox.Text = ContactNo;
            if (!string.IsNullOrEmpty(Gender))
            {
                foreach (var item in GenderComboBox.Items)
                {
                    if ((item as ComboBoxItem)?.Content.ToString() == Gender)
                    {
                        GenderComboBox.SelectedItem = item;
                        break;
                    }
                }
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            // Confirmation prompt
            var result = MessageBox.Show("Are you sure you want to save these changes?", "Confirm Save", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result != MessageBoxResult.Yes)
            {
                this.DialogResult = false;
                return;
            }
            FirstName = FirstNameBox.Text;
            LastName = LastNameBox.Text;
            MiddleName = MiddleNameBox.Text;
            Address = AddressBox.Text;
            ContactNo = ContactNoBox.Text;
            Gender = (GenderComboBox.SelectedItem as ComboBoxItem)?.Content.ToString();
            // Get selected role
            if (RoleComboBox.SelectedItem is ComboBoxItem selectedRole)
            {
                SelectedRoleId = (int)selectedRole.Tag;
            }
            else if (RoleComboBox.SelectedIndex >= 0)
            {
                SelectedRoleId = availableRoles[RoleComboBox.SelectedIndex].Id;
            }
            else
            {
                SelectedRoleId = 0;
            }
            string newPassword = NewPasswordBox.Password;
            string confirmPassword = ConfirmPasswordBox.Password;
            bool passwordChanged = false;
            if (!string.IsNullOrEmpty(newPassword) || !string.IsNullOrEmpty(confirmPassword))
            {
                if (newPassword != confirmPassword)
                {
                    MessageBox.Show("New password and confirm password do not match!", "Password Mismatch", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                NewPassword = newPassword;
                passwordChanged = true;
            }
            else
            {
                NewPassword = null;
            }
            try
            {
                using (var conn = new MySql.Data.MySqlClient.MySqlConnection(Data.ConnectionString))
                {
                    conn.Open();
                    string query;
                    if (NewPassword != null)
                    {
                        query = "UPDATE UserList SET FirstName=@FirstName, LastName=@LastName, MiddleName=@MiddleName, Address=@Address, ContactNo=@ContactNo, Gender=@Gender, role_id=@RoleId, Password=@Password WHERE ID=@ID";
                        passwordChanged = true;
                    }
                    else
                    {
                        query = "UPDATE UserList SET FirstName=@FirstName, LastName=@LastName, MiddleName=@MiddleName, Address=@Address, ContactNo=@ContactNo, Gender=@Gender, role_id=@RoleId WHERE ID=@ID";
                    }

                    using (var cmd = new MySql.Data.MySqlClient.MySqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@FirstName", FirstName);
                        cmd.Parameters.AddWithValue("@LastName", LastName);
                        cmd.Parameters.AddWithValue("@MiddleName", MiddleName);
                        cmd.Parameters.AddWithValue("@Address", Address);
                        cmd.Parameters.AddWithValue("@ContactNo", ContactNo);
                        cmd.Parameters.AddWithValue("@Gender", Gender);
                        cmd.Parameters.AddWithValue("@RoleId", SelectedRoleId);
                        cmd.Parameters.AddWithValue("@ID", this.UserId);

                        if (NewPassword != null)
                        {
                            cmd.Parameters.AddWithValue("@Password", BCrypt.Net.BCrypt.HashPassword(NewPassword));
                        }
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"An error occurred while updating the user: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                this.DialogResult = false;
                return;
            }
            if (passwordChanged)
                MessageBox.Show("User updated successfully. Password changed.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            else
                MessageBox.Show("User updated successfully. Password unchanged.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            this.DialogResult = true;
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
        }
    }
} 