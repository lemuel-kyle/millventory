using System;
using System.Collections.Generic;
using System.Data;
using MySql.Data.MySqlClient;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.IO;
using Microsoft.Win32;

namespace inventory_rice_mill.Pages
{
    public partial class Sales : Page
    {
        public class SalesRow
        {
            public object ID { get; set; }
            public string Date { get; set; } // Change to string for formatted date
            public string DisplayDate => DateTime.TryParse(Date, out var dt) ? dt.ToString("MMMM dd, yyyy") : Date;
            public object Name { get; set; }
            public object ContactNo { get; set; }
            public object Address { get; set; }
            public string Items { get; set; }
            public string FullItems { get; set; } // Full items list for tooltip
            public string TotalPrice { get; set; }
        }

        private int currentPage = 1;
        private int pageSize = 20;
        private int totalPages = 1;
        private System.Collections.Generic.List<SalesRow> allSalesRows = new System.Collections.Generic.List<SalesRow>();
        private System.Collections.Generic.List<SalesRow> filteredSalesRows = new System.Collections.Generic.List<SalesRow>();

        // Filter properties
        private string customerNameFilter = "";
        private DateTime? startDateFilter = null;
        private DateTime? endDateFilter = null;
        private string itemVarietyFilter = "";
        private List<string> allBrands = new List<string>(); // Store all unique brand names

        public Sales()
        {
            InitializeComponent();
            if (!SessionManager.HasPermission("sales_view"))
            {
                MessageBox.Show("You do not have permission to view sales.", "Access Denied", MessageBoxButton.OK, MessageBoxImage.Warning);
                NavigationService?.GoBack();
                return;
            }
            if (!SessionManager.HasPermission("data_export"))
            {
                ExportCsvButton.Visibility = Visibility.Collapsed;
            }
            
            // Initialize filters
            InitializeFilters();
            LoadCustomerData();
        }

        private void InitializeFilters()
        {
            // Populate item filter
            PopulateItemFilter();
            
            // Don't set default dates - leave them blank
            // EndDateFilter.SelectedDate = DateTime.Today;
            // StartDateFilter.SelectedDate = DateTime.Today.AddDays(-30);
            
            // Update active filters display
            UpdateActiveFiltersDisplay();
        }

