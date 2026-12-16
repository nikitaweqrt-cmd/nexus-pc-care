using System;
using System.Windows.Forms;

namespace NexusPcCare
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new AssistantForm());
        }
    }
}
