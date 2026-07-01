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
    /// Interaction logic for InventoryNav.xaml
    /// </summary>
    public partial class InventoryNav : Page
    {
        public InventoryNav()
        {
            InitializeComponent();
            InputFrame.Navigate(new Inventory.PalayOwner());
        }
    }
}
