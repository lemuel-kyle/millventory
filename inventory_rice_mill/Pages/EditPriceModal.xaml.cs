using System;
using System.Windows;
using MySql.Data.MySqlClient;

namespace inventory_rice_mill.Pages
{
    public partial class EditPriceModal : Window
    {
        private int _id;
        private double _sackSize;
        private bool _isBulk;
        public decimal NewPrice { get; private set; }  // Property to expose the new price
        public decimal OldPrice { get; private set; }  // Property to expose the old price
        
        public EditPriceModal(int id, string brand, double sackSize, decimal price, string milledDate)
        {
            InitializeComponent();
            _id = id;
            _sackSize = sackSize;
            BrandNameBox.Text = brand;
            SackSizeBox.Text = sackSize > 0 ? sackSize.ToString("N2") : "Bulk";
            PriceBox.Text = price.ToString("N2");
            _isBulk = sackSize == 0;
            OldPrice = price;  // Store the old price
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                using (var connection = new MySqlConnection(Data.ConnectionString))
                {
                    connection.Open();
                    string query;
                    if (_isBulk)
                    {
                        // For bulk rice, use Name and SackSize = 0 (ID is from rice table, not variants)
                        query = "UPDATE Variants SET PricePerKilo = @Price WHERE Name = @Name AND (SackSize IS NULL OR SackSize = 0)";
                    }
                    else
                    {
                        query = "UPDATE Variants SET PricePerSack = @Price WHERE Name = @Name AND SackSize = @SackSize";
                    }
                    using (var cmd = new MySqlCommand(query, connection))
                    {
                        // Always use Name for both bulk and sack
                        cmd.Parameters.AddWithValue("@Name", BrandNameBox.Text);
                        if (!_isBulk)
                        {
                            if (double.TryParse(SackSizeBox.Text, out double sackSize))
                                cmd.Parameters.AddWithValue("@SackSize", sackSize);
                            else
                                throw new Exception("Invalid sack size value.");
                        }
                        if (decimal.TryParse(PriceBox.Text, out decimal price))
                        {
                            cmd.Parameters.AddWithValue("@Price", price);
                            NewPrice = price;  // Store the new price
                        }
                        else
                            throw new Exception("Invalid price value.");
                        cmd.ExecuteNonQuery();
                    }
                    MessageBox.Show("Price updated successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                this.DialogResult = true;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error updating price: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }
    }
} 