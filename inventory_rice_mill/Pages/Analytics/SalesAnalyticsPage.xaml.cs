using LiveCharts;
using LiveCharts.Wpf;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Controls;
using System.Windows;
using inventory_rice_mill;
using MySql.Data.MySqlClient;

namespace inventory_rice_mill.Pages.Analytics
{
    public partial class SalesAnalyticsPage : Page
    {
        public SeriesCollection SalesTrendSeries { get; set; }
        public string[] SalesTrendLabels { get; set; }
        public SeriesCollection ProfitabilitySeries { get; set; }
        public string[] ProfitabilityLabels { get; set; }
        public SeriesCollection TopSellingPieSeries { get; set; }
        public SeriesCollection SalesBarSeries { get; set; }
        public string[] SalesBarLabels { get; set; }
        private string currentYearString = DateTime.Now.Year.ToString();
        private int selectedYear = DateTime.Now.Year; // Track selected year for filtering

        public SalesAnalyticsPage()
        {
            InitializeComponent();
            // Permission check for new analytics permission
            if (!SessionManager.HasPermission("sales_analytics_view"))
            {
                // Navigate back if no permission, no pop-up
                if (NavigationService != null && NavigationService.CanGoBack)
                    NavigationService.GoBack();
                else
                    ((MainWindow)Application.Current.MainWindow).mainFrame.Content = new HomePage();
                return;
            }
            // Initialize chart collections
            SalesTrendSeries = new SeriesCollection();
            ProfitabilitySeries = new SeriesCollection();
            TopSellingPieSeries = new SeriesCollection();
            SalesBarSeries = new SeriesCollection();
            // Set DataContext for binding
            this.DataContext = this;
            // Wire up ComboBox events
            SalesTrendFilterComboBox.SelectionChanged += SalesTrendFilterComboBox_SelectionChanged;
            ProfitabilityFilterComboBox.SelectionChanged += ProfitabilityFilterComboBox_SelectionChanged;
            SalesPeriodFilterComboBox.SelectionChanged += SalesPeriodFilterComboBox_SelectionChanged;
            
            // Initialize year filter dropdown
            InitializeYearFilter();
            
            // Add Loaded event handler to load data after UI is initialized
            this.Loaded += SalesAnalyticsPage_Loaded;
            
            // Add refresh button functionality
            AddRefreshFunctionality();
        }

        private void SalesAnalyticsPage_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                // Load default data (UI elements are now initialized)
                LoadSummaryData();
                // Initialize charts directly
                LoadSalesBar("Last 7 Days");
                LoadSalesTrend("Monthly");
                LoadProfitabilityAnalysis("Monthly");
                LoadTopSellingVarieties("All Time");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading Sales Analytics data: {ex.Message}");
                MessageBox.Show($"Error loading sales analytics data: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        /// <summary>
        /// Initialize year filter dropdown with available years from database
        /// </summary>
        private void InitializeYearFilter()
        {
            YearFilterComboBox.Items.Clear();
            var availableYears = GetAvailableYears();
            
            // Add individual years only (no "All Years" option)
            foreach (var year in availableYears.OrderByDescending(y => y))
            {
                var yearItem = new ComboBoxItem { Content = year.ToString(), Tag = year };
                YearFilterComboBox.Items.Add(yearItem);
            }
            
            // Set default to most recent year with data
            if (availableYears.Any())
            {
                selectedYear = availableYears.Max();
                YearFilterComboBox.SelectedValue = selectedYear;
            }
            else
            {
                selectedYear = DateTime.Now.Year;
                YearFilterComboBox.SelectedValue = selectedYear;
            }
        }

        /// <summary>
        /// Get list of years that have sales data
        /// </summary>
        private List<int> GetAvailableYears()
        {
            var years = new List<int>();
            using (var connection = new MySqlConnection(Data.ConnectionString))
            {
                try
                {
                    connection.Open();
                    string query = @"
                        SELECT DISTINCT
                            COALESCE(
                                CASE WHEN i.Date REGEXP '^[0-9]{4}-[0-9]{2}-[0-9]{2}$' 
                                    THEN YEAR(STR_TO_DATE(i.Date, '%Y-%m-%d'))
                                    ELSE NULL END,
                                YEAR(STR_TO_DATE(i.Date, '%M %d %Y'))
                            ) as Year
                        FROM item i
                        WHERE i.Date IS NOT NULL 
                          AND i.Date != ''
                          AND (
                            (i.Date REGEXP '^[0-9]{4}-[0-9]{2}-[0-9]{2}$' AND YEAR(STR_TO_DATE(i.Date, '%Y-%m-%d')) > 2000)
                            OR
                            (STR_TO_DATE(i.Date, '%M %d %Y') IS NOT NULL AND YEAR(STR_TO_DATE(i.Date, '%M %d %Y')) > 2000)
                          )
                        ORDER BY Year DESC";
                    
                    using (var cmd = new MySqlCommand(query, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            if (reader["Year"] != DBNull.Value)
                            {
                                int year = Convert.ToInt32(reader["Year"]);
                                if (year > 2000 && !years.Contains(year))
                                {
                                    years.Add(year);
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Error getting available years: {ex.Message}");
                }
            }
            
            // Always include current year if not already present
            if (!years.Contains(DateTime.Now.Year))
            {
                years.Add(DateTime.Now.Year);
            }
            
            return years;
        }

        /// <summary>
        /// Handle year filter selection change
        /// </summary>
        private void YearFilterComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (YearFilterComboBox.SelectedItem is ComboBoxItem selectedItem)
            {
                if (selectedItem.Tag is int year && year > 0)
                {
                    selectedYear = year;
                    // Refresh all data with new year filter
                    RefreshAllData();
                }
            }
        }



        private void SalesTrendFilterComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var selected = (SalesTrendFilterComboBox.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "Last 7 Days";
            LoadSalesTrend(selected);
        }

        private void ProfitabilityFilterComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var selected = (ProfitabilityFilterComboBox.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "Monthly";
            LoadProfitabilityAnalysis(selected);
        }

        private void SalesPeriodFilterComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var selected = (SalesPeriodFilterComboBox.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "Last 7 Days";
            LoadSalesBar(selected);
        }

        
        private void VarietyProfitabilityButton_Click(object sender, RoutedEventArgs e)
        {
            // Show brand profitability analysis in modal - always show "All Time" data regardless of year filter
            ShowVarietyProfitabilityModal("All Time");
        }
        
        private void CogsStatusButton_Click(object sender, RoutedEventArgs e)
        {
            // Show COGS calculation status and debugging info
            ShowCogsStatus();
        }
        
        private void DebugSalesDiscrepancy_Click(object sender, RoutedEventArgs e)
        {
            // Debug method to show sales discrepancy
            ShowSalesDiscrepancyDebug();
        }
        
        private void RefreshDataButton_Click(object sender, RoutedEventArgs e)
        {
            // Refresh all data and charts
            RefreshAllData();
        }

        private void LoadSummaryData()
        {
            try
            {
                var summaryData = GetSummaryDataYTD();
                
                // Update labels to show selected year
                string yearLabel = selectedYear > 0 ? $"({selectedYear})" : "(All Years)";
                if (TotalSalesLabel != null) TotalSalesLabel.Text = $"Total Sales {yearLabel}";
                if (GrossProfitLabel != null) GrossProfitLabel.Text = $"Gross Profit {yearLabel}";
                if (ProfitMarginLabel != null) ProfitMarginLabel.Text = $"Profit Margin {yearLabel}";
                if (TopVarietyLabel != null) TopVarietyLabel.Text = $"Top Variety {yearLabel}";
                
                // Total Sales - always green (positive metric)
                if (TotalSalesValue != null)
                {
                    TotalSalesValue.Text = $"₱{summaryData.TotalSales:N0}";
                    TotalSalesValue.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(76, 175, 80)); // Green
                }
            
                // Gross Profit - red if negative, green if positive
                if (GrossProfitValue != null)
                {
                    if (summaryData.GrossProfit > 0)
                    {
                        GrossProfitValue.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(76, 175, 80)); // Green
                        GrossProfitValue.Text = $"₱{summaryData.GrossProfit:N0} ↗";
                    }
                    else if (summaryData.GrossProfit < 0)
                    {
                        GrossProfitValue.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(244, 67, 54)); // Red
                        GrossProfitValue.Text = $"₱{summaryData.GrossProfit:N0} ↘";
                    }
                    else
                    {
                        GrossProfitValue.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(117, 117, 117)); // Gray
                        GrossProfitValue.Text = "₱0 —";
                    }
                }
            
                // Profit Margin - red if negative, green if positive
                if (ProfitMarginValue != null)
                {
                    if (summaryData.ProfitMargin > 0)
                    {
                        ProfitMarginValue.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(76, 175, 80)); // Green
                        ProfitMarginValue.Text = $"{summaryData.ProfitMargin:N1}% ↗";
                    }
                    else if (summaryData.ProfitMargin < 0)
                    {
                        ProfitMarginValue.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(244, 67, 54)); // Red
                        ProfitMarginValue.Text = $"{summaryData.ProfitMargin:N1}% ↘";
                    }
                    else
                    {
                        ProfitMarginValue.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(117, 117, 117)); // Gray
                        ProfitMarginValue.Text = "0% —";
                    }
                }
            
                // Top Variety - always green (positive metric)
                if (TopVarietyValue != null)
                {
                    TopVarietyValue.Text = summaryData.TopVariety;
                    TopVarietyValue.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(76, 175, 80)); // Green
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in LoadSummaryData: {ex.Message}");
                MessageBox.Show($"Error loading summary data: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void LoadSalesTrend(string filter)
        {
            // Use the filter directly - GetSalesTrendData handles "Last 7 Days" properly
            var aggregation = filter;
            var rawData = GetSalesTrendData(aggregation);
            
            // Sort by parsing the date string for proper chronological order
            var data = rawData
                .Select(d => {
                    // Parse date string for proper sorting
                    DateTime? parsedDate = null;
                    if (DateTime.TryParseExact(d.Date, "MMMM dd, yyyy", null, System.Globalization.DateTimeStyles.None, out DateTime dt1))
                        parsedDate = dt1;
                    else if (DateTime.TryParseExact(d.Date, "MMMM yyyy", null, System.Globalization.DateTimeStyles.None, out DateTime dt2))
                        parsedDate = dt2;
                    else if (DateTime.TryParseExact(d.Date, "MMM dd", null, System.Globalization.DateTimeStyles.None, out DateTime dt3))
                        parsedDate = new DateTime(DateTime.Now.Year, dt3.Month, dt3.Day); // Use current year for "MMM dd" format
                    
                    return new { DateStr = d.Date, Date = parsedDate ?? DateTime.MinValue, Value = d.Value };
                })
                .OrderBy(d => d.Date) // Sort by actual date chronologically
                .Select(d => (d.DateStr, d.Value))
                .ToList();
            
            if (data == null || data.Count == 0)
            {
                // Show no data message
                SalesTrendChart.Series = new SeriesCollection();
                return;
            }
            
            SalesTrendLabels = data.Select(d => d.Item1).ToArray(); // Item1 is the Date string
            SalesTrendSeries.Clear();
            var green = System.Windows.Media.Color.FromRgb(56, 142, 60); // system green
            SalesTrendSeries.Add(new LineSeries
            {
                Title = "Sales",
                Values = new ChartValues<double>(data.Select(d => d.Item2)), // Item2 is the Value
                PointGeometry = DefaultGeometries.Circle,
                PointGeometrySize = 10,
                Stroke = new System.Windows.Media.SolidColorBrush(green),
                Fill = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(60, 56, 142, 60)),
                DataLabels = true,
                FontSize = 16,
                LabelPoint = point => point.Y.ToString("N0")
            });
            SalesTrendChart.Series = SalesTrendSeries;
            SalesTrendChart.AxisX.Clear();
            SalesTrendChart.AxisX.Add(new Axis { Labels = SalesTrendLabels, LabelsRotation = 45, Title = filter });
            SalesTrendChart.AxisY.Clear();
            SalesTrendChart.AxisY.Add(new Axis { Title = "Sales" });
            
            // Force chart refresh
            SalesTrendChart.Update(true, true);
        }

