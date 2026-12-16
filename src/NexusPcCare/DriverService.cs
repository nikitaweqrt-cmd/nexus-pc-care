using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Management;

namespace NexusPcCare
{
    internal sealed class GraphicsDriver
    {
        public string DeviceName;
        public string DeviceId;
        public string Manufacturer;
        public string Version;
        public DateTime? DriverDate;
        public bool IsSigned;
        public string Signer;
        public uint ProblemCode;
    }

    internal sealed class GraphicsScanResult
    {
        public List<GraphicsDriver> Devices = new List<GraphicsDriver>();
        public int DevicesWithWarnings;
        public string Warning;
    }

    internal static class DriverService
    {
        public static GraphicsScanResult ScanGraphicsDevices()
        {
            GraphicsScanResult result = new GraphicsScanResult();
            Dictionary<string, uint> problemCodes = new Dictionary<string, uint>(StringComparer.OrdinalIgnoreCase);
            try
            {
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT PNPDeviceID, ConfigManagerErrorCode FROM Win32_PnPEntity WHERE ConfigManagerErrorCode <> 0"))
                using (ManagementObjectCollection devices = searcher.Get())
                {
                    foreach (ManagementObject device in devices)
                    using (device)
                    {
                        string id = ReadString(device, "PNPDeviceID");
                        uint code = ReadUInt(device, "ConfigManagerErrorCode");
                        if (!String.IsNullOrEmpty(id)) problemCodes[id] = code;
                    }
                }
            }
            catch (Exception ex) { result.Warning = "Windows could not read device status details: " + ex.Message; }

            try
            {
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT DeviceName, DeviceID, Manufacturer, DriverVersion, DriverDate, IsSigned, Signer FROM Win32_PnPSignedDriver WHERE DeviceClass='DISPLAY'"))
                using (ManagementObjectCollection drivers = searcher.Get())
                {
                    foreach (ManagementObject driver in drivers)
                    using (driver)
                    {
                        GraphicsDriver item = new GraphicsDriver();
                        item.DeviceName = First(ReadString(driver, "DeviceName"), "Graphics device");
                        item.DeviceId = ReadString(driver, "DeviceID");
                        item.Manufacturer = ReadString(driver, "Manufacturer");
                        item.Version = ReadString(driver, "DriverVersion");
                        item.DriverDate = ReadDate(driver, "DriverDate");
                        item.IsSigned = ReadBool(driver, "IsSigned");
                        item.Signer = ReadString(driver, "Signer");
                        uint problem;
                        if (!String.IsNullOrEmpty(item.DeviceId) && problemCodes.TryGetValue(item.DeviceId, out problem)) item.ProblemCode = problem;
                        result.Devices.Add(item);
                    }
                }
            }
            catch (Exception ex)
            {
                result.Warning = "Windows could not read graphics driver details: " + ex.Message;
            }

            if (result.Devices.Count == 0 && String.IsNullOrEmpty(result.Warning))
            {
                try
                {
                    using (ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT Name, PNPDeviceID, DriverVersion, DriverDate, Status, ConfigManagerErrorCode FROM Win32_VideoController"))
                    using (ManagementObjectCollection devices = searcher.Get())
                    {
                        foreach (ManagementObject device in devices)
                        using (device)
                        {
                            GraphicsDriver item = new GraphicsDriver();
                            item.DeviceName = First(ReadString(device, "Name"), "Graphics device");
                            item.DeviceId = ReadString(device, "PNPDeviceID");
                            item.Version = ReadString(device, "DriverVersion");
                            item.DriverDate = ReadDate(device, "DriverDate");
                            item.Manufacturer = "Windows device information";
                            item.IsSigned = false;
                            item.ProblemCode = ReadUInt(device, "ConfigManagerErrorCode");
                            result.Devices.Add(item);
                        }
                    }
                }
                catch (Exception ex) { result.Warning = "Windows could not read graphics devices: " + ex.Message; }
            }

            result.Devices = result.Devices.OrderByDescending(delegate(GraphicsDriver item) { return item.ProblemCode != 0; })
                .ThenBy(delegate(GraphicsDriver item) { return item.DeviceName; }, StringComparer.OrdinalIgnoreCase).ToList();
            result.DevicesWithWarnings = result.Devices.Count(delegate(GraphicsDriver item) { return item.ProblemCode != 0; });
            return result;
        }

        public static string FindNvidiaApp()
        {
            string[] roots = new string[]
            {
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)
            };
            foreach (string root in roots)
            {
                if (String.IsNullOrEmpty(root)) continue;
                string[] candidates = new string[]
                {
                    Path.Combine(root, "NVIDIA Corporation", "NVIDIA App", "CEF", "NVIDIA App.exe"),
                    Path.Combine(root, "NVIDIA Corporation", "NVIDIA App", "NVIDIA App.exe")
                };
                foreach (string candidate in candidates) if (File.Exists(candidate)) return candidate;
            }
            return null;
        }

        private static string ReadString(ManagementBaseObject row, string name)
        {
            try { return Convert.ToString(row[name]); }
            catch { return ""; }
        }

        private static uint ReadUInt(ManagementBaseObject row, string name)
        {
            try { return Convert.ToUInt32(row[name]); }
            catch { return 0; }
        }

        private static bool ReadBool(ManagementBaseObject row, string name)
        {
            try { return Convert.ToBoolean(row[name]); }
            catch { return false; }
        }

        private static DateTime? ReadDate(ManagementBaseObject row, string name)
        {
            try
            {
                string value = Convert.ToString(row[name]);
                if (String.IsNullOrEmpty(value)) return null;
                return ManagementDateTimeConverter.ToDateTime(value);
            }
            catch { return null; }
        }

        private static string First(string value, string fallback) { return String.IsNullOrWhiteSpace(value) ? fallback : value; }
    }
}
