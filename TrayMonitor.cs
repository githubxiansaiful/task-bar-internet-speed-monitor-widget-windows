using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace TraySpeedMonitor
{
    internal sealed class TrayMonitor : ApplicationContext
    {
        private static readonly string[] RateUnits = { "B/s", "KB/s", "MB/s", "GB/s", "TB/s" };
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
            string tooltip = "Speed Monitor\nDown " + download + "  /  Up " + upload;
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
            while (unit < RateUnits.Length - 1 && bytesPerSecond >= (unit == 0 ? 999.5 : 999.95))
            {
                bytesPerSecond /= 1000;
                unit++;
            }
            return bytesPerSecond.ToString(unit == 0 ? "0" : "0.0") + " " + RateUnits[unit];
        }

        internal static string FormatBadge(double bytesPerSecond)
        {
            double kilobytes = bytesPerSecond / 1000;
            if (kilobytes < 999.5)
                return kilobytes.ToString("0", CultureInfo.InvariantCulture);

            double megabytes = kilobytes / 1000;
            if (megabytes < 999.5)
                return FormatScaledBadge(megabytes, "M");

            return FormatScaledBadge(Math.Min(megabytes / 1000, 999), "G");
        }

        private static string FormatScaledBadge(double value, string suffix)
        {
            string format = value < 9.95 ? "0.0" : "0";
            return value.ToString(format, CultureInfo.InvariantCulture) + suffix;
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
