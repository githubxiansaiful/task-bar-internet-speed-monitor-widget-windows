# Speed Monitor for Windows 11

Exit any older copy of Speed Monitor, then double-click **SpeedMonitor.exe**. Look for the white two-line speed reading under the taskbar's **Show hidden icons** arrow. Drag it into the visible tray to place it beside the other system icons. Drag it back into the arrow menu to hide it.

The upper **D** row shows download and the lower **U** row shows upload. The tray icon abbreviates the readings to fit its square slot. Hover over the icon for full rows such as `100 Mb/s - D`, or click it for the details popup. Click the icon again to dismiss the popup.

The first launch registers Speed Monitor to run automatically when you sign in to Windows. Right-click the icon and clear **Start with Windows** to disable automatic startup. Choose **Exit** to close the current session of the monitor.

The app updates once per second using Windows network adapter counters. The readings include local network traffic on the adapters being monitored. The app measures current usage and performs no speed test.

To rebuild, run `powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1` from this folder. The script uses the .NET Framework compiler included with Windows. If the old EXE is running, exit it first or build to a different name with `-OutputName SpeedMonitor-Updated.exe`.
