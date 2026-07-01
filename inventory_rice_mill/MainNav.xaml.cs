using inventory_rice_mill.Pages;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using inventory_rice_mill.Pages.Input;
using inventory_rice_mill.Pages.Analytics;

namespace inventory_rice_mill
{
    public partial class MainNav : UserControl
    {
        public MainNav()
        {
            InitializeComponent();
            LoadUserProfile();
            // Don't load HomePage in constructor - it will be loaded after user logs in
            // LoadHomePage(); // Removed - causes error if MainWindow not ready
            this.Loaded += MainNav_Loaded;
        }

        private void MainNav_Loaded(object sender, RoutedEventArgs e)
        {
            // Only load HomePage if user is logged in and we're not on a login page
            if (SessionManager.IsUserLoggedIn)
            {
                var mainWindow = Application.Current.MainWindow as MainWindow;
                if (mainWindow != null && mainWindow.mainFrame != null)
                {
                    var currentContent = mainWindow.mainFrame.Content;
                    // Only load HomePage if we're on WelcomePage or a login page
                    if (currentContent == null || 
                        currentContent.GetType().Name == "WelcomePage" ||
                        currentContent.GetType().Name == "UserLogin" ||
                        currentContent.GetType().Name == "AdminPage")
                    {
                        LoadHomePage();
                    }
                }
            }
        }

        public void LoadUserProfile()
        {
            // Prefer first name if available, fallback to username
            string name = SessionManager.CurrentUserFirstName ?? SessionManager.CurrentUserName ?? "John Doe";
            string role = SessionManager.CurrentUserRoleName ?? "User";
            string initials = string.Join("", name.Split(' ', '-', '.')).Substring(0, 2).ToUpper();
            UserName.Text = name;
            UserRole.Text = role;
            UserInitials.Text = initials;

            // Permission-based navigation (updated for granular permissions)
            BtnInventory.Visibility = SessionManager.HasPermission("inventory_view") ? Visibility.Visible : Visibility.Collapsed;
            BtnPriceList.Visibility = 
                (SessionManager.HasPermission("price_view") || SessionManager.HasPermission("price_edit") || SessionManager.HasPermission("price_delete"))
                ? Visibility.Visible : Visibility.Collapsed;
            BtnMilling.Visibility = SessionManager.HasPermission("milling_input") ? Visibility.Visible : Visibility.Collapsed;
            BtnPalayBuying.Visibility = SessionManager.HasPermission("palay_input") ? Visibility.Visible : Visibility.Collapsed;
            BtnRiceBuying.Visibility = SessionManager.HasPermission("rice_input") ? Visibility.Visible : Visibility.Collapsed;
            BtnPOS.Visibility = SessionManager.HasPermission("pos_access") ? Visibility.Visible : Visibility.Collapsed;
            BtnSales.Visibility = SessionManager.HasPermission("sales_view") ? Visibility.Visible : Visibility.Collapsed;
            BtnAnalytics.Visibility = SessionManager.HasPermission("milling_recovery_analytics_view") ? Visibility.Visible : Visibility.Collapsed;
            BtnSalesAnalytics.Visibility = SessionManager.HasPermission("sales_analytics_view") ? Visibility.Visible : Visibility.Collapsed;
        }

        private void LoadHomePage()
        {
            try
            {
                var mainWindow = Application.Current.MainWindow as MainWindow;
                if (mainWindow != null && mainWindow.mainFrame != null)
                {
                    mainWindow.mainFrame.Content = new HomePage();
                    HighlightButton(BtnHome);
                }
            }
            catch (Exception ex)
            {
                // Silently fail - MainWindow might not be ready yet
                System.Diagnostics.Debug.WriteLine($"Error loading HomePage: {ex.Message}");
            }
        }

