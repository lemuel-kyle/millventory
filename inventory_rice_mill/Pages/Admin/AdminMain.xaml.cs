using inventory_rice_mill;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using BCrypt.Net;
using System.Windows.Navigation;
using inventory_rice_mill.Pages.Admin;


namespace Millventory.Pages.Admin
{
    public partial class AdminMain : Page
    {
        public AdminMain()
        {
            InitializeComponent();
            Loaded += AdminMain_Loaded;
            LoadRoles();
            // Only Admin role can access admin page
            if (!RolePermissionManager.IsAdminRole(SessionManager.CurrentUserRoleName ?? ""))
            {
                MessageBox.Show("Only Admin can access this page.", "Access Denied", MessageBoxButton.OK, MessageBoxImage.Warning);
                NavigationService?.GoBack();
                return;
            }
            // Optionally, hide edit/delete buttons if lacking user_edit/user_delete
            if (this.FindName("EditButton") is Button editBtn)
                editBtn.Visibility = SessionManager.HasPermission("user_edit") ? Visibility.Visible : Visibility.Collapsed;
            if (this.FindName("DeleteButton") is Button delBtn)
                delBtn.Visibility = SessionManager.HasPermission("user_delete") ? Visibility.Visible : Visibility.Collapsed;
        }

        private void AdminMain_Loaded(object sender, RoutedEventArgs e)
        {
            LoadUserData(); // Moved from constructor
            var mainWindow = Application.Current.MainWindow as MainWindow;
            if (mainWindow != null)
            {
                mainWindow.SidebarContainer.Visibility = System.Windows.Visibility.Collapsed;
                mainWindow.SidebarColumn.Width = new System.Windows.GridLength(0);
                mainWindow.HeaderTitleText.Text = "";
            }
            // Populate GenderComboBox if empty
            if (GenderComboBox.Items.Count == 0)
            {
                GenderComboBox.Items.Add("Male");
                GenderComboBox.Items.Add("Female");
                GenderComboBox.Items.Add("Others");
            }
            
            // Set up responsive layout for date range filter
            this.SizeChanged += AdminMain_SizeChanged;
            // Initial responsive layout check
            CheckAndUpdateDateRangeLayout();
        }
        
        // Responsive layout handler for date range filter
        private void AdminMain_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            CheckAndUpdateDateRangeLayout();
        }
        
        // Check and update date range layout based on available space
        private void CheckAndUpdateDateRangeLayout()
        {
            if (DateRangeContainer != null)
            {
                // Get the actual width of the filter section
                double filterSectionWidth = this.ActualWidth;
                
                // Default to vertical layout, only switch to horizontal on very wide screens
                if (filterSectionWidth < 1800)
                {
                    // Keep vertical layout (default)
                    DateRangeContainer.Orientation = Orientation.Vertical;
                    // Ensure proper margins for vertical layout
                    if (LogsStartDate != null) LogsStartDate.Margin = new Thickness(0, 0, 0, 4);
                    if (LogsEndDate != null) LogsEndDate.Margin = new Thickness(0, 4, 0, 0);
                }
                else
                {
                    // Only switch to horizontal on very wide screens
                    DateRangeContainer.Orientation = Orientation.Horizontal;
                    // Adjust margins for horizontal layout
                    if (LogsStartDate != null) LogsStartDate.Margin = new Thickness(0, 0, 8, 0);
                    if (LogsEndDate != null) LogsEndDate.Margin = new Thickness(8, 0, 0, 0);
                }
            }
        }

        private string originalUserName = null; // Track original username for edit
        private bool editingAdminUser = false;

