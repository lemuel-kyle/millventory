using System;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using MySql.Data.MySqlClient;

namespace inventory_rice_mill.Pages.Inventory.RiceComponents
{
    public partial class ViewDetailsModal : Window
    {
        private ObservableCollection<RiceOwner.RiceEntry> details = new ObservableCollection<RiceOwner.RiceEntry>();
        public ViewDetailsModal(RiceOwner.RiceEntry group, bool showDateMode)
        {
            InitializeComponent();
            DetailsDataGrid.ItemsSource = details;
            LoadDetails(group, showDateMode);
        }
        private void LoadDetails(RiceOwner.RiceEntry group, bool showDateMode)
        {
            using (var conn = new MySqlConnection(Data.ConnectionString))
            {
                conn.Open();
                string query = "SELECT Date, Variant, Type, RiceSackName, GrainLength, Weight, Quantity, LooseRiceKg FROM rice WHERE Variant = @Variant AND Type = @Type AND RiceSackName = @RiceSackName AND GrainLength = @GrainLength AND Weight = @Weight";
                if (showDateMode && !string.IsNullOrEmpty(group.Date))
                    query += " AND Date = @Date";
                using (var cmd = new MySqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Variant", group.Variant.Replace(" (Bulk)", ""));
                    cmd.Parameters.AddWithValue("@Type", group.Type);
                    cmd.Parameters.AddWithValue("@RiceSackName", group.RiceSackName);
                    cmd.Parameters.AddWithValue("@GrainLength", group.GrainLength);
                    cmd.Parameters.AddWithValue("@Weight", group.Weight);
                    if (showDateMode && !string.IsNullOrEmpty(group.Date))
                        cmd.Parameters.AddWithValue("@Date", group.Date);
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            details.Add(new RiceOwner.RiceEntry
                            {
                                Date = reader["Date"].ToString(),
                                Variant = reader["Variant"].ToString(),
                                Type = reader["Type"].ToString(),
                                RiceSackName = reader["RiceSackName"].ToString(),
                                GrainLength = reader["GrainLength"].ToString(),
                                Weight = reader["Weight"] != DBNull.Value ? Convert.ToDouble(reader["Weight"]) : 0,
                                Quantity = reader["Quantity"] != DBNull.Value ? Convert.ToInt32(reader["Quantity"]) : 0,
                                LooseRiceKg = reader["LooseRiceKg"] != DBNull.Value ? Convert.ToDouble(reader["LooseRiceKg"]) : 0
                            });
                        }
                    }
                }
            }
        }
        private void CloseBtn_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
} 