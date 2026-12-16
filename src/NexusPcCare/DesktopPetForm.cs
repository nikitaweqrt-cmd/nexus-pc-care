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
                // Show a friendly scanning state for a moment
                niko.NikoState = NikoState.Scanning;
                Timer t = new Timer();
                t.Interval = 1200;
                t.Tick += delegate { t.Stop(); t.Dispose(); if (!niko.IsDisposed) niko.NikoState = NikoState.Calm; };
                t.Start();
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);
            if (!niko.IsDisposed) niko.Close();
            niko.Dispose();
        }
    }

    // PetArtwork kept as an empty stub so any stray reference compiles.
    // The old PNG-based artwork is no longer used (NikoForm is GDI+ drawn).
    internal static class PetArtwork
    {
        // shortcut: PNG artwork removed; NikoForm draws itself with GDI+.
        // If a caller still references these methods, they will throw at
        // runtime -- remove the callers when the old ShowCompanionCard card
        // is updated.
        public static System.Drawing.Image LoadOpenFrame()  { throw new NotSupportedException("PNG artwork replaced by GDI+ NikoForm."); }
        public static System.Drawing.Image LoadBlinkFrame() { throw new NotSupportedException("PNG artwork replaced by GDI+ NikoForm."); }
    }
}
