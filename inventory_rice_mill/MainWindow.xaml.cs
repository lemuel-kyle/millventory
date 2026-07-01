using System;
using MySql.Data.MySqlClient;
using System.Windows;
using System.Windows.Threading;
using Millventory.Pages;
using System.Threading.Tasks;
using inventory_rice_mill;
using Millventory.Pages.LoginPage;
using Millventory.Pages.Admin;

namespace inventory_rice_mill
{
    public partial class MainWindow : Window
    {
        public static bool ForceClose = false;
        private bool isOnWelcomePage = true; // Track if WelcomePage is active
        public MainWindow()
        {
            InitializeComponent();
            mainFrame.Content = new Millventory.Pages.WelcomePage();
            isOnWelcomePage = true;
            TestMySqlConnection();
            this.Closing += MainWindow_Closing;
            mainFrame.Navigated += MainFrame_Navigated;
        }

        private void MainFrame_Navigated(object sender, System.Windows.Navigation.NavigationEventArgs e)
        {
            var page = e.Content;
            var pageTypeName = page?.GetType().Name;
            if (pageTypeName == "WelcomePage" ||
                pageTypeName == "UserLogin" ||
                pageTypeName == "AdminPage" ||
                pageTypeName == "AdminMain" ||
                pageTypeName == "UserRoleManagementPage")
            {
                SidebarContainer.Visibility = Visibility.Collapsed;
                SidebarColumn.Width = new GridLength(0);
                HeaderTitleText.Text = "";
            }
            else
            {
                SidebarContainer.Visibility = Visibility.Visible;
                SidebarColumn.Width = new GridLength(280);
                // Set header title based on page type
                if (page is inventory_rice_mill.Pages.InputNav)
                    HeaderTitleText.Text = "Palay Buying";
                else if (page is inventory_rice_mill.Pages.Input.InputOwnerRice)
                    HeaderTitleText.Text = "Rice Buying";
                else if (page is inventory_rice_mill.Pages.Inventory.PalayOwner)
                    HeaderTitleText.Text = "Inventory - Palay";
                else if (page is inventory_rice_mill.Pages.Inventory.RiceOwner)
                    HeaderTitleText.Text = "Inventory - Rice";
                else if (page is inventory_rice_mill.Pages.InventoryNav)
                    HeaderTitleText.Text = "Inventory";
                else if (page is inventory_rice_mill.Pages.Variants)
                    HeaderTitleText.Text = "Price List";
                else if (page is inventory_rice_mill.Pages.MillingPage)
                    HeaderTitleText.Text = "Milling";
                else if (page is inventory_rice_mill.Pages.PosNav)
                    HeaderTitleText.Text = "Point of Sale";
                else if (page is inventory_rice_mill.Pages.Sales)
                    HeaderTitleText.Text = "Sales Reports";
                else if (page is inventory_rice_mill.Pages.Analytics.MillingRecoveryAnalytics)
                    HeaderTitleText.Text = "Milling Recovery Analytics";
                else if (page is inventory_rice_mill.Pages.Analytics.SalesAnalyticsPage)
                    HeaderTitleText.Text = "Sales Analytics";
                else
                    HeaderTitleText.Text = "Dashboard";
            }
        }

        private void MainWindow_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (ForceClose)
            {
                ForceClose = false; // reset for next time
                return; // allow immediate close
            }
            var currentPage = mainFrame.Content;
            // Allow immediate close if on WelcomePage, UserLogin, or AdminPage
            if (currentPage is Millventory.Pages.WelcomePage ||
                currentPage is Millventory.Pages.LoginPage.UserLogin ||
                currentPage is Millventory.Pages.LoginPage.AdminPage)
            {
                return;
            }
            // Allow immediate close if not logged in
            if (!SessionManager.IsUserLoggedIn)
            {
                return;
            }
            // Show confirmation dialog if not on a login page and user is logged in
            var result = MessageBox.Show("Do you want to log out?", "Logout Confirmation", MessageBoxButton.YesNo, MessageBoxImage.Question);
            // Always cancel the close event
            e.Cancel = true;
            if (result == MessageBoxResult.Yes)
            {
                UserLogger.Log("Logout (Closed Window)");
                SessionManager.Logout();
                mainFrame.Content = new Millventory.Pages.WelcomePage();
                isOnWelcomePage = true;
            }
            // If No, do nothing (stay on current page)
        }

        private void TestMySqlConnection()
        {
            try
            {
                using (MySqlConnection connection = new MySqlConnection(Data.ConnectionString))
                {
                    // Open the connection
                    connection.Open();
                    //MessageBox.Show("Connection to MySQL database successful!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);

                    // Example query
                    string query = "SELECT * FROM item";

                    using (MySqlCommand command = new MySqlCommand(query, connection))
                    {
                        using (MySqlDataReader reader = command.ExecuteReader())
                        {
                            string results = string.Empty;

                            while (reader.Read())
                            {
                                results += $"ID: {reader["id"]}, Name: {reader["name"]}\n";
                            }
                        }
                    }
                }
            }
            catch (MySqlException ex)
            {
                MessageBox.Show($"Error connecting to the database: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                this.Close();
            }
        }

        // Add event handler for Logout button
        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            if (!SessionManager.IsUserLoggedIn)
            {
                MessageBox.Show("No user logged in.", "Logout", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            var result = MessageBox.Show("Do you want to log out?", "Logout Confirmation", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                UserLogger.Log("Logout");
                SessionManager.Logout();
                mainFrame.Content = new Millventory.Pages.WelcomePage();
                isOnWelcomePage = true;
            }
            // If No, do nothing
        }

        // Add event handler for Close button
        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            if (!SessionManager.IsUserLoggedIn)
            {
                this.Close();
            }
            else
            {
                MessageBox.Show("You need to logout first before closing.", "Close", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        // Add event handler for Minimize button
        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        {
            this.WindowState = WindowState.Minimized;
        }

        // Navigation button event handlers for merged header/nav bar
        // (REMOVED: NavHome_Click, NavPalayBuying_Click, NavRiceBuying_Click, NavInventory_Click, NavMilling_Click, NavPriceList_Click, NavPOS_Click, NavSales_Click)

        public static async Task ShowSplashThenMainAsync()
        {
            var splash = new SplashScreenWindow();
            splash.Show();
            await Task.Delay(3000);
            splash.Close();
            var main = new MainWindow();
            main.Show();
        }
    }
}
