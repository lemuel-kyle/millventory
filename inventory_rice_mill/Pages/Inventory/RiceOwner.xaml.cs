using MySql.Data.MySqlClient;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Collections.ObjectModel;
using System.Windows.Navigation;
using System.Collections.Generic;
using System.Linq;
using inventory_rice_mill.Pages;
using System.Windows.Media;

namespace inventory_rice_mill.Pages.Inventory
{
    public partial class RiceOwner : Page
    {
        private bool showOldestDateColumn = false;
        private bool showDateMode = false;
        private bool showAllRecords = false;
        private int currentPage = 1;
        private int pageSize = 10;
        private int totalRows = 0;
        private int totalPages = 1;

        public class RiceEntry
        {
            public int ID { get; set; }
            public string Date { get; set; }
            public string DisplayDate => DateTime.TryParse(Date, out var dt) ? dt.ToString("MMMM dd, yyyy") : Date;
            public string Variant { get; set; }
            public string Type { get; set; }
            public string RiceSackName { get; set; }
            public string GrainLength { get; set; }
            public double Weight { get; set; }
            public int Quantity { get; set; }
            public double LooseRiceKg { get; set; }
            public Visibility CanEdit => SessionManager.HasPermission("rice_edit") ? Visibility.Visible : Visibility.Collapsed;
            public Visibility CanDelete => SessionManager.HasPermission("rice_delete") ? Visibility.Visible : Visibility.Collapsed;
        }
        private ObservableCollection<RiceEntry> riceEntries = new ObservableCollection<RiceEntry>();

        public RiceOwner()
        {
            InitializeComponent();
            PopulateFilterDropdowns();
            RiceDataGrid.ItemsSource = riceEntries;
            // LoadTableRows will be called after initialization is complete
            // Hide Add button if user lacks rice_input permission
            if (this.FindName("AddButton") is Button addBtn)
                addBtn.Visibility = SessionManager.HasPermission("rice_input") ? Visibility.Visible : Visibility.Collapsed;

            // Hide Export button if user lacks data_export permission
            if (this.FindName("ExportCsvButton") is Button exportBtn)
                exportBtn.Visibility = SessionManager.HasPermission("data_export") ? Visibility.Visible : Visibility.Collapsed;
        }

        private List<string> allVarieties = new List<string>(); // Store all varieties for search

        private bool isInitializing = true; // Flag to prevent filter updates during initialization

