using MySql.Data.MySqlClient;
using System;
using System.Windows;
using System.Windows.Controls;


namespace inventory_rice_mill.Pages.Inventory.PalayComponents
{
    public partial class ViewModal : Page
    {
        public ViewModal(int id)
        {
            InitializeComponent();
            LoadContent(id);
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
                            Date = reader["Date"].ToString(),
                            Name = reader["Name"].ToString(),
                            ContactNo = reader["ContactNo"].ToString(),
                            Address = reader["Address"].ToString(),
                            Type = reader["Type"].ToString(),
                            Variant = reader["Variant"].ToString(),
                            MoistureContent = reader["MoistureContent"].ToString(),
                            Quantity = reader["Quantity"].ToString(),
                            TotalWeight = reader["TotalWeight"].ToString(),
                            Price = reader["Price"].ToString()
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
            if (riceEntry != null)
            {
                date.Text = riceEntry.Date;
                name.Text = riceEntry.Name;
                contactNo.Text = riceEntry.ContactNo;
                address.Text = riceEntry.Address;
                type.Text = riceEntry.Type;
                variety.Text = riceEntry.Variant;
                moistureContent.Text = riceEntry.MoistureContent;
                quantity.Text = riceEntry.Quantity;
                totalWeight.Text = riceEntry.TotalWeight;
                price.Text = riceEntry.Price;
            }
        }

        public class RiceEntry
        {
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
        }

        private void CloseBtn(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new PalayOwner());
            
        }
    }
}