        private void HighlightButton(Button activeButton)
        {
            // List of all navigation buttons
            var allButtons = new List<Button> 
            { 
                BtnHome, BtnPalayBuying, BtnRiceBuying, BtnInventory, 
                BtnMilling, BtnPriceList, BtnPOS, BtnSales 
            };
            
            if (BtnAnalytics != null) allButtons.Add(BtnAnalytics);
            if (BtnSalesAnalytics != null) allButtons.Add(BtnSalesAnalytics);

            // Reset all buttons to default style (transparent background, normal font weight, default foreground)
            foreach (var button in allButtons)
            {
                button.Background = System.Windows.Media.Brushes.Transparent;
                button.FontWeight = FontWeights.Normal;
                // Clear foreground to use the default style color (TextSecondary)
                button.ClearValue(Button.ForegroundProperty);
            }

            // Highlight the active button with lighter background for better readability
            activeButton.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(232, 245, 232)); // #E8F5E8 - Light green
            activeButton.FontWeight = FontWeights.Bold;
            activeButton.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(20, 90, 50)); // Dark green text for contrast
        }

        private void BtnNavHome(object sender, RoutedEventArgs e)
        {
            ((MainWindow)Application.Current.MainWindow).mainFrame.Content = new HomePage();
            HighlightButton(BtnHome);
        }

        private void BtnNavInput(object sender, RoutedEventArgs e)
        {
            ((MainWindow)Application.Current.MainWindow).mainFrame.Content = new InputNav();
            HighlightButton(BtnPalayBuying);
        }

        private void BtnNavInventory(object sender, RoutedEventArgs e)
        {
            ((MainWindow)Application.Current.MainWindow).mainFrame.Content = new InventoryNav();
            HighlightButton(BtnInventory);
        }

        private void BtnNavVariants(object sender, RoutedEventArgs e)
        {
            ((MainWindow)Application.Current.MainWindow).mainFrame.Content = new Variants();
            HighlightButton(BtnPriceList);
        }

        private void BtnNavPOS(object sender, RoutedEventArgs e)
        {
            ((MainWindow)Application.Current.MainWindow).mainFrame.Content = new PosNav();
            HighlightButton(BtnPOS);
        }

        private void BtnNavSales(object sender, RoutedEventArgs e)
        {
            ((MainWindow)Application.Current.MainWindow).mainFrame.Content = new Sales();
            HighlightButton(BtnSales);
        }

        private void BtnNavMilling(object sender, RoutedEventArgs e)
        {
            ((MainWindow)Application.Current.MainWindow).mainFrame.Content = new MillingPage();
            HighlightButton(BtnMilling);
        }

        private void BtnNavRiceInput(object sender, RoutedEventArgs e)
        {
            ((MainWindow)Application.Current.MainWindow).mainFrame.Content = new InputOwnerRice();
            HighlightButton(BtnRiceBuying);
        }

        private void BtnNavAnalytics(object sender, RoutedEventArgs e)
        {
            ((MainWindow)Application.Current.MainWindow).mainFrame.Content = new MillingRecoveryAnalytics();
            HighlightButton(BtnAnalytics);
        }

        private void BtnNavSalesAnalytics(object sender, RoutedEventArgs e)
        {
            ((MainWindow)Application.Current.MainWindow).mainFrame.Content = new SalesAnalyticsPage();
            HighlightButton(BtnSalesAnalytics);
        }

        private void BtnExit(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }

        private void BtnMinimize(object sender, RoutedEventArgs e)
        {
            Window mainWindow = Application.Current.MainWindow;
            if (mainWindow != null)
            {
                mainWindow.WindowState = WindowState.Minimized;
            }
        }

        private void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("Are you sure you want to logout?", "Confirm Logout", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result != MessageBoxResult.Yes)
                return;
            UserLogger.Log("Logout");
            SessionManager.Logout();
            ((MainWindow)Application.Current.MainWindow).mainFrame.Content = new Millventory.Pages.WelcomePage();
        }
    }
}