        // Submit button click handler for adding new user
        private void ButtonSubmit_Click(object sender, RoutedEventArgs e)
        {
            // Detach both handlers before attaching
            ButtonSubmit.Click -= ButtonSubmit_Click;
            ButtonSubmit.Click -= SaveButton_Click;

            // Clear all error messages first
            UserNameError.Text = "";
            PasswordError.Text = "";
            ConfirmPasswordError.Text = "";
            FirstNameError.Text = "";
            LastNameError.Text = "";
            ContactNoError.Text = "";
            // Add AddressError and MiddleNameError if present
            if (this.FindName("AddressError") is TextBlock addrErr) addrErr.Text = "";
            if (this.FindName("MiddleNameError") is TextBlock midErr) midErr.Text = "";
            if (this.FindName("GenderError") is TextBlock genderErr) genderErr.Text = "";
            if (this.FindName("RoleError") is TextBlock roleErr) roleErr.Text = "";

            bool hasError = false;

            // Strong input validation
            string password = PasswordBox.Password;
            string username = UserName.Text;
            string contact = ContactNo.Text;
            string firstName = FirstName.Text;
            string lastName = LastName.Text;
            string address = Address.Text;

            // Username: min 4 chars, only letters, numbers, _
            if (username.Length < 4 || !username.All(c => char.IsLetterOrDigit(c) || c == '_'))
            {
                UserNameError.Text = "At least 4 chars, letters/numbers/_ only.";
                hasError = true;
            } else {
                UserNameError.Text = "";
            }

            // Password: min 8 chars, 1 digit, 1 uppercase
            if (password.Length < 8 || !password.Any(char.IsDigit) || !password.Any(char.IsUpper))
            {
                PasswordError.Text = "Min 8 chars, 1 digit, 1 uppercase.";
                hasError = true;
            } else {
                PasswordError.Text = "";
            }

            // Confirm Password
            if (PasswordBox.Password != ConfirmPasswordBox.Password)
            {
                ConfirmPasswordError.Text = "Passwords do not match.";
                hasError = true;
            } else {
                ConfirmPasswordError.Text = "";
            }

            // Name fields: only letters, spaces, hyphens, apostrophes
            if (string.IsNullOrWhiteSpace(firstName))
            {
                FirstNameError.Text = "First name required.";
                hasError = true;
            }
            else if (!firstName.All(c => char.IsLetter(c) || c == ' ' || c == '-' || c == '\''))
            {
                FirstNameError.Text = "Letters, spaces, hyphens, apostrophes only.";
                hasError = true;
            } else {
                FirstNameError.Text = "";
            }
            if (string.IsNullOrWhiteSpace(lastName))
            {
                LastNameError.Text = "Last name required.";
                hasError = true;
            }
            else if (!lastName.All(c => char.IsLetter(c) || c == ' ' || c == '-' || c == '\''))
            {
                LastNameError.Text = "Letters, spaces, hyphens, apostrophes only.";
                hasError = true;
            } else {
                LastNameError.Text = "";
            }
            // Middle name validation (optional, but now included)
            if (this.FindName("MiddleNameError") is TextBlock middleNameError)
            {
                string middleName = MiddleName.Text;
                if (!string.IsNullOrWhiteSpace(middleName) && !middleName.All(c => char.IsLetter(c) || c == ' ' || c == '-' || c == '\''))
                {
                    middleNameError.Text = "Letters, spaces, hyphens, apostrophes only.";
                    hasError = true;
                } else {
                    middleNameError.Text = "";
                }
            }

            // Contact number: PH format (11 digits, starts with 09 or +63)
            string normalizedContact = contact.Replace(" ", "").Replace("-", "");
            if (!((normalizedContact.StartsWith("09") && normalizedContact.Length == 11 && normalizedContact.All(char.IsDigit)) ||
                   (normalizedContact.StartsWith("+63") && normalizedContact.Length == 13 && normalizedContact.Skip(1).All(char.IsDigit))))
            {
                ContactNoError.Text = "PH: 09xxxxxxxxx or +63xxxxxxxxxx.";
                hasError = true;
            } else {
                ContactNoError.Text = "";
            }

            // Address required (inline error)
            if (this.FindName("AddressError") is TextBlock addressError)
            {
                if (string.IsNullOrWhiteSpace(address))
                {
                    addressError.Text = "Address required.";
                    hasError = true;
                } else {
                    addressError.Text = "";
                }
            }

            // Gender validation
            if (GenderComboBox.SelectedItem == null)
            {
                if (this.FindName("GenderError") is TextBlock genderError)
                    genderError.Text = "Please select a gender.";
                hasError = true;
            } else {
                if (this.FindName("GenderError") is TextBlock genderError)
                    genderError.Text = "";
            }

            // Role validation
            if (RoleComboBox.SelectedValue == null)
            {
                if (this.FindName("RoleError") is TextBlock roleError)
                    roleError.Text = "Please select a role.";
                hasError = true;
            } else {
                if (this.FindName("RoleError") is TextBlock roleError)
                    roleError.Text = "";
            }

            // Password confirmation validation
            if (PasswordBox.Password != ConfirmPasswordBox.Password)
            {
                ConfirmPasswordError.Text = "Passwords do not match.";
                hasError = true;
            }

            if (hasError)
                return;

            // Get selected role ID - handle both SelectedValue and Tag
            int selectedRoleId = 0;
            string selectedRoleName = "";
            
            if (RoleComboBox.SelectedItem is ComboBoxItem selectedItem)
            {
                selectedRoleName = selectedItem.Content?.ToString() ?? "";
                if (selectedItem.Tag is int roleId)
                {
                    selectedRoleId = roleId;
                }
                else
                {
                    RoleError.Text = "Invalid role selection.";
                    return;
                }
            }
            else if (RoleComboBox.SelectedValue != null)
            {
                try
                {
                    selectedRoleId = Convert.ToInt32(RoleComboBox.SelectedValue);
                    // Try to get name from items
                    foreach (ComboBoxItem item in RoleComboBox.Items)
                    {
                        if (item.Tag is int id && id == selectedRoleId)
                        {
                            selectedRoleName = item.Content?.ToString() ?? "";
                            break;
                        }
                    }
                }
                catch
                {
                    RoleError.Text = "Please select a valid role.";
                    return;
                }
            }
            else
            {
                RoleError.Text = "Please select a role.";
                return;
            }
            
            // Debug: Log what we're about to save
            System.Diagnostics.Debug.WriteLine($"Creating user with Role: '{selectedRoleName}' (ID: {selectedRoleId})");
            
            // Verify role ID is valid (should be 2 for Cashier/Sales or 3 for Warehouse Manager)
            if (selectedRoleId != RolePermissionManager.ROLE_CASHIER_SALES && 
                selectedRoleId != RolePermissionManager.ROLE_WAREHOUSE_MANAGER)
            {
                MessageBox.Show($"Invalid role ID: {selectedRoleId}. Only Cashier/Sales (ID: {RolePermissionManager.ROLE_CASHIER_SALES}) and Warehouse Manager (ID: {RolePermissionManager.ROLE_WAREHOUSE_MANAGER}) can be assigned.", 
                    "Invalid Role", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Check if username already exists
            try
            {
                using (MySqlConnection connection = new MySqlConnection(Data.ConnectionString))
                {
                    connection.Open();
                    string checkQuery = "SELECT COUNT(*) FROM UserList WHERE UserName = @UserName";
                    using (MySqlCommand checkCmd = new MySqlCommand(checkQuery, connection))
                    {
                        checkCmd.Parameters.AddWithValue("@UserName", UserName.Text);
                        int userCount = Convert.ToInt32(checkCmd.ExecuteScalar());
                        if (userCount > 0)
                        {
                            UserNameError.Text = "Username already exists.";
                            return;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error checking username: {ex.Message}");
                return;
            }

            // Hash the password before saving
            string hashedPassword = BCrypt.Net.BCrypt.HashPassword(PasswordBox.Password);

            try
            {
                using (MySqlConnection connection = new MySqlConnection(Data.ConnectionString))
                {
                    connection.Open();
                    string query = @"
            INSERT INTO UserList (UserName, Password, FirstName, LastName, MiddleName, Address, ContactNo, Gender, role_id)
            VALUES (@UserName, @Password, @FirstName, @LastName, @MiddleName, @Address, @ContactNo, @Gender, @RoleId)";

                    using (MySqlCommand command = new MySqlCommand(query, connection))
                    {
                        // Get gender value properly
                        string genderValue = "";
                        if (GenderComboBox.SelectedItem is ComboBoxItem genderItem)
                        {
                            genderValue = genderItem.Content?.ToString() ?? "";
                        }
                        else if (GenderComboBox.SelectedItem is string genderStr)
                        {
                            genderValue = genderStr;
                        }
                        
                        command.Parameters.AddWithValue("@UserName", UserName.Text);
                        command.Parameters.AddWithValue("@Password", hashedPassword);
                        command.Parameters.AddWithValue("@FirstName", FirstName.Text);
                        command.Parameters.AddWithValue("@LastName", LastName.Text);
                        command.Parameters.AddWithValue("@MiddleName", MiddleName.Text);
                        command.Parameters.AddWithValue("@Address", Address.Text);
                        command.Parameters.AddWithValue("@ContactNo", ContactNo.Text);
                        command.Parameters.AddWithValue("@Gender", genderValue);
                        command.Parameters.AddWithValue("@RoleId", selectedRoleId);
                        
                        // Debug: Log what we're inserting
                        System.Diagnostics.Debug.WriteLine($"INSERTING USER - Username: {UserName.Text}, Role ID: {selectedRoleId}, Role Name: '{selectedRoleName}'");
                        
                        command.ExecuteNonQuery();
                    }
                }

                MessageBox.Show("User added successfully.");
                UserLogger.Log("Add User", $"Added user: {UserName.Text}");
                LoadUserData();
                // Clear form fields and errors after successful registration
                UserName.Text = "";
                PasswordBox.Password = "";
                ConfirmPasswordBox.Password = "";
                FirstName.Text = "";
                LastName.Text = "";
                MiddleName.Text = "";
                Address.Text = "";
                ContactNo.Text = "";
                GenderComboBox.SelectedIndex = -1;
                RoleComboBox.SelectedIndex = -1;
                UserNameError.Text = "";
                PasswordError.Text = "";
                ConfirmPasswordError.Text = "";
                FirstNameError.Text = "";
                LastNameError.Text = "";
                MiddleNameError.Text = "";
                AddressError.Text = "";
                ContactNoError.Text = "";
                GenderError.Text = "";
                RoleError.Text = "";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error adding user: {ex.Message}");
            }
        }

        // Load user data into the ListView
        public void LoadUserData()
        {
            var users = new List<User>();
            try
            {
                using (MySqlConnection connection = new MySqlConnection(Data.ConnectionString))
                {
                    connection.Open();
                    string countQuery = "SELECT COUNT(*) FROM UserList";
                    using (MySqlCommand countCmd = new MySqlCommand(countQuery, connection))
                    {
                        usersTotalCount = Convert.ToInt32(countCmd.ExecuteScalar());
                    }
                    usersTotalPages = (int)Math.Ceiling((double)usersTotalCount / usersPageSize);
                    if (usersTotalPages == 0) usersTotalPages = 1;
                    int offset = (usersCurrentPage - 1) * usersPageSize;
                    string query = $@"
                        SELECT u.UserName, u.FirstName, u.LastName, u.MiddleName, u.Address, u.ContactNo, u.Gender, u.role_id, r.name AS RoleName
                        FROM UserList u
                        LEFT JOIN roles r ON u.role_id = r.id
                        ORDER BY u.UserName
                        LIMIT {usersPageSize} OFFSET {offset}";
                    using (MySqlCommand command = new MySqlCommand(query, connection))
                    using (MySqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string roleName = reader["RoleName"] != DBNull.Value ? reader["RoleName"].ToString() : "";
                            // Map "Warehouse Staff" to "Warehouse Manager" for display
                            if (roleName.Equals("Warehouse Staff", StringComparison.OrdinalIgnoreCase))
                            {
                                roleName = "Warehouse Manager";
                            }
                            
                            int roleId = reader["role_id"] != DBNull.Value ? Convert.ToInt32(reader["role_id"]) : 0;
                            users.Add(new User
                            {
                                UserName = reader["UserName"].ToString(),
                                FirstName = reader["FirstName"].ToString(),
                                LastName = reader["LastName"].ToString(),
                                MiddleName = reader["MiddleName"].ToString(),
                                Address = reader["Address"].ToString(),
                                ContactNo = reader["ContactNo"].ToString(),
                                Gender = reader["Gender"].ToString(),
                                RoleId = roleId,
                                RoleName = roleName,
                                CanDelete = !RolePermissionManager.IsAdminRole(roleId)
                            });
                        }
                    }
                }
                UsersDataGrid.ItemsSource = users;
                UsersPageInfoText.Text = $"Page {usersCurrentPage} of {usersTotalPages}";
                UsersPrevPageButton.IsEnabled = usersCurrentPage > 1;
                UsersNextPageButton.IsEnabled = usersCurrentPage < usersTotalPages;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading user data: {ex.Message}");
            }
        }

        public class User
        {
            public string UserName { get; set; }
            public string FirstName { get; set; }
            public string LastName { get; set; }
            public string MiddleName { get; set; }
            public string Address { get; set; }
            public string ContactNo { get; set; }
            public string Gender { get; set; }
            public string RoleName { get; set; }
            public int RoleId { get; set; }
            public bool CanDelete { get; set; } = true;
        }

        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
            Button button = sender as Button;
            if (button != null)
            {
                User selectedUser = button.DataContext as User;
                if (selectedUser != null)
                {
                    UserName.Text = selectedUser.UserName;
                    FirstName.Text = selectedUser.FirstName;
                    LastName.Text = selectedUser.LastName;
                    MiddleName.Text = selectedUser.MiddleName;
                    Address.Text = selectedUser.Address;
                    ContactNo.Text = selectedUser.ContactNo;
                    PasswordBox.Password = string.Empty;
                    ConfirmPasswordBox.Password = string.Empty;

                    // Set gender - handle both ComboBoxItem and string items
                    foreach (var item in GenderComboBox.Items)
                    {
                        string itemValue = null;
                        if (item is ComboBoxItem comboItem)
                        {
                            itemValue = comboItem.Content?.ToString();
                        }
                        else if (item is string strItem)
                        {
                            itemValue = strItem;
                        }
                        
                        if (itemValue == selectedUser.Gender)
                        {
                            GenderComboBox.SelectedItem = item;
                            break;
                        }
                    }
                    
                    editingAdminUser = RolePermissionManager.IsAdminRole(selectedUser.RoleId);
                    if (editingAdminUser)
                    {
                        LoadRolesForEdit(includeAdmin: true);
                        RoleComboBox.IsEnabled = false;
                    }
                    else
                    {
                        LoadRoles();
                        RoleComboBox.IsEnabled = true;
                    }

                    // Set the role in the ComboBox
                    foreach (ComboBoxItem item in RoleComboBox.Items)
                    {
                        if (item.Tag is int roleId && roleId == selectedUser.RoleId)
                        {
                            RoleComboBox.SelectedItem = item;
                            break;
                        }
                    }
                    
                    ButtonSubmit.Content = "Save";
                    // Detach both handlers before attaching Save
                    ButtonSubmit.Click -= ButtonSubmit_Click;
                    ButtonSubmit.Click -= SaveButton_Click;
                    ButtonSubmit.Click += SaveButton_Click;
                    ButtonCancel.Visibility = Visibility.Visible;
                    UserName.IsReadOnly = true;
                    originalUserName = selectedUser.UserName;
                    
                    // Clear username validation error since we're editing (username is read-only)
                    UserNameError.Text = "";
                }
            }
        }
        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            string userName = UserName.Text;
            string password = PasswordBox.Password;
            string confirmPassword = ConfirmPasswordBox.Password;
            string firstName = FirstName.Text;
            string lastName = LastName.Text;
            string middleName = MiddleName.Text;
            string address = Address.Text;
            string contactNo = ContactNo.Text;
            
            // Handle gender - can be either string or ComboBoxItem
            string gender = null;
            if (GenderComboBox.SelectedItem is ComboBoxItem comboItem)
            {
                gender = comboItem.Content?.ToString();
            }
            else if (GenderComboBox.SelectedItem is string strItem)
            {
                gender = strItem;
            }
            
            // Get selected role ID for update
            int selectedRoleId = 0;
            if (editingAdminUser)
            {
                selectedRoleId = RolePermissionManager.ROLE_ADMIN;
            }
            else if (RoleComboBox.SelectedItem is ComboBoxItem selectedRoleItem && selectedRoleItem.Tag is int roleId)
            {
                selectedRoleId = roleId;
            }
            else if (RoleComboBox.SelectedValue != null)
            {
                try
                {
                    selectedRoleId = Convert.ToInt32(RoleComboBox.SelectedValue);
                }
                catch
                {
                    MessageBox.Show("Please select a valid role.", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
            }

            // Only update password if both fields are filled and match
            bool updatePassword = !string.IsNullOrEmpty(password) || !string.IsNullOrEmpty(confirmPassword);
            if (updatePassword)
            {
                if (password != confirmPassword)
                {
                    MessageBox.Show("Password and Confirm Password do not match!");
                    return;
                }
            }

            try
            {
                using (MySqlConnection connection = new MySqlConnection(Data.ConnectionString))
                {
                    connection.Open();
                    string query;
                    if (updatePassword)
                    {
                        // Hash the new password
                        string hashedPassword = BCrypt.Net.BCrypt.HashPassword(password);
                        query = @"
    UPDATE UserList 
    SET Password = @Password, 
        FirstName = @FirstName, 
        LastName = @LastName, 
        MiddleName = @MiddleName, 
        Address = @Address, 
        ContactNo = @ContactNo, 
        Gender = @Gender,
        role_id = @RoleId
    WHERE UserName = @UserName";
                        using (MySqlCommand command = new MySqlCommand(query, connection))
                        {
                            command.Parameters.AddWithValue("@UserName", originalUserName ?? userName);
                            command.Parameters.AddWithValue("@Password", hashedPassword);
                            command.Parameters.AddWithValue("@FirstName", firstName);
                            command.Parameters.AddWithValue("@LastName", lastName);
                            command.Parameters.AddWithValue("@MiddleName", middleName);
                            command.Parameters.AddWithValue("@Address", address);
                            command.Parameters.AddWithValue("@ContactNo", contactNo);
                            command.Parameters.AddWithValue("@Gender", gender);
                            command.Parameters.AddWithValue("@RoleId", selectedRoleId);
                            int rowsAffected = command.ExecuteNonQuery();
                            if (rowsAffected > 0)
                            {
                                MessageBox.Show("User updated successfully. Password changed.");
                                UserLogger.Log("Edit User", $"User: {userName}, Password changed");
                                LoadUserData();
                                ButtonSubmit.Content = "Submit";
                                ButtonSubmit.Click -= SaveButton_Click;
                                ButtonSubmit.Click -= ButtonSubmit_Click;
                                ButtonSubmit.Click += ButtonSubmit_Click;
                                ButtonCancel.Visibility = Visibility.Collapsed;
                                UserName.IsReadOnly = false;
                                originalUserName = null;
                                editingAdminUser = false;
                                RoleComboBox.IsEnabled = true;
                                LoadRoles();
                                return;
                            }
                        }
                    }
                    else
                    {
                        // Update all fields except password
                        query = @"
    UPDATE UserList 
    SET FirstName = @FirstName, 
        LastName = @LastName, 
        MiddleName = @MiddleName, 
        Address = @Address, 
        ContactNo = @ContactNo, 
        Gender = @Gender,
        role_id = @RoleId
    WHERE UserName = @UserName";
                        using (MySqlCommand command = new MySqlCommand(query, connection))
                        {
                            command.Parameters.AddWithValue("@UserName", originalUserName ?? userName);
                            command.Parameters.AddWithValue("@FirstName", firstName);
                            command.Parameters.AddWithValue("@LastName", lastName);
                            command.Parameters.AddWithValue("@MiddleName", middleName);
                            command.Parameters.AddWithValue("@Address", address);
                            command.Parameters.AddWithValue("@ContactNo", contactNo);
                            command.Parameters.AddWithValue("@Gender", gender);
                            command.Parameters.AddWithValue("@RoleId", selectedRoleId);
                            int rowsAffected = command.ExecuteNonQuery();
                            if (rowsAffected > 0)
                            {
                                MessageBox.Show("User updated successfully. Password unchanged.");
                                UserLogger.Log("Edit User", $"User: {userName}, Info updated");
                                LoadUserData();
                                ButtonSubmit.Content = "Submit";
                                ButtonSubmit.Click -= SaveButton_Click;
                                ButtonSubmit.Click -= ButtonSubmit_Click;
                                ButtonSubmit.Click += ButtonSubmit_Click;
                                ButtonCancel.Visibility = Visibility.Collapsed;
                                UserName.IsReadOnly = false;
                                originalUserName = null;
                                editingAdminUser = false;
                                RoleComboBox.IsEnabled = true;
                                LoadRoles();
                                return;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error updating user: {ex.Message}");
            }
        }

        private void ResetForm()
        {
            UserName.Clear();
            PasswordBox.Password = string.Empty;
            ConfirmPasswordBox.Password = string.Empty;
            FirstName.Clear();
            LastName.Clear();
            MiddleName.Clear();
            Address.Clear();
            ContactNo.Clear();
            GenderComboBox.SelectedItem = null;
            RoleComboBox.SelectedValue = null; // Reset role selection

            // Clear validation errors
            UserNameError.Text = "";
            PasswordError.Text = "";
            ConfirmPasswordError.Text = "";
            FirstNameError.Text = "";
            LastNameError.Text = "";
            MiddleNameError.Text = "";
            AddressError.Text = "";
            ContactNoError.Text = "";
            GenderError.Text = "";
            RoleError.Text = "";

            // Reset button to submit mode
            ButtonSubmit.Content = "Submit";
            ButtonSubmit.Click -= SaveButton_Click;
            ButtonSubmit.Click -= ButtonSubmit_Click;
            ButtonSubmit.Click += ButtonSubmit_Click;
            ButtonCancel.Visibility = Visibility.Collapsed;
            UserName.IsReadOnly = false;
            originalUserName = null;
            editingAdminUser = false;
            RoleComboBox.IsEnabled = true;
            LoadRoles();
        }

        private void ButtonCancel_Click(object sender, RoutedEventArgs e)
        {
            ResetForm();
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            Button button = sender as Button;
            if (button != null)
            {
                User selectedUser = button.DataContext as User;
                if (selectedUser != null)
                {
                    if (RolePermissionManager.IsAdminRole(selectedUser.RoleId))
                    {
                        MessageBox.Show("Admin accounts cannot be deleted. You can edit the admin account to change the password if needed.",
                            "Cannot Delete Admin", MessageBoxButton.OK, MessageBoxImage.Information);
                        return;
                    }

                    MessageBoxResult result = MessageBox.Show(
                        $"Are you sure you want to delete user: {selectedUser.UserName}?",
                        "Confirm Deletion",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Warning
                    );

                    if (result == MessageBoxResult.Yes)
                    {
                        try
                        {
                            using (MySqlConnection connection = new MySqlConnection(Data.ConnectionString))
                            {
                                connection.Open();
                                string query = "DELETE FROM UserList WHERE UserName = @UserName";

                                using (MySqlCommand command = new MySqlCommand(query, connection))
                                {
                                    command.Parameters.AddWithValue("@UserName", selectedUser.UserName);
                                    int rowsAffected = command.ExecuteNonQuery();

                                    if (rowsAffected > 0)
                                    {
                                        LoadUserData();
                                        UserLogger.Log("Delete User", $"Deleted user: {selectedUser.UserName}, Name: {selectedUser.FirstName} {selectedUser.LastName}, Contact: {selectedUser.ContactNo}, Address: {selectedUser.Address}");
                                        MessageBox.Show($"User {selectedUser.UserName} deleted successfully.");
                                    }
                                    else
                                    {
                                        MessageBox.Show("Failed to delete the user.");
                                    }
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show($"Error deleting user: {ex.Message}");
                        }
                    }
                }
            }
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }

        // Add this handler for the admin logout button
        private void BtnLogoutAdmin_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("Are you sure you want to logout?", "Confirm Logout", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result != MessageBoxResult.Yes)
                return;
            UserLogger.Log("Logout (Admin)");
            SessionManager.Logout();
            ((MainWindow)Application.Current.MainWindow).mainFrame.Content = new Millventory.Pages.WelcomePage();
        }

        // Role management is now handled on developer side - button hidden
        // Removed: Role management page navigation (permissions are hardcoded)
        private void BtnManageUsersRoles_Click(object sender, RoutedEventArgs e)
        {
            // Role management is now developer-side only
            MessageBox.Show("Role and permission management is handled on the developer side. Only 3 predefined roles exist: Admin, Cashier/Sales, and Warehouse Manager.", 
                "Role Management", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        // Pagination state for logs
        private int logsPageSize = 25;
        private int logsCurrentPage = 1;
        private int logsTotalPages = 1;
        private int logsTotalCount = 0;

        private void ViewLogsButton_Click(object sender, RoutedEventArgs e)
        {
            if (LogsDataGrid.Visibility == Visibility.Visible)
            {
                LogsDataGrid.Visibility = Visibility.Collapsed;
                LogsPaginationPanel.Visibility = Visibility.Collapsed;
                ViewLogsButton.Content = "View Logs";
                return;
            }

            logsCurrentPage = 1;
            LoadLogsPage();
            LogsDataGrid.Visibility = Visibility.Visible;
            LogsPaginationPanel.Visibility = Visibility.Visible;
            ViewLogsButton.Content = "Hide Logs";
        }

        private void LoadLogsPage()
        {
            var logs = new List<UserLogEntry>();
            try
            {
                using (MySqlConnection connection = new MySqlConnection(Data.ConnectionString))
                {
                    connection.Open();
                    
                    // Build WHERE clause for filtering
                    var whereConditions = new List<string>();
                    var parameters = new List<MySqlParameter>();
                    
                    // Date range filter
                    if (LogsStartDate.SelectedDate.HasValue)
                    {
                        whereConditions.Add("DATE(Timestamp) >= @StartDate");
                        parameters.Add(new MySqlParameter("@StartDate", LogsStartDate.SelectedDate.Value.ToString("yyyy-MM-dd")));
                    }
                    
                    if (LogsEndDate.SelectedDate.HasValue)
                    {
                        whereConditions.Add("DATE(Timestamp) <= @EndDate");
                        parameters.Add(new MySqlParameter("@EndDate", LogsEndDate.SelectedDate.Value.ToString("yyyy-MM-dd")));
                    }
                    
                    // Username filter
                    if (!string.IsNullOrWhiteSpace(LogsUsernameFilter.Text))
                    {
                        whereConditions.Add("UserName LIKE @Username");
                        parameters.Add(new MySqlParameter("@Username", $"%{LogsUsernameFilter.Text.Trim()}%"));
                    }
                    
                    // Action type filter
                    if (LogsActionFilter.SelectedItem is ComboBoxItem selectedItem && selectedItem.Content.ToString() != "All Actions")
                    {
                        whereConditions.Add("Action = @Action");
                        parameters.Add(new MySqlParameter("@Action", selectedItem.Content.ToString()));
                    }
                    
                    // Build WHERE clause
                    string whereClause = whereConditions.Count > 0 ? "WHERE " + string.Join(" AND ", whereConditions) : "";
                    
                    // Get total count with filters
                    string countQuery = $"SELECT COUNT(*) FROM user_logs {whereClause}";
                    using (MySqlCommand countCmd = new MySqlCommand(countQuery, connection))
                    {
                        foreach (var param in parameters)
                        {
                            countCmd.Parameters.Add(param);
                        }
                        logsTotalCount = Convert.ToInt32(countCmd.ExecuteScalar());
                    }
                    
                    logsTotalPages = (int)Math.Ceiling((double)logsTotalCount / logsPageSize);
                    if (logsTotalPages == 0) logsTotalPages = 1;
                    
                    int offset = (logsCurrentPage - 1) * logsPageSize;
                    string query = $"SELECT UserName, Action, Timestamp, Details FROM user_logs {whereClause} ORDER BY Timestamp DESC LIMIT {logsPageSize} OFFSET {offset}";
                    
                    using (MySqlCommand command = new MySqlCommand(query, connection))
                    {
                        foreach (var param in parameters)
                        {
                            command.Parameters.Add(param);
                        }
                        
                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                logs.Add(new UserLogEntry
                                {
                                    UserName = reader["UserName"].ToString(),
                                    Action = reader["Action"].ToString(),
                                    Timestamp = FormatTimestamp(reader["Timestamp"].ToString()),
                                    Details = reader["Details"].ToString()
                                });
                            }
                        }
                    }
                }
                
                LogsDataGrid.ItemsSource = logs;
                LogsPageInfoText.Text = $"Page {logsCurrentPage} of {logsTotalPages}";
                LogsPrevPageButton.IsEnabled = logsCurrentPage > 1;
                LogsNextPageButton.IsEnabled = logsCurrentPage < logsTotalPages;
                
                // Update filter status
                UpdateFilterStatus();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading logs: {ex.Message}");
            }
        }
        
        private void UpdateFilterStatus()
        {
            var activeFilters = new List<string>();
            
            if (LogsStartDate.SelectedDate.HasValue || LogsEndDate.SelectedDate.HasValue)
            {
                var startDate = LogsStartDate.SelectedDate?.ToString("MMM dd") ?? "Start";
                var endDate = LogsEndDate.SelectedDate?.ToString("MMM dd") ?? "End";
                activeFilters.Add($"📅 {startDate} to {endDate}");
            }
            
            if (!string.IsNullOrWhiteSpace(LogsUsernameFilter.Text))
            {
                activeFilters.Add($"👤 {LogsUsernameFilter.Text.Trim()}");
            }
            
            if (LogsActionFilter.SelectedItem is ComboBoxItem selectedItem && selectedItem.Content.ToString() != "All Actions")
            {
                activeFilters.Add($"🔍 {selectedItem.Content}");
            }
            
            if (activeFilters.Count > 0)
            {
                LogsPageInfoText.Text += $" | Filters: {string.Join(", ", activeFilters)}";
            }
        }

        private void LogsPrevPageButton_Click(object sender, RoutedEventArgs e)
        {
            if (logsCurrentPage > 1)
            {
                logsCurrentPage--;
                LoadLogsPage();
            }
        }

        private void LogsNextPageButton_Click(object sender, RoutedEventArgs e)
        {
            if (logsCurrentPage < logsTotalPages)
            {
                logsCurrentPage++;
                LoadLogsPage();
            }
        }
        
        // Enhanced Logs Filtering Methods
        private void LogsApplyFilter_Click(object sender, RoutedEventArgs e)
        {
            logsCurrentPage = 1; // Reset to first page when filtering
            LoadLogsPage();
        }
        
        private void LogsQuickFilter_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is string filterType)
            {
                var today = DateTime.Today;
                
                switch (filterType)
                {
                    case "today":
                        LogsStartDate.SelectedDate = today;
                        LogsEndDate.SelectedDate = today;
                        break;
                    case "week":
                        var startOfWeek = today.AddDays(-(int)today.DayOfWeek);
                        LogsStartDate.SelectedDate = startOfWeek;
                        LogsEndDate.SelectedDate = today;
                        break;
                    case "month":
                        var startOfMonth = new DateTime(today.Year, today.Month, 1);
                        LogsStartDate.SelectedDate = startOfMonth;
                        LogsEndDate.SelectedDate = today;
                        break;
                    case "7days":
                        LogsStartDate.SelectedDate = today.AddDays(-7);
                        LogsEndDate.SelectedDate = today;
                        break;
                }
                
                logsCurrentPage = 1;
                LoadLogsPage();
            }
        }
        
        private void LogsClearFilter_Click(object sender, RoutedEventArgs e)
        {
            LogsStartDate.SelectedDate = null;
            LogsEndDate.SelectedDate = null;
            LogsUsernameFilter.Text = "";
            LogsActionFilter.SelectedIndex = 0;
            
            logsCurrentPage = 1;
            LoadLogsPage();
        }
        
        // Reset filter button click handler
        private void LogsResetFilter_Click(object sender, RoutedEventArgs e)
        {
            LogsClearFilter_Click(sender, e);
        }
        
        // View log details button click handler
        private void ViewLogDetails_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is UserLogEntry logEntry)
            {
                var detailsWindow = new Window
                {
                    Title = $"Log Details - {logEntry.Action}",
                    Width = 600,
                    Height = 400,
                    WindowStartupLocation = WindowStartupLocation.CenterScreen,
                    ResizeMode = ResizeMode.CanResize
                };

                var stackPanel = new StackPanel { Margin = new Thickness(20) };

                // Header
                var headerText = new TextBlock
                {
                    Text = $"Log Entry Details",
                    FontSize = 18,
                    FontWeight = FontWeights.Bold,
                    Margin = new Thickness(0, 0, 0, 20),
                    Foreground = System.Windows.Media.Brushes.DarkGreen
                };
                stackPanel.Children.Add(headerText);

                // Username
                var usernameText = new TextBlock
                {
                    Text = $"👤 Username: {logEntry.UserName}",
                    FontSize = 14,
                    FontWeight = FontWeights.SemiBold,
                    Margin = new Thickness(0, 0, 0, 8)
                };
                stackPanel.Children.Add(usernameText);

                // Action
                var actionText = new TextBlock
                {
                    Text = $"🔧 Action: {logEntry.Action}",
                    FontSize = 14,
                    FontWeight = FontWeights.SemiBold,
                    Margin = new Thickness(0, 0, 0, 8)
                };
                stackPanel.Children.Add(actionText);

                // Timestamp
                var timestampText = new TextBlock
                {
                    Text = $"🕒 Timestamp: {logEntry.Timestamp}",
                    FontSize = 14,
                    FontWeight = FontWeights.SemiBold,
                    Margin = new Thickness(0, 0, 0, 8)
                };
                stackPanel.Children.Add(timestampText);

                // Details (with word wrapping)
                var detailsLabel = new TextBlock
                {
                    Text = $"📋 Details:",
                    FontSize = 14,
                    FontWeight = FontWeights.SemiBold,
                    Margin = new Thickness(0, 0, 0, 8)
                };
                stackPanel.Children.Add(detailsLabel);

                var detailsText = new TextBlock
                {
                    Text = logEntry.Details,
                    FontSize = 12,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(20, 0, 0, 20),
                    Background = System.Windows.Media.Brushes.LightGray,
                    Padding = new Thickness(10),
                    MaxWidth = 540
                };
                stackPanel.Children.Add(detailsText);

                // Close button
                var closeButton = new Button
                {
                    Content = "Close",
                    Width = 100,
                    Height = 32,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Style = FindResource("PrimaryButtonStyle") as Style
                };
                closeButton.Click += (s, args) => detailsWindow.Close();
                stackPanel.Children.Add(closeButton);

                detailsWindow.Content = stackPanel;
                detailsWindow.ShowDialog();
            }
        }
        
        // Export filtered logs to CSV
        private void LogsExportCSV_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Get filtered logs data
                var logsToExport = GetFilteredLogsForExport();
                
                if (logsToExport.Count == 0)
                {
                    MessageBox.Show("No logs found to export. Please check your filter settings.", "No Data", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                
                // Create save file dialog
                var saveFileDialog = new Microsoft.Win32.SaveFileDialog
                {
                    Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
                    FileName = $"SystemLogs_{DateTime.Now:yyyyMMdd_HHmmss}.csv",
                    Title = "Export System Logs to CSV"
                };
                
                if (saveFileDialog.ShowDialog() == true)
                {
                    // Export to CSV
                    ExportLogsToCSV(logsToExport, saveFileDialog.FileName);
                    
                    MessageBox.Show($"Successfully exported {logsToExport.Count} log entries to:\n{saveFileDialog.FileName}", 
                                  "Export Successful", MessageBoxButton.OK, MessageBoxImage.Information);
                    
                    // Log the export action
                    UserLogger.Log("Export Logs", $"Exported {logsToExport.Count} filtered log entries to CSV");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error exporting logs: {ex.Message}", "Export Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        
        // Get filtered logs data for export (without pagination)
        private List<UserLogEntry> GetFilteredLogsForExport()
        {
            var logs = new List<UserLogEntry>();
            try
            {
                using (MySqlConnection connection = new MySqlConnection(Data.ConnectionString))
                {
                    connection.Open();
                    
                    // Build WHERE clause for filtering (same as LoadLogsPage)
                    var whereConditions = new List<string>();
                    var parameters = new List<MySqlParameter>();
                    
                    // Date range filter
                    if (LogsStartDate.SelectedDate.HasValue)
                    {
                        whereConditions.Add("DATE(Timestamp) >= @StartDate");
                        parameters.Add(new MySqlParameter("@StartDate", LogsStartDate.SelectedDate.Value.ToString("yyyy-MM-dd")));
                    }
                    
                    if (LogsEndDate.SelectedDate.HasValue)
                    {
                        whereConditions.Add("DATE(Timestamp) <= @EndDate");
                        parameters.Add(new MySqlParameter("@EndDate", LogsEndDate.SelectedDate.Value.ToString("yyyy-MM-dd")));
                    }
                    
                    // Username filter
                    if (!string.IsNullOrWhiteSpace(LogsUsernameFilter.Text))
                    {
                        whereConditions.Add("UserName LIKE @Username");
                        parameters.Add(new MySqlParameter("@Username", $"%{LogsUsernameFilter.Text.Trim()}%"));
                    }
                    
                    // Action type filter
                    if (LogsActionFilter.SelectedItem is ComboBoxItem selectedItem && selectedItem.Content.ToString() != "All Actions")
                    {
                        whereConditions.Add("Action = @Action");
                        parameters.Add(new MySqlParameter("@Action", selectedItem.Content.ToString()));
                    }
                    
                    // Build WHERE clause
                    string whereClause = whereConditions.Count > 0 ? "WHERE " + string.Join(" AND ", whereConditions) : "";
                    
                    // Get ALL filtered logs (no pagination for export)
                    string query = $"SELECT UserName, Action, Timestamp, Details FROM user_logs {whereClause} ORDER BY Timestamp DESC";
                    
                    using (MySqlCommand command = new MySqlCommand(query, connection))
                    {
                        foreach (var param in parameters)
                        {
                            command.Parameters.Add(param);
                        }
                        
                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                logs.Add(new UserLogEntry
                                {
                                    UserName = reader["UserName"].ToString(),
                                    Action = reader["Action"].ToString(),
                                    Timestamp = reader["Timestamp"].ToString(), // Raw timestamp for export
                                    Details = reader["Details"].ToString()
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error retrieving logs for export: {ex.Message}", "Export Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            
            return logs;
        }
        
        // Export logs to CSV file
        private void ExportLogsToCSV(List<UserLogEntry> logs, string filePath)
        {
            try
            {
                using (var writer = new System.IO.StreamWriter(filePath, false, System.Text.Encoding.UTF8))
                {
                    // Write export summary header
                    writer.WriteLine("Millventory Rice Mill Management - System Activity Logs Export");
                    writer.WriteLine("Developed by Lemuel Kyle Raner");
                    writer.WriteLine($"Export Date: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                    writer.WriteLine($"Total Records: {logs.Count}");
                    writer.WriteLine($"Applied Filters: {GetActiveFiltersSummary()}");
                    writer.WriteLine(""); // Empty line for separation
                    
                    // Write CSV header
                    writer.WriteLine("Username,Action,Timestamp,Details");
                    
                    // Write data rows
                    foreach (var log in logs)
                    {
                        // Escape CSV special characters and handle commas in details
                        var username = EscapeCSVField(log.UserName);
                        var action = EscapeCSVField(log.Action);
                        var timestamp = EscapeCSVField(log.Timestamp);
                        var details = EscapeCSVField(log.Details);
                        
                        writer.WriteLine($"{username},{action},{timestamp},{details}");
                    }
                    
                    // Write export footer
                    writer.WriteLine("");
                    writer.WriteLine($"Export completed at: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                    writer.WriteLine("Generated by Millventory Rice Mill Management System");
                    writer.WriteLine("Copyright © 2025 Lemuel Kyle Raner");
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Failed to write CSV file: {ex.Message}");
            }
        }
        
        // Get summary of active filters for export header
        private string GetActiveFiltersSummary()
        {
            var filters = new List<string>();
            
            if (LogsStartDate.SelectedDate.HasValue || LogsEndDate.SelectedDate.HasValue)
            {
                var startDate = LogsStartDate.SelectedDate?.ToString("MMM dd, yyyy") ?? "Start";
                var endDate = LogsEndDate.SelectedDate?.ToString("MMM dd, yyyy") ?? "End";
                filters.Add($"Date Range: {startDate} to {endDate}");
            }
            
            if (!string.IsNullOrWhiteSpace(LogsUsernameFilter.Text))
            {
                filters.Add($"Username: {LogsUsernameFilter.Text.Trim()}");
            }
            
            if (LogsActionFilter.SelectedItem is ComboBoxItem selectedItem && selectedItem.Content.ToString() != "All Actions")
            {
                filters.Add($"Action Type: {selectedItem.Content}");
            }
            
            if (filters.Count == 0)
            {
                return "All logs (no filters applied)";
            }
            
            return string.Join(" | ", filters);
        }
        
        // Escape CSV field values
        private string EscapeCSVField(string field)
        {
            if (string.IsNullOrEmpty(field))
                return "";
            
            // If field contains comma, quote, or newline, wrap in quotes and escape internal quotes
            if (field.Contains(",") || field.Contains("\"") || field.Contains("\n") || field.Contains("\r"))
            {
                return $"\"{field.Replace("\"", "\"\"")}\"";
            }
            
            return field;
        }
        

        public class UserLogEntry
        {
            public string UserName { get; set; }
            public string Action { get; set; }
            public string Timestamp { get; set; }
            public string Details { get; set; }
        }

        private string FormatTimestamp(string timestamp)
        {
            if (DateTime.TryParse(timestamp, out DateTime dt))
                return dt.ToString("MMMM dd, yyyy h:mm:ss tt");
            return timestamp;
        }

        // Pagination state for users
        private int usersPageSize = 10;
        private int usersCurrentPage = 1;
        private int usersTotalPages = 1;
        private int usersTotalCount = 0;

        private void UsersPrevPageButton_Click(object sender, RoutedEventArgs e)
        {
            if (usersCurrentPage > 1)
            {
                usersCurrentPage--;
                LoadUserData();
            }
        }

        private void UsersNextPageButton_Click(object sender, RoutedEventArgs e)
        {
            if (usersCurrentPage < usersTotalPages)
            {
                usersCurrentPage++;
                LoadUserData();
            }
        }

        // Real-time validation event handlers
        private void UserName_TextChanged(object sender, TextChangedEventArgs e) => ValidateUserName();
        private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e) { ValidatePassword(); ValidateConfirmPassword(); }
        private void ConfirmPasswordBox_PasswordChanged(object sender, RoutedEventArgs e) => ValidateConfirmPassword();
        private void FirstName_TextChanged(object sender, TextChangedEventArgs e) => ValidateFirstName();
        private void LastName_TextChanged(object sender, TextChangedEventArgs e) => ValidateLastName();
        private void MiddleName_TextChanged(object sender, TextChangedEventArgs e) => ValidateMiddleName();
        private void Address_TextChanged(object sender, TextChangedEventArgs e) => ValidateAddress();
        private void ContactNo_TextChanged(object sender, TextChangedEventArgs e) => ValidateContactNo();

        // Validation methods
        private void ValidateUserName()
        {
            // Don't show validation error when editing (username is read-only)
            if (UserName.IsReadOnly)
            {
                UserNameError.Text = "";
                return;
            }
            
            string username = UserName.Text;
            if (username.Length < 4 || !username.All(c => char.IsLetterOrDigit(c) || c == '_'))
                UserNameError.Text = "At least 4 chars, letters/numbers/_ only.";
            else
                UserNameError.Text = "";
        }
        private void ValidatePassword()
        {
            string password = PasswordBox.Password;
            if (password.Length < 8 || !password.Any(char.IsDigit) || !password.Any(char.IsUpper))
                PasswordError.Text = "Min 8 chars, 1 digit, 1 uppercase.";
            else
                PasswordError.Text = "";
        }
        private void ValidateConfirmPassword()
        {
            if (PasswordBox.Password != ConfirmPasswordBox.Password)
                ConfirmPasswordError.Text = "Passwords do not match.";
            else
                ConfirmPasswordError.Text = "";
        }
        private void ValidateFirstName()
        {
            string firstName = FirstName.Text;
            if (string.IsNullOrWhiteSpace(firstName))
                FirstNameError.Text = "First name required.";
            else if (!firstName.All(c => char.IsLetter(c) || c == ' ' || c == '-' || c == '\''))
                FirstNameError.Text = "Letters, spaces, hyphens, apostrophes only.";
            else
                FirstNameError.Text = "";
        }
        private void ValidateLastName()
        {
            string lastName = LastName.Text;
            if (string.IsNullOrWhiteSpace(lastName))
                LastNameError.Text = "Last name required.";
            else if (!lastName.All(c => char.IsLetter(c) || c == ' ' || c == '-' || c == '\''))
                LastNameError.Text = "Letters, spaces, hyphens, apostrophes only.";
            else
                LastNameError.Text = "";
        }
        private void ValidateMiddleName()
        {
            string middleName = MiddleName.Text;
            if (!string.IsNullOrWhiteSpace(middleName) && !middleName.All(c => char.IsLetter(c) || c == ' ' || c == '-' || c == '\''))
                MiddleNameError.Text = "Letters, spaces, hyphens, apostrophes only.";
            else
                MiddleNameError.Text = "";
        }
        private void ValidateAddress()
        {
            string address = Address.Text;
            if (string.IsNullOrWhiteSpace(address))
                AddressError.Text = "Address required.";
            else
                AddressError.Text = "";
        }
        private void ValidateContactNo()
        {
            string contact = ContactNo.Text;
            string normalizedContact = contact.Replace(" ", "").Replace("-", "");
            if (!((normalizedContact.StartsWith("09") && normalizedContact.Length == 11 && normalizedContact.All(char.IsDigit)) ||
                  (normalizedContact.StartsWith("+63") && normalizedContact.Length == 13 && normalizedContact.Skip(1).All(char.IsDigit))))
                ContactNoError.Text = "PH: 09xxxxxxxxx or +63xxxxxxxxxx.";
            else
                ContactNoError.Text = "";
        }

        /// <summary>
        /// Loads only assignable roles (Cashier/Sales and Warehouse Manager) into the RoleComboBox.
        /// Admin role cannot be assigned when creating new users.
        /// </summary>
        private void LoadRoles()
        {
            LoadRolesForEdit(includeAdmin: false);
        }

        /// <summary>
        /// Loads roles for the edit form. Admin is only included when editing an existing admin account.
        /// </summary>
        private void LoadRolesForEdit(bool includeAdmin)
        {
            RoleComboBox.Items.Clear();
            if (includeAdmin)
            {
                RoleComboBox.Items.Add(new ComboBoxItem
                {
                    Content = RolePermissionManager.ROLE_NAME_ADMIN,
                    Tag = RolePermissionManager.ROLE_ADMIN
                });
            }

            foreach (var role in RolePermissionManager.GetAssignableRoles())
            {
                RoleComboBox.Items.Add(new ComboBoxItem { Content = role.Name, Tag = role.Id });
            }

            RoleComboBox.SelectedValuePath = "Tag";
        }
    }
}
