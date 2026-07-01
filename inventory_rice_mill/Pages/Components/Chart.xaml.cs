using OxyPlot;
using OxyPlot.Axes;
using OxyPlot.Series;
using System;
using System.Collections.Generic;
using System.Windows.Controls;
using System.Linq;


namespace inventory_rice_mill.Pages.Components
{
    public partial class Chart : Page
    {
        private List<(string Date, double Value)> _data;
        private string _yAxisLabel;
        private string _seriesTitle;
        private string _chartType;

        // Constructor for Line charts with (string Date, double Value) data
        public Chart(List<(string Date, double Value)> data, string title, string yAxisLabel = "Value", string seriesTitle = "Value vs Date")
        {
            InitializeComponent();
            _chartType = "Line";
            _data = data;
            _yAxisLabel = yAxisLabel;
            _seriesTitle = seriesTitle;
            InitializeLineChart(title);
        }

        // Constructor for Pie charts with (string Label, double Value) data
        public Chart(List<(string Label, double Value)> data, string title, string yAxisLabel, string seriesTitle, string chartType)
        {
            InitializeComponent();
            _chartType = chartType;
            _yAxisLabel = yAxisLabel;
            _seriesTitle = seriesTitle;
            // Only support Pie chart for (Label, Value) data
            InitializePieChart(title, data);
        }

        // Method to initialize a line chart
        private void InitializeLineChart(string title)
        {
            var plotModel = new PlotModel
            {
                Title = title,
                TitleFont = "Segoe UI",
                TitleFontSize = 22,
                TitleFontWeight = FontWeights.Bold,
                TitleColor = OxyColor.Parse("#388E3C"),
                Background = OxyColor.Parse("#F8FAF5"),
                PlotAreaBorderColor = OxyColors.Transparent
            };

            var lineSeries = new LineSeries
            {
                Title = _seriesTitle,
                Color = OxyColor.Parse("#388E3C"),
                MarkerType = MarkerType.Circle,
                MarkerSize = 8,
                MarkerFill = OxyColor.Parse("#B8860B"),
                StrokeThickness = 3,
                TrackerFormatString = "{0}\nDate: {2:MMMM dd, yyyy}\nValue: {4:0.00}"
            };

            foreach (var item in _data)
            {
                if (DateTime.TryParse(item.Date, out DateTime date))
                {
                    lineSeries.Points.Add(new DataPoint(DateTimeAxis.ToDouble(date), item.Value));
                }
                else
                {
                    Console.WriteLine($"Invalid date format: {item.Date}");
                }
            }
            plotModel.Series.Add(lineSeries);

            plotModel.Axes.Add(new DateTimeAxis
            {
                Position = AxisPosition.Bottom,
                StringFormat = "MMMM dd, yyyy",
                Title = "Date",
                Font = "Segoe UI",
                FontSize = 16,
                Angle = 45,
                MajorGridlineStyle = LineStyle.Solid,
                MinorGridlineStyle = LineStyle.Dot,
                MajorGridlineColor = OxyColor.FromAColor(40, OxyColors.Black)
            });

            plotModel.Axes.Add(new LinearAxis
            {
                Position = AxisPosition.Left,
                Title = _yAxisLabel,
                Font = "Segoe UI",
                FontSize = 16,
                MajorGridlineStyle = LineStyle.Solid,
                MinorGridlineStyle = LineStyle.Dot,
                MajorGridlineColor = OxyColor.FromAColor(40, OxyColors.Black)
            });

            PriceDateChart.Model = plotModel;
        }

        // Method to initialize a pie chart
        private void InitializePieChart(string title, List<(string Label, double Value)> data)
        {
            var plotModel = new PlotModel
            {
                Title = title,
                TitleFont = "Segoe UI",
                TitleFontSize = 22,
                TitleFontWeight = FontWeights.Bold,
                TitleColor = OxyColor.Parse("#388E3C"),
                Background = OxyColors.White
            };

            var palette = new[] {
                OxyColor.Parse("#388E3C"),
                OxyColor.Parse("#66BB6A"),
                OxyColor.Parse("#A5D6A7"),
                OxyColor.Parse("#B8860B"),
                OxyColor.Parse("#43A047"),
                OxyColor.Parse("#C8E6C9")
            };

            var pieSeries = new PieSeries
            {
                StrokeThickness = 3,
                Stroke = OxyColors.White,
                InsideLabelPosition = 0.7,
                AngleSpan = 360,
                StartAngle = 0,
                Font = "Segoe UI",
                FontSize = 16,
                InsideLabelColor = OxyColors.White,
                OutsideLabelFormat = "{1}: {0:N0} ({2:0.0}%)",
                InsideLabelFormat = null,
                TickHorizontalLength = 18,
                TickRadialLength = 8,
                TickLabelDistance = 16
            };

            int i = 0;
            double maxValue = data.Max(x => x.Value);
            foreach (var item in data)
            {
                var color = palette[i % palette.Length];
                pieSeries.Slices.Add(new PieSlice(item.Label, item.Value)
                {
                    IsExploded = (item.Value == maxValue),
                    Fill = color
                });
                i++;
            }

            plotModel.Series.Add(pieSeries);
            plotModel.Padding = new OxyThickness(60, 40, 60, 40);
            PriceDateChart.Model = plotModel;
        }
    }
}