        private void PopulateFilterDropdowns()
        {
            try
            {
                // Variant
                VariantFilterBox.Items.Clear();
                VariantFilterBox.Items.Add("All");
                // Rice Sack Name
                RiceSackNameFilterBox.Items.Clear();
                RiceSackNameFilterBox.Items.Add("All");
                // Weight
                WeightFilterBox.Items.Clear();
                WeightFilterBox.Items.Add("All");
                WeightFilterBox.Items.Add("5");
                WeightFilterBox.Items.Add("10");
                WeightFilterBox.Items.Add("15");
                WeightFilterBox.Items.Add("25");
                WeightFilterBox.Items.Add("50");
                // Rice Type (sacked vs bulk)
                RiceTypeFilterBox.Items.Clear();
                RiceTypeFilterBox.Items.Add("All Rice");
                RiceTypeFilterBox.Items.Add("Sacked Rice Only");
                RiceTypeFilterBox.Items.Add("Bulk Rice Only");
                // Source (milled vs purchased)
                SourceFilterBox.Items.Clear();
                SourceFilterBox.Items.Add("All Sources");
                SourceFilterBox.Items.Add("Milled Only");
                SourceFilterBox.Items.Add("Purchased Only");
                using (MySqlConnection connection = new MySqlConnection(Data.ConnectionString))
                {
                    connection.Open();
                    // Variants
                    string queryVariant = "SELECT DISTINCT Variant FROM rice ORDER BY Variant";
                    using (var cmd = new MySqlCommand(queryVariant, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string variant = reader["Variant"].ToString();
                            VariantFilterBox.Items.Add(variant);
                            allVarieties.Add(variant); // Store for search functionality
                        }
                    }
                    // Rice Sack Names
                    string querySack = "SELECT DISTINCT RiceSackName FROM rice ORDER BY RiceSackName";
                    using (var cmd = new MySqlCommand(querySack, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                            RiceSackNameFilterBox.Items.Add(reader["RiceSackName"].ToString());
                    }
                    connection.Close();
                }
                VariantFilterBox.SelectedIndex = 0;
                RiceSackNameFilterBox.SelectedIndex = 0;
                WeightFilterBox.SelectedIndex = 0;
                RiceTypeFilterBox.SelectedIndex = 0;
                SourceFilterBox.SelectedIndex = 0;
                
                // Only update display after initialization is complete
                isInitializing = false;
                UpdateActiveFiltersDisplay();
                LoadTableRows(); // Load data after initialization is complete
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in PopulateFilterDropdowns: {ex.Message}");
                isInitializing = false;
            }
        }

        private void LoadTableRows(int? page = null)
        {
            try
            {
                // Check if controls are initialized
                if (VariantFilterBox == null || RiceSackNameFilterBox == null || 
                    WeightFilterBox == null || RiceTypeFilterBox == null || 
                    SourceFilterBox == null ||
                    LowStockToggle == null || StartDatePicker == null || 
                    EndDatePicker == null)
                {
                    return; // Exit if controls aren't ready
                }

                riceEntries.Clear();
                // Gather filter values
                string selectedVariant = VariantFilterBox.SelectedItem?.ToString();
                string selectedSackName = RiceSackNameFilterBox.SelectedItem?.ToString();
                string selectedWeight = WeightFilterBox.SelectedItem?.ToString();
                string selectedRiceType = RiceTypeFilterBox.SelectedItem?.ToString();
                string selectedSource   = SourceFilterBox.SelectedItem?.ToString();
                string varietySearchText = VarietySearchBox?.Text?.Trim() ?? "";
                bool lowStock = LowStockToggle.IsChecked == true;
                int lowStockThreshold = 10;
                DateTime? start = StartDatePicker.SelectedDate;
                DateTime? end = EndDatePicker.SelectedDate;
                int pageNumber = page ?? currentPage;
                int offset = (pageNumber - 1) * pageSize;

                using (MySqlConnection connection = new MySqlConnection(Data.ConnectionString))
                {
                    connection.Open();
                    if (showAllRecords)
                    {
                        // Show all individual records with pagination
                        string countQuery = "SELECT COUNT(*) FROM rice WHERE 1=1";
                        string query = "SELECT ID, Date, Variant, Type, RiceSackName, GrainLength, Weight, Quantity, LooseRiceKg FROM rice WHERE 1=1";
                        
                        // Add filters to both queries
                        if (!string.IsNullOrEmpty(varietySearchText))
                        {
                            countQuery += " AND Variant LIKE @VariantSearch";
                            query += " AND Variant LIKE @VariantSearch";
                        }
                        else if (!string.IsNullOrEmpty(selectedVariant) && selectedVariant != "All")
                        {
                            countQuery += " AND Variant = @Variant";
                            query += " AND Variant = @Variant";
                        }
                        if (!string.IsNullOrEmpty(selectedSackName) && selectedSackName != "All")
                        {
                            countQuery += " AND RiceSackName = @RiceSackName";
                            query += " AND RiceSackName = @RiceSackName";
                        }
                        if (!string.IsNullOrEmpty(selectedWeight) && selectedWeight != "All")
                        {
                            countQuery += " AND Weight = @Weight";
                            query += " AND Weight = @Weight";
                        }
                        
                        // Add Rice Type filter
                        if (!string.IsNullOrEmpty(selectedRiceType) && selectedRiceType != "All Rice")
                        {
                            if (selectedRiceType == "Sacked Rice Only")
                            {
                                countQuery += " AND Weight > 0";
                                query += " AND Weight > 0";
                            }
                            else if (selectedRiceType == "Bulk Rice Only")
                            {
                                countQuery += " AND LooseRiceKg > 0";
                                query += " AND LooseRiceKg > 0";
                            }
                        }
                        // Add Source filter (Milled vs Purchased)
                        if (!string.IsNullOrEmpty(selectedSource) && selectedSource != "All Sources")
                        {
                            if (selectedSource == "Milled Only")
                            {
                                countQuery += " AND Source = 'Milled'";
                                query += " AND Source = 'Milled'";
                            }
                            else if (selectedSource == "Purchased Only")
                            {
                                countQuery += " AND Source = 'Purchased'";
                                query += " AND Source = 'Purchased'";
                            }
                        }
                        
                        if (start.HasValue)
                        {
                            countQuery += " AND Date >= @StartDate";
                            query += " AND Date >= @StartDate";
                        }
                        if (end.HasValue)
                        {
                            countQuery += " AND Date <= @EndDate";
                            query += " AND Date <= @EndDate";
                        }
                        if (lowStock)
                        {
                            countQuery += " AND Quantity <= @LowStockThreshold";
                            query += " AND Quantity <= @LowStockThreshold";
                        }

                        // Get total count
                        using (var countCmd = new MySqlCommand(countQuery, connection))
                        {
                            if (!string.IsNullOrEmpty(varietySearchText))
                                countCmd.Parameters.AddWithValue("@VariantSearch", "%" + varietySearchText + "%");
                            else if (!string.IsNullOrEmpty(selectedVariant) && selectedVariant != "All")
                                countCmd.Parameters.AddWithValue("@Variant", selectedVariant);
                            if (!string.IsNullOrEmpty(selectedSackName) && selectedSackName != "All")
                                countCmd.Parameters.AddWithValue("@RiceSackName", selectedSackName);
                            if (!string.IsNullOrEmpty(selectedWeight) && selectedWeight != "All")
                                countCmd.Parameters.AddWithValue("@Weight", selectedWeight);
                            if (start.HasValue)
                                countCmd.Parameters.AddWithValue("@StartDate", start.Value.ToString("yyyy-MM-dd"));
                            if (end.HasValue)
                                countCmd.Parameters.AddWithValue("@EndDate", end.Value.ToString("yyyy-MM-dd"));
                            if (lowStock)
                                countCmd.Parameters.AddWithValue("@LowStockThreshold", lowStockThreshold);
                            
                            totalRows = Convert.ToInt32(countCmd.ExecuteScalar());
                        }

                        totalPages = (int)Math.Ceiling((double)totalRows / pageSize);
                        if (totalPages == 0) totalPages = 1;
                        if (pageNumber > totalPages) pageNumber = totalPages;
                        currentPage = pageNumber;

                        query += " ORDER BY Date DESC, Variant, Type, RiceSackName, GrainLength, Weight";
                        query += " LIMIT @PageSize OFFSET @Offset";

                        using (var cmd = new MySqlCommand(query, connection))
                        {
                            if (!string.IsNullOrEmpty(varietySearchText))
                                cmd.Parameters.AddWithValue("@VariantSearch", "%" + varietySearchText + "%");
                            else if (!string.IsNullOrEmpty(selectedVariant) && selectedVariant != "All")
                                cmd.Parameters.AddWithValue("@Variant", selectedVariant);
                            if (!string.IsNullOrEmpty(selectedSackName) && selectedSackName != "All")
                                cmd.Parameters.AddWithValue("@RiceSackName", selectedSackName);
                            if (!string.IsNullOrEmpty(selectedWeight) && selectedWeight != "All")
                                cmd.Parameters.AddWithValue("@Weight", selectedWeight);
                            if (start.HasValue)
                                cmd.Parameters.AddWithValue("@StartDate", start.Value.ToString("yyyy-MM-dd"));
                            if (end.HasValue)
                                cmd.Parameters.AddWithValue("@EndDate", end.Value.ToString("yyyy-MM-dd"));
                            if (lowStock)
                                cmd.Parameters.AddWithValue("@LowStockThreshold", lowStockThreshold);
                            cmd.Parameters.AddWithValue("@PageSize", pageSize);
                            cmd.Parameters.AddWithValue("@Offset", offset);

                            using (var reader = cmd.ExecuteReader())
                            {
                                while (reader.Read())
                                {
                                    riceEntries.Add(new RiceEntry
                                    {
                                        ID = reader["ID"] != DBNull.Value ? Convert.ToInt32(reader["ID"]) : 0,
                                        Date = reader["Date"].ToString(),
                                        Variant = reader["Variant"].ToString(),
                                        Type = reader["Type"].ToString(),
                                        RiceSackName = reader["RiceSackName"].ToString(),
                                        GrainLength = reader["GrainLength"].ToString(),
                                        Weight = reader["Weight"] != DBNull.Value ? Convert.ToDouble(reader["Weight"]) : 0,
                                        Quantity = reader["Quantity"] != DBNull.Value ? Convert.ToInt32(reader["Quantity"]) : 0,
                                        LooseRiceKg = reader["LooseRiceKg"] != DBNull.Value ? Convert.ToDouble(reader["LooseRiceKg"]) : 0
                                    });
                                }
                            }
                        }
                    }
                    else
                    {
                        // Grouped view - get all entries first, then apply pagination in C#
                        var allEntries = new List<RiceEntry>();
                        
                        string groupBy, selectCols, bulkGroupBy, bulkSelectCols;
                        if (!showDateMode)
                        {
                            selectCols = "Variant, Type, RiceSackName, GrainLength, Weight, SUM(Quantity) AS TotalSacks";
                            groupBy = "GROUP BY Variant, Type, RiceSackName, GrainLength, Weight";
                            bulkSelectCols = "Variant, Type, RiceSackName, GrainLength, SUM(LooseRiceKg) AS BulkWeight";
                            bulkGroupBy = "GROUP BY Variant, Type, RiceSackName, GrainLength";
                        }
                        else
                        {
                            selectCols = "Date, Variant, Type, RiceSackName, GrainLength, Weight, SUM(Quantity) AS TotalSacks";
                            groupBy = "GROUP BY Date, Variant, Type, RiceSackName, GrainLength, Weight";
                            bulkSelectCols = "Date, Variant, Type, RiceSackName, GrainLength, SUM(LooseRiceKg) AS BulkWeight";
                            bulkGroupBy = "GROUP BY Date, Variant, Type, RiceSackName, GrainLength";
                        }
                        
                        // Sacked rice - only if not filtering for bulk rice only
                        if (string.IsNullOrEmpty(selectedRiceType) || selectedRiceType == "All Rice" || selectedRiceType == "Sacked Rice Only")
                        {
                            string query = $"SELECT {selectCols} FROM rice WHERE Weight > 0";
                            if (!string.IsNullOrEmpty(varietySearchText))
                                query += " AND Variant LIKE @VariantSearch";
                            else if (!string.IsNullOrEmpty(selectedVariant) && selectedVariant != "All")
                                query += " AND Variant = @Variant";
                            if (!string.IsNullOrEmpty(selectedSackName) && selectedSackName != "All")
                                query += " AND RiceSackName = @RiceSackName";
                            if (!string.IsNullOrEmpty(selectedSource) && selectedSource != "All Sources")
                            {
                                if (selectedSource == "Milled Only")
                                    query += " AND Source = 'Milled'";
                                else if (selectedSource == "Purchased Only")
                                    query += " AND Source = 'Purchased'";
                            }
                            if (!string.IsNullOrEmpty(selectedWeight) && selectedWeight != "All")
                                query += " AND Weight = @Weight";
                            if (start.HasValue)
                                query += " AND Date >= @StartDate";
                            if (end.HasValue)
                                query += " AND Date <= @EndDate";
                            if (lowStock)
                                query += " AND Quantity <= @LowStockThreshold";
                            query += $" {groupBy} ORDER BY {(showDateMode ? "Date DESC," : "")} Variant, Type, RiceSackName, GrainLength, Weight";
                            
                            using (var cmd = new MySqlCommand(query, connection))
                            {
                                if (!string.IsNullOrEmpty(varietySearchText))
                                    cmd.Parameters.AddWithValue("@VariantSearch", "%" + varietySearchText + "%");
                                else if (!string.IsNullOrEmpty(selectedVariant) && selectedVariant != "All")
                                    cmd.Parameters.AddWithValue("@Variant", selectedVariant);
                                if (!string.IsNullOrEmpty(selectedSackName) && selectedSackName != "All")
                                    cmd.Parameters.AddWithValue("@RiceSackName", selectedSackName);
                                if (!string.IsNullOrEmpty(selectedWeight) && selectedWeight != "All")
                                    cmd.Parameters.AddWithValue("@Weight", selectedWeight);
                                if (start.HasValue)
                                    cmd.Parameters.AddWithValue("@StartDate", start.Value.ToString("yyyy-MM-dd"));
                                if (end.HasValue)
                                    cmd.Parameters.AddWithValue("@EndDate", end.Value.ToString("yyyy-MM-dd"));
                                if (lowStock)
                                    cmd.Parameters.AddWithValue("@LowStockThreshold", lowStockThreshold);
                                
                                using (var reader = cmd.ExecuteReader())
                                {
                                    while (reader.Read())
                                    {
                                        allEntries.Add(new RiceEntry
                                        {
                                            Date = showDateMode ? reader["Date"].ToString() : null,
                                            Variant = reader["Variant"].ToString(),
                                            Type = reader["Type"].ToString(),
                                            RiceSackName = reader["RiceSackName"].ToString(),
                                            GrainLength = reader["GrainLength"].ToString(),
                                            Weight = reader["Weight"] != DBNull.Value ? Convert.ToDouble(reader["Weight"]) : 0,
                                            Quantity = reader["TotalSacks"] != DBNull.Value ? Convert.ToInt32(reader["TotalSacks"]) : 0,
                                            LooseRiceKg = 0
                                        });
                                    }
                                }
                            }
                        }
                        
                        // Bulk rice - only if not filtering for sacked rice only
                        if (string.IsNullOrEmpty(selectedRiceType) || selectedRiceType == "All Rice" || selectedRiceType == "Bulk Rice Only")
                        {
                            string queryBulk = $"SELECT {bulkSelectCols} FROM rice WHERE LooseRiceKg > 0";
                            if (!string.IsNullOrEmpty(varietySearchText))
                                queryBulk += " AND Variant LIKE @VariantSearch";
                            else if (!string.IsNullOrEmpty(selectedVariant) && selectedVariant != "All")
                                queryBulk += " AND Variant = @Variant";
                            if (!string.IsNullOrEmpty(selectedSackName) && selectedSackName != "All")
                                queryBulk += " AND RiceSackName = @RiceSackName";
                            if (!string.IsNullOrEmpty(selectedSource) && selectedSource != "All Sources")
                            {
                                if (selectedSource == "Milled Only")
                                    queryBulk += " AND Source = 'Milled'";
                                else if (selectedSource == "Purchased Only")
                                    queryBulk += " AND Source = 'Purchased'";
                            }
                            if (start.HasValue)
                                queryBulk += " AND Date >= @StartDate";
                            if (end.HasValue)
                                queryBulk += " AND Date <= @EndDate";
                            queryBulk += $" {bulkGroupBy} ORDER BY {(showDateMode ? "Date DESC," : "")} Variant, Type, RiceSackName, GrainLength";
                            
                            using (var cmd = new MySqlCommand(queryBulk, connection))
                            {
                                if (!string.IsNullOrEmpty(varietySearchText))
                                    cmd.Parameters.AddWithValue("@VariantSearch", "%" + varietySearchText + "%");
                                else if (!string.IsNullOrEmpty(selectedVariant) && selectedVariant != "All")
                                    cmd.Parameters.AddWithValue("@Variant", selectedVariant);
                                if (!string.IsNullOrEmpty(selectedSackName) && selectedSackName != "All")
                                    cmd.Parameters.AddWithValue("@RiceSackName", selectedSackName);
                                if (start.HasValue)
                                    cmd.Parameters.AddWithValue("@StartDate", start.Value.ToString("yyyy-MM-dd"));
                                if (end.HasValue)
                                    cmd.Parameters.AddWithValue("@EndDate", end.Value.ToString("yyyy-MM-dd"));
                                
                                using (var reader = cmd.ExecuteReader())
                                {
                                    while (reader.Read())
                                    {
                                        allEntries.Add(new RiceEntry
                                        {
                                            Date = showDateMode ? reader["Date"].ToString() : null,
                                            Variant = reader["Variant"].ToString() + " (Bulk)",
                                            Type = reader["Type"].ToString(),
                                            RiceSackName = reader["RiceSackName"].ToString(),
                                            GrainLength = reader["GrainLength"].ToString(),
                                            Weight = 0,
                                            Quantity = 0,
                                            LooseRiceKg = reader[showDateMode ? "BulkWeight" : "BulkWeight"] != DBNull.Value ? Convert.ToDouble(reader["BulkWeight"]) : 0
                                        });
                                    }
                                }
                            }
                        }
                        
                        // Apply pagination in C#
                        totalRows = allEntries.Count;
                        totalPages = (int)Math.Ceiling((double)totalRows / pageSize);
                        if (totalPages == 0) totalPages = 1;
                        if (pageNumber > totalPages) pageNumber = totalPages;
                        currentPage = pageNumber;
                        
                        foreach (var entry in allEntries.Skip((currentPage - 1) * pageSize).Take(pageSize))
                            riceEntries.Add(entry);
                    }
                }
                
                // Toggle Date column visibility
                if (RiceDataGrid.Columns.Count > 0)
                {
                    var dateCol = RiceDataGrid.Columns[0];
                    dateCol.Visibility = showDateMode || showAllRecords ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed;
                }
                
                UpdatePaginationUI();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading rice data: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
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

        private Border CreateCell(string content, int column)
        {
            var cell = new Border
            {
                BorderBrush = System.Windows.Media.Brushes.Black,
                BorderThickness = new Thickness(0.5),
                Padding = new Thickness(2, 5, 2, 5),
                Child = new TextBlock
                {
                    Text = content,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                }
            };
            Grid.SetColumn(cell, column);
            return cell;
        }

        private Border CreateActionsCell(int column, int id, string variant = "", double weight = 0)
        {
            var actionsCell = new Border
            {
                BorderBrush = System.Windows.Media.Brushes.Black,
                BorderThickness = new Thickness(0.5),
                Padding = new Thickness(2, 5, 2, 5),
                MinWidth = 100
            };
            var stackPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            var editButton = new Button { Content = "Edit", Width = 60, Margin = new Thickness(2) };
            var deleteButton = new Button { Content = "Delete", Width = 60, Margin = new Thickness(2) };
            editButton.Click += EditButton_Click;
            editButton.Tag = id;
            deleteButton.Click += DeleteButton_Click;
            deleteButton.Tag = id;
            
            // Hide Edit/Delete buttons if user doesn't have permission
            editButton.Visibility = SessionManager.HasPermission("rice_edit") ? Visibility.Visible : Visibility.Collapsed;
            deleteButton.Visibility = SessionManager.HasPermission("rice_delete") ? Visibility.Visible : Visibility.Collapsed;
            
            if (!showAllRecords)
            {
                editButton.IsEnabled = false;
                deleteButton.IsEnabled = false;
                editButton.ToolTip = "Edit is only available in Show All Records view.";
                deleteButton.ToolTip = "Delete is only available in Show All Records view.";
            }
            stackPanel.Children.Add(editButton);
            stackPanel.Children.Add(deleteButton);
            actionsCell.Child = stackPanel;
            Grid.SetColumn(actionsCell, column);
            return actionsCell;
        }

        private void ViewGroupedRow_Click(object sender, RoutedEventArgs e, string variant, double weight)
        {
            MessageBox.Show($"View all entries for {variant}{(weight > 0 ? $" ({weight}kg)" : " (Loose Rice)")}");
            // Optionally, navigate to a detail page or modal listing all entries for this group
        }
        private void EditGroupedRow_Click(object sender, RoutedEventArgs e, string variant, double weight)
        {
            MessageBox.Show($"Edit all entries for {variant}{(weight > 0 ? $" ({weight}kg)" : " (Loose Rice)")}");
            // Optionally, open a modal to edit all entries in this group
        }
        private void DeleteGroupedRow_Click(object sender, RoutedEventArgs e, string variant, double weight)
        {
            var result = MessageBox.Show($"Are you sure you want to delete all {(weight > 0 ? $"sacks of {variant} ({weight}kg)" : $"loose rice for {variant}")}?", "Delete Confirmation", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (result == MessageBoxResult.Yes)
            {
                using (MySqlConnection connection = new MySqlConnection(Data.ConnectionString))
                {
                    try
                    {
                        connection.Open();
                        string query;
                        if (weight > 0)
                            query = "DELETE FROM rice WHERE Variant = @Variant AND Weight = @Weight";
                        else
                            query = "UPDATE rice SET LooseRiceKg = 0 WHERE Variant = @Variant";
                        MySqlCommand command = new MySqlCommand(query, connection);
                        command.Parameters.AddWithValue("@Variant", variant);
                        if (weight > 0)
                            command.Parameters.AddWithValue("@Weight", weight);
                        command.ExecuteNonQuery();
                        MessageBox.Show($"All matching entries deleted!");
                        connection.Close();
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
                }
            }
        }

        // Handler for 'View Oldest Date' button
        private void ViewOldestDate_Click(object sender, RoutedEventArgs e, string variant, double weight)
        {
            string oldestDate = GetOldestDateForGroup(variant, weight);
            if (!string.IsNullOrEmpty(oldestDate))
            {
                MessageBox.Show($"Oldest date for {(weight > 0 ? $"{variant} ({weight}kg)" : $"{variant} (Loose Rice)")}:\n{oldestDate}", "Oldest Batch Date", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                MessageBox.Show("No date found for this group.", "Oldest Batch Date", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        // Helper to get oldest date for a group
        private string GetOldestDateForGroup(string variant, double weight)
        {
            using (var connection = new MySqlConnection(Data.ConnectionString))
            {
                try
                {
                    connection.Open();
                    string query;
                    if (weight > 0)
                        query = "SELECT MIN(Date) FROM rice WHERE Variant = @Variant AND Weight = @Weight";
                    else
                        query = "SELECT MIN(Date) FROM rice WHERE Variant = @Variant AND LooseRiceKg > 0";
                    using (var cmd = new MySqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@Variant", variant);
                        if (weight > 0)
                            cmd.Parameters.AddWithValue("@Weight", weight);
                        var result = cmd.ExecuteScalar();
                        if (result != DBNull.Value && result != null)
                        {
                            DateTime dt;
                            if (DateTime.TryParse(result.ToString(), out dt))
                                return dt.ToString("dd/MM/yyyy");
                            else
                                return result.ToString();
                        }
                    }
                }
                catch { }
            }
            return "";
        }

        // Apply filter method (now called automatically by real-time events)
        private void ApplyFilters()
        {
            currentPage = 1; // Reset to first page when applying filters
            LoadTableRows();
            UpdateActiveFiltersDisplay();
        }

        private void ResetRiceFilters_Click(object sender, RoutedEventArgs e)
        {
            // Reset all filters
            VariantFilterBox.SelectedIndex = 0;
            RiceSackNameFilterBox.SelectedIndex = 0;
            WeightFilterBox.SelectedIndex = 0;
            RiceTypeFilterBox.SelectedIndex = 0;
            SourceFilterBox.SelectedIndex = 0;
            StartDatePicker.SelectedDate = null;
            EndDatePicker.SelectedDate = null;
            LowStockToggle.IsChecked = false;
            VarietySearchBox.Text = ""; // Clear variety search
            SourceFilterBox.SelectedIndex = 0;
            
            // The individual event handlers will automatically call LoadTableRows and UpdateActiveFiltersDisplay
        }

        private void ShowOldestDate_Click(object sender, RoutedEventArgs e)
        {
            showOldestDateColumn = !showOldestDateColumn;
            LoadTableRows();
        }

        private void ShowDate_Click(object sender, RoutedEventArgs e)
        {
            showAllRecords = !showAllRecords;
            
            // Update button styling to show current state
            if (showAllRecords)
            {
                ShowAllRecordsButton.Style = (Style)FindResource("PrimaryButtonStyle");
                ShowAllRecordsButton.Content = "Show Grouped View";
            }
            else
            {
                ShowAllRecordsButton.Style = (Style)FindResource("SecondaryButtonStyle");
                ShowAllRecordsButton.Content = "Show All Records";
            }
            
            LoadTableRows();
        }

        // Helper to get total bulk rice weight for a variant
        private double GetBulkTotalWeight(string variant, string typeFilter, DateTime? startDate, DateTime? endDate)
        {
            double total = 0;
            using (var connection = new MySqlConnection(Data.ConnectionString))
            {
                try
                {
                    connection.Open();
                    string query = "SELECT SUM(LooseRiceKg) FROM rice WHERE Variant = @Variant";
                    if (!string.IsNullOrEmpty(typeFilter) && typeFilter != "All")
                        query += " AND Type = @Type";
                    if (startDate.HasValue)
                        query += " AND Date >= @StartDate";
                    if (endDate.HasValue)
                        query += " AND Date <= @EndDate";
                    using (var cmd = new MySqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@Variant", variant);
                        if (!string.IsNullOrEmpty(typeFilter) && typeFilter != "All")
                            cmd.Parameters.AddWithValue("@Type", typeFilter);
                        if (startDate.HasValue)
                            cmd.Parameters.AddWithValue("@StartDate", startDate.Value.ToString("yyyy-MM-dd"));
                        if (endDate.HasValue)
                            cmd.Parameters.AddWithValue("@EndDate", endDate.Value.ToString("yyyy-MM-dd"));
                        var result = cmd.ExecuteScalar();
                        if (result != DBNull.Value && result != null)
                            total = Convert.ToDouble(result);
                    }
                }
                catch { }
            }
            return total;
        }

        // Helper to get total bulk rice weight for a variant on a specific date
        private double GetBulkTotalWeightByDate(string variant, string date, string typeFilter)
        {
            double total = 0;
            using (var connection = new MySqlConnection(Data.ConnectionString))
            {
                try
                {
                    connection.Open();
                    string query = "SELECT SUM(LooseRiceKg) FROM rice WHERE Variant = @Variant AND Date = @Date";
                    if (!string.IsNullOrEmpty(typeFilter) && typeFilter != "All")
                        query += " AND Type = @Type";
                    using (var cmd = new MySqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@Variant", variant);
                        cmd.Parameters.AddWithValue("@Date", date);
                        if (!string.IsNullOrEmpty(typeFilter) && typeFilter != "All")
                            cmd.Parameters.AddWithValue("@Type", typeFilter);
                        var result = cmd.ExecuteScalar();
                        if (result != DBNull.Value && result != null)
                            total = Convert.ToDouble(result);
                    }
                }
                catch { }
            }
            return total;
        }

        // Add stubs for DataGrid action buttons
        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
            if (!showAllRecords)
            {
                MessageBox.Show("Edit is only available in Show All Records view.", "Action Not Allowed", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            if (!SessionManager.HasPermission("rice_edit"))
            {
                MessageBox.Show("You do not have permission to edit rice records.");
                return;
            }
            var button = sender as Button;
            if (button != null && int.TryParse(button.Tag.ToString(), out int id))
            {
                var editModal = new RiceComponents.EditModal(id);
                editModal.Owner = Window.GetWindow(this);
                if (editModal.ShowDialog() == true)
                {
                    LoadTableRows();
                }
            }
        }
        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (!showAllRecords)
            {
                MessageBox.Show("Delete is only available in Show All Records view.", "Action Not Allowed", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            if (!SessionManager.HasPermission("rice_delete"))
            {
                MessageBox.Show("You do not have permission to delete rice records.");
                return;
            }
            var button = sender as Button;
            if (button != null && int.TryParse(button.Tag.ToString(), out int id))
            {
                var result = MessageBox.Show("Are you sure you want to delete this rice entry? This action cannot be undone.", "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (result == MessageBoxResult.Yes)
                {
                    var riceDetails = "";
                    string riceSource = null;
                    string riceDate = null;
                    string riceVariant = null;
                    string riceWeight = null;
                    string riceSackName = null;
                    using (var detailConn = new MySqlConnection(Data.ConnectionString))
                    {
                        detailConn.Open();
                        string detailQuery = "SELECT Variant, Weight, RiceSackName, Source, Date FROM rice WHERE ID = @ID";
                        using (var detailCmd = new MySqlCommand(detailQuery, detailConn))
                        {
                            detailCmd.Parameters.AddWithValue("@ID", id);
                            using (var reader = detailCmd.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    riceDetails = $"ID: {id}, Variant: {reader["Variant"]}, Weight: {reader["Weight"]}kg, Rice Sack Name: {reader["RiceSackName"]}";
                                    riceSource = reader["Source"].ToString();
                                    riceDate = reader["Date"].ToString();
                                    riceVariant = reader["Variant"].ToString();
                                    riceWeight = reader["Weight"].ToString();
                                    riceSackName = reader["RiceSackName"].ToString();
                                }
                                else
                                {
                                    riceDetails = $"ID: {id} (details not found)";
                                }
                            }
                        }
                    }
                    using (var connection = new MySqlConnection(Data.ConnectionString))
                    {
                        try
                        {
                            connection.Open();
                            // If milled, also delete from milling and restore palay
                            if (riceSource == "Milled")
                            {
                                // Find the milling record
                                int palayId = -1, millingQty = 0;
                                double inputWeight = 0;
                                string millingQuery = "SELECT * FROM milling WHERE Date = @Date AND RiceSackName = @RiceSackName LIMIT 1";
                                using (var millingCmd = new MySqlCommand(millingQuery, connection))
                                {
                                    millingCmd.Parameters.AddWithValue("@Date", riceDate);
                                    millingCmd.Parameters.AddWithValue("@RiceSackName", riceSackName);
                                    using (var reader = millingCmd.ExecuteReader())
                                    {
                                        if (reader.Read())
                                        {
                                            palayId = Convert.ToInt32(reader["PalayID"]);
                                            inputWeight = Convert.ToDouble(reader["InputWeight"]);
                                            millingQty = Convert.ToInt32(reader["Quantity"]);
                                        }
                                    }
                                }
                                // Restore palay inventory
                                if (palayId > 0)
                                {
                                    string restorePalay = "UPDATE palay SET TotalWeight = TotalWeight + @InputWeight, Quantity = Quantity + @MillingQty WHERE ID = @PalayID";
                                    using (var restoreCmd = new MySqlCommand(restorePalay, connection))
                                    {
                                        restoreCmd.Parameters.AddWithValue("@InputWeight", inputWeight);
                                        restoreCmd.Parameters.AddWithValue("@MillingQty", millingQty);
                                        restoreCmd.Parameters.AddWithValue("@PalayID", palayId);
                                        restoreCmd.ExecuteNonQuery();
                                    }
                                }
                                // Delete milling record
                                string deleteMilling = "DELETE FROM milling WHERE Date = @Date AND RiceSackName = @RiceSackName LIMIT 1";
                                using (var delCmd = new MySqlCommand(deleteMilling, connection))
                                {
                                    delCmd.Parameters.AddWithValue("@Date", riceDate);
                                    delCmd.Parameters.AddWithValue("@RiceSackName", riceSackName);
                                    delCmd.ExecuteNonQuery();
                                }
                            }
                            // Delete rice record
                            string query = "DELETE FROM rice WHERE ID = @ID";
                            using (var cmd = new MySqlCommand(query, connection))
                            {
                                cmd.Parameters.AddWithValue("@ID", id);
                                cmd.ExecuteNonQuery();
                            }
                            MessageBox.Show("Rice entry deleted successfully.", "Deleted", MessageBoxButton.OK, MessageBoxImage.Information);
                            UserLogger.Log("Delete Rice", $"Deleted Rice - {riceDetails}");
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
                    }
                }
            }
        }

        // Handler for View Details button
        private void ViewDetailsButton_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var entry = button?.Tag as RiceEntry;
            if (entry == null) return;
            // Open modal dialog with details for this group
            var modal = new RiceComponents.ViewDetailsModal(entry, showDateMode);
            modal.Owner = Window.GetWindow(this);
            modal.ShowDialog();
        }

        // Export to CSV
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
                FileName = "RiceInventory.csv"
            };
            if (dialog.ShowDialog() == true)
            {
                using (var writer = new System.IO.StreamWriter(dialog.FileName))
                {
                    // Write header
                    writer.WriteLine("Date,Variant,Type,Rice Sack Name,Grain Length,Weight per Sack,Quantity,Bulk Rice Weight");
                    // Export all filtered data (not just current page)
                    foreach (var entry in GetAllFilteredRiceEntries())
                    {
                        writer.WriteLine($"{entry.Date},{entry.Variant},{entry.Type},{entry.RiceSackName},{entry.GrainLength},{entry.Weight},{entry.Quantity},{entry.LooseRiceKg}");
                    }
                }
                MessageBox.Show("Exported to CSV successfully.");
            }
        }

        // Helper to get all filtered rice entries (not just current page)
        private IEnumerable<RiceEntry> GetAllFilteredRiceEntries()
        {
            // Re-run the filter logic without pagination
            string selectedVariant = VariantFilterBox.SelectedItem?.ToString();
            string selectedSackName = RiceSackNameFilterBox.SelectedItem?.ToString();
            string selectedWeight = WeightFilterBox.SelectedItem?.ToString();
            string selectedRiceType = RiceTypeFilterBox.SelectedItem?.ToString();
            bool lowStock = LowStockToggle.IsChecked == true;
            int lowStockThreshold = 10;
            DateTime? start = StartDatePicker.SelectedDate;
            DateTime? end = EndDatePicker.SelectedDate;
            var allEntries = new List<RiceEntry>();
            using (MySqlConnection connection = new MySqlConnection(Data.ConnectionString))
            {
                connection.Open();
                // Sacked rice
                string query = "SELECT * FROM rice WHERE 1=1";
                if (!string.IsNullOrEmpty(selectedVariant) && selectedVariant != "All")
                    query += " AND Variant = @Variant";
                if (!string.IsNullOrEmpty(selectedSackName) && selectedSackName != "All")
                    query += " AND RiceSackName = @RiceSackName";
                if (!string.IsNullOrEmpty(selectedWeight) && selectedWeight != "All")
                    query += " AND Weight = @Weight";
                if (start.HasValue)
                    query += " AND Date >= @StartDate";
                if (end.HasValue)
                    query += " AND Date <= @EndDate";
                if (lowStock)
                    query += " AND Quantity <= @LowStockThreshold";
                using (var cmd = new MySqlCommand(query, connection))
                {
                    if (!string.IsNullOrEmpty(selectedVariant) && selectedVariant != "All")
                        cmd.Parameters.AddWithValue("@Variant", selectedVariant);
                    if (!string.IsNullOrEmpty(selectedSackName) && selectedSackName != "All")
                        cmd.Parameters.AddWithValue("@RiceSackName", selectedSackName);
                    if (!string.IsNullOrEmpty(selectedWeight) && selectedWeight != "All")
                        cmd.Parameters.AddWithValue("@Weight", selectedWeight);
                    if (start.HasValue)
                        cmd.Parameters.AddWithValue("@StartDate", start.Value.ToString("yyyy-MM-dd"));
                    if (end.HasValue)
                        cmd.Parameters.AddWithValue("@EndDate", end.Value.ToString("yyyy-MM-dd"));
                    if (lowStock)
                        cmd.Parameters.AddWithValue("@LowStockThreshold", lowStockThreshold);
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            allEntries.Add(new RiceEntry
                            {
                                ID = reader["ID"] != DBNull.Value ? Convert.ToInt32(reader["ID"]) : 0,
                                Date = reader["Date"].ToString(),
                                Variant = reader["Variant"].ToString(),
                                Type = reader["Type"].ToString(),
                                RiceSackName = reader["RiceSackName"].ToString(),
                                GrainLength = reader["GrainLength"].ToString(),
                                Weight = reader["Weight"] != DBNull.Value ? Convert.ToDouble(reader["Weight"]) : 0,
                                Quantity = reader["Quantity"] != DBNull.Value ? Convert.ToInt32(reader["Quantity"]) : 0,
                                LooseRiceKg = reader["LooseRiceKg"] != DBNull.Value ? Convert.ToDouble(reader["LooseRiceKg"]) : 0
                            });
                        }
                    }
                }
            }
            return allEntries;
        }

        private void BtnNavOwnerPalay(object sender, RoutedEventArgs e)
        {
            // Navigate to Palay page by finding the parent frame
            var parent = VisualTreeHelper.GetParent(this);
            while (parent != null && !(parent is Frame))
            {
                parent = VisualTreeHelper.GetParent(parent);
            }
            
            if (parent is Frame frame)
            {
                frame.Navigate(new PalayOwner());
            }
        }

        private void BtnNavOwnerRice(object sender, RoutedEventArgs e)
        {
            // Already on Rice page, no action needed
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

        private void RiceSackNameFilterBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                UpdateActiveFiltersDisplay();
                LoadTableRows(1); // Real-time filtering
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in RiceSackNameFilterBox_SelectionChanged: {ex.Message}");
            }
        }

        private void WeightFilterBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                UpdateActiveFiltersDisplay();
                LoadTableRows(1); // Real-time filtering
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in WeightFilterBox_SelectionChanged: {ex.Message}");
            }
        }

        private void SourceFilterBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                UpdateActiveFiltersDisplay();
                LoadTableRows(1); // Real-time filtering
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in SourceFilterBox_SelectionChanged: {ex.Message}");
            }
        }

        private void RiceTypeFilterBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                UpdateActiveFiltersDisplay();
                LoadTableRows(1); // Real-time filtering
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in RiceTypeFilterBox_SelectionChanged: {ex.Message}");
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

        private void LowStockToggle_Checked(object sender, RoutedEventArgs e)
        {
            try
            {
                UpdateActiveFiltersDisplay();
                LoadTableRows(1); // Real-time filtering
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in LowStockToggle_Checked: {ex.Message}");
            }
        }

        private void LowStockToggle_Unchecked(object sender, RoutedEventArgs e)
        {
            try
            {
                UpdateActiveFiltersDisplay();
                LoadTableRows(1); // Real-time filtering
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in LowStockToggle_Unchecked: {ex.Message}");
            }
        }

        // Active Filters Display Method
        private void UpdateActiveFiltersDisplay()
        {
            try
            {
                if (ActiveFiltersText == null || isInitializing) return;

                var activeFilters = new List<string>();

                // Check variety search/filter
                if (!string.IsNullOrWhiteSpace(VarietySearchBox?.Text))
                {
                    activeFilters.Add($"Variety: \"{VarietySearchBox.Text}\"");
                }
                else if (VariantFilterBox?.SelectedIndex > 0 && VariantFilterBox.SelectedItem != null)
                {
                    activeFilters.Add($"Variety: {VariantFilterBox.SelectedItem}");
                }

                // Check rice sack name filter
                if (RiceSackNameFilterBox?.SelectedIndex > 0 && RiceSackNameFilterBox.SelectedItem != null)
                {
                    activeFilters.Add($"Sack Name: {RiceSackNameFilterBox.SelectedItem}");
                }

                // Check weight filter
                if (WeightFilterBox?.SelectedIndex > 0 && WeightFilterBox.SelectedItem != null)
                {
                    activeFilters.Add($"Weight: {WeightFilterBox.SelectedItem} kg");
                }

                // Check rice type filter
                if (RiceTypeFilterBox?.SelectedIndex > 0 && RiceTypeFilterBox.SelectedItem != null)
                {
                    string riceType = RiceTypeFilterBox.SelectedItem.ToString();
                    if (riceType == "Sacked Rice Only")
                        activeFilters.Add("Type: Sacked Rice Only");
                    else if (riceType == "Bulk Rice Only")
                        activeFilters.Add("Type: Bulk Rice Only");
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

                // Check low stock filter
                if (LowStockToggle?.IsChecked == true)
                {
                    activeFilters.Add("Low Stock Only");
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
