using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using NAudio.CoreAudioApi;
using System.Windows.Forms;
using Microsoft.Win32;
using System.Drawing;
using System.IO;
using System.Diagnostics;

namespace MicWidget
{
    public partial class MainWindow : Window
    {
        private readonly MMDeviceEnumerator _enumerator;
        private readonly MMDevice? _device;
        private readonly AudioEndpointVolume? _volume;
        private NotifyIcon _notifyIcon = null!;
        private bool _isVisible = true;
        private ToolStripMenuItem _toggleItem = null!;
        private bool _autostartEnabled = true;
        private ToolStripMenuItem _autostartItem = null!;
        private bool _isTopmost = false;

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern bool DestroyIcon(IntPtr handle);

        [DllImport("user32.dll")]
        private static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        private static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TOOLWINDOW = 0x00000080;

        public MainWindow()
        {
            try
            {
                InitializeComponent();

                _enumerator = new MMDeviceEnumerator();
                try
                {
                    _device = _enumerator.GetDefaultAudioEndpoint(DataFlow.Capture, Role.Multimedia);
                    if (_device != null)
                    {
                        _volume = _device.AudioEndpointVolume;
                        _volume.OnVolumeNotification += OnVolumeNotification;
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Failed to initialize audio device: {ex}");
                    // Device errors handled during status update
                }

                // 1. Load settings from Registry first
                _isVisible = LoadVisibility();
                _autostartEnabled = LoadAutostart();
                int monitorIndex = LoadMonitorIndex();
                _isTopmost = LoadTopmost();

                // 2. Initialize Tray Icon with correct initial labels
                InitializeTrayIcon();

                // 3. Apply state
                this.Visibility = _isVisible ? Visibility.Visible : Visibility.Hidden;
                this.Topmost = _isTopmost;

                // Only update startup registry if it was enabled
                if (_autostartEnabled) AddToStartup();

                PopulateMonitorMenu();
                PositionOnMonitor(monitorIndex);
                UpdateMicStatus();

                this.SourceInitialized += (s, e) => PositionOnMonitor(monitorIndex);
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Error initializing MainWindow: {ex.Message}\n\n{ex.StackTrace}", "Initialization Error", MessageBoxButton.OK, MessageBoxImage.Error);
                System.Windows.Application.Current.Shutdown();
            }
        }

        private void InitializeTrayIcon()
        {
            _notifyIcon = new NotifyIcon
            {
                Icon = SystemIcons.Application,
                Text = "MicWidget",
                Visible = true
            };

            // Handle double-click to toggle microphone mute/unmute
            _notifyIcon.DoubleClick += NotifyIcon_DoubleClick;

            var contextMenu = new ContextMenuStrip();
            _toggleItem = new ToolStripMenuItem(_isVisible ? "Hide Widget" : "Show Widget", null, (s, e) => ToggleVisibility());
            _autostartItem = new ToolStripMenuItem(_autostartEnabled ? "Disable Autostart" : "Enable Autostart", null, (s, e) => ToggleAutoStart());

            contextMenu.Items.Add(_toggleItem);
            contextMenu.Items.Add(_autostartItem);
            contextMenu.Items.Add(new ToolStripSeparator());
            contextMenu.Items.Add("Exit", null, (s, e) => System.Windows.Application.Current.Shutdown());

            _notifyIcon.ContextMenuStrip = contextMenu;
        }

        // Toggle microphone mute/unmute when tray icon is double-clicked
        private void NotifyIcon_DoubleClick(object? sender, EventArgs e)
        {
            try
            {
                if (_volume != null)
                {
                    // Toggle mute and update UI on the WPF dispatcher
                    _volume.Mute = !_volume.Mute;
                    Dispatcher.Invoke(UpdateMicStatus);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Failed to toggle mute from tray icon double-click: {ex}");
            }
        }

        private void PopulateMonitorMenu()
        {
            var screens = System.Windows.Forms.Screen.AllScreens;
            if (MicStatus.ContextMenu == null) MicStatus.ContextMenu = new System.Windows.Controls.ContextMenu();

            MicStatus.ContextMenu.Items.Clear();
            for (int i = 0; i < screens.Length; i++)
            {
                var item = new System.Windows.Controls.MenuItem
                {
                    Header = i == 0 ? "Main Monitor" : $"Monitor {i + 1}",
                    Tag = i.ToString()
                };
                item.Click += MenuItem_Click;
                MicStatus.ContextMenu.Items.Add(item);
            }

            // Separator
            MicStatus.ContextMenu.Items.Add(new System.Windows.Controls.Separator());

            // Always on top toggle
            var topmostItem = new System.Windows.Controls.MenuItem
            {
                Header = "Always on top",
                IsCheckable = true,
                IsChecked = _isTopmost
            };
            topmostItem.Click += TopmostMenuItem_Click;
            MicStatus.ContextMenu.Items.Add(topmostItem);
        }

        private void ToggleVisibility()
        {
            _isVisible = !_isVisible;
            this.Visibility = _isVisible ? Visibility.Visible : Visibility.Hidden;
            _toggleItem.Text = _isVisible ? "Hide Widget" : "Show Widget";
            SaveVisibility(_isVisible);
        }

        private void ToggleAutoStart()
        {
            _autostartEnabled = !_autostartEnabled;
            _autostartItem.Text = _autostartEnabled ? "Disable Autostart" : "Enable Autostart";
            SaveAutostart(_autostartEnabled);
            if (_autostartEnabled)
                AddToStartup();
            else
                RemoveFromStartup();
        }

        private void PositionOnMonitor(int index)
        {
            var screens = System.Windows.Forms.Screen.AllScreens;
            if (index >= 0 && index < screens.Length)
            {
                var targetScreen = screens[index];
                var workingArea = targetScreen.WorkingArea;

                double w = double.IsNaN(this.Width) ? 64 : this.Width;
                double h = double.IsNaN(this.Height) ? 64 : this.Height;

                this.Left = workingArea.Right - w;
                this.Top = workingArea.Bottom - h;
            }
        }

        private int LoadMonitorIndex()
        {
            try
            {
                using RegistryKey? key = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\MicWidget", false);
                object value = key?.GetValue("MonitorIndex", 0) ?? 0;
                return Convert.ToInt32(value);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Failed to read MonitorIndex from registry: {ex}");
                return 0;
            }
        }

        private void SaveMonitorIndex(int index)
        {
            using RegistryKey key = Registry.CurrentUser.CreateSubKey(@"SOFTWARE\MicWidget");
            key.SetValue("MonitorIndex", index);
        }

        private bool LoadVisibility()
        {
            try
            {
                using RegistryKey? key = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\MicWidget", false);
                object value = key?.GetValue("IsVisible", 1) ?? 1;
                return Convert.ToInt32(value) == 1;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Failed to read IsVisible from registry: {ex}");
                return true;
            }
        }

        private void SaveVisibility(bool isVisible)
        {
            using RegistryKey key = Registry.CurrentUser.CreateSubKey(@"SOFTWARE\MicWidget");
            key.SetValue("IsVisible", isVisible ? 1 : 0);
        }

        private bool LoadAutostart()
        {
            try
            {
                using RegistryKey? key = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\MicWidget", false);
                object value = key?.GetValue("Autostart", 1) ?? 1;
                return Convert.ToInt32(value) == 1;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Failed to read Autostart from registry: {ex}");
                return true;
            }
        }

        private void SaveAutostart(bool enabled)
        {
            using RegistryKey key = Registry.CurrentUser.CreateSubKey(@"SOFTWARE\MicWidget");
            key.SetValue("Autostart", enabled ? 1 : 0);
        }

        private bool LoadTopmost()
        {
            try
            {
                using RegistryKey? key = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\MicWidget", false);
                object value = key?.GetValue("Topmost", 0) ?? 0;
                return Convert.ToInt32(value) == 1;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Failed to read Topmost from registry: {ex}");
                return false;
            }
        }

        private void SaveTopmost(bool enabled)
        {
            using RegistryKey key = Registry.CurrentUser.CreateSubKey(@"SOFTWARE\MicWidget");
            key.SetValue("Topmost", enabled ? 1 : 0);
        }

        private void TopmostMenuItem_Click(object sender, RoutedEventArgs e)
        {
            if (sender is System.Windows.Controls.MenuItem item)
            {
                _isTopmost = !this.Topmost;
                this.Topmost = _isTopmost;
                item.IsChecked = _isTopmost;
                SaveTopmost(_isTopmost);
            }
        }

        private void AddToStartup()
        {
            try
            {
                string? exePath = System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName;
                if (exePath == null) return;
                using RegistryKey? key = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true);
                key?.SetValue("MicWidget", $"\"{exePath}\"");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Failed to add to startup: {ex}");
            }
        }

        private void RemoveFromStartup()
        {
            try
            {
                using RegistryKey? key = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true);
                key?.DeleteValue("MicWidget", false);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Failed to remove from startup: {ex}");
            }
        }

