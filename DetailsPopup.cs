using System.Drawing;
using System.Windows.Forms;

namespace TraySpeedMonitor
{
    internal sealed class DetailsPopup : ToolStripDropDown
    {
        private static readonly Color Background = Color.FromArgb(21, 25, 34);
        private static readonly Color Tile = Color.FromArgb(32, 39, 52);
        private static readonly Color TextColor = Color.FromArgb(237, 241, 248);
        private readonly Font titleFont = new Font("Segoe UI", 11, FontStyle.Bold);
        private readonly Font rateFont = new Font("Segoe UI", 13, FontStyle.Bold);
        private readonly Font labelFont = new Font("Segoe UI", 9);
        private readonly Label downloadRate;
        private readonly Label uploadRate;

        public DetailsPopup()
        {
            // Explorer takes focus before NotifyIcon raises the second click.
            // Keep the popup open until the tray handler decides to close it.
            AutoClose = false;
            AccessibleName = "Speed Monitor details";
            DropShadowEnabled = true;
            BackColor = Background;
            Padding = new Padding(1);

            var content = new TableLayoutPanel
            {
                BackColor = Background,
                Padding = new Padding(14, 10, 14, 14),
                ColumnCount = 2,
                RowCount = 2
            };
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            content.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var header = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
            var title = MakeLabel("Speed Monitor", titleFont, TextColor);
            var closeButton = new Button
            {
                Text = "\u00D7",
                AccessibleName = "Close details",
                Dock = DockStyle.Right,
                Width = 30,
                FlatStyle = FlatStyle.Flat,
                ForeColor = TextColor,
                BackColor = Background,
                Font = titleFont,
                Margin = Padding.Empty
            };
            closeButton.FlatAppearance.BorderSize = 0;
            closeButton.FlatAppearance.MouseOverBackColor = Tile;
            closeButton.Click += delegate { Close(); };
            header.Controls.Add(title);
            header.Controls.Add(closeButton);
            content.Controls.Add(header, 0, 0);
            content.SetColumnSpan(header, 2);

            content.Controls.Add(CreateTile("Download", TrayBadge.DownloadColor,
                new Padding(0, 8, 4, 0), out downloadRate), 0, 1);
            content.Controls.Add(CreateTile("Upload", TrayBadge.UploadColor,
                new Padding(4, 8, 0, 0), out uploadRate), 1, 1);

            var host = new ToolStripControlHost(content)
            {
                AutoSize = false,
                Size = new Size(316, 140),
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            Items.Add(host);
        }

        public void SetRates(string download, string upload)
        {
            downloadRate.Text = download;
            uploadRate.Text = upload;
        }

        protected override bool ProcessDialogKey(Keys keyData)
        {
            if (keyData == Keys.Escape)
            {
                Close();
                return true;
            }

            return base.ProcessDialogKey(keyData);
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                titleFont.Dispose();
                rateFont.Dispose();
                labelFont.Dispose();
            }
        }

        private Control CreateTile(string caption, Color accent, Padding margin, out Label rate)
        {
            var tile = new TableLayoutPanel
            {
                BackColor = Tile,
                Dock = DockStyle.Fill,
                Margin = margin,
                Padding = new Padding(10, 6, 8, 6),
                ColumnCount = 1,
                RowCount = 2
            };
            tile.RowStyles.Add(new RowStyle(SizeType.Percent, 40));
            tile.RowStyles.Add(new RowStyle(SizeType.Percent, 60));
            tile.Controls.Add(MakeLabel(caption, labelFont, accent), 0, 0);
            rate = MakeLabel(string.Empty, rateFont, TextColor);
            tile.Controls.Add(rate, 0, 1);
            return tile;
        }

        private static Label MakeLabel(string text, Font font, Color color)
        {
            return new Label
            {
                Text = text,
                Font = font,
                ForeColor = color,
                Dock = DockStyle.Fill,
                Margin = Padding.Empty,
                TextAlign = ContentAlignment.MiddleLeft
            };
        }
    }
}
