using inventory_rice_mill.Pages.Components;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using LiveCharts;
using LiveCharts.Wpf;
using System.Collections.ObjectModel;
using System.ComponentModel;

namespace inventory_rice_mill.Pages
{
    public partial class HomePage : Page, INotifyPropertyChanged
    {
        public SeriesCollection LineSeriesCollection { get; set; }
        public SeriesCollection PieSeriesCollection { get; set; }
        public SeriesCollection BarSeriesCollection { get; set; }
        public string[] LineChartLabels { get; set; }
        public string[] BarChartLabels { get; set; }

        private string _selectedLineChartTitle;
        public string SelectedLineChartTitle
        {
            get => _selectedLineChartTitle;
            set { _selectedLineChartTitle = value; OnPropertyChanged(nameof(SelectedLineChartTitle)); }
        }
        private string _selectedBarChartTitle;
        public string SelectedBarChartTitle
        {
            get => _selectedBarChartTitle;
            set { _selectedBarChartTitle = value; OnPropertyChanged(nameof(SelectedBarChartTitle)); }
        }
        private string _selectedPieChartTitle;
        public string SelectedPieChartTitle
        {
            get => _selectedPieChartTitle;
            set { _selectedPieChartTitle = value; OnPropertyChanged(nameof(SelectedPieChartTitle)); }
        }
        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string name)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }

        public string PalayMilledTooltip { get; set; }
        public string RiceProducedTooltip { get; set; }
        public string MillingLossTooltip { get; set; }
        public string PalayStockTooltip { get; set; }
        public string RiceStockTooltip { get; set; }
        public string PalayMilledTrend { get; set; }
        public string RiceProducedTrend { get; set; }
        public string MillingLossTrend { get; set; }
        public string PalayStockTrend { get; set; }
        public string RiceStockTrend { get; set; }

        public HomePage()
        {
            InitializeComponent();
            // Don't call display methods in constructor - UI elements may not be initialized yet
            // They will be called in HomePage_Loaded event

            // Initialize LiveCharts line chart with sample data
            LineSeriesCollection = new SeriesCollection
            {
                new LineSeries
                {
                    Title = "Palay Price",
                    Values = new ChartValues<double> { 20, 22, 21, 23, 25, 24, 26 },
                    PointGeometry = DefaultGeometries.Circle,
                    PointGeometrySize = 12
                }
            };

            // Initialize Pie Chart with sample data
            PieSeriesCollection = new SeriesCollection
            {
                new PieSeries { Title = "Variety A", Values = new ChartValues<double> { 40 }, DataLabels = true },
                new PieSeries { Title = "Variety B", Values = new ChartValues<double> { 30 }, DataLabels = true },
                new PieSeries { Title = "Variety C", Values = new ChartValues<double> { 20 }, DataLabels = true },
                new PieSeries { Title = "Variety D", Values = new ChartValues<double> { 10 }, DataLabels = true }
            };

            // Initialize Bar Chart with sample data
            BarSeriesCollection = new SeriesCollection
            {
                new ColumnSeries
                {
                    Title = "Monthly Sales",
                    Values = new ChartValues<double> { 10000, 12000, 11000, 13000, 12500, 14000, 13500 }
                }
            };

            // Set DataContext
            this.DataContext = this;
            // Set default chart titles to 'Palay Price Over Time'
            SelectedLineChartTitle = ((ComboBoxItem)LineChartComboBox.Items[0]).Content.ToString();
            LineChartComboBox.SelectedIndex = 0;
            // Remove these lines from constructor:
            // LineChartComboBox.SelectedIndex = 0;
            // BarChartComboBox.SelectedIndex = 0;
            // PieChartComboBox.SelectedIndex = 0;
            // LineChartComboBox_SelectionChanged(LineChartComboBox, null);
            // BarChartComboBox_SelectionChanged(BarChartComboBox, null);
            // PieChartComboBox_SelectionChanged(PieChartComboBox, null);
            // Wire up ComboBox events
            LineChartComboBox.SelectionChanged += LineChartComboBox_SelectionChanged;
            LineChartFilterComboBox.SelectionChanged += LineChartFilterComboBox_SelectionChanged;
            // Add Loaded event handler
            this.Loaded += HomePage_Loaded;
            // UpdateKpiTooltipsAndTrends() moved to HomePage_Loaded
            // Set default filter to 'Last 7 Days' for the line chart filter ComboBox
            this.Loaded += (s, e) => {
                if (LineChartFilterComboBox.Items.Count > 0)
                    LineChartFilterComboBox.SelectedIndex = 0;
            };
        }
        private void HomePage_Loaded(object sender, RoutedEventArgs e)
        {
            // Load KPI data first (UI elements are now initialized)
            try
            {
                DisplayTotalPalayMilled();
                DisplayRiceProducedByMill();
                DisplayTotalRiceStock();
                DisplayTotalPalayStock();
                UpdateKpiTooltipsAndTrends();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading KPI data: {ex.Message}");
            }

            // Set up the bar chart (Production by Variety)
            var data = GetProductionByVariantData().OrderByDescending(d => d.Value).ToList();
            var top7 = data.Take(7).ToList();
            double otherSum = data.Skip(7).Sum(x => x.Value);
            BarChartLabels = top7.Select(d => d.Label.Replace("Variant", "Variety")).ToArray();
            if (otherSum > 0)
                BarChartLabels = BarChartLabels.Concat(new[] { "Other" }).ToArray();
            MyBarChart.AxisX[0].Labels = BarChartLabels;
            MyBarChart.AxisX[0].LabelsRotation = 60;
            MyBarChart.AxisX[0].Title = "Rice Variety";
            BarSeriesCollection.Clear();
            var palette = new[] {
                System.Windows.Media.Color.FromRgb(56, 142, 60), // green
                System.Windows.Media.Color.FromRgb(184, 134, 11), // gold
                System.Windows.Media.Color.FromRgb(102, 187, 106), // light green
                System.Windows.Media.Color.FromRgb(255, 214, 0), // yellow
                System.Windows.Media.Color.FromRgb(33, 150, 243), // blue
                System.Windows.Media.Color.FromRgb(156, 39, 176), // purple
                System.Windows.Media.Color.FromRgb(255, 87, 34) // orange
            };
            int i = 0;
            foreach (var item in top7)
            {
                string label = item.Label.Replace("Variant", "Variety");
                BarSeriesCollection.Add(new ColumnSeries
                {
                    Title = label,
                    Values = new ChartValues<double> { item.Value },
                    Fill = new System.Windows.Media.SolidColorBrush(palette[i % palette.Length]),
                    DataLabels = true,
                    FontSize = 16,
                    LabelPoint = point => item.Value.ToString("N0"),
                    MaxColumnWidth = 50,
                    ColumnPadding = 15
                });
                i++;
            }
            if (otherSum > 0)
            {
                BarSeriesCollection.Add(new ColumnSeries
                {
                    Title = "Other",
                    Values = new ChartValues<double> { otherSum },
                    Fill = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(200,200,200)),
                    DataLabels = true,
                    FontSize = 16,
                    LabelPoint = point => otherSum.ToString("N0"),
                    MaxColumnWidth = 50,
                    ColumnPadding = 15
                });
            }
            if (BarChartLegendPanel != null)
            {
                BarChartLegendPanel.Children.Clear();
                for (int k = 0; k < BarSeriesCollection.Count; k++)
                {
                    var series = BarSeriesCollection[k] as ColumnSeries;
                    if (series == null) continue;
                    var legendRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
                    var rect = new System.Windows.Shapes.Rectangle
                    {
                        Width = 16,
                        Height = 16,
                        RadiusX = 2,
                        RadiusY = 2,
                        Fill = series.Fill,
                        Stroke = System.Windows.Media.Brushes.Gray,
                        StrokeThickness = 0.5,
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(0, 0, 8, 0)
                    };
                    var label = new TextBlock
                    {
                        Text = series.Title,
                        VerticalAlignment = VerticalAlignment.Center,
                        FontSize = 14
                    };
                    legendRow.Children.Add(rect);
                    legendRow.Children.Add(label);
                    BarChartLegendPanel.Children.Add(legendRow);
                }
            }
            // Set up the pie chart (Stock Breakdown)
            var pieData = GetStockBreakdownData().OrderByDescending(x => x.Value).ToList();
            PieSeriesCollection.Clear();
            int j = 0;
            double total = pieData.Sum(x => x.Value);
            var piePalette = new[] {
                System.Windows.Media.Color.FromRgb(56, 142, 60), // green
                System.Windows.Media.Color.FromRgb(184, 134, 11), // gold
                System.Windows.Media.Color.FromRgb(102, 187, 106), // light green
                System.Windows.Media.Color.FromRgb(255, 214, 0), // yellow
                System.Windows.Media.Color.FromRgb(33, 150, 243) // blue
            };
            foreach (var item in pieData)
            {
                double percent = total > 0 ? (item.Value / total) * 100.0 : 0.0;
                PieSeriesCollection.Add(new LiveCharts.Wpf.PieSeries {
                    Title = $"{item.Label} ({percent:N1}%)",
                    Values = new LiveCharts.ChartValues<double> { item.Value },
                    DataLabels = false,
                    Fill = new System.Windows.Media.SolidColorBrush(piePalette[j % piePalette.Length]),
                    FontSize = 16
                });
                j++;
            }
        }

        private string GetMonthYearLabel(DateTime date) => date.ToString("MMM yyyy");
        private string GetYearLabel(DateTime date) => date.ToString("yyyy");

        private void LineChartFilterComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Re-apply the current chart selection with the new filter
            LineChartComboBox_SelectionChanged(LineChartComboBox, null);
        }

        private void LineChartComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (LineChartComboBox.SelectedItem is ComboBoxItem selected)
            {
                SelectedLineChartTitle = selected.Content.ToString();
                string metric = selected.Content.ToString();
                var green = System.Windows.Media.Color.FromRgb(56, 142, 60); // #388E3C
                var gold = System.Windows.Media.Color.FromRgb(184, 134, 11); // #B8860B
                var red = System.Windows.Media.Color.FromRgb(211, 47, 47); // #D32F2F
                string filter = (LineChartFilterComboBox.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "Last 7 Days";
                if (metric == "Milling Loss (%) Over Time")
                {
                    List<(string Date, double Value)> filtered;
                    if (filter == "Monthly")
                    {
                        // Use correct calculation: (total loss / total input) * 100 per month
                        var monthly = GetMillingLossMonthlyData().OrderBy(d => d.Date).ToList();
                        filtered = monthly;
                        LineChartLabels = monthly.Select(d => GetMonthYearLabel(DateTime.Parse(d.Date))).ToArray();
                    }
                    else if (filter == "Yearly")
                    {
                        // Use correct calculation: (total loss / total input) * 100 per year
                        var yearly = GetMillingLossYearlyData().OrderBy(d => d.Date).ToList();
                        filtered = yearly;
                        LineChartLabels = yearly.Select(d => GetYearLabel(DateTime.Parse(d.Date))).ToArray();
                    }
                    else // Last 7 Days
                    {
                        var data = GetMillingLossData().OrderBy(d => DateTime.Parse(d.Date)).ToList();
                        filtered = data.Skip(Math.Max(0, data.Count - 7)).ToList();
                        LineChartLabels = filtered.Select(d => DateTime.Parse(d.Date).ToString("MMMM dd, yyyy")).ToArray();
                    }
                    MyLineChart.AxisX[0].Labels = LineChartLabels;
                    MyLineChart.AxisX[0].LabelsRotation = 45;
                    LineSeriesCollection[0] = new LineSeries
                    {
                        Title = "Milling Loss (%)",
                        Values = new ChartValues<double>(filtered.Select(d => d.Value)),
                        PointGeometry = DefaultGeometries.Circle,
                        PointGeometrySize = 12,
                        Stroke = new System.Windows.Media.SolidColorBrush(red),
                        Fill = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(60, 211, 47, 47)),
                        DataLabels = true,
                        FontSize = 16,
                        LabelPoint = point => point.Y.ToString("N2") // Only value, no percent
                    };
                }
                else if (metric == "Palay Price Over Time")
                {
                    var data = GetPalayPriceAggregatedData().OrderBy(d => DateTime.Parse(d.Date)).ToList();
                    List<(string Date, double Value)> filtered;
                    if (filter == "Monthly")
                    {
                        var monthly = data.GroupBy(d => new { Year = DateTime.Parse(d.Date).Year, Month = DateTime.Parse(d.Date).Month })
                            .Select(g => (Date: new DateTime(g.Key.Year, g.Key.Month, 1).ToString("yyyy-MM-01"), Value: g.Average(x => x.Value)))
                            .OrderBy(x => x.Date).ToList();
                        filtered = monthly;
                        LineChartLabels = monthly.Select(d => GetMonthYearLabel(DateTime.Parse(d.Date))).ToArray();
                    }
                    else if (filter == "Yearly")
                    {
                        var yearly = data.GroupBy(d => DateTime.Parse(d.Date).Year)
                            .Select(g => (Date: new DateTime(g.Key, 1, 1).ToString("yyyy-01-01"), Value: g.Average(x => x.Value)))
                            .OrderBy(x => x.Date).ToList();
                        filtered = yearly;
                        LineChartLabels = yearly.Select(d => GetYearLabel(DateTime.Parse(d.Date))).ToArray();
                    }
                    else // Last 7 Days
                    {
                        filtered = data.Skip(Math.Max(0, data.Count - 7)).ToList();
                        LineChartLabels = filtered.Select(d => DateTime.Parse(d.Date).ToString("MMMM dd, yyyy")).ToArray();
                    }
                    MyLineChart.AxisX[0].Labels = LineChartLabels;
                    MyLineChart.AxisX[0].LabelsRotation = 45;
                    LineSeriesCollection[0] = new LineSeries
                    {
                        Title = "Palay Price",
                        Values = new ChartValues<double>(filtered.Select(d => d.Value)),
                        PointGeometry = DefaultGeometries.Circle,
                        PointGeometrySize = 12,
                        Stroke = new System.Windows.Media.SolidColorBrush(gold),
                        Fill = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(60, 184, 134, 11)),
                        DataLabels = true,
                        FontSize = 16,
                        LabelPoint = point => point.Y.ToString("N2")
                    };
                }
            }
        }

        private void PaddyButton_Click(object sender, RoutedEventArgs e)
        {
            string title = "Paddy";
            var data = GetDataFromDatabase();
            // Remove or comment out all references to ChartFrame and ChartCard throughout the file
            // ChartFrame.NavigationService.Navigate(new Chart(data, title));
        }

        private List<(string Date, double Value)> GetDataFromDatabase()
        {
            var dataList = new List<(string Date, double Value)>();

            using (var connection = new MySqlConnection(Data.ConnectionString))
            {
                try
                {
                    connection.Open();
                    string query = "SELECT Date, Price FROM palay"; // SQL query to get Date and Price

                    using (var cmd = new MySqlCommand(query, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string dateString = reader["Date"].ToString(); // Get Date (string)
                            double price = Convert.ToDouble(reader["Price"]); // Get Price (double)

                            dataList.Add((dateString, price));
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error: {ex.Message}");
                }
            }

            return dataList;
        }

        private void ShowPaddyPriceChart_Click(object sender, RoutedEventArgs e)
        {
            string title = "Palay Price";
            var data = GetPalayPriceAggregatedData();
            // Remove or comment out all references to ChartFrame and ChartCard throughout the file
            // ChartFrame.Content = new Components.Chart(data, title, "Price (₱)", "Palay Price (Avg/Min/Max) vs Date");
            // ChartCard.Visibility = Visibility.Visible;
        }

        private List<(string Date, double Value)> GetPalayPriceAggregatedData()
        {
            var dataList = new List<(string Date, double Value)>();
            using (var connection = new MySqlConnection(Data.ConnectionString))
            {
                try
                {
                    connection.Open();
                    string query = "SELECT Date, AVG(Price) as AvgPrice, MIN(Price) as MinPrice, MAX(Price) as MaxPrice FROM palay GROUP BY Date ORDER BY Date ASC";
                    using (var cmd = new MySqlCommand(query, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string dateString = reader["Date"].ToString();
                            double avg = reader["AvgPrice"] != DBNull.Value ? Convert.ToDouble(reader["AvgPrice"]) : 0;
                            double min = reader["MinPrice"] != DBNull.Value ? Convert.ToDouble(reader["MinPrice"]) : 0;
                            double max = reader["MaxPrice"] != DBNull.Value ? Convert.ToDouble(reader["MaxPrice"]) : 0;
                            // For now, use average. (Can plot all three as separate lines if desired)
                            dataList.Add((dateString, avg));
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error: {ex.Message}");
                }
            }
            return dataList;
        }

        private List<(string Date, double Value)> GetMillingLossData()
        {
            var dailyTotals = new Dictionary<string, (double TotalInput, double TotalLoss)>();
            using (var connection = new MySqlConnection(Data.ConnectionString))
            {
                try
                {
                    connection.Open();
                    string query = "SELECT Date, InputWeight, Loss FROM milling WHERE InputWeight > 0 AND Loss >= 0 ORDER BY Date ASC";
                    using (var cmd = new MySqlCommand(query, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string dateString = reader["Date"].ToString();
                            if (string.IsNullOrWhiteSpace(dateString) || dateString == "0000-00-00" || !DateTime.TryParse(dateString, out _))
                                continue; // Skip invalid dates
                            double input = Convert.ToDouble(reader["InputWeight"]);
                            double loss = Convert.ToDouble(reader["Loss"]);
                            if (!dailyTotals.ContainsKey(dateString))
                                dailyTotals[dateString] = (0, 0);
                            dailyTotals[dateString] = (dailyTotals[dateString].TotalInput + input, dailyTotals[dateString].TotalLoss + loss);
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error: {ex.Message}");
                }
            }
            // Now calculate daily loss %
            var dataList = new List<(string Date, double Value)>();
            foreach (var kvp in dailyTotals.OrderBy(k => k.Key))
            {
                double percentLoss = kvp.Value.TotalInput > 0 ? (kvp.Value.TotalLoss / kvp.Value.TotalInput) * 100.0 : 0.0;
                dataList.Add((kvp.Key, percentLoss));
            }
            return dataList;
        }

        // Helper method to get monthly milling loss data (calculated correctly from totals)
        private List<(string Date, double Value)> GetMillingLossMonthlyData()
        {
            var dataList = new List<(string Date, double Value)>();
            using (var connection = new MySqlConnection(Data.ConnectionString))
            {
                try
                {
                    connection.Open();
                    string query = @"SELECT 
                        DATE_FORMAT(Date, '%Y-%m-01') as MonthDate,
                        SUM(InputWeight) as TotalInput,
                        SUM(Loss) as TotalLoss
                    FROM milling 
                    WHERE InputWeight > 0 AND Loss >= 0
                    GROUP BY YEAR(Date), MONTH(Date)
                    ORDER BY MonthDate ASC";
                    using (var cmd = new MySqlCommand(query, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string monthDate = reader["MonthDate"].ToString();
                            double totalInput = reader["TotalInput"] != DBNull.Value ? Convert.ToDouble(reader["TotalInput"]) : 0;
                            double totalLoss = reader["TotalLoss"] != DBNull.Value ? Convert.ToDouble(reader["TotalLoss"]) : 0;
                            double percentLoss = totalInput > 0 ? (totalLoss / totalInput) * 100.0 : 0.0;
                            dataList.Add((monthDate, percentLoss));
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error: {ex.Message}");
                }
            }
            return dataList;
        }

        // Helper method to get yearly milling loss data (calculated correctly from totals)
        private List<(string Date, double Value)> GetMillingLossYearlyData()
        {
            var dataList = new List<(string Date, double Value)>();
            using (var connection = new MySqlConnection(Data.ConnectionString))
            {
                try
                {
                    connection.Open();
                    string query = @"SELECT 
                        YEAR(Date) as Year,
                        SUM(InputWeight) as TotalInput,
                        SUM(Loss) as TotalLoss
                    FROM milling 
                    WHERE InputWeight > 0 AND Loss >= 0
                    GROUP BY YEAR(Date)
                    ORDER BY Year ASC";
                    using (var cmd = new MySqlCommand(query, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            int year = reader["Year"] != DBNull.Value ? Convert.ToInt32(reader["Year"]) : 0;
                            double totalInput = reader["TotalInput"] != DBNull.Value ? Convert.ToDouble(reader["TotalInput"]) : 0;
                            double totalLoss = reader["TotalLoss"] != DBNull.Value ? Convert.ToDouble(reader["TotalLoss"]) : 0;
                            double percentLoss = totalInput > 0 ? (totalLoss / totalInput) * 100.0 : 0.0;
                            string yearDate = $"{year}-01-01";
                            dataList.Add((yearDate, percentLoss));
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error: {ex.Message}");
                }
            }
            return dataList;
        }

        private void ShowMillingLossChart_Click(object sender, RoutedEventArgs e)
        {
            string title = "Milling Loss (%)";
            var data = GetMillingLossData();
            // Remove or comment out all references to ChartFrame and ChartCard throughout the file
            // ChartFrame.Content = new Components.Chart(data, title, "Loss (%)", "Milling Loss % vs Date");
            // ChartCard.Visibility = Visibility.Visible;
        }

        private void ShowInventoryTrendsChart_Click(object sender, RoutedEventArgs e)
        {
            string title = "Inventory Trend (Sacks)";
            var data = GetInventoryTrendData();
            // Remove or comment out all references to ChartFrame and ChartCard throughout the file
            // ChartFrame.Content = new Components.Chart(data, title, "Total Sacks", "Inventory vs Date");
            // ChartCard.Visibility = Visibility.Visible;
        }

        /// <summary>
        /// Gets the most recent year that has milling data in the database.
        /// Falls back to current year if no data exists.
        /// </summary>
        private int GetMostRecentYearWithMillingData()
        {
            try
            {
                using (var connection = new MySqlConnection(Data.ConnectionString))
                {
                    connection.Open();
                    // Get the most recent year from milling table that has data
                    string query = @"
                        SELECT 
                            COALESCE(
                                MAX(CASE WHEN Date REGEXP '^[0-9]{4}-[0-9]{2}-[0-9]{2}$' 
                                    THEN YEAR(STR_TO_DATE(Date, '%Y-%m-%d'))
                                    ELSE NULL END),
                                MAX(YEAR(STR_TO_DATE(Date, '%d/%m/%Y'))),
                                MAX(YEAR(Date))
                            ) as MostRecentYear
                        FROM milling
                        WHERE Date IS NOT NULL 
                          AND Date != ''
                          AND (
                            (Date REGEXP '^[0-9]{4}-[0-9]{2}-[0-9]{2}$' AND YEAR(STR_TO_DATE(Date, '%Y-%m-%d')) > 2000)
                            OR
                            (STR_TO_DATE(Date, '%d/%m/%Y') IS NOT NULL AND YEAR(STR_TO_DATE(Date, '%d/%m/%Y')) > 2000)
                            OR
                            (YEAR(Date) > 2000)
                          )";
                    
                    using (var cmd = new MySqlCommand(query, connection))
                    {
                        var result = cmd.ExecuteScalar();
                        if (result != null && result != DBNull.Value)
                        {
                            int year = Convert.ToInt32(result);
                            if (year > 2000) // Sanity check
                            {
                                return year;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error getting most recent milling year: {ex.Message}");
                // Fall back to current year on error
            }
            
            // Default to current year if no data found or error occurred
            return DateTime.Now.Year;
        }

        /// <summary>
        /// Gets the most recent year that has rice production data in the database.
        /// Falls back to current year if no data exists.
        /// </summary>
        private int GetMostRecentYearWithRiceData()
        {
            try
            {
                using (var connection = new MySqlConnection(Data.ConnectionString))
                {
                    connection.Open();
                    // Get the most recent year from rice table that has data (milled rice)
                    string query = @"
                        SELECT 
                            COALESCE(
                                MAX(CASE WHEN Date REGEXP '^[0-9]{4}-[0-9]{2}-[0-9]{2}$' 
                                    THEN YEAR(STR_TO_DATE(Date, '%Y-%m-%d'))
                                    ELSE NULL END),
                                MAX(YEAR(STR_TO_DATE(Date, '%d/%m/%Y'))),
                                MAX(YEAR(Date))
                            ) as MostRecentYear
                        FROM rice
                        WHERE Source = 'Milled'
                          AND Date IS NOT NULL 
                          AND Date != ''
                          AND (
                            (Date REGEXP '^[0-9]{4}-[0-9]{2}-[0-9]{2}$' AND YEAR(STR_TO_DATE(Date, '%Y-%m-%d')) > 2000)
                            OR
                            (STR_TO_DATE(Date, '%d/%m/%Y') IS NOT NULL AND YEAR(STR_TO_DATE(Date, '%d/%m/%Y')) > 2000)
                            OR
                            (YEAR(Date) > 2000)
                          )";
                    
                    using (var cmd = new MySqlCommand(query, connection))
                    {
                        var result = cmd.ExecuteScalar();
                        if (result != null && result != DBNull.Value)
                        {
                            int year = Convert.ToInt32(result);
                            if (year > 2000) // Sanity check
                            {
                                return year;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error getting most recent rice year: {ex.Message}");
                // Fall back to current year on error
            }
            
            // Default to current year if no data found or error occurred
            return DateTime.Now.Year;
        }

        private void DisplayTotalPalayMilled()
        {
            // Use current year (2026) for KPIs
            int currentYear = DateTime.Now.Year;
            
            double totalWeight = 0;
            int totalSacks = 0;
            using (var connection = new MySqlConnection(Data.ConnectionString))
            {
                try
                {
                    connection.Open();
                    // Sum InputWeight and Quantity (sacks) from the milling table for current year only
                    // Handle both date formats: YYYY-MM-DD and dd/MM/yyyy
                    string query = @"SELECT SUM(InputWeight) AS TotalWeight, SUM(Quantity) AS TotalSks 
                                   FROM milling 
                                   WHERE (YEAR(STR_TO_DATE(Date, '%Y-%m-%d')) = @year 
                                          OR YEAR(STR_TO_DATE(Date, '%d/%m/%Y')) = @year
                                          OR YEAR(Date) = @year)";
                    using (var cmd = new MySqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@year", currentYear);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                totalWeight = reader["TotalWeight"] != DBNull.Value ? Convert.ToDouble(reader["TotalWeight"]) : 0;
                                totalSacks = reader["TotalSks"] != DBNull.Value ? Convert.ToInt32(reader["TotalSks"]) : 0;
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Error loading palay milled data: {ex.Message}");
                    MessageBox.Show($"Error loading palay milled data: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            // Set main and parenthesis values (with null check)
            if (TotalPalayMilledMainRun != null)
                TotalPalayMilledMainRun.Text = $"{totalWeight:N0} kg ";
            if (TotalPalayMilledParenRun != null)
                TotalPalayMilledParenRun.Text = totalSacks > 0 ? $"({totalSacks} sks)" : string.Empty;
        }

        // REMOVED: DisplayAvgMillingLoss() method - was calculating all-time average instead of monthly
        // The correct monthly calculation is now handled in UpdateKpiTooltipsAndTrends()

        private void DisplayRiceProducedByMill()
        {
            // Use current year (2026) for KPIs
            int currentYear = DateTime.Now.Year;
            
            double totalRice = 0;
            int totalSacks = 0;
            using (var connection = new MySqlConnection(Data.ConnectionString))
            {
                try
                {
                    connection.Open();
                    // Handle both date formats: YYYY-MM-DD and dd/MM/yyyy
                    string query = @"SELECT SUM(Weight * Quantity) AS TotalRice, SUM(Quantity) AS TotalSks 
                                   FROM rice 
                                   WHERE Source = 'Milled' 
                                   AND (YEAR(STR_TO_DATE(Date, '%Y-%m-%d')) = @year 
                                        OR YEAR(STR_TO_DATE(Date, '%d/%m/%Y')) = @year
                                        OR YEAR(Date) = @year)";
                    using (var cmd = new MySqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@year", currentYear);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                totalRice = reader["TotalRice"] != DBNull.Value ? Convert.ToDouble(reader["TotalRice"]) : 0;
                                totalSacks = reader["TotalSks"] != DBNull.Value ? Convert.ToInt32(reader["TotalSks"]) : 0;
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Error loading rice produced data: {ex.Message}");
                    MessageBox.Show($"Error loading rice produced data: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            // Set values with null checks
            if (RiceProducedByMillMainRun != null)
                RiceProducedByMillMainRun.Text = totalRice > 0 ? $"{totalRice:N0} kg " : "-";
            if (RiceProducedByMillParenRun != null)
                RiceProducedByMillParenRun.Text = totalSacks > 0 ? $"({totalSacks} sks)" : string.Empty;
        }

        private void DisplayTotalRiceStock()
        {
            // FIXED: Now shows current stock (Current) - no date filtering, shows actual current inventory
            double totalRice = 0;
            int totalSacks = 0;
            using (var connection = new MySqlConnection(Data.ConnectionString))
            {
                try
                {
                    connection.Open();
                    string query = @"SELECT SUM(Weight * Quantity) AS TotalRice, SUM(Quantity) AS TotalSks 
                                   FROM rice";
                    using (var cmd = new MySqlCommand(query, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            totalRice = reader["TotalRice"] != DBNull.Value ? Convert.ToDouble(reader["TotalRice"]) : 0;
                            totalSacks = reader["TotalSks"] != DBNull.Value ? Convert.ToInt32(reader["TotalSks"]) : 0;
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error: {ex.Message}");
                }
            }
            // Set values with null checks
            if (TotalRiceStockMainRun != null)
                TotalRiceStockMainRun.Text = totalSacks > 0 ? $"{totalSacks} sks " : "-";
            if (TotalRiceStockParenRun != null)
                TotalRiceStockParenRun.Text = totalRice > 0 ? $"({totalRice:N0} kg)" : string.Empty;
        }

        private void DisplayTotalPalayStock()
        {
            // FIXED: Now shows current stock (Current) - no date filtering, shows actual current inventory
            double totalPalay = 0;
            int totalSacks = 0;
            using (var connection = new MySqlConnection(Data.ConnectionString))
            {
                try
                {
                    connection.Open();
                    string query = @"SELECT SUM(TotalWeight) AS TotalPalay, SUM(Quantity) AS TotalSks 
                                   FROM palay 
                                   WHERE TotalWeight > 0 AND Quantity > 0";
                    using (var cmd = new MySqlCommand(query, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            totalPalay = reader["TotalPalay"] != DBNull.Value ? Convert.ToDouble(reader["TotalPalay"]) : 0;
                            totalSacks = reader["TotalSks"] != DBNull.Value ? Convert.ToInt32(reader["TotalSks"]) : 0;
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error: {ex.Message}");
                }
            }
            // Set values with null checks
            if (TotalPalayStockMainRun != null)
                TotalPalayStockMainRun.Text = totalSacks > 0 ? $"{totalSacks} sks " : "-";
            if (TotalPalayStockParenRun != null)
                TotalPalayStockParenRun.Text = totalPalay > 0 ? $"({totalPalay:N0} kg)" : string.Empty;
        }

        private List<(string Label, double Value)> GetInventoryTrendData()
        {
            var dataList = new List<(string Date, double Value)>();
            using (var connection = new MySqlConnection(Data.ConnectionString))
            {
                try
                {
                    connection.Open();
                    string query = "SELECT Date, SUM(Quantity) as TotalSacks, SUM(LooseRiceKg) as TotalBulk FROM rice GROUP BY Date ORDER BY Date ASC";
                    using (var cmd = new MySqlCommand(query, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string dateString = reader["Date"].ToString();
                            double totalSacks = reader["TotalSacks"] != DBNull.Value ? Convert.ToDouble(reader["TotalSacks"]) : 0;
                            double totalBulk = reader["TotalBulk"] != DBNull.Value ? Convert.ToDouble(reader["TotalBulk"]) : 0;
                            // For now, show total sacks (can add toggle for bulk later)
                            dataList.Add((dateString, totalSacks));
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error: {ex.Message}");
                }
            }
            return dataList;
        }

        private List<(string Label, double Value)> GetProductionByVariantData()
        {
            var dataList = new List<(string Label, double Value)>();
            int currentYear = DateTime.Now.Year; // Filter by current year (2026)
            using (var connection = new MySqlConnection(Data.ConnectionString))
            {
                try
                {
                    connection.Open();
                    // Filter by current year for Production by Variety
                    string query = @"SELECT Variant, SUM(Weight * Quantity) AS TotalWeight 
                                   FROM rice 
                                   WHERE Source = 'Milled' 
                                   AND (YEAR(STR_TO_DATE(Date, '%Y-%m-%d')) = @year 
                                        OR YEAR(STR_TO_DATE(Date, '%d/%m/%Y')) = @year
                                        OR YEAR(Date) = @year)
                                   GROUP BY Variant 
                                   ORDER BY TotalWeight DESC";
                    using (var cmd = new MySqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@year", currentYear);
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                string label = reader["Variant"].ToString();
                                double value = reader["TotalWeight"] != DBNull.Value ? Convert.ToDouble(reader["TotalWeight"]) : 0;
                                dataList.Add((label, value));
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error: {ex.Message}");
                }
            }
            return dataList;
        }

        private List<(string Label, double Value)> GetStockBreakdownData()
        {
            var dataList = new List<(string Label, double Value)>();
            using (var connection = new MySqlConnection(Data.ConnectionString))
            {
                try
                {
                    connection.Open();
                    string query = "SELECT 'Palay' as Label, SUM(TotalWeight) AS Value FROM palay WHERE TotalWeight > 0 AND Quantity > 0 UNION ALL SELECT 'Rice' as Label, SUM(Weight * Quantity) AS Value FROM rice WHERE Weight * Quantity > 0";
                    using (var cmd = new MySqlCommand(query, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string label = reader["Label"].ToString();
                            double value = reader["Value"] != DBNull.Value ? Convert.ToDouble(reader["Value"]) : 0;
                            dataList.Add((label, value));
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error: {ex.Message}");
                }
            }
            return dataList;
        }

        private void UpdateKpiTooltipsAndTrends()
        {
            // Palay Milled (Yearly) - use current year (2026)
            int currentYear = DateTime.Now.Year;
            int lastYear = currentYear - 1;
            double totalWeight = 0, lastYearWeight = 0;
            int totalSacks = 0, lastYearSacks = 0;
            var monthlyBreakdown = new List<string>();
            using (var connection = new MySqlConnection(Data.ConnectionString))
            {
                connection.Open();
                // Current year - handle both date formats
                string query = @"SELECT 
                                    COALESCE(YEAR(STR_TO_DATE(Date, '%Y-%m-%d')), YEAR(STR_TO_DATE(Date, '%d/%m/%Y')), YEAR(Date)) as Y,
                                    COALESCE(MONTH(STR_TO_DATE(Date, '%Y-%m-%d')), MONTH(STR_TO_DATE(Date, '%d/%m/%Y')), MONTH(Date)) as M,
                                    SUM(InputWeight) AS TotalWeight, 
                                    SUM(Quantity) AS TotalSks 
                                FROM milling 
                                WHERE (YEAR(STR_TO_DATE(Date, '%Y-%m-%d')) = @Year 
                                       OR YEAR(STR_TO_DATE(Date, '%d/%m/%Y')) = @Year
                                       OR YEAR(Date) = @Year)
                                GROUP BY M 
                                ORDER BY M";
                using (var cmd = new MySqlCommand(query, connection))
                {
                    cmd.Parameters.AddWithValue("@Year", currentYear);
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            double w = reader["TotalWeight"] != DBNull.Value ? Convert.ToDouble(reader["TotalWeight"]) : 0;
                            int s = reader["TotalSks"] != DBNull.Value ? Convert.ToInt32(reader["TotalSks"]) : 0;
                            int m = reader["M"] != DBNull.Value ? Convert.ToInt32(reader["M"]) : 0;
                            totalWeight += w;
                            totalSacks += s;
                            monthlyBreakdown.Add($"{new DateTime(currentYear, m, 1):MMM}: {w:N0} kg ({s} sks)");
                        }
                    }
                }
                // Last year - handle both date formats
                string lastQuery = @"SELECT SUM(InputWeight) AS TotalWeight 
                                   FROM milling 
                                   WHERE (YEAR(STR_TO_DATE(Date, '%Y-%m-%d')) = @Year 
                                          OR YEAR(STR_TO_DATE(Date, '%d/%m/%Y')) = @Year
                                          OR YEAR(Date) = @Year)";
                using (var cmd = new MySqlCommand(lastQuery, connection))
                {
                    cmd.Parameters.AddWithValue("@Year", lastYear);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                            lastYearWeight = reader["TotalWeight"] != DBNull.Value ? Convert.ToDouble(reader["TotalWeight"]) : 0;
                    }
                }
            }
            double trend = lastYearWeight > 0 ? ((totalWeight - lastYearWeight) / lastYearWeight) * 100.0 : 0;
            PalayMilledTrend = trend > 0 ? $"▲ {trend:N1}% vs. last year" : trend < 0 ? $"▼ {Math.Abs(trend):N1}% vs. last year" : "—";
            PalayMilledTooltip = string.Join("\n", monthlyBreakdown);
            OnPropertyChanged(nameof(PalayMilledTooltip));
            OnPropertyChanged(nameof(PalayMilledTrend));
            // Rice Produced (Yearly) - use current year (2026)
            int riceYear = DateTime.Now.Year;
            int riceLastYear = riceYear - 1;
            double riceTotal = 0, riceLastYearTotal = 0;
            int riceSacksYear = 0;
            var riceMonthly = new List<string>();
            using (var connection = new MySqlConnection(Data.ConnectionString))
            {
                connection.Open();
                // Handle both date formats
                string query = @"SELECT 
                                    COALESCE(YEAR(STR_TO_DATE(Date, '%Y-%m-%d')), YEAR(STR_TO_DATE(Date, '%d/%m/%Y')), YEAR(Date)) as Y,
                                    COALESCE(MONTH(STR_TO_DATE(Date, '%Y-%m-%d')), MONTH(STR_TO_DATE(Date, '%d/%m/%Y')), MONTH(Date)) as M,
                                    SUM(Weight * Quantity) AS TotalRice, 
                                    SUM(Quantity) AS TotalSks 
                                FROM rice 
                                WHERE Source = 'Milled' 
                                AND (YEAR(STR_TO_DATE(Date, '%Y-%m-%d')) = @Year 
                                     OR YEAR(STR_TO_DATE(Date, '%d/%m/%Y')) = @Year
                                     OR YEAR(Date) = @Year)
                                GROUP BY M 
                                ORDER BY M";
                using (var cmd = new MySqlCommand(query, connection))
                {
                    cmd.Parameters.AddWithValue("@Year", riceYear);
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            double w = reader["TotalRice"] != DBNull.Value ? Convert.ToDouble(reader["TotalRice"]) : 0;
                            int s = reader["TotalSks"] != DBNull.Value ? Convert.ToInt32(reader["TotalSks"]) : 0;
                            int m = reader["M"] != DBNull.Value ? Convert.ToInt32(reader["M"]) : 0;
                            riceTotal += w;
                            riceSacksYear += s;
                            riceMonthly.Add($"{new DateTime(riceYear, m, 1):MMM}: {w:N0} kg ({s} sks)");
                        }
                    }
                }
                // Handle both date formats
                string lastQuery = @"SELECT SUM(Weight * Quantity) AS TotalRice 
                                   FROM rice 
                                   WHERE Source = 'Milled' 
                                   AND (YEAR(STR_TO_DATE(Date, '%Y-%m-%d')) = @Year 
                                        OR YEAR(STR_TO_DATE(Date, '%d/%m/%Y')) = @Year
                                        OR YEAR(Date) = @Year)";
                using (var cmd = new MySqlCommand(lastQuery, connection))
                {
                    cmd.Parameters.AddWithValue("@Year", riceLastYear);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                            riceLastYearTotal = reader["TotalRice"] != DBNull.Value ? Convert.ToDouble(reader["TotalRice"]) : 0;
                    }
                }
            }
            double riceTrendYear = riceLastYearTotal > 0 ? ((riceTotal - riceLastYearTotal) / riceLastYearTotal) * 100.0 : 0;
            RiceProducedTrend = riceTrendYear > 0 ? $"▲ {riceTrendYear:N1}% vs. last year" : riceTrendYear < 0 ? $"▼ {Math.Abs(riceTrendYear):N1}% vs. last year" : "—";
            RiceProducedTooltip = string.Join("\n", riceMonthly);
            OnPropertyChanged(nameof(RiceProducedTooltip));
            OnPropertyChanged(nameof(RiceProducedTrend));
            // Milling Loss (Monthly) - Includes ALL data for the entire month, not just up to today
            // Use current year and month (keeps "This Month" logic)
            int currentMonth = DateTime.Now.Month;
            int currentYearForLoss = DateTime.Now.Year;
            double monthInput = 0, monthLoss = 0, lastMonthInput = 0, lastMonthLoss = 0;
            var lossBreakdown = new List<string>();
            using (var connection = new MySqlConnection(Data.ConnectionString))
            {
                connection.Open();
                // Query includes ALL days in the month (no date restriction to today)
                // This ensures the monthly average includes all available data for the entire month
                // Handle both date formats
                string query = @"SELECT 
                                    COALESCE(DAY(STR_TO_DATE(Date, '%Y-%m-%d')), DAY(STR_TO_DATE(Date, '%d/%m/%Y')), DAY(Date)) as D,
                                    SUM(InputWeight) AS TotalInput, 
                                    SUM(Loss) AS TotalLoss 
                                FROM milling 
                                WHERE (YEAR(STR_TO_DATE(Date, '%Y-%m-%d')) = @Year 
                                       OR YEAR(STR_TO_DATE(Date, '%d/%m/%Y')) = @Year
                                       OR YEAR(Date) = @Year)
                                AND (MONTH(STR_TO_DATE(Date, '%Y-%m-%d')) = @Month 
                                     OR MONTH(STR_TO_DATE(Date, '%d/%m/%Y')) = @Month
                                     OR MONTH(Date) = @Month)
                                AND InputWeight > 0 AND Loss >= 0 
                                GROUP BY D 
                                ORDER BY D";
                using (var cmd = new MySqlCommand(query, connection))
                {
                    cmd.Parameters.AddWithValue("@Year", currentYearForLoss);
                    cmd.Parameters.AddWithValue("@Month", currentMonth);
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            double input = reader["TotalInput"] != DBNull.Value ? Convert.ToDouble(reader["TotalInput"]) : 0;
                            double loss = reader["TotalLoss"] != DBNull.Value ? Convert.ToDouble(reader["TotalLoss"]) : 0;
                            int d = reader["D"] != DBNull.Value ? Convert.ToInt32(reader["D"]) : 0;
                            monthInput += input;
                            monthLoss += loss;
                            lossBreakdown.Add($"{new DateTime(currentYearForLoss, currentMonth, d):MMM dd}: {input:N0} kg, Loss: {loss:N0} kg");
                        }
                    }
                }
                // Handle both date formats
                string lastQuery = @"SELECT SUM(InputWeight) AS TotalInput, SUM(Loss) AS TotalLoss 
                                   FROM milling 
                                   WHERE (YEAR(STR_TO_DATE(Date, '%Y-%m-%d')) = @Year 
                                          OR YEAR(STR_TO_DATE(Date, '%d/%m/%Y')) = @Year
                                          OR YEAR(Date) = @Year)
                                   AND (MONTH(STR_TO_DATE(Date, '%Y-%m-%d')) = @Month 
                                        OR MONTH(STR_TO_DATE(Date, '%d/%m/%Y')) = @Month
                                        OR MONTH(Date) = @Month)
                                   AND InputWeight > 0 AND Loss >= 0";
                int lastMonth = currentMonth == 1 ? 12 : currentMonth - 1;
                int lastMonthYear = currentMonth == 1 ? currentYearForLoss - 1 : currentYearForLoss;
                using (var cmd = new MySqlCommand(lastQuery, connection))
                {
                    cmd.Parameters.AddWithValue("@Year", lastMonthYear);
                    cmd.Parameters.AddWithValue("@Month", lastMonth);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            lastMonthInput = reader["TotalInput"] != DBNull.Value ? Convert.ToDouble(reader["TotalInput"]) : 0;
                            lastMonthLoss = reader["TotalLoss"] != DBNull.Value ? Convert.ToDouble(reader["TotalLoss"]) : 0;
                        }
                    }
                }
            }
            
            // Debug: Log the calculation details
            System.Diagnostics.Debug.WriteLine($"=== MILLING LOSS DEBUG ===");
            System.Diagnostics.Debug.WriteLine($"Current Month: {currentMonth}, Current Year: {currentYearForLoss}");
            System.Diagnostics.Debug.WriteLine($"Monthly Input Total: {monthInput}");
            System.Diagnostics.Debug.WriteLine($"Monthly Loss Total: {monthLoss}");
            System.Diagnostics.Debug.WriteLine($"Loss Breakdown: {string.Join(", ", lossBreakdown)}");
            
            double avgLoss = monthInput > 0 ? (monthLoss / monthInput) * 100.0 : 0.0;
            double lastAvgLoss = lastMonthInput > 0 ? (lastMonthLoss / lastMonthInput) * 100.0 : 0;
            double lossTrend = lastAvgLoss > 0 ? ((avgLoss - lastAvgLoss) / lastAvgLoss) * 100.0 : 0;
            
            // Debug: Log the final calculation
            System.Diagnostics.Debug.WriteLine($"Final Calculation: ({monthLoss} / {monthInput}) * 100 = {avgLoss:F2}%");
            System.Diagnostics.Debug.WriteLine($"Expected: (2133 / 5500) * 100 = 38.78%");
            System.Diagnostics.Debug.WriteLine($"Difference: {Math.Abs(avgLoss - 38.78):F2} percentage points");
            System.Diagnostics.Debug.WriteLine($"=== END DEBUG ===");
            
            MillingLossTrend = lossTrend > 0 ? $"▲ {lossTrend:N1}% vs. last month" : lossTrend < 0 ? $"▼ {Math.Abs(lossTrend):N1}% vs. last month" : "—";
            MillingLossTooltip = string.Join("\n", lossBreakdown);
            
            // FIX: Set the AvgMillingLossText.Text property with the calculated value
            AvgMillingLossText.Text = monthInput > 0 ? $"{avgLoss:N2}%" : "-";
            
            // Debug: Log what's being set in the UI
            System.Diagnostics.Debug.WriteLine($"Setting AvgMillingLossText.Text to: {avgLoss:F2}%");
            
            OnPropertyChanged(nameof(MillingLossTooltip));
            OnPropertyChanged(nameof(MillingLossTrend));
            // Palay Stock (Current)
            double palay = 0, lastPalay = 0;
            int palaySacks = 0;
            using (var connection = new MySqlConnection(Data.ConnectionString))
            {
                connection.Open();
                string query = "SELECT SUM(TotalWeight) AS TotalPalay, SUM(Quantity) AS TotalSks FROM palay WHERE TotalWeight > 0 AND Quantity > 0";
                using (var cmd = new MySqlCommand(query, connection))
                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        palay = reader["TotalPalay"] != DBNull.Value ? Convert.ToDouble(reader["TotalPalay"]) : 0;
                        palaySacks = reader["TotalSks"] != DBNull.Value ? Convert.ToInt32(reader["TotalSks"]) : 0;
                    }
                }
                string lastQuery = "SELECT SUM(TotalWeight) AS TotalPalay FROM palay WHERE TotalWeight > 0 AND Quantity > 0 AND Date < @Today";
                using (var cmd = new MySqlCommand(lastQuery, connection))
                {
                    cmd.Parameters.AddWithValue("@Today", DateTime.Today.ToString("yyyy-MM-dd"));
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                            lastPalay = reader["TotalPalay"] != DBNull.Value ? Convert.ToDouble(reader["TotalPalay"]) : 0;
                    }
                }
            }
            double palayTrend = lastPalay > 0 ? ((palay - lastPalay) / lastPalay) * 100.0 : 0;
            PalayStockTrend = palayTrend > 0 ? $"▲ {palayTrend:N1}% vs. yesterday" : palayTrend < 0 ? $"▼ {Math.Abs(palayTrend):N1}% vs. yesterday" : "—";
            PalayStockTooltip = $"Current: {palay:N0} kg ({palaySacks} sks)";
            OnPropertyChanged(nameof(PalayStockTooltip));
            OnPropertyChanged(nameof(PalayStockTrend));
            // Rice Stock (Current)
            double rice = 0, lastRice = 0;
            int riceSacksCurrent = 0;
            using (var connection = new MySqlConnection(Data.ConnectionString))
            {
                connection.Open();
                string query = "SELECT SUM(Weight * Quantity) AS TotalRice, SUM(Quantity) AS TotalSks FROM rice";
                using (var cmd = new MySqlCommand(query, connection))
                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        rice = reader["TotalRice"] != DBNull.Value ? Convert.ToDouble(reader["TotalRice"]) : 0;
                        riceSacksCurrent = reader["TotalSks"] != DBNull.Value ? Convert.ToInt32(reader["TotalSks"]) : 0;
                    }
                }
                string lastQuery = "SELECT SUM(Weight * Quantity) AS TotalRice FROM rice WHERE Date < @Today";
                using (var cmd = new MySqlCommand(lastQuery, connection))
                {
                    cmd.Parameters.AddWithValue("@Today", DateTime.Today.ToString("yyyy-MM-dd"));
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                            lastRice = reader["TotalRice"] != DBNull.Value ? Convert.ToDouble(reader["TotalRice"]) : 0;
                    }
                }
            }
            double riceTrendCurrent = lastRice > 0 ? ((rice - lastRice) / lastRice) * 100.0 : 0;
            RiceStockTrend = riceTrendCurrent > 0 ? $"▲ {riceTrendCurrent:N1}% vs. yesterday" : riceTrendCurrent < 0 ? $"▼ {Math.Abs(riceTrendCurrent):N1}% vs. yesterday" : "—";
            RiceStockTooltip = $"Current: {rice:N0} kg ({riceSacksCurrent} sks)";
            OnPropertyChanged(nameof(RiceStockTooltip));
            OnPropertyChanged(nameof(RiceStockTrend));
        }
    }
}

