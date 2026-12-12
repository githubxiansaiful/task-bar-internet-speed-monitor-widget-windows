# Speed Monitor for Windows 11

Double-click **SpeedMonitor.exe** to start it. Open the taskbar's **Show hidden icons** arrow to find the two-line speed badge. Drag the badge into the visible tray to keep it near the clock. Drag it back into the arrow menu to hide it again. You can also change this under **Settings → Personalization → Taskbar → Other system tray icons**.

The top blue row shows download speed. The bottom green row shows upload speed. Numbers without a suffix are in KB/s. **M** and **G** stand for MB/s and GB/s. Hover over the badge or click it for the full readings. Right-click and choose **Exit** to stop the monitor.

The app updates once per second using Windows network adapter counters. The readings include local network traffic on the adapters being monitored. The app measures current usage and performs no speed test.

To rebuild, run `powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1` from this folder. The script uses the .NET Framework compiler included with Windows.
