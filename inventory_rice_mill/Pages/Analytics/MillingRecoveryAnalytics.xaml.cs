using System.Collections.Generic;
using System.Data;
using System.Windows.Controls;
using MySql.Data.MySqlClient;
using System.Windows;
using System;
using LiveCharts;
using LiveCharts.Wpf;
using System.Linq;
using System.Windows.Media;
using Microsoft.Win32;
using System.IO;
using LiveCharts.Configurations;

namespace inventory_rice_mill.Pages.Analytics
{
    public partial class MillingRecoveryAnalytics : Page
    {
        public class RecoveryStats
        {
            public string Variant { get; set; }
            public double AvgRecovery { get; set; }
            public int BatchCount { get; set; }
        }

        public SeriesCollection BarSeriesCollection { get; set; }
        public string[] BarChartLabels { get; set; }
        private List<RecoveryStats> allStats = new List<RecoveryStats>(); // Store all stats for filtering
        private int currentPage = 1;
        private int pageSize = 10;
        private int totalPages = 1;
        private List<RecoveryStats> filteredStats = new List<RecoveryStats>();

        public MillingRecoveryAnalytics()
        {
            InitializeComponent();
            // Permission check for new analytics permission
            if (!SessionManager.HasPermission("milling_recovery_analytics_view"))
            {
                // Navigate back if no permission, no pop-up
                if (NavigationService != null && NavigationService.CanGoBack)
                    NavigationService.GoBack();
                else
                    ((MainWindow)Application.Current.MainWindow).mainFrame.Content = new HomePage();
                return;
            }
            this.DataContext = this;
            this.Loaded += MillingRecoveryAnalytics_Loaded;
        }

        private void MillingRecoveryAnalytics_Loaded(object sender, RoutedEventArgs e)
        {
            if (!SessionManager.HasPermission("data_export") && ExportCsvButton != null)
            {
                ExportCsvButton.Visibility = Visibility.Collapsed;
            }
            LoadRecoveryStats();
            ApplyAllFilters();
            UpdateBarChart();
        }

