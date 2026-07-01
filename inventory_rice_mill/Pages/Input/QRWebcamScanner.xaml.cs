using System;
using System.Windows;
using System.Windows.Threading;
using ZXing;
using System.Drawing;
using System.Windows.Media.Imaging;
using System.IO;
using AForge.Video;
using AForge.Video.DirectShow;

namespace inventory_rice_mill.Pages.Input
{
    public partial class QRWebcamScanner : Window
    {
        private FilterInfoCollection videoDevices;
        private VideoCaptureDevice videoSource;
        private DispatcherTimer scanTimer;
        public string QRResult { get; private set; }
        private Bitmap currentFrame;
        private readonly object _frameLock = new object();
        public bool IsContinuousMode { get; private set; }
        private bool qrDetected = false;
        
        // Event for continuous scan mode - fires each time a QR code is detected
        public event Action<string> QRCodeDetected;
        
        public QRWebcamScanner()
        {
            InitializeComponent();
            Loaded += QRWebcamScanner_Loaded;
            Closed += QRWebcamScanner_Closed;
        }
        private void QRWebcamScanner_Loaded(object sender, RoutedEventArgs e)
        {
            videoDevices = new FilterInfoCollection(FilterCategory.VideoInputDevice);
            if (videoDevices.Count == 0)
            {
                StatusText.Text = "No webcam found.";
                return;
            }
            videoSource = new VideoCaptureDevice(videoDevices[0].MonikerString);
            videoSource.NewFrame += VideoSource_NewFrame;
            videoSource.Start();
            scanTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
            scanTimer.Tick += ScanTimer_Tick;
            scanTimer.Start();
        }
        private void VideoSource_NewFrame(object sender, NewFrameEventArgs eventArgs)
        {
            lock (_frameLock)
            {
                currentFrame?.Dispose();
                currentFrame = (Bitmap)eventArgs.Frame.Clone();
            }
            Dispatcher.Invoke(() =>
            {
                using (var ms = new MemoryStream())
                {
                    lock (_frameLock)
                    {
                        currentFrame?.Save(ms, System.Drawing.Imaging.ImageFormat.Bmp);
                    }
                    ms.Seek(0, SeekOrigin.Begin);
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.StreamSource = ms;
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.EndInit();
                    WebcamImage.Source = bmp;
                }
            });
        }
        private void ScanTimer_Tick(object sender, EventArgs e)
        {
            Bitmap safeBitmap = null;
            try
            {
                lock (_frameLock)
                {
                    if (currentFrame == null) return;
                    safeBitmap = (Bitmap)currentFrame.Clone();
                }
                var reader = new BarcodeReader();
                var result = reader.Decode(safeBitmap);
                if (result != null && !qrDetected)
                {
                    qrDetected = true;
                    string detectedQR = result.Text;
                    QRResult = detectedQR;
                    
                    // Check if continuous mode is enabled
                    IsContinuousMode = ContinuousScanCheckBox != null && ContinuousScanCheckBox.IsChecked == true;
                    
                    if (!IsContinuousMode)
                    {
                        // Single scan mode - close after detection
                        StatusText.Text = "✓ QR Code Detected!";
                        scanTimer.Stop();
                        if (videoSource != null && videoSource.IsRunning)
                        {
                            videoSource.SignalToStop();
                        }
                        DialogResult = true;
                        Dispatcher.BeginInvoke(new Action(() => Close()));
                    }
                    else
                    {
                        // Continuous mode - trigger event and reset for next scan
                        StatusText.Text = $"✓ QR Code Detected!\nReady for next scan...";
                        
                        // Trigger event for POS to process this QR code
                        QRCodeDetected?.Invoke(detectedQR);
                        
                        // Reset after a brief delay to allow scanning another QR
                        scanTimer.Stop();
                        var resetTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
                        resetTimer.Tick += (s, args) =>
                        {
                            resetTimer.Stop();
                            qrDetected = false;
                            QRResult = null;
                            StatusText.Text = "Ready to scan next QR code...";
                            scanTimer.Start();
                        };
                        resetTimer.Start();
                    }
                }
            }
            catch { }
            finally
            {
                safeBitmap?.Dispose();
            }
        }
        private void Done_Click(object sender, RoutedEventArgs e)
        {
            // Close scanner and return current QR result if any
            scanTimer?.Stop();
            if (videoSource != null && videoSource.IsRunning)
            {
                videoSource.SignalToStop();
                videoSource.WaitForStop();
            }
            DialogResult = !string.IsNullOrEmpty(QRResult);
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            scanTimer?.Stop();
            if (videoSource != null && videoSource.IsRunning)
            {
                videoSource.SignalToStop();
                videoSource.WaitForStop();
            }
            QRResult = null; // Clear result on cancel
            DialogResult = false;
            Close();
        }
        private void QRWebcamScanner_Closed(object sender, EventArgs e)
        {
            scanTimer?.Stop();
            if (videoSource != null && videoSource.IsRunning)
            {
                // Stop the video source on a background thread to avoid UI freeze
                System.Threading.Tasks.Task.Run(() =>
                {
                    videoSource.SignalToStop();
                    videoSource.WaitForStop();
                });
            }
            lock (_frameLock)
            {
                currentFrame?.Dispose();
            }
        }
    }
} 