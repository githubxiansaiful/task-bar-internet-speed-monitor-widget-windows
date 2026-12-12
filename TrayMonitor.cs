using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Security;
using System.Windows.Forms;

namespace TraySpeedMonitor
{
    internal sealed class TrayMonitor : ApplicationContext
    {
        private static readonly string[] RateUnits = { "b/s", "kb/s", "Mb/s", "Gb/s", "Tb/s" };
        private static readonly string[] BadgeUnits = { "b", "k", "M", "G", "T" };
        private readonly TrafficMeter meter = new TrafficMeter();
        private readonly Timer timer = new Timer { Interval = 1000 };
        private readonly ContextMenuStrip menu = new ContextMenuStrip();
        private readonly NotifyIcon tray = new NotifyIcon();
        private readonly DetailsPopup details = new DetailsPopup();
        private Icon icon;
        private string downloadBadge;
        private string uploadBadge;

        public TrayMonitor()
        {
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
            tray.ContextMenuStrip = menu;
            tray.MouseDown += delegate(object sender, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Right)
                    details.Close();
            };
            tray.MouseClick += OnTrayClick;

            Refresh();
            tray.Visible = true;
            timer.Tick += delegate { Refresh(); };
            timer.Start();
        }

        private void OnTrayClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
                return;

            if (details.Visible)
                details.Close();
            else
                details.Show(Cursor.Position, ToolStripDropDownDirection.AboveLeft);
        }

        private void Refresh()
        {
            Traffic speed = meter.Sample();
            string download = FormatRate(speed.Download);
            string upload = FormatRate(speed.Upload);
            details.SetRates(download, upload);
            string tooltip = "Speed Monitor\n" + download + " - D\n" + upload + " - U";
            if (tray.Text != tooltip)
                tray.Text = tooltip;

            string nextDownload = FormatBadge(speed.Download);
            string nextUpload = FormatBadge(speed.Upload);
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
            if (disposing)
            {
                timer.Dispose();
                tray.Dispose();
                details.Dispose();
                menu.Dispose();
                if (icon != null)
                    icon.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
