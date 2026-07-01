using System;
using MySql.Data.MySqlClient;

namespace inventory_rice_mill
{
    public static class UserLogger
    {
        public static void Log(string action, string details = null)
        {
            string userName = SessionManager.CurrentUserName ?? "(none)";
            string connectionString = Data.ConnectionString;
            string query = "INSERT INTO user_logs (UserName, Action, Details) VALUES (@UserName, @Action, @Details)";

            try
            {
                using (MySqlConnection connection = new MySqlConnection(connectionString))
                {
                    connection.Open();
                    using (MySqlCommand command = new MySqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@UserName", userName);
                        command.Parameters.AddWithValue("@Action", action);
                        command.Parameters.AddWithValue("@Details", details ?? string.Empty);
                        command.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                // Optionally handle logging errors (e.g., write to a file)
            }
        }
    }
} 