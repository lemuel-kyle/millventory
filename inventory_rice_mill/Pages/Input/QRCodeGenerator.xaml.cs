using System;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Imaging;
using ZXing;
using System.Windows.Controls;

namespace inventory_rice_mill.Pages.Input
{
    public partial class QRCodeGenerator : Window
    {
        private string savedQrImagePath = "qrCode.png"; // Path to save the generated QR code image
        private string BatchId, Date, Name, Type, Variant, RiceSackName, Moisture, Quantity, TotalWeight, Price, Contact, Address, SackSize;

        public QRCodeGenerator(string batchId, string date, string name, string type, string variant, string riceSackName, string moisture, string quantity, string sackSize, string price, string contact, string address)
        {
            InitializeComponent();
            BatchId = batchId;
            Date = date;
            Name = name;
            Type = type;
            Variant = variant;
            RiceSackName = riceSackName;
            Moisture = moisture;
            Quantity = quantity;
            SackSize = sackSize;
            Price = price;
            Contact = contact;
            Address = address;
            if (!string.IsNullOrEmpty(batchId) && batchId.Contains("|"))
            {
                // Use the new QR format directly
                LoadQR(batchId);
                return;
            }
            if (InfoPanel != null)
            {
                InfoPanel.Children.Clear();
                bool isPalay = !string.IsNullOrEmpty(Name) || !string.IsNullOrEmpty(Type) || !string.IsNullOrEmpty(Moisture);
                if (isPalay)
                {
                    if (!string.IsNullOrEmpty(BatchId))
                        InfoPanel.Children.Add(new TextBlock { Text = $"Batch ID: {BatchId}", FontWeight = FontWeights.Bold, Margin = new Thickness(0,5,0,0) });
                    if (!string.IsNullOrEmpty(Date))
                        InfoPanel.Children.Add(new TextBlock { Text = $"Date: {Date}" });
                    if (!string.IsNullOrEmpty(Name))
                        InfoPanel.Children.Add(new TextBlock { Text = $"Name: {Name}" });
                    if (!string.IsNullOrEmpty(Type))
                        InfoPanel.Children.Add(new TextBlock { Text = $"Type: {Type}" });
                    if (!string.IsNullOrEmpty(Variant))
                        InfoPanel.Children.Add(new TextBlock { Text = $"Variety: {Variant}" });
                    if (!string.IsNullOrEmpty(Moisture))
                        InfoPanel.Children.Add(new TextBlock { Text = $"Moisture: {Moisture}" });
                    if (!string.IsNullOrEmpty(Quantity))
                        InfoPanel.Children.Add(new TextBlock { Text = $"Quantity (sacks): {Quantity}" });
                    if (!string.IsNullOrEmpty(SackSize))
                        InfoPanel.Children.Add(new TextBlock { Text = $"Total Weight (kg): {SackSize}" });
                    if (!string.IsNullOrEmpty(Price))
                        InfoPanel.Children.Add(new TextBlock { Text = $"Price per kg: {Price}" });
                    if (!string.IsNullOrEmpty(Contact))
                        InfoPanel.Children.Add(new TextBlock { Text = $"Contact: {Contact}" });
                    if (!string.IsNullOrEmpty(Address))
                        InfoPanel.Children.Add(new TextBlock { Text = $"Address: {Address}" });
                    string infoString = "";
                    if (!string.IsNullOrEmpty(BatchId)) infoString += $"Batch ID: {BatchId}\n";
                    if (!string.IsNullOrEmpty(Date)) infoString += $"Date: {Date}\n";
                    if (!string.IsNullOrEmpty(Name)) infoString += $"Name: {Name}\n";
                    if (!string.IsNullOrEmpty(Type)) infoString += $"Type: {Type}\n";
                    if (!string.IsNullOrEmpty(Variant)) infoString += $"Variety: {Variant}\n";
                    if (!string.IsNullOrEmpty(Moisture)) infoString += $"Moisture: {Moisture}\n";
                    if (!string.IsNullOrEmpty(Quantity)) infoString += $"Quantity (sacks): {Quantity}\n";
                    if (!string.IsNullOrEmpty(SackSize)) infoString += $"Total Weight (kg): {SackSize}\n";
                    if (!string.IsNullOrEmpty(Price)) infoString += $"Price per kg: {Price}\n";
                    if (!string.IsNullOrEmpty(Contact)) infoString += $"Contact: {Contact}\n";
                    if (!string.IsNullOrEmpty(Address)) infoString += $"Address: {Address}";
                    LoadQR(infoString);
                }
                else // Rice QR
                {
                    if (!string.IsNullOrEmpty(BatchId))
                        InfoPanel.Children.Add(new TextBlock { Text = $"Batch ID: {BatchId}", FontWeight = FontWeights.Bold, Margin = new Thickness(0,5,0,0) });
                    if (!string.IsNullOrEmpty(Date))
                        InfoPanel.Children.Add(new TextBlock { Text = $"Date: {Date}" });
                    if (!string.IsNullOrEmpty(Variant))
                        InfoPanel.Children.Add(new TextBlock { Text = $"Variety: {Variant}" });
                    if (!string.IsNullOrEmpty(RiceSackName))
                        InfoPanel.Children.Add(new TextBlock { Text = $"Brand Name: {RiceSackName}" });
                    if (!string.IsNullOrEmpty(SackSize))
                        InfoPanel.Children.Add(new TextBlock { Text = $"Sack Size: {SackSize}" });
                    if (!string.IsNullOrEmpty(Price))
                        InfoPanel.Children.Add(new TextBlock { Text = $"Price: {Price}" });
                    // Compose QR content with all details
                    string qrContent = "";
                    if (!string.IsNullOrEmpty(BatchId)) qrContent += $"Batch ID: {BatchId}\n";
                    if (!string.IsNullOrEmpty(Date)) qrContent += $"Date: {Date}\n";
                    if (!string.IsNullOrEmpty(Variant)) qrContent += $"Variety: {Variant}\n";
                    if (!string.IsNullOrEmpty(RiceSackName)) qrContent += $"Brand Name: {RiceSackName}\n";
                    if (!string.IsNullOrEmpty(SackSize)) qrContent += $"Sack Size: {SackSize}\n";
                    if (!string.IsNullOrEmpty(Price)) qrContent += $"Price: {Price}";
                    LoadQR(qrContent);
                }
            }
        }