        private void PopulateItemFilter()
        {
            ItemVarietyFilter.Items.Clear();
            ItemVarietyFilter.Items.Add("All Items");
            ItemVarietyFilter.SelectedIndex = 0;
            allBrands.Clear();

            try
            {
                using (var connection = new MySqlConnection(Data.ConnectionString))
                {
                    connection.Open();
                    // Get all unique item names and extract brand names
                    string query = "SELECT DISTINCT Name FROM Item WHERE Name IS NOT NULL AND Name != '' ORDER BY Name";
                    using (var cmd = new MySqlCommand(query, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        HashSet<string> uniqueBrands = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        while (reader.Read())
                        {
                            string itemName = reader["Name"].ToString();
                            
                            // Extract brand name (same logic as profitability analysis)
                            string brandName = itemName;
                            if (itemName.Contains("|"))
                            {
                                brandName = itemName.Split('|')[0].Trim();
                            }
                            else if (itemName.Contains("(Bulk)"))
                            {
                                brandName = itemName.Replace("(Bulk)", "").Trim();
                            }
                            
                            // Add to unique brands set
                            if (!string.IsNullOrWhiteSpace(brandName) && !uniqueBrands.Contains(brandName))
                            {
                                uniqueBrands.Add(brandName);
                                allBrands.Add(brandName);
                        }
                        }
                    }
                    
                    // Populate combobox with all brands
                    foreach (var brand in allBrands.OrderBy(b => b))
                    {
                        ItemVarietyFilter.Items.Add(brand);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading brands: {ex.Message}");
            }
        }

        private void UpdateActiveFiltersDisplay()
        {
            var activeFilters = new System.Collections.Generic.List<string>();

            if (!string.IsNullOrWhiteSpace(customerNameFilter))
                activeFilters.Add($"Customer: \"{customerNameFilter}\"");

            if (startDateFilter.HasValue)
                activeFilters.Add($"From: {startDateFilter.Value:MMM dd, yyyy}");

            if (endDateFilter.HasValue)
                activeFilters.Add($"To: {endDateFilter.Value:MMM dd, yyyy}");

            // Check brand search/filter
            if (!string.IsNullOrWhiteSpace(ItemBrandFilter?.Text))
            {
                activeFilters.Add($"Brand: \"{ItemBrandFilter.Text}\"");
            }
            else if (ItemVarietyFilter != null && ItemVarietyFilter.SelectedIndex > 0)
            {
                activeFilters.Add($"Brand: {ItemVarietyFilter.SelectedItem}");
            }

            if (activeFilters.Count > 0)
                ActiveFiltersText.Text = $"Active: {string.Join(", ", activeFilters)}";
            else
                ActiveFiltersText.Text = "No filters applied";
        }

        private void ApplyFilters()
        {
            filteredSalesRows = allSalesRows.Where(row => 
            {
                // Customer name filter
                if (!string.IsNullOrWhiteSpace(customerNameFilter))
                {
                    string customerName = row.Name?.ToString() ?? "";
                    if (!customerName.ToLower().Contains(customerNameFilter.ToLower()))
                        return false;
                }

                // Date range filter
                if (startDateFilter.HasValue || endDateFilter.HasValue)
                {
                    if (DateTime.TryParse(row.Date, out DateTime saleDate))
                    {
                        if (startDateFilter.HasValue && saleDate.Date < startDateFilter.Value.Date)
                            return false;
                        if (endDateFilter.HasValue && saleDate.Date > endDateFilter.Value.Date)
                            return false;
                    }
                    else
                        return false; // Skip if date parsing fails
                }

                // Brand filter - check both text box and dropdown
                string brandSearchText = ItemBrandFilter?.Text?.Trim() ?? "";
                string selectedBrand = null;
                
                // Check if dropdown has a selection (and it's not "All Items")
                if (ItemVarietyFilter != null && ItemVarietyFilter.SelectedIndex > 0)
                {
                    selectedBrand = ItemVarietyFilter.SelectedItem?.ToString();
                }
                
                // Apply brand filter: use dropdown selection if available, otherwise use text box
                if (!string.IsNullOrWhiteSpace(selectedBrand) && selectedBrand != "All Items")
                {
                    // Dropdown selection - selectedBrand is already the brand name (e.g., "Standard Rice")
                    // Use FullItems instead of Items to avoid truncation issues
                    string items = row.FullItems ?? row.Items ?? "";
                    
                    // Check if any item in the row matches the brand name
                    // Items string format: "2 x Standard Rice | 25.00kg, 5 x Standard Rice | 50.00kg"
                    bool matches = false;
                    if (!string.IsNullOrWhiteSpace(items))
                    {
                        string[] itemParts = items.Split(',');
                        foreach (string itemPart in itemParts)
                        {
                            string itemName = itemPart.Trim();
                            // Extract brand from item name in the items string
                            string itemBrand = itemName;
                            if (itemName.Contains("x"))
                            {
                                itemBrand = itemName.Substring(itemName.IndexOf("x") + 1).Trim();
                            }
                            if (itemBrand.Contains("|"))
                            {
                                itemBrand = itemBrand.Split('|')[0].Trim();
                            }
                            else if (itemBrand.Contains("(Bulk)"))
                            {
                                itemBrand = itemBrand.Replace("(Bulk)", "").Trim();
                            }
                            
                            if (itemBrand.Equals(selectedBrand, StringComparison.OrdinalIgnoreCase))
                            {
                                matches = true;
                                break;
                            }
                        }
                    }
                    
                    if (!matches)
                        return false;
                }
                else if (!string.IsNullOrWhiteSpace(brandSearchText))
                {
                    // Text box search - match if any item contains the search text
                    // Use FullItems to avoid truncation issues
                    string items = row.FullItems ?? row.Items ?? "";
                    if (!items.ToLower().Contains(brandSearchText.ToLower()))
                        return false;
                }

                return true;
            }).ToList();

            currentPage = 1; // Reset to first page when filtering
            UpdatePagedRows();
            UpdateActiveFiltersDisplay();
        }

        // Filter event handlers
        private void CustomerNameFilter_TextChanged(object sender, TextChangedEventArgs e)
        {
            customerNameFilter = CustomerNameFilter.Text;
            ApplyFilters();
        }

        private void DateFilter_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            startDateFilter = StartDateFilter.SelectedDate;
            endDateFilter = EndDateFilter.SelectedDate;
            ApplyFilters();
        }

        private void ItemBrandFilter_TextChanged(object sender, TextChangedEventArgs e)
        {
            try
            {
                string searchText = ItemBrandFilter?.Text?.ToLower() ?? "";
                
                // Filter ComboBox items based on search
                ItemVarietyFilter.Items.Clear();
                ItemVarietyFilter.Items.Add("All Items");
                
                foreach (var brand in allBrands)
                {
                    if (brand.ToLower().Contains(searchText))
                        ItemVarietyFilter.Items.Add(brand);
                }
                
                // If search box is empty, show all brands
                if (string.IsNullOrWhiteSpace(searchText))
                {
                    ItemVarietyFilter.Items.Clear();
                    ItemVarietyFilter.Items.Add("All Items");
                    foreach (var brand in allBrands.OrderBy(b => b))
                        ItemVarietyFilter.Items.Add(brand);
                }
                
                // Reset selection if current selection is not in filtered list
                if (ItemVarietyFilter.SelectedIndex >= ItemVarietyFilter.Items.Count)
                {
                    ItemVarietyFilter.SelectedIndex = 0;
                }
                
                UpdateActiveFiltersDisplay();
                ApplyFilters();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in ItemBrandFilter_TextChanged: {ex.Message}");
            }
        }

        private void ItemVarietyFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Clear text box when dropdown selection changes
            if (ItemBrandFilter != null && ItemVarietyFilter.SelectedIndex > 0)
            {
                ItemBrandFilter.Text = "";
            }
            UpdateActiveFiltersDisplay();
            ApplyFilters();
        }

        private void ClearFilters_Click(object sender, RoutedEventArgs e)
        {
            // Clear all filter controls
            CustomerNameFilter.Text = "";
            StartDateFilter.SelectedDate = null;
            EndDateFilter.SelectedDate = null;
            ItemBrandFilter.Text = "";
            ItemVarietyFilter.SelectedIndex = 0; // "All Items"

            // Clear filter variables
            customerNameFilter = "";
            startDateFilter = null;
            endDateFilter = null;
            itemVarietyFilter = "";

            // Reset to show all data
            filteredSalesRows = new System.Collections.Generic.List<SalesRow>(allSalesRows);
            currentPage = 1;
            UpdatePagedRows();
            UpdateActiveFiltersDisplay();
        }

        private void UpdatePagedRows()
        {
            totalPages = (int)Math.Ceiling((double)filteredSalesRows.Count / pageSize);
            if (totalPages == 0) totalPages = 1;
            if (currentPage < 1) currentPage = 1;
            if (currentPage > totalPages) currentPage = totalPages;
            var pagedRows = filteredSalesRows.Skip((currentPage - 1) * pageSize).Take(pageSize).ToList();
            CustomerDataGrid.ItemsSource = pagedRows;
            // Update pagination controls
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
                UpdatePagedRows();
            }
        }
        private void NextPageButton_Click(object sender, RoutedEventArgs e)
        {
            if (currentPage < totalPages)
            {
                currentPage++;
                UpdatePagedRows();
            }
        }