        private void UpdateMicStatus()
        {
            if (_volume == null) return;

            bool isMuted = _volume.Mute;
            // Resource path inside the application (Build Action = Resource)
            string resourceRelativePath = isMuted ? "res/off.png" : "res/on.png";

            byte[]? buffer = null;

            try
            {
                // Try to load from WPF resource using pack URI
                try
                {
                    var uri = new Uri($"pack://application:,,,/{resourceRelativePath}", UriKind.Absolute);
                    var sri = System.Windows.Application.GetResourceStream(uri);
                    if (sri?.Stream != null)
                    {
                        using var rs = sri.Stream;
                        using var ms = new MemoryStream();
                        rs.CopyTo(ms);
                        buffer = ms.ToArray();
                    }
                }
                catch (Exception resEx)
                {
                    Debug.WriteLine($"Failed to load resource via pack URI: {resEx}");
                    buffer = null;
                }

                // Fallback: try to load from disk (legacy behavior)
                if (buffer == null)
                {
                    string iconPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, resourceRelativePath);
                    if (File.Exists(iconPath))
                    {
                        using var fs = new FileStream(iconPath, FileMode.Open, FileAccess.Read, FileShare.Read);
                        using var ms = new MemoryStream();
                        fs.CopyTo(ms);
                        buffer = ms.ToArray();
                    }
                    else
                    {
                        Debug.WriteLine($"Icon file not found on disk: {iconPath}");
                    }
                }

                if (buffer != null)
                {
                    // Load WPF image without locking the file
                    using var imgStream1 = new MemoryStream(buffer);
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.StreamSource = imgStream1;
                    bitmap.EndInit();
                    bitmap.Freeze();
                    MicStatus.Source = bitmap;

                    // Create tray icon from the same image buffer
                    using var imgStream2 = new MemoryStream(buffer);
                    using var original = new Bitmap(imgStream2);
                    using var resized = new Bitmap(original, 64, 64);
                    IntPtr hIcon = resized.GetHicon();
                    try
                    {
                        var tmpIcon = System.Drawing.Icon.FromHandle(hIcon);
                        try
                        {
                            // Dispose previous icon to avoid leaks
                            if (_notifyIcon?.Icon != null)
                            {
                                try { _notifyIcon.Icon.Dispose(); } catch { }
                            }

                            _notifyIcon.Icon = (Icon)tmpIcon.Clone();
                        }
                        finally
                        {
                            try { tmpIcon.Dispose(); } catch { }
                        }
                    }
                    finally
                    {
                        DestroyIcon(hIcon);
                    }
                }

                if (_notifyIcon != null)
                {
                    _notifyIcon.Text = isMuted ? "Microphone Muted" : "Microphone Active";
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Failed to update mic status or icon: {ex}");
            }
        }