        public QRCodeGenerator(string ID)
            : this(ID, "", "", "", "", "", "", "", "", "", "", "")
        {
        }

        public void LoadQR(string ID)
        {
            if (!string.IsNullOrEmpty(ID))
            {
                var writer = new BarcodeWriterPixelData
                {
                    Format = BarcodeFormat.QR_CODE,
                    Options = new ZXing.Common.EncodingOptions
                    {
                        Width = 200,
                        Height = 200
                    }
                };
                var pixelData = writer.Write(ID);
                var wb = new WriteableBitmap(
                    pixelData.Width,
                    pixelData.Height,
                    96, 96,
                    System.Windows.Media.PixelFormats.Bgra32,
                    null);
                wb.WritePixels(
                    new System.Windows.Int32Rect(0, 0, pixelData.Width, pixelData.Height),
                    pixelData.Pixels,
                    pixelData.Width * 4,
                    0);
                QRCodeImage.Source = wb;

                SaveQrCodeImage(wb);
            }
            else
            {
                MessageBox.Show("Please enter text to generate a QR code.", "Input Required", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void SaveQrCodeImage(WriteableBitmap wb)
        {
            try
            {
                using (var stream = new FileStream(savedQrImagePath, FileMode.Create))
                {
                    PngBitmapEncoder encoder = new PngBitmapEncoder();
                    encoder.Frames.Add(BitmapFrame.Create(wb));
                    encoder.Save(stream);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error saving QR code image: " + ex.Message);
            }
        }

        private async Task DownloadImageAsync(string imageUrl)
        {
            try
            {
                using (HttpClient client = new HttpClient())
                {
                    byte[] imageBytes = await client.GetByteArrayAsync(imageUrl);
                    BitmapImage bitmap = new BitmapImage();
                    using (var stream = new System.IO.MemoryStream(imageBytes))
                    {
                        bitmap.BeginInit();
                        bitmap.CacheOption = BitmapCacheOption.OnLoad;
                        bitmap.StreamSource = stream;
                        bitmap.EndInit();
                    }
                    QRCodeImage.Source = bitmap;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error downloading image: " + ex.Message);
            }
        }

        private void DownloadImageButton_Click(object sender, RoutedEventArgs e)
        {
            string filePath = Path.Combine(Directory.GetCurrentDirectory(), savedQrImagePath);
            if (File.Exists(filePath))
            {
                System.Diagnostics.Process.Start(filePath);
            }
            else
            {
                MessageBox.Show("QR Code image not found.");
            }
        }
    }
}
