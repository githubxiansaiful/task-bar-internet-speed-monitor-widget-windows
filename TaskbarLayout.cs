using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Automation;
using System.Windows.Forms;

namespace TraySpeedMonitor
{
    internal sealed class TaskbarLayout
    {
        private static readonly Condition TrayMarkers = new OrCondition(
            Class("SystemTrayFrame"), Class("SystemTray.SystemTrayFrame"),
            Class("ChevronIconView"), Class("SystemTray.ChevronIconView"),
            Id("SystemTrayFrame"), Id("NotifyItemIcon"), Id("ControlCenterButton"),
            Id("NotificationCenterButton"));
        private static readonly Condition TaskButtons = new OrCondition(
            Type(ControlType.Button), Type(ControlType.ListItem), Type(ControlType.MenuItem));

        internal static Rectangle? FindSpace(int width, int height)
        {
            IntPtr taskbar = FindWindow("Shell_TrayWnd", null);
            Rectangle bar = BoundsOf(taskbar);
            if (bar.Width <= bar.Height)
                return null;

            Rectangle screen = Screen.FromRectangle(bar).Bounds;
            if (!IsWindowVisible(taskbar) || Rectangle.Intersect(bar, screen).Height < bar.Height)
                return Rectangle.Empty;

            IntPtr foreground = GetForegroundWindow();
            if (foreground != taskbar && foreground != GetShellWindow() && BoundsOf(foreground).Contains(screen))
                return Rectangle.Empty;

            try
            {
                AutomationElement root = AutomationElement.FromHandle(taskbar);
                int trayLeft = bar.Right;
                Rectangle nativeTray = BoundsOf(FindWindowEx(taskbar, IntPtr.Zero, "TrayNotifyWnd", null));
                if (IsTrayBounds(nativeTray, bar))
                    trayLeft = nativeTray.Left;
                foreach (Rectangle marker in VisibleBounds(root, TrayMarkers))
                    if (IsTrayBounds(marker, bar))
                        trayLeft = Math.Min(trayLeft, marker.Left);

                var buttons = new List<Rectangle>(VisibleBounds(root, TaskButtons));
                if (trayLeft == bar.Right || buttons.Count == 0)
                    return null;

                uint dpi = GetDpiForWindow(taskbar);
                double scale = dpi == 0 ? 1 : dpi / 96.0;
                return FindGap(bar, trayLeft, buttons, width, height, scale);
            }
            catch (ElementNotAvailableException)
            {
                return null;
            }
            catch (COMException)
            {
                return null;
            }
            catch (ArgumentException)
            {
                // Explorer can recreate the taskbar window during the lookup.
                return null;
            }
        }

        internal static Rectangle FindGap(Rectangle bar, int trayLeft, IEnumerable<Rectangle> buttons,
            int width, int height, double scale)
        {
            int occupiedRight = bar.Left;
            foreach (Rectangle button in buttons)
                if (button.Left < trayLeft && bar.IntersectsWith(button))
                    occupiedRight = Math.Max(occupiedRight, button.Right);

            int gap = (int)Math.Ceiling(8 * scale);
            int pixelWidth = (int)Math.Ceiling(width * scale);
            int pixelHeight = (int)Math.Ceiling(height * scale);
            int left = trayLeft - gap - pixelWidth;
            if (left < occupiedRight + gap || pixelHeight > bar.Height)
                return Rectangle.Empty;

            return new Rectangle(left, bar.Top + (bar.Height - pixelHeight) / 2, pixelWidth, pixelHeight);
        }

        private static IEnumerable<Rectangle> VisibleBounds(AutomationElement root, Condition condition)
        {
            var cache = new CacheRequest { AutomationElementMode = AutomationElementMode.None };
            cache.Add(AutomationElement.IsOffscreenProperty);
            cache.Add(AutomationElement.BoundingRectangleProperty);
            AutomationElementCollection elements;
            using (cache.Activate())
                elements = root.FindAll(TreeScope.Descendants, condition);

            foreach (AutomationElement element in elements)
            {
                var cached = element.Cached;
                var rect = cached.BoundingRectangle;
                if (!cached.IsOffscreen && !rect.IsEmpty)
                    yield return Rectangle.Round(new RectangleF((float)rect.X, (float)rect.Y,
                        (float)rect.Width, (float)rect.Height));
            }
        }

        private static bool IsTrayBounds(Rectangle bounds, Rectangle bar)
        {
            return bounds.Left >= bar.Left + bar.Width / 2 && bar.IntersectsWith(bounds);
        }

        private static Condition Class(string name)
        {
            return new PropertyCondition(AutomationElement.ClassNameProperty, name);
        }

        private static Condition Id(string id)
        {
            return new PropertyCondition(AutomationElement.AutomationIdProperty, id);
        }

        private static Condition Type(ControlType type)
        {
            return new PropertyCondition(AutomationElement.ControlTypeProperty, type);
        }

        private static Rectangle BoundsOf(IntPtr handle)
        {
            NativeRect rect;
            return handle != IntPtr.Zero && GetWindowRect(handle, out rect)
                ? Rectangle.FromLTRB(rect.Left, rect.Top, rect.Right, rect.Bottom)
                : Rectangle.Empty;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeRect
        {
            public int Left, Top, Right, Bottom;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindow(string className, string windowName);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string className, string windowName);
        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr handle, out NativeRect bounds);
        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr handle);
        [DllImport("user32.dll")]
        private static extern uint GetDpiForWindow(IntPtr handle);
        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")]
        private static extern IntPtr GetShellWindow();
    }
}