        private void LoadProfitabilityAnalysis(string filter)
        {
            // Sort by parsed date (Jan-Dec) - OrderBy(d => d.Date) sorts strings alphabetically
            var data = GetProfitabilityData(filter)
                .Select(d => new { Data = d, ParsedDate = ParseMonthYear(d.Date) })
                .Where(x => x.ParsedDate.HasValue)
                .OrderBy(x => x.ParsedDate.Value)
                .Select(x => x.Data)
                .ToList();
            
            if (data == null || data.Count == 0)
            {
                // Show no data message
                ProfitabilityChart.Series = new SeriesCollection();
                return;
            }
            
            ProfitabilityLabels = data.Select(d => d.Date).ToArray();
            ProfitabilitySeries.Clear();
            
            var green = System.Windows.Media.Color.FromRgb(56, 142, 60); // green for profit
            var blue = System.Windows.Media.Color.FromRgb(33, 150, 243); // blue for sales
            var red = System.Windows.Media.Color.FromRgb(211, 47, 47); // red for COGS
            
            // Sales line
            ProfitabilitySeries.Add(new LineSeries
            {
                Title = "Sales",
                Values = new ChartValues<double>(data.Select(d => d.Sales)),
                PointGeometry = DefaultGeometries.Circle,
                PointGeometrySize = 8,
                Stroke = new System.Windows.Media.SolidColorBrush(blue),
                Fill = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(40, 33, 150, 243)),
                DataLabels = true,
                FontSize = 12,
                LabelPoint = point => point.Y.ToString("N0")
            });

