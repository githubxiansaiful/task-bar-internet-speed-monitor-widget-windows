using System;
using Microsoft.Win32;

namespace TraySpeedMonitor
{
    internal static class StartupRegistration
    {
        private const string SettingsKey = @"Software\TraySpeedMonitor";
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string Initialized = "StartupConfigured";
        private const string Entry = "Speed Monitor";

        public static bool Initialize(string executablePath)
        {
            using (RegistryKey settings = Registry.CurrentUser.CreateSubKey(SettingsKey))
            using (RegistryKey run = Registry.CurrentUser.CreateSubKey(RunKey))
                return Initialize(settings, run, executablePath);
        }

        internal static bool Initialize(RegistryKey settings, RegistryKey run, string executablePath)
        {
            string current = run.GetValue(Entry) as string;
            if (settings.GetValue(Initialized) == null)
            {
                SetEnabled(settings, run, executablePath, true);
                return true;
            }

            if (current == null)
                return false;

            string command = StartupCommand(executablePath);
            if (!string.Equals(current, command, StringComparison.OrdinalIgnoreCase))
                run.SetValue(Entry, command, RegistryValueKind.String);
            return true;
        }

        public static void SetEnabled(string executablePath, bool enabled)
        {
            using (RegistryKey settings = Registry.CurrentUser.CreateSubKey(SettingsKey))
            using (RegistryKey run = Registry.CurrentUser.CreateSubKey(RunKey))
                SetEnabled(settings, run, executablePath, enabled);
        }

        internal static void SetEnabled(RegistryKey settings, RegistryKey run, string executablePath, bool enabled)
        {
            if (enabled)
                run.SetValue(Entry, StartupCommand(executablePath), RegistryValueKind.String);
            else
                run.DeleteValue(Entry, false);

            settings.SetValue(Initialized, 1, RegistryValueKind.DWord);
        }

        private static string StartupCommand(string executablePath)
        {
            return "\"" + executablePath + "\"";
        }
    }
}
