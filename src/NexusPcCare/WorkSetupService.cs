using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace NexusPcCare
{
    internal sealed class SavedPriority
    {
        public int ProcessId;
        public uint Priority;
    }

    internal sealed class WorkSetupState
    {
        public bool IsOn;
        public DateTime TurnedOnAt;
        public string PreviousPowerPlanGuid;
        public bool HadScreenSaverSetting;
        public bool PreviousScreenSaverActive;
        public bool HadBeep;
        public bool PreviousBeep;
        public List<SavedPriority> Priorities = new List<SavedPriority>();
    }

    // One-click focus mode. Every change is stored on WorkSetupState and undone on turn-off.
    // Nothing here needs administrator rights.
    internal sealed class WorkSetupService
    {
        private const string HighPerformancePlan = "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c";
        private const uint SpiGetBeep = 0x0001;
        private const uint SpiSetBeep = 0x0002;
        private const uint SpiGetScreenSaveActive = 0x0010;
        private const uint SpiSetScreenSaveActive = 0x0011;
        private const uint SpifSendChange = 0x0002;
        private const uint EsContinuous = 0x80000000;
        private const uint EsSystemRequired = 0x00000001;
        private const uint EsDisplayRequired = 0x00000002;
        private const uint ProcessQueryLimited = 0x1000;
        private const uint ProcessQuery = 0x0400;
        private const uint ProcessSetInformation = 0x0200;
        private const uint IdlePriority = 0x00000040;
        private const uint BelowNormalPriority = 0x00004000;

        private readonly Timer keepAwakeTimer;
        private WorkSetupState state = new WorkSetupState();
        private bool timerDisposed;

        public WorkSetupService()
        {
            keepAwakeTimer = new Timer();
            keepAwakeTimer.Interval = 30000;
            keepAwakeTimer.Tick += delegate
            {
                SetThreadExecutionState(EsContinuous | EsSystemRequired | EsDisplayRequired);
            };
        }

        public bool IsOn { get { return state.IsOn; } }
        public DateTime TurnedOnAt { get { return state.TurnedOnAt; } }

        public string ApplyOn()
        {
            if (state.IsOn) return null;
            WorkSetupState next = new WorkSetupState();
            List<string> notes = new List<string>();
            bool powerChanged = false;
            bool saverChanged = false;
            bool beepChanged = false;
            try
            {
                string currentPlan = WindowsActions.GetActivePowerPlanGuid();
                next.PreviousPowerPlanGuid = currentPlan;
                if (String.IsNullOrEmpty(currentPlan))
                    notes.Add("Power plan: Windows did not report the active plan.");
                else
                {
                    string error;
                    if (WindowsActions.SwitchPowerPlan(HighPerformancePlan, out error))
                        powerChanged = !String.Equals(currentPlan, HighPerformancePlan, StringComparison.OrdinalIgnoreCase);
                    else
                        notes.Add("Power plan: " + error);
                }

                bool saverOn = false;
                if (SystemParametersInfo(SpiGetScreenSaveActive, 0, ref saverOn, 0))
                {
                    next.HadScreenSaverSetting = true;
                    next.PreviousScreenSaverActive = saverOn;
                    if (SystemParametersInfo(SpiSetScreenSaveActive, 0, IntPtr.Zero, SpifSendChange))
                        saverChanged = true;
                    else
                        notes.Add("Screensaver could not be turned off.");
                }
                else notes.Add("Screensaver setting could not be read.");

                bool beepOn = false;
                if (SystemParametersInfo(SpiGetBeep, 0, ref beepOn, 0))
                {
                    next.HadBeep = true;
                    next.PreviousBeep = beepOn;
                    if (SystemParametersInfo(SpiSetBeep, 0, IntPtr.Zero, SpifSendChange))
                        beepChanged = true;
                    else
                        notes.Add("Notification beep could not be muted.");
                }
                else notes.Add("Notification beep setting could not be read.");

                LowerPriorities(next, notes);
                next.IsOn = true;
                next.TurnedOnAt = DateTime.Now;
                state = next;
            }
            catch (Exception ex)
            {
                if (!powerChanged) next.PreviousPowerPlanGuid = null;
                if (!saverChanged) next.HadScreenSaverSetting = false;
                if (!beepChanged) next.HadBeep = false;
                List<string> rollbackNotes = TryRollback(next, powerChanged, saverChanged, beepChanged);
                if (HasPendingRestore(next))
                {
                    next.IsOn = true;
                    next.TurnedOnAt = DateTime.Now;
                    state = next;
                }
                else state = new WorkSetupState();
                string message = "Work mode could not be turned on: " + ex.Message;
                if (rollbackNotes.Count > 0) message += " Some changes still need restoration. Turn Work Setup off to retry. " + String.Join(" ", rollbackNotes.ToArray());
                return message;
            }

            if (notes.Count == 0) return null;
            return "Work mode is on. " + String.Join(" ", notes.ToArray());
        }

        public string ApplyOff()
        {
            if (!state.IsOn) return null;
            WorkSetupState previous = state;
            List<string> notes = new List<string>();
            try
            {
                if (!String.IsNullOrEmpty(previous.PreviousPowerPlanGuid))
                {
                    string error;
                    if (!WindowsActions.SwitchPowerPlan(previous.PreviousPowerPlanGuid, out error))
                        notes.Add("Power plan: " + error);
                    else previous.PreviousPowerPlanGuid = null;
                }
                if (previous.HadScreenSaverSetting)
                {
                    uint enable = previous.PreviousScreenSaverActive ? 1u : 0u;
                    if (!SystemParametersInfo(SpiSetScreenSaveActive, enable, IntPtr.Zero, SpifSendChange))
                        notes.Add("Screensaver could not be restored.");
                    else previous.HadScreenSaverSetting = false;
                }
                if (previous.HadBeep)
                {
                    uint enable = previous.PreviousBeep ? 1u : 0u;
                    if (!SystemParametersInfo(SpiSetBeep, enable, IntPtr.Zero, SpifSendChange))
                        notes.Add("Notification beep could not be restored.");
                    else previous.HadBeep = false;
                }
                RestorePriorities(previous, notes);
            }
            catch (Exception ex)
            {
                notes.Add(ex.Message);
            }
            if (HasPendingRestore(previous))
            {
                previous.IsOn = true;
                state = previous;
            }
            else state = new WorkSetupState();
            if (notes.Count == 0) return null;
            return HasPendingRestore(previous)
                ? "Work mode is only partly restored. Turn it off again to retry: " + String.Join(" ", notes.ToArray())
                : "Work mode is off, with some restore notes: " + String.Join(" ", notes.ToArray());
        }

        // Call on the UI thread. Keeps the display and system awake while work mode is on.
        public void BeginKeepAwake()
        {
            if (timerDisposed) return;
            SetThreadExecutionState(EsContinuous | EsSystemRequired | EsDisplayRequired);
            keepAwakeTimer.Start();
        }

        public void EndKeepAwake()
        {
            if (timerDisposed) return;
            keepAwakeTimer.Stop();
            SetThreadExecutionState(EsContinuous);
        }

        public string Shutdown()
        {
            EndKeepAwake();
            string result = state.IsOn ? ApplyOff() : null;
            if (state.IsOn) return result;
            keepAwakeTimer.Dispose();
            timerDisposed = true;
            return result;
        }

        private static void LowerPriorities(WorkSetupState next, List<string> notes)
        {
            int self = Process.GetCurrentProcess().Id;
            Process[] processes = Process.GetProcesses();
            int failures = 0;
            try
            {
                for (int i = 0; i < processes.Length; i++)
                {
                    Process process = processes[i];
                    try
                    {
                        int pid = process.Id;
                        if (pid == self || pid <= 4) continue;
                        string name = process.ProcessName;
                        if (name == "Idle" || name == "System" || name == "Secure System" || name == "Registry") continue;
                        IntPtr handle = OpenProcess(ProcessQueryLimited | ProcessQuery | ProcessSetInformation, false, pid);
                        if (handle == IntPtr.Zero) { failures++; continue; }
                        try
                        {
                            uint current = GetPriorityClass(handle);
                            if (current == 0 || current == IdlePriority || current == BelowNormalPriority) continue;
                            if (!SetPriorityClass(handle, BelowNormalPriority)) { failures++; continue; }
                            SavedPriority saved = new SavedPriority();
                            saved.ProcessId = pid;
                            saved.Priority = current;
                            next.Priorities.Add(saved);
                        }
                        finally { CloseHandle(handle); }
                    }
                    catch { failures++; }
                }
            }
            finally
            {
                for (int i = 0; i < processes.Length; i++) processes[i].Dispose();
            }
            if (failures > 0) notes.Add("Some background process priorities could not be lowered.");
        }

        private static void RestorePriorities(WorkSetupState previous, List<string> notes)
        {
            if (previous.Priorities == null) return;
            int failures = 0;
            for (int i = previous.Priorities.Count - 1; i >= 0; i--)
            {
                SavedPriority saved = previous.Priorities[i];
                if (saved.ProcessId < 0)
                {
                    previous.Priorities.RemoveAt(i);
                    continue;
                }
                IntPtr handle = OpenProcess(ProcessQueryLimited | ProcessQuery | ProcessSetInformation, false, saved.ProcessId);
                if (handle == IntPtr.Zero)
                {
                    if (ProcessStillRunning(saved.ProcessId)) failures++;
                    else previous.Priorities.RemoveAt(i);
                    continue;
                }
                bool restored = false;
                try { restored = SetPriorityClass(handle, saved.Priority); }
                finally { CloseHandle(handle); }
                if (restored) previous.Priorities.RemoveAt(i);
                else failures++;
            }
            if (failures > 0) notes.Add("Background process priorities could not be restored for " + failures + " process(es).");
        }

        private static List<string> TryRollback(WorkSetupState next, bool powerChanged, bool saverChanged, bool beepChanged)
        {
            List<string> notes = new List<string>();
            if (powerChanged && !String.IsNullOrEmpty(next.PreviousPowerPlanGuid))
            {
                string error;
                if (WindowsActions.SwitchPowerPlan(next.PreviousPowerPlanGuid, out error)) next.PreviousPowerPlanGuid = null;
                else notes.Add("Power plan rollback failed: " + error);
            }
            if (saverChanged)
            {
                uint enable = next.PreviousScreenSaverActive ? 1u : 0u;
                if (SystemParametersInfo(SpiSetScreenSaveActive, enable, IntPtr.Zero, SpifSendChange))
                    next.HadScreenSaverSetting = false;
                else notes.Add("Screensaver rollback failed.");
            }
            if (beepChanged)
            {
                uint enable = next.PreviousBeep ? 1u : 0u;
                if (SystemParametersInfo(SpiSetBeep, enable, IntPtr.Zero, SpifSendChange))
                    next.HadBeep = false;
                else notes.Add("Notification beep rollback failed.");
            }
            RestorePriorities(next, notes);
            return notes;
        }

        private static bool HasPendingRestore(WorkSetupState value)
        {
            return !String.IsNullOrEmpty(value.PreviousPowerPlanGuid)
                || value.HadScreenSaverSetting
                || value.HadBeep
                || value.Priorities.Any(delegate(SavedPriority priority) { return priority.ProcessId > 0; });
        }

        private static bool ProcessStillRunning(int processId)
        {
            try
            {
                using (Process process = Process.GetProcessById(processId)) return !process.HasExited;
            }
            catch (ArgumentException) { return false; }
            catch (InvalidOperationException) { return false; }
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SystemParametersInfo(uint action, uint param, ref bool value, uint winIni);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SystemParametersInfo(uint action, uint param, IntPtr value, uint winIni);

        [DllImport("kernel32.dll")]
        private static extern uint SetThreadExecutionState(uint flags);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint access, bool inherit, int processId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetPriorityClass(IntPtr handle, uint priorityClass);

        [DllImport("kernel32.dll")]
        private static extern uint GetPriorityClass(IntPtr handle);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr handle);
    }
}
