using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using MySql.Data.MySqlClient;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace inventory_rice_mill.Pages
{
    public partial class MillingPage : Page
    {
        public class PaddyBatch
        {
            public int ID { get; set; }
            public string Display { get; set; }
            public int TotalWeight { get; set; }
            public int Quantity { get; set; }
            public string Variant { get; set; }
            public DateTime PurchaseDate { get; set; } // <-- Add this
        }

        private List<PaddyBatch> allBatches = new List<PaddyBatch>(); // Store all batches for filtering
        private bool isUserTyping = false;

        public MillingPage()
        {
            InitializeComponent();
            SubmitErrorText.Visibility = Visibility.Collapsed;
            if (!SessionManager.HasPermission("milling_input"))
            {
                MessageBox.Show("You do not have permission to access this page.", "Access Denied", MessageBoxButton.OK, MessageBoxImage.Warning);
                NavigationService?.GoBack();
                return;
            }
            LoadDryPaddyBatches();
            RiceSacksProducedTextBox.TextChanged += MillingOutputFields_TextChanged;
            WeightPerSackComboBox.SelectionChanged += WeightPerSackComboBox_SelectionChanged;
            CustomWeightPerSackTextBox.TextChanged += MillingOutputFields_TextChanged;
            LooseRiceKgTextBox.TextChanged += MillingOutputFields_TextChanged;
            PaddyBatchComboBox.SelectionChanged += PaddyBatchComboBox_SelectionChanged;
            PaddyBatchComboBox.SelectionChanged += ValidateForm;
            MillingDatePicker.SelectedDateChanged += ValidateForm;
            QuantityTextBox.TextChanged += ValidateForm;
            InputWeightTextBox.TextChanged += ValidateForm;
            RiceSacksProducedTextBox.TextChanged += ValidateForm;
            LooseRiceKgTextBox.TextChanged += ValidateForm;
            WeightPerSackComboBox.SelectionChanged += ValidateForm;
            CustomWeightPerSackTextBox.TextChanged += ValidateForm;
            GrainLengthComboBox.SelectionChanged += ValidateForm;
            RiceSackNameTextBox.TextChanged += ValidateForm;
            RegisterTypingEvents();
            MillingDatePicker.SelectedDate = DateTime.Today;
            ValidateForm();
            // Set default date to today
        }

        private void RegisterTypingEvents()
        {
            PaddyBatchComboBox.GotKeyboardFocus += Field_GotKeyboardFocus;
            PaddyBatchComboBox.LostKeyboardFocus += Field_LostKeyboardFocus;
            MillingDatePicker.GotKeyboardFocus += Field_GotKeyboardFocus;
            MillingDatePicker.LostKeyboardFocus += Field_LostKeyboardFocus;
            QuantityTextBox.GotKeyboardFocus += Field_GotKeyboardFocus;
            QuantityTextBox.LostKeyboardFocus += Field_LostKeyboardFocus;
            InputWeightTextBox.GotKeyboardFocus += Field_GotKeyboardFocus;
            InputWeightTextBox.LostKeyboardFocus += Field_LostKeyboardFocus;
            RiceSacksProducedTextBox.GotKeyboardFocus += Field_GotKeyboardFocus;
            RiceSacksProducedTextBox.LostKeyboardFocus += Field_LostKeyboardFocus;
            WeightPerSackComboBox.GotKeyboardFocus += Field_GotKeyboardFocus;
            WeightPerSackComboBox.LostKeyboardFocus += Field_LostKeyboardFocus;
            CustomWeightPerSackTextBox.GotKeyboardFocus += Field_GotKeyboardFocus;
            CustomWeightPerSackTextBox.LostKeyboardFocus += Field_LostKeyboardFocus;
            LooseRiceKgTextBox.GotKeyboardFocus += Field_GotKeyboardFocus;
            LooseRiceKgTextBox.LostKeyboardFocus += Field_LostKeyboardFocus;
            GrainLengthComboBox.GotKeyboardFocus += Field_GotKeyboardFocus;
            GrainLengthComboBox.LostKeyboardFocus += Field_LostKeyboardFocus;
            RiceSackNameTextBox.GotKeyboardFocus += Field_GotKeyboardFocus;
            RiceSackNameTextBox.LostKeyboardFocus += Field_LostKeyboardFocus;
        }

        private void Field_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            isUserTyping = true;
            ValidateForm();
        }

        private void Field_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            isUserTyping = false;
            ValidateForm();
        }

        private void DatePicker_Loaded(object sender, RoutedEventArgs e)
        {
            var datePicker = sender as DatePicker;
            if (datePicker != null)
            {
                var textBlock = datePicker.Template.FindName("PART_TextBox", datePicker) as DatePickerTextBox;
                if (textBlock != null)
                {
                    textBlock.Text = "Select a date";
                    var binding = new System.Windows.Data.Binding("SelectedDate")
                    {
                        RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.Self),
                        StringFormat = "MMMM dd, yyyy",
                        TargetNullValue = "Select a date"
                    };
                    textBlock.SetBinding(DatePickerTextBox.TextProperty, binding);
                }
            }
        }

        private void LoadDryPaddyBatches()
        {
            allBatches.Clear();
            using (var conn = new MySqlConnection(Data.ConnectionString))
            {
                conn.Open();
                // Only include batches with MoistureContent <= 14%
                string query = "SELECT ID, Name, Date, TotalWeight, Quantity, Variant, MoistureContent FROM palay WHERE TotalWeight > 0 AND Quantity > 0";
                using (var cmd = new MySqlCommand(query, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        double moisture = 0;
                        double.TryParse(reader["MoistureContent"].ToString(), out moisture);
                        if (moisture <= 14)
                        {
                            string dateStr = Convert.ToDateTime(reader["Date"]).ToString("dd/MM/yyyy");
                            int qty = Convert.ToInt32(reader["Quantity"]);
                            allBatches.Add(new PaddyBatch
                            {
                                ID = Convert.ToInt32(reader["ID"]),
                                Display = $"{reader["Name"]} | {dateStr} | {reader["TotalWeight"]}kg | {qty} sacks | {reader["Variant"]} | {reader["MoistureContent"]}% MC",
                                TotalWeight = Convert.ToInt32(reader["TotalWeight"]),
                                Quantity = qty,
                                Variant = reader["Variant"].ToString(),
                                PurchaseDate = Convert.ToDateTime(reader["Date"])
                            });
                        }
                    }
                }
            }
            // Initially show all batches
            PaddyBatchComboBox.ItemsSource = allBatches;
        }

        private void BatchSearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            string searchText = BatchSearchBox.Text?.Trim().ToLower() ?? "";
            
            if (string.IsNullOrEmpty(searchText))
            {
                // Show all batches if search is empty
                PaddyBatchComboBox.ItemsSource = allBatches;
                SearchResultsText.Visibility = Visibility.Collapsed;
                return;
            }

            // Filter batches by supplier name or variety
            var filteredBatches = allBatches.Where(batch => 
                batch.Display.ToLower().Contains(searchText) ||
                batch.Variant.ToLower().Contains(searchText)
            ).ToList();

            PaddyBatchComboBox.ItemsSource = filteredBatches;
            
            // Show results count
            if (filteredBatches.Count != allBatches.Count)
            {
                SearchResultsText.Text = $"Showing {filteredBatches.Count} of {allBatches.Count} batches";
                SearchResultsText.Visibility = Visibility.Visible;
            }
            else
            {
                SearchResultsText.Visibility = Visibility.Collapsed;
            }
            
            // Clear selection if current selection is not in filtered results
            if (PaddyBatchComboBox.SelectedItem != null && !filteredBatches.Contains(PaddyBatchComboBox.SelectedItem))
            {
                PaddyBatchComboBox.SelectedIndex = -1;
            }
        }

        private void WeightPerSackComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (WeightPerSackComboBox.SelectedItem is ComboBoxItem selectedItem && selectedItem.Content.ToString() == "Custom...")
            {
                CustomWeightPerSackTextBox.Visibility = Visibility.Visible;
            }
            else
            {
                CustomWeightPerSackTextBox.Visibility = Visibility.Collapsed;
                CustomWeightPerSackTextBox.Text = string.Empty;
            }
            MillingOutputFields_TextChanged(null, null);
        }

        private double GetSelectedWeightPerSack()
        {
            if (WeightPerSackComboBox.SelectedItem is ComboBoxItem selectedItem)
            {
                if (selectedItem.Content.ToString() == "Custom...")
                {
                    if (double.TryParse(CustomWeightPerSackTextBox.Text, out double customSize) && customSize > 0)
                        return customSize;
                    else
                        return 0;
                }
                else if (double.TryParse(selectedItem.Content.ToString(), out double size))
                {
                    return size;
                }
            }
            return 0;
        }

        private void MillingOutputFields_TextChanged(object sender, TextChangedEventArgs e)
        {
            int sacks = 0;
            double weightPerSack = GetSelectedWeightPerSack();
            double looseRice = 0;
            double inputWeight = 0;
            double total = 0;
            double recovery = 0;
            int.TryParse(RiceSacksProducedTextBox.Text, out sacks);
            double.TryParse(LooseRiceKgTextBox.Text, out looseRice);
            double.TryParse(InputWeightTextBox.Text, out inputWeight);
            if (sacks > 0 && weightPerSack > 0)
            {
                total = sacks * weightPerSack + looseRice;
                TotalOutputWeightTextBox.Text = total.ToString("N2");
                if (inputWeight > 0)
                {
                    recovery = (total / inputWeight) * 100.0;
                    MillingRecoveryTextBox.Text = recovery.ToString("N2");
                }
                else
                {
                    MillingRecoveryTextBox.Text = string.Empty;
                }
            }
            else
            {
                TotalOutputWeightTextBox.Text = string.Empty;
                MillingRecoveryTextBox.Text = string.Empty;
            }
        }

        private void PaddyBatchComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var selectedBatch = PaddyBatchComboBox.SelectedItem as PaddyBatch;
            if (selectedBatch != null)
            {
                RiceSackNameTextBox.Text = selectedBatch.Variant;
            }
        }

        private bool submitAttempted = false;

        private void ValidateForm(object sender = null, EventArgs e = null)
        {
            var missing = GetMissingFields();
            bool isValid = missing.Count == 0;
            UpdateSubmitButtonState(isValid, "Record milling.");

            if (missing.Count > 0)
            {
                string msg = "Please fill out: " + string.Join(", ", missing);
                RecordMillingButton.ToolTip = msg;
                if (submitAttempted || isUserTyping)
                {
                    SubmitErrorText.Text = msg;
                    SubmitErrorText.Visibility = Visibility.Visible;
                }
                else
                {
                    SubmitErrorText.Text = string.Empty;
                    SubmitErrorText.Visibility = Visibility.Collapsed;
                }
            }
            else
            {
                RecordMillingButton.ToolTip = "Record milling.";
                SubmitErrorText.Text = string.Empty;
                SubmitErrorText.Visibility = Visibility.Collapsed;
            }
        }

        private void UpdateSubmitButtonState(bool isValid, string validTooltip)
        {
            RecordMillingButton.IsEnabled = isValid;
            RecordMillingButton.Background = isValid
                ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2E7D32"))
                : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#BDBDBD"));
            RecordMillingButton.Foreground = Brushes.White;
            RecordMillingButton.ToolTip = isValid ? validTooltip : RecordMillingButton.ToolTip;
        }

        private List<string> GetMissingFields()
        {
            var missing = new List<string>();
            if (PaddyBatchComboBox.SelectedItem == null) missing.Add("Paddy Batch");
            if (MillingDatePicker.SelectedDate == null) missing.Add("Milling Date");
            if (!int.TryParse(QuantityTextBox.Text, out int palaySacks) || palaySacks <= 0) missing.Add("Quantity (sacks) of Palay Milled");
            if (!double.TryParse(InputWeightTextBox.Text, out double inputWeight) || inputWeight <= 0) missing.Add("Input Weight (kg)");
            if (!int.TryParse(RiceSacksProducedTextBox.Text, out int riceSacks) || riceSacks < 0) missing.Add("Number of Rice Sacks Produced");
            if (GetSelectedWeightPerSack() <= 0) missing.Add("Weight per Sack (kg)");
            if (!double.TryParse(LooseRiceKgTextBox.Text, out double looseRice) || looseRice < 0) missing.Add("Filler (Loose Rice, kg)");
            if (GrainLengthComboBox.SelectedItem == null) missing.Add("Grain Length");
            if (string.IsNullOrWhiteSpace(RiceSackNameTextBox.Text)) missing.Add("Rice Sack Name/Brand");
            return missing;
        }

        private void RecordMilling_Click(object sender, RoutedEventArgs e)
        {
            submitAttempted = true;
            ValidateForm();
            if (SubmitErrorText.Visibility == Visibility.Visible) return;
            var missing = GetMissingFields();
            if (missing.Count > 0)
            {
                string msg = "Please fill out: " + string.Join(", ", missing);
                MessageBox.Show(msg, "Missing or Invalid Fields", MessageBoxButton.OK, MessageBoxImage.Warning);
                SubmitErrorText.Text = msg;
                SubmitErrorText.Visibility = Visibility.Visible;
                return;
            }
            int palaySacks;
            if (!int.TryParse(QuantityTextBox.Text, out palaySacks) || palaySacks <= 0)
            {
                MessageBox.Show("Enter a valid quantity (number of palay sacks milled).");
                return;
            }
            var selectedBatch = PaddyBatchComboBox.SelectedItem as PaddyBatch;
            if (selectedBatch == null)
            {
                MessageBox.Show("Please select a paddy batch.");
                return;
            }
            string selectedVariant = selectedBatch.Variant;
            string grainLength = (GrainLengthComboBox.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "";
            string riceSackName = RiceSackNameTextBox.Text.Trim();
            if (!System.Text.RegularExpressions.Regex.IsMatch(riceSackName, @"^[a-zA-Z0-9 ]+$"))
            {
                MessageBox.Show("Rice Sack Name/Brand can only contain letters, numbers, and spaces. No special characters allowed.", "Invalid Input", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (string.IsNullOrWhiteSpace(grainLength))
            {
                MessageBox.Show("Please select a grain length.");
                return;
            }
            if (string.IsNullOrWhiteSpace(riceSackName))
            {
                MessageBox.Show("Please enter a rice sack name/brand.");
                return;
            }
            if (!double.TryParse(InputWeightTextBox.Text, out double inputWeight) || inputWeight <= 0)
            {
                MessageBox.Show("Enter a valid input weight.");
                return;
            }
            if (!int.TryParse(RiceSacksProducedTextBox.Text, out int riceSacks) || riceSacks < 0)
            {
                MessageBox.Show("Enter a valid number of rice sacks produced.");
                return;
            }
            double weightPerSack = GetSelectedWeightPerSack();
            if (weightPerSack <= 0)
            {
                MessageBox.Show("Enter a valid weight per sack.");
                return;
            }
            if (!double.TryParse(LooseRiceKgTextBox.Text, out double looseRice) || looseRice < 0)
            {
                MessageBox.Show("Enter a valid filler (loose rice) value.");
                return;
            }
            double totalOutputWeight = riceSacks * weightPerSack + looseRice;
            if (totalOutputWeight > inputWeight)
            {
                MessageBox.Show("Total output weight cannot be greater than input weight.");
                return;
            }
            if (inputWeight > selectedBatch.TotalWeight)
            {
                MessageBox.Show("Input weight cannot be greater than available batch weight.");
                return;
            }

            DateTime palayPurchaseDate = selectedBatch.PurchaseDate;
            DateTime? millingDate = MillingDatePicker.SelectedDate;
            if (!millingDate.HasValue)
            {
                MessageBox.Show("Please select a valid milling date.", "Date Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (millingDate.Value < palayPurchaseDate)
            {
                MessageBox.Show($"You cannot mill palay before it was purchased.\nPurchase Date: {palayPurchaseDate:MMMM dd, yyyy}\nMilling Date: {millingDate.Value:MMMM dd, yyyy}", "Invalid Date", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string notes = NotesTextBox.Text;
            string formattedDate = millingDate.HasValue ? millingDate.Value.ToString("yyyy-MM-dd") : "";

            // Log the milling action
            UserLogger.Log("Add Milling", $"Batch: {selectedBatch?.ID}, Input: {inputWeight}kg, Output: {totalOutputWeight}kg, Date: {formattedDate}");

            // Get type from selected batch
            string selectedType = "";
            using (var conn = new MySqlConnection(Data.ConnectionString))
            {
                conn.Open();
                string typeQuery = "SELECT Type FROM palay WHERE ID = @ID";
                using (var cmd = new MySqlCommand(typeQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@ID", selectedBatch.ID);
                    var result = cmd.ExecuteScalar();
                    if (result != null)
                        selectedType = result.ToString();
                }
            }

            // VALIDATION: Check palay sack weight (40-65kg typical range)
            if (palaySacks > 0)
            {
                double palayWeightPerSack = inputWeight / palaySacks;
                if (palayWeightPerSack < 40 || palayWeightPerSack > 65)
                {
                    var result = MessageBox.Show(
                        $"⚠️ UNREALISTIC PALAY SACK WEIGHT ⚠️\n\n" +
                        $"Your milling data shows:\n" +
                        $"• Palay Sacks Milled: {palaySacks} sacks\n" +
                        $"• Input Weight: {inputWeight:N0} kg\n" +
                        $"• Weight per Sack: {palayWeightPerSack:N1} kg\n\n" +
                        $"Typical palay sack weights are 40-65 kg.\n\n" +
                        $"Are you sure this is correct?",
                        "Unrealistic Palay Sack Weight", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                    if (result == MessageBoxResult.No)
                        return;
                }
            }

            // VALIDATION: Check rice sack weight (typical: 25kg or 50kg)
            if (riceSacks > 0 && weightPerSack > 0)
            {
                if (weightPerSack != 25 && weightPerSack != 50 && (weightPerSack < 20 || weightPerSack > 60))
                {
                    var result = MessageBox.Show(
                        $"⚠️ UNUSUAL RICE SACK WEIGHT ⚠️\n\n" +
                        $"Weight per sack: {weightPerSack:N1} kg\n\n" +
                        $"Typical rice sack weights are 25 kg or 50 kg.\n\n" +
                        $"Are you sure this is correct?",
                        "Unusual Rice Sack Weight", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                    if (result == MessageBoxResult.No)
                        return;
                }
            }

            double loss = inputWeight - totalOutputWeight;
            
            // CRITICAL VALIDATION: Prevent negative loss and unrealistic recovery
            if (loss < 0)
            {
                MessageBox.Show($"Invalid milling data: Output weight ({totalOutputWeight:N2} kg) cannot exceed input weight ({inputWeight:N2} kg).\n\n" +
                              "This would result in negative loss, which is impossible. Please check your input values.", 
                              "Invalid Milling Data", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            
            double recoveryRate = inputWeight > 0 ? (totalOutputWeight / inputWeight) * 100 : 0;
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

            // Insert into milling table
            using (var conn = new MySqlConnection(Data.ConnectionString))
            {
                conn.Open();
                var tx = conn.BeginTransaction();
                try
                {
                    // 1. Insert milling event
                    string insertMilling = "INSERT INTO milling (PalayID, Date, InputWeight, OutputWeight, Loss, Notes, Quantity, GrainLength, RiceSackName) VALUES (@PalayID, @Date, @InputWeight, @OutputWeight, @Loss, @Notes, @Quantity, @GrainLength, @RiceSackName)";
                    using (var cmd = new MySqlCommand(insertMilling, conn, tx))
                    {
                        cmd.Parameters.AddWithValue("@PalayID", selectedBatch.ID);
                        cmd.Parameters.AddWithValue("@Date", formattedDate);
                        cmd.Parameters.AddWithValue("@InputWeight", inputWeight);
                        cmd.Parameters.AddWithValue("@OutputWeight", totalOutputWeight);
                        cmd.Parameters.AddWithValue("@Loss", loss);
                        cmd.Parameters.AddWithValue("@Notes", notes);
                        cmd.Parameters.AddWithValue("@Quantity", palaySacks);
                        cmd.Parameters.AddWithValue("@GrainLength", grainLength);
                        cmd.Parameters.AddWithValue("@RiceSackName", riceSackName);
                        cmd.ExecuteNonQuery();
                    }

                    // 2. Deduct input weight and palay sacks from palay batch
                    string updatePalay = "UPDATE palay SET TotalWeight = TotalWeight - @InputWeight, Quantity = Quantity - @PalaySacks WHERE ID = @ID";
                    using (var cmd = new MySqlCommand(updatePalay, conn, tx))
                    {
                        cmd.Parameters.AddWithValue("@InputWeight", inputWeight);
                        cmd.Parameters.AddWithValue("@PalaySacks", palaySacks);
                        cmd.Parameters.AddWithValue("@ID", selectedBatch.ID);
                        cmd.ExecuteNonQuery();
                    }

                    // 3. Insert or update rice inventory (new workflow)
                    string checkRice = "SELECT ID, Quantity FROM rice WHERE Date = @Date AND Type = @Type AND Variant = @Variant AND Weight = @Weight AND Source = 'Milled' AND GrainLength = @GrainLength AND RiceSackName = @RiceSackName LIMIT 1";
                    using (var checkCmd = new MySqlCommand(checkRice, conn, tx))
                    {
                        checkCmd.Parameters.AddWithValue("@Date", formattedDate);
                        checkCmd.Parameters.AddWithValue("@Type", selectedType);
                        checkCmd.Parameters.AddWithValue("@Variant", selectedVariant);
                        checkCmd.Parameters.AddWithValue("@Weight", weightPerSack);
                        checkCmd.Parameters.AddWithValue("@GrainLength", grainLength);
                        checkCmd.Parameters.AddWithValue("@RiceSackName", riceSackName);
                        using (var reader = checkCmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                // Update existing record
                                int riceId = reader.GetInt32("ID");
                                int existingQty = reader.GetInt32("Quantity");
                                reader.Close();
                                string updateRice = "UPDATE rice SET Quantity = @NewQty, LooseRiceKg = LooseRiceKg + @LooseRiceKg WHERE ID = @ID";
                                using (var updateCmd = new MySqlCommand(updateRice, conn, tx))
                                {
                                    updateCmd.Parameters.AddWithValue("@NewQty", existingQty + riceSacks);
                                    updateCmd.Parameters.AddWithValue("@LooseRiceKg", looseRice);
                                    updateCmd.Parameters.AddWithValue("@ID", riceId);
                                    updateCmd.ExecuteNonQuery();
                                }
                                
                                // Track rice production costs for COGS calculation (for additional production)
                                TrackRiceProductionCosts(conn, tx, riceId, selectedBatch.ID, inputWeight, totalOutputWeight);
                            }
                            else
                            {
                                reader.Close();
                                // Insert new record
                                string insertRice = "INSERT INTO rice (Date, Type, Quantity, Weight, Variant, Source, LooseRiceKg, GrainLength, RiceSackName) VALUES (@Date, @Type, @Quantity, @Weight, @Variant, 'Milled', @LooseRiceKg, @GrainLength, @RiceSackName)";
                                using (var insertCmd = new MySqlCommand(insertRice, conn, tx))
                                {
                                    insertCmd.Parameters.AddWithValue("@Date", formattedDate);
                                    insertCmd.Parameters.AddWithValue("@Type", selectedType);
                                    insertCmd.Parameters.AddWithValue("@Quantity", riceSacks);
                                    insertCmd.Parameters.AddWithValue("@Weight", weightPerSack);
                                    insertCmd.Parameters.AddWithValue("@Variant", selectedVariant);
                                    insertCmd.Parameters.AddWithValue("@LooseRiceKg", looseRice);
                                    insertCmd.Parameters.AddWithValue("@GrainLength", grainLength);
                                    insertCmd.Parameters.AddWithValue("@RiceSackName", riceSackName);
                                    insertCmd.ExecuteNonQuery();
                                }
                                
                                // Get the newly inserted rice ID for cost tracking
                                string getRiceId = "SELECT LAST_INSERT_ID() as RiceID";
                                int riceId = 0;
                                using (var riceIdCmd = new MySqlCommand(getRiceId, conn, tx))
                                {
                                    riceId = Convert.ToInt32(riceIdCmd.ExecuteScalar());
                                }
                                
                                // Track rice production costs for COGS calculation
                                TrackRiceProductionCosts(conn, tx, riceId, selectedBatch.ID, inputWeight, totalOutputWeight);
                            }
                        }
                    }

                    tx.Commit();
                    MessageBox.Show("Milling recorded successfully!");
                    LoadDryPaddyBatches(); // Refresh list
                }
                catch (Exception ex)
                {
                    tx.Rollback();
                    MessageBox.Show("Error: " + ex.Message);
                }
            }
            // After successful submit, reset submitAttempted
            submitAttempted = false;
            ValidateForm();
        }
        
        /// <summary>
        /// Tracks rice production costs for COGS calculation
        /// This method calculates and stores the cost per kg of rice produced
        /// </summary>
        private void TrackRiceProductionCosts(MySqlConnection conn, MySqlTransaction tx, int riceId, int palayBatchId, double inputWeight, double outputWeight)
        {
            try
            {
                // Get palay cost information
                string getPalayCost = "SELECT Price, TotalPrice FROM palay WHERE ID = @PalayBatchId";
                double palayCostPerKg = 0;
                double totalPalayCost = 0;
                
                using (var costCmd = new MySqlCommand(getPalayCost, conn, tx))
                {
                    costCmd.Parameters.AddWithValue("@PalayBatchId", palayBatchId);
                    using (var costReader = costCmd.ExecuteReader())
                    {
                        if (costReader.Read())
                        {
                            palayCostPerKg = costReader["Price"] != DBNull.Value ? Convert.ToDouble(costReader["Price"]) : 0;
                            totalPalayCost = costReader["TotalPrice"] != DBNull.Value ? Convert.ToDouble(costReader["TotalPrice"]) : 0;
                        }
                    }
                }
                
                if (palayCostPerKg > 0 && outputWeight > 0)
                {
                    // Calculate cost per kg of rice produced
                    double costPerKgRice = (inputWeight * palayCostPerKg) / outputWeight;
                    
                    // Store the cost information in rice table for COGS calculation
                    string updateCost = "UPDATE rice SET CostPerKg = @CostPerKg, PalayBatchID = @PalayBatchID, InputWeight = @InputWeight, OutputWeight = @OutputWeight WHERE ID = @RiceID";
                    using (var updateCostCmd = new MySqlCommand(updateCost, conn, tx))
                    {
                        updateCostCmd.Parameters.AddWithValue("@CostPerKg", costPerKgRice);
                        updateCostCmd.Parameters.AddWithValue("@PalayBatchID", palayBatchId);
                        updateCostCmd.Parameters.AddWithValue("@InputWeight", inputWeight);
                        updateCostCmd.Parameters.AddWithValue("@OutputWeight", outputWeight);
                        updateCostCmd.Parameters.AddWithValue("@RiceID", riceId);
                        updateCostCmd.ExecuteNonQuery();
                    }
                    
                    // Log the cost tracking for audit purposes
                    UserLogger.Log("Rice Cost Tracking", $"RiceID: {riceId}, PalayBatchID: {palayBatchId}, CostPerKg: ₱{costPerKgRice:N2}, Input: {inputWeight}kg, Output: {outputWeight}kg");
                }
            }
            catch (Exception ex)
            {
                // Log error but don't fail the milling process
                UserLogger.Log("Cost Tracking Error", $"Error tracking costs for RiceID {riceId}: {ex.Message}");
            }
        }

        private void RiceSackNameTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            // Intentionally left blank: keep handler for future extensions/validation.
        }
    }
}