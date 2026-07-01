using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Data.SQLite;
using MySql.Data.MySqlClient;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace inventory_rice_mill.Pages.Input
{
    public partial class InputOwnerRice : Page
    {
        private readonly List<Rice> riceData = new List<Rice>();
        private bool submitAttempted = false;
        private bool isUserTyping = false;

        public InputOwnerRice()
        {
            InitializeComponent();
            if (!SessionManager.HasPermission("rice_input"))
            {
                MessageBox.Show("You do not have permission to access this page.", "Access Denied", MessageBoxButton.OK, MessageBoxImage.Warning);
                NavigationService?.GoBack();
                return;
            }
            LoadRiceData();
            Variant.ItemsSource = riceData;
            Date.SelectedDateChanged += ValidateForm;
            ContactNo.TextChanged += ValidateForm;
            Address.TextChanged += ValidateForm;
            Type.SelectionChanged += ValidateForm;
            GrainLength.SelectionChanged += ValidateForm;
            Variant.SelectionChanged += ValidateForm;
            RiceSackName.TextChanged += ValidateForm;
            Quantity.TextChanged += ValidateForm;
            Quantity.TextChanged += PriceCalculationChanged;
            Weight.SelectionChanged += ValidateForm;
            Weight.SelectionChanged += ValidateRiceSackWeight;
            CustomWeight.TextChanged += ValidateForm;
            CustomWeight.TextChanged += ValidateRiceSackWeight;
            PricePerKg.TextChanged += ValidateForm;
            RegisterTypingEvents();
            ValidateForm();
            Date.SelectedDate = DateTime.Today;
        }

        private void RegisterTypingEvents()
        {
            Date.GotKeyboardFocus += Field_GotKeyboardFocus;
            Date.LostKeyboardFocus += Field_LostKeyboardFocus;
            ContactNo.GotKeyboardFocus += Field_GotKeyboardFocus;
            ContactNo.LostKeyboardFocus += Field_LostKeyboardFocus;
            Address.GotKeyboardFocus += Field_GotKeyboardFocus;
            Address.LostKeyboardFocus += Field_LostKeyboardFocus;
            Type.GotKeyboardFocus += Field_GotKeyboardFocus;
            Type.LostKeyboardFocus += Field_LostKeyboardFocus;
            GrainLength.GotKeyboardFocus += Field_GotKeyboardFocus;
            GrainLength.LostKeyboardFocus += Field_LostKeyboardFocus;
            Variant.GotKeyboardFocus += Field_GotKeyboardFocus;
            Variant.LostKeyboardFocus += Field_LostKeyboardFocus;
            RiceSackName.GotKeyboardFocus += Field_GotKeyboardFocus;
            RiceSackName.LostKeyboardFocus += Field_LostKeyboardFocus;
            Quantity.GotKeyboardFocus += Field_GotKeyboardFocus;
            Quantity.LostKeyboardFocus += Field_LostKeyboardFocus;
            Weight.GotKeyboardFocus += Field_GotKeyboardFocus;
            Weight.LostKeyboardFocus += Field_LostKeyboardFocus;
            CustomWeight.GotKeyboardFocus += Field_GotKeyboardFocus;
            CustomWeight.LostKeyboardFocus += Field_LostKeyboardFocus;
            PricePerKg.GotKeyboardFocus += Field_GotKeyboardFocus;
            PricePerKg.LostKeyboardFocus += Field_LostKeyboardFocus;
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

                    riceData.Clear(); // Assuming riceData is a collection (e.g., ObservableCollection<Rice> or List<Rice>)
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

        private void PriceCalculationChanged(object sender, TextChangedEventArgs e)
        {
            CalculateTotalPrice();
        }

        private void WeightPerSackComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (Weight.SelectedItem is ComboBoxItem selected && selected.Content.ToString() == "Custom...")
            {
                CustomWeight.Visibility = Visibility.Visible;
            }
            else
            {
                CustomWeight.Visibility = Visibility.Collapsed;
            }
            CalculateTotalPrice();
        }

        private void CalculateTotalPrice()
        {
            if (string.IsNullOrWhiteSpace(Quantity.Text) || string.IsNullOrWhiteSpace(PricePerKg.Text))
                return;

            if (int.TryParse(Quantity.Text, out int quantity) && 
                double.TryParse(PricePerKg.Text, out double pricePerKg))
            {
                double weightPerSack = GetWeightPerSack();
                if (weightPerSack > 0)
                {
                    double totalPrice = quantity * weightPerSack * pricePerKg;
                    TotalPrice.Text = totalPrice.ToString("N2");
                }
            }
        }

        private double GetWeightPerSack()
        {
            if (Weight.SelectedItem is ComboBoxItem selected && selected.Content.ToString() == "Custom...")
            {
                double custom = 0;
                double.TryParse(CustomWeight.Text, out custom);
                return custom;
            }
            else if (Weight.SelectedItem is ComboBoxItem selectedItem)
            {
                double val = 0;
                double.TryParse(selectedItem.Content.ToString(), out val);
                return val;
            }
            return 0;
        }

        public class Rice
        {
            public int ID { get; set; }
            public string Name { get; set; }
        }

        private void BtnSubmit(object sender, RoutedEventArgs e)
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
            string riceSackName = RiceSackName.Text.Trim();
            if (!System.Text.RegularExpressions.Regex.IsMatch(riceSackName, @"^[a-zA-Z0-9 ]+$"))
            {
                MessageBox.Show("Rice Sack Name/Brand can only contain letters, numbers, and spaces. No special characters allowed.", "Invalid Input", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // VALIDATION: Check rice sack weight (typical: 25kg or 50kg)
            double weightPerSack = GetWeightPerSack();
            if (weightPerSack > 0)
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

            // VALIDATION: Check for unrealistic price values
            if (double.TryParse(PricePerKg.Text, out double pricePerKg))
            {
                if (pricePerKg < 0 || pricePerKg < 20 || pricePerKg > 100)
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
            using (MySqlConnection connection = new MySqlConnection(Data.ConnectionString))
            {
                try
                {
                    connection.Open();

                    string insertRice = "INSERT INTO rice (Date, Type, GrainLength, Quantity, Weight, Variant, Source, RiceSackName, PricePerKg, TotalPrice) VALUES (@Date, @Type, @GrainLength, @Quantity, @Weight, @Variant, 'Purchased', @RiceSackName, @PricePerKg, @TotalPrice)";

                    using (MySqlCommand command = new MySqlCommand(insertRice, connection))
                    {
                        // Add parameters to prevent SQL injection
                        DateTime? selectedDate = Date.SelectedDate;
                        if (DateTime.TryParse(Date.Text, out DateTime parsedDate))
                            command.Parameters.AddWithValue("@Date", selectedDate.HasValue ? selectedDate.Value.ToString("yyyy-MM-dd") : (object)DBNull.Value);
                        else
                            command.Parameters.AddWithValue("@Date", Date.Text); // fallback, but should always be valid
                        command.Parameters.AddWithValue("@Type", Type.Text);
                        command.Parameters.AddWithValue("@GrainLength", GrainLength.Text);
                        command.Parameters.AddWithValue("@Quantity", int.Parse(Quantity.Text));
                        command.Parameters.AddWithValue("@Weight", GetWeightPerSack());
                        command.Parameters.AddWithValue("@Variant", string.IsNullOrWhiteSpace(Variant.Text) ? Variant.SelectedItem?.ToString() : Variant.Text);
                        command.Parameters.AddWithValue("@RiceSackName", RiceSackName.Text);
                        command.Parameters.AddWithValue("@PricePerKg", double.Parse(PricePerKg.Text));
                        command.Parameters.AddWithValue("@TotalPrice", double.Parse(TotalPrice.Text));

                        // Execute the query
                        command.ExecuteNonQuery();
                        UserLogger.Log("Add Rice", $"Variant: {Variant.Text}, Rice Sack Name: {RiceSackName.Text}, Price per kg: ₱{PricePerKg.Text}, Total Price: ₱{TotalPrice.Text}");
                        // Success message
                        MessageBox.Show("Data successfully inserted into Rice table!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);

                        // Reset form fields
                        Date.SelectedDate = DateTime.Today;
                        Type.Text = "";
                        GrainLength.Text = "";
                        Variant.Text = "";
                        RiceSackName.Text = "";
                        Quantity.Text = "";
                        Weight.SelectedIndex = -1;
                        CustomWeight.Text = "";
                        CustomWeight.Visibility = Visibility.Collapsed;
                        PricePerKg.Text = "";
                        TotalPrice.Text = "";
                        Address.Text = "";
                        ContactNo.Text = "";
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
            submitAttempted = false;
            ValidateForm();
        }

        private void ValidateForm(object sender = null, EventArgs e = null)
        {
            var missing = GetMissingFields();
            bool isValid = missing.Count == 0;
            UpdateSubmitButtonState(isValid, "Submit rice record.");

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
                SubmitButton.ToolTip = "Submit rice record.";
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
            if (string.IsNullOrWhiteSpace(ContactNo.Text)) missing.Add("Contact No.");
            if (string.IsNullOrWhiteSpace(Address.Text)) missing.Add("Address");
            if (Type.SelectedItem == null) missing.Add("Type");
            if (GrainLength.SelectedItem == null) missing.Add("Grain Length");
            if (Variant.SelectedItem == null && string.IsNullOrWhiteSpace(Variant.Text)) missing.Add("Variant");
            if (string.IsNullOrWhiteSpace(RiceSackName.Text)) missing.Add("Rice Sack Name/Brand");
            if (!int.TryParse(Quantity.Text, out int q) || q <= 0) missing.Add("Quantity (sacks)");
            if (Weight.SelectedItem == null) missing.Add("Weight per sack (kg)");
            if (Weight.SelectedItem is ComboBoxItem selected && selected.Content.ToString() == "Custom..." && string.IsNullOrWhiteSpace(CustomWeight.Text)) missing.Add("Custom weight per sack");
            if (!double.TryParse(PricePerKg.Text, out double p) || p <= 0) missing.Add("Price per kg");
            return missing;
        }

        private void ValidateRiceSackWeight(object sender, EventArgs e)
        {
            try
            {
                double weightPerSack = GetWeightPerSack();
                if (weightPerSack > 0)
                {
                    // Update validation status with visual feedback
                    if (weightPerSack != 25 && weightPerSack != 50 && (weightPerSack < 20 || weightPerSack > 60))
                    {
                        if (Weight.SelectedItem is ComboBoxItem selected && selected.Content.ToString() == "Custom...")
                        {
                            CustomWeight.BorderBrush = System.Windows.Media.Brushes.Orange;
                            CustomWeight.ToolTip = $"⚠️ Warning: {weightPerSack:N1} kg per sack (unusual)\nTypical: 25 kg or 50 kg";
                        }
                        else
                        {
                            Weight.BorderBrush = System.Windows.Media.Brushes.Orange;
                            Weight.ToolTip = $"⚠️ Warning: {weightPerSack:N1} kg per sack (unusual)\nTypical: 25 kg or 50 kg";
                        }
                    }
                    else
                    {
                        if (Weight.SelectedItem is ComboBoxItem selected && selected.Content.ToString() == "Custom...")
                        {
                            CustomWeight.BorderBrush = System.Windows.Media.Brushes.Green;
                            CustomWeight.ToolTip = $"✓ {weightPerSack:N1} kg per sack (typical)";
                        }
                        else
                        {
                            Weight.BorderBrush = System.Windows.Media.Brushes.Green;
                            Weight.ToolTip = $"✓ {weightPerSack:N1} kg per sack (typical)";
                        }
                    }
                }
                else
                {
                    // Reset borders if weight is not selected
                    Weight.BorderBrush = System.Windows.Media.Brushes.Gray;
                    CustomWeight.BorderBrush = System.Windows.Media.Brushes.Gray;
                    Weight.ToolTip = null;
                    CustomWeight.ToolTip = null;
                }
            }
            catch
            {
                // Ignore errors during validation
            }
        }
    }
}
