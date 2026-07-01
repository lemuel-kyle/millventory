using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using MySql.Data.MySqlClient;
using System.Text.RegularExpressions;
using inventory_rice_mill.Pages;
using System.Windows.Media;

namespace inventory_rice_mill.Pages.Inventory
{
    public partial class PalayOwner : Page
    {
        public class PalayRecord
        {
            public int ID { get; set; }
            public string Date { get; set; }
            public string DisplayDate => DateTime.TryParse(Date, out var dt) ? dt.ToString("MMMM dd, yyyy") : Date;
            public string Name { get; set; }
            public string Type { get; set; }
            public string Variant { get; set; }
            public string MoistureContent { get; set; }
            public string Quantity { get; set; }
            public string TotalWeight { get; set; }
            public string Price { get; set; }
            public string TotalPrice { get; set; }
            public string ContactNo { get; set; }
            public string Address { get; set; }
            public Visibility CanEdit => SessionManager.HasPermission("palay_edit") ? Visibility.Visible : Visibility.Collapsed;
            public Visibility CanDelete => SessionManager.HasPermission("palay_delete") ? Visibility.Visible : Visibility.Collapsed;
        }

        private int currentPage = 1;
        private int pageSize = 10;
        private int totalRows = 0;
        private int totalPages = 1;
        private List<PalayRecord> palayList = new List<PalayRecord>();
        private List<string> allVarieties = new List<string>(); // Store all varieties for search
        private bool isInitializing = true; // Flag to prevent filter updates during initialization

        public PalayOwner()
        {
            InitializeComponent();
            PopulateVariantFilter();
            // LoadTableRows will be called after initialization is complete
            // Hide Add button if user lacks palay_input permission
            if (this.FindName("AddButton") is Button addBtn)
                addBtn.Visibility = SessionManager.HasPermission("palay_input") ? Visibility.Visible : Visibility.Collapsed;
            
            // Hide Export button if user lacks data_export permission
            if (this.FindName("ExportCsvButton") is Button exportBtn)
                exportBtn.Visibility = SessionManager.HasPermission("data_export") ? Visibility.Visible : Visibility.Collapsed;
            
        }

        private void PopulateVariantFilter()
        {
            try
            {
                VariantFilterBox.Items.Clear();
                VariantFilterBox.Items.Add("All");
                using (MySqlConnection connection = new MySqlConnection(Data.ConnectionString))
                {
                    try
                    {
                        connection.Open();
                        string query = "SELECT DISTINCT Variant FROM Palay ORDER BY Variant";
                        MySqlCommand command = new MySqlCommand(query, connection);
                        MySqlDataReader reader = command.ExecuteReader();
                        while (reader.Read())
                        {
                            string variant = reader["Variant"].ToString();
                            VariantFilterBox.Items.Add(variant);
                            allVarieties.Add(variant); // Store for search functionality
                        }
                        connection.Close();
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"Error in PopulateVariantFilter: {ex.Message}");
                    }
                }
                VariantFilterBox.SelectedIndex = 0;
                
                // Only update display after initialization is complete
                isInitializing = false;
                UpdateActiveFiltersDisplay();
                LoadTableRows(); // Load data after initialization is complete
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in PopulateVariantFilter: {ex.Message}");
                isInitializing = false;
            }
        }

