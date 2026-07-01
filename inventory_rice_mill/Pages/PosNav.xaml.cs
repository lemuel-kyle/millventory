using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using System.Xml.Linq;
using inventory_rice_mill.Pages.Input;
using System.Globalization;

namespace inventory_rice_mill.Pages
{
    public partial class PosNav : Page
    {
        private DispatcherTimer timer;
        private List<string> scannedDataList = new List<string>();
        private List<VariantPriceInfo> variantPriceList = new List<VariantPriceInfo>();
        private List<dynamic> bulkRiceVariants = new List<dynamic>();
        private List<dynamic> sackRiceVariants = new List<dynamic>();

        public PosNav()
        {
            InitializeComponent();
            if (!SessionManager.HasPermission("pos_access"))
            {
                MessageBox.Show("You do not have permission to access the POS module.", "Access Denied", MessageBoxButton.OK, MessageBoxImage.Warning);
                NavigationService?.GoBack();
                return;
            }
            StartPolling();
            LoadItem();
            LoadBulkRiceVariants();
            LoadSackRiceVariants();
            txtName.TextChanged += txtName_TextChanged;
            txtContactNo.TextChanged += txtContactNo_TextChanged;
            txtAddress.TextChanged += txtAddress_TextChanged;
            
            // Set up keyboard shortcut for webcam scanner (F2)
            this.KeyDown += PosNav_KeyDown;
            
            ValidateForm();
        }

