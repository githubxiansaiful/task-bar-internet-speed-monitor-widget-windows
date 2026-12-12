using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Security;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Wpf = System.Windows.Controls;
using Timer = System.Windows.Forms.Timer;

namespace TraySpeedMonitor
{
    internal sealed class TrayMonitor : ApplicationContext
    {
        private static readonly string[] RateUnits = { "b/s", "kb/s", "Mb/s", "Gb/s", "Tb/s" };
        private static readonly string[] BadgeUnits = { "b", "k", "M", "G", "T" };
        private readonly TrafficMeter meter = new TrafficMeter();
        private readonly Timer timer = new Timer { Interval = 1000 };
        private readonly Timer layerTimer = new Timer { Interval = 125 };
        private readonly ContextMenuStrip menu = new ContextMenuStrip();
        private readonly NotifyIcon tray = new NotifyIcon();
        private readonly DetailsPopup details = new DetailsPopup();
        private readonly TaskbarText taskbarText = new TaskbarText();
        private readonly Wpf.ContextMenu taskbarMenu = new Wpf.ContextMenu();
        private readonly EventWaitHandle showRequested;
        private Icon icon;
        private string downloadBadge;
        private string uploadBadge;
        private Traffic latestSpeed;
        private bool lookingForSpace;
        private bool disposed;
        private int missingLayouts;

        public TrayMonitor(EventWaitHandle showRequested)
        {
            this.showRequested = showRequested;
            menu.ShowImageMargin = false;
            menu.ShowCheckMargin = true;
            var startup = new ToolStripMenuItem("Start with Windows");
            startup.Click += delegate
            {
                bool enabled = !startup.Checked;
                try
                {
                    StartupRegistration.SetEnabled(Application.ExecutablePath, enabled);
                    startup.Checked = enabled;
                }
                catch (Exception error)
                {
                    if (!IsStartupError(error))
                        throw;
                    MessageBox.Show("Windows could not update the startup setting.", "Speed Monitor",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };
            try
            {
                startup.Checked = StartupRegistration.Initialize(Application.ExecutablePath);
            }
            catch (Exception error)
            {
                if (!IsStartupError(error))
                    throw;
            }
            menu.Items.Add(startup);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Exit", null, delegate { ExitThread(); });

            var taskbarStartup = new Wpf.MenuItem { Header = "Start with Windows", IsCheckable = true };
            var taskbarExit = new Wpf.MenuItem { Header = "Exit" };
            taskbarStartup.Click += delegate
            {
                startup.PerformClick();
                taskbarStartup.IsChecked = startup.Checked;
            };
            taskbarExit.Click += delegate { ExitThread(); };
            taskbarMenu.Items.Add(taskbarStartup);
            taskbarMenu.Items.Add(new Wpf.Separator());
            taskbarMenu.Items.Add(taskbarExit);
            taskbarText.ContextMenuOpening += delegate
            {
                details.Close();
                taskbarStartup.IsChecked = startup.Checked;
            };
            taskbarMenu.Closed += delegate { RestoreReadout(); };
            taskbarText.ContextMenu = taskbarMenu;

            tray.ContextMenuStrip = menu;
            tray.MouseDown += delegate(object sender, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Right)
                    details.Close();
            };
            tray.MouseClick += OnTrayClick;

            taskbarText.MouseLeftButtonUp += delegate
            {
                Rectangle position = taskbarText.Position;
                ToggleDetails(new Point(position.Right, position.Top));
            };
            RefreshRates();
            layerTimer.Tick += delegate { taskbarText.CheckTaskbarLayer(); };
            timer.Tick += OnTick;
            timer.Start();
        }

        private void OnTick(object sender, EventArgs e)
        {
            if (showRequested.WaitOne(0))
            {
                taskbarMenu.IsOpen = false;
                menu.Close();
                details.Close();
                RestoreReadout();
            }

            RefreshRates();
            UpdatePlacement();
        }

        private void RestoreReadout()
        {
            if (!disposed)
                taskbarText.RestoreLayer();
        }

        private void OnTrayClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
                return;

            ToggleDetails(Cursor.Position);
        }

        private void ToggleDetails(Point anchor)
        {
            if (details.Visible)
                details.Close();
            else
                details.Show(anchor, ToolStripDropDownDirection.AboveLeft);
        }

        private void RefreshRates()
        {
            latestSpeed = meter.Sample();
            string download = FormatRate(latestSpeed.Download);
            string upload = FormatRate(latestSpeed.Upload);
            taskbarText.SetRates(download, upload);
            details.SetRates(download, upload);
            string tooltip = "Speed Monitor\n" + download + " - D\n" + upload + " - U";
            if (tray.Text != tooltip)
                tray.Text = tooltip;
            if (tray.Visible)
                RefreshFallbackIcon();
        }

        private bool PopupIsOpen
        {
            get { return details.Visible || taskbarMenu.IsOpen || menu.Visible; }
        }

        private async void UpdatePlacement()
        {
            if (lookingForSpace || PopupIsOpen)
                return;

            lookingForSpace = true;
            try
            {
                Rectangle? space = await Task.Run(() => TaskbarLayout.FindSpace(TaskbarText.TextWidth, TaskbarText.TextHeight));
                if (!disposed && !PopupIsOpen)
                    ApplyPlacement(space);
            }
            finally
            {
                lookingForSpace = false;
            }
        }

        private void ApplyPlacement(Rectangle? space)
        {
            if (space.HasValue)
                missingLayouts = 0;
            else if (taskbarText.IsVisible && ++missingLayouts < 3)
                return;

            if (taskbarText.Place(space.GetValueOrDefault()))
            {
                layerTimer.Start();
                tray.Visible = false;
                return;
            }

            layerTimer.Stop();
            RefreshFallbackIcon();
            tray.Visible = true;
        }

        private void RefreshFallbackIcon()
        {
            string nextDownload = FormatBadge(latestSpeed.Download);
            string nextUpload = FormatBadge(latestSpeed.Upload);
            if (nextDownload == downloadBadge && nextUpload == uploadBadge)
                return;

            Icon next = TrayBadge.Create(nextDownload, nextUpload);
            tray.Icon = next;
            if (icon != null)
                icon.Dispose();
            icon = next;
            downloadBadge = nextDownload;
            uploadBadge = nextUpload;
        }

        internal static string FormatRate(double bytesPerSecond)
        {
            int unit = 0;
            double bits = ScaleBits(bytesPerSecond, ref unit);
            return bits.ToString(unit == 0 ? "0" : "0.#", CultureInfo.CurrentCulture) + " " + RateUnits[unit];
        }

        internal static string FormatBadge(double bytesPerSecond)
        {
            int unit = 0;
            double bits = Math.Min(ScaleBits(bytesPerSecond, ref unit), 999);
            string format = unit > 0 && bits < 9.95 ? "0.#" : "0";
            return bits.ToString(format, CultureInfo.InvariantCulture) + BadgeUnits[unit];
        }

        private static double ScaleBits(double bytesPerSecond, ref int unit)
        {
            double bits = bytesPerSecond * 8;
            while (unit < RateUnits.Length - 1 && bits >= 999.5)
            {
                bits /= 1000;
                unit++;
            }
            return bits;
        }

        private static bool IsStartupError(Exception error)
        {
            return error is IOException || error is UnauthorizedAccessException || error is SecurityException;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && !disposed)
            {
                disposed = true;
                timer.Dispose();
                layerTimer.Dispose();
                taskbarMenu.IsOpen = false;
                tray.Dispose();
                taskbarText.Close();
                details.Dispose();
                menu.Dispose();
                if (icon != null)
                    icon.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