        private void LoadTableRows(int? page = null)
        {
            try
            {
                // Check if controls are initialized
                if (SearchNameBox == null || TypeFilterBox == null || 
                    VariantFilterBox == null || StartDatePicker == null || 
                    EndDatePicker == null || MoistureMinBox == null || 
                    MoistureMaxBox == null)
                {
                    return; // Exit if controls aren't ready
                }

                palayList.Clear();
                int pageNumber = page ?? currentPage;
                int offset = (pageNumber - 1) * pageSize;
            using (MySqlConnection connection = new MySqlConnection(Data.ConnectionString))
            {
                try
                {
                    connection.Open();
                    // Count total rows for pagination
                    string countQuery = "SELECT COUNT(*) FROM Palay WHERE 1=1";
                    string nameFilter = SearchNameBox.Text.Trim();
                    if (!string.IsNullOrEmpty(nameFilter))
                        countQuery += " AND Name LIKE @Name";
                    string typeFilter = (TypeFilterBox.SelectedItem as ComboBoxItem)?.Content.ToString();
                    if (!string.IsNullOrEmpty(typeFilter) && typeFilter != "All")
                        countQuery += " AND Type = @Type";
                    string varietySearchText = VarietySearchBox?.Text?.Trim() ?? "";
                    string variantFilter = VariantFilterBox.SelectedItem?.ToString();
                    if (!string.IsNullOrEmpty(varietySearchText))
                    {
                        countQuery += " AND Variant LIKE @VariantSearch";
                    }
                    else if (!string.IsNullOrEmpty(variantFilter) && variantFilter != "All")
                    {
                        countQuery += " AND Variant = @Variant";
                    }
                    if (StartDatePicker.SelectedDate.HasValue)
                        countQuery += " AND STR_TO_DATE(Date, '%d/%m/%Y') >= @StartDate";
                    if (EndDatePicker.SelectedDate.HasValue)
                        countQuery += " AND STR_TO_DATE(Date, '%d/%m/%Y') <= @EndDate";
                    double minMoisture, maxMoisture;
                    if (double.TryParse(MoistureMinBox.Text, out minMoisture))
                        countQuery += " AND CAST(MoistureContent AS DECIMAL(5,2)) >= @MinMoisture";
                    if (double.TryParse(MoistureMaxBox.Text, out maxMoisture))
                        countQuery += " AND CAST(MoistureContent AS DECIMAL(5,2)) <= @MaxMoisture";
                    MySqlCommand countCmd = new MySqlCommand(countQuery, connection);
                    if (!string.IsNullOrEmpty(nameFilter))
                        countCmd.Parameters.AddWithValue("@Name", "%" + nameFilter + "%");
                    if (!string.IsNullOrEmpty(typeFilter) && typeFilter != "All")
                        countCmd.Parameters.AddWithValue("@Type", typeFilter);
                    if (!string.IsNullOrEmpty(varietySearchText))
                        countCmd.Parameters.AddWithValue("@VariantSearch", "%" + varietySearchText + "%");
                    else if (!string.IsNullOrEmpty(variantFilter) && variantFilter != "All")
                        countCmd.Parameters.AddWithValue("@Variant", variantFilter);
                    if (StartDatePicker.SelectedDate.HasValue)
                        countCmd.Parameters.AddWithValue("@StartDate", StartDatePicker.SelectedDate.Value.ToString("yyyy-MM-dd"));
                    if (EndDatePicker.SelectedDate.HasValue)
                        countCmd.Parameters.AddWithValue("@EndDate", EndDatePicker.SelectedDate.Value.ToString("yyyy-MM-dd"));
                    if (double.TryParse(MoistureMinBox.Text, out minMoisture))
                        countCmd.Parameters.AddWithValue("@MinMoisture", minMoisture);
                    if (double.TryParse(MoistureMaxBox.Text, out maxMoisture))
                        countCmd.Parameters.AddWithValue("@MaxMoisture", maxMoisture);
                    totalRows = Convert.ToInt32(countCmd.ExecuteScalar());
                    totalPages = (int)Math.Ceiling((double)totalRows / pageSize);
                    if (totalPages == 0) totalPages = 1;
                    if (pageNumber > totalPages) pageNumber = totalPages;
                    currentPage = pageNumber;

                    // Main data query with pagination and date filtering
                    string query = "SELECT * FROM Palay WHERE 1=1";
                    if (!string.IsNullOrEmpty(nameFilter))
                        query += " AND Name LIKE @Name";
                    if (!string.IsNullOrEmpty(typeFilter) && typeFilter != "All")
                        query += " AND Type = @Type";
                    if (!string.IsNullOrEmpty(varietySearchText))
                    {
                        query += " AND Variant LIKE @VariantSearch";
                    }
                    else if (!string.IsNullOrEmpty(variantFilter) && variantFilter != "All")
                    {
                        query += " AND Variant = @Variant";
                    }
                    if (StartDatePicker.SelectedDate.HasValue)
                        query += " AND STR_TO_DATE(Date, '%d/%m/%Y') >= @StartDate";
                    if (EndDatePicker.SelectedDate.HasValue)
                        query += " AND STR_TO_DATE(Date, '%d/%m/%Y') <= @EndDate";
                    if (double.TryParse(MoistureMinBox.Text, out minMoisture))
                        query += " AND CAST(MoistureContent AS DECIMAL(5,2)) >= @MinMoisture";
                    if (double.TryParse(MoistureMaxBox.Text, out maxMoisture))
                        query += " AND CAST(MoistureContent AS DECIMAL(5,2)) <= @MaxMoisture";
                    query += " ORDER BY STR_TO_DATE(Date, '%d/%m/%Y') DESC";
                    query += " LIMIT @PageSize OFFSET @Offset";
                    MySqlCommand command = new MySqlCommand(query, connection);
                    if (!string.IsNullOrEmpty(nameFilter))
                        command.Parameters.AddWithValue("@Name", "%" + nameFilter + "%");
                    if (!string.IsNullOrEmpty(typeFilter) && typeFilter != "All")
                        command.Parameters.AddWithValue("@Type", typeFilter);
                    if (!string.IsNullOrEmpty(varietySearchText))
                        command.Parameters.AddWithValue("@VariantSearch", "%" + varietySearchText + "%");
                    else if (!string.IsNullOrEmpty(variantFilter) && variantFilter != "All")
                        command.Parameters.AddWithValue("@Variant", variantFilter);
                    if (StartDatePicker.SelectedDate.HasValue)
                        command.Parameters.AddWithValue("@StartDate", StartDatePicker.SelectedDate.Value.ToString("yyyy-MM-dd"));
                    if (EndDatePicker.SelectedDate.HasValue)
                        command.Parameters.AddWithValue("@EndDate", EndDatePicker.SelectedDate.Value.ToString("yyyy-MM-dd"));
                    if (double.TryParse(MoistureMinBox.Text, out minMoisture))
                        command.Parameters.AddWithValue("@MinMoisture", minMoisture);
                    if (double.TryParse(MoistureMaxBox.Text, out maxMoisture))
                        command.Parameters.AddWithValue("@MaxMoisture", maxMoisture);
                    command.Parameters.AddWithValue("@PageSize", pageSize);
                    command.Parameters.AddWithValue("@Offset", offset);
                    MySqlDataReader reader = command.ExecuteReader();
                    while (reader.Read())
                    {
                        palayList.Add(new PalayRecord
                        {
                            ID = Convert.ToInt32(reader["ID"]),
                            Date = reader["Date"].ToString(),
                            Name = reader["Name"].ToString(),
                            Type = reader["Type"].ToString(),
                            Variant = reader["Variant"].ToString(),
                            MoistureContent = reader["MoistureContent"].ToString(),
                            Quantity = reader["Quantity"].ToString(),
                            TotalWeight = reader["TotalWeight"].ToString(),
                            Price = reader["Price"].ToString(),
                            TotalPrice = reader["TotalPrice"].ToString(),
                            ContactNo = reader["ContactNo"].ToString(),
                            Address = reader["Address"].ToString()
                        });
                    }
                    connection.Close();
                }
                catch (MySqlException ex)
                {
                    MessageBox.Show($"MySQL Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"General Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            PalayDataGrid.ItemsSource = null;
            PalayDataGrid.ItemsSource = palayList;
            UpdatePaginationUI();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error in LoadTableRows: {ex.Message}");
        }
        }

        private void UpdatePaginationUI()
        {
            if (PaginationTextBlock != null)
                PaginationTextBlock.Text = $"Page {currentPage} of {totalPages}";
            if (PrevPageButton != null)
                PrevPageButton.IsEnabled = currentPage > 1;
            if (NextPageButton != null)
                NextPageButton.IsEnabled = currentPage < totalPages;
        }

        private void PrevPageButton_Click(object sender, RoutedEventArgs e)
        {
            if (currentPage > 1)
            {
                currentPage--;
                LoadTableRows(currentPage);
            }
        }

        private void NextPageButton_Click(object sender, RoutedEventArgs e)
        {
            if (currentPage < totalPages)
            {
                currentPage++;
                LoadTableRows(currentPage);
            }
        }

        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
            if (!SessionManager.HasPermission("palay_edit"))
            {
                MessageBox.Show("You do not have permission to edit palay records.");
                return;
            }
            var button = sender as Button;
            if (button != null && int.TryParse(button.Tag.ToString(), out int id))
            {
                var editModal = new PalayComponents.EditModal(id);
                editModal.Owner = Window.GetWindow(this);
                if (editModal.ShowDialog() == true)
                {
                    LoadTableRows();
                }
            }
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (!SessionManager.HasPermission("palay_delete"))
            {
                MessageBox.Show("You do not have permission to delete palay records.");
                return;
            }
            if (sender is Button btn && btn.Tag is int id)
            {
                var result = MessageBox.Show("Are you sure you want to delete this item?",
                                             "Delete Confirmation",
                                             MessageBoxButton.YesNo,
                                             MessageBoxImage.Warning);

                if (result == MessageBoxResult.Yes)
                {
                    var palayDetails = "";
                    using (var detailConn = new MySqlConnection(Data.ConnectionString))
                    {
                        detailConn.Open();
                        string detailQuery = "SELECT Name, Variant, Type, Quantity, TotalWeight FROM Palay WHERE ID = @ID";
                        using (var detailCmd = new MySqlCommand(detailQuery, detailConn))
                        {
                            detailCmd.Parameters.AddWithValue("@ID", id);
                            using (var reader = detailCmd.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    palayDetails = $"ID: {id}, Name: {reader["Name"]}, Variant: {reader["Variant"]}, Type: {reader["Type"]}, Quantity: {reader["Quantity"]}, TotalWeight: {reader["TotalWeight"]}kg";
                                }
                                else
                                {
                                    palayDetails = $"ID: {id} (details not found)";
                                }
                            }
                        }
                    }
                    using (MySqlConnection connection = new MySqlConnection(Data.ConnectionString))
                    {
                        try
                        {
                            connection.Open();
                            string query = "DELETE FROM Palay WHERE ID = @ID";
                            MySqlCommand command = new MySqlCommand(query, connection);
                            command.Parameters.AddWithValue("@ID", id);
                            command.ExecuteNonQuery();
                            MessageBox.Show($"Item with ID {id} deleted successfully!");
                            UserLogger.Log("Delete Palay", $"Deleted Palay - {palayDetails}");
                            LoadTableRows();
                        }
                        catch (MySqlException ex)
                        {
                            MessageBox.Show($"MySQL Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show($"General Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                        finally
                        {
                            connection.Close();
                        }
                    }
                }
                else
                {
                    MessageBox.Show("Deletion canceled.");
                }
            }
        }

        private void ShowQRButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is int id)
            {
                using (MySqlConnection connection = new MySqlConnection(Data.ConnectionString))
                {
                    try
                    {
                        connection.Open();
                        string query = "SELECT * FROM Palay WHERE ID = @ID";
                        MySqlCommand command = new MySqlCommand(query, connection);
                        command.Parameters.AddWithValue("@ID", id);
                        MySqlDataReader reader = command.ExecuteReader();
                        if (reader.Read())
                        {
                            // Pass all relevant fields to QRCodeGenerator
                            string batchId = reader["ID"].ToString();
                            string date = reader["Date"].ToString();
                            string name = reader["Name"].ToString();
                            string type = reader["Type"].ToString();
                            string variant = reader["Variant"].ToString();
                            string moisture = reader["MoistureContent"].ToString();
                            string quantity = reader["Quantity"].ToString();
                            string totalWeight = reader["TotalWeight"].ToString();
                            string price = reader["Price"].ToString();
                            string contact = reader["ContactNo"].ToString();
                            string address = reader["Address"].ToString();
                            var qrWindow = new inventory_rice_mill.Pages.Input.QRCodeGenerator(batchId, date, name, type, variant, "", moisture, quantity, totalWeight, price, contact, address);
                            qrWindow.ShowDialog();
                        }
                        connection.Close();
                    }
                    catch (MySqlException ex)
                    {
                        MessageBox.Show($"MySQL Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"General Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
        }

        private void ApplyPalayFilter_Click(object sender, RoutedEventArgs e)
        {
            LoadTableRows();
        }

        private void ResetPalayFilters_Click(object sender, RoutedEventArgs e)
        {
            SearchNameBox.Text = "";
            TypeFilterBox.SelectedIndex = 0;
            VarietySearchBox.Text = "";
            VariantFilterBox.SelectedIndex = 0;
            StartDatePicker.SelectedDate = null;
            EndDatePicker.SelectedDate = null;
            MoistureMinBox.Text = "";
            MoistureMaxBox.Text = "";
            // LoadTableRows will be called by the individual event handlers
        }

        private void ExportToCsv_Click(object sender, RoutedEventArgs e)
        {
            if (!SessionManager.HasPermission("data_export"))
            {
                MessageBox.Show("You do not have permission to export data.", "Access Denied", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "CSV files (*.csv)|*.csv",
                FileName = "PalayInventory.csv"
            };
            if (dialog.ShowDialog() == true)
            {
                using (var writer = new System.IO.StreamWriter(dialog.FileName))
                {
                    // Write header
                    writer.WriteLine("Date,Name,Type,Variant,Moisture (%),Quantity (sacks),Total Weight (kg),Contact No.,Address");
                    foreach (var row in palayList) // Export all filtered data
                    {
                        if (row != null)
                        {
                            writer.WriteLine($"{row.Date},{row.Name},{row.Type},{row.Variant},{row.MoistureContent},{row.Quantity},{row.TotalWeight},{row.ContactNo},{row.Address}");
                        }
                    }
                }
                MessageBox.Show("Exported to CSV successfully.");
            }
        }

        private void BtnNavOwnerPalay(object sender, RoutedEventArgs e)
        {
            // Already on Palay page, no action needed
        }

        private void BtnNavOwnerRice(object sender, RoutedEventArgs e)
        {
            // Navigate to Rice page by finding the parent frame
            var parent = VisualTreeHelper.GetParent(this);
            while (parent != null && !(parent is Frame))
            {
                parent = VisualTreeHelper.GetParent(parent);
            }
            
            if (parent is Frame frame)
            {
                frame.Navigate(new RiceOwner());
            }
        }

        // Enhanced Variety Filter Methods
        private void VarietySearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            try
            {
                string searchText = VarietySearchBox.Text?.ToLower() ?? "";
                
                // Filter ComboBox items based on search
                VariantFilterBox.Items.Clear();
                VariantFilterBox.Items.Add("All");
                
                foreach (var variety in allVarieties)
                {
                    if (variety.ToLower().Contains(searchText))
                        VariantFilterBox.Items.Add(variety);
                }
                
                // If search box is empty, show all varieties
                if (string.IsNullOrWhiteSpace(searchText))
                {
                    VariantFilterBox.Items.Clear();
                    VariantFilterBox.Items.Add("All");
                    foreach (var variety in allVarieties)
                        VariantFilterBox.Items.Add(variety);
                }
                
                UpdateActiveFiltersDisplay();
                LoadTableRows(1); // Real-time filtering
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in VarietySearchBox_TextChanged: {ex.Message}");
            }
        }

        // Real-time Filter Event Handlers
        private void SearchNameBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            try
            {
                UpdateActiveFiltersDisplay();
                LoadTableRows(1); // Real-time filtering
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in SearchNameBox_TextChanged: {ex.Message}");
            }
        }

        private void TypeFilterBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                UpdateActiveFiltersDisplay();
                LoadTableRows(1); // Real-time filtering
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in TypeFilterBox_SelectionChanged: {ex.Message}");
            }
        }

        private void VariantFilterBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                UpdateActiveFiltersDisplay();
                LoadTableRows(1); // Real-time filtering
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in VariantFilterBox_SelectionChanged: {ex.Message}");
            }
        }

