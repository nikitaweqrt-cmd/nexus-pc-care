using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Xml.Serialization;

namespace NexusPcCare
{
    public sealed class StartupItem
    {
        public string Id;
        public string Name;
        public string Source;
        public string Command;
        public string OriginalPath;
        public string BackupPath;
        public RegistryValueKind ValueKind;
        public bool Enabled;
    }

    [XmlRoot("StartupState")]
    public sealed class StartupState
    {
        public List<StartupItem> Items = new List<StartupItem>();
    }

    internal sealed class PowerPlan
    {
        public string Guid;
        public string Name;
        public override string ToString() { return Name; }
    }

    [XmlRoot("AppearanceBackup")]
    public sealed class AppearanceBackup
    {
        public bool Captured;
        public bool HasAppsTheme;
        public int AppsTheme;
        public bool HasSystemTheme;
        public int SystemTheme;
        public bool HasTransparency;
        public int Transparency;
    }

    [XmlRoot("PowerBackup")]
    public sealed class PowerBackup
    {
        public string PreviousGuid;
    }

    internal static class WindowsActions
    {
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string PersonalizeKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
        private const uint WmSettingChange = 0x001A;
        private static readonly string AppFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NexusPcCare");
        private static readonly string StartupStatePath = Path.Combine(AppFolder, "startup.xml");
        private static readonly string StartupBackupFolder = Path.Combine(AppFolder, "DisabledStartup");
        private static readonly string AppearancePath = Path.Combine(AppFolder, "appearance.xml");
        private static readonly string PowerPath = Path.Combine(AppFolder, "power.xml");

        public static List<StartupItem> GetStartupItems()
        {
            List<StartupItem> items = new List<StartupItem>();
            StartupState state = LoadXml<StartupState>(StartupStatePath) ?? new StartupState();

            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                {
                    if (key != null)
                    {
                        foreach (string name in key.GetValueNames())
                        {
                            string id = "Run|" + name;
                            
                            StartupItem item = new StartupItem();
                            item.Id = id;
                            item.Name = name;
                            item.Source = "User Run key";
                            item.Command = Convert.ToString(key.GetValue(name, "", RegistryValueOptions.DoNotExpandEnvironmentNames));
                            item.ValueKind = key.GetValueKind(name);
                            item.Enabled = true;
                            items.Add(item);
                        }
                    }
                }
            }
            catch { }

            string startupFolder = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
            try
            {
                if (Directory.Exists(startupFolder))
                {
                    foreach (string file in Directory.GetFiles(startupFolder))
                    {
                        string id = "Folder|" + file;
                        
                        StartupItem item = new StartupItem();
                        item.Id = id;
                        item.Name = Path.GetFileNameWithoutExtension(file);
                        item.Source = "Startup folder";
                        item.OriginalPath = file;
                        item.Enabled = true;
                        items.Add(item);
                    }
                }
            }
            catch { }

            foreach (StartupItem disabled in state.Items)
            {
                StartupItem copy = Clone(disabled);
                copy.Enabled = false;
                items.Add(copy);
            }
            return items.OrderBy(delegate(StartupItem i) { return i.Name; }, StringComparer.OrdinalIgnoreCase).ToList();
        }