        private int GetTopNSelection()
        {
            if (TopNComboBox == null || TopNComboBox.SelectedIndex < 0) return 10;
            switch (TopNComboBox.SelectedIndex)
            {
                case 0: return 5;
                case 1: return 10;
                case 2: return 20;
                case 3: return int.MaxValue; // All
                default: return 10;
            }
        }
        private string GetSortBySelection()
        {
            if (SortByComboBox == null || SortByComboBox.SelectedIndex < 0) return "AvgRecovery";
            return SortByComboBox.SelectedIndex == 1 ? "BatchCount" : "AvgRecovery";
        }
        private void UpdateBarChart()
        {
            if (allStats == null) return;
            if (TopNComboBox == null || SortByComboBox == null || RecoveryBarChart == null || RecoveryBarChart.AxisX == null || RecoveryBarChart.AxisX.Count == 0) return;
            var sortBy = GetSortBySelection();
            IEnumerable<RecoveryStats> sorted;
            if (sortBy == "BatchCount")
                sorted = allStats.OrderByDescending(s => s.BatchCount).ThenByDescending(s => s.AvgRecovery);
            else
                sorted = allStats.OrderByDescending(s => s.AvgRecovery).ThenByDescending(s => s.BatchCount);
            int topN = GetTopNSelection();
            var topList = sorted.Take(topN).ToList();
            double otherSum = sorted.Skip(topN).Sum(s => s.AvgRecovery);
            var labels = topList.Select(s => s.Variant).ToList();
            if (topN != int.MaxValue && sorted.Count() > topN && otherSum > 0)
                labels.Add("Other");
            BarChartLabels = labels.ToArray();
            var values = topList.Select(s => s.AvgRecovery).ToList();
            if (topN != int.MaxValue && sorted.Count() > topN && otherSum > 0)
                values.Add(otherSum / (sorted.Count() - topN)); // Average of "Other"

            // Use multiple ColumnSeries for proper spacing and per-bar color
            BarSeriesCollection = new SeriesCollection();
            for (int i = 0; i < values.Count; i++)
            {
                double val = values[i];
                Brush fill;
                if (val >= 65) fill = new SolidColorBrush(Color.FromRgb(56, 142, 60)); // green
                else if (val >= 60) fill = new SolidColorBrush(Color.FromRgb(255, 214, 0)); // yellow
                else fill = new SolidColorBrush(Color.FromRgb(211, 47, 47)); // red
                BarSeriesCollection.Add(new ColumnSeries
                {
                    Title = labels[i],
                    Values = new ChartValues<double> { val },
                    Fill = fill,
                    DataLabels = true,
                    FontSize = 16,
                    LabelPoint = point => val.ToString("N2"), // Only show value
                    MaxColumnWidth = 60, // Thicker bars
                    ColumnPadding = 5    // Less space between bars
                });
            }
            RecoveryBarChart.Series = BarSeriesCollection;
            RecoveryBarChart.AxisX[0].Labels = BarChartLabels;

            // Update the variety legend panel
            if (VarietyLegendPanel != null)
            {
                VarietyLegendPanel.Children.Clear();
                VarietyLegendPanel.Children.Add(new TextBlock {
                    Text = "Variety & Recovery %",
                    FontWeight = FontWeights.Bold,
                    FontSize = 14,
                    Margin = new Thickness(0, 0, 0, 8)
                });
                for (int i = 0; i < labels.Count; i++)
                {
                    // Determine color swatch
                    Brush fill;
                    double val = values[i];
                    if (val >= 65) fill = new SolidColorBrush(Color.FromRgb(56, 142, 60)); // green
                    else if (val >= 60) fill = new SolidColorBrush(Color.FromRgb(255, 214, 0)); // yellow
                    else fill = new SolidColorBrush(Color.FromRgb(211, 47, 47)); // red

                    var rowGrid = new Grid { Margin = new Thickness(0, 0, 0, 4) };
                    rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(22) }); // Color swatch
                    rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); // Variety name
                    rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(50) }); // Recovery %

                    var swatch = new System.Windows.Shapes.Rectangle
                    {
                        Width = 16,
                        Height = 16,
                        Fill = fill,
                        Stroke = Brushes.Gray,
                        StrokeThickness = 1,
                        RadiusX = 3,
                        RadiusY = 3,
                        VerticalAlignment = VerticalAlignment.Center,
                        HorizontalAlignment = HorizontalAlignment.Left
                    };
                    Grid.SetColumn(swatch, 0);
                    rowGrid.Children.Add(swatch);

                    var nameText = new TextBlock
                    {
                        Text = labels[i],
                        FontFamily = new System.Windows.Media.FontFamily("Segoe UI"),
                        FontSize = 13,
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(6, 0, 0, 0)
                    };
                    Grid.SetColumn(nameText, 1);
                    rowGrid.Children.Add(nameText);

                    var percentText = new TextBlock
                    {
                        Text = $"{val:N2}%",
                        FontFamily = new System.Windows.Media.FontFamily("Segoe UI"),
                        FontSize = 13,
                        VerticalAlignment = VerticalAlignment.Center,
                        HorizontalAlignment = HorizontalAlignment.Right
                    };
                    Grid.SetColumn(percentText, 2);
                    rowGrid.Children.Add(percentText);

                    VarietyLegendPanel.Children.Add(rowGrid);
                }
            }
        }
        private void TopNComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateBarChart();
        }
        private void SortByComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateBarChart();
        }

        private void ApplyAllFilters()
        {
            if (allStats == null || VarietySearchBox == null || BatchCountFilterComboBox == null || RecoveryDataGrid == null) return;
            string search = VarietySearchBox.Text?.Trim() ?? string.Empty;
            int minBatch = 0;
            switch (BatchCountFilterComboBox.SelectedIndex)
            {
                case 1: minBatch = 1; break;
                case 2: minBatch = 3; break;
                case 3: minBatch = 5; break;
                case 4: minBatch = 10; break;
                default: minBatch = 0; break;
            }
            double minRecovery = 0, maxRecovery = 100;
            double.TryParse(RecoveryMinBox?.Text, out minRecovery);
            double.TryParse(RecoveryMaxBox?.Text, out maxRecovery);
            if (minRecovery < 0) minRecovery = 0;
            if (maxRecovery > 100) maxRecovery = 100;
            if (string.IsNullOrWhiteSpace(RecoveryMinBox?.Text)) minRecovery = 0;
            if (string.IsNullOrWhiteSpace(RecoveryMaxBox?.Text)) maxRecovery = 100;
            if (minRecovery > maxRecovery) { var t = minRecovery; minRecovery = maxRecovery; maxRecovery = t; }
            filteredStats = allStats.Where(s =>
                (string.IsNullOrEmpty(search) || (s.Variant != null && s.Variant.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0))
                && s.BatchCount >= minBatch
                && s.AvgRecovery >= minRecovery
                && s.AvgRecovery <= maxRecovery
            ).ToList();
            currentPage = 1;
            UpdatePagedRows();
            UpdateActiveFiltersDisplay();
        }

        private void UpdatePagedRows()
        {
            totalPages = (int)Math.Ceiling((double)filteredStats.Count / pageSize);
            if (totalPages == 0) totalPages = 1;
            if (currentPage < 1) currentPage = 1;
            if (currentPage > totalPages) currentPage = totalPages;
            var pagedRows = filteredStats.Skip((currentPage - 1) * pageSize).Take(pageSize).ToList();
            RecoveryDataGrid.ItemsSource = pagedRows;
            if (PaginationTextBlock != null)
                PaginationTextBlock.Text = $"Page {currentPage} of {totalPages}";
            if (PrevPageButton != null)
                PrevPageButton.IsEnabled = currentPage > 1;
            if (NextPageButton != null)
                NextPageButton.IsEnabled = currentPage < totalPages;
        }

        private void UpdateActiveFiltersDisplay()
        {
            if (ActiveFiltersText == null) return;

            var activeFilters = new List<string>();

            // Check variety search
            if (!string.IsNullOrWhiteSpace(VarietySearchBox?.Text))
            {
                activeFilters.Add($"Variety: \"{VarietySearchBox.Text}\"");
            }

            // Check batch count filter
            if (BatchCountFilterComboBox?.SelectedIndex > 0)
            {
                string batchFilter = "";
                switch (BatchCountFilterComboBox.SelectedIndex)
                {
                    case 1:
                        batchFilter = "1+ batches";
                        break;
                    case 2:
                        batchFilter = "3+ batches";
                        break;
                    case 3:
                        batchFilter = "5+ batches";
                        break;
                    case 4:
                        batchFilter = "10+ batches";
                        break;
                    default:
                        batchFilter = "";
                        break;
                }
                if (!string.IsNullOrEmpty(batchFilter))
                {
                    activeFilters.Add($"Batch Count: {batchFilter}");
                }
            }

            // Check recovery range
            bool hasMinRecovery = !string.IsNullOrWhiteSpace(RecoveryMinBox?.Text);
            bool hasMaxRecovery = !string.IsNullOrWhiteSpace(RecoveryMaxBox?.Text);
            if (hasMinRecovery || hasMaxRecovery)
            {
                string recoveryFilter = "";
                if (hasMinRecovery && hasMaxRecovery)
                {
                    recoveryFilter = $"{RecoveryMinBox.Text}% to {RecoveryMaxBox.Text}%";
                }
                else if (hasMinRecovery)
                {
                    recoveryFilter = $">= {RecoveryMinBox.Text}%";
                }
                else if (hasMaxRecovery)
                {
                    recoveryFilter = $"<= {RecoveryMaxBox.Text}%";
                }
                activeFilters.Add($"Recovery: {recoveryFilter}");
            }

            // Update the display
            if (activeFilters.Count == 0)
            {
                ActiveFiltersText.Text = "No filters applied";
            }
            else
            {
                ActiveFiltersText.Text = $"Active filters: {string.Join(", ", activeFilters)}";
            }
        }

        private void GoToPage(int page)
        {
            currentPage = page;
            UpdatePagedRows();
        }

        private void VarietySearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyAllFilters();
        }
        private void BatchCountFilterComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ApplyAllFilters();
        }
        private void RecoveryRangeBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyAllFilters();
        }
        private void ClearFiltersButton_Click(object sender, RoutedEventArgs e)
        {
            VarietySearchBox.Text = string.Empty;
            BatchCountFilterComboBox.SelectedIndex = 0; // Reset to default
            RecoveryMinBox.Text = string.Empty;
            RecoveryMaxBox.Text = string.Empty;
            ApplyAllFilters();
        }

        private void LoadRecoveryStats()
        {
            var stats = new List<RecoveryStats>();
            using (var conn = new MySqlConnection(Data.ConnectionString))
            {
                conn.Open();
                string query = @"SELECT p.Variant, AVG((m.OutputWeight / m.InputWeight) * 100) AS AvgRecovery, COUNT(*) AS BatchCount
                                 FROM milling m
                                 JOIN palay p ON m.PalayID = p.ID
                                 WHERE m.InputWeight > 0 
                                   AND m.OutputWeight > 0 
                                   AND m.OutputWeight <= m.InputWeight
                                   AND (m.OutputWeight / m.InputWeight) <= 1.0
                                 GROUP BY p.Variant
                                 ORDER BY AvgRecovery DESC;";
                using (var cmd = new MySqlCommand(query, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        stats.Add(new RecoveryStats
                        {
                            Variant = reader["Variant"].ToString(),
                            AvgRecovery = reader["AvgRecovery"] != DBNull.Value ? System.Math.Round(double.Parse(reader["AvgRecovery"].ToString()), 2) : 0,
                            BatchCount = reader["BatchCount"] != DBNull.Value ? int.Parse(reader["BatchCount"].ToString()) : 0
                        });
                    }
                }
            }
            allStats = stats; // Save for filtering
            // Do not call ApplyAllFilters() here; it will be called on Loaded
        }

        private void ExportCsvButton_Click(object sender, RoutedEventArgs e)
        {
            if (!SessionManager.HasPermission("data_export"))
            {
                MessageBox.Show("You do not have permission to export data.", "Access Denied", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var stats = filteredStats; // Export all filtered data
            if (stats == null || !stats.Any())
            {
                MessageBox.Show("No data to export.", "Export to CSV", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            var dialog = new SaveFileDialog
            {
                Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
                FileName = "MillingRecoveryAnalytics.csv"
            };
            if (dialog.ShowDialog() == true)
            {
                try
                {
                    using (var writer = new StreamWriter(dialog.FileName))
                    {
                        writer.WriteLine("Variant,AvgRecovery,BatchCount");
                        foreach (var stat in stats)
                        {
                            writer.WriteLine($"{EscapeCsv(stat.Variant)},{stat.AvgRecovery},{stat.BatchCount}");
                        }
                    }
                    MessageBox.Show("Export successful!", "Export to CSV", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (IOException ex)
                {
                    MessageBox.Show($"Error exporting CSV: {ex.Message}", "Export to CSV", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private string EscapeCsv(string value)
        {
            if (value.Contains(",") || value.Contains("\"") || value.Contains("\n"))
            {
                value = value.Replace("\"", "\"\"");
                return $"\"{value}\"";
            }
            return value;
        }

        private void PrevPageButton_Click(object sender, RoutedEventArgs e)
        {
            if (currentPage > 1)
            {
                currentPage--;
                UpdatePagedRows();
            }
        }
        private void NextPageButton_Click(object sender, RoutedEventArgs e)
        {
            if (currentPage < totalPages)
            {
                currentPage++;
                UpdatePagedRows();
            }
        }
    }
} 