        private void LoadCustomerData()
        {
            try
            {
                using (var connection = new MySqlConnection(Data.ConnectionString))
                {
                    connection.Open();

                    string query = "SELECT * FROM Customer";
                    MySqlDataAdapter adapter = new MySqlDataAdapter(query, connection);
                    DataTable customerTable = new DataTable();
                    adapter.Fill(customerTable);

                    allSalesRows = customerTable.AsEnumerable()
                        .Select(row => {
                            var customerId = row["ID"];
                            string itemsSummary = "";
                            string fullItemsList = "";
                            using (var itemConn = new MySqlConnection(Data.ConnectionString))
                            {
                                itemConn.Open();
                                string itemQuery = "SELECT Name, Quantity, Price, Date FROM Item WHERE Customer_ID = @Customer_ID ORDER BY Date DESC, Name";
                                using (var itemCmd = new MySqlCommand(itemQuery, itemConn))
                                {
                                    itemCmd.Parameters.AddWithValue("@Customer_ID", customerId);
                                    using (var reader = itemCmd.ExecuteReader())
                                    {
                                        var items = new System.Collections.Generic.List<string>();
                                        while (reader.Read())
                                        {
                                            string name = reader["Name"].ToString();
                                            decimal quantity = 0;
                                            decimal totalPrice = 0;
                                            decimal.TryParse(reader["Quantity"].ToString(), out quantity);
                                            decimal.TryParse(reader["Price"].ToString(), out totalPrice);
                                            
                                            // Show quantity and name, price info is available in the popup
                                            items.Add($"{quantity} x {name}");
                                        }
                                        // Create a smart summary that truncates long content
                                        fullItemsList = string.Join(", ", items);
                                        if (items.Count <= 2)
                                        {
                                            itemsSummary = string.Join(", ", items);
                                        }
                                        else
                                        {
                                            // Show first 2 items + count of remaining
                                            var firstTwo = items.Take(2).ToList();
                                            int remaining = items.Count - 2;
                                            itemsSummary = string.Join(", ", firstTwo) + $" (+{remaining} more)";
                                        }
                                    }
                                }
                            }
                            // Format date as 'MMMM dd yyyy' (e.g., July 14 2025)
                            string formattedDate = "";
                            if (row["Date"] != DBNull.Value)
                            {
                                DateTime dateValue;
                                if (DateTime.TryParse(row["Date"].ToString(), out dateValue))
                                {
                                    formattedDate = dateValue.ToString("MMMM dd yyyy");
                                }
                                else
                                {
                                    formattedDate = row["Date"].ToString();
                                }
                            }
                            return new SalesRow {
                                ID = row["ID"],
                                Date = formattedDate,
                                Name = row["Name"],
                                ContactNo = row["ContactNo"],
                                Address = row["Address"],
                                Items = itemsSummary,
                                FullItems = fullItemsList,
                                TotalPrice = row["TotalPrice"] != DBNull.Value ? $"₱{Convert.ToDecimal(row["TotalPrice"]):N2}" : "₱0.00"
                            };
                        })
                        // Sort descending by date (latest first)
                        .OrderByDescending(r => {
                            DateTime dt;
                            return DateTime.TryParse(r.Date, out dt) ? dt : DateTime.MinValue;
                        })
                        .ToList();

                    // Initialize filtered rows with all data
                    filteredSalesRows = new System.Collections.Generic.List<SalesRow>(allSalesRows);

                    // Apply initial filters
                    ApplyFilters();

                    if (filteredSalesRows.Count == 0)
                    {
                        CustomerDataGrid.Visibility = Visibility.Collapsed;
                        EmptyStateText.Visibility = Visibility.Visible;
                        // Update empty state message based on filters
                        if (allSalesRows.Count > 0)
                        {
                            EmptyStateText.Text = "No sales records found matching the current filters.";
                        }
                        else
                        {
                            EmptyStateText.Text = "No sales records found.";
                        }
                    }
                    else
                    {
                        CustomerDataGrid.Visibility = Visibility.Visible;
                        EmptyStateText.Visibility = Visibility.Collapsed;
                    }
                }
            }
            catch (MySqlException ex)
            {
                MessageBox.Show($"Error loading customers: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ViewButton_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button != null && int.TryParse(button.Tag.ToString(), out int customerId))
            {
                ShowItemsForCustomer(customerId);
            }
            else
            {
                MessageBox.Show("Failed to retrieve customer ID.", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void ShowItemsForCustomer(int customerId)
        {
            try
            {
                using (var connection = new MySqlConnection(Data.ConnectionString))
                {
                    connection.Open();

                    // Get customer information first
                    string customerQuery = "SELECT Name, ContactNo, Address FROM Customer WHERE ID = @Customer_ID";
                    MySqlCommand customerCmd = new MySqlCommand(customerQuery, connection);
                    customerCmd.Parameters.AddWithValue("@Customer_ID", customerId);
                    
                    string customerName = "";
                    string contactNo = "";
                    string address = "";
                    
                    using (var reader = customerCmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            customerName = reader["Name"]?.ToString() ?? "N/A";
                            contactNo = reader["ContactNo"]?.ToString() ?? "N/A";
                            address = reader["Address"]?.ToString() ?? "N/A";
                        }
                    }

                    // Get items with actual quantity and price information
                    string itemsQuery = @"
                        SELECT 
                            Name, 
                            Price, 
                            Date,
                            Quantity
                        FROM Item 
                        WHERE Customer_ID = @Customer_ID 
                        ORDER BY Date DESC, Name";
                        
                    MySqlCommand itemsCmd = new MySqlCommand(itemsQuery, connection);
                    itemsCmd.Parameters.AddWithValue("@Customer_ID", customerId);

                    MySqlDataAdapter adapter = new MySqlDataAdapter(itemsCmd);
                    DataTable itemsTable = new DataTable();
                    adapter.Fill(itemsTable);

                    if (itemsTable.Rows.Count > 0)
                    {
                        // Format and display the items in a MessageBox with better formatting
                        string itemsMessage = $"📋 **Customer Details**\n";
                        itemsMessage += $"Customer ID: {customerId}\n";
                        itemsMessage += $"Name: {customerName}\n";
                        itemsMessage += $"Contact: {contactNo}\n";
                        itemsMessage += $"Address: {address}\n\n";
                        
                        itemsMessage += $"🛒 **Items Purchased**\n";
                        itemsMessage += $"Total Items: {itemsTable.Rows.Count}\n\n";
                        
                        decimal totalAmount = 0;
                        foreach (DataRow row in itemsTable.Rows)
                        {
                            string name = row["Name"]?.ToString() ?? "N/A";
                            decimal totalPrice = row["Price"] != DBNull.Value ? Convert.ToDecimal(row["Price"]) : 0;
                            string date = row["Date"]?.ToString() ?? "N/A";
                            decimal quantity = Convert.ToDecimal(row["Quantity"]);
                            
                            // Calculate price per unit from the stored total and quantity (this represents what was actually charged)
                            decimal pricePerUnit = quantity > 0 ? totalPrice / quantity : 0;
                            
                            totalAmount += totalPrice; // Use the total price directly
                            
                            itemsMessage += $"• {name}\n";
                            itemsMessage += $"  └─ Quantity: {quantity} | Price per unit: ₱{pricePerUnit:N2} | Total: ₱{totalPrice:N2} | Date: {date}\n\n";
                        }
                        
                        itemsMessage += $"💰 **Total Amount: ₱{totalAmount:N2}**";
                        
                        MessageBox.Show(itemsMessage, "Customer Items Details", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else
                    {
                        MessageBox.Show("No items found for the selected customer.", "No Records", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
            }
            catch (MySqlException ex)
            {
                MessageBox.Show($"Error loading items: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Unexpected error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Helper method to get current price per unit from the price list
        private decimal GetCurrentPricePerUnit(string itemName)
        {
            try
            {
                // Check if this is bulk rice (contains "(Bulk)")
                bool isBulkRice = itemName.Contains("(Bulk)");
                
                if (isBulkRice)
                {
                    // Extract the rice name (remove "(Bulk)" part)
                    string riceName = itemName.Replace(" (Bulk)", "").Trim();
                    
                    using (var conn = new MySqlConnection(Data.ConnectionString))
                    {
                        conn.Open();
                        // Get current price per kilo for bulk rice
                        string query = "SELECT PricePerKilo FROM Variants WHERE Name = @Name AND (SackSize IS NULL OR SackSize = 0) LIMIT 1";
                        using (var cmd = new MySqlCommand(query, conn))
                        {
                            cmd.Parameters.AddWithValue("@Name", riceName);
                            var result = cmd.ExecuteScalar();
                            if (result != DBNull.Value && result != null)
                                return Convert.ToDecimal(result);
                        }
                    }
                }
                else
                {
                    // For sack rice, extract name and weight
                    if (itemName.Contains("|"))
                    {
                        string[] parts = itemName.Split('|');
                        if (parts.Length == 2)
                        {
                            string riceName = parts[0].Trim();
                            string weightStr = parts[1].Replace("kg", "").Trim();
                            
                            if (decimal.TryParse(weightStr, out decimal weight))
                            {
                                using (var conn = new MySqlConnection(Data.ConnectionString))
                                {
                                    conn.Open();
                                    // Get current price per sack for sack rice
                                    string query = "SELECT PricePerSack FROM Variants WHERE Name = @Name AND SackSize = @SackSize LIMIT 1";
                                    using (var cmd = new MySqlCommand(query, conn))
                                    {
                                        cmd.Parameters.AddWithValue("@Name", riceName);
                                        cmd.Parameters.AddWithValue("@SackSize", weight);
                                        var result = cmd.ExecuteScalar();
                                        if (result != DBNull.Value && result != null)
                                            return Convert.ToDecimal(result);
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // Log error but don't crash the application
                System.Diagnostics.Debug.WriteLine($"Error getting current price: {ex.Message}");
            }
            
            return 0; // Return 0 if we can't get the current price
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button != null && int.TryParse(button.Tag.ToString(), out int customerId))
            {
                var result = MessageBox.Show("Are you sure you want to delete this sale? This will remove all related items as well.", "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (result == MessageBoxResult.Yes)
                {
                    try
                    {
                        // Query customer and items before deletion
                        string customerName = "";
                        decimal total = 0;
                        string itemsSummary = "";
                        using (var conn = new MySqlConnection(Data.ConnectionString))
                        {
                            conn.Open();
                            string customerQuery = "SELECT Name, TotalPrice FROM Customer WHERE ID = @ID";
                            using (var cmd = new MySqlCommand(customerQuery, conn))
                            {
                                cmd.Parameters.AddWithValue("@ID", customerId);
                                using (var reader = cmd.ExecuteReader())
                                {
                                    if (reader.Read())
                                    {
                                        customerName = reader["Name"].ToString();
                                        total = reader["TotalPrice"] != DBNull.Value ? Convert.ToDecimal(reader["TotalPrice"]) : 0;
                                    }
                                }
                            }
                            string itemQuery = "SELECT Name, COUNT(*) as Count FROM Item WHERE Customer_ID = @Customer_ID GROUP BY Name";
                            using (var cmd = new MySqlCommand(itemQuery, conn))
                            {
                                cmd.Parameters.AddWithValue("@Customer_ID", customerId);
                                using (var reader = cmd.ExecuteReader())
                                {
                                    var items = new System.Collections.Generic.List<string>();
                                    while (reader.Read())
                                    {
                                        string name = reader["Name"].ToString();
                                        int count = Convert.ToInt32(reader["Count"]);
                                        items.Add($"{count} x {name}");
                                    }
                                    itemsSummary = string.Join(", ", items);
                                }
                            }
                        }
                        UserLogger.Log("Delete Sale", $"Customer: {customerName}, Items: {itemsSummary}, Total: {total}");

                        using (var connection = new MySqlConnection(Data.ConnectionString))
                        {
                            connection.Open();
                            // Delete items first (foreign key constraint)
                            string deleteItemsQuery = "DELETE FROM Item WHERE Customer_ID = @Customer_ID";
                            using (var deleteItemsCmd = new MySqlCommand(deleteItemsQuery, connection))
                            {
                                deleteItemsCmd.Parameters.AddWithValue("@Customer_ID", customerId);
                                deleteItemsCmd.ExecuteNonQuery();
                            }
                            // Delete customer
                            string deleteCustomerQuery = "DELETE FROM Customer WHERE ID = @ID";
                            using (var deleteCustomerCmd = new MySqlCommand(deleteCustomerQuery, connection))
                            {
                                deleteCustomerCmd.Parameters.AddWithValue("@ID", customerId);
                                deleteCustomerCmd.ExecuteNonQuery();
                            }
                        }
                        MessageBox.Show("Sale deleted successfully.", "Deleted", MessageBoxButton.OK, MessageBoxImage.Information);
                        LoadCustomerData();
                    }
                    catch (MySqlException ex)
                    {
                        MessageBox.Show($"Error deleting sale: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            else
            {
                MessageBox.Show("Failed to retrieve customer ID.", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        // Export to CSV
        private void ExportCsv_Click(object sender, RoutedEventArgs e)
        {
            if (!SessionManager.HasPermission("data_export"))
            {
                MessageBox.Show("You do not have permission to export data.", "Access Denied", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            try
            {
                SaveFileDialog dlg = new SaveFileDialog();
                dlg.Filter = "CSV files (*.csv)|*.csv";
                dlg.FileName = "SalesData.csv";
                if (dlg.ShowDialog() == true)
                {
                    using (var writer = new StreamWriter(dlg.FileName))
                    {
                        // Write header
                        writer.WriteLine("Date,Name,Contact No,Address,Items,Total Price");
                        // Export all data, not just current page
                        foreach (SalesRow sale in filteredSalesRows) // Changed to filteredSalesRows
                        {
                            // Clean up the data for CSV (remove currency symbol and format properly)
                            string totalPrice = sale.TotalPrice.ToString().Replace("₱", "").Replace(",", "");
                            string date = sale.Date; // Use the formatted string
                            string name = sale.Name.ToString().Replace(",", ";"); // Replace commas in names to avoid CSV issues
                            string contactNo = sale.ContactNo.ToString();
                            string address = sale.Address.ToString().Replace(",", ";"); // Replace commas in addresses
                            string items = sale.Items.ToString().Replace(",", ";"); // Replace commas in items
                            writer.WriteLine($"{date},{name},{contactNo},{address},{items},{totalPrice}");
                        }
                    }
                    MessageBox.Show("Sales data exported to CSV successfully!", "Export", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error exporting to CSV: {ex.Message}", "Export Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
