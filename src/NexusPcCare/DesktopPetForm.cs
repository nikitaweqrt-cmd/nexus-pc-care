using System;
using System.Windows.Forms;

namespace NexusPcCare
{
    // ----------------------------------------------------------------
    // DesktopPetForm -- stub that creates and shows NikoForm.
    // All companion behaviour now lives in NikoForm / NikoMonitor.
    // AssistantForm holds a DesktopPetForm reference and calls
    // Show(), Activate() and ShowTip() on it; we forward each call.
    // ----------------------------------------------------------------
    internal sealed class DesktopPetForm : Form
    {
        private readonly NikoForm niko;
        private readonly Action   openNexus;
        private Timer tipTimer;

        public DesktopPetForm(Action openNexus)
        {
            this.openNexus = openNexus;

            // This form is never shown itself; NikoForm is the visible window.
            ShowInTaskbar   = false;
            WindowState     = FormWindowState.Minimized;
            FormBorderStyle = FormBorderStyle.None;
            Opacity         = 0;
            Size            = new System.Drawing.Size(1, 1);

            niko = new NikoForm();

            // Forward "Show me" navigation back to AssistantForm
            niko.NavigateRequested += delegate
            {
                if (this.openNexus != null) this.openNexus();
            };

            // When NikoForm closes, close this wrapper too so the caller's
            // FormClosed -> companion = null logic fires correctly.
            niko.FormClosed += delegate { if (!IsDisposed) Close(); };
        }

        // Called by AssistantForm.ShowPet()
        public new void Show()
        {
            if (!niko.IsDisposed) niko.Show();
        }

        // Called by AssistantForm.ShowPet()
        public new void Activate()
        {
            if (!niko.IsDisposed) niko.Activate();
        }

        // Called by the "Ask for a tip" button in ShowCompanionCard()
        public void ShowTip()
        {
            if (!niko.IsDisposed)
            {
                niko.Show();
                if (tipTimer != null)
                {
                    tipTimer.Stop();
                    tipTimer.Dispose();
                }
                niko.NikoState = NikoState.Scanning;
                tipTimer = new Timer();
                tipTimer.Interval = 1200;
                tipTimer.Tick += delegate
                {
                    Timer completed = tipTimer;
                    tipTimer = null;
                    completed.Stop();
                    completed.Dispose();
                    if (!niko.IsDisposed) niko.NikoState = NikoState.Calm;
                };
                tipTimer.Start();
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);
            if (tipTimer != null)
            {
                tipTimer.Stop();
                tipTimer.Dispose();
                tipTimer = null;
            }
            if (!niko.IsDisposed) niko.Close();
            niko.Dispose();
        }
    }
}
