using System;
using System.Windows;
using System.Windows.Controls;
using MySql.Data.MySqlClient;

namespace inventory_rice_mill.Pages.Inventory.RiceComponents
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
                    string query = "SELECT * FROM Rice WHERE ID = @ID";
                    MySqlCommand command = new MySqlCommand(query, connection);
                    command.Parameters.AddWithValue("@ID", id);

                    MySqlDataReader reader = command.ExecuteReader();

                    if (reader.Read())
                    {
                        riceEntry = new RiceEntry
                        {
                            Date = reader["Date"].ToString(),
                            Type = reader["Type"].ToString(),
                            Variant = reader["Variant"].ToString(),
                            Quantity = reader["Quantity"].ToString(),
                            TotalWeight = reader["Weight"].ToString()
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
                type.Text = riceEntry.Type;
                variants.Text = riceEntry.Variant;
                quantity.Text = riceEntry.Quantity;
                totalWeight.Text = riceEntry.TotalWeight;
            }
            else
            {
                MessageBox.Show($"No data found for ID: {id}");
            }
        }



        public class RiceEntry
        {
            public string Date { get; set; }
            public string Type { get; set; }
            public string Variant { get; set; }
            public string Quantity { get; set; }
            public string TotalWeight { get; set; }
            public string Price { get; set; }
        }

        private void CloseBtn(object sender, RoutedEventArgs e)
        {
            if (NavigationService.CanGoBack)
            {
                NavigationService.Navigate(new RiceOwner());
            }
            else
            {
                MessageBox.Show("No previous page in the stack.");
            }
        }
    }
}