        public static bool SetStartupEnabled(StartupItem item, bool enabled, out string error)
        {
            error = null;
            if (item == null) { error = "Select a startup item first."; return false; }
            StartupState state = LoadXml<StartupState>(StartupStatePath) ?? new StartupState();
            StartupItem saved = state.Items.FirstOrDefault(delegate(StartupItem x) { return String.Equals(x.Id, item.Id, StringComparison.OrdinalIgnoreCase); });
            if (enabled == item.Enabled) return true;

            try
            {
                if (!enabled)
                {
                    StartupItem backup = Clone(item);
                    backup.Enabled = false;
                    if (item.Source == "User Run key")
                    {
                        using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
                        {
                            if (key == null || !key.GetValueNames().Contains(item.Name, StringComparer.OrdinalIgnoreCase))
                                throw new InvalidOperationException("This startup entry has already changed.");
                            backup.Command = Convert.ToString(key.GetValue(item.Name, "", RegistryValueOptions.DoNotExpandEnvironmentNames));
                            backup.ValueKind = key.GetValueKind(item.Name);
                            state.Items.RemoveAll(delegate(StartupItem x) { return String.Equals(x.Id, item.Id, StringComparison.OrdinalIgnoreCase); });
                            state.Items.Add(backup);
                            SaveXml(StartupStatePath, state);
                            key.DeleteValue(item.Name, false);
                        }
                    }
                    else
                    {
                        if (String.IsNullOrEmpty(item.OriginalPath) || !File.Exists(item.OriginalPath))
                            throw new FileNotFoundException("The startup shortcut is no longer available.");
                        Directory.CreateDirectory(StartupBackupFolder);
                        backup.BackupPath = Path.Combine(StartupBackupFolder, Guid.NewGuid().ToString("N") + Path.GetExtension(item.OriginalPath));
                        state.Items.RemoveAll(delegate(StartupItem x) { return String.Equals(x.Id, item.Id, StringComparison.OrdinalIgnoreCase); });
                            state.Items.Add(backup);
                        SaveXml(StartupStatePath, state);
                        File.Move(item.OriginalPath, backup.BackupPath);
                    }
                    return true;
                }

                if (saved == null) { error = "No saved restore copy was found for this entry."; return false; }
                if (saved.Source == "User Run key")
                {
                    using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKeyPath))
                    {
                        if (key.GetValueNames().Contains(saved.Name, StringComparer.OrdinalIgnoreCase))
                            throw new IOException("A startup entry with this name already exists. It was left unchanged; remove or rename it before restoring the saved entry.");
                        key.SetValue(saved.Name, saved.Command ?? "", saved.ValueKind);
                    }
                }
                else
                {
                    if (String.IsNullOrEmpty(saved.BackupPath) || !File.Exists(saved.BackupPath))
                        throw new FileNotFoundException("The saved startup shortcut is missing.");
                    if (File.Exists(saved.OriginalPath))
                        throw new IOException("A file already exists at the original startup location. Rename it before restoring.");
                    Directory.CreateDirectory(Path.GetDirectoryName(saved.OriginalPath));
                    File.Move(saved.BackupPath, saved.OriginalPath);
                }
                state.Items.Remove(saved);
                SaveXml(StartupStatePath, state);
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        public static AppearanceBackup GetAppearanceBackup()
        {
            return LoadXml<AppearanceBackup>(AppearancePath);
        }

