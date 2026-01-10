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

            // Load monitor index and position
            int monitorIndex = LoadMonitorIndex();
            PositionOnMonitor(monitorIndex);

            // Add to startup
            AddToStartup();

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
            contextMenu.Items.Add("Exit", null, (s, e) => System.Windows.Application.Current.Shutdown());
            _notifyIcon.ContextMenuStrip = contextMenu;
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

        private void UpdateMicStatus()
        {
            bool isMuted = _volume.Mute;
            MicStatus.Foreground = isMuted ? System.Windows.Media.Brushes.Red : System.Windows.Media.Brushes.Green;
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