using System.Windows.Controls;
using LiveCharts;
using LiveCharts.Wpf;
using System.ComponentModel;

namespace inventory_rice_mill.Pages.Components
{
    public partial class CustomBarTooltip : UserControl, IChartTooltip
    {
        public CustomBarTooltip()
        {
            InitializeComponent();
            // DataContext = this; // Remove this line to avoid conflicting DataContexts
        }

        private TooltipData _data;
        public TooltipData Data
        {
            get => _data;
            set
            {
                _data = value;
                OnPropertyChanged(nameof(Data));
                DataContext = value;
                if (_data != null && _data.Points != null && _data.Points.Count > 0)
                {
                    var point = _data.Points[0];
                    var props = point.GetType().GetProperties();
                    foreach (var prop in props)
                    {
                        System.Diagnostics.Debug.WriteLine($"Point property: {prop.Name} ({prop.PropertyType}) Value: {prop.GetValue(point)}");
                    }
                }
            }
        }

        public TooltipSelectionMode? SelectionMode { get; set; }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string name)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
} 