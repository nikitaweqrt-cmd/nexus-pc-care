using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows.Forms;

namespace NexusPcCare
{
    internal sealed partial class AssistantForm
    {
        private void ShowStartup()
        {
            SetNavigation("settings");
            AddUserText("Review startup apps");
            int generation = chatGeneration;
            BackgroundWorker worker = new BackgroundWorker();
            worker.DoWork += delegate(object sender, DoWorkEventArgs e)
            {
                e.Result = WindowsActions.GetStartupItems();
            };
            worker.RunWorkerCompleted += delegate(object sender, RunWorkerCompletedEventArgs e)
            {
                if (!IsCurrentChat(generation)) return;
                if (e.Error != null) { AddAssistantText("Startup items could not be read: " + e.Error.Message); return; }
                List<StartupItem> items = (List<StartupItem>)e.Result;
                if (items.Count == 0) { AddAssistantText("No current-user startup entries were found. Clean only manages entries for this Windows account."); return; }
                int rows = Math.Min(10, items.Count);
                AddAssistantCard("Startup apps · this Windows account", "Turn off only entries you recognize. Clean saves a restore copy.", Scale(160) + rows * Scale(24), delegate(RoundedPanel card)
                {
                    CheckedListBox list = MakeChecklist(Scale(18), Scale(83), card.Width - Scale(36), rows * Scale(24) + 2);
                    for (int i = 0; i < rows; i++) list.Items.Add(new StartupChoice(items[i]));
                    card.Controls.Add(list);
                    int y = Scale(92) + rows * Scale(24);
                    AddCardButton(card, "Turn off selected", Scale(18), y, Scale(145), delegate { ChangeStartup(list, false); }, true);
                    AddCardButton(card, "Restore selected", Scale(174), y, Scale(145), delegate { ChangeStartup(list, true); }, false);
                    AddCardButton(card, "Refresh", Scale(330), y, Scale(96), delegate { ShowStartup(); }, false);
                });
            };
            worker.RunWorkerAsync();
        }

        private void ChangeStartup(CheckedListBox list, bool enable)
        {
            List<StartupItem> selected = list.CheckedItems.Cast<StartupChoice>().Select(delegate(StartupChoice x) { return x.Item; }).Where(delegate(StartupItem x) { return x.Enabled != enable; }).ToList();
            if (selected.Count == 0) { AddAssistantText("Select startup entries that are currently " + (enable ? "off" : "on") + " first."); return; }
            string action = enable ? "restore" : "turn off";
            if (MessageBox.Show(this, "" + action.Substring(0, 1).ToUpperInvariant() + action.Substring(1) + " " + selected.Count + " selected startup item(s)?", "Confirm startup change", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            int changed = 0;
            foreach (StartupItem item in selected)
            {
                string error;
                if (WindowsActions.SetStartupEnabled(item, enable, out error)) changed++;
                else AddAssistantText(item.Name + " was left unchanged: " + error);
            }
            AddAssistantText(changed + " startup item(s) changed. You can restore saved entries from Startup apps.");
        }
    }
}
