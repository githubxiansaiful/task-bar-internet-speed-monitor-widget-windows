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
            { '0', new[] { "###", "# #", "# #", "# #", "# #", "# #", "###" } },
            { '1', new[] { " #", "##", " #", " #", " #", " #", "##" } },
            { '2', new[] { "###", "  #", "  #", "###", "#  ", "#  ", "###" } },
            { '3', new[] { "###", "  #", "  #", " ##", "  #", "  #", "###" } },
            { '4', new[] { "# #", "# #", "# #", "###", "  #", "  #", "  #" } },
            { '5', new[] { "###", "#  ", "#  ", "###", "  #", "  #", "###" } },
            { '6', new[] { "###", "#  ", "#  ", "###", "# #", "# #", "###" } },
            { '7', new[] { "###", "  #", "  #", " # ", " # ", "#  ", "#  " } },
            { '8', new[] { "###", "# #", "# #", "###", "# #", "# #", "###" } },
            { '9', new[] { "###", "# #", "# #", "###", "  #", "  #", "###" } },
            { 'M', new[] { "# #", "###", "###", "# #", "# #", "# #", "# #" } },
            { 'G', new[] { "###", "#  ", "#  ", "# #", "# #", "# #", "###" } },
            { 'T', new[] { "###", " # ", " # ", " # ", " # ", " # ", " # " } },
            { 'k', new[] { "#  ", "#  ", "# #", "## ", "## ", "# #", "# #" } },
            { 'b', new[] { "#  ", "#  ", "#  ", "## ", "# #", "# #", "## " } },
            { '.', new[] { " ", " ", " ", " ", " ", " ", "#" } },
            { 'D', new[] { "## ", "# #", "# #", "# #", "# #", "# #", "## " } },
            { 'U', new[] { "# #", "# #", "# #", "# #", "# #", "# #", "###" } }
        };

        public static Icon Create(string download, string upload)
        {
            using (var bitmap = new Bitmap(16 * Scale, 16 * Scale, PixelFormat.Format32bppArgb))
            using (var graphics = Graphics.FromImage(bitmap))
            {
                DrawRow(graphics, download, 'D', 0);
                DrawRow(graphics, upload, 'U', 9);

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

        private static void DrawRow(Graphics graphics, string value, char direction, int y)
        {
            DrawGlyph(graphics, direction, 13, y);
            const int rateWidth = 12;
            int availableGaps = rateWidth;
            foreach (char character in value)
                availableGaps -= Glyphs[character][0].Length;

            int x = rateWidth;
            for (int index = value.Length - 1; index >= 0; index--)
            {
                char character = value[index];
                x -= Glyphs[character][0].Length;
                DrawGlyph(graphics, character, x, y);
                if (availableGaps > 0 && index > 0 && character != '.' && value[index - 1] != '.')
                {
                    x--;
                    availableGaps--;
                }
            }
        }

        private static void DrawGlyph(Graphics graphics, char character, int x, int y)
        {
            string[] rows = Glyphs[character];
            for (int row = 0; row < rows.Length; row++)
                for (int column = 0; column < rows[row].Length; column++)
                    if (rows[row][column] == '#')
                        graphics.FillRectangle(Brushes.White,
                            (x + column) * Scale, (y + row) * Scale, Scale, Scale);
        }

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DestroyIcon(IntPtr icon);
    }
}