        public static bool ApplyAppearance(bool dark, bool transparency, out string error)
        {
            error = null;
            try
            {
                AppearanceBackup backup = LoadXml<AppearanceBackup>(AppearancePath);
                if (backup == null || !backup.Captured)
                {
                    backup = CaptureAppearance();
                    SaveXml(AppearancePath, backup);
                }
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(PersonalizeKeyPath))
                {
                    key.SetValue("AppsUseLightTheme", dark ? 0 : 1, RegistryValueKind.DWord);
                    key.SetValue("SystemUsesLightTheme", dark ? 0 : 1, RegistryValueKind.DWord);
                    key.SetValue("EnableTransparency", transparency ? 1 : 0, RegistryValueKind.DWord);
                }
                BroadcastSettingChange();
                return true;
            }
            catch (Exception ex) { error = ex.Message; return false; }
        }

        public static bool RestoreAppearance(out string error)
        {
            error = null;
            AppearanceBackup backup = LoadXml<AppearanceBackup>(AppearancePath);
            if (backup == null || !backup.Captured) { error = "No saved previous appearance was found."; return false; }
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(PersonalizeKeyPath))
                {
                    RestoreValue(key, "AppsUseLightTheme", backup.HasAppsTheme, backup.AppsTheme);
                    RestoreValue(key, "SystemUsesLightTheme", backup.HasSystemTheme, backup.SystemTheme);
                    RestoreValue(key, "EnableTransparency", backup.HasTransparency, backup.Transparency);
                }
                File.Delete(AppearancePath);
                BroadcastSettingChange();
                return true;
            }
            catch (Exception ex) { error = ex.Message; return false; }
        }

        private static AppearanceBackup CaptureAppearance()
        {
            AppearanceBackup backup = new AppearanceBackup();
            backup.Captured = true;
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(PersonalizeKeyPath, false))
            {
                if (key != null)
                {
                    backup.HasAppsTheme = TryReadDword(key, "AppsUseLightTheme", out backup.AppsTheme);
                    backup.HasSystemTheme = TryReadDword(key, "SystemUsesLightTheme", out backup.SystemTheme);
                    backup.HasTransparency = TryReadDword(key, "EnableTransparency", out backup.Transparency);
                }
            }
            return backup;
        }

        private static bool TryReadDword(RegistryKey key, string name, out int value)
        {
            value = 0;
            try
            {
                object raw = key.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                if (raw == null) return false;
                value = Convert.ToInt32(raw);
                return true;
            }
            catch { return false; }
        }

        private static void RestoreValue(RegistryKey key, string name, bool existed, int value)
        {
            if (existed) key.SetValue(name, value, RegistryValueKind.DWord);
            else key.DeleteValue(name, false);
        }

        private static void BroadcastSettingChange()
        {
            UIntPtr result;
            SendMessageTimeout(new IntPtr(0xffff), WmSettingChange, UIntPtr.Zero, "ImmersiveColorSet", 0x0002, 1000, out result);
        }

        public static List<PowerPlan> GetPowerPlans()
        {
            List<PowerPlan> plans = new List<PowerPlan>();
            string output = RunPowerCfg("/list");
            Regex regex = new Regex(@"([0-9a-fA-F-]{36})\s+\((.*)\)");
            foreach (Match match in regex.Matches(output ?? ""))
            {
                PowerPlan plan = new PowerPlan();
                plan.Guid = match.Groups[1].Value;
                plan.Name = match.Groups[2].Value;
                plans.Add(plan);
            }
            return plans;
        }

        public static string GetActivePowerPlanGuid()
        {
            string output = RunPowerCfg("/getactivescheme");
            Match match = Regex.Match(output ?? "", @"([0-9a-fA-F-]{36})");
            return match.Success ? match.Groups[1].Value : null;
        }

        public static string GetSavedPowerPlanGuid()
        {
            PowerBackup backup = LoadXml<PowerBackup>(PowerPath);
            return backup == null ? null : backup.PreviousGuid;
        }

        public static bool SetPowerPlan(string guid, out string error)
        {
            error = null;
            if (String.IsNullOrEmpty(guid)) { error = "Choose a power plan first."; return false; }
            try
            {
                string current = GetActivePowerPlanGuid();
                if (String.Equals(current, guid, StringComparison.OrdinalIgnoreCase)) return true;
                PowerBackup backup = LoadXml<PowerBackup>(PowerPath);
                if (backup == null || String.IsNullOrEmpty(backup.PreviousGuid))
                {
                    backup = new PowerBackup();
                    backup.PreviousGuid = current;
                    SaveXml(PowerPath, backup);
                }
                return SwitchPowerPlan(guid, out error);
            }
            catch (Exception ex) { error = ex.Message; return false; }
        }

        public static bool SwitchPowerPlan(string guid, out string error)
        {
            error = null;
            if (String.IsNullOrEmpty(guid)) { error = "Choose a power plan first."; return false; }
            try
            {
                string current = GetActivePowerPlanGuid();
                if (String.Equals(current, guid, StringComparison.OrdinalIgnoreCase)) return true;
                RunPowerCfg("/setactive " + guid);
                string after = GetActivePowerPlanGuid();
                if (!String.Equals(after, guid, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Windows did not switch to that power plan.");
                return true;
            }
            catch (Exception ex) { error = ex.Message; return false; }
        }

        public static bool RestorePowerPlan(out string error)
        {
            error = null;
            PowerBackup backup = LoadXml<PowerBackup>(PowerPath);
            if (backup == null || String.IsNullOrEmpty(backup.PreviousGuid)) { error = "No previous power plan is saved."; return false; }
            try
            {
                RunPowerCfg("/setactive " + backup.PreviousGuid);
                if (!String.Equals(GetActivePowerPlanGuid(), backup.PreviousGuid, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Windows could not restore the saved power plan.");
                File.Delete(PowerPath);
                return true;
            }
            catch (Exception ex) { error = ex.Message; return false; }
        }

        private static string RunPowerCfg(string arguments)
        {
            ProcessStartInfo info = new ProcessStartInfo();
            info.FileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "powercfg.exe");
            info.Arguments = arguments;
            info.UseShellExecute = false;
            info.CreateNoWindow = true;
            info.RedirectStandardOutput = true;
            info.RedirectStandardError = true;
            using (Process process = Process.Start(info))
            {
                string output = process.StandardOutput.ReadToEnd();
                string error = process.StandardError.ReadToEnd();
                if (!process.WaitForExit(5000)) { try { process.Kill(); } catch { } throw new TimeoutException("Windows power settings took too long to respond."); }
                if (process.ExitCode != 0) throw new InvalidOperationException(String.IsNullOrEmpty(error) ? output : error);
                return output;
            }
        }

        private static T LoadXml<T>(string path) where T : class
        {
            try
            {
                if (!File.Exists(path)) return null;
                using (FileStream stream = File.OpenRead(path))
                    return (T)new XmlSerializer(typeof(T)).Deserialize(stream);
            }
            catch { return null; }
        }

        private static void SaveXml<T>(string path, T value)
        {
            Directory.CreateDirectory(AppFolder);
            string temp = path + ".new";
            using (FileStream stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
                new XmlSerializer(typeof(T)).Serialize(stream, value);
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
        }

        private static StartupItem Clone(StartupItem item)
        {
            StartupItem clone = new StartupItem();
            clone.Id = item.Id;
            clone.Name = item.Name;
            clone.Source = item.Source;
            clone.Command = item.Command;
            clone.OriginalPath = item.OriginalPath;
            clone.BackupPath = item.BackupPath;
            clone.ValueKind = item.ValueKind;
            clone.Enabled = item.Enabled;
            return clone;
        }

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr SendMessageTimeout(IntPtr hWnd, uint msg, UIntPtr wParam, string lParam, uint flags, uint timeout, out UIntPtr result);
    }
}
