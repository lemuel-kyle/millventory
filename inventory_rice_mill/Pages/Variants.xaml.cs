using inventory_rice_mill.Pages.Input;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.IO;
using Microsoft.Win32;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ZXing;
using System.Windows.Shapes;

namespace inventory_rice_mill.Pages
{
    public partial class Variants : Page
    {
        private List<PriceListRow> allRows = new List<PriceListRow>();
        private List<PriceListRow> filteredRows = new List<PriceListRow>();
        private int currentPage = 1;
        private int pageSize = 10; // Show 10 per page
        private int totalPages = 1;
        private bool showSackPrices = true;
        private List<string> allBrands = new List<string>(); // Store all brands for search
        private bool isInitializing = true; // Flag to prevent filter updates during initialization

        public Variants()
        {
            try
            {
                InitializeComponent(); // This must be first!
                if (Data.ConnectionString == null)
                    MessageBox.Show("Data.ConnectionString is null!");
                // Hide Add buttons if user lacks price_edit permission
                if (AddSackPriceButton != null)
                    AddSackPriceButton.Visibility = SessionManager.HasPermission("price_edit") ? Visibility.Visible : Visibility.Collapsed;
                if (AddBulkPriceButton != null)
                    AddBulkPriceButton.Visibility = SessionManager.HasPermission("price_edit") ? Visibility.Visible : Visibility.Collapsed;
                if (!SessionManager.HasPermission("data_export"))
                {
                    ExportCsvButton.Visibility = Visibility.Collapsed;
                }
                if (!SessionManager.HasPermission("price_edit"))
                {
                    SackPricingCard.Visibility = Visibility.Collapsed;
                    BulkPricingCard.Visibility = Visibility.Collapsed;
                    // Stretch the price list to fill the space
                    if (MainGrid.ColumnDefinitions.Count > 1)
                        MainGrid.ColumnDefinitions[1].Width = new GridLength(0);
                }
                LoadSackVariantPairs();
                LoadBulkRiceVariants();
                LoadTableRows();
                // Set initial toggle state
                showSackPrices = true;
                UpdateTabVisuals();
                
                // Set initial column visibility based on default view (sack prices)
                if (PricePerSackColumn != null)
                    PricePerSackColumn.Visibility = Visibility.Visible;
                if (PricePerKiloColumn != null)
                    PricePerKiloColumn.Visibility = Visibility.Collapsed;
                
                // Set initial visibility of filters (sack size visible for sack prices)
                if (SackSizeFilterPanel != null)
                    SackSizeFilterPanel.Visibility = Visibility.Visible;
                // PriceRangeFilterPanel is full-width in the filters grid layout.
                
                // Set initial visibility of pricing forms (sack pricing visible by default)
                if (SackPricingCard != null)
                    SackPricingCard.Visibility = Visibility.Visible;
                if (BulkPricingCard != null)
                    BulkPricingCard.Visibility = Visibility.Collapsed;
                
                // ApplyFiltersAndUpdate will be called after initialization is complete
                isInitializing = false;
            }
            catch (MySql.Data.MySqlClient.MySqlException ex)
            {
                MessageBox.Show($"MySQL Error: {ex.Message}\n\n{ex.StackTrace}", "MySQL Exception", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"General Error: {ex.Message}\n\n{ex.StackTrace}", "General Exception", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadTableRows()
        {
            try
            {
                allRows.Clear();
                using (MySqlConnection connection = new MySqlConnection(Data.ConnectionString))
                {
                    connection.Open();
                    
                    // Sacked rice: group by Variant, RiceSackName, Weight (ignore Date)
                    string query = @"SELECT MAX(ID) as ID, Variant, RiceSackName, Weight, MAX(Date) as LatestDate, SUM(Quantity) AS TotalSacks FROM rice WHERE Weight > 0 GROUP BY Variant, RiceSackName, Weight HAVING TotalSacks > 0 ORDER BY Variant, RiceSackName, Weight DESC";
                    using (var cmd = new MySqlCommand(query, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            int id = reader["ID"] != DBNull.Value ? Convert.ToInt32(reader["ID"]) : 0;
                            string variant = reader["Variant"].ToString();
                            string riceSackName = reader["RiceSackName"].ToString();
                            double sackSize = reader["Weight"] != DBNull.Value ? Convert.ToDouble(reader["Weight"]) : 0;
                            string milledDate = reader["LatestDate"].ToString();
                            int totalSacks = reader["TotalSacks"] != DBNull.Value ? Convert.ToInt32(reader["TotalSacks"]) : 0;
                            decimal price = GetPriceForSack(riceSackName, sackSize);
                            // Show sacks even if price isn't set yet.
                            string priceText = price > 0 ? price.ToString("N2") : "—";
                            allRows.Add(new PriceListRow
                            {
                                ID = id,
                                RiceSackName = riceSackName,
                                Variant = variant,
                                SackSize = sackSize > 0 ? sackSize.ToString("N2") : "—",
                                MilledDate = DateTime.TryParse(milledDate, out DateTime dt) ? dt.ToString("MMMM dd, yyyy") : milledDate,
                                Remaining = totalSacks.ToString(),
                                PricePerSack = priceText,
                                PricePerKilo = "—",
                                IsBulk = false,
                                // Only allow QR printing when a valid price exists.
                                ViewQRAction = price > 0 ? (Action)(() => ShowQRButton_Click(variant, sackSize, price, milledDate, riceSackName)) : null,
                                EditAction = () => EditButton_Click(id, variant, sackSize, price, milledDate)
                            });
                        }
                    }
                    
                    // Bulk rice list with LEFT JOIN:
                    // start from all known bulk brands (from rice inventory OR variants),
                    // then attach price and inventory if present.
                    string bulkRowsQuery = @"
                        SELECT
                            brands.Name AS BrandName,
                            COALESCE(v.PricePerKilo, 0) AS PricePerKilo,
                            COALESCE(rBulk.ID, 0) AS RiceId,
                            COALESCE(rBulk.Variant, brands.Name) AS Variant,
                            COALESCE(rBulk.LatestDate, '') AS LatestDate,
                            COALESCE(rBulk.BulkWeight, 0) AS BulkWeight
                        FROM
                        (
                            SELECT DISTINCT RiceSackName AS Name
                            FROM rice
                            WHERE RiceSackName IS NOT NULL AND TRIM(RiceSackName) <> '' AND LooseRiceKg > 0
                            UNION
                            SELECT DISTINCT Name
                            FROM Variants
                            WHERE Name IS NOT NULL AND TRIM(Name) <> '' AND (SackSize = 0 OR SackSize IS NULL)
                        ) brands
                        LEFT JOIN Variants v
                            ON v.Name = brands.Name AND (v.SackSize = 0 OR v.SackSize IS NULL)
                        LEFT JOIN
                        (
                            SELECT
                                MAX(ID) AS ID,
                                RiceSackName,
                                MAX(Variant) AS Variant,
                                MAX(Date) AS LatestDate,
                                SUM(LooseRiceKg) AS BulkWeight
                            FROM rice
                            WHERE LooseRiceKg > 0
                            GROUP BY RiceSackName
                        ) rBulk
                            ON rBulk.RiceSackName = brands.Name
                        ORDER BY brands.Name";

                    using (var cmd = new MySqlCommand(bulkRowsQuery, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            int riceId = reader["RiceId"] != DBNull.Value ? Convert.ToInt32(reader["RiceId"]) : 0;
                            string brandName = reader["BrandName"]?.ToString() ?? "";
                            string variant = reader["Variant"]?.ToString() ?? brandName;
                            string latestDate = reader["LatestDate"]?.ToString() ?? "";
                            double bulkWeight = reader["BulkWeight"] != DBNull.Value ? Convert.ToDouble(reader["BulkWeight"]) : 0;
                            decimal price = reader["PricePerKilo"] != DBNull.Value ? Convert.ToDecimal(reader["PricePerKilo"]) : 0;

                            string priceText = price > 0 ? price.ToString("N2") : "—";
                            string displayDate = DateTime.TryParse(latestDate, out DateTime dt)
                                ? dt.ToString("MMMM dd, yyyy")
                                : (string.IsNullOrWhiteSpace(latestDate) ? DateTime.Now.ToString("MMMM dd, yyyy") : latestDate);

                            if (string.IsNullOrWhiteSpace(brandName))
                                continue;

                            allRows.Add(new PriceListRow
                            {
                                ID = riceId,
                                RiceSackName = brandName,
                                Variant = variant,
                                SackSize = "Bulk",
                                MilledDate = displayDate,
                                Remaining = bulkWeight > 0 ? bulkWeight.ToString("N2") : "0.00",
                                PricePerSack = "—",
                                PricePerKilo = priceText,
                                IsBulk = true,
                                ViewQRAction = null,
                                EditAction = () => EditBulkRice_Click(riceId, brandName, price, displayDate)
                            });
                        }
                    }

                    connection.Close();
                }

                // Apply initial filtering based on default view (sack prices)
                filteredRows = allRows.Where(row => !row.IsBulk).ToList();
                currentPage = 1;
                UpdatePagedRows();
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

        private void UpdatePagedRows()
        {
            try
            {
                if (filteredRows == null) return;

                int startIndex = (currentPage - 1) * pageSize;
                var pagedRows = filteredRows.Skip(startIndex).Take(pageSize).ToList();
                PriceListDataGrid.ItemsSource = pagedRows;

            totalPages = (int)Math.Ceiling((double)filteredRows.Count / pageSize);
            if (totalPages == 0) totalPages = 1;

                UpdatePaginationControls(); // Update pagination controls
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in UpdatePagedRows: {ex.Message}");
            }
        }

        private void GoToPage(int page)
        {
            if (page < 1 || page > totalPages) return;
            currentPage = page;
            UpdatePagedRows();
        }

        private void UpdatePaginationControls()
        {
            if (PaginationPanel == null) return;
            PaginationPanel.Children.Clear();
            
            var prevBtn = new Button { Content = "Previous", Width = 90, Margin = new Thickness(5, 0, 5, 0) };
            prevBtn.Click += (s, e) => { if (currentPage > 1) GoToPage(currentPage - 1); };
            prevBtn.IsEnabled = currentPage > 1;
            PaginationPanel.Children.Add(prevBtn);

            var pageText = new TextBlock { 
                Text = $"Page {currentPage} of {totalPages}", 
                VerticalAlignment = VerticalAlignment.Center, 
                FontWeight = FontWeights.SemiBold, 
                FontSize = 15, 
                Margin = new Thickness(10, 0, 10, 0) 
            };
            PaginationPanel.Children.Add(pageText);

            var nextBtn = new Button { Content = "Next", Width = 90, Margin = new Thickness(5, 0, 5, 0) };
            nextBtn.Click += (s, e) => { if (currentPage < totalPages) GoToPage(currentPage + 1); };
            nextBtn.IsEnabled = currentPage < totalPages;
            PaginationPanel.Children.Add(nextBtn);
        }

        private void PriceListDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (isInitializing) return;
            try
            {
                if (!(PriceListDataGrid.SelectedItem is PriceListRow row) || row == null)
                    return;

                // Show the appropriate pricing form for the current mode.
                if (showSackPrices)
                {
                    if (SackPricingCard != null) SackPricingCard.Visibility = Visibility.Visible;
                    if (BulkPricingCard != null) BulkPricingCard.Visibility = Visibility.Collapsed;
                }
                else
                {
                    if (SackPricingCard != null) SackPricingCard.Visibility = Visibility.Collapsed;
                    if (BulkPricingCard != null) BulkPricingCard.Visibility = Visibility.Visible;
                }

                if (showSackPrices && !row.IsBulk)
                {
                    // Match the display item in SackVariantComboBox.
                    if (SackVariantComboBox != null &&
                        !string.IsNullOrWhiteSpace(row.SackSize) &&
                        double.TryParse(row.SackSize, out double rowSize))
                    {
                        string displayToSelect = null;
                        var regex = new System.Text.RegularExpressions.Regex(@"^(.*?)\s*(?:\((.*?)\))?\s*-\s*(\d+(?:\.\d+)?)kg$");

                        foreach (var itemObj in SackVariantComboBox.Items)
                        {
                            if (itemObj is string itemText)
                            {
                                var match = regex.Match(itemText);
                                if (!match.Success) continue;

                                string parsedVariant = match.Groups[1].Value.Trim();
                                string parsedSackName = match.Groups[2].Success ? match.Groups[2].Value.Trim() : parsedVariant;
                                if (!double.TryParse(match.Groups[3].Value, out double parsedSize)) continue;

                                bool variantMatches = parsedVariant.Equals(row.Variant, StringComparison.OrdinalIgnoreCase);
                                bool sackNameMatches = parsedSackName.Equals(row.RiceSackName, StringComparison.OrdinalIgnoreCase);
                                bool sizeMatches = Math.Abs(parsedSize - rowSize) < 0.01;

                                if (variantMatches && sackNameMatches && sizeMatches)
                                {
                                    displayToSelect = itemText;
                                    break;
                                }
                            }
                        }

                        if (displayToSelect != null)
                            SackVariantComboBox.SelectedItem = displayToSelect;
                    }

                    if (SackSize != null)
                        SackSize.Text = row.SackSize == "—" ? string.Empty : row.SackSize;

                    if (PricePerSack != null)
                        PricePerSack.Text = row.PricePerSack == "—" ? string.Empty : row.PricePerSack;
                }
                else if (!showSackPrices && row.IsBulk)
                {
                    if (BulkVariantComboBox != null)
                    {
                        if (BulkVariantComboBox.Items.Contains(row.RiceSackName))
                            BulkVariantComboBox.SelectedItem = row.RiceSackName;
                        else
                        {
                            BulkVariantComboBox.Items.Add(row.RiceSackName);
                            BulkVariantComboBox.SelectedItem = row.RiceSackName;
                        }
                    }

                    if (BulkPricePerKilo != null)
                        BulkPricePerKilo.Text = row.PricePerKilo == "—" ? string.Empty : row.PricePerKilo;
                }
            }
            catch
            {
                // Ignore selection errors.
            }
        }

        // DataGrid action button event handlers
        private void PriceListDataGrid_LoadingRow(object sender, DataGridRowEventArgs e)
        {
            var row = e.Row.Item as PriceListRow;
            if (row == null) return;
            // Check if Actions column exists (column index 5 for 0-based, but code uses 6 which might be outdated)
            if (PriceListDataGrid.Columns.Count > 5)
            {
                var viewQRBtn = PriceListDataGrid.Columns[5].GetCellContent(e.Row) as StackPanel;
                if (viewQRBtn != null)
                {
                    foreach (var child in viewQRBtn.Children)
                    {
                        if (child is Button btn)
                        {
                            // Only add View QR handler if ViewQRAction is not null (bulk rice has null ViewQRAction)
                            if (btn.Content.ToString() == "View QR" && row.ViewQRAction != null) 
                                btn.Click += (s, ev) => row.ViewQRAction();
                            if (btn.Content.ToString() == "Edit") 
                                btn.Click += (s, ev) => row.EditAction();
                        }
                    }
                }
            }
        }

        // Export to CSV
        private void ExportToCsv_Click(object sender, RoutedEventArgs e)
        {
            if (!SessionManager.HasPermission("data_export"))
            {
                MessageBox.Show("You do not have permission to export data.", "Access Denied", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            SaveFileDialog dlg = new SaveFileDialog();
            dlg.Filter = "CSV files (*.csv)|*.csv";
            dlg.FileName = "RicePriceList.csv";
            if (dlg.ShowDialog() == true)
            {
                using (var writer = new StreamWriter(dlg.FileName, false, new System.Text.UTF8Encoding(true)))
                {
                    writer.WriteLine("Brand Name,Sack Size (kg),Milled Date,Sacks/Bulk Remaining,Price per Sack,Price per Kilo");
                    foreach (var row in filteredRows) // Export all filtered data
                    {
                        string pricePerSack = row.PricePerSack == "—" ? "" : row.PricePerSack;
                        string pricePerKilo = row.PricePerKilo == "—" ? "" : row.PricePerKilo;
                        writer.WriteLine($"\"{row.RiceSackName}\",\"{row.SackSize}\",\"{row.MilledDate}\",\"{row.Remaining}\",\"{pricePerSack}\",\"{pricePerKilo}\"");
                    }
                }
                MessageBox.Show("Exported to CSV successfully!", "Export", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        // Data structure for DataGrid
        public class PriceListRow
        {
            public int ID { get; set; }
            public string RiceSackName { get; set; }
            public string Variant { get; set; }
            public string SackSize { get; set; }
            public string MilledDate { get; set; }
            public string Remaining { get; set; }
            public string PricePerSack { get; set; }
            public string PricePerKilo { get; set; }
            public bool IsBulk { get; set; }
            public Action ViewQRAction { get; set; }
            public Action EditAction { get; set; }
        }

        private void LoadSackVariantPairs()
        {
            try
            {
                if (SackVariantComboBox == null)
                    MessageBox.Show("SackVariantComboBox is null!");
                SackVariantComboBox.Items.Clear();
                
                // Initialize brand filter combobox
                if (FilterBrandComboBox != null)
                {
                    FilterBrandComboBox.Items.Clear();
                    FilterBrandComboBox.Items.Add("All");
                    FilterBrandComboBox.SelectedIndex = 0;
                }
                
                using (MySqlConnection connection = new MySqlConnection(Data.ConnectionString))
                {
                    try
                    {
                        connection.Open();
                        // Load all sack products for Add/Update list:
                        // include rows from inventory and rows that only exist in Variants.
                        string query = @"
                            SELECT DISTINCT
                                src.Variant,
                                src.RiceSackName,
                                src.Weight
                            FROM
                            (
                                SELECT
                                    COALESCE(NULLIF(Variant, ''), RiceSackName) AS Variant,
                                    RiceSackName,
                                    Weight
                                FROM rice
                                WHERE Weight > 0 AND RiceSackName IS NOT NULL AND TRIM(RiceSackName) <> ''
                                UNION
                                SELECT
                                    Name AS Variant,
                                    Name AS RiceSackName,
                                    SackSize AS Weight
                                FROM Variants
                                WHERE SackSize > 0 AND Name IS NOT NULL AND TRIM(Name) <> ''
                            ) src
                            ORDER BY src.Variant, src.RiceSackName, src.Weight";
                        using (var cmd = new MySqlCommand(query, connection))
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                string variant = reader["Variant"].ToString();
                                string sackName = reader["RiceSackName"].ToString();
                                double sackSize = reader["Weight"] != DBNull.Value ? Convert.ToDouble(reader["Weight"]) : 0;
                                if (sackSize > 0 && !string.IsNullOrWhiteSpace(sackName))
                                {
                                    string display;
                                    if (variant == sackName)
                                        display = $"{variant} - {sackSize}kg";
                                    else
                                        display = $"{variant} ({sackName}) - {sackSize}kg";
                                    if (!SackVariantComboBox.Items.Contains(display))
                                        SackVariantComboBox.Items.Add(display);
                                    
                                    // Add to brand search list (only RiceSackName, not variety)
                                    if (!allBrands.Contains(sackName))
                                        allBrands.Add(sackName);
                                    if (FilterBrandComboBox != null && !FilterBrandComboBox.Items.Contains(sackName))
                                        FilterBrandComboBox.Items.Add(sackName);
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Error loading brand names: {ex.Message}");
                    }
                }
                
                // Only update display after initialization is complete
                isInitializing = false;
                UpdateActiveFiltersDisplay();
                ApplyFiltersAndUpdate(); // Load data after initialization is complete
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in LoadSackVariantPairs: {ex.Message}");
                isInitializing = false;
            }
        }

        private void LoadBulkRiceVariants()
        {
            if (BulkVariantComboBox == null)
                MessageBox.Show("BulkVariantComboBox is null!");
            BulkVariantComboBox.Items.Clear();
            using (MySqlConnection connection = new MySqlConnection(Data.ConnectionString))
            {
                try
                {
                    connection.Open();
                    // Include every known bulk product from either inventory or variants table.
                    string query = @"
                        SELECT DISTINCT Name
                        FROM
                        (
                            SELECT RiceSackName AS Name
                            FROM rice
                            WHERE LooseRiceKg > 0 AND RiceSackName IS NOT NULL AND TRIM(RiceSackName) <> ''
                            UNION
                            SELECT Name
                            FROM Variants
                            WHERE Name IS NOT NULL AND TRIM(Name) <> '' AND (SackSize = 0 OR SackSize IS NULL)
                        ) src
                        ORDER BY Name";
                    using (var cmd = new MySqlCommand(query, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string name = reader["Name"].ToString();
                            BulkVariantComboBox.Items.Add(name);
                            if (!allBrands.Contains(name))
                                allBrands.Add(name);

                            // Keep the brand dropdown in sync (bulk mode can show brands not present in sack inventory yet).
                            if (FilterBrandComboBox != null && !FilterBrandComboBox.Items.Contains(name))
                                FilterBrandComboBox.Items.Add(name);
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error loading bulk rice brands: {ex.Message}");
                }
            }
        }

        private void SackVariantComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (SackVariantComboBox.SelectedItem is string selected)
            {
                // Supports: 'Variant - SackSize kg' and 'Variant (Brand) - SackSize kg'
                var match = System.Text.RegularExpressions.Regex.Match(selected, @"^(.*?)\s*(?:\((.*?)\))?\s*-\s*(\d+(?:\.\d+)?)kg$");
                if (match.Success)
                {
                    string sizePart = match.Groups[3].Value.Trim();
                    SackSize.Text = sizePart;
                }
            }
        }

        private void BulkVariantComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Implement logic as needed or leave empty if not used
        }

        private void Button_AddSackPrice(object sender, RoutedEventArgs e)
        {
            if (SackVariantComboBox.SelectedItem is string selected &&
                decimal.TryParse(PricePerSack.Text, out decimal price))
            {
                // Split at the last ' - ' to get the left part (name)
                int dashIdx = selected.LastIndexOf(" - ");
                string leftPart = dashIdx > 0 ? selected.Substring(0, dashIdx).Trim() : selected.Trim();
                string sizePart = dashIdx > 0 ? selected.Substring(dashIdx + 3).Replace("kg", "").Trim() : "";

                // Extract the actual brand/sack name: last parentheses group if present, else leftPart
                string brand;
                var parenMatches = System.Text.RegularExpressions.Regex.Matches(leftPart, "\\(([^()]*)\\)");
                if (parenMatches.Count > 0)
                {
                    // Use the last parentheses group as the brand/sack name
                    brand = parenMatches[parenMatches.Count - 1].Groups[1].Value.Trim();
                }
                else
                {
                    // No parentheses, use the left part as the brand/sack name
                    brand = leftPart;
                }

                if (double.TryParse(sizePart, out double sackSize))
                {
                    using (var connection = new MySqlConnection(Data.ConnectionString))
                    {
                        connection.Open();
                        string query = "INSERT INTO Variants (Name, SackSize, PricePerSack) VALUES (@Name, @SackSize, @Price) " +
                               "ON DUPLICATE KEY UPDATE PricePerSack = @Price";
                        using (var cmd = new MySqlCommand(query, connection))
                        {
                            cmd.Parameters.AddWithValue("@Name", brand.Trim());
                            cmd.Parameters.AddWithValue("@SackSize", sackSize);
                            cmd.Parameters.AddWithValue("@Price", price);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    MessageBox.Show("Sack price added/updated!");
                    LoadTableRows();
                    // Refresh the view to maintain current filter state (bulk vs sack)
                    ApplyFiltersAndUpdate();
                    UserLogger.Log("Add Price (Sack)", $"Sack Name: {SackVariantComboBox.Text}, Price: {PricePerSack.Text}");
                    return;
                }
            }
            MessageBox.Show("Please select a sack name and enter a valid price.");
        }

        private void Button_AddBulkPrice(object sender, RoutedEventArgs e)
        {
            if (BulkVariantComboBox.SelectedItem is string brand &&
                decimal.TryParse(BulkPricePerKilo.Text, out decimal price))
            {
                using (var connection = new MySqlConnection(Data.ConnectionString))
                {
                    connection.Open();
                    string query = "INSERT INTO Variants (Name, PricePerKilo) VALUES (@Name, @Price) " +
                                   "ON DUPLICATE KEY UPDATE PricePerKilo = @Price";
                    using (var cmd = new MySqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@Name", brand.Trim());
                        cmd.Parameters.AddWithValue("@Price", price);                   
                        cmd.ExecuteNonQuery();
                    }
                }
                MessageBox.Show("Bulk price added/updated!");
                LoadTableRows();
                // Refresh the view to maintain current filter state (bulk vs sack)
                ApplyFiltersAndUpdate();
                UserLogger.Log("Add Price (Bulk)", $"Brand: {BulkVariantComboBox.Text}, Price: {BulkPricePerKilo.Text}");
            }
            else
            {
                MessageBox.Show("Please select a brand and enter a valid price.");
            }
        }

        // Helper to get sacks remaining for a (variant, sack size) pair
        private int GetSacksRemaining(string variant, double sackSize)
        {
            int total = 0;
            using (var connection = new MySqlConnection(Data.ConnectionString))
            {
                try
                {
                    connection.Open();
                    string query = "SELECT SUM(Quantity) FROM rice WHERE Variant = @Variant AND Weight = @SackSize";
                    using (var cmd = new MySqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@Variant", variant);
                        cmd.Parameters.AddWithValue("@SackSize", sackSize);
                        var result = cmd.ExecuteScalar();
                        if (result != DBNull.Value && result != null)
                            total = Convert.ToInt32(result);
                    }
                }
                catch { }
            }
            return total;
        }

        // Helper to get the variant ID for actions (if needed)
        private int GetVariantId(string variant, double sackSize)
        {
            using (var connection = new MySqlConnection(Data.ConnectionString))
            {
                try
                {
                    connection.Open();
                    string query = "SELECT ID FROM Variants WHERE Name = @Name AND SackSize = @SackSize LIMIT 1";
                    using (var cmd = new MySqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@Name", variant);
                        cmd.Parameters.AddWithValue("@SackSize", sackSize);
                        var result = cmd.ExecuteScalar();
                        if (result != DBNull.Value && result != null)
                            return Convert.ToInt32(result);
                    }
                }
                catch { }
            }
            return 0;
        }

        private void SaveBulkRicePrice(string variant, string priceText)
        {
            if (!decimal.TryParse(priceText, out decimal price) || price < 0)
            {
                MessageBox.Show("Enter a valid price per kilo.");
                return;
            }
            using (var connection = new MySqlConnection(Data.ConnectionString))
            {
                try
                {
                    connection.Open();
                    string query = "UPDATE Variants SET PricePerKilo = @PricePerKilo WHERE Name = @Name";
                    MySqlCommand command = new MySqlCommand(query, connection);
                    command.Parameters.AddWithValue("@PricePerKilo", price);
                    command.Parameters.AddWithValue("@Name", variant);
                    command.ExecuteNonQuery();
                    MessageBox.Show("Bulk rice price updated!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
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
            LoadTableRows();
        }

        private void EditButton_Click(int id, string variant, double sackSize, decimal price, string milledDate)
        {
            if (!SessionManager.HasPermission("price_edit"))
            {
                MessageBox.Show("You do not have permission to edit price list items.");
                return;
            }
            string riceSackName = allRows.FirstOrDefault(r => r.ID == id && r.Variant == variant && r.SackSize == (sackSize > 0 ? sackSize.ToString("N2") : "—"))?.RiceSackName ?? variant;
            var modal = new EditPriceModal(id, riceSackName, sackSize, price, milledDate);
            modal.Owner = Application.Current.MainWindow;
            if (sackSize == 0)
            {
                // Bulk rice: update price label
                modal.PriceLabel.Text = "Price per Kilo:";
            }
            else
            {
                modal.PriceLabel.Text = "Price per Sack:";
            }
            if (modal.ShowDialog() == true)
            {
                LoadTableRows();
                // Refresh the view to maintain current filter state (bulk vs sack)
                ApplyFiltersAndUpdate();
                
                // Log with both OLD and NEW prices from the modal
                decimal oldPrice = modal.OldPrice;
                decimal newPrice = modal.NewPrice;
                UserLogger.Log(sackSize == 0 ? "Edit Price (Bulk)" : "Edit Price (Sack)", 
                    $"ID: {id}, Brand: {riceSackName}, Old Price: ₱{oldPrice:N2}, New Price: ₱{newPrice:N2}");
            }
        }

        private void EditBulkRice_Click(int id, string variant, decimal price, string milledDate)
        {
            // For bulk rice, just call EditButton_Click with sackSize = 0
            EditButton_Click(id, variant, 0, price, milledDate);
        }

        // Remove DeleteButton_Click(int id) and any references to it, including DeleteAction assignments for sacked rice rows.
        // Only keep View QR and Edit logic for price list rows.

        // Helper to get total bulk rice weight for a variant
        private double GetBulkTotalWeight(string variant)
        {
            double total = 0;
            using (var connection = new MySqlConnection(Data.ConnectionString))
            {
                try
                {
                    connection.Open();
                    string query = "SELECT SUM(LooseRiceKg) FROM rice WHERE Variant = @Variant";
                    using (var cmd = new MySqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@Variant", variant);
                        var result = cmd.ExecuteScalar();
                        if (result != DBNull.Value && result != null)
                            total = Convert.ToDouble(result);
                    }
                }
                catch { }
            }
            return total;
        }

        private string GetOldestMilledDate(string variant, double sackSize)
        {
            using (var connection = new MySqlConnection(Data.ConnectionString))
            {
                try
                {
                    connection.Open();
                    string query = sackSize > 0
                        ? "SELECT MIN(Date) FROM rice WHERE Variant = @Variant AND Weight = @SackSize"
                        : "SELECT MIN(Date) FROM rice WHERE Variant = @Variant AND LooseRiceKg > 0";
                    using (var cmd = new MySqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@Variant", variant);
                        if (sackSize > 0)
                            cmd.Parameters.AddWithValue("@SackSize", sackSize);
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

        private decimal GetPriceForSack(string riceSackName, double sackSize)
        {
            using (var connection = new MySqlConnection(Data.ConnectionString))
            {
                connection.Open();
                string query = "SELECT PricePerSack FROM Variants WHERE Name = @Name AND SackSize = @SackSize LIMIT 1";
                using (var cmd = new MySqlCommand(query, connection))
                {
                    cmd.Parameters.AddWithValue("@Name", riceSackName);
                    cmd.Parameters.AddWithValue("@SackSize", sackSize);
                    var result = cmd.ExecuteScalar();
                    if (result != DBNull.Value && result != null)
                        return Convert.ToDecimal(result);
                }
            }
            return 0;
        }

        private decimal GetPriceForBulk(string variant)
        {
            using (var connection = new MySqlConnection(Data.ConnectionString))
            {
                connection.Open();
                string query = "SELECT PricePerKilo FROM Variants WHERE Name = @Name AND (SackSize IS NULL OR SackSize = 0) LIMIT 1";
                using (var cmd = new MySqlCommand(query, connection))
                {
                    cmd.Parameters.AddWithValue("@Name", variant);
                    var result = cmd.ExecuteScalar();
                    if (result != DBNull.Value && result != null)
                        return Convert.ToDecimal(result);
                }
            }
            return 0;
        }

        private int GetRiceBatchId(string variant, double sackSize, string milledDate)
        {
            using (var connection = new MySqlConnection(Data.ConnectionString))
            {
                connection.Open();
                string query = sackSize > 0
                    ? "SELECT ID FROM rice WHERE Variant = @Variant AND Weight = @SackSize AND Date = @Date LIMIT 1"
                    : "SELECT ID FROM rice WHERE Variant = @Variant AND Date = @Date AND LooseRiceKg > 0 LIMIT 1";
                using (var cmd = new MySqlCommand(query, connection))
                {
                    cmd.Parameters.AddWithValue("@Variant", variant);
                    cmd.Parameters.AddWithValue("@Date", milledDate);
                    if (sackSize > 0)
                        cmd.Parameters.AddWithValue("@SackSize", sackSize);
                    var result = cmd.ExecuteScalar();
                    if (result != DBNull.Value && result != null)
                        return Convert.ToInt32(result);
                }
            }
            return 0;
        }

        // Update ShowQRButton_Click to encode variety, sack name, and sack weight in the QR
        private void ShowQRButton_Click(string variant, double sackSize, decimal price, string milledDate, string riceSackName = "")
        {
            // Encode as: VARIETY|SACKNAME|SACKSIZE
            string qrContent = $"{variant}|{riceSackName}|{sackSize}";
            var qrWindow = new QRCodeGenerator(qrContent, "", "", "", variant, riceSackName, "", "", sackSize > 0 ? sackSize.ToString("N2") + "kg" : "Bulk", price.ToString("N2"), "", "");
            qrWindow.ShowDialog();
        }

        // DataGrid action button event handlers for row actions
        private void ViewQRButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is PriceListRow row && row.ViewQRAction != null)
                row.ViewQRAction();
        }
        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is PriceListRow row && row.EditAction != null)
                row.EditAction();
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

        private void UpdateTabVisuals()
        {
            try
            {
                if (SackTabBorder == null || BulkTabBorder == null || BtnSackPrices == null || BtnBulkPrices == null)
                    return;

                if (showSackPrices)
                {
                    SackTabBorder.Background = (System.Windows.Media.Brush)FindResource("PrimaryGreen");
                    SackTabBorder.BorderBrush = (System.Windows.Media.Brush)FindResource("PrimaryGreenDark");
                    BtnSackPrices.Foreground = System.Windows.Media.Brushes.White;

                    BulkTabBorder.Background = new System.Windows.Media.SolidColorBrush(
                        (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#F3F4F6"));
                    BulkTabBorder.BorderBrush = (System.Windows.Media.Brush)FindResource("BorderLight");
                    BtnBulkPrices.Foreground = (System.Windows.Media.Brush)FindResource("TextDark");
                }
                else
                {
                    SackTabBorder.Background = new System.Windows.Media.SolidColorBrush(
                        (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#F3F4F6"));
                    SackTabBorder.BorderBrush = (System.Windows.Media.Brush)FindResource("BorderLight");
                    BtnSackPrices.Foreground = (System.Windows.Media.Brush)FindResource("TextDark");

                    BulkTabBorder.Background = (System.Windows.Media.Brush)FindResource("PrimaryGreen");
                    BulkTabBorder.BorderBrush = (System.Windows.Media.Brush)FindResource("PrimaryGreenDark");
                    BtnBulkPrices.Foreground = System.Windows.Media.Brushes.White;
                }
            }
            catch
            {
                // Visual-only helper; ignore errors.
            }
        }

        private void BtnSackPrices_Click(object sender, RoutedEventArgs e)
        {
            showSackPrices = true;
            currentPage = 1; // Reset to first page
            UpdateTabVisuals();
            
            // Show Price per Sack column, hide Price per Kilo column
            if (PricePerSackColumn != null)
                PricePerSackColumn.Visibility = Visibility.Visible;
            if (PricePerKiloColumn != null)
                PricePerKiloColumn.Visibility = Visibility.Collapsed;
            
            // Show both Sack Size and Price Range filters for sack prices
            if (SackSizeFilterPanel != null)
                SackSizeFilterPanel.Visibility = Visibility.Visible;
            // PriceRangeFilterPanel is full-width; no column reposition needed.
            
            // Show/hide pricing forms
            if (SackPricingCard != null)
                SackPricingCard.Visibility = Visibility.Visible;
            if (BulkPricingCard != null)
                BulkPricingCard.Visibility = Visibility.Collapsed;
            
            ApplyFiltersAndUpdate();
            UpdatePaginationControls(); // Update pagination after data change
        }

        private void BtnBulkPrices_Click(object sender, RoutedEventArgs e)
        {
            showSackPrices = false;
            currentPage = 1; // Reset to first page
            UpdateTabVisuals();
            
            // Hide Price per Sack column, show Price per Kilo column
            if (PricePerSackColumn != null)
                PricePerSackColumn.Visibility = Visibility.Collapsed;
            if (PricePerKiloColumn != null)
                PricePerKiloColumn.Visibility = Visibility.Visible;
            
            // Hide Sack Size filter for bulk prices (not applicable)
            if (SackSizeFilterPanel != null)
                SackSizeFilterPanel.Visibility = Visibility.Collapsed;
            // PriceRangeFilterPanel is full-width; no column reposition needed.
            
            // Show/hide pricing forms
            if (SackPricingCard != null)
                SackPricingCard.Visibility = Visibility.Collapsed;
            if (BulkPricingCard != null)
                BulkPricingCard.Visibility = Visibility.Visible;
            if (PricingDivider != null)
                PricingDivider.Visibility = Visibility.Collapsed;
            
            ApplyFiltersAndUpdate();
            UpdatePaginationControls(); // Update pagination after data change
        }

        private void ApplyPriceFilter_Click(object sender, RoutedEventArgs e)
        {
            currentPage = 1;
            ApplyFiltersAndUpdate();
        }

        private void ResetPriceFilters_Click(object sender, RoutedEventArgs e)
        {
            if (FilterBrandComboBox != null)
            {
                FilterBrandComboBox.SelectedIndex = 0;
                FilterBrandComboBox.Text = "All";
                RefreshBrandFilterItems(string.Empty);
            }
            FilterSackSizeBox.SelectedIndex = 0;
            if (PriceAvailabilityFilterBox != null)
                PriceAvailabilityFilterBox.SelectedIndex = 0;
            FilterPriceMinBox.Text = string.Empty;
            FilterPriceMaxBox.Text = string.Empty;
            currentPage = 1;
            UpdateActiveFiltersDisplay();
            ApplyFiltersAndUpdate();
        }

        private void ApplyFiltersAndUpdate()
        {
            try
            {
                // Check if controls are initialized
                if (FilterBrandComboBox == null || FilterSackSizeBox == null || 
                    FilterPriceMinBox == null || FilterPriceMaxBox == null || 
                    PriceAvailabilityFilterBox == null)
                {
                    return; // Exit if controls aren't ready
                }

                // Apply filters to allRows and update filteredRows
                filteredRows = allRows
                    .Where(row => (showSackPrices ? !row.IsBulk : row.IsBulk))
                    .Where(row =>
                    {
                        // Brand filter from single searchable combo
                        string brandSearchText = FilterBrandComboBox.Text?.Trim() ?? "";
                        if (!string.IsNullOrWhiteSpace(brandSearchText) &&
                            !brandSearchText.Equals("All", StringComparison.OrdinalIgnoreCase))
                        {
                            if (row.RiceSackName == null ||
                                row.RiceSackName.IndexOf(brandSearchText, StringComparison.OrdinalIgnoreCase) < 0)
                                return false;
                        }

                        // Sack Size filter (only for sack prices)
                        if (showSackPrices && FilterSackSizeBox.SelectedIndex > 0)
                        {
                            // Extract Content from ComboBoxItem
                            string selectedSackSizeStr = null;
                            if (FilterSackSizeBox.SelectedItem is ComboBoxItem comboItem)
                            {
                                selectedSackSizeStr = comboItem.Content?.ToString();
                            }
                            else
                            {
                                selectedSackSizeStr = FilterSackSizeBox.SelectedItem?.ToString();
                            }
                            
                            if (!string.IsNullOrWhiteSpace(selectedSackSizeStr) && selectedSackSizeStr != "All")
                            {
                                // Parse the selected value and compare with row.SackSize (which is formatted as "N2")
                                if (decimal.TryParse(selectedSackSizeStr, out decimal selectedSize))
                                {
                                    // row.SackSize is formatted as "25.00" or "50.00", so parse it for comparison
                                    if (decimal.TryParse(row.SackSize, out decimal rowSize))
                                    {
                                        if (Math.Abs(rowSize - selectedSize) > 0.01m) // Allow small floating point differences
                                return false;
                                    }
                                    else
                                    {
                                        return false; // Can't parse row size, exclude it
                                    }
                                }
                                else
                                {
                                    return false; // Can't parse selected size
                                }
                            }
                        }

                        // Price range filter
                        if (!string.IsNullOrWhiteSpace(FilterPriceMinBox.Text) && decimal.TryParse(FilterPriceMinBox.Text, out decimal minPrice))
                        {
                            string priceToCheck = showSackPrices ? row.PricePerSack : row.PricePerKilo;
                            if (priceToCheck == "—" || !decimal.TryParse(priceToCheck, out decimal rowPrice) || rowPrice < minPrice)
                                return false;
                        }

                        if (!string.IsNullOrWhiteSpace(FilterPriceMaxBox.Text) && decimal.TryParse(FilterPriceMaxBox.Text, out decimal maxPrice))
                        {
                            string priceToCheck = showSackPrices ? row.PricePerSack : row.PricePerKilo;
                            if (priceToCheck == "—" || !decimal.TryParse(priceToCheck, out decimal rowPrice) || rowPrice > maxPrice)
                            return false;
                        }

                        // Price availability filter (with/without price)
                        string availability = null;
                        if (PriceAvailabilityFilterBox.SelectedItem is ComboBoxItem availabilityItem)
                            availability = availabilityItem.Content?.ToString();
                        else
                            availability = PriceAvailabilityFilterBox.SelectedItem?.ToString();
                        if (!string.IsNullOrWhiteSpace(availability) && !availability.Equals("All", StringComparison.OrdinalIgnoreCase))
                        {
                            string priceToCheck = showSackPrices ? row.PricePerSack : row.PricePerKilo;
                            bool hasValidPrice = priceToCheck != "—" &&
                                                  decimal.TryParse(priceToCheck, out decimal rowPrice) &&
                                                  rowPrice > 0m;

                            if (availability.Equals("With price", StringComparison.OrdinalIgnoreCase))
                            {
                                if (!hasValidPrice) return false;
                            }
                            else if (availability.Equals("Without price", StringComparison.OrdinalIgnoreCase))
                            {
                                if (hasValidPrice) return false;
                            }
                        }

                        return true;
                    })
                    .ToList();

                // Reset to first page when filters change
                currentPage = 1;
                
                UpdatePagedRows();
                UpdateActiveFiltersDisplay();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in ApplyFiltersAndUpdate: {ex.Message}");
            }
        }

        private void RefreshBrandFilterItems(string searchText)
        {
            try
            {
                if (FilterBrandComboBox == null) return;

                string originalText = FilterBrandComboBox.Text ?? string.Empty;
                string search = (searchText ?? string.Empty).Trim();

                FilterBrandComboBox.Items.Clear();
                FilterBrandComboBox.Items.Add("All");

                foreach (var brand in allBrands.OrderBy(b => b))
                {
                    if (string.IsNullOrWhiteSpace(search) ||
                        brand.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        FilterBrandComboBox.Items.Add(brand);
                    }
                }

                // Keep user text while filtering item list.
                FilterBrandComboBox.Text = originalText;
            }
            catch { }
        }

        // Real-time Filter Event Handlers
        private void FilterBrandComboBox_KeyUp(object sender, System.Windows.Input.KeyEventArgs e)
        {
            try
            {
                if (isInitializing) return;
                string searchText = FilterBrandComboBox?.Text ?? string.Empty;
                RefreshBrandFilterItems(searchText);
                if (FilterBrandComboBox != null)
                    FilterBrandComboBox.IsDropDownOpen = true;
                UpdateActiveFiltersDisplay();
                ApplyFiltersAndUpdate();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in FilterBrandComboBox_KeyUp: {ex.Message}");
            }
        }

        private void FilterBrandComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (isInitializing) return;
                UpdateActiveFiltersDisplay();
                ApplyFiltersAndUpdate(); // Real-time filtering
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in FilterBrandComboBox_SelectionChanged: {ex.Message}");
            }
        }

        private void FilterSackSizeBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (isInitializing) return;
                UpdateActiveFiltersDisplay();
                ApplyFiltersAndUpdate(); // Real-time filtering
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in FilterSackSizeBox_SelectionChanged: {ex.Message}");
            }
        }

        private void PriceAvailabilityFilterBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (isInitializing) return;
                UpdateActiveFiltersDisplay();
                ApplyFiltersAndUpdate(); // Real-time filtering
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in PriceAvailabilityFilterBox_SelectionChanged: {ex.Message}");
            }
        }

        private void FilterPriceMinBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            try
            {
                if (isInitializing) return;
                UpdateActiveFiltersDisplay();
                ApplyFiltersAndUpdate(); // Real-time filtering
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in FilterPriceMinBox_TextChanged: {ex.Message}");
            }
        }

        private void FilterPriceMaxBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            try
            {
                if (isInitializing) return;
                UpdateActiveFiltersDisplay();
                ApplyFiltersAndUpdate(); // Real-time filtering
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in FilterPriceMaxBox_TextChanged: {ex.Message}");
            }
        }

        // Active Filters Display Method
        private void UpdateActiveFiltersDisplay()
        {
            try
            {
                if (ActiveFiltersText == null || isInitializing) return;

                var activeFilters = new List<string>();

                // Check brand search/filter
                string brandFilterText = FilterBrandComboBox?.Text?.Trim() ?? "";
                if (!string.IsNullOrWhiteSpace(brandFilterText) &&
                    !brandFilterText.Equals("All", StringComparison.OrdinalIgnoreCase))
                {
                    activeFilters.Add($"Brand: \"{brandFilterText}\"");
                }

                // Check sack size filter (only show when visible and for sack prices)
                if (showSackPrices && SackSizeFilterPanel?.Visibility == Visibility.Visible && FilterSackSizeBox?.SelectedIndex > 0)
                {
                    activeFilters.Add($"Sack Size: {(FilterSackSizeBox.SelectedItem as ComboBoxItem)?.Content}");
                }

                // Check price range
                bool hasMinPrice = !string.IsNullOrWhiteSpace(FilterPriceMinBox?.Text);
                bool hasMaxPrice = !string.IsNullOrWhiteSpace(FilterPriceMaxBox?.Text);
                if (hasMinPrice || hasMaxPrice)
                {
                    string priceFilter = "";
                    if (hasMinPrice && hasMaxPrice)
                    {
                        priceFilter = $"₱{FilterPriceMinBox.Text} to ₱{FilterPriceMaxBox.Text}";
                    }
                    else if (hasMinPrice)
                    {
                        priceFilter = $">= ₱{FilterPriceMinBox.Text}";
                    }
                    else if (hasMaxPrice)
                    {
                        priceFilter = $"<= ₱{FilterPriceMaxBox.Text}";
                    }
                    activeFilters.Add($"Price: {priceFilter}");
                }

                // Price availability (with/without price)
                if (PriceAvailabilityFilterBox != null && PriceAvailabilityFilterBox.SelectedItem != null)
                {
                    var availabilityItem = PriceAvailabilityFilterBox.SelectedItem as ComboBoxItem;
                    var availabilityText = availabilityItem?.Content?.ToString() ?? PriceAvailabilityFilterBox.SelectedItem.ToString();
                    if (!availabilityText.Equals("All", StringComparison.OrdinalIgnoreCase))
                        activeFilters.Add($"Price Availability: {availabilityText}");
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

        private void PrintAllQRCodes_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Get all products with prices
                var productsToPrint = new List<ProductInfo>();
                
                using (MySqlConnection connection = new MySqlConnection(Data.ConnectionString))
                {
                    connection.Open();
                    
                    // First, build a mapping of RiceSackName+SackSize to Variant from rice table
                    // For sacked rice: match RiceSackName + Weight
                    // For bulk rice: match RiceSackName + Weight=0
                    Dictionary<string, string> variantMap = new Dictionary<string, string>();
                    string variantMappingQuery = @"SELECT DISTINCT RiceSackName, Weight, Variant FROM rice WHERE RiceSackName IS NOT NULL AND RiceSackName != ''";
                    using (var cmd = new MySqlCommand(variantMappingQuery, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string riceSackName = reader["RiceSackName"].ToString();
                            double weight = reader["Weight"] != DBNull.Value ? Convert.ToDouble(reader["Weight"]) : 0;
                            string variant = reader["Variant"].ToString();
                            
                            // Create key: RiceSackName|Weight
                            string key = $"{riceSackName}|{weight}";
                            if (!variantMap.ContainsKey(key))
                                variantMap[key] = variant;
                            
                            // Also map RiceSackName|0 for bulk rice lookup
                            if (weight == 0)
                            {
                                string bulkKey = $"{riceSackName}|0";
                                if (!variantMap.ContainsKey(bulkKey))
                                    variantMap[bulkKey] = variant;
                            }
                        }
                    }
                    
                    // Get sacked rice products from Variants table
                    string querySacked = @"SELECT DISTINCT v.Name as RiceSackName, v.SackSize, v.PricePerSack 
                                          FROM Variants v 
                                          WHERE v.SackSize > 0 AND v.PricePerSack > 0
                                          ORDER BY v.Name, v.SackSize";
                    
                    using (var cmd = new MySqlCommand(querySacked, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string riceSackName = reader["RiceSackName"].ToString();
                            double sackSize = reader["SackSize"] != DBNull.Value ? Convert.ToDouble(reader["SackSize"]) : 0;
                            decimal price = reader["PricePerSack"] != DBNull.Value ? Convert.ToDecimal(reader["PricePerSack"]) : 0;
                            
                            // Get variant from mapping
                            string key = $"{riceSackName}|{sackSize}";
                            string variant = variantMap.ContainsKey(key) ? variantMap[key] : riceSackName;
                            
                            if (price > 0)
                            {
                                productsToPrint.Add(new ProductInfo
                                {
                                    Variant = variant,
                                    RiceSackName = riceSackName,
                                    SackSize = sackSize,
                                    Price = price,
                                    IsBulk = false
                                });
                            }
                        }
                    }
                    
                    // Bulk rice QR codes removed - bulk rice is sold by weight, not discrete units
                    // QR codes are only useful for sacked rice where each sack is a trackable unit
                }
                
                if (productsToPrint.Count == 0)
                {
                    MessageBox.Show("No products with prices found to print.", "No Data", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                
                // Sort products alphabetically by product name, then by size for better scanning
                productsToPrint = productsToPrint
                    .OrderBy(p => p.RiceSackName)
                    .ThenBy(p => p.SackSize)
                    .ToList();
                
                // Create FlowDocument for printing/preview with sorted products
                FlowDocument document = CreatePrintDocument(productsToPrint);
                
                // Show preview window first
                var previewWindow = new Window
                {
                    Title = "Print Preview - Rice Products QR Codes & Prices",
                    Width = 1000,
                    Height = 800,
                    WindowStartupLocation = WindowStartupLocation.CenterOwner,
                    Owner = Application.Current.MainWindow
                };
                
                var flowDocumentScrollViewer = new FlowDocumentScrollViewer
                {
                    Document = document,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                    HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                    Zoom = 0.8 // Slightly zoom out to see more content
                };
                
                // Add print and close buttons
                var buttonPanel = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Margin = new Thickness(10)
                };
                
                var printButton = new Button
                {
                    Content = "🖨️ Print",
                    Width = 100,
                    Height = 35,
                    Margin = new Thickness(5, 0, 5, 0),
                    Style = (Style)FindResource("PrimaryButtonStyle")
                };
                
                var exportPdfButton = new Button
                {
                    Content = "📄 Export PDF",
                    Width = 120,
                    Height = 35,
                    Margin = new Thickness(5, 0, 5, 0),
                    Style = (Style)FindResource("PrimaryButtonStyle")
                };
                
                var exportImageButton = new Button
                {
                    Content = "🖼️ Export Image",
                    Width = 120,
                    Height = 35,
                    Margin = new Thickness(5, 0, 5, 0),
                    Style = (Style)FindResource("SecondaryButtonStyle")
                };
                
                var closeButton = new Button
                {
                    Content = "Close",
                    Width = 100,
                    Height = 35,
                    Margin = new Thickness(5, 0, 5, 0),
                    Style = (Style)FindResource("SecondaryButtonStyle")
                };
                
                printButton.Click += (btn, evt) =>
                {
                    // Create a copy of the document for printing to avoid affecting preview
                    FlowDocument printDocument = CreatePrintDocument(productsToPrint);
                    
                    PrintDialog printDialog = new PrintDialog();
                    if (printDialog.ShowDialog() == true)
                    {
                        // Set page size for printing
                        printDocument.PageWidth = printDialog.PrintableAreaWidth;
                        printDocument.PageHeight = printDialog.PrintableAreaHeight;
                        printDocument.PagePadding = new Thickness(50);
                        
                        // Print the document
                        IDocumentPaginatorSource paginatorSource = printDocument;
                        printDialog.PrintDocument(paginatorSource.DocumentPaginator, "Rice Products QR Codes & Prices");
                        
                        MessageBox.Show($"Successfully printed {productsToPrint.Count} products!", "Print Complete", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                };
                
                exportPdfButton.Click += (btn, evt) =>
                {
                    try
                    {
                        SaveFileDialog saveDialog = new SaveFileDialog
                        {
                            Filter = "PDF files (*.pdf)|*.pdf",
                            FileName = $"Rice_Products_QR_Codes_{DateTime.Now:yyyyMMdd_HHmmss}.pdf"
                        };
                        
                        if (saveDialog.ShowDialog() == true)
                        {
                            ExportToPdf(document, saveDialog.FileName, productsToPrint);
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Error exporting to PDF: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                };
                
                exportImageButton.Click += (btn, evt) =>
                {
                    try
                    {
                        SaveFileDialog saveDialog = new SaveFileDialog
                        {
                            Filter = "PNG files (*.png)|*.png|JPEG files (*.jpg)|*.jpg",
                            FileName = $"Rice_Products_QR_Codes_{DateTime.Now:yyyyMMdd_HHmmss}.png"
                        };
                        
                        if (saveDialog.ShowDialog() == true)
                        {
                            ExportToImage(document, saveDialog.FileName, productsToPrint);
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Error exporting to image: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                };
                
                closeButton.Click += (btn, evt) => previewWindow.Close();
                
                buttonPanel.Children.Add(printButton);
                buttonPanel.Children.Add(exportPdfButton);
                buttonPanel.Children.Add(exportImageButton);
                buttonPanel.Children.Add(closeButton);
                
                // Use DockPanel for better layout - buttons at top, scrollable content fills rest
                var mainPanel = new DockPanel();
                DockPanel.SetDock(buttonPanel, Dock.Top);
                mainPanel.Children.Add(buttonPanel);
                mainPanel.Children.Add(flowDocumentScrollViewer);
                
                previewWindow.Content = mainPanel;
                previewWindow.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error printing QR codes: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private FlowDocument CreatePrintDocument(List<ProductInfo> products)
        {
            FlowDocument doc = new FlowDocument();
            doc.PagePadding = new Thickness(40);
            doc.ColumnWidth = 700; // Adjusted for single column layout
            doc.FontSize = 13; // Increased font size for better readability
            doc.FontFamily = new FontFamily("Arial"); // Use clear, readable font
            
            // Title - larger font for visibility
            Paragraph title = new Paragraph(new Run("Rice Products - QR Codes & Price List"))
            {
                FontSize = 30,
                FontWeight = FontWeights.Bold,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 20)
            };
            doc.Blocks.Add(title);
            
            // Date
            Paragraph datePara = new Paragraph(new Run($"Printed: {DateTime.Now:MMMM dd, yyyy HH:mm}"))
            {
                FontSize = 14,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 30)
            };
            doc.Blocks.Add(datePara);
            
            // Create table with 4 columns (1 product per row: QR|Name|Size|Price)
            Table table = new Table();
            table.CellSpacing = 0;
            table.BorderBrush = Brushes.Black;
            table.BorderThickness = new Thickness(1);
            
            // Define 4 columns with explicit widths: QR Code | Product Name | Size | Price
            // QR code column stays the same, adjusting other columns for better balance
            table.Columns.Add(new TableColumn { Width = new GridLength(200) }); // QR Code - keep as is
            table.Columns.Add(new TableColumn { Width = new GridLength(200) }); // Product Name - slightly narrower
            table.Columns.Add(new TableColumn { Width = new GridLength(110) }); // Size - slightly narrower
            table.Columns.Add(new TableColumn { Width = new GridLength(200) }); // Price - 200px as requested
            
            // Header row - larger fonts
            TableRowGroup headerGroup = new TableRowGroup();
            TableRow headerRow = new TableRow();
            headerRow.Background = Brushes.LightGray;
            headerRow.FontWeight = FontWeights.Bold;
            
            // Headers - larger font
            var headerPara1 = new Paragraph(new Run("QR Code")) { FontSize = 16, FontWeight = FontWeights.Bold };
            var headerPara2 = new Paragraph(new Run("Product Name")) { FontSize = 16, FontWeight = FontWeights.Bold };
            var headerPara3 = new Paragraph(new Run("Size")) { FontSize = 16, FontWeight = FontWeights.Bold };
            var headerPara4 = new Paragraph(new Run("Price")) { FontSize = 16, FontWeight = FontWeights.Bold };
            
            headerRow.Cells.Add(new TableCell(headerPara1) { TextAlignment = TextAlignment.Center });
            headerRow.Cells.Add(new TableCell(headerPara2) { TextAlignment = TextAlignment.Center });
            headerRow.Cells.Add(new TableCell(headerPara3) { TextAlignment = TextAlignment.Center });
            headerRow.Cells.Add(new TableCell(headerPara4) { TextAlignment = TextAlignment.Center });
            
            headerGroup.Rows.Add(headerRow);
            table.RowGroups.Add(headerGroup);
            
            // Data rows - one product per row
            TableRowGroup dataGroup = new TableRowGroup();
            
            // Process products one per row
            for (int i = 0; i < products.Count; i++)
            {
                TableRow row = new TableRow();
                
                // Add single product to row
                AddProductToRow(row, products[i]);
                
                dataGroup.Rows.Add(row);
            }
            
            table.RowGroups.Add(dataGroup);
            doc.Blocks.Add(table);
            
            return doc;
        }

        private void AddProductToRow(TableRow row, ProductInfo product)
        {
            // Generate QR code image - balanced size for scanning and fitting
            string qrContent = $"{product.Variant}|{product.RiceSackName}|{product.SackSize}";
            Image qrImage = GenerateQRCodeImage(qrContent, 180, 180); // Balanced size: scannable but fits without cropping
            
            // Product name
            string productName = product.RiceSackName;
            if (string.IsNullOrEmpty(productName))
                productName = product.Variant;
            
            // Size text
            string sizeText = product.IsBulk ? "Bulk" : $"{product.SackSize:N0} kg";
            
            // Price text
            string priceText = product.IsBulk 
                ? $"₱{product.Price:N2}/kg" 
                : $"₱{product.Price:N2}/sack";
            
            // Create QR cell with very minimal padding to fit in narrower column
            TableCell qrCell = new TableCell();
            qrCell.BorderBrush = Brushes.Black;
            qrCell.BorderThickness = new Thickness(1);
            qrCell.Padding = new Thickness(5, 4, 5, 4); // Very minimal padding to fit QR code in narrower column
            qrCell.TextAlignment = TextAlignment.Center;
            
            // Wrap QR image in a container with minimal margin (quiet zone is built into QR code generation)
            var qrContainer = new BlockUIContainer(qrImage);
            qrContainer.Margin = new Thickness(2); // Very minimal margin - QR code already has quiet zone built in
            qrCell.Blocks.Add(qrContainer);
            
            // Create cells with larger, bold fonts for better readability
            var namePara = new Paragraph(new Run(productName)) { FontSize = 15, FontWeight = FontWeights.Bold };
            TableCell nameCell = new TableCell(namePara);
            nameCell.BorderBrush = Brushes.Black;
            nameCell.BorderThickness = new Thickness(1);
            nameCell.Padding = new Thickness(8, 10, 8, 10); // Adequate padding
            nameCell.TextAlignment = TextAlignment.Center;
            
            var sizePara = new Paragraph(new Run(sizeText)) { FontSize = 15, FontWeight = FontWeights.Bold };
            TableCell sizeCell = new TableCell(sizePara);
            sizeCell.BorderBrush = Brushes.Black;
            sizeCell.BorderThickness = new Thickness(1);
            sizeCell.Padding = new Thickness(8, 10, 8, 10); // Adequate padding
            sizeCell.TextAlignment = TextAlignment.Center;
            
            var pricePara = new Paragraph(new Run(priceText)) { FontSize = 16, FontWeight = FontWeights.Bold };
            TableCell priceCell = new TableCell(pricePara);
            priceCell.BorderBrush = Brushes.Black;
            priceCell.BorderThickness = new Thickness(1);
            priceCell.Padding = new Thickness(8, 10, 8, 10); // Adequate padding
            priceCell.TextAlignment = TextAlignment.Center;
            
            row.Cells.Add(qrCell);
            row.Cells.Add(nameCell);
            row.Cells.Add(sizeCell);
            row.Cells.Add(priceCell);
        }

        private Image GenerateQRCodeImage(string content, int width, int height)
        {
            try
            {
                var writer = new BarcodeWriterPixelData
                {
                    Format = BarcodeFormat.QR_CODE,
                    Options = new ZXing.Common.EncodingOptions
                    {
                        Width = width,
                        Height = height,
                        Margin = 4 // Larger quiet zone for scanning (white space around QR code) - prevents cropping
                    }
                };
                
                var pixelData = writer.Write(content);
                var wb = new WriteableBitmap(
                    pixelData.Width,
                    pixelData.Height,
                    96, 96,
                    System.Windows.Media.PixelFormats.Bgra32,
                    null);
                
                wb.WritePixels(
                    new System.Windows.Int32Rect(0, 0, pixelData.Width, pixelData.Height),
                    pixelData.Pixels,
                    pixelData.Width * 4,
                    0);
                
                Image qrImage = new Image();
                qrImage.Source = wb;
                qrImage.Width = width;
                qrImage.Height = height;
                qrImage.Stretch = Stretch.Uniform;
                qrImage.Margin = new Thickness(2); // Add margin to prevent cutting
                qrImage.HorizontalAlignment = HorizontalAlignment.Center;
                qrImage.VerticalAlignment = VerticalAlignment.Center;
                
                return qrImage;
            }
            catch (Exception ex)
            {
                // Return empty image if QR generation fails
                Image errorImage = new Image();
                errorImage.Width = width;
                errorImage.Height = height;
                return errorImage;
            }
        }

        private void ExportToPdf(FlowDocument document, string filePath, List<ProductInfo> products)
        {
            // Create a copy of the document for PDF export to avoid affecting preview
            FlowDocument pdfDocument = CreatePrintDocument(products);
            
            // Set page size for PDF (A4)
            pdfDocument.PageWidth = 96 * 8.27; // A4 width
            pdfDocument.PageHeight = 96 * 11.69; // A4 height
            pdfDocument.PagePadding = new Thickness(50);
            
            // Show instructions and open Print Dialog
            var result = MessageBox.Show(
                "To export as PDF:\n\n" +
                "1. Click OK to open Print Dialog\n" +
                "2. Select 'Microsoft Print to PDF' as printer\n" +
                "3. Click 'Print'\n" +
                "4. In the save dialog, navigate to your desired location\n" +
                "5. Enter filename and click 'Save'\n\n" +
                "The PDF will be saved to your chosen location.",
                "PDF Export Instructions",
                MessageBoxButton.OKCancel,
                MessageBoxImage.Information);
            
            if (result == MessageBoxResult.OK)
            {
                PrintDialog printDialog = new PrintDialog();
                
                // Try to find and select Microsoft Print to PDF
                try
                {
                    var printServer = new System.Printing.PrintServer();
                    var queues = printServer.GetPrintQueues();
                    foreach (var queue in queues)
                    {
                        if (queue.Name.Contains("PDF") || queue.Name.Contains("Microsoft Print to PDF"))
                        {
                            printDialog.PrintQueue = queue;
                            break;
                        }
                    }
                }
                catch
                {
                    // If we can't find it, user will select manually
                }
                
                if (printDialog.ShowDialog() == true)
                {
                    IDocumentPaginatorSource paginatorSource = pdfDocument;
                    printDialog.PrintDocument(paginatorSource.DocumentPaginator, "Rice Products QR Codes & Prices");
                    
                    MessageBox.Show(
                        "PDF export initiated!\n\n" +
                        "If you selected 'Microsoft Print to PDF', a save dialog should appear.\n" +
                        "Choose your save location and filename, then click Save.",
                        "Export in Progress",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }
            }
        }

        private void ExportToImage(FlowDocument document, string filePath, List<ProductInfo> products)
        {
            // Create a copy of the document for image export to avoid affecting preview
            FlowDocument imageDocument = CreatePrintDocument(products);
            
            // Set document size
            imageDocument.PageWidth = 96 * 8.5;
            imageDocument.PageHeight = 96 * 11;
            imageDocument.PagePadding = new Thickness(40);
            imageDocument.Background = Brushes.White; // Set white background
            
            // Get paginator
            var paginator = ((IDocumentPaginatorSource)imageDocument).DocumentPaginator;
            paginator.PageSize = new Size(imageDocument.PageWidth, imageDocument.PageHeight);
            
            // Force pagination update to ensure all pages are calculated
            paginator.ComputePageCount();
            int pageCount = paginator.PageCount;
            
            // Always export ALL pages as separate images
            int exportedCount = 0;
            List<string> exportedFiles = new List<string>();
            
            for (int i = 0; i < pageCount; i++)
            {
                try
                {
                    var page = paginator.GetPage(i);
                    
                    // Create a white background visual
                    var pageDrawingVisual = new DrawingVisual();
                    using (var drawingContext = pageDrawingVisual.RenderOpen())
                    {
                        // Draw white background
                        drawingContext.DrawRectangle(Brushes.White, null, new Rect(0, 0, page.Size.Width, page.Size.Height));
                        
                        // Draw the page content on top
                        var visualBrush = new VisualBrush(page.Visual);
                        drawingContext.DrawRectangle(visualBrush, null, new Rect(0, 0, page.Size.Width, page.Size.Height));
                    }
                    
                    var bitmap = new RenderTargetBitmap(
                        (int)page.Size.Width,
                        (int)page.Size.Height,
                        96, 96,
                        PixelFormats.Pbgra32);
                    
                    bitmap.Render(pageDrawingVisual);
                    
                    string pageFilePath;
                    if (pageCount > 1)
                    {
                        pageFilePath = filePath.Replace(
                            System.IO.Path.GetExtension(filePath),
                            $"_Page{i + 1}{System.IO.Path.GetExtension(filePath)}");
                    }
                    else
                    {
                        pageFilePath = filePath;
                    }
                    
                    SaveBitmapToFile(bitmap, pageFilePath);
                    exportedFiles.Add(System.IO.Path.GetFileName(pageFilePath));
                    exportedCount++;
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Error exporting page {i + 1}: {ex.Message}");
                }
            }
            
            // Show success message with list of exported files
            string fileList = string.Join("\n", exportedFiles.Take(5));
            if (exportedFiles.Count > 5)
                fileList += $"\n... and {exportedFiles.Count - 5} more";
            
            MessageBox.Show($"Successfully exported {exportedCount} of {pageCount} page(s) as images!\n\nFiles saved:\n{fileList}", 
                "Export Complete", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void SaveBitmapToFile(RenderTargetBitmap bitmap, string filePath)
        {
            BitmapEncoder encoder = filePath.ToLower().EndsWith(".jpg") || filePath.ToLower().EndsWith(".jpeg")
                ? (BitmapEncoder)new JpegBitmapEncoder { QualityLevel = 95 }
                : new PngBitmapEncoder();
            
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            
            using (var stream = File.Create(filePath))
            {
                encoder.Save(stream);
            }
        }

        private class ProductInfo
        {
            public string Variant { get; set; }
            public string RiceSackName { get; set; }
            public double SackSize { get; set; }
            public decimal Price { get; set; }
            public bool IsBulk { get; set; }
        }
    }
}

