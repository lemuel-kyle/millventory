using MySql.Data.MySqlClient;
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Collections.Generic;

namespace inventory_rice_mill.Pages.Inventory.RiceComponents
{
    public partial class EditModal : Window
    {
        private readonly List<Rice> riceData = new List<Rice>();
        private int palayId = -1;
        private int millingId = -1;

        public EditModal(int id)
        {
            InitializeComponent();
            LoadContent(id);
            LoadVariants();
            variants.ItemsSource = riceData;
        }
        public void LoadContent(int id)
        {
            RiceEntry riceEntry = null;
            string riceSource = null;
            using (MySqlConnection connection = new MySqlConnection(Data.ConnectionString))
            {
                try
                {
                    connection.Open();
                    string query = "SELECT * FROM `rice` WHERE `ID` = @ID";
                    MySqlCommand command = new MySqlCommand(query, connection);
                    command.Parameters.AddWithValue("@ID", id);
                    MySqlDataReader reader = command.ExecuteReader();
                    if (reader.Read())
                    {
                        riceEntry = new RiceEntry
                        {
                            ID = reader["ID"].ToString(),
                            Date = reader["Date"].ToString(),
                            Type = reader["Type"].ToString(),
                            Variant = reader["Variant"].ToString(),
                            Quantity = reader["Quantity"].ToString(),
                            TotalWeight = reader["Weight"].ToString(),
                            LooseRiceKg = reader["LooseRiceKg"] != DBNull.Value ? reader["LooseRiceKg"].ToString() : "0",
                            GrainLength = reader["GrainLength"] != DBNull.Value ? reader["GrainLength"].ToString() : ""
                        };
                        if (reader["RiceSackName"] != DBNull.Value)
                            riceSackName.Text = reader["RiceSackName"].ToString();
                        if (reader["PricePerKg"] != DBNull.Value)
                            pricePerKg.Text = reader["PricePerKg"].ToString();
                        if (reader["TotalPrice"] != DBNull.Value)
                            totalPrice.Text = reader["TotalPrice"].ToString();
                        if (reader["Source"] != DBNull.Value)
                            riceSource = reader["Source"].ToString();
                    }
                    else
                    {
                        MessageBox.Show($"No data found for ID: {id}");
                    }
                    reader.Close();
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
            if (riceEntry == null)
            {
                return;
            }
            // Always set panel visibility based on riceSource
            if (riceSource == "Purchased")
            {
                pricePanel.Visibility = Visibility.Visible;
                millingPanel.Visibility = Visibility.Collapsed;
                millingPanel2.Visibility = Visibility.Collapsed;
                millingPanel3.Visibility = Visibility.Collapsed;
            }
            else
            {
                pricePanel.Visibility = Visibility.Collapsed;
                millingPanel.Visibility = Visibility.Visible;
                millingPanel2.Visibility = Visibility.Visible;
                millingPanel3.Visibility = Visibility.Visible;
            }

                            if (riceEntry != null)
                {
                    Id.Text = riceEntry.ID;
                    
                    // SPECIAL NOTIFICATION: Check for zero-quantity with bulk rice
                    if (int.TryParse(riceEntry.Quantity, out int qty) && qty == 0)
                    {
                        if (double.TryParse(riceEntry.LooseRiceKg, out double bulkRice) && bulkRice > 0)
                        {
                            MessageBox.Show(
                                $"📦 ZERO SACKS WITH BULK RICE DETECTED 📦\n\n" +
                                $"This rice record has:\n" +
                                $"• Sacks: 0\n" +
                                $"• Bulk Rice: {bulkRice:N2}kg\n\n" +
                                $"You can edit the sack quantity while preserving bulk rice.\n" +
                                $"Bulk rice will remain unaffected by sack quantity changes.",
                                "Bulk Rice Information", MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                    }
                    
                    // Parse and set date for DatePicker
                    if (DateTime.TryParse(riceEntry.Date, out DateTime parsedDate))
                    {
                        date.SelectedDate = parsedDate;
                    }
                    else
                    {
                        date.SelectedDate = DateTime.Now; // Fallback to current date
                    }
                type.Text = riceEntry.Type;
                if (!string.IsNullOrEmpty(riceEntry.Type))
                {
                    foreach (ComboBoxItem item in type.Items)
                    {
                        if (item.Content.ToString().Equals(riceEntry.Type, StringComparison.OrdinalIgnoreCase))
                        {
                            type.SelectedItem = item;
                            break;
                        }
                    }
                }
                // 1. Pre-fill grainLength ComboBox
                if (!string.IsNullOrEmpty(riceEntry.GrainLength))
                {
                    foreach (ComboBoxItem item in grainLength.Items)
                    {
                        if (item.Content.ToString().Equals(riceEntry.GrainLength, StringComparison.OrdinalIgnoreCase))
                        {
                            grainLength.SelectedItem = item;
                            break;
                        }
                    }
                }
                variants.Text = riceEntry.Variant;
                quantity.Text = riceEntry.Quantity;
                double totalW = 0;
                double.TryParse(riceEntry.TotalWeight, out totalW);
                double riceQty = 0;
                double.TryParse(riceEntry.Quantity, out riceQty);
                double looseRice = 0;
                double.TryParse(riceEntry.LooseRiceKg, out looseRice);
                // Calculate weight per sack
                double weightPerSack = 25;
                if (riceQty > 0)
                    weightPerSack = totalW; // In DB, Weight is weight per sack
                double[] standardWeights = { 5, 10, 15, 25, 50 };
                bool found = false;
                foreach (var std in standardWeights)
                {
                    if (Math.Abs(weightPerSack - std) < 0.1)
                    {
                        foreach (ComboBoxItem item in weightPerSackComboBox.Items)
                        {
                            if (double.TryParse(item.Content.ToString(), out double itemVal) && Math.Abs(itemVal - std) < 0.1)
                            {
                                weightPerSackComboBox.SelectedItem = item;
                                found = true;
                                break;
                            }
                        }
                        break;
                    }
                }
                if (!found)
                {
                    weightPerSackComboBox.SelectedIndex = weightPerSackComboBox.Items.Count - 1; // Custom
                    customWeightPerSack.Text = weightPerSack.ToString("N2");
                    customWeightPerSack.Visibility = Visibility.Visible;
                }
                else
                {
                    customWeightPerSack.Visibility = Visibility.Collapsed;
                }
                // Always recalculate output weight as riceQty * weightPerSack + looseRice
                double outputWeight = riceQty * weightPerSack + looseRice;
                totalOutputWeight.Text = outputWeight.ToString("N2");
                looseRiceKg.Text = riceEntry.LooseRiceKg;
            }
            else
            {
                MessageBox.Show($"No data found for ID: {id}");
            }
            // In LoadContent, if milled, load palayQuantityMilled and palayInputWeight from the milling table
            using (var conn = new MySqlConnection(Data.ConnectionString))
            {
                conn.Open();
                string getSource = "SELECT Source FROM rice WHERE ID = @ID";
                using (var cmd = new MySqlCommand(getSource, conn))
                {
                    cmd.Parameters.AddWithValue("@ID", id);
                    var source = cmd.ExecuteScalar()?.ToString();
                    if (source == "Milled")
                    {
                        double.TryParse(riceEntry.Quantity, out double riceQty);
                        double.TryParse(riceEntry.TotalWeight, out double riceWeightPerSack); // Note: This is WeightPerSack
                        double.TryParse(riceEntry.LooseRiceKg, out double riceLooseKg);
                        double calculatedOutputWeight = (riceQty * riceWeightPerSack) + riceLooseKg;
                        // Replace the strict query with a looser one and add a fallback
                        string getMilling = "SELECT ID, PalayID, Quantity, InputWeight FROM milling WHERE ABS(OutputWeight - @OutputWeight) < 5 AND RiceSackName = @RiceSackName AND Date = @Date LIMIT 1";
                        using (var getCmd = new MySqlCommand(getMilling, conn))
                        {
                            getCmd.Parameters.AddWithValue("@OutputWeight", calculatedOutputWeight);
                            getCmd.Parameters.AddWithValue("@RiceSackName", riceSackName.Text);
                            DateTime parsedDate;
                            if (DateTime.TryParse(riceEntry.Date, out parsedDate))
                                getCmd.Parameters.AddWithValue("@Date", parsedDate.ToString("yyyy-MM-dd"));
                            else
                                getCmd.Parameters.AddWithValue("@Date", riceEntry.Date);

                            using (var reader = getCmd.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    millingId = Convert.ToInt32(reader["ID"]);
                                    palayId = Convert.ToInt32(reader["PalayID"]);
                                    palayQuantityMilled.Text = reader["Quantity"].ToString();
                                    palayInputWeight.Text = reader["InputWeight"].ToString();
                                    return;
                                }
                            }
                        }
                        // Fallback: try matching only on RiceSackName and Date
                        string fallbackMilling = "SELECT ID, PalayID, Quantity, InputWeight FROM milling WHERE RiceSackName = @RiceSackName AND Date = @Date LIMIT 1";
                        using (var fallbackCmd = new MySqlCommand(fallbackMilling, conn))
                        {
                            fallbackCmd.Parameters.AddWithValue("@RiceSackName", riceSackName.Text);
                            DateTime parsedDate;
                            if (DateTime.TryParse(riceEntry.Date, out parsedDate))
                                fallbackCmd.Parameters.AddWithValue("@Date", parsedDate.ToString("yyyy-MM-dd"));
                            else
                                fallbackCmd.Parameters.AddWithValue("@Date", riceEntry.Date);
                            using (var reader = fallbackCmd.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    millingId = Convert.ToInt32(reader["ID"]);
                                    palayId = Convert.ToInt32(reader["PalayID"]);
                                    palayQuantityMilled.Text = reader["Quantity"].ToString();
                                    palayInputWeight.Text = reader["InputWeight"].ToString();
                                    return;
                                }
                            }
                        }
                        // If still not found, set to 0 and show warning
                        palayQuantityMilled.Text = "0";
                        palayInputWeight.Text = "0";
                        MessageBox.Show("No matching milling record found for this rice entry. Please check the data.", "Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
            }
        }

        public class RiceEntry
        {
            public string ID { get; set; }
            public string Date { get; set; }
            public string Type { get; set; }
            public string Variant { get; set; }
            public string Quantity { get; set; }
            public string TotalWeight { get; set; }
            public string Price { get; set; }
            public string GrainLength { get; set; }
            public string LooseRiceKg { get; set; }
        }

        // 2. Add form validation before submit
        private bool ValidateForm()
        {
            var missing = new List<string>();
            if (date.SelectedDate == null) missing.Add("Date");
            if (type.SelectedItem == null) missing.Add("Type");
            if (grainLength.SelectedItem == null) missing.Add("Grain Length");
            if (string.IsNullOrWhiteSpace(variants.Text)) missing.Add("Variety");
            if (string.IsNullOrWhiteSpace(riceSackName.Text)) missing.Add("Rice Sack Name");
            if (string.IsNullOrWhiteSpace(quantity.Text)) missing.Add("Quantity");
            if (weightPerSackComboBox.SelectedItem == null) missing.Add("Weight per Sack");
            if (string.IsNullOrWhiteSpace(looseRiceKg.Text)) missing.Add("Loose Rice");

            // Numeric validations
            if (!string.IsNullOrWhiteSpace(quantity.Text))
            {
                if (!int.TryParse(quantity.Text, out int qty))
                    missing.Add("Quantity (must be a valid number)");
                else if (qty < 0)
                    missing.Add("Quantity (cannot be negative)");
                // Allow 0 quantity for bulk rice scenarios
            }

            if (!string.IsNullOrWhiteSpace(looseRiceKg.Text))
            {
                if (!double.TryParse(looseRiceKg.Text, out double looseRice))
                    missing.Add("Loose Rice (must be a valid number)");
                else if (looseRice <= 0)
                    missing.Add("Loose Rice (must be greater than 0)");
            }

            if (!string.IsNullOrWhiteSpace(palayQuantityMilled.Text))
            {
                if (!int.TryParse(palayQuantityMilled.Text, out int palayQty))
                    missing.Add("Palay Quantity Milled (must be a valid number)");
                else if (palayQty <= 0)
                    missing.Add("Palay Quantity Milled (must be greater than 0)");
            }

            if (!string.IsNullOrWhiteSpace(palayInputWeight.Text))
            {
                if (!double.TryParse(palayInputWeight.Text, out double palayWeight))
                    missing.Add("Palay Input Weight (must be a valid number)");
                else if (palayWeight <= 0)
                    missing.Add("Palay Input Weight (must be greater than 0)");
            }
            
            // PALAY SACK WEIGHT VALIDATION: Check for unrealistic combinations
            if (!string.IsNullOrWhiteSpace(palayQuantityMilled.Text) && !string.IsNullOrWhiteSpace(palayInputWeight.Text))
            {
                if (int.TryParse(palayQuantityMilled.Text, out int palayQty) && double.TryParse(palayInputWeight.Text, out double palayWeight))
                {
                                            if (palayQty > 0)
                        {
                            double palayWeightPerSack = palayWeight / palayQty;
                            if (palayWeightPerSack > 60 || palayWeightPerSack < 40)
                            {
                                missing.Add($"Palay Sack Weight: {palayWeightPerSack:N1} kg per sack (typical range: 40-60 kg)");
                            }
                        }
                }
            }

            if (missing.Count > 0)
            {
                MessageBox.Show("Please fix the following errors:\n\n" + string.Join("\n", missing), "Validation Errors", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            return true;
        }

        private void Button_Submit(object sender, RoutedEventArgs e)
        {
            if (!ValidateForm()) return;
            
            // PHASE 1: VALIDATION AND PREPARATION (No database changes yet)
            RiceEntry oldEntry = null;
            string riceSource = null;
            double oldRecovery = 0, oldLoss = 0, recoveryRate = 0, newLoss = 0;
            double oldOutputWeight = 0, newOutputWeight = 0;
            int soldSacks = 0;
            int currentStock = 0;
            int newSacks = 0;
            int actualSoldSacks = 0;
            string oldPalayQty = "", oldPalayInputWeight = "";
            string riceBrandName = riceSackName.Text.Trim();
            bool hasBulkRice = false;
            double currentBulkRice = 0;
            int originalSacks = 0;
            double outputDifference = 0;
            
            // Get old values first for comparison
            using (MySqlConnection connection = new MySqlConnection(Data.ConnectionString))
            {
                try
                {
                    connection.Open();
                    // Fetch original record for comparison
                    string selectQuery = "SELECT * FROM Rice WHERE ID = @ID";
                    using (MySqlCommand selectCmd = new MySqlCommand(selectQuery, connection))
                    {
                        selectCmd.Parameters.AddWithValue("@ID", Id.Text);
                        using (var reader = selectCmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                oldEntry = new RiceEntry
                                {
                                    ID = reader["ID"].ToString(),
                                    Date = reader["Date"].ToString(),
                                    Type = reader["Type"].ToString(),
                                    Variant = reader["Variant"].ToString(),
                                    Quantity = reader["Quantity"].ToString(),
                                    TotalWeight = reader["Weight"].ToString()
                                };
                                if (reader["Source"] != DBNull.Value)
                                    riceSource = reader["Source"].ToString();
                            }
                        }
                    }
                    
                    // If this is a milled rice, calculate new values and validate BEFORE any updates
                    if (riceSource == "Milled" && millingId > 0)
                    {
                        // Get old milling values
                        string getMilling = "SELECT Quantity, InputWeight, OutputWeight FROM milling WHERE ID = @MillingID";
                        using (var getCmd = new MySqlCommand(getMilling, connection))
                        {
                            getCmd.Parameters.AddWithValue("@MillingID", millingId);
                            using (var reader = getCmd.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    oldPalayQty = reader["Quantity"].ToString();
                                    oldPalayInputWeight = reader["InputWeight"].ToString();
                                    if (reader["OutputWeight"] != DBNull.Value)
                                        double.TryParse(reader["OutputWeight"].ToString(), out oldOutputWeight);
                                }
                            }
                        }
                        
                        // Calculate new values
                        double.TryParse(palayInputWeight.Text, out double inputWeight);
                        int.TryParse(palayQuantityMilled.Text, out int palayQty);
                        int.TryParse(quantity.Text, out int qty);
                        double weightPerSack = GetWeightPerSack();
                        double.TryParse(looseRiceKg.Text, out double looseRice);
                        newOutputWeight = qty * weightPerSack + looseRice;
                        newLoss = inputWeight - newOutputWeight;
                        
                        // PALAY SACK WEIGHT VALIDATION: Check for unrealistic palay sack weights
                        if (palayQty > 0)
                        {
                            double palayWeightPerSack = inputWeight / palayQty;
                            
                            // Typical palay sack weights: 40-60kg (normal), <40kg (light), >60kg (heavy)
                            if (palayWeightPerSack > 60)
                            {
                                var result = MessageBox.Show(
                                    $"⚠️ UNREALISTIC PALAY SACK WEIGHT ⚠️\n\n" +
                                    $"Your palay data shows:\n" +
                                    $"• Palay Sacks: {palayQty} sacks\n" +
                                    $"• Total Weight: {inputWeight:N2} kg\n" +
                                    $"• Weight per Sack: {palayWeightPerSack:N2} kg\n\n" +
                                    $"This means each palay sack weighs {palayWeightPerSack:N2} kg, which is very heavy.\n" +
                                    $"Typical palay sack weights are 40-60 kg.\n\n" +
                                    $"Are you sure this is correct?",
                                    "Unrealistic Palay Sack Weight", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                                if (result == MessageBoxResult.No)
                                    return;
                            }
                            else if (palayWeightPerSack < 40)
                            {
                                var result = MessageBox.Show(
                                    $"⚠️ UNREALISTIC PALAY SACK WEIGHT ⚠️\n\n" +
                                    $"Your palay data shows:\n" +
                                    $"• Palay Sacks: {palayQty} sacks\n" +
                                    $"• Total Weight: {inputWeight:N2} kg\n" +
                                    $"• Weight per Sack: {palayWeightPerSack:N2} kg\n\n" +
                                    $"This means each palay sack weighs {palayWeightPerSack:N2} kg, which is very light.\n" +
                                    $"Typical palay sack weights are 40-60 kg.\n\n" +
                                    $"Are you sure this is correct?",
                                    "Unrealistic Palay Sack Weight", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                                if (result == MessageBoxResult.No)
                                    return;
                            }
                        }
                        
                        // CRITICAL VALIDATION: Prevent negative loss and unrealistic recovery
                        if (newLoss < 0)
                        {
                            MessageBox.Show($"Invalid milling data: Output weight ({newOutputWeight:N2} kg) cannot exceed input weight ({inputWeight:N2} kg).\n\n" +
                                          "This would result in negative loss, which is impossible. Please check your input values.", 
                                          "Invalid Milling Data", MessageBoxButton.OK, MessageBoxImage.Error);
                            return;
                        }
                        
                        recoveryRate = inputWeight > 0 ? (newOutputWeight / inputWeight) * 100 : 0;
                        
                        // VALIDATION: Check recovery rate BEFORE any database updates
                        if (recoveryRate > 95)
                        {
                            var result = MessageBox.Show($"Warning: Recovery rate is {recoveryRate:N1}%, which is unusually high.\n\n" +
                                                       "Typical rice milling recovery rates are 60-80%.\n\n" +
                                                       "Are you sure you want to continue?", 
                                                       "High Recovery Rate", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                            if (result == MessageBoxResult.No)
                                return;
                        }
                        
                        if (recoveryRate < 40)
                        {
                            var result = MessageBox.Show($"Warning: Recovery rate is {recoveryRate:N1}%, which is unusually low.\n\n" +
                                                       "Typical rice milling recovery rates are 60-80%.\n\n" +
                                                       "Are you sure you want to continue?", 
                                                       "Low Recovery Rate", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                            if (result == MessageBoxResult.No)
                                return;
                        }
                        
                        // Calculate output difference for inventory validation
                        outputDifference = newOutputWeight - oldOutputWeight;
                        
                        // SMART SALES DETECTION: Query actual sales data from Item table
                        double actualSoldWeight = 0;
                        
                        // Enhanced sales detection with multiple search strategies
                        // Strategy 1: Exact brand name match
                        string exactSalesQuery = @"
                            SELECT SUM(Quantity) as TotalQuantity 
                            FROM Item 
                            WHERE Name = @RiceBrand 
                            AND Customer_ID IN (SELECT ID FROM Customer)";
                        
                        using (var exactSalesCmd = new MySqlCommand(exactSalesQuery, connection))
                        {
                            exactSalesCmd.Parameters.AddWithValue("@RiceBrand", riceBrandName);
                            var exactResult = exactSalesCmd.ExecuteScalar();
                            if (exactResult != null && exactResult != DBNull.Value)
                            {
                                actualSoldSacks = Convert.ToInt32(exactResult);
                            }
                        }
                        
                        // Strategy 2: Pattern matching for variations (if exact match found nothing)
                        if (actualSoldSacks == 0)
                        {
                            string patternSalesQuery = @"
                                SELECT SUM(Quantity) as TotalQuantity 
                                FROM Item 
                                WHERE Name LIKE @RiceBrand 
                                AND Customer_ID IN (SELECT ID FROM Customer)";
                            
                            using (var patternSalesCmd = new MySqlCommand(patternSalesQuery, connection))
                            {
                                // Handle common variations like "Brand | 25kg", "Brand (Bulk)", etc.
                                string searchPattern = $"%{riceBrandName}%";
                                patternSalesCmd.Parameters.AddWithValue("@RiceBrand", searchPattern);
                                
                                var patternResult = patternSalesCmd.ExecuteScalar();
                                if (patternResult != null && patternResult != DBNull.Value)
                                {
                                    actualSoldSacks = Convert.ToInt32(patternResult);
                                }
                            }
                        }
                        
                        // Calculate sold weight
                        if (actualSoldSacks > 0)
                        {
                            double weightPerSackCalc = GetWeightPerSack();
                            actualSoldWeight = actualSoldSacks * weightPerSackCalc;
                        }
                        
                        // Calculate current stock based on original production minus actual sales
                        originalSacks = (int)(oldOutputWeight / GetWeightPerSack());
                        int expectedCurrentStock = originalSacks - actualSoldSacks;
                        
                        // Get actual current stock from rice table
                        double currentLooseRice = 0;
                        string getStock = "SELECT Quantity, LooseRiceKg FROM rice WHERE ID = @ID";
                        using (var stockCmd = new MySqlCommand(getStock, connection))
                        {
                            stockCmd.Parameters.AddWithValue("@ID", Id.Text);
                            using (var stockReader = stockCmd.ExecuteReader())
                            {
                                if (stockReader.Read())
                                {
                                    currentStock = stockReader["Quantity"] != DBNull.Value ? Convert.ToInt32(stockReader["Quantity"]) : 0;
                                    currentLooseRice = stockReader["LooseRiceKg"] != DBNull.Value ? Convert.ToDouble(stockReader["LooseRiceKg"]) : 0;
                                }
                            }
                        }
                        
                        // INVENTORY VALIDATION: Check if the edit is feasible
                        double newSackedRice = newOutputWeight - (newOutputWeight % GetWeightPerSack());
                        newSacks = (int)(newSackedRice / GetWeightPerSack());
                        
                        // Scenario 1: Reducing production
                        if (outputDifference < 0) // Reducing production
                        {
                            if (newSacks < actualSoldSacks)
                            {
                                var result = MessageBox.Show(
                                    $"⚠️ INVENTORY IMPOSSIBILITY WARNING ⚠️\n\n" +
                                    $"You're trying to reduce production to {newSacks} sacks, but {actualSoldSacks} sacks have already been sold.\n\n" +
                                    $"This would create impossible inventory levels:\n" +
                                    $"• Original production: {originalSacks} sacks\n" +
                                    $"• Already sold: {actualSoldSacks} sacks\n" +
                                    $"• New production: {newSacks} sacks\n" +
                                    $"• Result: {newSacks - actualSoldSacks} sacks available (IMPOSSIBLE!)\n\n" +
                                    $"You cannot sell more than you produce. Please increase production or cancel this edit.",
                                    "Inventory Impossibility", MessageBoxButton.OK, MessageBoxImage.Error);
                                return;
                            }
                            else if (newSacks == actualSoldSacks)
                            {
                                var result = MessageBox.Show(
                                    $"⚠️ ZERO INVENTORY WARNING ⚠️\n\n" +
                                    $"You're reducing production to exactly {newSacks} sacks, which equals the {actualSoldSacks} sacks already sold.\n\n" +
                                    $"This will result in zero inventory remaining.\n\n" +
                                    $"Are you sure you want to continue?",
                                    "Zero Inventory Warning", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                                if (result == MessageBoxResult.No)
                                    return;
                            }
                        }
                        
                        // Scenario 2: Increasing production
                        else if (outputDifference > 0) // Increasing production
                        {
                            if (actualSoldSacks > 0)
                            {
                                var result = MessageBox.Show(
                                    $"📈 PRODUCTION INCREASE WITH SALES 📈\n\n" +
                                    $"You're increasing production by {outputDifference:N2}kg.\n\n" +
                                    $"Sales context:\n" +
                                    $"• {actualSoldSacks} sacks already sold\n" +
                                    $"• New total production: {newSacks} sacks\n" +
                                    $"• Available for future sales: {newSacks - actualSoldSacks} sacks\n\n" +
                                    $"This will add to your inventory. Continue?",
                                    "Production Increase", MessageBoxButton.YesNo, MessageBoxImage.Information);
                                if (result == MessageBoxResult.No)
                                    return;
                            }
                        }
                        
                        // ENHANCED ZERO-QUANTITY HANDLING: Check for bulk rice scenarios
                        if (currentStock == 0)
                        {
                            // Check if there's bulk rice when sacks are 0
                            string bulkQuery = "SELECT LooseRiceKg FROM rice WHERE ID = @ID";
                            using (var bulkCmd = new MySqlCommand(bulkQuery, connection))
                            {
                                bulkCmd.Parameters.AddWithValue("@ID", Id.Text);
                                var bulkResult = bulkCmd.ExecuteScalar();
                                if (bulkResult != null && bulkResult != DBNull.Value)
                                {
                                    currentBulkRice = Convert.ToDouble(bulkResult);
                                    hasBulkRice = currentBulkRice > 0;
                                }
                            }
                        }
                        
                        // FIFO VALIDATION: Check if this edit might affect FIFO order
                        if (actualSoldSacks > 0 && Math.Abs(outputDifference) > 0)
                        {
                            // Get the date of this rice batch
                            string batchDateQuery = "SELECT Date FROM rice WHERE ID = @ID";
                            DateTime batchDate = DateTime.Now;
                            using (var dateCmd = new MySqlCommand(batchDateQuery, connection))
                            {
                                dateCmd.Parameters.AddWithValue("@ID", Id.Text);
                                var dateResult = dateCmd.ExecuteScalar();
                                if (dateResult != null && dateResult != DBNull.Value)
                                {
                                    DateTime.TryParse(dateResult.ToString(), out batchDate);
                                }
                            }
                            
                            // Check if there are newer batches that might be affected by FIFO
                            string newerBatchesQuery = @"
                                SELECT COUNT(*) FROM rice 
                                WHERE RiceSackName = @RiceSackName 
                                AND Weight = @Weight 
                                AND Date > @BatchDate 
                                AND Quantity > 0";
                            
                            using (var newerCmd = new MySqlCommand(newerBatchesQuery, connection))
                            {
                                newerCmd.Parameters.AddWithValue("@RiceSackName", riceSackName.Text);
                                newerCmd.Parameters.AddWithValue("@Weight", GetWeightPerSack());
                                newerCmd.Parameters.AddWithValue("@BatchDate", batchDate.ToString("yyyy-MM-dd"));
                                
                                var newerCount = Convert.ToInt32(newerCmd.ExecuteScalar());
                                if (newerCount > 0)
                                {
                                    var fifoWarning = MessageBox.Show(
                                        $"🔄 FIFO ORDER WARNING 🔄\n\n" +
                                        $"This rice batch (Date: {batchDate:MMM dd, yyyy}) has {newerCount} newer batches with the same brand and size.\n\n" +
                                        $"Since {actualSoldSacks} sacks have already been sold, changing production might affect:\n" +
                                        $"• FIFO deduction order\n" +
                                        $"• Inventory tracking accuracy\n" +
                                        $"• Sales analytics\n\n" +
                                        $"Continue with the edit?",
                                        "FIFO Order Warning", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                                    
                                    if (fifoWarning == MessageBoxResult.No)
                                        return;
                                }
                            }
                        }
                        
                        // Update soldSacks variable for logging and display
                        soldSacks = actualSoldSacks;
                    }
                }
                catch (MySqlException ex)
                {
                    MessageBox.Show($"MySQL Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"General Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
            }
            
            // PHASE 2: DATABASE UPDATES (All validations passed, now update everything)
            using (var updateConnection = new MySqlConnection(Data.ConnectionString))
            {
                try
                {
                    updateConnection.Open();
                    
                    // Start transaction for atomic updates
                    using (var transaction = updateConnection.BeginTransaction())
                    {
                        try
                        {
                            // Update rice record
                            string riceQuery = riceSource == "Purchased"
                                ? "UPDATE Rice SET Date = @Date, Type = @Type, GrainLength = @GrainLength, Variant = @Variant, RiceSackName = @RiceSackName, Quantity = @Quantity, Weight = @Weight, LooseRiceKg = @LooseRiceKg, PricePerKg = @PricePerKg, TotalPrice = @TotalPrice WHERE ID = @ID"
                                : "UPDATE Rice SET Date = @Date, Type = @Type, GrainLength = @GrainLength, Variant = @Variant, RiceSackName = @RiceSackName, Quantity = @Quantity, Weight = @Weight, LooseRiceKg = @LooseRiceKg WHERE ID = @ID";
                            
                            using (var riceCmd = new MySqlCommand(riceQuery, updateConnection, transaction))
                            {
                                riceCmd.Parameters.AddWithValue("@ID", Id.Text);
                                riceCmd.Parameters.AddWithValue("@Date", date.SelectedDate.Value.ToString("yyyy-MM-dd"));
                                riceCmd.Parameters.AddWithValue("@Type", ((ComboBoxItem)type.SelectedItem)?.Content.ToString() ?? "");
                                riceCmd.Parameters.AddWithValue("@GrainLength", ((ComboBoxItem)grainLength.SelectedItem)?.Content.ToString() ?? "");
                                riceCmd.Parameters.AddWithValue("@Variant", variants.Text);
                                riceCmd.Parameters.AddWithValue("@RiceSackName", riceSackName.Text);
                                riceCmd.Parameters.AddWithValue("@Quantity", quantity.Text);
                                riceCmd.Parameters.AddWithValue("@Weight", GetWeightPerSack().ToString("N2"));
                                riceCmd.Parameters.AddWithValue("@LooseRiceKg", looseRiceKg.Text);
                                if (riceSource == "Purchased")
                                {
                                    riceCmd.Parameters.AddWithValue("@PricePerKg", pricePerKg.Text);
                                    riceCmd.Parameters.AddWithValue("@TotalPrice", totalPrice.Text);
                                }
                                riceCmd.ExecuteNonQuery();
                            }
                            
                            // Log rice changes
                            var riceChanges = new List<string>();
                            if (oldEntry != null)
                            {
                                if (oldEntry.Date != date.SelectedDate.Value.ToString("yyyy-MM-dd")) riceChanges.Add($"Date: {oldEntry.Date} → {date.SelectedDate.Value.ToString("yyyy-MM-dd")}");
                                if (oldEntry.Type != ((ComboBoxItem)type.SelectedItem)?.Content.ToString()) riceChanges.Add($"Type: {oldEntry.Type} → {((ComboBoxItem)type.SelectedItem)?.Content.ToString()}");
                                if (oldEntry.GrainLength != ((ComboBoxItem)grainLength.SelectedItem)?.Content.ToString()) riceChanges.Add($"Grain Length: {oldEntry.GrainLength} → {((ComboBoxItem)grainLength.SelectedItem)?.Content.ToString()}");
                                if (oldEntry.Variant != variants.Text) riceChanges.Add($"Variant: {oldEntry.Variant} → {variants.Text}");
                                if (oldEntry.Quantity != quantity.Text) riceChanges.Add($"Quantity: {oldEntry.Quantity} → {quantity.Text}");
                                if (oldEntry.TotalWeight != GetWeightPerSack().ToString("N2")) riceChanges.Add($"Weight: {oldEntry.TotalWeight} → {GetWeightPerSack().ToString("N2")}");
                            }
                            
                            if (riceChanges.Count > 0)
                            {
                                string riceChangeLog = string.Join(" | ", riceChanges);
                                UserLogger.Log("Edit Rice", $"ID: {Id.Text} | {riceChangeLog}");
                            }
                            
                            // If this is milled rice, update milling record
                            if (riceSource == "Milled" && millingId > 0)
                            {
                                // Update milling record
                                string updateMilling = "UPDATE milling SET Date = @Date, GrainLength = @GrainLength, Quantity = @PalayQty, InputWeight = @InputWeight, OutputWeight = @OutputWeight, RiceSackName = @RiceSackName, Loss = @Loss WHERE ID = @MillingID";
                                using (var millingCmd = new MySqlCommand(updateMilling, updateConnection, transaction))
                                {
                                    millingCmd.Parameters.AddWithValue("@Date", date.SelectedDate.Value.ToString("yyyy-MM-dd"));
                                    millingCmd.Parameters.AddWithValue("@GrainLength", ((ComboBoxItem)grainLength.SelectedItem)?.Content.ToString() ?? "");
                                    millingCmd.Parameters.AddWithValue("@PalayQty", palayQuantityMilled.Text);
                                    millingCmd.Parameters.AddWithValue("@InputWeight", palayInputWeight.Text);
                                    millingCmd.Parameters.AddWithValue("@OutputWeight", newOutputWeight);
                                    millingCmd.Parameters.AddWithValue("@RiceSackName", riceSackName.Text);
                                    millingCmd.Parameters.AddWithValue("@Loss", newLoss);
                                    millingCmd.Parameters.AddWithValue("@MillingID", millingId);
                                    millingCmd.ExecuteNonQuery();
                                }
                                
                                // Enhanced logging with recovery and loss tracking
                                var millingChanges = new List<string>();
                                if (oldPalayQty != palayQuantityMilled.Text) millingChanges.Add($"Palay Quantity: {oldPalayQty} → {palayQuantityMilled.Text}");
                                if (oldPalayInputWeight != palayInputWeight.Text) millingChanges.Add($"Palay Input Weight: {oldPalayInputWeight} → {palayInputWeight.Text}");
                                
                                // Add palay sack weight validation to log
                                if (int.TryParse(palayQuantityMilled.Text, out int logPalayQty) && double.TryParse(palayInputWeight.Text, out double logInputWeight))
                                {
                                    if (logPalayQty > 0)
                                    {
                                        double palayWeightPerSack = logInputWeight / logPalayQty;
                                        if (palayWeightPerSack > 60 || palayWeightPerSack < 40)
                                        {
                                            millingChanges.Add($"⚠️ PALAY SACK WEIGHT: {palayWeightPerSack:N1} kg per sack (unusual)");
                                        }
                                        else
                                        {
                                            millingChanges.Add($"✅ PALAY SACK WEIGHT: {palayWeightPerSack:N1} kg per sack (normal)");
                                        }
                                    }
                                }
                                
                                // Add recovery and loss change tracking
                                double oldInputWeight = 0;
                                double.TryParse(oldPalayInputWeight, out oldInputWeight);
                                oldRecovery = oldInputWeight > 0 ? (oldOutputWeight / oldInputWeight) * 100 : 0;
                                oldLoss = oldInputWeight - oldOutputWeight;
                                millingChanges.Add($"Recovery: {oldRecovery:N1}% → {recoveryRate:N1}%");
                                millingChanges.Add($"Loss: {oldLoss:N2}kg → {newLoss:N2}kg");
                                millingChanges.Add($"Output: {oldOutputWeight:N2}kg → {newOutputWeight:N2}kg");
                                
                                // Add sales impact warning to log
                                if (soldSacks > 0)
                                {
                                    millingChanges.Add($"📊 SALES DETECTED: {soldSacks} sacks sold from {originalSacks} sacks produced");
                                    millingChanges.Add($"🔍 Sales Query: Brand '{riceBrandName}' found {actualSoldSacks} sacks in Item table");
                                }
                                else
                                {
                                    millingChanges.Add($"📦 NO SALES: Brand '{riceBrandName}' has no sales records in Item table");
                                }
                                
                                // Add bulk rice and FIFO information to log
                                if (hasBulkRice)
                                {
                                    millingChanges.Add($"🌾 BULK RICE: {currentBulkRice:N2}kg bulk rice present (unaffected by sack changes)");
                                }
                                
                                if (soldSacks > 0 && Math.Abs(outputDifference) > 0)
                                {
                                    millingChanges.Add($"🔄 FIFO IMPACT: Production change may affect FIFO deduction order for {riceBrandName}");
                                }
                                
                                if (millingChanges.Count > 0)
                                {
                                    UserLogger.Log("Edit Milling", $"MillingID: {millingId} | " + string.Join(" | ", millingChanges));
                                }
                                
                                // Update palay inventory for consistency
                                if (palayId > 0)
                                {
                                    // Restore old values
                                    string restorePalay = "UPDATE palay SET TotalWeight = TotalWeight + @OldInputWeight, Quantity = Quantity + @OldPalayQty WHERE ID = @PalayID";
                                    using (var restoreCmd = new MySqlCommand(restorePalay, updateConnection, transaction))
                                    {
                                        restoreCmd.Parameters.AddWithValue("@OldInputWeight", oldPalayInputWeight);
                                        restoreCmd.Parameters.AddWithValue("@OldPalayQty", oldPalayQty);
                                        restoreCmd.Parameters.AddWithValue("@PalayID", palayId);
                                        restoreCmd.ExecuteNonQuery();
                                    }
                                    
                                    // Deduct new values
                                    string deductPalay = "UPDATE palay SET TotalWeight = TotalWeight - @NewInputWeight, Quantity = Quantity - @NewPalayQty WHERE ID = @PalayID";
                                    using (var deductCmd = new MySqlCommand(deductPalay, updateConnection, transaction))
                                    {
                                        deductCmd.Parameters.AddWithValue("@NewInputWeight", palayInputWeight.Text);
                                        deductCmd.Parameters.AddWithValue("@NewPalayQty", palayQuantityMilled.Text);
                                        deductCmd.Parameters.AddWithValue("@PalayID", palayId);
                                        deductCmd.ExecuteNonQuery();
                                    }
                                    
                                    // Log palay inventory adjustment
                                    UserLogger.Log("Edit Palay Inventory", $"PalayID: {palayId} | Restored: {oldPalayQty} sacks, {oldPalayInputWeight}kg | Deducted: {palayQuantityMilled.Text} sacks, {palayInputWeight.Text}kg");
                                }
                            }
                            
                            // Commit all changes
                            transaction.Commit();
                            
                            // Show success message
                            if (riceSource == "Milled" && millingId > 0)
                            {
                                MessageBox.Show("Rice and milling records updated successfully!", "Update Complete", MessageBoxButton.OK, MessageBoxImage.Information);
                            }
                            else
                            {
                                MessageBox.Show("Rice record updated successfully!", "Update Complete", MessageBoxButton.OK, MessageBoxImage.Information);
                            }
                        }
                        catch (Exception ex)
                        {
                            // Rollback transaction on error
                            transaction.Rollback();
                            throw;
                        }
                    }
                }
                catch (MySqlException ex)
                {
                    MessageBox.Show($"MySQL Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"General Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
            }
            
            // Show detailed summary if milling was updated
            if (riceSource == "Milled" && millingId > 0)
            {
                string summaryMessage = "Rice and milling records updated successfully!\n\n";
                summaryMessage += $"Milling Recovery Impact:\n";
                summaryMessage += $"• Recovery Rate: {oldRecovery:N1}% → {recoveryRate:N1}%\n";
                summaryMessage += $"• Loss: {oldLoss:N2}kg → {newLoss:N2}kg\n";
                summaryMessage += $"• Output: {oldOutputWeight:N2}kg → {newOutputWeight:N2}kg\n";
                
                if (soldSacks > 0)
                {
                    summaryMessage += $"\n📊 Sales Context:\n";
                    summaryMessage += $"• {soldSacks} sacks have already been sold\n";
                    summaryMessage += $"• Current inventory: {currentStock} sacks\n";
                    summaryMessage += $"• Available for future sales: {newSacks - soldSacks} sacks\n";
                    summaryMessage += $"• Analytics will reflect accurate production vs sales data\n";
                }
                else
                {
                    summaryMessage += $"\n📦 Inventory Status:\n";
                    summaryMessage += $"• No sales recorded for this rice batch\n";
                    summaryMessage += $"• Full production available for future sales\n";
                }
                
                // Add bulk rice information if relevant
                if (hasBulkRice)
                {
                    summaryMessage += $"\n🌾 Bulk Rice Information:\n";
                    summaryMessage += $"• This batch has {currentBulkRice:N2}kg of bulk rice\n";
                    summaryMessage += $"• Bulk rice remains unaffected by sack quantity changes\n";
                    summaryMessage += $"• Total available: {newSacks} sacks + {currentBulkRice:N2}kg bulk\n";
                }
                
                // Add FIFO considerations if relevant
                if (soldSacks > 0 && Math.Abs(outputDifference) > 0)
                {
                    summaryMessage += $"\n🔄 FIFO Considerations:\n";
                    summaryMessage += $"• Production changes may affect FIFO deduction order\n";
                    summaryMessage += $"• Sales analytics will reflect corrected production data\n";
                    summaryMessage += $"• Inventory tracking remains accurate\n";
                }
                
                MessageBox.Show(summaryMessage, "Milling Update Complete", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            
            this.DialogResult = true;
            this.Close();
        }



        private void CloseBtn(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }

        private void LoadVariants()
        {
            using (MySqlConnection connection = new MySqlConnection(Data.ConnectionString))
            {
                try
                {
                    connection.Open();
                    string query = "SELECT ID, Name FROM Variants";
                    MySqlCommand command = new MySqlCommand(query, connection);
                    MySqlDataReader reader = command.ExecuteReader();
                    riceData.Clear();
                    while (reader.Read())
                    {
                        riceData.Add(new Rice
                        {
                            ID = reader.GetInt32(0),
                            Name = reader.GetString(1)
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
        }


        private void HandleAutoComplete(object sender, KeyEventArgs e)
        {
            string userInput = variants.Text;

            var filteredData = string.IsNullOrWhiteSpace(userInput)
                ? riceData
                : riceData.Where(item => item.Name.IndexOf(userInput, StringComparison.OrdinalIgnoreCase) >= 0).ToList();

            variants.ItemsSource = filteredData;
            variants.IsDropDownOpen = !string.IsNullOrWhiteSpace(userInput) && filteredData.Any();
        }

        public class Rice
        {
            public int ID { get; set; }
            public string Name { get; set; }
        }

        private double GetWeightPerSack()
        {
            if (weightPerSackComboBox.SelectedItem is ComboBoxItem selected && selected.Content.ToString() == "Custom...")
            {
                double custom = 0;
                double.TryParse(customWeightPerSack.Text, out custom);
                return custom;
            }
            else if (weightPerSackComboBox.SelectedItem is ComboBoxItem selectedItem)
            {
                double val = 0;
                double.TryParse(selectedItem.Content.ToString(), out val);
                return val;
            }
            return 0;
        }
        private void WeightPerSackComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (weightPerSackComboBox.SelectedItem is ComboBoxItem selected && selected.Content.ToString() == "Custom...")
            {
                customWeightPerSack.Visibility = Visibility.Visible;
            }
            else
            {
                customWeightPerSack.Visibility = Visibility.Collapsed;
            }
            RecalculateOutputWeight(null, null);
        }
        private void RecalculateOutputWeight(object sender, TextChangedEventArgs e)
        {
            int qty = 0;
            double looseRice = 0;
            int.TryParse(quantity.Text, out qty);
            double.TryParse(looseRiceKg.Text, out looseRice);
            double weightPerSack = GetWeightPerSack();
            double outputWeight = qty * weightPerSack + looseRice;
            totalOutputWeight.Text = outputWeight.ToString("N2");
        }
        
        // Real-time palay sack weight validation
        private void ValidatePalaySackWeight(object sender, TextChangedEventArgs e)
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(palayQuantityMilled.Text) && !string.IsNullOrWhiteSpace(palayInputWeight.Text))
                {
                    if (int.TryParse(palayQuantityMilled.Text, out int palayQty) && double.TryParse(palayInputWeight.Text, out double palayWeight))
                    {
                        if (palayQty > 0)
                        {
                            double palayWeightPerSack = palayWeight / palayQty;
                            
                            // Update validation status with visual feedback
                            if (palayWeightPerSack > 60)
                            {
                                palayQuantityMilled.BorderBrush = System.Windows.Media.Brushes.Orange;
                                palayInputWeight.BorderBrush = System.Windows.Media.Brushes.Orange;
                                palayQuantityMilled.ToolTip = $"⚠️ Warning: {palayWeightPerSack:N1} kg per sack (very heavy)\nTypical range: 40-60 kg";
                                palayInputWeight.ToolTip = $"⚠️ Warning: {palayWeightPerSack:N1} kg per sack (very heavy)\nTypical range: 40-60 kg";
                            }
                            else if (palayWeightPerSack < 40)
                            {
                                palayQuantityMilled.BorderBrush = System.Windows.Media.Brushes.Orange;
                                palayInputWeight.BorderBrush = System.Windows.Media.Brushes.Orange;
                                palayQuantityMilled.ToolTip = $"⚠️ Warning: {palayWeightPerSack:N1} kg per sack (very light)\nTypical range: 40-60 kg";
                                palayInputWeight.ToolTip = $"⚠️ Warning: {palayWeightPerSack:N1} kg per sack (very light)\nTypical range: 40-60 kg";
                            }
                            else
                            {
                                palayQuantityMilled.BorderBrush = System.Windows.Media.Brushes.Gray;
                                palayInputWeight.BorderBrush = System.Windows.Media.Brushes.Gray;
                                palayQuantityMilled.ToolTip = $"✅ Good: {palayWeightPerSack:N1} kg per sack (typical range)";
                                palayInputWeight.ToolTip = $"✅ Good: {palayWeightPerSack:N1} kg per sack (typical range)";
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // Handle any errors silently
            }
        }

    }
}