        private void LoadItem()
        {
            string query = "SELECT scanned_data FROM qrtable";

            try
            {
                using (MySqlConnection conn = new MySqlConnection(Data.ConnectionString))
                {
                    conn.Open();
                    MySqlCommand cmd = new MySqlCommand(query, conn);
                    MySqlDataReader reader = cmd.ExecuteReader();

                    List<string> newScannedDataList = new List<string>();

                    while (reader.Read())
                    {
                        newScannedDataList.Add(reader.GetString("scanned_data"));
                    }
                    foreach (var scannedData in newScannedDataList)
                    {
                        if (!scannedDataList.Contains(scannedData))
                        {
                            scannedDataList.Add(scannedData);        
                            AddToStackPanel(scannedData);
                            GetLastItem();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error: {ex.Message}");
            }
        }

        private void AddToStackPanel(string scannedData)
        {
            // Parse QR: VARIETY|SACKNAME|SACKSIZE
            var parts = scannedData.Split('|');
            if (parts.Length != 3 || !decimal.TryParse(parts[2], out decimal sackWeight))
            {
                MessageBox.Show($"Invalid QR format: {scannedData}");
                return;
            }
            string variant = parts[0];
            string sackName = parts[1];
            
            // Debug: Show what we're searching for
            System.Diagnostics.Debug.WriteLine($"QR Code: {scannedData}");
            System.Diagnostics.Debug.WriteLine($"Parsed - Variant: '{variant}', SackName: '{sackName}', Weight: {sackWeight}");
            
            // Update Last Scanned label to show only SackName | SackSize
            LastItem.Text = $"Last Scanned: {sackName} | {sackWeight}kg";
            // Get total available quantity for the group
            int totalAvailable = GetTotalAvailableStock(variant, sackName, sackWeight);
            
            // Debug: Show the result
            System.Diagnostics.Debug.WriteLine($"Found stock: {totalAvailable}");
            
            // Check if stock is available
            if (totalAvailable <= 0)
            {
                MessageBox.Show($"Not enough stock for {sackName}. Available quantity: {totalAvailable}", "Insufficient Stock", MessageBoxButton.OK, MessageBoxImage.Warning);
                // Optionally reset the form or just return
                return;
            }
            
            // Get price from price list (Variants table)
            decimal pricePerSack = 0;
            using (var conn = new MySqlConnection(Data.ConnectionString))
            {
                conn.Open();
                string priceQuery = "SELECT PricePerSack FROM Variants WHERE Name = @Name AND SackSize = @SackSize LIMIT 1";
                using (var cmd = new MySqlCommand(priceQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@Name", sackName);
                    cmd.Parameters.AddWithValue("@SackSize", sackWeight);
                    var result = cmd.ExecuteScalar();
                    if (result != DBNull.Value && result != null)
                        pricePerSack = Convert.ToDecimal(result);
                }
            }
            var row = new Grid { Margin = new Thickness(0, 0, 0, 5) };
            // Align columns with existing structure: Group | Quantity | Price | Total Price | Total Available | Actions
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = 120, MaxWidth = 160 }); // Group/QR Key
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); // Quantity
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = 100 }); // Price
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); // Total Price
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = 100 }); // Total Available
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) }); // Actions
            // Group/QR Key (now just SackName | SackSize)
            var groupBlock = new TextBlock { Text = $"{sackName} | {sackWeight}kg", TextAlignment = TextAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, FontWeight = FontWeights.Bold, FontSize = 14, Padding = new Thickness(5) };
            row.Children.Add(groupBlock);
            // Quantity (TextBox, editable)
            var qtyBox = new TextBox { MinWidth = 50, Text = "1", Margin = new Thickness(0, 0, 0, 0), Padding = new Thickness(5), Background = Brushes.LightGray, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            var qtyStack = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            qtyStack.Children.Add(qtyBox);
            row.Children.Add(qtyStack);
            // Price
            var priceBlock = new TextBlock { Text = pricePerSack.ToString("N2"), TextAlignment = TextAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, FontSize = 12, Padding = new Thickness(5) };
            row.Children.Add(priceBlock);
            // Total Price
            var totalBlock = new TextBlock { Text = pricePerSack.ToString("N2"), TextAlignment = TextAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, FontWeight = FontWeights.Bold, FontSize = 14, Padding = new Thickness(5) };
            row.Children.Add(totalBlock);
            // Total Available
            var availableBlock = new TextBlock { Text = totalAvailable.ToString(), TextAlignment = TextAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, FontWeight = FontWeights.Normal, FontSize = 12, Padding = new Thickness(5) };
            row.Children.Add(availableBlock);
            // Actions
            var deleteBtn = DeleteButton(scannedData);
            row.Children.Add(deleteBtn);
            Grid.SetColumn(row.Children[0], 0); // Group/QR Key
            Grid.SetColumn(row.Children[1], 1); // Quantity
            Grid.SetColumn(row.Children[2], 2); // Price
            Grid.SetColumn(row.Children[3], 3); // Total Price
            Grid.SetColumn(row.Children[4], 4); // Total Available
            Grid.SetColumn(row.Children[5], 5); // Actions
            qtyBox.TextChanged += (s, args) => {
                if (decimal.TryParse(qtyBox.Text, out decimal qtyVal) && qtyVal >= 0)
                {
                    totalBlock.Text = (qtyVal * pricePerSack).ToString("N2");
                }
                else
                {
                    totalBlock.Text = "0.00";
                }
                UpdateGrandTotal();
                ValidateForm();
            };
            ItemList.Children.Add(row);
            qtyBox.Focus();
            UpdateGrandTotal();
            ValidateForm();
        }

        // Method to reset the form when needed
        private void ResetForm()
        {
            // Clear customer details
            txtName.Text = "";
            txtContactNo.Text = "";
            txtAddress.Text = "";
            
            // Clear all items from the list
            ItemList.Children.Clear();
            AddItemsListHeader(); // Re-add the header
            
            // Clear scanned data list
            scannedDataList.Clear();
            
            // Reset last scanned item
            LastItem.Text = "No Scanned Items Yet";
            
            // Update totals
            UpdateGrandTotal();
            ValidateForm();
        }

        // Event handler for Reset Form button
        private void ResetFormButton_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("Are you sure you want to reset the form? This will clear all customer details and items.", "Confirm Reset", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                ResetForm();
            }
        }

        public class VariantPriceInfo
        {
            public TextBlock Variant { get; set; }
            public TextBlock TotalPrice { get; set; }
            public string Quantity { get; set; }
            public decimal Weight { get; set; }
            public int BatchId { get; set; }

            public VariantPriceInfo(TextBlock variant, TextBlock totalPrice, string quantity, decimal weight, int batchId)
            {
                Variant = variant;
                TotalPrice = totalPrice;
                Quantity = quantity;
                Weight = weight;
                BatchId = batchId;
            }
        }

        // Update DeductRiceFIFO to return the actual deducted quantity
        private int DeductRiceFIFO(string variant, string sackName, decimal sackSize, int quantityToDeduct)
        {
            int totalDeducted = 0;
            using (var conn = new MySqlConnection(Data.ConnectionString))
            {
                conn.Open();
                // Use same logic as GetTotalAvailableStock - search by RiceSackName and Weight only
                string query = "SELECT ID, Quantity FROM rice WHERE LOWER(RiceSackName) = LOWER(@SackName) AND ABS(Weight - @SackSize) < 0.01 AND Quantity > 0 ORDER BY STR_TO_DATE(Date, '%Y-%m-%d'), ID ASC";
                using (var cmd = new MySqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@SackName", sackName);
                    cmd.Parameters.AddWithValue("@SackSize", sackSize);
                    using (var reader = cmd.ExecuteReader())
                    {
                        var batches = new List<(int ID, int Qty)>();
                        while (reader.Read())
                        {
                            int id = reader["ID"] != DBNull.Value ? Convert.ToInt32(reader["ID"]) : 0;
                            int qty = reader["Quantity"] != DBNull.Value ? Convert.ToInt32(reader["Quantity"]) : 0;
                            batches.Add((id, qty));
                        }
                        reader.Close();
                        
                        // Debug: Show what batches were found
                        System.Diagnostics.Debug.WriteLine($"DeductRiceFIFO: Found {batches.Count} batches for {sackName} {sackSize}kg");
                        foreach (var batch in batches)
                        {
                            System.Diagnostics.Debug.WriteLine($"  Batch ID {batch.ID}: {batch.Qty} units");
                        }
                        
                        int remaining = quantityToDeduct;
                        foreach (var batch in batches)
                        {
                            if (remaining <= 0) break;
                            int deduct = Math.Min(batch.Qty, remaining);
                            string update = "UPDATE rice SET Quantity = Quantity - @Deduct WHERE ID = @ID";
                            using (var updateCmd = new MySqlCommand(update, conn))
                            {
                                updateCmd.Parameters.AddWithValue("@Deduct", deduct);
                                updateCmd.Parameters.AddWithValue("@ID", batch.ID);
                                updateCmd.ExecuteNonQuery();
                            }
                            // Check if batch should be deleted
                            string checkQuery = "SELECT Quantity, LooseRiceKg FROM rice WHERE ID = @ID";
                            using (var checkCmd = new MySqlCommand(checkQuery, conn))
                            {
                                checkCmd.Parameters.AddWithValue("@ID", batch.ID);
                                using (var reader2 = checkCmd.ExecuteReader())
                                {
                                    if (reader2.Read())
                                    {
                                        int qtyLeft = reader2["Quantity"] != DBNull.Value ? Convert.ToInt32(reader2["Quantity"]) : 0;
                                        decimal looseKg = reader2["LooseRiceKg"] != DBNull.Value ? Convert.ToDecimal(reader2["LooseRiceKg"]) : 0;
                                        if (qtyLeft == 0 && looseKg == 0)
                                        {
                                            reader2.Close();
                                            string deleteQuery = "DELETE FROM rice WHERE ID = @ID";
                                            using (var deleteCmd = new MySqlCommand(deleteQuery, conn))
                                            {
                                                deleteCmd.Parameters.AddWithValue("@ID", batch.ID);
                                                deleteCmd.ExecuteNonQuery();
                                            }
                                            // No break or continue; just proceed to next batch
                                        }
                                    }
                                }
                            }
                            totalDeducted += deduct;
                            remaining -= deduct;
                        }
                    }
                }
            }
            System.Diagnostics.Debug.WriteLine($"DeductRiceFIFO: Total deducted {totalDeducted} out of {quantityToDeduct} requested");
            return totalDeducted;
        }

        private void SubmitButton_Click(object sender, RoutedEventArgs e)
        {
            if (!HighlightInvalidFields())
            {
                MessageBox.Show("Please fill in all customer details and enter a quantity for at least one item.", "Missing Information", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (MessageBox.Show("Are you sure you want to submit this sale?", "Confirm Sale", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;
            string variantNames = string.Empty;
            string totalPrices = string.Empty;
            int latestCustomerId = 0;
            decimal totalAmount = 0;
            // 1. Check all scanned items for stock before any deduction or sale
            var itemsToSell = new List<(string qrKey, string variant, string sackName, decimal sackSize, decimal qty, string price, string totalPrice, Grid row)>();
            foreach (var child in ItemList.Children)
            {
                if (child is Grid row && row.Children.Count > 5)
                {
                    string qrKey = null;
                    string variant = null;
                    string sackName = null;
                    decimal sackSize = 0;
                    bool isBulk = false;

                    // Detect if this is a bulk rice row (StackPanel has ComboBox + TextBlock with label 'Bulk')
                    if (row.Children[0] is StackPanel groupStack &&
                        groupStack.Children.Count > 1 &&
                        groupStack.Children[0] is ComboBox variantComboBox &&
                        groupStack.Children[1] is TextBlock bulkLabel &&
                        (bulkLabel.Text?.Trim().Equals("Bulk", StringComparison.OrdinalIgnoreCase) ?? false))
                    {
                        // Bulk rice row
                        variant = variantComboBox.SelectedItem?.ToString();
                        sackName = variant;
                        sackSize = 0; // or use a special value for bulk
                        isBulk = true;
                    }
                    else if (row.Children[0] is TextBlock groupBlock)
                    {
                        // Sack rice row (from QR scan)
                        qrKey = groupBlock.Text;
                        var parts = qrKey.Split('|');
                        if (parts.Length == 2)
                        {
                            sackName = parts[0].Trim();
                            decimal.TryParse(parts[1].Replace("kg", "").Trim(), out sackSize);
                            variant = sackName;
                        }
                    }
                    else if (row.Children[0] is StackPanel manualGroupStack &&
                             manualGroupStack.Children.Count > 0 &&
                             manualGroupStack.Children[0] is ComboBox manualVariantComboBox)
                    {
                        // Manual sack rice row (from Add Sack Rice button)
                        string selectedItem = manualVariantComboBox.SelectedItem?.ToString();
                        if (!string.IsNullOrEmpty(selectedItem))
                        {
                            // Parse "Variety Name (50kg)" format
                            var match = System.Text.RegularExpressions.Regex.Match(selectedItem, @"^(.+?)\s*\((\d+(?:\.\d+)?)kg\)$");
                            if (match.Success)
                            {
                                sackName = match.Groups[1].Value.Trim();
                                decimal.TryParse(match.Groups[2].Value, out sackSize);
                                variant = sackName;
                                qrKey = "Manual"; // Mark as manual entry
                            }
                        }
                    }

                    // Quantity
                    decimal qty = 0;
                    if (row.Children[1] is TextBox qtyBox)
                        decimal.TryParse(qtyBox.Text, out qty);
                    else if (row.Children[1] is StackPanel qtyStack && qtyStack.Children.Count > 0 && qtyStack.Children[0] is TextBox qtyBox2)
                        decimal.TryParse(qtyBox2.Text, out qty);

                    // Price and total
                    var priceBlock = row.Children[2] as TextBlock;
                    var totalBlock = row.Children[3] as TextBlock;

                    // For sack rice, check available stock and use FIFO
                    if (!isBulk)
                    {
                        int totalAvailable = GetTotalAvailableStock(variant, sackName, sackSize);
                        if (qty > totalAvailable)
                        {
                            var result = MessageBox.Show($"Not enough stock for {sackName}. Available quantity: {totalAvailable}\n\nWould you like to reset the form?", "Insufficient Stock", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                            if (result == MessageBoxResult.Yes)
                            {
                                ResetForm();
                            }
                            return;
                        }
                        itemsToSell.Add((qrKey, variant, sackName, sackSize, qty, priceBlock?.Text ?? "0", totalBlock?.Text ?? "0", row));
                    }
                    // For bulk rice, check total available bulk kg and just deduct
                    else if (isBulk)
                    {
                        decimal availableBulk = 0;
                        using (var conn = new MySqlConnection(Data.ConnectionString))
                        {
                            conn.Open();
                            // Use RiceSackName instead of Variant to match brands correctly
                            // Only count records with LooseRiceKg > 0 (bulk rice)
                            string query = "SELECT SUM(LooseRiceKg) FROM rice WHERE RiceSackName = @RiceSackName AND LooseRiceKg > 0";
                            using (var cmd = new MySqlCommand(query, conn))
                            {
                                cmd.Parameters.AddWithValue("@RiceSackName", variant);
                                var result = cmd.ExecuteScalar();
                                if (result != DBNull.Value && result != null)
                                    availableBulk = Convert.ToDecimal(result);
                            }
                        }
                        if (qty > availableBulk)
                        {
                            MessageBox.Show($"Not enough bulk rice for {variant}. Available: {availableBulk:N2} kg");
                            return;
                        }
                        itemsToSell.Add(("Bulk", variant, sackName, 0, qty, priceBlock?.Text ?? "0", totalBlock?.Text ?? "0", row));
                    }
                }
            }
            if (itemsToSell.Count == 0)
            {
                MessageBox.Show("No valid items to sell. Please check your items and try again.");
                return;
            }
            // 2. If all items have enough stock, proceed with sale and FIFO deduction
            foreach (var item in itemsToSell)
            {
                if (item.sackSize > 0) // Sack rice: use FIFO
                {
                    int actuallyDeducted = DeductRiceFIFO(item.variant, item.sackName, item.sackSize, (int)item.qty);
                    if (actuallyDeducted < item.qty)
                    {
                        MessageBox.Show($"Unexpected error: Could not deduct full quantity for {item.variant}. Only {actuallyDeducted} deducted.");
                        return;
                    }
                }
                else // Bulk rice: just deduct from total available
                {
                    decimal qtyToDeduct = item.qty; // support decimal
                    using (var conn = new MySqlConnection(Data.ConnectionString))
                    {
                        conn.Open();
                        // Deduct from the oldest batches first (FIFO)
                        // Use RiceSackName instead of Variant to match brands correctly
                        // Use STR_TO_DATE for proper date sorting regardless of date format
                        string selectQuery = "SELECT ID, LooseRiceKg FROM rice WHERE RiceSackName = @RiceSackName AND LooseRiceKg > 0 ORDER BY STR_TO_DATE(Date, '%Y-%m-%d'), ID ASC";
                        using (var selectCmd = new MySqlCommand(selectQuery, conn))
                        {
                            selectCmd.Parameters.AddWithValue("@RiceSackName", item.variant);
                            using (var reader = selectCmd.ExecuteReader())
                            {
                                var batchList = new List<(int id, decimal available)>();
                                while (reader.Read())
                                {
                                    int id = Convert.ToInt32(reader["ID"]);
                                    decimal available = Convert.ToDecimal(reader["LooseRiceKg"]);
                                    batchList.Add((id, available));
                                }
                                reader.Close();
                                foreach (var batch in batchList)
                                {
                                    if (qtyToDeduct <= 0) break;
                                    decimal deduct = Math.Min(qtyToDeduct, batch.available);
                                    qtyToDeduct -= deduct;
                                    string update = "UPDATE rice SET LooseRiceKg = LooseRiceKg - @Deduct WHERE ID = @ID";
                                    using (var updateCmd = new MySqlCommand(update, conn))
                                    {
                                        updateCmd.Parameters.AddWithValue("@Deduct", deduct);
                                        updateCmd.Parameters.AddWithValue("@ID", batch.id);
                                        updateCmd.ExecuteNonQuery();
                                    }
                                }
                            }
                        }
                    }
                }
            }
            // 3. Only now insert customer and sale records
            try
            {
                using (MySqlConnection conn = new MySqlConnection(Data.ConnectionString))
                {
                    conn.Open();
                    string insertCustomerQuery = "INSERT INTO customer (Date, Name, ContactNo, Address) VALUES (@Date, @Name, @ContactNo, @Address)";
                    using (MySqlCommand cmd = new MySqlCommand(insertCustomerQuery, conn))
                    {
                        string Date = DateTime.Now.ToString("MMMM dd yyyy");
                        string Name = txtName.Text;
                        string ContactNo = txtContactNo.Text;
                        string Address = txtAddress.Text;
                        cmd.Parameters.AddWithValue("@Date", Date);
                        cmd.Parameters.AddWithValue("@Name", Name);
                        cmd.Parameters.AddWithValue("@ContactNo", ContactNo);
                        cmd.Parameters.AddWithValue("@Address", Address);
                        cmd.ExecuteNonQuery();
                    }
                    string getCustomerIdQuery = "SELECT `ID` FROM `customer` ORDER BY `ID` DESC LIMIT 1";
                    using (MySqlCommand cmd = new MySqlCommand(getCustomerIdQuery, conn))
                    {
                        object result = cmd.ExecuteScalar();
                        if (result != null)
                        {
                            latestCustomerId = Convert.ToInt32(result);
                        }
                    }
                    int itemIndex = 1;
                    string message = $"Customer ID: {latestCustomerId}\n\nOrder Summary:\n-------------------------\n";
                    foreach (var item in itemsToSell)
                    {
                        // Parse unit price and quantity as decimals
                        decimal unitPrice = 0;
                        decimal.TryParse(item.price, out unitPrice);
                        decimal quantity = item.qty; // always decimal
                        decimal totalPrice = unitPrice * quantity;
                        totalAmount += totalPrice;
                        // Distinguish between sack and bulk rice in the item name
                        string itemName = item.sackSize > 0
                            ? $"{item.sackName} | {item.sackSize}kg" // Sack rice
                            : $"{item.sackName} (Bulk)";             // Bulk rice
                        // Insert into item table (save total price in Price column)
                        string insertItemQuery = "INSERT INTO `item`(`Date`, `Customer_ID`, `Name`, `Price`, `Quantity`) VALUES (@Date, @CustomerId, @Name, @Price, @Quantity)";
                        using (MySqlCommand insertItemCmd = new MySqlCommand(insertItemQuery, conn))
                        {
                            insertItemCmd.Parameters.AddWithValue("@Date", DateTime.Now.ToString("MMMM dd yyyy"));
                            insertItemCmd.Parameters.AddWithValue("@CustomerId", latestCustomerId);
                            insertItemCmd.Parameters.AddWithValue("@Name", itemName);
                            insertItemCmd.Parameters.AddWithValue("@Price", totalPrice);
                            insertItemCmd.Parameters.AddWithValue("@Quantity", quantity);
                            insertItemCmd.ExecuteNonQuery();
                        }
                        // Get available for this brand (sack or bulk)
                        decimal available = 0;
                        if (item.sackSize > 0)
                        {
                            available = GetTotalAvailableStock(item.variant, item.sackName, item.sackSize);
                        }
                        else
                        {
                            using (var availConn = new MySqlConnection(Data.ConnectionString))
                            {
                                availConn.Open();
                                // Use RiceSackName instead of Variant to match brands correctly
                                // Only count records with LooseRiceKg > 0 (bulk rice)
                                string availQuery = "SELECT SUM(LooseRiceKg) FROM rice WHERE RiceSackName = @RiceSackName AND LooseRiceKg > 0";
                                using (var availCmd = new MySqlCommand(availQuery, availConn))
                                {
                                    availCmd.Parameters.AddWithValue("@RiceSackName", item.variant);
                                    var availResult = availCmd.ExecuteScalar();
                                    if (availResult != DBNull.Value && availResult != null)
                                        available = Convert.ToDecimal(availResult);
                                }
                            }
                        }
                        // Determine the unit and format based on whether it's sack rice or bulk rice
                        string unit = item.sackSize > 0 ? "sacks" : "kg";
                        string qtyFormat = item.sackSize > 0 ? "N0" : "N2"; // sacks = whole numbers, kg = decimals
                        string availFormat = item.sackSize > 0 ? "N0" : "N2"; // sacks = whole numbers, kg = decimals
                        message += $"{itemIndex}. {item.sackName}\n" +
                                   $"   • Total Price: ₱{Convert.ToDecimal(item.totalPrice):N2}\n" +
                                   $"   • Quantity: {item.qty.ToString(qtyFormat)} {unit}\n" +
                                   $"   • Available: {available.ToString(availFormat)} {unit}\n\n";
                        itemIndex++;
                    }
                    message += "-------------------------\n\nThank you for your purchase!";
                    MessageBox.Show(message, "Order Complete", MessageBoxButton.OK, MessageBoxImage.Information);

                    // Update the customer table with the correct total price
                    string updateCustomerQuery = "UPDATE customer SET TotalPrice = @TotalPrice WHERE ID = @CustomerId";
                    using (var updateCmd = new MySqlCommand(updateCustomerQuery, conn))
                    {
                        updateCmd.Parameters.AddWithValue("@TotalPrice", totalAmount);
                        updateCmd.Parameters.AddWithValue("@CustomerId", latestCustomerId);
                        updateCmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error: {ex.Message}");
            }
            // After successful sale:
            txtName.Text = "";
            txtContactNo.Text = "";
            txtAddress.Text = "";
            ItemList.Children.Clear();
            // Re-add the header row after clearing
            AddItemsListHeader();
            scannedDataList.Clear();
            variantPriceList.Clear();
            LastItem.Text = "No Scanned Items Yet";
            ValidateForm();
            // After successful sale creation, log the action using actual DB data
            try
            {
                using (var conn = new MySqlConnection(Data.ConnectionString))
                {
                    conn.Open();
                    // Get customer info and total
                    string customerQuery = "SELECT Name, TotalPrice FROM customer WHERE ID = @CustomerId LIMIT 1";
                    string customerName = "";
                    decimal total = 0;
                    using (var cmd = new MySqlCommand(customerQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@CustomerId", latestCustomerId);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                customerName = reader["Name"].ToString();
                                total = reader["TotalPrice"] != DBNull.Value ? Convert.ToDecimal(reader["TotalPrice"]) : 0;
                            }
                        }
                    }
                    // Get all items for this customer
                    string itemQuery = "SELECT Name, SUM(Quantity) as Count FROM item WHERE Customer_ID = @CustomerId GROUP BY Name";
                    List<string> itemSummaries = new List<string>();
                    using (var cmd = new MySqlCommand(itemQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@CustomerId", latestCustomerId);
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                string name = reader["Name"].ToString();
                                int count = Convert.ToInt32(reader["Count"]);
                                itemSummaries.Add($"{count} x {name}");
                            }
                        }
                    }
                    string itemsSummary = string.Join(", ", itemSummaries);
                    UserLogger.Log("Add Sale", $"Customer: {customerName}, Items: {itemsSummary}, Total: {total}");
                }
            }
            catch (Exception ex)
            {
                // Optionally log or show error
                UserLogger.Log("Add Sale (Log Error)", $"Error logging sale for customer ID {latestCustomerId}: {ex.Message}");
            }
        }

        private Button WeightUnitButton(decimal pricePerSack, decimal pricePerKilo, TextBlock priceTextBlock)
        {
            var button = new Button { Content = "Sack", MinWidth = 30 };
            return button;
        }
        private string GetVariantName(string scannedData)
        {
            // Look up rice batch by ID, then get the variant name
            string query = "SELECT Variant FROM rice WHERE ID = @scannedData";
            using (MySqlConnection conn = new MySqlConnection(Data.ConnectionString))
            {
                conn.Open();
                MySqlCommand cmd = new MySqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@scannedData", scannedData);
                var variantObj = cmd.ExecuteScalar();
                if (variantObj == null || variantObj == DBNull.Value)
                {
                    MessageBox.Show($"No rice batch found for scanned ID: {scannedData}", "Batch Not Found");
                    return "Unknown";
                }
                var variant = variantObj.ToString();
                // Get the display name from variants table
                string vQuery = "SELECT Name FROM variants WHERE Name = @variant";
                MySqlCommand vCmd = new MySqlCommand(vQuery, conn);
                vCmd.Parameters.AddWithValue("@variant", variant);
                var nameObj = vCmd.ExecuteScalar();
                if (nameObj == null || nameObj == DBNull.Value)
                {
                    MessageBox.Show($"No variant found in variants table for: {variant}", "Variant Not Found");
                    return variant;
                }
                return nameObj.ToString();
            }
        }
        private (decimal, decimal) GetVariantPrices(string scannedData)
        {
            // Look up rice batch by ID, then get the variant and weight, then get prices
            string query = "SELECT Variant, Weight FROM rice WHERE ID = @scannedData";
            using (MySqlConnection conn = new MySqlConnection(Data.ConnectionString))
            {
                conn.Open();
                MySqlCommand cmd = new MySqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@scannedData", scannedData);
                string variant = null;
                decimal weight = 0;
                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        variant = reader["Variant"] != DBNull.Value ? reader["Variant"].ToString() : null;
                        weight = reader["Weight"] != DBNull.Value ? Convert.ToDecimal(reader["Weight"]) : 0;
                    }
                }
                if (!string.IsNullOrEmpty(variant) && weight > 0)
                {
                    string vQuery = "SELECT PricePerSack, PricePerKilo FROM variants WHERE Name = @variant AND SackSize = @weight";
                    MySqlCommand vCmd = new MySqlCommand(vQuery, conn);
                    vCmd.Parameters.AddWithValue("@variant", variant);
                    vCmd.Parameters.AddWithValue("@weight", weight);
                    using (var vReader = vCmd.ExecuteReader())
                    {
                        if (vReader.Read())
                        {
                            decimal pricePerSack = vReader["PricePerSack"] != DBNull.Value ? Convert.ToDecimal(vReader["PricePerSack"]) : 0;
                            decimal pricePerKilo = vReader["PricePerKilo"] != DBNull.Value ? Convert.ToDecimal(vReader["PricePerKilo"]) : 0;
                            return (pricePerSack, pricePerKilo);
                        }
                        else
                        {
                            MessageBox.Show($"No price found in variants table for: {variant} ({weight}kg)", "Price Not Found");
                            return (0, 0);
                        }
                    }
                }
                else
                {
                    MessageBox.Show($"No rice batch found for scanned ID: {scannedData}", "Batch Not Found");
                    return (0, 0);
                }
            }
        }
        private Button DeleteButton(string scannedData)
        {
            var button = new Button
            {
                Content = "Delete",
                Style = (Style)FindResource("DeleteButtonStyle"),
                Width = 80,
                Height = 30,
                Margin = new Thickness(0),
            };

            button.Click += (sender, args) =>
            {
                // For QR codes (sack rice), remove from qrtable if it's a numeric ID
                if (int.TryParse(scannedData, out int qrId))
                {
                    string query = "DELETE FROM qrtable WHERE scanned_data = @scannedData";
                    try
                    {
                        using (MySqlConnection conn = new MySqlConnection(Data.ConnectionString))
                        {
                            conn.Open();
                            MySqlCommand cmd = new MySqlCommand(query, conn);
                            cmd.Parameters.AddWithValue("@scannedData", scannedData);
                            int rowsAffected = cmd.ExecuteNonQuery();
                            if (rowsAffected > 0)
                            {
                                // Remove from scannedDataList to prevent re-adding
                                scannedDataList.Remove(scannedData);
                                RemoveRowFromStackPanel(scannedData);
                                UpdateGrandTotal();
                                ValidateForm();
                            }
                            else
                            {
                                RemoveRowFromStackPanel(scannedData);
                                UpdateGrandTotal();
                                ValidateForm();
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Error: {ex.Message}");
                    }
                }
                else
                {
                    // For bulk rice or non-numeric QR codes, just remove from UI
                    RemoveRowFromStackPanel(scannedData);
                    // Also remove from scannedDataList to prevent re-adding
                    scannedDataList.Remove(scannedData);
                    UpdateGrandTotal();
                    ValidateForm();
                }
            };

            return button;
        }
        private void RemoveRowFromStackPanel(string scannedData)
        {
            foreach (var child in ItemList.Children)
            {
                if (child is Grid grid)
                {
                    // For sack rice: check if the first child (TextBlock) contains the sack name and size
                    if (grid.Children.Count > 0 && grid.Children[0] is TextBlock groupBlock)
                    {
                        string groupText = groupBlock.Text;
                        // Parse the scannedData to get sack name and size
                        var parts = scannedData.Split('|');
                        if (parts.Length == 3)
                        {
                            string sackName = parts[1];
                            decimal sackSize;
                            if (decimal.TryParse(parts[2], out sackSize))
                            {
                                string expectedText = $"{sackName} | {sackSize}kg";
                                if (groupText == expectedText)
                                {
                                    ItemList.Children.Remove(grid);
                                    return;
                                }
                            }
                        }
                    }
                    
                    // For bulk rice: check if there's a Border with TextBlock containing the scannedData
                    var border = grid.Children.OfType<Border>()
                        .FirstOrDefault(b => b.Child is TextBlock textBlock && textBlock.Text == scannedData);

                    if (border != null)
                    {
                        ItemList.Children.Remove(grid);
                        return;
                    }
                }
            }
        }
        private void StartPolling()
        {
            timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(1)
            };
            timer.Tick += (sender, args) => LoadItem();
            timer.Start();
        }
        private void GetLastItem()
        {
            string id = null;
            string query = "SELECT scanned_data FROM qrtable ORDER BY id DESC LIMIT 1";
            try
            {
                using (MySqlConnection conn = new MySqlConnection(Data.ConnectionString))
                {
                    conn.Open();
                    MySqlCommand cmd = new MySqlCommand(query, conn);
                    object result = cmd.ExecuteScalar();

                    if (result != null)
                    {
                        string lastItem = result.ToString();
                        id = lastItem;
                    }
                    else
                    {
                        LastItem.Text = "No Scanned Items Yet";
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error: {ex.Message}");
            }            
            if (id != null)
            {
                string query2 = $"SELECT Name FROM variants WHERE ID = '{id}' LIMIT 1";
                try
                {
                    using (MySqlConnection conn = new MySqlConnection(Data.ConnectionString))
                    {
                        conn.Open();
                        MySqlCommand cmd2 = new MySqlCommand(query2, conn);
                        object result2 = cmd2.ExecuteScalar();

                        if (result2 != null)
                        {
                            string variantName = result2.ToString();
                            LastItem.Text = "Selected Item: " + variantName;
                        }
                        else
                        {
                            LastItem.Text = "Item Not Available";
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error: {ex.Message}");
                }
            }
        }

        private void AddBulkRiceButton_Click(object sender, RoutedEventArgs e)
        {
            LoadBulkRiceVariants();
            if (bulkRiceVariants.Count == 0)
            {
                MessageBox.Show("No bulk rice variants available.");
                return;
            }
            var row = new Grid { Margin = new Thickness(0, 0, 0, 5) };
            // Align columns with sack rice: Group | Quantity | Price | Total Price | Total Available | Actions
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = 120, MaxWidth = 160 }); // Group (allow more space for ComboBox + "Bulk" text)
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); // Quantity
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = 100 }); // Price
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); // Total Price
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = 100 }); // Total Available
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) }); // Actions
            // Group (ComboBox + 'Bulk') - fix overlap by constraining width but allow space for "Bulk" text
            var groupStack = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            var variantComboBox = new ComboBox { Width = 100, MaxWidth = 100, Margin = new Thickness(0, 0, 5, 0), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            foreach (var v in bulkRiceVariants)
            {
                variantComboBox.Items.Add(v.RiceSackName);
            }
            variantComboBox.SelectedIndex = 0;
            var bulkText = new TextBlock { Text = "Bulk", Margin = new Thickness(5, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, FontWeight = FontWeights.Bold, FontSize = 13 };
            groupStack.Children.Add(variantComboBox);
            groupStack.Children.Add(bulkText);
            row.Children.Add(groupStack);
            // Quantity (TextBox)
            var qtyBox = new TextBox { MinWidth = 50, Text = "1.00", Margin = new Thickness(0, 0, 0, 0), Padding = new Thickness(5), Background = Brushes.LightGray, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            row.Children.Add(qtyBox);
            // Price (per kg)
            var priceBlock = new TextBlock { Text = "0.00", TextAlignment = TextAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, FontSize = 12, Padding = new Thickness(5) };
            row.Children.Add(priceBlock);
            // Total Price
            var totalBlock = new TextBlock { Text = "0.00", TextAlignment = TextAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, FontWeight = FontWeights.Bold, FontSize = 14, Padding = new Thickness(5) };
            row.Children.Add(totalBlock);
            // Total Available (kg)
            var availableBlock = new TextBlock { Text = "0", TextAlignment = TextAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, FontWeight = FontWeights.Normal, FontSize = 12, Padding = new Thickness(5) };
            row.Children.Add(availableBlock);
            // Actions (Delete button with consistent style and size)
            var deleteBtn = new Button 
            { 
                Content = "Delete", 
                Style = (Style)FindResource("DeleteButtonStyle"), 
                Width = 80, 
                Height = 30,
                Margin = new Thickness(0),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            deleteBtn.Click += (s, args) => { ItemList.Children.Remove(row); UpdateGrandTotal(); ValidateForm(); };
            Grid.SetColumn(deleteBtn, 5);
            row.Children.Add(deleteBtn);
            Grid.SetColumn(row.Children[0], 0); // Group
            Grid.SetColumn(row.Children[1], 1); // Quantity
            Grid.SetColumn(row.Children[2], 2); // Price
            Grid.SetColumn(row.Children[3], 3); // Total Price
            Grid.SetColumn(row.Children[4], 4); // Total Available
            Grid.SetColumn(row.Children[5], 5); // Actions
            // Helper to get price per kilo for a variant
            decimal GetPricePerKilo(string variantName)
            {
                using (var conn = new MySqlConnection(Data.ConnectionString))
                {
                    conn.Open();
                    // Fix: Add SackSize filter to ensure we get the correct bulk rice price
                    string query = "SELECT PricePerKilo FROM Variants WHERE Name = @Name AND (SackSize IS NULL OR SackSize = 0) LIMIT 1";
                    using (var cmd = new MySqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Name", variantName);
                        var result = cmd.ExecuteScalar();
                        if (result != DBNull.Value && result != null)
                            return Convert.ToDecimal(result);
                    }
                }
                return 0;
            }
            // Helper to get available bulk kg for a variant (using RiceSackName for brands like Dinorado, Jasmine, Standard Rice)
            decimal GetAvailableBulkKg(string variantName)
            {
                using (var conn = new MySqlConnection(Data.ConnectionString))
                {
                    conn.Open();
                    // Use RiceSackName instead of Variant to match brands correctly
                    // Only count records with LooseRiceKg > 0 (bulk rice)
                    string query = "SELECT SUM(LooseRiceKg) FROM rice WHERE RiceSackName = @RiceSackName AND LooseRiceKg > 0";
                    using (var cmd = new MySqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@RiceSackName", variantName);
                        var result = cmd.ExecuteScalar();
                        if (result != DBNull.Value && result != null)
                            return Convert.ToDecimal(result);
                    }
                }
                return 0;
            }
            // Update price, total, and available for this row
            void UpdateRowPriceAndTotal()
            {
                string selectedVariant = variantComboBox.SelectedItem?.ToString();
                decimal pricePerKilo = GetPricePerKilo(selectedVariant);
                priceBlock.Text = pricePerKilo.ToString("N2");
                decimal availableKg = GetAvailableBulkKg(selectedVariant);
                availableBlock.Text = availableKg.ToString("N2");
                if (decimal.TryParse(qtyBox.Text, out decimal qtyVal))
                {
                    totalBlock.Text = (qtyVal * pricePerKilo).ToString("N2");
                }
                else
                {
                    totalBlock.Text = "0.00";
                }
                UpdateGrandTotal();
                ValidateForm();
            }
            variantComboBox.SelectionChanged += (s, args) => UpdateRowPriceAndTotal();
            qtyBox.TextChanged += (s, args) => UpdateRowPriceAndTotal();
            // Initialize price, total, and available
            UpdateRowPriceAndTotal();
            ItemList.Children.Add(row);
            qtyBox.Focus();
            UpdateGrandTotal();
            ValidateForm(); // Ensure validation runs after adding the row
        }

        private void AddSackRiceButton_Click(object sender, RoutedEventArgs e)
        {
            LoadSackRiceVariants();
            if (sackRiceVariants.Count == 0)
            {
                MessageBox.Show("No sack rice variants available.");
                return;
            }

            var row = new Grid { Margin = new Thickness(0, 0, 0, 5) };
            // Align columns with existing structure: Group | Quantity | Price | Total Price | Total Available | Actions
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = 120, MaxWidth = 160 }); // Group (allow more space for ComboBox + "Bulk" text)
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); // Quantity
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = 100 }); // Price
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); // Total Price
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = 100 }); // Total Available
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) }); // Actions

            // Group (ComboBox with variety and sack size) - de-duped and tied to size - fix overlap
            var groupStack = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            var variantComboBox = new ComboBox { Width = 150, MaxWidth = 150, Margin = new Thickness(0, 0, 5, 0), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };

            foreach (var v in sackRiceVariants
                .GroupBy(x => new { Name = (string)x.RiceSackName, Size = (decimal)x.SackSize })
                .OrderBy(g => g.Key.Name).ThenBy(g => g.Key.Size))
            {
                variantComboBox.Items.Add($"{v.Key.Name} ({v.Key.Size}kg)");
            }
            if (variantComboBox.Items.Count > 0) variantComboBox.SelectedIndex = 0;

            groupStack.Children.Add(variantComboBox);
            Grid.SetColumn(groupStack, 0);
            row.Children.Add(groupStack);

            // Quantity
            var qtyBox = new TextBox { Text = "1", HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Width = 60, Background = Brushes.LightGray, Padding = new Thickness(5) };
            Grid.SetColumn(qtyBox, 1);
            row.Children.Add(qtyBox);

            // Price (read-only, shows price per sack)
            var priceBlock = new TextBlock { Text = "0.00", HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, FontSize = 12, Padding = new Thickness(5) };
            Grid.SetColumn(priceBlock, 2);
            row.Children.Add(priceBlock);

            // Total Price (calculated) - make it bold to match other rows
            var totalBlock = new TextBlock { Text = "0.00", HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, FontWeight = FontWeights.Bold, FontSize = 14, Padding = new Thickness(5) };
            Grid.SetColumn(totalBlock, 3);
            row.Children.Add(totalBlock);

            // Total Available (shows available quantity)
            var availableBlock = new TextBlock { Text = "0", HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, FontWeight = FontWeights.Normal, FontSize = 12, Padding = new Thickness(5) };
            Grid.SetColumn(availableBlock, 4);
            row.Children.Add(availableBlock);

            // Actions (Delete button with consistent size)
            var deleteButton = new Button 
            { 
                Content = "Delete", 
                Style = (Style)FindResource("DeleteButtonStyle"), 
                Width = 80, 
                Height = 30,
                Margin = new Thickness(0),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            deleteButton.Click += (s, args) =>
            {
                ItemList.Children.Remove(row);
                UpdateGrandTotal();
                ValidateForm();
            };
            Grid.SetColumn(deleteButton, 5);
            row.Children.Add(deleteButton);

            // Helper methods for this row
            decimal GetSelectedSackSize()
            {
                if (variantComboBox.SelectedItem == null) return 0;
                string selected = variantComboBox.SelectedItem.ToString();
                var m = System.Text.RegularExpressions.Regex.Match(selected, @"^(.+?)\s*\((\d+(?:\.\d+)?)kg\)$");
                if (m.Success && decimal.TryParse(m.Groups[2].Value, out decimal size)) return size;
                return 0;
            }

            string GetSelectedVariantName()
            {
                if (variantComboBox.SelectedItem == null) return "";
                string selected = variantComboBox.SelectedItem.ToString();
                var m = System.Text.RegularExpressions.Regex.Match(selected, @"^(.+?)\s*\((\d+(?:\.\d+)?)kg\)$");
                if (m.Success) return m.Groups[1].Value.Trim();
                return "";
            }

            decimal GetPricePerSack(string variantName, decimal sackSize)
            {
                var variant = sackRiceVariants.FirstOrDefault(v => v.RiceSackName == variantName && v.SackSize == sackSize);
                if (variant != null && variant.PricePerSack > 0) return variant.PricePerSack;
                // Fallback: query price list directly to avoid 0.00 price
                using (var conn = new MySqlConnection(Data.ConnectionString))
                {
                    conn.Open();
                    string q = "SELECT PricePerSack FROM Variants WHERE Name = @Name AND SackSize = @Size LIMIT 1";
                    using (var cmd = new MySqlCommand(q, conn))
                    {
                        cmd.Parameters.AddWithValue("@Name", variantName);
                        cmd.Parameters.AddWithValue("@Size", sackSize);
                        var res = cmd.ExecuteScalar();
                        if (res != null && res != DBNull.Value) return Convert.ToDecimal(res);
                    }
                }
                return 0;
            }

            int GetAvailableQuantity(string variantName, decimal sackSize)
            {
                // Always compute live from rice table to be FIFO-accurate and current
                using (var conn = new MySqlConnection(Data.ConnectionString))
                {
                    conn.Open();
                    string q = @"SELECT COALESCE(SUM(Quantity),0) FROM rice 
                                 WHERE LOWER(RiceSackName) = LOWER(@Name) AND ABS(Weight - @Size) < 0.01";
                    using (var cmd = new MySqlCommand(q, conn))
                    {
                        cmd.Parameters.AddWithValue("@Name", variantName);
                        cmd.Parameters.AddWithValue("@Size", sackSize);
                        var res = cmd.ExecuteScalar();
                        return res != null && res != DBNull.Value ? Convert.ToInt32(res) : 0;
                    }
                }
            }

            // Update price, total, and available for this row
            void UpdateRowPriceAndTotal()
            {
                string selectedVariant = GetSelectedVariantName();
                decimal sackSize = GetSelectedSackSize();
                decimal pricePerSack = GetPricePerSack(selectedVariant, sackSize);
                // Use the same availability logic as QR/scanned items
                // Use RiceSackName (not variant table name) for accurate match, and trim to avoid whitespace mismatches
                int availableQty = 0;
                try
                {
                    using (var conn = new MySqlConnection(Data.ConnectionString))
                    {
                        conn.Open();
                        string q = @"SELECT COALESCE(SUM(Quantity),0) FROM rice 
                                     WHERE LOWER(TRIM(RiceSackName)) = LOWER(TRIM(@Name)) 
                                       AND ABS(Weight - @Size) < 0.01";
                        using (var cmd = new MySqlCommand(q, conn))
                        {
                            cmd.Parameters.AddWithValue("@Name", selectedVariant);
                            cmd.Parameters.AddWithValue("@Size", sackSize);
                            var res = cmd.ExecuteScalar();
                            availableQty = res != null && res != DBNull.Value ? Convert.ToInt32(res) : 0;
                        }
                    }
                }
                catch { availableQty = 0; }
                
                priceBlock.Text = pricePerSack.ToString("N2");
                availableBlock.Text = availableQty.ToString();
                
                if (decimal.TryParse(qtyBox.Text, out decimal qtyVal))
                {
                    totalBlock.Text = (qtyVal * pricePerSack).ToString("N2");
                }
                else
                {
                    totalBlock.Text = "0.00";
                }
                UpdateGrandTotal();
                ValidateForm();
            }

            variantComboBox.SelectionChanged += (s, args) => UpdateRowPriceAndTotal();
            qtyBox.TextChanged += (s, args) => UpdateRowPriceAndTotal();

            // Initialize price, total, and available
            UpdateRowPriceAndTotal();
            ItemList.Children.Add(row);
            qtyBox.Focus();
            UpdateGrandTotal();
            ValidateForm(); // Ensure validation runs after adding the row
        }

        private void CancelBulkRiceSale_Click(object sender, RoutedEventArgs e)
        {
            // This method is no longer needed as BulkRiceForm is removed.
            // Keeping it for now, but it will do nothing.
        }

        private void LoadBulkRiceVariants()
        {
            bulkRiceVariants.Clear();
            using (var conn = new MySqlConnection(Data.ConnectionString))
            {
                conn.Open();
                // Fix: Only select variants with proper bulk rice prices (SackSize IS NULL OR SackSize = 0)
                string query = @"SELECT rice.RiceSackName, SUM(rice.LooseRiceKg) AS LooseRiceKg
                                 FROM rice
                                 INNER JOIN Variants ON rice.RiceSackName = Variants.Name
                                 WHERE rice.LooseRiceKg > 0 
                                 AND Variants.PricePerKilo > 0 
                                 AND (Variants.SackSize IS NULL OR Variants.SackSize = 0)
                                 GROUP BY rice.RiceSackName";
                using (var cmd = new MySqlCommand(query, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        bulkRiceVariants.Add(new {
                            RiceSackName = reader["RiceSackName"].ToString(),
                            LooseRiceKg = Convert.ToDecimal(reader["LooseRiceKg"])
                        });
                    }
                }
            }
        }

        private void LoadSackRiceVariants()
        {
            sackRiceVariants.Clear();
            using (var conn = new MySqlConnection(Data.ConnectionString))
            {
                conn.Open();
                // Get sack rice variants with available quantities and exact sack sizes (deduped)
                string query = @"SELECT 
                                    r.RiceSackName, 
                                    r.Weight AS SackSize,
                                    SUM(r.Quantity) AS TotalQuantity,
                                    v.PricePerSack
                                 FROM rice r
                                 INNER JOIN variants v 
                                   ON v.Name = r.RiceSackName 
                                  AND v.SackSize = r.Weight
                                 WHERE r.Quantity > 0 
                                   AND r.Weight > 0
                                   AND v.PricePerSack > 0
                                 GROUP BY r.RiceSackName, r.Weight, v.PricePerSack
                                 HAVING TotalQuantity > 0
                                 ORDER BY r.RiceSackName, r.Weight";
                using (var cmd = new MySqlCommand(query, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        sackRiceVariants.Add(new {
                            RiceSackName = reader["RiceSackName"].ToString(),
                            SackSize = Convert.ToDecimal(reader["SackSize"]),
                            TotalQuantity = Convert.ToInt32(reader["TotalQuantity"]),
                            PricePerSack = Convert.ToDecimal(reader["PricePerSack"])
                        });
                    }
                }
            }
        }

        private void BulkRiceVariantComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // This method is no longer needed as BulkRiceVariantComboBox is removed.
            // Keeping it for now, but it will do nothing.
        }

        private void AddBulkRiceSale_Click(object sender, RoutedEventArgs e)
        {
            // This method is no longer needed as BulkRiceForm is removed.
            // Keeping it for now, but it will do nothing.
        }

        private string ExtractBatchId(string qrContent)
        {
            foreach (var line in qrContent.Split('\n'))
            {
                if (line.Trim().StartsWith("Batch ID:"))
                {
                    return line.Split(':')[1].Trim();
                }
            }
            return null;
        }

        // Helper to parse new QR format
        private (string Variant, string SackName, decimal SackSize) ParseQRContent(string qrContent)
        {
            var parts = qrContent.Split('|');
            if (parts.Length == 3 && decimal.TryParse(parts[2], out decimal sackSize))
                return (parts[0], parts[1], sackSize);
            return (null, null, 0);
        }

        // Scan QR code with webcam - supports continuous scan mode
        private void ScanQRButton_Click(object sender, RoutedEventArgs e)
        {
            var scanner = new QRWebcamScanner();
            
            // Subscribe to continuous scan events
            scanner.QRCodeDetected += (qrCode) =>
            {
                // Process each QR code as it's detected in continuous mode
                Dispatcher.Invoke(() => ProcessScannedQR(qrCode));
            };
            
            var result = scanner.ShowDialog();
            
            // Process final QR code if single scan mode was used
            if (result == true && !string.IsNullOrEmpty(scanner.QRResult) && !scanner.IsContinuousMode)
            {
                ProcessScannedQR(scanner.QRResult);
            }
        }

        // Process scanned QR code (from webcam or direct input)
        private void ProcessScannedQR(string qrContent)
        {
            var (variant, sackName, sackSize) = ParseQRContent(qrContent);
            if (!string.IsNullOrEmpty(variant) && !string.IsNullOrEmpty(sackName) && sackSize > 0)
            {
                string uniqueKey = $"{variant}|{sackName}|{sackSize}";
                
                // Check if item already exists - if so, increment quantity instead of showing error
                if (scannedDataList.Contains(uniqueKey))
                {
                    // Find the row and increment quantity
                    IncrementItemQuantity(uniqueKey);
                }
                else
                {
                    // Add new item
                    scannedDataList.Add(uniqueKey);
                    AddToStackPanel(uniqueKey);
                }
                LastItem.Text = $"Last Scanned: {sackName} | {sackSize}kg";
            }
            else
            {
                MessageBox.Show("Invalid QR code: Could not parse variety, sack name, and sack size.", "Invalid QR Code", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        // Increment quantity for existing item
        private void IncrementItemQuantity(string uniqueKey)
        {
            foreach (var child in ItemList.Children)
            {
                if (child is Grid row && row.Children.Count > 5)
                {
                    if (row.Children[0] is TextBlock groupBlock)
                    {
                        var parts = uniqueKey.Split('|');
                        if (parts.Length == 3)
                        {
                            string sackName = parts[1];
                            decimal sackSize;
                            if (decimal.TryParse(parts[2], out sackSize))
                            {
                                string expectedText = $"{sackName} | {sackSize}kg";
                                if (groupBlock.Text == expectedText)
                                {
                                    // Found the row - increment quantity
                                    if (row.Children[1] is StackPanel qtyStack && qtyStack.Children.Count > 0 && qtyStack.Children[0] is TextBox qtyBox)
                                    {
                                        if (decimal.TryParse(qtyBox.Text, out decimal currentQty))
                                        {
                                            qtyBox.Text = (currentQty + 1).ToString();
                                            qtyBox.Focus();
                                            qtyBox.SelectAll();
                                        }
                                    }
                                    return;
                                }
                            }
                        }
                    }
                }
            }
        }

        // NOTE: Direct text input handlers removed - not needed without USB barcode scanners
        // If USB scanner support is needed in the future, uncomment and add QuickScanTextBox to XAML

        // Keyboard shortcut handler - F2 opens webcam scanner
        private void PosNav_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.F2)
            {
                ScanQRButton_Click(null, null);
                e.Handled = true;
            }
        }

        private void ValidateForm()
        {
            bool hasItemWithQuantity = false;
            foreach (var child in ItemList.Children)
            {
                if (child is Grid row && row.Children.Count > 1)
                {
                    // Sack rice: quantity is a TextBox at index 1 (inside a StackPanel)
                    if (row.Children[1] is StackPanel qtyStack && qtyStack.Children.Count > 0 && qtyStack.Children[0] is TextBox qtyBox1)
                    {
                        if (decimal.TryParse(qtyBox1.Text, out decimal qty) && qty > 0)
                        {
                            hasItemWithQuantity = true;
                            break;
                        }
                    }
                    // Bulk rice: quantity is a TextBox at index 1 (directly)
                    else if (row.Children[1] is TextBox qtyBox2)
                    {
                        if (decimal.TryParse(qtyBox2.Text, out decimal qty) && qty > 0)
                        {
                            hasItemWithQuantity = true;
                            break;
                        }
                    }
                }
            }
            bool validCustomer = !string.IsNullOrWhiteSpace(txtName.Text) &&
                                 !string.IsNullOrWhiteSpace(txtContactNo.Text) &&
                                 !string.IsNullOrWhiteSpace(txtAddress.Text);

            SubmitButton.IsEnabled = validCustomer && hasItemWithQuantity;
            if (!validCustomer && !hasItemWithQuantity)
            {
                SubmitErrorText.Text = "Please fill out all customer details and add at least one item with quantity.";
            }
            else if (!validCustomer)
            {
                SubmitErrorText.Text = "Please fill out all customer details.";
            }
            else if (!hasItemWithQuantity)
            {
                SubmitErrorText.Text = "Please add at least one item with quantity.";
            }
            else
            {
                SubmitErrorText.Text = "";
            }
            SubmitErrorText.Visibility = (SubmitErrorText.Text == "") ? Visibility.Collapsed : Visibility.Visible;
        }

        private bool HighlightInvalidFields()
        {
            bool hasItemWithQuantity = false;
            foreach (var child in ItemList.Children)
            {
                if (child is Grid row && row.Children.Count > 1)
                {
                    // Sack rice: quantity is a TextBox at index 1 (inside a StackPanel)
                    if (row.Children[1] is StackPanel qtyStack && qtyStack.Children.Count > 0 && qtyStack.Children[0] is TextBox qtyBox1)
                    {
                        if (decimal.TryParse(qtyBox1.Text, out decimal qty) && qty > 0)
                        {
                            hasItemWithQuantity = true;
                            break;
                        }
                    }
                    // Bulk rice: quantity is a TextBox at index 1 (directly)
                    else if (row.Children[1] is TextBox qtyBox2)
                    {
                        if (decimal.TryParse(qtyBox2.Text, out decimal qty) && qty > 0)
                        {
                            hasItemWithQuantity = true;
                            break;
                        }
                    }
                }
            }
            bool valid = true;
            if (string.IsNullOrWhiteSpace(txtName.Text))
            {
                txtName.Style = (Style)FindResource("InvalidTextBoxStyle");
                valid = false;
            }
            else txtName.ClearValue(Control.StyleProperty);
            if (string.IsNullOrWhiteSpace(txtContactNo.Text))
            {
                txtContactNo.Style = (Style)FindResource("InvalidTextBoxStyle");
                valid = false;
            }
            else txtContactNo.ClearValue(Control.StyleProperty);
            if (string.IsNullOrWhiteSpace(txtAddress.Text))
            {
                txtAddress.Style = (Style)FindResource("InvalidTextBoxStyle");
                valid = false;
            }
            else txtAddress.ClearValue(Control.StyleProperty);
            return valid && hasItemWithQuantity;
        }

        private void txtName_TextChanged(object sender, TextChangedEventArgs e) => ValidateForm();
        private void txtContactNo_TextChanged(object sender, TextChangedEventArgs e) => ValidateForm();
        private void txtAddress_TextChanged(object sender, TextChangedEventArgs e) => ValidateForm();

        // Add this method to update the grand total
        private void UpdateGrandTotal()
        {
            decimal grandTotal = 0;
            foreach (var child in ItemList.Children)
            {
                if (child is Grid row && row.Children.Count > 4)
                {
                    // The 4th child (index 3) is the total price TextBlock
                    if (row.Children[3] is TextBlock totalBlock)
                    {
                        if (decimal.TryParse(totalBlock.Text, out decimal itemTotal))
                        {
                            grandTotal += itemTotal;
                        }
                    }
                }
            }
            GrandTotalTextBlock.Text = $"Total Amount: ₱{grandTotal:N2}";
        }

        // Helper to get total available stock for a group
        private int GetTotalAvailableStock(string variant, string sackName, decimal sackSize)
        {
            int total = 0;
            try
            {
                using (var conn = new MySqlConnection(Data.ConnectionString))
                {
                    conn.Open();
                    // Search by RiceSackName and Weight only, since QR code variant might not match database variant
                    // The important thing is the sack name and size, not the variety
            string query = @"SELECT SUM(Quantity) FROM rice 
                                   WHERE LOWER(TRIM(RiceSackName)) = LOWER(TRIM(@sackName)) 
                                   AND ABS(Weight - @weight) < 0.01";
                    using (var cmd = new MySqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@sackName", sackName);
                        cmd.Parameters.AddWithValue("@weight", sackSize);
                        var result = cmd.ExecuteScalar();
                        if (result != DBNull.Value && result != null)
                            total = Convert.ToInt32(result);
                    }
                }
            }
            catch (Exception ex)
            {
                // Log error but don't crash the application
                System.Diagnostics.Debug.WriteLine($"Error getting stock for {variant}|{sackName}|{sackSize}: {ex.Message}");
            }
            return total;
        }

        // In SubmitButton_Click, before deduction, check total available stock for each scanned item
        // If not enough, show error and return; if enough, proceed with FIFO deduction and sale
        // ... inside SubmitButton_Click, before deduction ...
        // For each scanned item:
        //   var (variant, sackName, sackSize) = ParseQRContent(qrKey);
        //   int totalAvailable = GetTotalAvailableStock(variant, sackName, sackSize);
        //   if (quantityToSubtract > totalAvailable) { show error, return; }
        //   else { DeductRiceFIFO(variant, sackName, sackSize, quantityToSubtract); }
        private void AddItemsListHeader()
        {
            var header = new Border
            {
                CornerRadius = new CornerRadius(8),
                Background = (Brush)Application.Current.FindResource("PrimaryGreen"),
                Margin = new Thickness(0, 0, 0, 8)
            };
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = 120, MaxWidth = 160 }); // Group
            // grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); // Variety (removed)
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); // Quantity
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = 100 }); // Price
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); // Total Price
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = 100 }); // Total Available
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) }); // Actions
            var groupText = new TextBlock { Text = "Group", VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, FontWeight = FontWeights.Bold, FontSize = 13, Foreground = Brushes.White, Padding = new Thickness(8) };
            Grid.SetColumn(groupText, 0);
            grid.Children.Add(groupText);
            // Variety column header removed
            var qtyText = new TextBlock { Text = "Quantity", VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, FontWeight = FontWeights.Bold, FontSize = 13, Foreground = Brushes.White, Padding = new Thickness(8) };
            Grid.SetColumn(qtyText, 1);
            grid.Children.Add(qtyText);
            var priceText = new TextBlock { Text = "Price", VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, FontWeight = FontWeights.Bold, FontSize = 13, Foreground = Brushes.White, Padding = new Thickness(8) };
            Grid.SetColumn(priceText, 2);
            grid.Children.Add(priceText);
            var totalPriceText = new TextBlock { Text = "Total Price", VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, FontWeight = FontWeights.Bold, FontSize = 13, Foreground = Brushes.White, Padding = new Thickness(8) };
            Grid.SetColumn(totalPriceText, 3);
            grid.Children.Add(totalPriceText);
            var availableText = new TextBlock { Text = "Total Available", VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, FontWeight = FontWeights.Bold, FontSize = 13, Foreground = Brushes.White, Padding = new Thickness(8) };
            Grid.SetColumn(availableText, 4);
            grid.Children.Add(availableText);
            var actionsText = new TextBlock { Text = "Actions", VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, FontWeight = FontWeights.Bold, FontSize = 13, Foreground = Brushes.White, Padding = new Thickness(8) };
            Grid.SetColumn(actionsText, 5);
            grid.Children.Add(actionsText);
            header.Child = grid;
            ItemList.Children.Add(header);
        }
    }
}