        private void StartDatePicker_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                UpdateActiveFiltersDisplay();
                LoadTableRows(1); // Real-time filtering
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in StartDatePicker_SelectedDateChanged: {ex.Message}");
            }
        }

        private void EndDatePicker_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                UpdateActiveFiltersDisplay();
                LoadTableRows(1); // Real-time filtering
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in EndDatePicker_SelectedDateChanged: {ex.Message}");
            }
        }

        private void MoistureMinBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            try
            {
                UpdateActiveFiltersDisplay();
                LoadTableRows(1); // Real-time filtering
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in MoistureMinBox_TextChanged: {ex.Message}");
            }
        }

        private void MoistureMaxBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            try
            {
                UpdateActiveFiltersDisplay();
                LoadTableRows(1); // Real-time filtering
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in MoistureMaxBox_TextChanged: {ex.Message}");
            }
        }

        // Active Filters Display Method
        private void UpdateActiveFiltersDisplay()
        {
            try
            {
                if (ActiveFiltersText == null || isInitializing) return;

                var activeFilters = new List<string>();

                // Check supplier/name search
                if (!string.IsNullOrWhiteSpace(SearchNameBox?.Text))
                {
                    activeFilters.Add($"Supplier/Name: \"{SearchNameBox.Text}\"");
                }

                // Check type filter
                if (TypeFilterBox?.SelectedIndex > 0)
                {
                    var selectedItem = TypeFilterBox.SelectedItem as ComboBoxItem;
                    if (selectedItem != null)
                    {
                        activeFilters.Add($"Type: {selectedItem.Content}");
                    }
                }

                // Check variety search/filter
                if (!string.IsNullOrWhiteSpace(VarietySearchBox?.Text))
                {
                    activeFilters.Add($"Variety: \"{VarietySearchBox.Text}\"");
                }
                else if (VariantFilterBox?.SelectedIndex > 0)
                {
                    activeFilters.Add($"Variety: {VariantFilterBox.SelectedItem}");
                }

                // Check date range
                if (StartDatePicker?.SelectedDate.HasValue == true || EndDatePicker?.SelectedDate.HasValue == true)
                {
                    string dateFilter = "";
                    if (StartDatePicker?.SelectedDate.HasValue == true && EndDatePicker?.SelectedDate.HasValue == true)
                    {
                        dateFilter = $"{StartDatePicker.SelectedDate.Value:MMM dd} to {EndDatePicker.SelectedDate.Value:MMM dd, yyyy}";
                    }
                    else if (StartDatePicker?.SelectedDate.HasValue == true)
                    {
                        dateFilter = $"From {StartDatePicker.SelectedDate.Value:MMM dd, yyyy}";
                    }
                    else if (EndDatePicker?.SelectedDate.HasValue == true)
                    {
                        dateFilter = $"Until {EndDatePicker.SelectedDate.Value:MMM dd, yyyy}";
                    }
                    activeFilters.Add($"Date: {dateFilter}");
                }

                // Check moisture range
                bool hasMinMoisture = !string.IsNullOrWhiteSpace(MoistureMinBox?.Text);
                bool hasMaxMoisture = !string.IsNullOrWhiteSpace(MoistureMaxBox?.Text);
                if (hasMinMoisture || hasMaxMoisture)
                {
                    string moistureFilter = "";
                    if (hasMinMoisture && hasMaxMoisture)
                    {
                        moistureFilter = $"{MoistureMinBox.Text}% to {MoistureMaxBox.Text}%";
                    }
                    else if (hasMinMoisture)
                    {
                        moistureFilter = $">= {MoistureMinBox.Text}%";
                    }
                    else if (hasMaxMoisture)
                    {
                        moistureFilter = $"<= {MoistureMaxBox.Text}%";
                    }
                    activeFilters.Add($"Moisture: {moistureFilter}");
                }

                // Update the display
                if (activeFilters.Count == 0)
                {
                    ActiveFiltersText.Text = "No filters applied";
                }
                else
                {
                    ActiveFiltersText.Text = $"Active filters: {string.Join(", ", activeFilters)}";
                }
            }
            catch (Exception ex)
            {
                // Silently handle any errors in filter display to prevent crashes
                System.Diagnostics.Debug.WriteLine($"Error in UpdateActiveFiltersDisplay: {ex.Message}");
            }
        }

    }
}