        private void OnVolumeNotification(AudioVolumeNotificationData data)
        {
            Dispatcher.Invoke(UpdateMicStatus);
        }

        private void MicStatus_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (_volume != null)
            {
                _volume.Mute = !_volume.Mute;
                UpdateMicStatus();
            }
        }

        private void MenuItem_Click(object sender, RoutedEventArgs e)
        {
            if (sender is System.Windows.Controls.MenuItem item && item.Tag is string tag && int.TryParse(tag, out int monitorIndex))
            {
                SaveMonitorIndex(monitorIndex);
                PositionOnMonitor(monitorIndex);
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            try
            {
                if (_volume != null) _volume.OnVolumeNotification -= OnVolumeNotification;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Failed to unsubscribe volume notification: {ex}");
            }

            try
            {
                _device?.Dispose();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Failed to dispose device: {ex}");
            }

            try
            {
                _enumerator?.Dispose();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Failed to dispose enumerator: {ex}");
            }

            if (_notifyIcon != null)
            {
                try
                {
                    // Unsubscribe double-click handler before disposing
                    try { _notifyIcon.DoubleClick -= NotifyIcon_DoubleClick; } catch { }
                     _notifyIcon.Visible = false;
                     _notifyIcon.Dispose();
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Failed to dispose notify icon: {ex}");
                }
            }

            base.OnClosed(e);
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);

            var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
            var extendedStyle = GetWindowLongPtr(hwnd, GWL_EXSTYLE);
            SetWindowLongPtr(hwnd, GWL_EXSTYLE, new IntPtr(extendedStyle.ToInt64() | WS_EX_TOOLWINDOW));
        }
    }
}