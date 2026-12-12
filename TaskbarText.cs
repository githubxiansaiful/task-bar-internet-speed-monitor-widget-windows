using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Rectangle = System.Drawing.Rectangle;

namespace TraySpeedMonitor
{
    internal sealed class TaskbarText : Window
    {
        internal const int TextWidth = 112;
        internal const int TextHeight = 32;
        private const int ExtendedStyle = -20;
        private const int NoActivateStyle = 0x08000000;
        private const int ToolWindowStyle = 0x00000080;
        private const int MouseActivate = 0x0021;
        private const int DoNotActivate = 3;
        private const uint KeepFocus = 0x0010;
        private const uint KeepBounds = 0x0001 | 0x0002;
        private const uint RootWindow = 2;
        private static readonly IntPtr TopmostWindow = new IntPtr(-1);
        private readonly TextBlock download = CreateLine();
        private readonly TextBlock upload = CreateLine();
        private IntPtr handle;

        public Rectangle Position { get; private set; }

        public TaskbarText()
        {
            Title = "Speed Monitor";
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ShowInTaskbar = false;
            ShowActivated = false;
            Topmost = true;
            Left = -32000;
            Top = -32000;
            Width = TextWidth;
            Height = TextHeight;

            var lines = new StackPanel
            {
                // A fully transparent pixel in a layered window passes mouse clicks
                // to Explorer. One level of alpha makes the entire readout clickable.
                Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0))
            };
            TextOptions.SetTextRenderingMode(lines, TextRenderingMode.Grayscale);
            lines.Children.Add(download);
            lines.Children.Add(upload);
            Content = lines;
        }

        public void SetRates(string down, string up)
        {
            SetLine(download, down + " - D");
            SetLine(upload, up + " - U");
        }

        public bool Place(Rectangle next)
        {
            if (next.IsEmpty)
            {
                if (IsVisible)
                    Hide();
                Position = Rectangle.Empty;
                return false;
            }

            if (next == Position && IsVisible)
                return true;

            if (handle == IntPtr.Zero)
                new WindowInteropHelper(this).EnsureHandle();
            if (!SetWindowPos(handle, TopmostWindow, next.X, next.Y, next.Width, next.Height, KeepFocus))
                return IsVisible;

            Position = next;
            if (!IsVisible)
                Show();
            return true;
        }

        public void RestoreLayer()
        {
            if (IsVisible)
                SetWindowPos(handle, TopmostWindow, 0, 0, 0, 0, KeepFocus | KeepBounds);
        }

        public void CheckTaskbarLayer()
        {
            if (!IsVisible || Position.IsEmpty)
                return;

            // Explorer can raise the taskbar over a visible window without moving it.
            // Only raise the readout if the taskbar itself covers its center.
            var center = new System.Drawing.Point(Position.Left + Position.Width / 2,
                Position.Top + Position.Height / 2);
            IntPtr covering = WindowFromPoint(center);
            if (covering == handle || covering == IntPtr.Zero)
                return;

            IntPtr root = GetAncestor(covering, RootWindow);
            if (root != IntPtr.Zero && root == FindWindow("Shell_TrayWnd", null))
                RestoreLayer();
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            handle = new WindowInteropHelper(this).Handle;
            int style = GetWindowLong(handle, ExtendedStyle);
            SetWindowLong(handle, ExtendedStyle, style | NoActivateStyle | ToolWindowStyle);
            HwndSource.FromHwnd(handle).AddHook(WindowMessage);
        }

        private static IntPtr WindowMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (message == MouseActivate)
            {
                handled = true;
                return new IntPtr(DoNotActivate);
            }

            return IntPtr.Zero;
        }

        private static void SetLine(TextBlock line, string value)
        {
            if (line.Text != value)
                line.Text = value;
        }

        private static TextBlock CreateLine()
        {
            return new TextBlock
            {
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 12,
                Foreground = Brushes.White,
                TextAlignment = TextAlignment.Right,
                Height = TextHeight / 2
            };
        }

        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
        private static extern int GetWindowLong(IntPtr window, int index);
        [DllImport("user32.dll")]
        private static extern IntPtr WindowFromPoint(System.Drawing.Point point);
        [DllImport("user32.dll")]
        private static extern IntPtr GetAncestor(IntPtr window, uint flags);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindow(string className, string windowName);
        [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
        private static extern int SetWindowLong(IntPtr window, int index, int value);
        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr window, IntPtr insertAfter, int x, int y, int width, int height, uint flags);
    }
}
