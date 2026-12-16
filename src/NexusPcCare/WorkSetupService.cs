using System;
using System.Collections.Generic;
using System.Diagnostics;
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

                LowerPriorities(next);
                next.IsOn = true;
                next.TurnedOnAt = DateTime.Now;
                state = next;
            }
            catch (Exception ex)
            {
                TryRollback(next, powerChanged, saverChanged, beepChanged);
                state = new WorkSetupState();
                return "Work mode could not be turned on: " + ex.Message;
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
                }
                if (previous.HadScreenSaverSetting)
                {
                    uint enable = previous.PreviousScreenSaverActive ? 1u : 0u;
                    if (!SystemParametersInfo(SpiSetScreenSaveActive, enable, IntPtr.Zero, SpifSendChange))
                        notes.Add("Screensaver could not be restored.");
                }
                if (previous.HadBeep)
                {
                    uint enable = previous.PreviousBeep ? 1u : 0u;
                    if (!SystemParametersInfo(SpiSetBeep, enable, IntPtr.Zero, SpifSendChange))
                        notes.Add("Notification beep could not be restored.");
                }
                RestorePriorities(previous);
            }
            catch (Exception ex)
            {
                notes.Add(ex.Message);
            }
            state = new WorkSetupState();
            if (notes.Count == 0) return null;
            return "Work mode is off, with some restore notes: " + String.Join(" ", notes.ToArray());
        }

        // Call on the UI thread. Keeps the display and system awake while work mode is on.
        public void BeginKeepAwake()
        {
            SetThreadExecutionState(EsContinuous | EsSystemRequired | EsDisplayRequired);
            keepAwakeTimer.Start();
        }

        public void EndKeepAwake()
        {
            keepAwakeTimer.Stop();
            SetThreadExecutionState(EsContinuous);
        }

        public void Shutdown()
        {
            EndKeepAwake();
            if (state.IsOn) ApplyOff();
            keepAwakeTimer.Dispose();
        }

        private static void LowerPriorities(WorkSetupState next)
        {
            int self = Process.GetCurrentProcess().Id;
            Process[] processes = Process.GetProcesses();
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
                        if (handle == IntPtr.Zero) continue;
                        try
                        {
                            uint current = GetPriorityClass(handle);
                            if (current == 0 || current == IdlePriority || current == BelowNormalPriority) continue;
                            if (!SetPriorityClass(handle, BelowNormalPriority)) continue;
                            SavedPriority saved = new SavedPriority();
                            saved.ProcessId = pid;
                            saved.Priority = current;
                            next.Priorities.Add(saved);
                        }
                        finally { CloseHandle(handle); }
                    }
                    catch { }
                }
            }
            finally
            {
                for (int i = 0; i < processes.Length; i++) processes[i].Dispose();
            }
        }

        private static void RestorePriorities(WorkSetupState previous)
        {
            if (previous.Priorities == null) return;
            for (int i = 0; i < previous.Priorities.Count; i++)
            {
                SavedPriority saved = previous.Priorities[i];
                IntPtr handle = OpenProcess(ProcessQueryLimited | ProcessQuery | ProcessSetInformation, false, saved.ProcessId);
                if (handle == IntPtr.Zero) continue;
                try { SetPriorityClass(handle, saved.Priority); }
                finally { CloseHandle(handle); }
            }
        }

        private static void TryRollback(WorkSetupState next, bool powerChanged, bool saverChanged, bool beepChanged)
        {
            try
            {
                if (powerChanged && !String.IsNullOrEmpty(next.PreviousPowerPlanGuid))
                {
                    string ignored;
                    WindowsActions.SwitchPowerPlan(next.PreviousPowerPlanGuid, out ignored);
                }
                if (saverChanged)
                {
                    uint enable = next.PreviousScreenSaverActive ? 1u : 0u;
                    SystemParametersInfo(SpiSetScreenSaveActive, enable, IntPtr.Zero, SpifSendChange);
                }
                if (beepChanged)
                {
                    uint enable = next.PreviousBeep ? 1u : 0u;
                    SystemParametersInfo(SpiSetBeep, enable, IntPtr.Zero, SpifSendChange);
                }
                RestorePriorities(next);
            }
            catch { }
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
