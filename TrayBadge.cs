using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace TraySpeedMonitor
{
    internal static class TrayBadge
    {
        private const int Scale = 2;
        internal static readonly Color DownloadColor = Color.FromArgb(125, 222, 255);
        internal static readonly Color UploadColor = Color.FromArgb(151, 234, 178);

        private static readonly Dictionary<char, string[]> Glyphs = new Dictionary<char, string[]>
        {
            { '0', new[] { "###", "# #", "# #", "# #", "###" } },
            { '1', new[] { " # ", "## ", " # ", " # ", "###" } },
            { '2', new[] { "###", "  #", "###", "#  ", "###" } },
            { '3', new[] { "###", "  #", " ##", "  #", "###" } },
            { '4', new[] { "# #", "# #", "###", "  #", "  #" } },
            { '5', new[] { "###", "#  ", "###", "  #", "###" } },
            { '6', new[] { "###", "#  ", "###", "# #", "###" } },
            { '7', new[] { "###", "  #", " # ", " # ", " # " } },
            { '8', new[] { "###", "# #", "###", "# #", "###" } },
            { '9', new[] { "###", "# #", "###", "  #", "###" } },
            { 'M', new[] { "# #", "###", "###", "# #", "# #" } },
            { 'G', new[] { "###", "#  ", "# #", "# #", "###" } },
            { '.', new[] { " ", " ", " ", " ", "#" } },
            { 'v', new[] { " # ", " # ", "# #", "###", " # " } },
            { '^', new[] { " # ", "###", "# #", " # ", " # " } }
        };

        public static Icon Create(string download, string upload)
        {
            using (var bitmap = new Bitmap(16 * Scale, 16 * Scale, PixelFormat.Format32bppArgb))
            using (var graphics = Graphics.FromImage(bitmap))
            using (var background = new SolidBrush(Color.FromArgb(21, 25, 34)))
            using (var divider = new SolidBrush(Color.FromArgb(45, 54, 70)))
            using (var downColor = new SolidBrush(DownloadColor))
            using (var upColor = new SolidBrush(UploadColor))
            {
                Fill(graphics, background, 0, 1, 16, 14);
                Fill(graphics, background, 1, 0, 14, 16);
                graphics.FillRectangle(divider, Scale, 15, 14 * Scale, 1);
                DrawRow(graphics, downColor, 'v', download, 2);
                DrawRow(graphics, upColor, '^', upload, 9);

                IntPtr handle = bitmap.GetHicon();
                try
                {
                    using (Icon borrowed = Icon.FromHandle(handle))
                        return (Icon)borrowed.Clone();
                }
                finally
                {
                    DestroyIcon(handle);
                }
            }
        }

        private static void DrawRow(Graphics graphics, Brush color, char arrow, string value, int y)
        {
            DrawGlyph(graphics, color, arrow, 0, y);
            int x = 4;
            bool hasSpaceBetweenDigits = value.Length <= 3 || value.IndexOf('.') >= 0;
            for (int index = 0; index < value.Length; index++)
            {
                char character = value[index];
                DrawGlyph(graphics, color, character, x, y);
                x += character == '.' ? 1 : 3;
                if (hasSpaceBetweenDigits && index + 1 < value.Length && value[index + 1] != '.')
                    x++;
            }
        }

        private static void DrawGlyph(Graphics graphics, Brush color, char character, int x, int y)
        {
            string[] rows = Glyphs[character];
            for (int row = 0; row < rows.Length; row++)
                for (int column = 0; column < rows[row].Length; column++)
                    if (rows[row][column] == '#')
                        Fill(graphics, color, x + column, y + row, 1, 1);
        }

        private static void Fill(Graphics graphics, Brush brush, int x, int y, int width, int height)
        {
            graphics.FillRectangle(brush, x * Scale, y * Scale, width * Scale, height * Scale);
        }

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DestroyIcon(IntPtr icon);
    }
}
