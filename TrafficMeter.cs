using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.NetworkInformation;

namespace TraySpeedMonitor
{
    internal sealed class TrafficMeter
    {
        private Dictionary<string, Traffic> previous;
        private long previousTimestamp;

        public Traffic Sample()
        {
            var current = new Dictionary<string, Traffic>();
            try
            {
                foreach (NetworkInterface adapter in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (adapter.OperationalStatus != OperationalStatus.Up ||
                        adapter.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                        adapter.NetworkInterfaceType == NetworkInterfaceType.Tunnel)
                        continue;

                    try
                    {
                        if (adapter.GetIPProperties().GatewayAddresses.Count == 0)
                            continue;

                        IPInterfaceStatistics counters = adapter.GetIPStatistics();
                        current[adapter.Id] = new Traffic(counters.BytesReceived, counters.BytesSent);
                    }
                    catch (NetworkInformationException)
                    {
                        // The interface can disappear between enumeration and the read.
                    }
                }
            }
            catch (NetworkInformationException)
            {
                // Reestablish the baseline when Windows can enumerate adapters again.
            }

            long timestamp = Stopwatch.GetTimestamp();
            double seconds = (timestamp - previousTimestamp) / (double)Stopwatch.Frequency;
            Traffic rate = Measure(current, previous, seconds);
            previous = current;
            previousTimestamp = timestamp;
            return rate;
        }

        internal static Traffic Measure(Dictionary<string, Traffic> current,
            Dictionary<string, Traffic> previous, double seconds)
        {
            if (previous == null || seconds <= 0)
                return new Traffic();

            double downloaded = 0;
            double uploaded = 0;
            foreach (KeyValuePair<string, Traffic> adapter in current)
            {
                Traffic baseline;
                if (!previous.TryGetValue(adapter.Key, out baseline))
                    continue;

                downloaded += Math.Max(0, adapter.Value.Download - baseline.Download);
                uploaded += Math.Max(0, adapter.Value.Upload - baseline.Upload);
            }

            return new Traffic(downloaded / seconds, uploaded / seconds);
        }
    }

    internal struct Traffic
    {
        public readonly double Download;
        public readonly double Upload;

        public Traffic(double download, double upload)
        {
            Download = download;
            Upload = upload;
        }
    }
}
