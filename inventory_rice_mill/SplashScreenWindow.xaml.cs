using System.Windows;
using System.Windows.Media.Animation;

namespace inventory_rice_mill
{
    public partial class SplashScreenWindow : Window
    {
        public SplashScreenWindow()
        {
            InitializeComponent();
            this.Loaded += SplashScreenWindow_Loaded;
        }

        private void SplashScreenWindow_Loaded(object sender, RoutedEventArgs e)
        {
            // Start the loading animation
            var animation = (Storyboard)this.Resources["LoadingAnimation"];
            animation.Begin();
        }
    }
} 