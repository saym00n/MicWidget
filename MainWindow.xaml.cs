using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using NAudio.CoreAudioApi;
using System.Windows.Forms;
using Microsoft.Win32;
using System.Drawing;

namespace MicWidget
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private MMDeviceEnumerator _enumerator;
        private MMDevice _device;
        private AudioEndpointVolume _volume;
        private NotifyIcon _notifyIcon;
        private bool _isVisible = true;
        private ToolStripMenuItem _toggleItem;
        private bool _autostartEnabled = true;
        private ToolStripMenuItem _autostartItem;

        public MainWindow()
        {
            InitializeComponent();

            // Initialize audio device
            _enumerator = new MMDeviceEnumerator();
            _device = _enumerator.GetDefaultAudioEndpoint(DataFlow.Capture, Role.Multimedia);
            _volume = _device.AudioEndpointVolume;

            // Subscribe to volume changes
            _volume.OnVolumeNotification += OnVolumeNotification;

            // Initialize system tray icon
            InitializeTrayIcon();

            // Load settings
            _isVisible = LoadVisibility();
            this.Visibility = _isVisible ? Visibility.Visible : Visibility.Hidden;
            _autostartEnabled = LoadAutostart();
            if (_autostartEnabled) AddToStartup();
            int monitorIndex = LoadMonitorIndex();

            // Populate monitor menu dynamically
            PopulateMonitorMenu();

            // Position on monitor
            PositionOnMonitor(monitorIndex);

            // Update initial status
            UpdateMicStatus();
        }

        private void InitializeTrayIcon()
        {
            _notifyIcon = new NotifyIcon();
            _notifyIcon.Icon = SystemIcons.Application;
            _notifyIcon.Text = "MicWidget";
            _notifyIcon.Visible = true;

            // Create context menu for tray
            var contextMenu = new ContextMenuStrip();
            _toggleItem = new ToolStripMenuItem(_isVisible ? "Hide Widget" : "Show Widget", null, (s, e) => ToggleVisibility());
            _autostartItem = new ToolStripMenuItem(_autostartEnabled ? "Disable Autostart" : "Enable Autostart", null, (s, e) => ToggleAutoStart());
            contextMenu.Items.Add(_toggleItem);
            contextMenu.Items.Add(_autostartItem);
            contextMenu.Items.Add("Exit", null, (s, e) => System.Windows.Application.Current.Shutdown());
            _notifyIcon.ContextMenuStrip = contextMenu;
        }

        private void PopulateMonitorMenu()
        {
            var screens = System.Windows.Forms.Screen.AllScreens;
            MicStatus.ContextMenu.Items.Clear();
            for (int i = 0; i < screens.Length; i++)
            {
                var item = new System.Windows.Controls.MenuItem { Header = $"Monitor {i + 1}", Tag = i.ToString() };
                item.Click += MenuItem_Click;
                MicStatus.ContextMenu.Items.Add(item);
            }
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
            if (index < screens.Length)
            {
                var targetScreen = screens[index];
                var workingArea = targetScreen.WorkingArea;
                this.Left = workingArea.Right - this.Width;
                this.Top = workingArea.Bottom - this.Height;
            }
        }

        private int LoadMonitorIndex()
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey("SOFTWARE\\MicWidget", false))
            {
                if (key != null)
                {
                    return (int)key.GetValue("MonitorIndex", 0);
                }
            }
            return 0;
        }

        private void SaveMonitorIndex(int index)
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey("SOFTWARE\\MicWidget"))
            {
                key.SetValue("MonitorIndex", index);
            }
        }

        private bool LoadVisibility()
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey("SOFTWARE\\MicWidget", false))
            {
                if (key != null)
                {
                    return (int)key.GetValue("IsVisible", 1) == 1;
                }
            }
            return true;
        }

        private void SaveVisibility(bool isVisible)
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey("SOFTWARE\\MicWidget"))
            {
                key.SetValue("IsVisible", isVisible ? 1 : 0);
            }
        }

        private bool LoadAutostart()
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey("SOFTWARE\\MicWidget", false))
            {
                if (key != null)
                {
                    return (int)key.GetValue("Autostart", 1) == 1;
                }
            }
            return true;
        }

        private void SaveAutostart(bool enabled)
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey("SOFTWARE\\MicWidget"))
            {
                key.SetValue("Autostart", enabled ? 1 : 0);
            }
        }

        private void AddToStartup()
        {
            string appName = "MicWidget";
            string exePath = System.Reflection.Assembly.GetExecutingAssembly().Location!;
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey("SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Run", true))
            {
                if (key != null)
                {
                    key.SetValue(appName, exePath);
                }
            }
        }

        private void RemoveFromStartup()
        {
            string appName = "MicWidget";
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey("SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Run", true))
            {
                if (key != null)
                {
                    key.DeleteValue(appName, false);
                }
            }
        }

        private void UpdateMicStatus()
        {
            bool isMuted = _volume.Mute;
            string iconPath = isMuted ? "res/off.png" : "res/on.png";
            MicStatus.Source = new BitmapImage(new Uri(iconPath, UriKind.Relative));
            using (var original = new Bitmap(iconPath))
            {
                using (var resized = new Bitmap(original, 64, 64))
                {
                    _notifyIcon.Icon = System.Drawing.Icon.FromHandle(resized.GetHicon());
                }
            }
            _notifyIcon.Text = isMuted ? "Microphone Muted" : "Microphone Active";
        }

        private void OnVolumeNotification(AudioVolumeNotificationData data)
        {
            Dispatcher.Invoke(UpdateMicStatus);
        }

        private void MicStatus_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            _volume.Mute = !_volume.Mute;
            UpdateMicStatus();
        }

        private void MenuItem_Click(object sender, RoutedEventArgs e)
        {
            var item = sender as System.Windows.Controls.MenuItem;
            int monitorIndex = int.Parse((string)item.Tag);
            SaveMonitorIndex(monitorIndex);
            PositionOnMonitor(monitorIndex);
        }
    }
}