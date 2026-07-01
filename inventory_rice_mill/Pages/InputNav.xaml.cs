using inventory_rice_mill.Pages.Input;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace inventory_rice_mill.Pages
{
    /// <summary>
    /// Interaction logic for InputNav.xaml
    /// </summary>
    public partial class InputNav : Page
    {
        public InputNav()
        {
            InitializeComponent();
            LoadPage();
        }

        public void LoadPage()
        {
            InputFrame.NavigationService.Navigate(new InputOwnerPalay());
        }

        private void BtnNavOwnerRice(object sender, RoutedEventArgs e)
        {
            InputFrame.Content = new InputOwnerRice();
        }

        private void BtnNavOwnerPalay(object sender, RoutedEventArgs e)
        {
            InputFrame.Content = new InputOwnerPalay();
        }

    }
}
