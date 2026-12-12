# Speed Monitor for Windows 11

Exit any older copy of Speed Monitor, then double-click **SpeedMonitor.exe**. The two-line white readout appears inside the taskbar, just to the left of the system-tray arrow. When the taskbar has no room for the full readout, Speed Monitor uses a compact icon in the tray instead.

The upper **D** row shows download and the lower **U** row shows upload. Click the readout to open the details popup. Click it again, press **Esc**, or use the popup's close button to dismiss it. The readout stays visible while you view the details.

The first launch registers Speed Monitor to run automatically when you sign in to Windows. Right-click the readout and clear **Start with Windows** to disable automatic startup. Choose **Exit** to close the current session of the monitor.

The app updates once per second using Windows network adapter counters. The readings include local network traffic on the adapters being monitored. The app measures current usage and performs no speed test.

To rebuild, exit Speed Monitor and run `powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1` from this folder. The script uses the .NET Framework compiler included with Windows.