            // COGS line
            ProfitabilitySeries.Add(new LineSeries
            {
                Title = "COGS",
                Values = new ChartValues<double>(data.Select(d => d.COGS)),
                PointGeometry = DefaultGeometries.Circle,
                PointGeometrySize = 8,
                Stroke = new System.Windows.Media.SolidColorBrush(red),
                Fill = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(40, 211, 47, 47)),
                DataLabels = true,
                FontSize = 12,
                LabelPoint = point => point.Y.ToString("N0")
            });

            // Gross Profit line
            ProfitabilitySeries.Add(new LineSeries
            {
                Title = "Gross Profit",
                Values = new ChartValues<double>(data.Select(d => d.GrossProfit)),
                PointGeometry = DefaultGeometries.Circle,
                PointGeometrySize = 10,
                Stroke = new System.Windows.Media.SolidColorBrush(green),
                Fill = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(60, 56, 142, 60)),
                DataLabels = true,
                FontSize = 14,
                LabelPoint = point => point.Y.ToString("N0")
            });

            ProfitabilityChart.Series = ProfitabilitySeries;
            ProfitabilityChart.AxisX.Clear();
            ProfitabilityChart.AxisX.Add(new Axis { Labels = ProfitabilityLabels, LabelsRotation = 45, Title = filter });
            ProfitabilityChart.AxisY.Clear();
            ProfitabilityChart.AxisY.Add(new Axis { Title = "Amount (₱)" });
            
            // Force chart refresh
            ProfitabilityChart.Update(true, true);
        }

        private void LoadTopSellingVarieties(string filter)
        {
            // Use selected year filter for top selling varieties
            var data = GetTopSellingVariantsData(selectedYear).OrderByDescending(x => x.Value).ToList();
            
            // Update label to show selected year
            if (TopVarietiesLabel != null)
            {
                TopVarietiesLabel.Text = $"Top-Selling Varieties ({selectedYear})";
            }
            
            if (data == null || data.Count == 0)
            {
                // Show no data message
                TopSellingPieChart.Series = new SeriesCollection();
                return;
            }
            
            TopSellingPieSeries.Clear();
            int i = 0;
            double total = data.Sum(x => x.Value);
            
            // Extended color palette for top 10 items
            var palette = new[] {
                System.Windows.Media.Color.FromRgb(56, 142, 60),   // green
                System.Windows.Media.Color.FromRgb(184, 134, 11),  // gold
                System.Windows.Media.Color.FromRgb(102, 187, 106), // light green
                System.Windows.Media.Color.FromRgb(255, 214, 0),   // yellow
                System.Windows.Media.Color.FromRgb(33, 150, 243),  // blue
                System.Windows.Media.Color.FromRgb(156, 39, 176),   // purple
                System.Windows.Media.Color.FromRgb(255, 87, 34),   // orange
                System.Windows.Media.Color.FromRgb(0, 188, 212),   // cyan
                System.Windows.Media.Color.FromRgb(255, 152, 0),   // deep orange
                System.Windows.Media.Color.FromRgb(121, 85, 72)    // brown
            };
            
            // Show all varieties if 10 or fewer, otherwise show top 10 + Others
            // This way, if you add an 11th variety, it will show in "Others"
            // But if you have exactly 10 or fewer, all will be shown individually
            var top10 = data.Take(10).ToList();
            double otherSum = data.Skip(10).Sum(x => x.Value);
            
            // Only show "Others" if there are more than 10 varieties AND Others is >1% of total
            bool showOthers = data.Count > 10 && otherSum > 0 && (otherSum / total) * 100.0 > 1.0;
            
            foreach (var item in top10)
            {
                double percent = total > 0 ? (item.Value / total) * 100.0 : 0.0;
                
                // Clean up the label - extract brand name and format nicely
                string label = item.Label;
                // Remove "(Bulk)" suffix
                label = label.Replace(" (Bulk)", "");
                // Extract brand name from "Brand | 25kg" format
                if (label.Contains("|"))
                {
                    label = label.Split('|')[0].Trim();
                }
                // Remove "Variant" text
                label = label.Replace("Variant", "Variety").Trim();
                
                // Format value - use K for thousands, M for millions
                string valueStr;
                if (item.Value >= 1000000)
                {
                    valueStr = $"₱{item.Value / 1000000:N2}M";
                }
                else if (item.Value >= 1000)
                {
                    valueStr = $"₱{item.Value / 1000:N1}K";
                }
                else
                {
                    valueStr = $"₱{item.Value:N0}";
                }
                
                TopSellingPieSeries.Add(new PieSeries {
                    Title = $"{label}: {valueStr} ({percent:N1}%)",
                    Values = new ChartValues<double> { item.Value },
                    DataLabels = false,
                    Fill = new System.Windows.Media.SolidColorBrush(palette[i % palette.Length]),
                    FontSize = 18 // Slightly smaller for more items
                });
                i++;
            }
            
            // Only show "Others" if there are more than 10 varieties
            if (showOthers)
            {
                double percent = total > 0 ? (otherSum / total) * 100.0 : 0.0;
                string valueStr;
                if (otherSum >= 1000000)
                {
                    valueStr = $"₱{otherSum / 1000000:N2}M";
                }
                else if (otherSum >= 1000)
                {
                    valueStr = $"₱{otherSum / 1000:N1}K";
                }
                else
                {
                    valueStr = $"₱{otherSum:N0}";
                }
                TopSellingPieSeries.Add(new PieSeries {
                    Title = $"Other: {valueStr} ({percent:N1}%)",
                    Values = new ChartValues<double> { otherSum },
                    DataLabels = false,
                    Fill = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(200,200,200)),
                    FontSize = 18
                });
            }
            TopSellingPieChart.Series = TopSellingPieSeries;
            
            // Force chart refresh
            TopSellingPieChart.Update(true, true);
        }
        
        /// <summary>
        /// Shows brand profitability analysis in a professional modal window
        /// </summary>
        private void ShowVarietyProfitabilityModal(string filter)
        {
            var data = GetVarietyProfitabilityData(filter);
            
            if (data.Count == 0)
            {
                MessageBox.Show("No profitability data available. This might be because:\n\n" +
                              "• No rice has been milled yet\n" +
                              "• No sales have been recorded\n" +
                              "• COGS data is not yet available\n\n" +
                              "Try milling some rice first, then check again.", 
                              "No Data Available", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            
            // Update subtitle
            VarietyProfitabilitySubtitle.Text = $"{filter} Analysis";
            
            // Add performance stars to data
            foreach (var variety in data)
            {
                variety.PerformanceStars = GetPerformanceStars(variety.ProfitMargin);
            }
            
            // Bind data to DataGrid
            VarietyProfitabilityDataGrid.ItemsSource = data;
            
            // Update summary
            var totalSales = data.Sum(v => v.TotalSales);
            var totalCOGS = data.Sum(v => v.TotalCOGS);
            var totalProfit = data.Sum(v => v.GrossProfit);
            var avgMargin = totalSales > 0 ? (totalProfit / totalSales) * 100 : 0;
            
            VarietyTotalSales.Text = $"₱{totalSales:N0}";
            VarietyTotalCOGS.Text = $"₱{totalCOGS:N0}";
            VarietyTotalProfit.Text = $"₱{totalProfit:N0}";
            VarietyAvgMargin.Text = $"{avgMargin:N1}%";
            
            // Show modal
            VarietyProfitabilityModal.Visibility = Visibility.Visible;
        }
        
        /// <summary>
        /// Closes the variety profitability modal
        /// </summary>
        private void CloseVarietyProfitabilityModal_Click(object sender, RoutedEventArgs e)
        {
            VarietyProfitabilityModal.Visibility = Visibility.Collapsed;
        }
        
        /// <summary>
        /// Shows COGS calculation status and debugging information
        /// </summary>
        private void ShowCogsStatus()
        {
            using (var connection = new MySqlConnection(Data.ConnectionString))
            {
                try
                {
                    connection.Open();
                    
                    // Check COGS data availability
                    string cogsStatusQuery = @"
                        SELECT 
                            COUNT(*) as total_rice_records,
                            COUNT(CASE WHEN CostPerKg > 0 THEN 1 END) as records_with_cost,
                            COUNT(CASE WHEN Source = 'Milled' THEN 1 END) as milled_rice_records,
                            COUNT(CASE WHEN Source = 'Milled' AND CostPerKg > 0 THEN 1 END) as milled_with_cost
                        FROM rice";
                    
                    string salesStatusQuery = @"
                        SELECT 
                            COUNT(*) as total_sales,
                            COUNT(DISTINCT Name) as unique_products,
                            SUM(Price) as total_revenue
                        FROM item";
                    
                    string cogsCalculationQuery = @"
                        SELECT 
                            COUNT(*) as total_cogs_calculations,
                            SUM(CASE WHEN TotalCost > 0 THEN 1 ELSE 0 END) as valid_cogs
                        FROM (
                            SELECT 
                                i.Date,
                                SUM(CASE 
                                    WHEN i.Name LIKE '%(Bulk)%' THEN i.Quantity * r.CostPerKg
                                    WHEN i.Name LIKE '%|%' AND r.Weight > 0 THEN i.Quantity * r.Weight * r.CostPerKg
                                    WHEN r.Weight > 0 THEN i.Quantity * r.Weight * r.CostPerKg
                                    ELSE i.Quantity * r.CostPerKg
                                END) as TotalCost
                            FROM item i
                            JOIN rice r ON i.Name LIKE CONCAT('%', r.RiceSackName, '%')
                            WHERE r.Source = 'Milled' AND r.CostPerKg > 0
                            GROUP BY i.Date
                        ) as cogs_data";
                    
                    // NEW: Detailed COGS breakdown by year (with proper date filtering)
                    // Handle both date formats: 'YYYY-MM-DD' and 'Month Day Year'
                    // Use subqueries to avoid double-counting from JOIN
                    string yearlyBreakdownQuery = @"
                        SELECT 
                            COALESCE(
                                CASE WHEN i.Date REGEXP '^[0-9]{4}-[0-9]{2}-[0-9]{2}$' 
                                    THEN YEAR(STR_TO_DATE(i.Date, '%Y-%m-%d'))
                                    ELSE NULL END,
                                YEAR(STR_TO_DATE(i.Date, '%M %d %Y'))
                            ) as Year,
                            SUM(i.Price) as YearlySales,
                            SUM(
                                CASE 
                                    WHEN i.Name LIKE '%(Bulk)%' THEN 
                                        -- Bulk: Quantity (in kg) * CostPerKg
                                        i.Quantity * COALESCE((
                                            SELECT r.CostPerKg 
                                            FROM rice r 
                                            WHERE r.RiceSackName = TRIM(REPLACE(i.Name, ' (Bulk)', ''))
                                              AND (r.Source = 'Milled' OR r.Source = 'Purchased')
                          AND r.CostPerKg > 0
                                              AND (r.LooseRiceKg > 0 OR r.Weight = 0)
                                            ORDER BY STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
                                            LIMIT 1
                                        ), 0)
                                    WHEN i.Name LIKE '%|%' THEN
                                        -- Sack: Quantity (number of sacks) * ItemWeight (kg per sack from item name) * CostPerKg
                                        -- Use item's actual weight, not rice record's weight (handles fallback matches)
                                        -- Use FIFO: oldest inventory first (matches POS system) - no preference for Milled/Purchased
                                        i.Quantity * CAST(TRIM(REPLACE(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', ''), ' ', '')) AS DECIMAL(5,2)) * COALESCE((
                                            SELECT r.CostPerKg 
                                            FROM rice r 
                                            WHERE (
                                                r.RiceSackName = TRIM(SUBSTRING_INDEX(i.Name, '|', 1))
                                                OR r.RiceSackName = TRIM(REPLACE(SUBSTRING_INDEX(i.Name, '|', 1), ' ', ''))
                                            )
                                              AND (
                                                -- Exact weight match (preferred)
                                                ABS(r.Weight - CAST(TRIM(REPLACE(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', ''), ' ', '')) AS DECIMAL(5,2))) < 0.01
                                                OR
                                                -- Fallback: brand match only (use any weight if exact weight not found)
                                                r.Weight > 0
                                              )
                                              AND (r.Source = 'Milled' OR r.Source = 'Purchased')
                                              AND r.CostPerKg > 0
                                              AND r.Weight > 0
                                            ORDER BY 
                                                -- Prefer exact weight matches, then FIFO (oldest first) - no Milled/Purchased preference
                                                CASE WHEN ABS(r.Weight - CAST(TRIM(REPLACE(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', ''), ' ', '')) AS DECIMAL(5,2))) < 0.01 THEN 0 ELSE 1 END,
                                                STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
                                            LIMIT 1
                                        ), 0)
                                    ELSE 
                                        -- Fallback: try to match by name (assume sack format if Weight > 0, bulk if Weight = 0)
                                        i.Quantity * COALESCE((
                                            SELECT 
                                                CASE 
                                                    WHEN r.Weight > 0 THEN r.Weight * r.CostPerKg
                                                    ELSE r.CostPerKg
                                                END
                                            FROM rice r 
                                            WHERE r.RiceSackName = i.Name
                                              AND (r.Source = 'Milled' OR r.Source = 'Purchased')
                                              AND r.CostPerKg > 0
                                            ORDER BY STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
                                            LIMIT 1
                                        ), 0)
                                END
                            ) as YearlyCOGS
                        FROM item i
                        WHERE i.Date IS NOT NULL 
                          AND i.Date != ''
                          AND (
                            (i.Date REGEXP '^[0-9]{4}-[0-9]{2}-[0-9]{2}$' AND YEAR(STR_TO_DATE(i.Date, '%Y-%m-%d')) > 2000)
                            OR
                            (STR_TO_DATE(i.Date, '%M %d %Y') IS NOT NULL AND YEAR(STR_TO_DATE(i.Date, '%M %d %Y')) > 2000)
                          )
                        GROUP BY Year
                        ORDER BY Year DESC";
                    
                    string statusReport = "COGS Calculation Status\n";
                    statusReport += "=".PadRight(30, '=') + "\n\n";
                    
                    // Get rice status
                    using (var cmd = new MySqlCommand(cogsStatusQuery, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            int totalRice = reader["total_rice_records"] != DBNull.Value ? Convert.ToInt32(reader["total_rice_records"]) : 0;
                            int withCost = reader["records_with_cost"] != DBNull.Value ? Convert.ToInt32(reader["records_with_cost"]) : 0;
                            int milledRice = reader["milled_rice_records"] != DBNull.Value ? Convert.ToInt32(reader["milled_rice_records"]) : 0;
                            int milledWithCost = reader["milled_with_cost"] != DBNull.Value ? Convert.ToInt32(reader["milled_with_cost"]) : 0;
                            
                            statusReport += "📊 RICE INVENTORY STATUS:\n";
                            statusReport += $"   Total Rice Records: {totalRice}\n";
                            statusReport += $"   Records with Cost Data: {withCost}\n";
                            statusReport += $"   Milled Rice Records: {milledRice}\n";
                            statusReport += $"   Milled with Cost Data: {milledWithCost}\n\n";
                        }
                    }
                    
                    // Get sales status
                    using (var cmd = new MySqlCommand(salesStatusQuery, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            int totalSales = reader["total_sales"] != DBNull.Value ? Convert.ToInt32(reader["total_sales"]) : 0;
                            int uniqueProducts = reader["unique_products"] != DBNull.Value ? Convert.ToInt32(reader["unique_products"]) : 0;
                            double totalRevenue = reader["total_revenue"] != DBNull.Value ? Convert.ToDouble(reader["total_revenue"]) : 0;
                            
                            statusReport += "💰 SALES STATUS:\n";
                            statusReport += $"   Total Sales Records: {totalSales}\n";
                            statusReport += $"   Unique Products: {uniqueProducts}\n";
                            statusReport += $"   Total Revenue: ₱{totalRevenue:N0}\n\n";
                        }
                    }
                    
                    // Get COGS calculation status
                    using (var cmd = new MySqlCommand(cogsCalculationQuery, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            int totalCalculations = reader["total_cogs_calculations"] != DBNull.Value ? Convert.ToInt32(reader["total_cogs_calculations"]) : 0;
                            int validCogs = reader["valid_cogs"] != DBNull.Value ? Convert.ToInt32(reader["valid_cogs"]) : 0;
                            
                            statusReport += "🔍 COGS CALCULATION STATUS:\n";
                            statusReport += $"   Total COGS Calculations: {totalCalculations}\n";
                            statusReport += $"   Valid COGS Values: {validCogs}\n\n";
                        }
                    }
                    
                    // NEW: Show yearly breakdown with Milled vs Purchased breakdown
                    statusReport += "📅 YEARLY BREAKDOWN:\n";
                    statusReport += "=".PadRight(25, '=') + "\n";
                    
                    // Store year data first to avoid DataReader conflict
                    var yearData = new List<(int Year, double Sales, double COGS)>();
                    using (var cmd = new MySqlCommand(yearlyBreakdownQuery, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            int year = reader["Year"] != DBNull.Value ? Convert.ToInt32(reader["Year"]) : 0;
                            double yearlySales = reader["YearlySales"] != DBNull.Value ? Convert.ToDouble(reader["YearlySales"]) : 0;
                            double yearlyCOGS = reader["YearlyCOGS"] != DBNull.Value ? Convert.ToDouble(reader["YearlyCOGS"]) : 0;
                            yearData.Add((year, yearlySales, yearlyCOGS));
                        }
                    }
                    
                    // Now get breakdown by source for each year (after reader is closed)
                    foreach (var yearInfo in yearData)
                    {
                        int year = yearInfo.Year;
                        double yearlySales = yearInfo.Sales;
                        double yearlyCOGS = yearInfo.COGS;
                        
                        // Get breakdown by source - use FIFO matching (oldest batch, regardless of source)
                        // Milled COGS: Items where the oldest matching batch is Milled
                        // Purchased COGS: Items where the oldest matching batch is Purchased
                        string breakdownQuery = @"
                                SELECT 
                                    COALESCE(
                                        CASE WHEN i.Date REGEXP '^[0-9]{4}-[0-9]{2}-[0-9]{2}$' 
                                            THEN YEAR(STR_TO_DATE(i.Date, '%Y-%m-%d'))
                                            ELSE NULL END,
                                        YEAR(STR_TO_DATE(i.Date, '%M %d %Y'))
                                    ) as Year,
                                    SUM(
                                        CASE 
                                            WHEN i.Name LIKE '%(Bulk)%' THEN 
                                                -- Use FIFO: check if oldest batch is Milled
                                                CASE WHEN (
                                                    SELECT r.Source 
                                                    FROM rice r 
                                                    WHERE r.RiceSackName = TRIM(REPLACE(i.Name, ' (Bulk)', ''))
                                                      AND (r.Source = 'Milled' OR r.Source = 'Purchased')
                                                      AND r.CostPerKg > 0
                                                      AND (r.LooseRiceKg > 0 OR r.Weight = 0)
                                                    ORDER BY STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
                                                    LIMIT 1
                                                ) = 'Milled' THEN
                                                    i.Quantity * COALESCE((
                                                        SELECT r.CostPerKg 
                                                        FROM rice r 
                                                        WHERE r.RiceSackName = TRIM(REPLACE(i.Name, ' (Bulk)', ''))
                                                          AND (r.Source = 'Milled' OR r.Source = 'Purchased')
                                                          AND r.CostPerKg > 0
                                                          AND (r.LooseRiceKg > 0 OR r.Weight = 0)
                                                        ORDER BY STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
                                                        LIMIT 1
                                                    ), 0)
                                                ELSE 0
                                                END
                                            WHEN i.Name LIKE '%|%' THEN
                                                -- Use FIFO: check if oldest batch is Milled
                                                CASE WHEN (
                                                    SELECT r.Source 
                                                    FROM rice r 
                                                    WHERE (
                                                        r.RiceSackName = TRIM(SUBSTRING_INDEX(i.Name, '|', 1))
                                                        OR r.RiceSackName = TRIM(REPLACE(SUBSTRING_INDEX(i.Name, '|', 1), ' ', ''))
                                                    )
                                                      AND (
                                                        ABS(r.Weight - CAST(TRIM(REPLACE(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', ''), ' ', '')) AS DECIMAL(5,2))) < 0.01
                                                        OR r.Weight > 0
                                                      )
                                                      AND (r.Source = 'Milled' OR r.Source = 'Purchased')
                                                      AND r.CostPerKg > 0
                                                      AND r.Weight > 0
                                                    ORDER BY 
                                                        CASE WHEN ABS(r.Weight - CAST(TRIM(REPLACE(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', ''), ' ', '')) AS DECIMAL(5,2))) < 0.01 THEN 0 ELSE 1 END,
                                                        STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
                                                    LIMIT 1
                                                ) = 'Milled' THEN
                                                    i.Quantity * CAST(TRIM(REPLACE(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', ''), ' ', '')) AS DECIMAL(5,2)) * COALESCE((
                                                        SELECT r.CostPerKg 
                                                        FROM rice r 
                                                        WHERE (
                                                            r.RiceSackName = TRIM(SUBSTRING_INDEX(i.Name, '|', 1))
                                                            OR r.RiceSackName = TRIM(REPLACE(SUBSTRING_INDEX(i.Name, '|', 1), ' ', ''))
                                                        )
                                                          AND (
                                                            ABS(r.Weight - CAST(TRIM(REPLACE(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', ''), ' ', '')) AS DECIMAL(5,2))) < 0.01
                                                            OR r.Weight > 0
                                                          )
                                                          AND (r.Source = 'Milled' OR r.Source = 'Purchased')
                                                          AND r.CostPerKg > 0
                                                          AND r.Weight > 0
                                                        ORDER BY 
                                                            CASE WHEN ABS(r.Weight - CAST(TRIM(REPLACE(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', ''), ' ', '')) AS DECIMAL(5,2))) < 0.01 THEN 0 ELSE 1 END,
                                                            STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
                                                        LIMIT 1
                                                    ), 0)
                                                ELSE 0
                                                END
                                            ELSE 
                                                -- Use FIFO: check if oldest batch is Milled
                                                CASE WHEN (
                                                    SELECT r.Source 
                                                    FROM rice r 
                                                    WHERE r.RiceSackName = i.Name
                                                      AND (r.Source = 'Milled' OR r.Source = 'Purchased')
                                                      AND r.CostPerKg > 0
                                                    ORDER BY STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
                                                    LIMIT 1
                                                ) = 'Milled' THEN
                                                    i.Quantity * COALESCE((
                                                        SELECT 
                                                            CASE 
                                                                WHEN r.Weight > 0 THEN r.Weight * r.CostPerKg
                                                                ELSE r.CostPerKg
                                                            END
                                                        FROM rice r 
                                                        WHERE r.RiceSackName = i.Name
                                                          AND (r.Source = 'Milled' OR r.Source = 'Purchased')
                                                          AND r.CostPerKg > 0
                                                        ORDER BY STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
                                                        LIMIT 1
                                                    ), 0)
                                                ELSE 0
                                                END
                                        END
                                    ) as MilledCOGS,
                                    SUM(
                                        CASE 
                                            WHEN i.Name LIKE '%(Bulk)%' THEN 
                                                -- Use FIFO: check if oldest batch is Purchased
                                                CASE WHEN (
                                                    SELECT r.Source 
                                                    FROM rice r 
                                                    WHERE r.RiceSackName = TRIM(REPLACE(i.Name, ' (Bulk)', ''))
                                                      AND (r.Source = 'Milled' OR r.Source = 'Purchased')
                                                      AND r.CostPerKg > 0
                                                      AND (r.LooseRiceKg > 0 OR r.Weight = 0)
                                                    ORDER BY STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
                                                    LIMIT 1
                                                ) = 'Purchased' THEN
                                                    i.Quantity * COALESCE((
                                                        SELECT r.CostPerKg 
                                                        FROM rice r 
                                                        WHERE r.RiceSackName = TRIM(REPLACE(i.Name, ' (Bulk)', ''))
                                                          AND (r.Source = 'Milled' OR r.Source = 'Purchased')
                                                          AND r.CostPerKg > 0
                                                          AND (r.LooseRiceKg > 0 OR r.Weight = 0)
                                                        ORDER BY STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
                                                        LIMIT 1
                                                    ), 0)
                                                ELSE 0
                                                END
                                            WHEN i.Name LIKE '%|%' THEN
                                                -- Use FIFO: check if oldest batch is Purchased
                                                CASE WHEN (
                                                    SELECT r.Source 
                                                    FROM rice r 
                                                    WHERE (
                                                        r.RiceSackName = TRIM(SUBSTRING_INDEX(i.Name, '|', 1))
                                                        OR r.RiceSackName = TRIM(REPLACE(SUBSTRING_INDEX(i.Name, '|', 1), ' ', ''))
                                                    )
                                                      AND (
                                                        ABS(r.Weight - CAST(TRIM(REPLACE(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', ''), ' ', '')) AS DECIMAL(5,2))) < 0.01
                                                        OR r.Weight > 0
                                                      )
                                                      AND (r.Source = 'Milled' OR r.Source = 'Purchased')
                                                      AND r.CostPerKg > 0
                                                      AND r.Weight > 0
                                                    ORDER BY 
                                                        CASE WHEN ABS(r.Weight - CAST(TRIM(REPLACE(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', ''), ' ', '')) AS DECIMAL(5,2))) < 0.01 THEN 0 ELSE 1 END,
                                                        STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
                                                    LIMIT 1
                                                ) = 'Purchased' THEN
                                                    i.Quantity * CAST(TRIM(REPLACE(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', ''), ' ', '')) AS DECIMAL(5,2)) * COALESCE((
                                                        SELECT r.CostPerKg 
                                                        FROM rice r 
                                                        WHERE (
                                                            r.RiceSackName = TRIM(SUBSTRING_INDEX(i.Name, '|', 1))
                                                            OR r.RiceSackName = TRIM(REPLACE(SUBSTRING_INDEX(i.Name, '|', 1), ' ', ''))
                                                        )
                                                          AND (
                                                            ABS(r.Weight - CAST(TRIM(REPLACE(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', ''), ' ', '')) AS DECIMAL(5,2))) < 0.01
                                                            OR r.Weight > 0
                                                          )
                                                          AND (r.Source = 'Milled' OR r.Source = 'Purchased')
                                                          AND r.CostPerKg > 0
                                                          AND r.Weight > 0
                                                        ORDER BY 
                                                            CASE WHEN ABS(r.Weight - CAST(TRIM(REPLACE(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', ''), ' ', '')) AS DECIMAL(5,2))) < 0.01 THEN 0 ELSE 1 END,
                                                            STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
                                                        LIMIT 1
                                                    ), 0)
                                                ELSE 0
                                                END
                                            ELSE 
                                                -- Use FIFO: check if oldest batch is Purchased
                                                CASE WHEN (
                                                    SELECT r.Source 
                                                    FROM rice r 
                                                    WHERE r.RiceSackName = i.Name
                                                      AND (r.Source = 'Milled' OR r.Source = 'Purchased')
                                                      AND r.CostPerKg > 0
                                                    ORDER BY STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
                                                    LIMIT 1
                                                ) = 'Purchased' THEN
                                                    i.Quantity * COALESCE((
                                                        SELECT 
                                                            CASE 
                                                                WHEN r.Weight > 0 THEN r.Weight * r.CostPerKg
                                                                ELSE r.CostPerKg
                                                            END
                                                        FROM rice r 
                                                        WHERE r.RiceSackName = i.Name
                                                          AND (r.Source = 'Milled' OR r.Source = 'Purchased')
                                                          AND r.CostPerKg > 0
                                                        ORDER BY STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
                                                        LIMIT 1
                                                    ), 0)
                                                ELSE 0
                                                END
                                        END
                                    ) as PurchasedCOGS
                                FROM item i
                                WHERE i.Date IS NOT NULL 
                                  AND i.Date != ''
                                  AND (
                                    (i.Date REGEXP '^[0-9]{4}-[0-9]{2}-[0-9]{2}$' AND YEAR(STR_TO_DATE(i.Date, '%Y-%m-%d')) = " + year + @")
                                    OR
                                    (STR_TO_DATE(i.Date, '%M %d %Y') IS NOT NULL AND YEAR(STR_TO_DATE(i.Date, '%M %d %Y')) = " + year + @")
                                  )
                                GROUP BY Year";
                            
                        double milledCOGS = 0;
                        double purchasedCOGS = 0;
                        using (var breakdownCmd = new MySqlCommand(breakdownQuery, connection))
                        using (var breakdownReader = breakdownCmd.ExecuteReader())
                        {
                            if (breakdownReader.Read())
                            {
                                milledCOGS = breakdownReader["MilledCOGS"] != DBNull.Value ? Convert.ToDouble(breakdownReader["MilledCOGS"]) : 0;
                                purchasedCOGS = breakdownReader["PurchasedCOGS"] != DBNull.Value ? Convert.ToDouble(breakdownReader["PurchasedCOGS"]) : 0;
                            }
                        }
                        
                        // Calculate total COGS from breakdown - now uses preferred matching (no double-counting)
                        // Milled COGS includes items that match Milled rice
                        // Purchased COGS includes items that match Purchased rice ONLY if no Milled match exists
                        double calculatedTotalCOGS = milledCOGS + purchasedCOGS;
                        
                        statusReport += $"   {year}: Sales ₱{yearlySales:N0}\n";
                        statusReport += $"      Total COGS: ₱{calculatedTotalCOGS:N0}\n";
                        statusReport += $"      ├─ Milled COGS: ₱{milledCOGS:N0} (Core Business)\n";
                        statusReport += $"      └─ Purchased COGS: ₱{purchasedCOGS:N0} (Reselling)\n";
                    }
                    
                    // NEW: Check for problematic date records (only truly invalid dates)
                    string problemDatesQuery = @"
                        SELECT 
                            i.Date,
                            COUNT(*) as RecordCount,
                            SUM(i.Price) as TotalSales
                        FROM item i
                        WHERE i.Date IS NULL 
                           OR i.Date = '' 
                           OR (
                               -- Check if date doesn't match YYYY-MM-DD format
                               (i.Date NOT REGEXP '^[0-9]{4}-[0-9]{2}-[0-9]{2}$')
                               AND
                               -- And also doesn't match Month Day Year format
                               (STR_TO_DATE(i.Date, '%M %d %Y') IS NULL)
                           )
                           OR (
                               -- Check if YYYY-MM-DD format has invalid year
                               (i.Date REGEXP '^[0-9]{4}-[0-9]{2}-[0-9]{2}$' AND YEAR(STR_TO_DATE(i.Date, '%Y-%m-%d')) <= 2000)
                           )
                           OR (
                               -- Check if Month Day Year format has invalid year
                               (STR_TO_DATE(i.Date, '%M %d %Y') IS NOT NULL AND YEAR(STR_TO_DATE(i.Date, '%M %d %Y')) <= 2000)
                           )
                        GROUP BY i.Date";
                    
                    statusReport += "\n🚨 PROBLEMATIC DATE RECORDS:\n";
                    statusReport += "=".PadRight(30, '=') + "\n";
                    using (var cmd = new MySqlCommand(problemDatesQuery, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        bool hasProblems = false;
                        while (reader.Read())
                        {
                            hasProblems = true;
                            string dateStr = reader["Date"] != DBNull.Value ? reader["Date"].ToString() : "NULL";
                            int recordCount = reader["RecordCount"] != DBNull.Value ? Convert.ToInt32(reader["RecordCount"]) : 0;
                            double totalSales = reader["TotalSales"] != DBNull.Value ? Convert.ToDouble(reader["TotalSales"]) : 0;
                            
                            statusReport += $"   Date: '{dateStr}' - {recordCount} records - ₱{totalSales:N0}\n";
                        }
                        if (!hasProblems)
                        {
                            statusReport += "   ✅ No problematic date records found!\n";
                        }
                    }
                    
                    // Add recommendations
                    statusReport += "\n💡 RECOMMENDATIONS:\n";
                    statusReport += "=".PadRight(25, '=') + "\n";
                    statusReport += "• Ensure rice is milled with cost tracking enabled\n";
                    statusReport += "• Check that palay prices are properly recorded\n";
                    statusReport += "• Verify sales records have correct product names\n";
                    statusReport += "• Run variety profitability analysis after milling\n";
                    statusReport += "• Check yearly breakdown above for data discrepancies";
                    
                    MessageBox.Show(statusReport, "COGS Status Report", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error checking COGS status: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void LoadSalesBar(string filter)
        {
            var data = GetSalesBarData(filter);
            
            if (data == null || data.Count == 0)
            {
                // Show no data message
                SalesBarChart.Series = new SeriesCollection();
                return;
            }
            
            SalesBarLabels = data.Select(d => d.Date).ToArray();
            SalesBarSeries.Clear();
            var gold = System.Windows.Media.Color.FromRgb(184, 134, 11); // gold
            SalesBarSeries.Add(new LiveCharts.Wpf.ColumnSeries
            {
                Title = "Sales",
                Values = new LiveCharts.ChartValues<double>(data.Select(d => d.Value)),
                Fill = new System.Windows.Media.SolidColorBrush(gold),
                DataLabels = true,
                FontSize = 16,
                LabelPoint = point => point.Y.ToString("N0")
            });
            
            // Ensure the chart has the correct DataContext
            SalesBarChart.DataContext = this;
            SalesBarChart.Series = SalesBarSeries;
            SalesBarChart.AxisX.Clear();
            SalesBarChart.AxisX.Add(new LiveCharts.Wpf.Axis { Labels = SalesBarLabels, LabelsRotation = 45, Title = filter });
            SalesBarChart.AxisY.Clear();
            SalesBarChart.AxisY.Add(new LiveCharts.Wpf.Axis { Title = "Sales" });
            
            // Force chart refresh
            SalesBarChart.Update(true, true);
        }

        // Summary data structure
        private class SummaryData
        {
            public double TotalSales { get; set; }
            public double GrossProfit { get; set; }
            public double ProfitMargin { get; set; }
            public string TopVariety { get; set; }
        }
        
        // Enhanced variety profitability data structure for the modal
        public class VarietyProfitabilityData
        {
            public string Variant { get; set; }
            public double TotalSales { get; set; }
            public double TotalCOGS { get; set; }
            public double GrossProfit { get; set; }
            public double ProfitMargin { get; set; }
            public string PerformanceStars { get; set; }
        }

        /// <summary>
        /// Gets the most recent year that has sales data in the database.
        /// Falls back to current year if no data exists.
        /// </summary>
        private int GetMostRecentYearWithData()
        {
            try
            {
                using (var connection = new MySqlConnection(Data.ConnectionString))
                {
                    connection.Open();
                    // Get the most recent year from item table that has data
                    string query = @"
                        SELECT 
                            COALESCE(
                                MAX(CASE WHEN i.Date REGEXP '^[0-9]{4}-[0-9]{2}-[0-9]{2}$' 
                                    THEN YEAR(STR_TO_DATE(i.Date, '%Y-%m-%d'))
                                    ELSE NULL END),
                                MAX(YEAR(STR_TO_DATE(i.Date, '%M %d %Y')))
                            ) as MostRecentYear
                        FROM item i
                        WHERE i.Date IS NOT NULL 
                          AND i.Date != ''
                          AND (
                            (i.Date REGEXP '^[0-9]{4}-[0-9]{2}-[0-9]{2}$' AND YEAR(STR_TO_DATE(i.Date, '%Y-%m-%d')) > 2000)
                            OR
                            (STR_TO_DATE(i.Date, '%M %d %Y') IS NOT NULL AND YEAR(STR_TO_DATE(i.Date, '%M %d %Y')) > 2000)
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
                System.Diagnostics.Debug.WriteLine($"Error getting most recent year: {ex.Message}");
                // Fall back to current year on error
            }
            
            // Default to current year if no data found or error occurred
            return DateTime.Now.Year;
        }

        private SummaryData GetSummaryDataYTD()
        {
            var summary = new SummaryData();
            int year = selectedYear; // Always use selected year (no "All Years" option)
            
            using (var connection = new MySqlConnection(Data.ConnectionString))
            {
                try
                {
                    connection.Open();
                    
                    // Calculate totals directly in SQL - START FROM ITEMS to avoid double-counting
                    // Use subqueries to match each item to ONE rice record (same approach as variety profitability)
                    string summaryQuery = @"
                        SELECT 
                            SUM(i.Price) as TotalSales,
                            SUM(
                                CASE 
                                    WHEN i.Name LIKE '%(Bulk)%' THEN 
                                        -- Bulk: Quantity (in kg) * CostPerKg
                                        -- Use FIFO: oldest inventory first (matches POS system) - no preference for Milled/Purchased
                                        i.Quantity * COALESCE((
                                            SELECT r.CostPerKg 
                                            FROM rice r 
                                            WHERE r.RiceSackName = TRIM(REPLACE(i.Name, ' (Bulk)', ''))
                                              AND (r.Source = 'Milled' OR r.Source = 'Purchased')
                          AND r.CostPerKg > 0
                                              AND (r.LooseRiceKg > 0 OR r.Weight = 0)
                                            ORDER BY STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
                                            LIMIT 1
                                        ), 0)
                                    WHEN i.Name LIKE '%|%' THEN
                                        -- Sack: Quantity (number of sacks) * ItemWeight (kg per sack from item name) * CostPerKg
                                        -- Use item's actual weight, not rice record's weight (handles fallback matches)
                                        -- Use FIFO: oldest inventory first (matches POS system) - no preference for Milled/Purchased
                                        i.Quantity * CAST(TRIM(REPLACE(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', ''), ' ', '')) AS DECIMAL(5,2)) * COALESCE((
                                            SELECT r.CostPerKg 
                                            FROM rice r 
                                            WHERE (
                                                r.RiceSackName = TRIM(SUBSTRING_INDEX(i.Name, '|', 1))
                                                OR r.RiceSackName = TRIM(REPLACE(SUBSTRING_INDEX(i.Name, '|', 1), ' ', ''))
                                            )
                                              AND (
                                                -- Exact weight match (preferred)
                                                ABS(r.Weight - CAST(TRIM(REPLACE(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', ''), ' ', '')) AS DECIMAL(5,2))) < 0.01
                                                OR
                                                -- Fallback: brand match only (use any weight if exact weight not found)
                                                r.Weight > 0
                                              )
                                              AND (r.Source = 'Milled' OR r.Source = 'Purchased')
                                              AND r.CostPerKg > 0
                                              AND r.Weight > 0
                                            ORDER BY 
                                                -- Prefer exact weight matches, then FIFO (oldest first) - no Milled/Purchased preference
                                                CASE WHEN ABS(r.Weight - CAST(TRIM(REPLACE(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', ''), ' ', '')) AS DECIMAL(5,2))) < 0.01 THEN 0 ELSE 1 END,
                                                STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
                                            LIMIT 1
                                        ), 0)
                                    ELSE 
                                        -- Fallback: try to match by name (assume sack format if Weight > 0, bulk if Weight = 0)
                                        i.Quantity * COALESCE((
                                            SELECT 
                                                CASE 
                                                    WHEN r.Weight > 0 THEN r.Weight * r.CostPerKg
                                                    ELSE r.CostPerKg
                                                END
                                            FROM rice r 
                                            WHERE r.RiceSackName = i.Name
                                              AND (r.Source = 'Milled' OR r.Source = 'Purchased')
                                              AND r.CostPerKg > 0
                                            ORDER BY STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
                                            LIMIT 1
                                        ), 0)
                                END
                            ) as TotalCOGS
                        FROM item i
                        WHERE i.Date IS NOT NULL 
                          AND i.Date != ''
                          " + (year > 0 ? @"AND (
                            (i.Date REGEXP '^[0-9]{4}-[0-9]{2}-[0-9]{2}$' AND YEAR(STR_TO_DATE(i.Date, '%Y-%m-%d')) = " + year + @")
                            OR
                            (STR_TO_DATE(i.Date, '%M %d %Y') IS NOT NULL AND YEAR(STR_TO_DATE(i.Date, '%M %d %Y')) = " + year + @")
                          )" : "") + @"
                        ";
                    
                    using (var cmd = new MySqlCommand(summaryQuery, connection))
                        using (var reader = cmd.ExecuteReader())
                        {
                        if (reader.Read())
                        {
                            summary.TotalSales = reader["TotalSales"] != DBNull.Value ? Convert.ToDouble(reader["TotalSales"]) : 0;
                            double totalCOGS = reader["TotalCOGS"] != DBNull.Value ? Convert.ToDouble(reader["TotalCOGS"]) : 0;
            summary.GrossProfit = summary.TotalSales - totalCOGS;
            summary.ProfitMargin = summary.TotalSales > 0 ? (summary.GrossProfit / summary.TotalSales) * 100 : 0;
                        }
                        else
                        {
                            summary.TotalSales = 0;
                            summary.GrossProfit = 0;
                            summary.ProfitMargin = 0;
                        }
                    }
                    
                    // Get top variety in separate query for simplicity
                    string topVarietyQuery = @"
                        SELECT i.Name, SUM(i.Price) as TotalPrice
                        FROM item i
                        WHERE i.Date IS NOT NULL 
                          AND i.Date != ''
                          " + (year > 0 ? @"AND (
                            (i.Date REGEXP '^[0-9]{4}-[0-9]{2}-[0-9]{2}$' AND YEAR(STR_TO_DATE(i.Date, '%Y-%m-%d')) = " + year + @")
                            OR
                            (STR_TO_DATE(i.Date, '%M %d %Y') IS NOT NULL AND YEAR(STR_TO_DATE(i.Date, '%M %d %Y')) = " + year + @")
                          )" : "") + @"
                        GROUP BY i.Name
                        ORDER BY TotalPrice DESC
                        LIMIT 1";
                    
                    using (var cmd = new MySqlCommand(topVarietyQuery, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
            {
                            string varietyName = reader["Name"].ToString();
                // Clean up the variety name for better display
                varietyName = varietyName.Replace("Variant", "Variety");
                varietyName = varietyName.Replace(" | ", " ");
                varietyName = varietyName.Replace(" (Bulk)", "");
                
                // Truncate if too long but keep it meaningful
                if (varietyName.Length > 25)
                {
                    varietyName = varietyName.Substring(0, 22) + "...";
                }
                
                summary.TopVariety = varietyName;
            }
            else
            {
                summary.TopVariety = "No data";
            }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error loading summary data: {ex.Message}");
                    summary.TotalSales = 0;
                    summary.GrossProfit = 0;
                    summary.ProfitMargin = 0;
                    summary.TopVariety = "No data";
                }
            }
            
            return summary;
        }

        // Profitability data structure
        private class ProfitabilityData
        {
            public string Date { get; set; }
            public double Sales { get; set; }
            public double COGS { get; set; }
            public double GrossProfit { get; set; }
        }
        

        private List<ProfitabilityData> GetProfitabilityData(string aggregation)
        {
            var resultList = new List<ProfitabilityData>();
            int currentYear = selectedYear; // Always use selected year (no "All Years" option)
            
            using (var connection = new MySqlConnection(Data.ConnectionString))
            {
                try
                {
                    connection.Open();
                    
                    // Get sales data - filter by most recent year with data
                    var salesData = new List<(DateTime Date, double Value)>();
                    string salesQuery = @"
                        SELECT Date, Price 
                        FROM item 
                        WHERE Date IS NOT NULL AND Date != ''
                        " + (currentYear > 0 ? @"AND (
                            (Date REGEXP '^[0-9]{4}-[0-9]{2}-[0-9]{2}$' AND YEAR(STR_TO_DATE(Date, '%Y-%m-%d')) = " + currentYear + @")
                            OR
                            (STR_TO_DATE(Date, '%M %d %Y') IS NOT NULL AND YEAR(STR_TO_DATE(Date, '%M %d %Y')) = " + currentYear + @")
                        )" : "") + @"
                        ";
                    using (var cmd = new MySqlCommand(salesQuery, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string dateStr = reader["Date"].ToString();
                            double price = reader["Price"] != DBNull.Value ? Convert.ToDouble(reader["Price"]) : 0;
                            
                            var dt = ParseDateString(dateStr);
                            if (dt.HasValue && dt.Value.Year == currentYear)
                            {
                                salesData.Add((dt.Value, price));
                            }
                        }
                    }

                    // ENHANCED: Get real COGS data from rice production costs - calculate per item for accuracy
                    // Use FIFO matching like other queries
                    var cogsData = new List<(DateTime Date, double Value)>();
                    string cogsQuery = @"
                        SELECT 
                            i.Date,
                            CASE 
                                WHEN i.Name LIKE '%(Bulk)%' THEN 
                                    i.Quantity * COALESCE((
                                        SELECT r.CostPerKg 
                                        FROM rice r 
                                        WHERE r.RiceSackName = TRIM(REPLACE(i.Name, ' (Bulk)', ''))
                                          AND (r.Source = 'Milled' OR r.Source = 'Purchased')
                          AND r.CostPerKg > 0
                                          AND (r.LooseRiceKg > 0 OR r.Weight = 0)
                                        ORDER BY STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
                                        LIMIT 1
                                    ), 0)
                                WHEN i.Name LIKE '%|%' THEN
                                    i.Quantity * CAST(TRIM(REPLACE(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', ''), ' ', '')) AS DECIMAL(5,2)) * COALESCE((
                                        SELECT r.CostPerKg 
                                        FROM rice r 
                                        WHERE (
                                            r.RiceSackName = TRIM(SUBSTRING_INDEX(i.Name, '|', 1))
                                            OR r.RiceSackName = TRIM(REPLACE(SUBSTRING_INDEX(i.Name, '|', 1), ' ', ''))
                                        )
                                          AND (
                                            ABS(r.Weight - CAST(TRIM(REPLACE(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', ''), ' ', '')) AS DECIMAL(5,2))) < 0.01
                                            OR r.Weight > 0
                                          )
                                          AND (r.Source = 'Milled' OR r.Source = 'Purchased')
                                          AND r.CostPerKg > 0
                                          AND r.Weight > 0
                                        ORDER BY 
                                            CASE WHEN ABS(r.Weight - CAST(TRIM(REPLACE(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', ''), ' ', '')) AS DECIMAL(5,2))) < 0.01 THEN 0 ELSE 1 END,
                                            STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
                                        LIMIT 1
                                    ), 0)
                                ELSE 
                                    i.Quantity * COALESCE((
                                        SELECT 
                                            CASE 
                                                WHEN r.Weight > 0 THEN r.Weight * r.CostPerKg
                                                ELSE r.CostPerKg
                                            END
                                        FROM rice r 
                                        WHERE r.RiceSackName = i.Name
                                          AND (r.Source = 'Milled' OR r.Source = 'Purchased')
                                          AND r.CostPerKg > 0
                                        ORDER BY STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
                                        LIMIT 1
                                    ), 0)
                            END as ItemCOGS,
                            CASE 
                                WHEN i.Date REGEXP '^[0-9]{4}-[0-9]{2}-[0-9]{2}$' THEN YEAR(STR_TO_DATE(i.Date, '%Y-%m-%d'))
                                ELSE YEAR(STR_TO_DATE(i.Date, '%M %d %Y'))
                            END as SaleYear
                        FROM item i
                        WHERE (
                            (i.Date REGEXP '^[0-9]{4}-[0-9]{2}-[0-9]{2}$' AND YEAR(STR_TO_DATE(i.Date, '%Y-%m-%d')) = " + currentYear + @")
                            OR
                            (STR_TO_DATE(i.Date, '%M %d %Y') IS NOT NULL AND YEAR(STR_TO_DATE(i.Date, '%M %d %Y')) = " + currentYear + @")
                        )";
                    using (var cmd = new MySqlCommand(cogsQuery, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string dateStr = reader["Date"].ToString();
                            double itemCOGS = reader["ItemCOGS"] != DBNull.Value ? Convert.ToDouble(reader["ItemCOGS"]) : 0;
                            
                            var dt = ParseDateString(dateStr);
                            if (dt.HasValue && dt.Value.Year == currentYear)
                            {
                                cogsData.Add((dt.Value, itemCOGS));
                            }
                        }
                    }

                    // Aggregate data based on filter
                    if (aggregation == "Monthly")
                    {
                        // Show ALL months in the selected year, sorted chronologically
                        var salesGrouped = salesData
                            .Where(x => x.Date.Year == currentYear)
                            .GroupBy(x => new { x.Date.Year, x.Date.Month })
                            .Select(g => new {
                                DateKey = new DateTime(g.Key.Year, g.Key.Month, 1),
                                Date = new DateTime(g.Key.Year, g.Key.Month, 1).ToString("MMMM yyyy"),
                                Value = g.Sum(x => x.Value)
                            })
                            .OrderBy(g => g.DateKey) // Sort chronologically
                            .ToList();
                        
                        var cogsGrouped = cogsData
                            .Where(x => x.Date.Year == currentYear)
                            .GroupBy(x => new { x.Date.Year, x.Date.Month })
                            .Select(g => new {
                                DateKey = new DateTime(g.Key.Year, g.Key.Month, 1),
                                Date = new DateTime(g.Key.Year, g.Key.Month, 1).ToString("MMMM yyyy"),
                                Value = g.Sum(x => x.Value)
                            })
                            .OrderBy(g => g.DateKey) // Sort chronologically
                            .ToList();
                        
                        // Combine sales and COGS data - sort chronologically by DateKey
                        // Create a dictionary to map date strings to their DateKey for proper sorting
                        var dateKeyMap = new Dictionary<string, DateTime>();
                        foreach (var s in salesGrouped)
                        {
                            if (!dateKeyMap.ContainsKey(s.Date) || dateKeyMap[s.Date] > s.DateKey)
                                dateKeyMap[s.Date] = s.DateKey;
                        }
                        foreach (var c in cogsGrouped)
                        {
                            if (!dateKeyMap.ContainsKey(c.Date) || dateKeyMap[c.Date] > c.DateKey)
                                dateKeyMap[c.Date] = c.DateKey;
                        }
                        
                        // Get all unique dates and sort by DateKey
                        var allDates = dateKeyMap
                            .OrderBy(kvp => kvp.Value) // Sort chronologically by actual date
                            .Select(kvp => kvp.Key)
                            .ToList();
                        
                        foreach (var date in allDates)
                        {
                            var sales = salesGrouped.FirstOrDefault(s => s.Date == date)?.Value ?? 0;
                            var cogs = cogsGrouped.FirstOrDefault(c => c.Date == date)?.Value ?? 0;
                            resultList.Add(new ProfitabilityData
                            {
                                Date = date,
                                Sales = sales,
                                COGS = cogs,
                                GrossProfit = sales - cogs
                            });
                        }
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Error loading profitability data: {ex.Message}");
                    MessageBox.Show($"Error loading profitability data: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            
            return resultList;
        }

        // Real data methods (moved from HomePage)
        private List<(string Date, double Value)> GetSalesTrendData(string aggregation)
        {
            var rawList = new List<(DateTime Date, double Value)>();
            using (var connection = new MySqlConnection(Data.ConnectionString))
            {
                try
                {
                    connection.Open();
                    int currentYear = selectedYear; // Always use selected year (no "All Years" option)
                    // Filter by selected year
                    string query = @"
                        SELECT Date, Price 
                        FROM item 
                        WHERE Date IS NOT NULL AND Date != ''
                        AND (
                            (Date REGEXP '^[0-9]{4}-[0-9]{2}-[0-9]{2}$' AND YEAR(STR_TO_DATE(Date, '%Y-%m-%d')) = " + currentYear + @")
                            OR
                            (STR_TO_DATE(Date, '%M %d %Y') IS NOT NULL AND YEAR(STR_TO_DATE(Date, '%M %d %Y')) = " + currentYear + @")
                        )";
                    using (var cmd = new MySqlCommand(query, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string dateStr = reader["Date"].ToString().Trim();
                            double price = reader["Price"] != DBNull.Value ? Convert.ToDouble(reader["Price"]) : 0;
                            
                            // Parse date - handle both formats: "yyyy-MM-dd" (seeded) and "MMMM dd yyyy" (POS)
                            DateTime? dt = ParseDateString(dateStr);
                            
                            if (dt.HasValue && dt.Value.Year == currentYear)
                            {
                                rawList.Add((dt.Value, price));
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Error loading sales trend data: {ex.Message}");
                    MessageBox.Show($"Error loading sales trend data: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            
            var resultList = new List<(string Date, double Value)>();
            if (aggregation == "Daily" || aggregation == "Last 7 Days")
            {
                // For "Last 7 Days", show the last 7 days WITH SALES (not necessarily consecutive)
                // Example: If latest is Dec 31, and there are sales on 31, 25, 20, 19, 18, 15, 11
                // (but no sales on 12, 13, 14), show those 7 days with sales
                if (aggregation == "Last 7 Days")
                {
                    if (rawList.Any())
                    {
                        // Get unique dates with sales, order by date descending, take top 7, then order ascending for display
                        var last7Days = rawList
                            .GroupBy(x => x.Date.Date)
                            .OrderByDescending(g => g.Key) // Most recent first
                            .Take(7) // Get last 7 days with sales
                            .OrderBy(g => g.Key) // Sort ascending for display
                            .Select(g => (g.Key.ToString("MMM dd"), g.Sum(x => x.Value)));
                        resultList = last7Days.ToList();
                    }
                }
                else
                {
                    // Show all daily data for current year
                var grouped = rawList.GroupBy(x => x.Date.Date)
                    .OrderBy(g => g.Key)
                    .Select(g => (g.Key.ToString("MMMM dd, yyyy"), g.Sum(x => x.Value)));
                resultList = grouped.ToList();
                }
            }
            else if (aggregation == "Monthly")
            {
                // Show ALL months in the selected year, sorted chronologically (January to December)
                int year = selectedYear;
                var grouped = rawList
                    .Where(x => x.Date.Year == year)
                    .GroupBy(x => new { x.Date.Year, x.Date.Month })
                    .Select(g => new { 
                        Month = g.Key.Month, 
                        Year = g.Key.Year,
                        DateKey = new DateTime(g.Key.Year, g.Key.Month, 1),
                        Value = g.Sum(x => x.Value)
                    })
                    .OrderBy(g => g.DateKey) // Sort by date chronologically
                    .Select(g => (g.DateKey.ToString("MMMM yyyy"), g.Value));
                resultList = grouped.ToList();
            }
            else if (aggregation == "Yearly")
            {
                // Show ALL years in the data for comparison (2024, 2025, etc.)
                var grouped = rawList
                    .GroupBy(x => x.Date.Year)
                    .OrderBy(g => g.Key) // Sort chronologically (2024, 2025, etc.)
                    .Select(g => (g.Key.ToString(), g.Sum(x => x.Value)));
                resultList = grouped.ToList();
            }
            else // fallback
            {
                resultList = rawList.GroupBy(x => x.Date.Date)
                    .OrderBy(g => g.Key)
                    .Select(g => (g.Key.ToString("MMMM dd, yyyy"), g.Sum(x => x.Value))).ToList();
            }
            return resultList;
        }

        private List<(string Label, double Value)> GetTopSellingVariantsData(int year)
        {
            var dataList = new List<(string Label, double Value)>();
            using (var connection = new MySqlConnection(Data.ConnectionString))
            {
                try
                {
                    connection.Open();
                    // Filter by selected year
                    string query = @"
                        SELECT Name, SUM(Price) as TotalSales 
                        FROM item 
                        WHERE Date IS NOT NULL AND Date != ''
                        AND (
                            (Date REGEXP '^[0-9]{4}-[0-9]{2}-[0-9]{2}$' AND YEAR(STR_TO_DATE(Date, '%Y-%m-%d')) = " + year + @")
                            OR
                            (STR_TO_DATE(Date, '%M %d %Y') IS NOT NULL AND YEAR(STR_TO_DATE(Date, '%M %d %Y')) = " + year + @")
                        )
                        GROUP BY Name 
                        ORDER BY TotalSales DESC";
                    using (var cmd = new MySqlCommand(query, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string variant = reader["Name"].ToString();
                            double totalSales = reader["TotalSales"] != DBNull.Value ? Convert.ToDouble(reader["TotalSales"]) : 0;
                            dataList.Add((variant, totalSales));
                        }
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Error loading top selling variants: {ex.Message}");
                    MessageBox.Show($"Error loading top selling variants: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            return dataList;
        }

        private List<(string Date, double Value)> GetSalesBarData(string filter)
        {
            var rawList = new List<(DateTime Date, double Value)>();
            int currentYear = selectedYear; // Always use selected year (no "All Years" option)
            using (var connection = new MySqlConnection(Data.ConnectionString))
            {
                try
                {
                    connection.Open();
                    // Filter by selected year
                    string query = @"
                        SELECT Date, Price 
                        FROM item 
                        WHERE Date IS NOT NULL AND Date != ''
                        AND (
                            (Date REGEXP '^[0-9]{4}-[0-9]{2}-[0-9]{2}$' AND YEAR(STR_TO_DATE(Date, '%Y-%m-%d')) = " + currentYear + @")
                            OR
                            (STR_TO_DATE(Date, '%M %d %Y') IS NOT NULL AND YEAR(STR_TO_DATE(Date, '%M %d %Y')) = " + currentYear + @")
                        )";
                    using (var cmd = new MySqlCommand(query, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string dateStr = reader["Date"].ToString().Trim();
                            double price = reader["Price"] != DBNull.Value ? Convert.ToDouble(reader["Price"]) : 0;
                            
                            // Parse date using helper method
                            DateTime? dt = ParseDateString(dateStr);
                            
                            if (dt.HasValue && (currentYear == 0 || dt.Value.Year == currentYear))
                            {
                                rawList.Add((dt.Value, price));
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Error loading sales bar data: {ex.Message}");
                    MessageBox.Show($"Error loading sales bar data: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            var resultList = new List<(string Date, double Value)>();
            if (filter == "Last 7 Days")
            {
                // Get last 7 days WITH SALES (not necessarily consecutive)
                // Example: If latest is Dec 31, and there are sales on 31, 25, 20, 19, 18, 15, 11
                // (but no sales on 12, 13, 14), show those 7 days with sales
                if (rawList.Any())
                {
                    // Get unique dates with sales, order by date descending, take top 7, then order ascending for display
                    var grouped = rawList
                        .GroupBy(x => x.Date.Date)
                        .OrderByDescending(g => g.Key) // Most recent first
                        .Take(7) // Get last 7 days with sales
                        .OrderBy(g => g.Key) // Sort ascending for display
                    .Select(g => (g.Key.ToString("MMM dd"), g.Sum(x => x.Value)));
                resultList = grouped.ToList();
                }
            }
            else if (filter == "Monthly")
            {
                // Show ALL months in the most recent year with data, sorted chronologically (January to December)
                var year = currentYear;
                var grouped = rawList
                    .Where(x => x.Date.Year == year)
                    .GroupBy(x => x.Date.Month)
                    .Select(g => new { 
                        Month = g.Key, 
                        DateKey = new DateTime(year, g.Key, 1),
                        Value = g.Sum(x => x.Value)
                    })
                    .OrderBy(g => g.DateKey) // Sort by date chronologically
                    .Select(g => (g.DateKey.ToString("MMMM"), g.Value));
                resultList = grouped.ToList();
            }
            return resultList;
        }

        private List<(string Label, double Value)> GetTopSellingVariantsDataFiltered(string filter)
        {
            var dataList = new List<(string Label, double Value)>();
            using (var connection = new MySqlConnection(Data.ConnectionString))
            {
                try
                {
                    connection.Open();
                    string query = "SELECT Name, Price, Date FROM item";
                    using (var cmd = new MySqlCommand(query, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        var now = DateTime.Now;
                        var last7 = now.AddDays(-6); // inclusive of today
                        var year = now.Year;
                        var month = now.Month;
                        var tempList = new List<(string Name, double Price, DateTime Date)>();
                        while (reader.Read())
                        {
                            string name = reader["Name"].ToString();
                            double price = reader["Price"] != DBNull.Value ? Convert.ToDouble(reader["Price"]) : 0;
                            string dateStr = reader["Date"].ToString();
                            
                            var dt = ParseDateString(dateStr);
                            if (dt.HasValue)
                            {
                                tempList.Add((name, price, dt.Value));
                            }
                        }
                        IEnumerable<IGrouping<string, (string Name, double Price, DateTime Date)>> grouped;
                        // For top selling varieties, we want to show all-time data regardless of filter
                        // Group by BRAND NAME (not full item name) to combine different sack sizes
                        // Extract brand name: "Jasmine | 25kg" -> "Jasmine", "Jasmine (Bulk)" -> "Jasmine"
                        grouped = tempList.GroupBy(x => {
                            string name = x.Name;
                            // Remove "(Bulk)" suffix
                            if (name.Contains("(Bulk)"))
                                name = name.Replace(" (Bulk)", "").Trim();
                            // Extract brand name from "Brand | 25kg" format
                            if (name.Contains("|"))
                                name = name.Split('|')[0].Trim();
                            return name;
                        });
                        foreach (var g in grouped)
                        {
                            dataList.Add((g.Key, g.Sum(x => x.Price)));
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
        
        /// <summary>
        /// Gets brand profitability data showing which brands are most profitable (grouped by RiceSackName)
        /// </summary>
        private List<VarietyProfitabilityData> GetVarietyProfitabilityData(string filter)
        {
            var resultList = new List<VarietyProfitabilityData>();
            
            using (var connection = new MySqlConnection(Data.ConnectionString))
            {
                try
                {
                    connection.Open();
                    
                    // Get date filter based on filter parameter (e.g., "All Time", "This Year", etc.)
                    string dateFilter = GetDateFilterForVariety(filter);
                    
                    // Get brand profitability data - START FROM ITEMS to avoid double-counting
                    // Groups by RiceSackName (brand name) rather than Variant code
                    // Calculate COGS per item using subquery to ensure ONE match per item
                    // Handle both date formats: 'YYYY-MM-DD' and 'Month Day Year'
                    string query = @"
                        SELECT 
                            TRIM(
                                CASE 
                                    WHEN i.Name LIKE '%(Bulk)%' THEN REPLACE(i.Name, ' (Bulk)', '')
                                    WHEN i.Name LIKE '%|%' THEN SUBSTRING_INDEX(i.Name, '|', 1)
                                    ELSE i.Name
                                END
                            ) as Variant,
                            COALESCE((
                                SELECT r.Variant 
                        FROM rice r
                                WHERE (
                                    (i.Name LIKE '%(Bulk)%' AND r.RiceSackName = TRIM(REPLACE(i.Name, ' (Bulk)', '')) AND (r.LooseRiceKg > 0 OR r.Weight = 0))
                                    OR
                                    (i.Name LIKE '%|%' AND (
                                        r.RiceSackName = TRIM(SUBSTRING_INDEX(i.Name, '|', 1))
                                        OR r.RiceSackName = TRIM(REPLACE(SUBSTRING_INDEX(i.Name, '|', 1), ' ', ''))
                                    ) AND r.Weight > 0)
                                    OR
                                    (r.RiceSackName = i.Name AND r.Weight > 0)
                                )
                                AND r.Source = 'Milled'
                          AND r.CostPerKg > 0
                                ORDER BY r.Date DESC
                                LIMIT 1
                            ), '') as VariantCode,
                            -- Only count sales where the oldest matching batch (FIFO) is Milled
                            -- This ensures we only show production profitability (Milled rice sales)
                            SUM(
                                CASE 
                                    WHEN i.Name LIKE '%(Bulk)%' THEN 
                                        -- Check if oldest batch is Milled
                                        CASE WHEN (
                                            SELECT r.Source 
                                            FROM rice r 
                                            WHERE r.RiceSackName = TRIM(REPLACE(i.Name, ' (Bulk)', ''))
                                              AND (r.Source = 'Milled' OR r.Source = 'Purchased')
                                              AND r.CostPerKg > 0
                                              AND (r.LooseRiceKg > 0 OR r.Weight = 0)
                                            ORDER BY STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
                                            LIMIT 1
                                        ) = 'Milled' THEN i.Price ELSE 0 END
                                    WHEN i.Name LIKE '%|%' THEN
                                        -- Check if oldest batch is Milled
                                        CASE WHEN (
                                            SELECT r.Source 
                                            FROM rice r 
                                            WHERE (
                                                r.RiceSackName = TRIM(SUBSTRING_INDEX(i.Name, '|', 1))
                                                OR r.RiceSackName = TRIM(REPLACE(SUBSTRING_INDEX(i.Name, '|', 1), ' ', ''))
                                            )
                                              AND (
                                                ABS(r.Weight - CAST(TRIM(REPLACE(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', ''), ' ', '')) AS DECIMAL(5,2))) < 0.01
                                                OR r.Weight > 0
                                              )
                                              AND (r.Source = 'Milled' OR r.Source = 'Purchased')
                                              AND r.CostPerKg > 0
                                              AND r.Weight > 0
                                            ORDER BY 
                                                CASE WHEN ABS(r.Weight - CAST(TRIM(REPLACE(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', ''), ' ', '')) AS DECIMAL(5,2))) < 0.01 THEN 0 ELSE 1 END,
                                                STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
                                            LIMIT 1
                                        ) = 'Milled' THEN i.Price ELSE 0 END
                                    ELSE 
                                        -- Check if oldest batch is Milled
                                        CASE WHEN (
                                            SELECT r.Source 
                                            FROM rice r 
                                            WHERE r.RiceSackName = i.Name
                                              AND (r.Source = 'Milled' OR r.Source = 'Purchased')
                                              AND r.CostPerKg > 0
                                            ORDER BY STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
                                            LIMIT 1
                                        ) = 'Milled' THEN i.Price ELSE 0 END
                                END
                            ) as TotalSales,
                            SUM(
                                CASE 
                                    WHEN i.Name LIKE '%(Bulk)%' THEN 
                                        -- Bulk: Quantity (in kg) * CostPerKg (Milled only for brand profitability)
                                        -- Only count if oldest batch is Milled
                                        CASE WHEN (
                                            SELECT r.Source 
                                            FROM rice r 
                                            WHERE r.RiceSackName = TRIM(REPLACE(i.Name, ' (Bulk)', ''))
                                              AND (r.Source = 'Milled' OR r.Source = 'Purchased')
                                              AND r.CostPerKg > 0
                                              AND (r.LooseRiceKg > 0 OR r.Weight = 0)
                                            ORDER BY STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
                                            LIMIT 1
                                        ) = 'Milled' THEN
                                            i.Quantity * COALESCE((
                                                SELECT r.CostPerKg 
                                                FROM rice r 
                                                WHERE r.RiceSackName = TRIM(REPLACE(i.Name, ' (Bulk)', ''))
                                                  AND r.Source = 'Milled'
                                                  AND r.CostPerKg > 0
                                                  AND (r.LooseRiceKg > 0 OR r.Weight = 0)
                                                ORDER BY STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
                                                LIMIT 1
                                            ), 0)
                                        ELSE 0
                                        END
                                    WHEN i.Name LIKE '%|%' THEN
                                        -- Sack: Quantity (number of sacks) * ItemWeight (kg per sack from item name) * CostPerKg (Milled only)
                                        -- Use item's actual weight, not rice record's weight (handles fallback matches)
                                        -- Use FIFO: oldest inventory first (matches POS system)
                                        -- Only count if oldest batch is Milled
                                        CASE WHEN (
                                            SELECT r.Source 
                                            FROM rice r 
                                            WHERE (
                                                r.RiceSackName = TRIM(SUBSTRING_INDEX(i.Name, '|', 1))
                                                OR r.RiceSackName = TRIM(REPLACE(SUBSTRING_INDEX(i.Name, '|', 1), ' ', ''))
                                            )
                                              AND (
                                                ABS(r.Weight - CAST(TRIM(REPLACE(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', ''), ' ', '')) AS DECIMAL(5,2))) < 0.01
                                                OR r.Weight > 0
                                              )
                                              AND (r.Source = 'Milled' OR r.Source = 'Purchased')
                                              AND r.CostPerKg > 0
                                              AND r.Weight > 0
                                            ORDER BY 
                                                CASE WHEN ABS(r.Weight - CAST(TRIM(REPLACE(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', ''), ' ', '')) AS DECIMAL(5,2))) < 0.01 THEN 0 ELSE 1 END,
                                                STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
                                            LIMIT 1
                                        ) = 'Milled' THEN
                                            i.Quantity * CAST(TRIM(REPLACE(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', ''), ' ', '')) AS DECIMAL(5,2)) * COALESCE((
                                                SELECT r.CostPerKg 
                                                FROM rice r 
                                                WHERE (
                                                    r.RiceSackName = TRIM(SUBSTRING_INDEX(i.Name, '|', 1))
                                                    OR r.RiceSackName = TRIM(REPLACE(SUBSTRING_INDEX(i.Name, '|', 1), ' ', ''))
                                                )
                                                  AND (
                                                    ABS(r.Weight - CAST(TRIM(REPLACE(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', ''), ' ', '')) AS DECIMAL(5,2))) < 0.01
                                                    OR r.Weight > 0
                                                  )
                                                  AND r.Source = 'Milled'
                                                  AND r.CostPerKg > 0
                                                  AND r.Weight > 0
                                                ORDER BY 
                                                    CASE WHEN ABS(r.Weight - CAST(TRIM(REPLACE(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', ''), ' ', '')) AS DECIMAL(5,2))) < 0.01 THEN 0 ELSE 1 END,
                                                    STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
                                                LIMIT 1
                                            ), 0)
                                        ELSE 0
                                        END
                                    ELSE 
                                        -- Fallback: try to match by name (assume sack format if Weight > 0, bulk if Weight = 0)
                                        -- Only count if oldest batch is Milled
                                        CASE WHEN (
                                            SELECT r.Source 
                                            FROM rice r 
                                            WHERE r.RiceSackName = i.Name
                                              AND (r.Source = 'Milled' OR r.Source = 'Purchased')
                                              AND r.CostPerKg > 0
                                            ORDER BY STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
                                            LIMIT 1
                                        ) = 'Milled' THEN
                                            i.Quantity * COALESCE((
                                                SELECT 
                                                    CASE 
                                                        WHEN r.Weight > 0 THEN r.Weight * r.CostPerKg
                                                        ELSE r.CostPerKg
                                                    END
                                                FROM rice r 
                                                WHERE r.RiceSackName = i.Name
                                                  AND r.Source = 'Milled'
                                                  AND r.CostPerKg > 0
                                                ORDER BY STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
                                                LIMIT 1
                                            ), 0)
                                        ELSE 0
                                        END
                                END
                            ) as TotalCOGS
                        FROM item i
                        WHERE i.Date IS NOT NULL 
                          AND i.Date != ''
                          AND (" + dateFilter + @")
                        GROUP BY Variant, VariantCode
                        HAVING SUM(i.Price) > 0
                        ORDER BY SUM(i.Price) DESC";
                    
                    using (var cmd = new MySqlCommand(query, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var variant = reader["Variant"].ToString(); // This is RiceSackName (brand name)
                            var variantCode = reader["VariantCode"] != DBNull.Value ? reader["VariantCode"].ToString() : "";
                            var totalSales = reader["TotalSales"] != DBNull.Value ? Convert.ToDouble(reader["TotalSales"]) : 0;
                            var totalCOGS = reader["TotalCOGS"] != DBNull.Value ? Convert.ToDouble(reader["TotalCOGS"]) : 0;
                            var grossProfit = totalSales - totalCOGS; // Calculate profit from sales minus COGS
                            var profitMargin = totalSales > 0 ? (grossProfit / totalSales) * 100 : 0;
                            
                            // Display format: "Jasmine (Rc 160)" or just "Jasmine" if no variant code
                            var displayName = !string.IsNullOrWhiteSpace(variantCode) && variantCode != variant 
                                ? $"{variant} ({variantCode})" 
                                : variant;
                            
                            resultList.Add(new VarietyProfitabilityData
                            {
                                Variant = displayName,
                                TotalSales = totalSales,
                                TotalCOGS = totalCOGS,
                                GrossProfit = grossProfit,
                                ProfitMargin = profitMargin
                            });
                        }
                    }
                    
                    // Sort by gross profit (descending) since we can't do it in SQL with aliases
                    resultList = resultList.OrderByDescending(x => x.GrossProfit).ToList();
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Error loading brand profitability data: {ex.Message}");
                    MessageBox.Show($"Error loading brand profitability data: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            
            return resultList;
        }
        
        /// <summary>
        /// Helper method to get date filter for variety profitability
        /// Handles both date formats: 'YYYY-MM-DD' and 'Month Day Year'
        /// </summary>
        private string GetDateFilterForVariety(string filter)
        {
            switch (filter)
            {
                case "Last 7 Days":
                    return @"(
                        (i.Date REGEXP '^[0-9]{4}-[0-9]{2}-[0-9]{2}$' AND STR_TO_DATE(i.Date, '%Y-%m-%d') >= DATE_SUB(CURDATE(), INTERVAL 7 DAY))
                        OR
                        (STR_TO_DATE(i.Date, '%M %d %Y') IS NOT NULL AND STR_TO_DATE(i.Date, '%M %d %Y') >= DATE_SUB(CURDATE(), INTERVAL 7 DAY))
                    )";
                case "This Month":
                    return @"(
                        (i.Date REGEXP '^[0-9]{4}-[0-9]{2}-[0-9]{2}$' AND YEAR(STR_TO_DATE(i.Date, '%Y-%m-%d')) = YEAR(CURDATE()) AND MONTH(STR_TO_DATE(i.Date, '%Y-%m-%d')) = MONTH(CURDATE()))
                        OR
                        (STR_TO_DATE(i.Date, '%M %d %Y') IS NOT NULL AND YEAR(STR_TO_DATE(i.Date, '%M %d %Y')) = YEAR(CURDATE()) AND MONTH(STR_TO_DATE(i.Date, '%M %d %Y')) = MONTH(CURDATE()))
                    )";
                case "This Year":
                    return @"(
                        (i.Date REGEXP '^[0-9]{4}-[0-9]{2}-[0-9]{2}$' AND YEAR(STR_TO_DATE(i.Date, '%Y-%m-%d')) = YEAR(CURDATE()))
                        OR
                        (STR_TO_DATE(i.Date, '%M %d %Y') IS NOT NULL AND YEAR(STR_TO_DATE(i.Date, '%M %d %Y')) = YEAR(CURDATE()))
                    )";
                case "All Time":
                    return "1=1"; // All time - no date filtering
                default:
                    return @"(
                        (i.Date REGEXP '^[0-9]{4}-[0-9]{2}-[0-9]{2}$' AND YEAR(STR_TO_DATE(i.Date, '%Y-%m-%d')) = YEAR(CURDATE()))
                        OR
                        (STR_TO_DATE(i.Date, '%M %d %Y') IS NOT NULL AND YEAR(STR_TO_DATE(i.Date, '%M %d %Y')) = YEAR(CURDATE()))
                    )"; // Default to this year
            }
        }
        
        /// <summary>
        /// Adds refresh functionality to the analytics page
        /// </summary>
        private void AddRefreshFunctionality()
        {
            // Add a refresh method that can be called when needed
            // This helps with debugging and data updates
        }
        
        /// <summary>
        /// Refreshes all charts and data
        /// </summary>
        public void RefreshAllData()
        {
            try
            {
                LoadSummaryData();
                LoadSalesBar("Last 7 Days");
                LoadSalesTrend("Last 7 Days");
                LoadProfitabilityAnalysis("Monthly");
                LoadTopSellingVarieties(selectedYear.ToString());
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error refreshing data: {ex.Message}", "Refresh Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
        
        /// <summary>
        /// Debug method to show sales discrepancy between dashboard and variety profitability
        /// </summary>
        private void ShowSalesDiscrepancyDebug()
        {
            using (var connection = new MySqlConnection(Data.ConnectionString))
            {
                try
                {
                    connection.Open();
                    
                    string debugReport = "SALES DISCREPANCY DEBUG REPORT\n";
                    debugReport += "=".PadRight(40, '=') + "\n\n";
                    
                    // Query 1: Dashboard method (simple)
                    string dashboardQuery = "SELECT SUM(Price) as TotalSales FROM item";
                    using (var cmd = new MySqlCommand(dashboardQuery, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            double dashboardTotal = reader["TotalSales"] != DBNull.Value ? Convert.ToDouble(reader["TotalSales"]) : 0;
                            debugReport += $"1. DASHBOARD METHOD (Simple):\n";
                            debugReport += $"   Query: SELECT SUM(Price) FROM item\n";
                            debugReport += $"   Result: ₱{dashboardTotal:N0}\n\n";
                        }
                    }
                    
                    // Query 2: Variety profitability method (with JOIN)
                    string varietyQuery = @"
                        SELECT SUM(i.Price) as TotalSales
                        FROM rice r
                        JOIN item i ON i.Name LIKE CONCAT('%', r.RiceSackName, '%')
                        WHERE r.Source = 'Milled' AND r.CostPerKg > 0";
                    
                    using (var cmd = new MySqlCommand(varietyQuery, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            double varietyTotal = reader["TotalSales"] != DBNull.Value ? Convert.ToDouble(reader["TotalSales"]) : 0;
                            debugReport += $"2. VARIETY PROFITABILITY METHOD (With JOIN):\n";
                            debugReport += $"   Query: JOIN rice and item tables\n";
                            debugReport += $"   Result: ₱{varietyTotal:N0}\n\n";
                        }
                    }
                    
                    // Query 3: Show the difference
                    string differenceQuery = @"
                        SELECT 
                            (SELECT COUNT(*) FROM item) as TotalItemRecords,
                            (SELECT COUNT(*) FROM rice WHERE Source = 'Milled' AND CostPerKg > 0) as MilledRiceRecords,
                            (SELECT COUNT(DISTINCT i.ID) 
                             FROM item i 
                             JOIN rice r ON i.Name LIKE CONCAT('%', r.RiceSackName, '%')
                             WHERE r.Source = 'Milled' AND r.CostPerKg > 0) as MatchedItemRecords";
                    
                    using (var cmd = new MySqlCommand(differenceQuery, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            int totalItems = reader["TotalItemRecords"] != DBNull.Value ? Convert.ToInt32(reader["TotalItemRecords"]) : 0;
                            int milledRice = reader["MilledRiceRecords"] != DBNull.Value ? Convert.ToInt32(reader["MilledRiceRecords"]) : 0;
                            int matchedItems = reader["MatchedItemRecords"] != DBNull.Value ? Convert.ToInt32(reader["MatchedItemRecords"]) : 0;
                            
                            debugReport += $"3. RECORD COUNTS:\n";
                            debugReport += $"   Total Item Records: {totalItems}\n";
                            debugReport += $"   Milled Rice Records: {milledRice}\n";
                            debugReport += $"   Matched Item Records: {matchedItems}\n\n";
                        }
                    }
                    
                    debugReport += "💡 EXPLANATION:\n";
                    debugReport += "The dashboard uses ALL sales records.\n";
                    debugReport += "The variety profitability only includes sales that match\n";
                    debugReport += "rice varieties with cost data (milled rice only).\n\n";
                    debugReport += "✅ CORRECT TOTAL: Use the DASHBOARD method (₱2.2M)\n";
                    debugReport += "   as it includes ALL your sales revenue.";
                    
                    MessageBox.Show(debugReport, "Sales Discrepancy Debug", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error in debug: {ex.Message}", "Debug Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
         
         /// <summary>
         /// Gets performance stars based on profit margin
         /// </summary>
         private string GetPerformanceStars(double profitMargin)
         {
             if (profitMargin >= 40) return "⭐⭐⭐⭐⭐"; // Excellent
             if (profitMargin >= 30) return "⭐⭐⭐⭐";   // Very Good
             if (profitMargin >= 20) return "⭐⭐⭐";     // Good
             if (profitMargin >= 10) return "⭐⭐";       // Fair
             if (profitMargin >= 0) return "⭐";         // Poor
             return "❌";                                // Loss
         }
        
        /// <summary>
        /// Parse "MMMM yyyy" format (e.g., "January 2025") for chronological sorting
        /// </summary>
        private DateTime? ParseMonthYear(string dateStr)
        {
            if (string.IsNullOrWhiteSpace(dateStr))
                return null;
            if (DateTime.TryParseExact(dateStr.Trim(), "MMMM yyyy", null, System.Globalization.DateTimeStyles.None, out DateTime result))
                return result;
            if (DateTime.TryParseExact(dateStr.Trim(), "MMM yyyy", null, System.Globalization.DateTimeStyles.None, out DateTime shortResult))
                return shortResult;
            return null;
        }

        /// <summary>
        /// Improved date parsing that handles multiple formats more reliably
        /// </summary>
        private DateTime? ParseDateString(string dateStr)
        {
            if (string.IsNullOrWhiteSpace(dateStr))
                return null;
                
            dateStr = dateStr.Trim();
            
            // Try multiple date formats (including POS format "MMMM dd yyyy" without comma)
            string[] formats = {
                "MMMM dd yyyy",      // POS system format (no comma)
                "MMMM dd, yyyy",     // With comma
                "MMM dd yyyy",       // Short month, no comma
                "MMM dd, yyyy",      // Short month, with comma
                "yyyy-MM-dd",        // Seeded data format
                "yyyy/MM/dd",
                "MM/dd/yyyy",
                "dd/MM/yyyy",
                "yyyyMMdd"
            };
            
            foreach (string format in formats)
            {
                if (DateTime.TryParseExact(dateStr, format, null, System.Globalization.DateTimeStyles.None, out DateTime result))
                {
                    return result;
                }
            }
            
            // Fallback to standard parsing
            if (DateTime.TryParse(dateStr, out DateTime fallbackResult))
            {
                return fallbackResult;
            }
            
            return null;
        }
    }
} 