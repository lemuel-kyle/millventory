using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using MySql.Data.MySqlClient;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace inventory_rice_mill.Pages.Input
{
    public partial class InputOwnerPalay : Page
    {
        private readonly List<Rice> riceData = new List<Rice>();
        private bool submitAttempted = false;
        private bool isUserTyping = false;

        public InputOwnerPalay()
        {
            InitializeComponent();
            if (!SessionManager.HasPermission("palay_input"))
            {
                MessageBox.Show("You do not have permission to access this page.", "Access Denied", MessageBoxButton.OK, MessageBoxImage.Warning);
                NavigationService?.GoBack();
                return;
            }
            LoadRiceData();
            Variant.ItemsSource = riceData;
            Name.TextChanged += ValidateForm;
            ContactNo.TextChanged += ValidateForm;
            Address.TextChanged += ValidateForm;
            Variant.SelectionChanged += ValidateForm;
            Type.SelectionChanged += ValidateForm;
            MoistureContent.TextChanged += ValidateForm;
            Quantity.TextChanged += ValidateForm;
            Quantity.TextChanged += ValidatePalaySackWeight;
            TotalWeight.TextChanged += ValidateForm;
            TotalWeight.TextChanged += ValidatePalaySackWeight;
            TotalWeightTons.TextChanged += ValidateForm;
            TotalWeightTons.TextChanged += ValidatePalaySackWeight;
            Price.TextChanged += ValidateForm;
            MoistureContent.TextChanged += ValidateForm;
            RegisterTypingEvents();
            ValidateForm(); // Initial validation
            Date.SelectedDate = DateTime.Today;
            // Set default date to today
        }

        private void RegisterTypingEvents()
        {
            Date.GotKeyboardFocus += Field_GotKeyboardFocus;
            Date.LostKeyboardFocus += Field_LostKeyboardFocus;
            Name.GotKeyboardFocus += Field_GotKeyboardFocus;
            Name.LostKeyboardFocus += Field_LostKeyboardFocus;
            ContactNo.GotKeyboardFocus += Field_GotKeyboardFocus;
            ContactNo.LostKeyboardFocus += Field_LostKeyboardFocus;
            Address.GotKeyboardFocus += Field_GotKeyboardFocus;
            Address.LostKeyboardFocus += Field_LostKeyboardFocus;
            Variant.GotKeyboardFocus += Field_GotKeyboardFocus;
            Variant.LostKeyboardFocus += Field_LostKeyboardFocus;
            Type.GotKeyboardFocus += Field_GotKeyboardFocus;
            Type.LostKeyboardFocus += Field_LostKeyboardFocus;
            MoistureContent.GotKeyboardFocus += Field_GotKeyboardFocus;
            MoistureContent.LostKeyboardFocus += Field_LostKeyboardFocus;
            Quantity.GotKeyboardFocus += Field_GotKeyboardFocus;
            Quantity.LostKeyboardFocus += Field_LostKeyboardFocus;
            TotalWeight.GotKeyboardFocus += Field_GotKeyboardFocus;
            TotalWeight.LostKeyboardFocus += Field_LostKeyboardFocus;
            TotalWeightTons.GotKeyboardFocus += Field_GotKeyboardFocus;
            TotalWeightTons.LostKeyboardFocus += Field_LostKeyboardFocus;
            Price.GotKeyboardFocus += Field_GotKeyboardFocus;
            Price.LostKeyboardFocus += Field_LostKeyboardFocus;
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

                    riceData.Clear(); 
                    var seen = new HashSet<string>();
                    while (reader.Read())
                    {
                        var name = reader.GetString("Name");
                        if (!seen.Contains(name))
                        {
                            riceData.Add(new Rice
                            {
                                ID = reader.GetInt32("ID"),
                                Name = name
                            });
                            seen.Add(name);
                        }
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
            // Disable filtering and auto-selection to allow free text entry
            // No logic here, or simply return
            return;
        }

        public class Rice
        {
            public int ID { get; set; } 
            public string Name { get; set; }
        }

        private void Button_Submit(object sender, RoutedEventArgs e)
        {
            submitAttempted = true;
            ValidateForm();
            var missing = GetMissingFields();
            if (missing.Count > 0)
            {
                string msg = "Please fill out: " + string.Join(", ", missing);
                MessageBox.Show(msg, "Missing or Invalid Fields", MessageBoxButton.OK, MessageBoxImage.Warning);
                SubmitErrorText.Text = msg;
                SubmitErrorText.Visibility = Visibility.Visible;
                return;
            }

            // VALIDATION: Check palay sack weight (40-60kg typical range)
            if (int.TryParse(Quantity.Text, out int qty) && double.TryParse(TotalWeight.Text, out double totalWeight))
            {
                if (qty > 0)
                {
                    double weightPerSack = totalWeight / qty;
                    if (weightPerSack < 40 || weightPerSack > 65)
                    {
                        var result = MessageBox.Show(
                            $"⚠️ UNREALISTIC PALAY SACK WEIGHT ⚠️\n\n" +
                            $"Your palay data shows:\n" +
                            $"• Palay Sacks: {qty} sacks\n" +
                            $"• Total Weight: {totalWeight:N0} kg\n" +
                            $"• Weight per Sack: {weightPerSack:N1} kg\n\n" +
                            $"Typical palay sack weights are 40-65 kg.\n\n" +
                            $"Are you sure this is correct?",
                            "Unrealistic Palay Sack Weight", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                        if (result == MessageBoxResult.No)
                            return;
                    }
                }
            }

            // VALIDATION: Check for unrealistic price values
            if (decimal.TryParse(Price.Text, out decimal pricePerKg))
            {
                if (pricePerKg < 0 || pricePerKg < 5 || pricePerKg > 40)
                {
                    var result = MessageBox.Show(
                        $"⚠️ UNREALISTIC PRICE VALUE ⚠️\n\n" +
                        $"Price per kg: ₱{pricePerKg:N2}\n\n" +
                        $"This price seems unrealistic. Please verify the value.\n\n" +
                        $"Are you sure this is correct?",
                        "Unrealistic Price Value", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                    if (result == MessageBoxResult.No)
                        return;
                }
            }

            // VALIDATION: Check moisture content (typical range: 9-18%)
            if (double.TryParse(MoistureContent.Text, out double moisture))
            {
                if (moisture > 25)
                {
                    var result = MessageBox.Show(
                        $"⚠️ VERY HIGH MOISTURE CONTENT ⚠️\n\n" +
                        $"Moisture Content: {moisture:N1}%\n\n" +
                        $"Moisture above 25% affects storage stability.\n" +
                        $"Typical range: 9-18%.\n\n" +
                        $"Are you sure this is correct?",
                        "High Moisture Content", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                    if (result == MessageBoxResult.No)
                        return;
                }
            }

            using (MySqlConnection connection = new MySqlConnection(Data.ConnectionString))
            {
                try
                {
                    connection.Open();
                    string query = @"
                INSERT INTO Palay (Date, Name, ContactNo, Address, Type, Variant, MoistureContent, Quantity, TotalWeight, Price, TotalPrice)
                VALUES (@Date, @Name, @ContactNo, @Address, @Type, @Variant, @MoistureContent, @Quantity, @TotalWeight, @Price, @TotalPrice);";

                    using (MySqlCommand command = new MySqlCommand(query, connection))
                    {
                        DateTime? selectedDate = Date.SelectedDate;
                        command.Parameters.AddWithValue("@Date", selectedDate.HasValue ? selectedDate.Value.ToString("dd/MM/yyyy") : (object)DBNull.Value);
                        command.Parameters.AddWithValue("@Name", Name.Text);
                        command.Parameters.AddWithValue("@ContactNo", ContactNo.Text);
                        command.Parameters.AddWithValue("@Address", Address.Text);
                        command.Parameters.AddWithValue("@Type", Type.Text);
                        command.Parameters.AddWithValue("@Variant", string.IsNullOrWhiteSpace(Variant.Text) ? Variant.SelectedItem?.ToString() : Variant.Text);
                        command.Parameters.AddWithValue("@MoistureContent", MoistureContent.Text);
                        command.Parameters.AddWithValue("@Quantity", int.Parse(Quantity.Text));
                        command.Parameters.AddWithValue("@TotalWeight", int.Parse(TotalWeight.Text));
                        command.Parameters.AddWithValue("@Price", decimal.Parse(Price.Text)); // Use double for price
                        command.Parameters.AddWithValue("@TotalPrice", decimal.Parse(TotalPrice.Text));

                        command.ExecuteNonQuery();
                        UserLogger.Log("Add Palay", $"Name: {Name.Text}, Variant: {Variant.Text}");
                        MessageBox.Show("Data successfully inserted into Palay table!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);

                        Date.SelectedDate = null;
                        Name.Text = "";
                        ContactNo.Text = "";
                        Address.Text = "";
                        Variant.Text = "";
                        MoistureContent.Text = "";
                        Quantity.Text = "";
                        TotalWeight.Text = "";
                        TotalWeightTons.Text = "";
                        Price.Text = "";
                    }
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
            // Recommendation: ALTER TABLE palay MODIFY Price DECIMAL(10,2);
            submitAttempted = false;
            ValidateForm();
        }

        private void TotalWeightOrPriceChanged(object sender, TextChangedEventArgs e)
        {
            // Prevent infinite loop by checking if this is from kg field
            if (sender == TotalWeight)
            {
                // Convert kg to tons
                if (double.TryParse(TotalWeight.Text, out double weightKg))
                {
                    double weightTons = weightKg / 1000.0;
                    TotalWeightTons.Text = weightTons.ToString("F3"); // Show 3 decimal places
                }
                else
                {
                    TotalWeightTons.Text = "";
                }
            }

            // Calculate total price
            if (double.TryParse(TotalWeight.Text, out double weight) && double.TryParse(Price.Text, out double pricePerKg))
            {
                double totalPrice = weight * pricePerKg;
                TotalPrice.Text = totalPrice.ToString("N2");
            }
            else
            {
                TotalPrice.Text = "";
            }
        }

        private void TotalWeightTonsChanged(object sender, TextChangedEventArgs e)
        {
            // Convert tons to kg
            if (double.TryParse(TotalWeightTons.Text, out double weightTons))
            {
                double weightKg = weightTons * 1000.0;
                TotalWeight.Text = weightKg.ToString("F0"); // Show as whole number
            }
            else
            {
                TotalWeight.Text = "";
            }

            // Calculate total price
            if (double.TryParse(TotalWeight.Text, out double weight) && double.TryParse(Price.Text, out double pricePerKg))
            {
                double totalPrice = weight * pricePerKg;
                TotalPrice.Text = totalPrice.ToString("N2");
            }
            else
            {
                TotalPrice.Text = "";
            }
        }

        private void ValidateForm(object sender = null, EventArgs e = null)
        {
            var missing = GetMissingFields();
            bool isValid = missing.Count == 0;
            UpdateSubmitButtonState(isValid, "Submit Palay record.");

            if (missing.Count > 0)
            {
                string msg = "Please fill out: " + string.Join(", ", missing);
                SubmitButton.ToolTip = msg;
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
                SubmitButton.ToolTip = "Submit Palay record.";
                SubmitErrorText.Text = string.Empty;
                SubmitErrorText.Visibility = Visibility.Collapsed;
            }
        }

        private void UpdateSubmitButtonState(bool isValid, string validTooltip)
        {
            SubmitButton.IsEnabled = isValid;
            SubmitButton.Background = isValid
                ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2E7D32"))
                : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#BDBDBD"));
            SubmitButton.Foreground = Brushes.White;
            SubmitButton.ToolTip = isValid ? validTooltip : SubmitButton.ToolTip;
        }

        private List<string> GetMissingFields()
        {
            var missing = new List<string>();
            if (Date.SelectedDate == null) missing.Add("Date");
            if (string.IsNullOrWhiteSpace(Name.Text)) missing.Add("Name");
            if (string.IsNullOrWhiteSpace(ContactNo.Text)) missing.Add("Contact No.");
            if (string.IsNullOrWhiteSpace(Address.Text)) missing.Add("Address");
            if (Variant.SelectedItem == null && string.IsNullOrWhiteSpace(Variant.Text)) missing.Add("Variant");
            if (Type.SelectedItem == null) missing.Add("Type");
            if (string.IsNullOrWhiteSpace(MoistureContent.Text)) missing.Add("Moisture Content");
            if (!int.TryParse(Quantity.Text, out int q) || q <= 0) missing.Add("Quantity (sacks)");
            
            // Check if at least one weight field is filled
            bool hasKgWeight = double.TryParse(TotalWeight.Text, out double kgWeight) && kgWeight > 0;
            bool hasTonsWeight = double.TryParse(TotalWeightTons.Text, out double tonsWeight) && tonsWeight > 0;
            if (!hasKgWeight && !hasTonsWeight) missing.Add("Total Weight (kg or metric tons)");
            
            if (!double.TryParse(Price.Text, out double p) || p <= 0) missing.Add("Price per kg");
            return missing;
        }

        private void ValidatePalaySackWeight(object sender, TextChangedEventArgs e)
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(Quantity.Text) && !string.IsNullOrWhiteSpace(TotalWeight.Text))
                {
                    if (int.TryParse(Quantity.Text, out int palayQty) && double.TryParse(TotalWeight.Text, out double palayWeight))
                    {
                        if (palayQty > 0)
                        {
                            double palayWeightPerSack = palayWeight / palayQty;
                            
                            // Update validation status with visual feedback
                            if (palayWeightPerSack > 65)
                            {
                                Quantity.BorderBrush = System.Windows.Media.Brushes.Orange;
                                TotalWeight.BorderBrush = System.Windows.Media.Brushes.Orange;
                                Quantity.ToolTip = $"⚠️ Warning: {palayWeightPerSack:N1} kg per sack (very heavy)\nTypical range: 40-65 kg";
                                TotalWeight.ToolTip = $"⚠️ Warning: {palayWeightPerSack:N1} kg per sack (very heavy)\nTypical range: 40-65 kg";
                            }
                            else if (palayWeightPerSack < 40)
                            {
                                Quantity.BorderBrush = System.Windows.Media.Brushes.Orange;
                                TotalWeight.BorderBrush = System.Windows.Media.Brushes.Orange;
                                Quantity.ToolTip = $"⚠️ Warning: {palayWeightPerSack:N1} kg per sack (very light)\nTypical range: 40-65 kg";
                                TotalWeight.ToolTip = $"⚠️ Warning: {palayWeightPerSack:N1} kg per sack (very light)\nTypical range: 40-65 kg";
                            }
                            else
                            {
                                Quantity.BorderBrush = System.Windows.Media.Brushes.Green;
                                TotalWeight.BorderBrush = System.Windows.Media.Brushes.Green;
                                Quantity.ToolTip = $"✓ {palayWeightPerSack:N1} kg per sack (within typical range: 40-65 kg)";
                                TotalWeight.ToolTip = $"✓ {palayWeightPerSack:N1} kg per sack (within typical range: 40-65 kg)";
                            }
                        }
                    }
                }
                else
                {
                    // Reset borders if fields are empty
                    Quantity.BorderBrush = System.Windows.Media.Brushes.Gray;
                    TotalWeight.BorderBrush = System.Windows.Media.Brushes.Gray;
                    Quantity.ToolTip = null;
                    TotalWeight.ToolTip = null;
                }
            }
            catch
            {
                // Ignore errors during validation
            }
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

        private void MoistureContent_TextChanged(object sender, TextChangedEventArgs e)
        {

        }

        private void TotalPrice_TextChanged(object sender, TextChangedEventArgs e)
        {

        }
    }
}
