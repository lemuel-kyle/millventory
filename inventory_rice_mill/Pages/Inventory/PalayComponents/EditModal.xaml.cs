using System;
using System.Collections.Generic;
using MySql.Data.MySqlClient;
using System.Linq;
using System.Net;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace inventory_rice_mill.Pages.Inventory.PalayComponents
{
    public partial class EditModal : Window
    {

        private readonly List<Rice> riceData = new List<Rice>();
        public EditModal(int id)
        {
            InitializeComponent();
            LoadContent(id);
            LoadRiceData();
            AutoCompleteBox.ItemsSource = riceData;
            
            // Add real-time validation for quantity changes
            quantity.TextChanged += (s, e) => ValidatePalaySackWeight();
            
            // Add real-time validation for moisture content
            moistureContent.TextChanged += (s, e) => ValidateMoistureContent();
            
            // Add real-time validation for price changes
            price.TextChanged += (s, e) => ValidatePriceReasonability();
        }
        public void LoadContent(int id)
        {
            RiceEntry riceEntry = null;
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
                        riceEntry = new RiceEntry
                        {
                            ID = reader["ID"].ToString(),
                            Date = reader["Date"].ToString(),
                            Name = reader["Name"].ToString(),
                            ContactNo = reader["ContactNo"].ToString(),
                            Address = reader["Address"].ToString(),
                            Type = reader["Type"].ToString(),
                            Variant = reader["Variant"].ToString(),
                            MoistureContent = reader["MoistureContent"].ToString(),
                            Quantity = reader["Quantity"].ToString(),
                            TotalWeight = reader["TotalWeight"].ToString(),
                            Price = reader["Price"].ToString(),
                            TotalPrice = reader["TotalPrice"].ToString()
                        };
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

            // If data was found, display it
            if (riceEntry != null)
            {
                Id.Text = riceEntry.ID.ToString();
                // Parse and set date for DatePicker
                if (DateTime.TryParseExact(riceEntry.Date, "dd/MM/yyyy", null, System.Globalization.DateTimeStyles.None, out DateTime parsedDate))
                {
                    date.SelectedDate = parsedDate;
                }
                else
                {
                    date.SelectedDate = DateTime.Now; // Fallback to current date
                }
                name.Text = riceEntry.Name;
                contactNo.Text = riceEntry.ContactNo;
                address.Text = riceEntry.Address;
                type.Text = riceEntry.Type;
                AutoCompleteBox.Text = riceEntry.Variant;
                moistureContent.Text = riceEntry.MoistureContent;
                quantity.Text = riceEntry.Quantity;
                totalWeight.Text = riceEntry.TotalWeight;
                // Convert kg to tons for display
                if (double.TryParse(riceEntry.TotalWeight, out double weightKg))
                {
                    double weightTons = weightKg / 1000.0;
                    totalWeightTons.Text = weightTons.ToString("F3");
                }
                price.Text = riceEntry.Price;
                totalPrice.Text = riceEntry.TotalPrice;
            }
        }

        public class RiceEntry
        {
            public string ID { get; set; }
            public string Date { get; set; }
            public string Name { get; set; }
            public string ContactNo { get; set; }
            public string Address { get; set; }
            public string Type { get; set; }
            public string Variant { get; set; }
            public string MoistureContent { get; set; }
            public string Quantity { get; set; }
            public string TotalWeight { get; set; }
            public string Price { get; set; }
            public string TotalPrice { get; set; }
        }
        private void LoadRiceData()
        {
            using (MySqlConnection connection = new MySqlConnection(Data.ConnectionString))
            {
                try
                {
                    connection.Open();
                    string query = "SELECT ID, Name FROM Variants";
                    MySqlCommand command = new MySqlCommand(query, connection);
                    MySqlDataReader reader = command.ExecuteReader();

                    riceData.Clear(); // Assuming riceData is a collection (e.g., ObservableCollection<Rice> or List<Rice>)
                    while (reader.Read())
                    {
                        riceData.Add(new Rice
                        {
                            ID = reader.GetInt32("ID"), // Column name for better readability
                            Name = reader.GetString("Name")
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
            string userInput = AutoCompleteBox.Text;

            var filteredData = string.IsNullOrWhiteSpace(userInput)
                ? riceData
                : riceData.Where(item => item.Name.IndexOf(userInput, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            AutoCompleteBox.ItemsSource = filteredData;
            AutoCompleteBox.IsDropDownOpen = !string.IsNullOrWhiteSpace(userInput) && filteredData.Any();
        }

        public class Rice
        {
            public int ID { get; set; }
            public string Name { get; set; }
        }

        private void Button_Submit(object sender, RoutedEventArgs e)
        {            
            // Validate form before submitting
            if (!ValidateForm())
                return;
                
            // INVENTORY IMPACT CHECK: Check if palay has been used in milling
            if (!CheckPalayMillingImpact())
                return;
                
            // BUSINESS LOGIC VALIDATION: Show warnings for business concerns
            if (!CheckBusinessLogicWarnings())
                return;

            RiceEntry oldEntry = null;
            using (MySqlConnection connection = new MySqlConnection(Data.ConnectionString))
            {
                try
                {
                    connection.Open();
                    // Fetch original record for comparison
                    string selectQuery = "SELECT * FROM Palay WHERE ID = @ID";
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
                                    Name = reader["Name"].ToString(),
                                    ContactNo = reader["ContactNo"].ToString(),
                                    Address = reader["Address"].ToString(),
                                    Type = reader["Type"].ToString(),
                                    Variant = reader["Variant"].ToString(),
                                    MoistureContent = reader["MoistureContent"].ToString(),
                                    Quantity = reader["Quantity"].ToString(),
                                    TotalWeight = reader["TotalWeight"].ToString(),
                                    Price = reader["Price"].ToString(),
                                    TotalPrice = reader["TotalPrice"].ToString()
                                };
                            }
                        }
                    }
                    // Now update
                    string query = "UPDATE Palay SET Date = @Date, Name = @Name, ContactNo = @ContactNo, Address = @Address, Type = @Type, Variant = @Variant, MoistureContent = @MoistureContent, Quantity = @Quantity, TotalWeight = @TotalWeight, Price = @Price, TotalPrice = @TotalPrice WHERE ID = @ID";
                    using (MySqlCommand command = new MySqlCommand(query, connection))
                    {
                        // Format date from DatePicker
                        string formattedDate = date.SelectedDate?.ToString("dd/MM/yyyy") ?? DateTime.Now.ToString("dd/MM/yyyy");
                        
                        // Add parameters with values from the UI
                        command.Parameters.AddWithValue("@ID", Id.Text);
                        command.Parameters.AddWithValue("@Date", formattedDate);
                        command.Parameters.AddWithValue("@Name", name.Text);
                        command.Parameters.AddWithValue("@ContactNo", contactNo.Text);
                        command.Parameters.AddWithValue("@Address", address.Text);
                        command.Parameters.AddWithValue("@Type", type.Text);
                        command.Parameters.AddWithValue("@Variant", AutoCompleteBox.Text);
                        command.Parameters.AddWithValue("@MoistureContent", moistureContent.Text);
                        command.Parameters.AddWithValue("@Quantity", quantity.Text);
                        command.Parameters.AddWithValue("@TotalWeight", totalWeight.Text);
                        command.Parameters.AddWithValue("@Price", price.Text);
                        command.Parameters.AddWithValue("@TotalPrice", totalPrice.Text);
                        // Execute the query
                        command.ExecuteNonQuery();
                        // Compare and log changes
                        var changes = new List<string>();
                        if (oldEntry != null)
                        {
                            if (oldEntry.Date != formattedDate) changes.Add($"Date: {oldEntry.Date} → {formattedDate}");
                            if (oldEntry.Name != name.Text) changes.Add($"Name: {oldEntry.Name} → {name.Text}");
                            if (oldEntry.ContactNo != contactNo.Text) changes.Add($"Contact: {oldEntry.ContactNo} → {contactNo.Text}");
                            if (oldEntry.Address != address.Text) changes.Add($"Address: {oldEntry.Address} → {address.Text}");
                            if (oldEntry.Type != type.Text) changes.Add($"Type: {oldEntry.Type} → {type.Text}");
                            if (oldEntry.Variant != AutoCompleteBox.Text) changes.Add($"Variant: {oldEntry.Variant} → {AutoCompleteBox.Text}");
                            if (oldEntry.MoistureContent != moistureContent.Text) changes.Add($"Moisture: {oldEntry.MoistureContent} → {moistureContent.Text}");
                            if (oldEntry.Quantity != quantity.Text) changes.Add($"Quantity: {oldEntry.Quantity} → {quantity.Text}");
                            if (oldEntry.TotalWeight != totalWeight.Text) changes.Add($"Weight: {oldEntry.TotalWeight} → {totalWeight.Text}");
                            if (oldEntry.Price != price.Text) changes.Add($"Price: {oldEntry.Price} → {price.Text}");
                            if (oldEntry.TotalPrice != totalPrice.Text) changes.Add($"Total: {oldEntry.TotalPrice} → {totalPrice.Text}");
                            
                            // Add palay sack weight validation to log
                            if (int.TryParse(quantity.Text, out int logPalayQty) && double.TryParse(totalWeight.Text, out double logInputWeight))
                            {
                                if (logPalayQty > 0)
                                {
                                    double palayWeightPerSack = logInputWeight / logPalayQty;
                                    if (palayWeightPerSack > 60 || palayWeightPerSack < 40)
                                    {
                                        changes.Add($"⚠️ PALAY SACK WEIGHT: {palayWeightPerSack:N1} kg per sack (unusual)");
                                    }
                                    else
                                    {
                                        changes.Add($"✅ PALAY SACK WEIGHT: {palayWeightPerSack:N1} kg per sack (normal)");
                                    }
                                }
                            }
                            
                            // Add moisture content validation to log
                            if (double.TryParse(moistureContent.Text, out double logMoisture))
                            {
                                if (logMoisture > 25)
                                {
                                    changes.Add($"🌧️ HIGH MOISTURE: {logMoisture:N1}% - Storage risk");
                                }
                                else if (logMoisture > 18)
                                {
                                    changes.Add($"⚠️ ELEVATED MOISTURE: {logMoisture:N1}% - Monitor storage");
                                }
                                else if (logMoisture < 12)
                                {
                                    changes.Add($"🌾 LOW MOISTURE: {logMoisture:N1}% - Milling quality concern");
                                }
                                else
                                {
                                    changes.Add($"✅ OPTIMAL MOISTURE: {logMoisture:N1}% - Good condition");
                                }
                            }
                            
                            // Add price validation to log
                            if (decimal.TryParse(price.Text, out decimal logPrice))
                            {
                                if (logPrice < 10 || logPrice > 50)
                                {
                                    changes.Add($"💰 UNUSUAL PRICE: ₱{logPrice:N2} per kg (outside typical range)");
                                }
                                else
                                {
                                    changes.Add($"✅ REASONABLE PRICE: ₱{logPrice:N2} per kg (within typical range)");
                                }
                            }
                        }
                        if (changes.Count > 0)
                        {
                            UserLogger.Log("Edit Palay", $"ID: {Id.Text}, Changes: {string.Join(", ", changes)}");
                        }
                    }
                    MessageBox.Show("Palay entry updated successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                    this.DialogResult = true;
                    this.Close();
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

        private bool ValidateForm()
        {
            var errors = new List<string>();

            // Required fields
            if (date.SelectedDate == null)
                errors.Add("Date is required");
            else
            {
                // DATE LOGIC VALIDATION: Prevent future dates and warn about old records
                if (date.SelectedDate.Value > DateTime.Today)
                {
                    errors.Add("Date cannot be in the future");
                }
                else if (date.SelectedDate.Value < DateTime.Today.AddYears(-1))
                {
                    // Warning about very old records (will be shown as warning, not error)
                    // This will be handled in the submit validation
                }
            }
            if (string.IsNullOrWhiteSpace(name.Text))
                errors.Add("Name is required");
            if (string.IsNullOrWhiteSpace(contactNo.Text))
                errors.Add("Contact number is required");
            if (string.IsNullOrWhiteSpace(address.Text))
                errors.Add("Address is required");
            if (string.IsNullOrWhiteSpace(type.Text))
                errors.Add("Type is required");
            if (string.IsNullOrWhiteSpace(AutoCompleteBox.Text))
                errors.Add("Variety is required");

            // Numeric validations
            if (!string.IsNullOrWhiteSpace(moistureContent.Text) && !double.TryParse(moistureContent.Text, out _))
                errors.Add("Moisture content must be a valid number");
            if (!string.IsNullOrWhiteSpace(quantity.Text) && !int.TryParse(quantity.Text, out _))
                errors.Add("Quantity must be a valid whole number");
            
            // Check if at least one weight field is filled
            bool hasKgWeight = double.TryParse(totalWeight.Text, out double kgWeight) && kgWeight > 0;
            bool hasTonsWeight = double.TryParse(totalWeightTons.Text, out double tonsWeight) && tonsWeight > 0;
            if (!hasKgWeight && !hasTonsWeight)
                errors.Add("Total weight (kg or metric tons) is required");
            
            if (!string.IsNullOrWhiteSpace(price.Text) && !decimal.TryParse(price.Text, out _))
                errors.Add("Price must be a valid number");

            // Range validations
            if (double.TryParse(moistureContent.Text, out double moisture) && (moisture < 0 || moisture > 100))
                errors.Add("Moisture content must be between 0 and 100");
            if (int.TryParse(quantity.Text, out int qty) && qty <= 0)
                errors.Add("Quantity must be greater than 0");
            if (hasKgWeight && kgWeight <= 0)
                errors.Add("Total weight must be greater than 0");
            if (decimal.TryParse(price.Text, out decimal priceVal) && priceVal <= 0)
                errors.Add("Price must be greater than 0");

            // PALAY SACK WEIGHT VALIDATION: Check for unrealistic combinations
            if (!string.IsNullOrWhiteSpace(quantity.Text) && !string.IsNullOrWhiteSpace(totalWeight.Text))
            {
                if (int.TryParse(quantity.Text, out int palayQty) && double.TryParse(totalWeight.Text, out double palayWeight))
                {
                    if (palayQty > 0)
                    {
                        double palayWeightPerSack = palayWeight / palayQty;
                        if (palayWeightPerSack > 60 || palayWeightPerSack < 40)
                        {
                            errors.Add($"Palay Sack Weight: {palayWeightPerSack:N1} kg per sack (typical range: 40-60 kg)");
                        }
                    }
                }
            }
            
            // PRICE REASONABILITY CHECKS: Validate price per kg is within realistic ranges
            if (!string.IsNullOrWhiteSpace(price.Text) && decimal.TryParse(price.Text, out decimal pricePerKg))
            {
                // Typical palay prices: 15-35 PHP per kg (adjust based on your market)
                if (pricePerKg < 10 || pricePerKg > 50)
                {
                    errors.Add($"Price per kg: ₱{pricePerKg:N2} (typical range: ₱15-₱35 per kg)");
                }
            }
            
            // MOISTURE CONTENT BUSINESS LOGIC: Validate moisture vs. storage/pricing
            if (!string.IsNullOrWhiteSpace(moistureContent.Text) && double.TryParse(moistureContent.Text, out double moistureLevel))
            {
                if (moistureLevel > 25)
                {
                    errors.Add($"Moisture Content: {moistureLevel:N1}% (very high - affects storage stability)");
                }
                else if (moistureLevel > 18 && moistureLevel <= 25)
                {
                    // Warning level - add to warnings list instead of errors
                    // This will be handled in the submit validation
                }
            }

            // DATA CONSISTENCY VALIDATION: Check quantity × weight per sack = total weight
            if (!string.IsNullOrWhiteSpace(quantity.Text) && !string.IsNullOrWhiteSpace(totalWeight.Text))
            {
                if (int.TryParse(quantity.Text, out int qtyCheck) && double.TryParse(totalWeight.Text, out double weightCheck))
                {
                    if (qtyCheck > 0)
                    {
                        double expectedWeightPerSack = weightCheck / qtyCheck;
                        // Check if weight per sack is reasonable (40-60kg range)
                        if (expectedWeightPerSack < 40 || expectedWeightPerSack > 60)
                        {
                            errors.Add($"Data Inconsistency: {qtyCheck} sacks × {expectedWeightPerSack:N1}kg = {weightCheck:N0}kg (unrealistic sack weight)");
                        }
                    }
                }
            }

            if (errors.Count > 0)
            {
                MessageBox.Show("Please fix the following errors:\n\n" + string.Join("\n", errors), "Validation Errors", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            return true;
        }


        private void CloseBtn(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }

        private void TotalWeightChanged(object sender, TextChangedEventArgs e)
        {
            // Convert kg to tons
            if (double.TryParse(totalWeight.Text, out double weightKg))
            {
                double weightTons = weightKg / 1000.0;
                totalWeightTons.Text = weightTons.ToString("F3"); // Show 3 decimal places
            }
            else
            {
                totalWeightTons.Text = "";
            }
            
            // Validate palay sack weight after conversion
            ValidatePalaySackWeight();
        }

        private void TotalWeightTonsChanged(object sender, TextChangedEventArgs e)
        {
            // Convert tons to kg
            if (double.TryParse(totalWeightTons.Text, out double weightTons))
            {
                double weightKg = weightTons * 1000.0;
                totalWeight.Text = weightKg.ToString("F0"); // Show as whole number
            }
            else
            {
                totalWeight.Text = "";
            }
            
            // Validate palay sack weight after conversion
            ValidatePalaySackWeight();
        }
        
        // Real-time palay sack weight validation
        private void ValidatePalaySackWeight()
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(quantity.Text) && !string.IsNullOrWhiteSpace(totalWeight.Text))
                {
                    if (int.TryParse(quantity.Text, out int palayQty) && double.TryParse(totalWeight.Text, out double palayWeight))
                    {
                        if (palayQty > 0)
                        {
                            double palayWeightPerSack = palayWeight / palayQty;
                            
                            // Update validation status with visual feedback
                            if (palayWeightPerSack > 60)
                            {
                                quantity.BorderBrush = System.Windows.Media.Brushes.Orange;
                                totalWeight.BorderBrush = System.Windows.Media.Brushes.Orange;
                                quantity.ToolTip = $"⚠️ Warning: {palayWeightPerSack:N1} kg per sack (very heavy)\nTypical range: 40-60 kg";
                                totalWeight.ToolTip = $"⚠️ Warning: {palayWeightPerSack:N1} kg per sack (very heavy)\nTypical range: 40-60 kg";
                            }
                            else if (palayWeightPerSack < 40)
                            {
                                quantity.BorderBrush = System.Windows.Media.Brushes.Orange;
                                totalWeight.BorderBrush = System.Windows.Media.Brushes.Orange;
                                quantity.ToolTip = $"⚠️ Warning: {palayWeightPerSack:N1} kg per sack (very light)\nTypical range: 40-60 kg";
                                totalWeight.ToolTip = $"⚠️ Warning: {palayWeightPerSack:N1} kg per sack (very light)\nTypical range: 40-60 kg";
                            }
                            else
                            {
                                quantity.BorderBrush = System.Windows.Media.Brushes.Gray;
                                totalWeight.BorderBrush = System.Windows.Media.Brushes.Gray;
                                quantity.ToolTip = $"✅ Good: {palayWeightPerSack:N1} kg per sack (typical range)";
                                totalWeight.ToolTip = $"✅ Good: {palayWeightPerSack:N1} kg per sack (typical range)";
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
        
        // Check if palay has been used in milling and warn about impact
        private bool CheckPalayMillingImpact()
        {
            try
            {
                using (MySqlConnection connection = new MySqlConnection(Data.ConnectionString))
                {
                    connection.Open();
                    
                    // Check if this palay has been used in milling
                    string checkQuery = "SELECT COUNT(*) FROM milling WHERE PalayID = @PalayID";
                    using (MySqlCommand checkCmd = new MySqlCommand(checkQuery, connection))
                    {
                        checkCmd.Parameters.AddWithValue("@PalayID", Id.Text);
                        int millingCount = Convert.ToInt32(checkCmd.ExecuteScalar());
                        
                        if (millingCount > 0)
                        {
                            // Get current and new values for comparison
                            int.TryParse(quantity.Text, out int newQuantity);
                            double.TryParse(totalWeight.Text, out double newWeight);
                            
                            // Get original values from the form (before editing)
                            string originalQuantity = "";
                            string originalWeight = "";
                            
                            // Fetch original values from database
                            string originalQuery = "SELECT Quantity, TotalWeight FROM Palay WHERE ID = @PalayID";
                            using (MySqlCommand originalCmd = new MySqlCommand(originalQuery, connection))
                            {
                                originalCmd.Parameters.AddWithValue("@PalayID", Id.Text);
                                using (var reader = originalCmd.ExecuteReader())
                                {
                                    if (reader.Read())
                                    {
                                        originalQuantity = reader["Quantity"].ToString();
                                        originalWeight = reader["TotalWeight"].ToString();
                                    }
                                }
                            }
                            
                            int.TryParse(originalQuantity, out int origQuantity);
                            double.TryParse(originalWeight, out double origWeight);
                            
                            // Calculate differences
                            int qtyDifference = newQuantity - origQuantity;
                            double weightDifference = newWeight - origWeight;
                            
                            string warningMessage = $"⚠️ INVENTORY IMPACT WARNING ⚠️\n\n" +
                                                  $"This palay has been used in {millingCount} milling operation(s).\n\n" +
                                                  $"Changes you make will affect:\n" +
                                                  $"• Milling recovery calculations\n" +
                                                  $"• Production analytics\n" +
                                                  $"• Inventory tracking\n\n" +
                                                  $"Current Changes:\n" +
                                                  $"• Quantity: {origQuantity} → {newQuantity} sacks ({qtyDifference:+0;-0} sacks)\n" +
                                                  $"• Weight: {origWeight:N0} → {newWeight:N0} kg ({weightDifference:+0.0;-0.0} kg)\n\n" +
                                                  $"Are you sure you want to continue?\n" +
                                                  $"This may require updating related milling records.";
                            
                            var result = MessageBox.Show(warningMessage, "Inventory Impact Warning", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                            return result == MessageBoxResult.Yes;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // If there's an error checking, allow the edit to proceed
                MessageBox.Show($"Warning: Could not verify milling impact. Proceeding with edit.\n\nError: {ex.Message}", 
                              "Verification Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            
            return true; // Allow edit if no milling records found or error occurred
        }
        
        // Check business logic warnings (moisture, pricing, old records)
        private bool CheckBusinessLogicWarnings()
        {
            var warnings = new List<string>();
            
            // MOISTURE CONTENT WARNINGS
            if (!string.IsNullOrWhiteSpace(moistureContent.Text) && double.TryParse(moistureContent.Text, out double moistureLevel))
            {
                if (moistureLevel > 25)
                {
                    warnings.Add($"🌧️ HIGH MOISTURE: {moistureLevel:N1}% - May cause storage issues and spoilage");
                }
                else if (moistureLevel > 18 && moistureLevel <= 25)
                {
                    warnings.Add($"⚠️ ELEVATED MOISTURE: {moistureLevel:N1}% - Monitor storage conditions");
                }
                else if (moistureLevel < 12)
                {
                    warnings.Add($"🌾 LOW MOISTURE: {moistureLevel:N1}% - May affect milling quality");
                }
            }
            
            // PRICE CHANGE WARNINGS
            if (!string.IsNullOrWhiteSpace(price.Text) && decimal.TryParse(price.Text, out decimal newPrice))
            {
                // Get original price for comparison
                decimal originalPrice = 0;
                try
                {
                    using (MySqlConnection connection = new MySqlConnection(Data.ConnectionString))
                    {
                        connection.Open();
                        string priceQuery = "SELECT Price FROM Palay WHERE ID = @ID";
                        using (MySqlCommand priceCmd = new MySqlCommand(priceQuery, connection))
                        {
                            priceCmd.Parameters.AddWithValue("@ID", Id.Text);
                            var result = priceCmd.ExecuteScalar();
                            if (result != null && result != DBNull.Value)
                            {
                                decimal.TryParse(result.ToString(), out originalPrice);
                            }
                        }
                    }
                    
                    if (originalPrice > 0)
                    {
                        decimal priceChange = newPrice - originalPrice;
                        decimal priceChangePercent = (priceChange / originalPrice) * 100;
                        
                        if (Math.Abs(priceChangePercent) > 50)
                        {
                            warnings.Add($"💰 EXTREME PRICE CHANGE: {priceChangePercent:+0.0;-0.0}% (₱{originalPrice:N2} → ₱{newPrice:N2})");
                        }
                        else if (Math.Abs(priceChangePercent) > 25)
                        {
                            warnings.Add($"⚠️ SIGNIFICANT PRICE CHANGE: {priceChangePercent:+0.0;-0.0}% (₱{originalPrice:N2} → ₱{newPrice:N2})");
                        }
                    }
                }
                catch (Exception ex)
                {
                    // If price comparison fails, continue with other validations
                }
            }
            
            // DATE WARNINGS
            if (date.SelectedDate.HasValue)
            {
                if (date.SelectedDate.Value < DateTime.Today.AddYears(-1))
                {
                    warnings.Add($"📅 OLD RECORD: {date.SelectedDate.Value:dd/MM/yyyy} - Editing very old records may affect historical data");
                }
                else if (date.SelectedDate.Value < DateTime.Today.AddMonths(-6))
                {
                    warnings.Add($"📅 HISTORICAL RECORD: {date.SelectedDate.Value:dd/MM/yyyy} - Consider if changes are necessary");
                }
            }
            
            // Show warnings if any exist
            if (warnings.Count > 0)
            {
                string warningMessage = "⚠️ BUSINESS LOGIC WARNINGS ⚠️\n\n" +
                                      "The following issues were detected:\n\n" +
                                      string.Join("\n\n", warnings) +
                                      "\n\nThese are warnings, not errors. You can proceed, but please review:\n\n" +
                                      "• Are the changes necessary?\n" +
                                      "• Do they reflect actual business events?\n" +
                                      "• Will they affect historical analysis?\n\n" +
                                      "Do you want to continue with the edit?";
                
                var result = MessageBox.Show(warningMessage, "Business Logic Warnings", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                return result == MessageBoxResult.Yes;
            }
            
            return true; // No warnings, proceed normally
        }
        
        // Real-time moisture content validation
        private void ValidateMoistureContent()
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(moistureContent.Text) && double.TryParse(moistureContent.Text, out double moistureLevel))
                {
                    if (moistureLevel > 25)
                    {
                        moistureContent.BorderBrush = System.Windows.Media.Brushes.Red;
                        moistureContent.ToolTip = $"🌧️ CRITICAL: {moistureLevel:N1}% - Very high moisture, storage issues likely";
                    }
                    else if (moistureLevel > 18 && moistureLevel <= 25)
                    {
                        moistureContent.BorderBrush = System.Windows.Media.Brushes.Orange;
                        moistureContent.ToolTip = $"⚠️ WARNING: {moistureLevel:N1}% - Elevated moisture, monitor storage";
                    }
                    else if (moistureLevel < 12)
                    {
                        moistureContent.BorderBrush = System.Windows.Media.Brushes.Orange;
                        moistureContent.ToolTip = $"🌾 WARNING: {moistureLevel:N1}% - Low moisture, may affect milling";
                    }
                    else
                    {
                        moistureContent.BorderBrush = System.Windows.Media.Brushes.Gray;
                        moistureContent.ToolTip = $"✅ GOOD: {moistureLevel:N1}% - Optimal moisture level";
                    }
                }
                else
                {
                    moistureContent.BorderBrush = System.Windows.Media.Brushes.Gray;
                    moistureContent.ToolTip = "Enter moisture content percentage";
                }
            }
            catch (Exception ex)
            {
                // Handle any errors silently
            }
        }
        
        // Real-time price reasonability validation
        private void ValidatePriceReasonability()
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(price.Text) && decimal.TryParse(price.Text, out decimal pricePerKg))
                {
                    if (pricePerKg < 10 || pricePerKg > 50)
                    {
                        price.BorderBrush = System.Windows.Media.Brushes.Orange;
                        price.ToolTip = $"⚠️ UNUSUAL PRICE: ₱{pricePerKg:N2} per kg (typical range: ₱15-₱35)";
                    }
                    else
                    {
                        price.BorderBrush = System.Windows.Media.Brushes.Gray;
                        price.ToolTip = $"✅ GOOD: ₱{pricePerKg:N2} per kg (within typical range)";
                    }
                }
                else
                {
                    price.BorderBrush = System.Windows.Media.Brushes.Gray;
                    price.ToolTip = "Enter price per kg";
                }
            }
            catch (Exception ex)
            {
                // Handle any errors silently
            }
        }
    }
}
