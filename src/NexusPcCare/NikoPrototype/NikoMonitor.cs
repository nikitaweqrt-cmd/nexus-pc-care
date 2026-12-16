using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace NexusPcCare
{
    public delegate void AlertRaisedEventHandler(object sender, string message);

    public class NikoMonitor : IDisposable
    {
        public event AlertRaisedEventHandler AlertRaised;

        private System.Threading.Timer monitorTimer;
        private PerformanceCounter memoryCounter;
        private int consecutiveMemoryHigh;
        private volatile bool running;
        private readonly object muteLock;
        private readonly Dictionary<string, DateTime> mutedAlerts;

        private const int CHECK_INTERVAL = 5000;
        private const double DISK_THRESHOLD = 15.0;
        private const float MEMORY_THRESHOLD = 90.0f;

        public NikoMonitor()
        {
            muteLock = new object();
            mutedAlerts = new Dictionary<string, DateTime>();
            consecutiveMemoryHigh = 0;

            try
            {
                memoryCounter = new PerformanceCounter(
                    "Memory", "% Committed Bytes In Use");
                memoryCounter.NextValue();
            }
            catch
            {
                memoryCounter = null;
            }
        }

        public void Start()
        {
            if (running)
                return;

            running = true;
            monitorTimer = new System.Threading.Timer(
                MonitorCallback, null, 0, CHECK_INTERVAL);
        }

        public void Stop()
        {
            running = false;

            if (monitorTimer != null)
                monitorTimer.Change(Timeout.Infinite, Timeout.Infinite);
        }

        private void MonitorCallback(object state)
        {
            if (!running)
                return;

            try
            {
                CheckDiskSpace();
                CheckMemory();
            }
            catch
            {
                // Monitoring failures must not crash the host application.
            }
        }

        private void CheckDiskSpace()
        {
            string systemDrive =
                Environment.GetEnvironmentVariable("SystemDrive");

            if (String.IsNullOrEmpty(systemDrive))
                return;

            DriveInfo drive = new DriveInfo(systemDrive + "\\");
            if (!drive.IsReady || drive.TotalSize <= 0)
                return;

            double freePercent =
                ((double)drive.AvailableFreeSpace / (double)drive.TotalSize) * 100.0;
            double usedPercent = 100.0 - freePercent;

            if (freePercent < DISK_THRESHOLD && !IsMuted("Disk"))
            {
                string message = String.Format(
                    "Disk is almost full — {0}% used",
                    Math.Round(usedPercent));
                RaiseAlert(message);
            }
        }

        private void CheckMemory()
        {
            if (memoryCounter == null)
                return;

            float memoryUsage = memoryCounter.NextValue();

            if (memoryUsage > MEMORY_THRESHOLD)
            {
                consecutiveMemoryHigh++;

                if (consecutiveMemoryHigh == 2 && !IsMuted("Memory"))
                    RaiseAlert("Memory is running high");
            }
            else
            {
                consecutiveMemoryHigh = 0;
            }
        }

        private void RaiseAlert(string message)
        {
            AlertRaisedEventHandler handler = AlertRaised;
            if (handler != null)
                handler(this, message);
        }

        public bool IsMuted(string alertType)
        {
            lock (muteLock)
            {
                if (!mutedAlerts.ContainsKey(alertType))
                    return false;

                if (DateTime.Now >= mutedAlerts[alertType])
                {
                    mutedAlerts.Remove(alertType);
                    return false;
                }

                return true;
            }
        }

        public void Mute(string alertType, TimeSpan duration)
        {
            if (String.IsNullOrEmpty(alertType))
                return;

            lock (muteLock)
            {
                mutedAlerts[alertType] = DateTime.Now.Add(duration);
            }
        }

        public void Dispose()
        {
            Stop();

            if (monitorTimer != null)
            {
                monitorTimer.Dispose();
                monitorTimer = null;
            }

            if (memoryCounter != null)
            {
                memoryCounter.Dispose();
                memoryCounter = null;
            }

            lock (muteLock)
            {
                mutedAlerts.Clear();
            }
        }
    }
}