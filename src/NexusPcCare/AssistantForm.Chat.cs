using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace NexusPcCare
{
    internal sealed partial class AssistantForm
    {
        private void AddWelcome()
        {
            int width = Math.Min(Scale(820), Math.Max(Scale(360), viewport.ClientSize.Width - Scale(90)));
            RoundedPanel intro = new RoundedPanel();
            intro.FillColor = ChatPalette.Window;
            intro.BorderColor = Color.Transparent;
            intro.CornerRadius = 12;
            intro.Padding = Padding.Empty;
            intro.Size = new Size(width, Scale(108));
            Label title = new Label();
            title.Text = "Hi, I'm Nexus";
            title.ForeColor = ChatPalette.Text;
            title.Font = new Font("Segoe UI Semibold", 22F, FontStyle.Bold);
            title.TextAlign = ContentAlignment.MiddleCenter;
            title.Location = new Point(Scale(8), Scale(8));
            title.Size = new Size(width - Scale(16), Scale(42));
            title.BackColor = Color.Transparent;
            intro.Controls.Add(title);
            Label body = new Label();
            body.Text = "Your local PC care assistant. I can help you see what is using space and review safe cleanup options.";
            body.ForeColor = ChatPalette.Muted;
            body.Font = new Font("Segoe UI", 9.5F);
            body.TextAlign = ContentAlignment.MiddleCenter;
            body.Location = new Point(Scale(24), Scale(55));
            body.Size = new Size(width - Scale(48), Scale(42));
            body.BackColor = Color.Transparent;
            intro.Controls.Add(body);
            AddMessageControl(intro, false, true, false);

            AddAssistantCard("Start with a disk review", "Choose a drive or folder to find large files, review old temporary files, and check the Recycle Bin.", Scale(172), delegate(RoundedPanel panel)
            {
                Label heading = panel.Controls.OfType<Label>().FirstOrDefault();
                Label description = panel.Controls.OfType<Label>().Skip(1).FirstOrDefault();
                if (heading != null) { heading.Location = new Point(Scale(160), Scale(17)); heading.Size = new Size(panel.Width - Scale(182), Scale(25)); }
                if (description != null) { description.Location = new Point(Scale(160), Scale(47)); description.Size = new Size(panel.Width - Scale(182), Scale(38)); }
                RoundedPanel iconPlate = new RoundedPanel();
                iconPlate.FillColor = ChatPalette.Bubble;
                iconPlate.BorderColor = ChatPalette.Border;
                iconPlate.CornerRadius = 22;
                iconPlate.Location = new Point(Scale(22), Scale(26));
                iconPlate.Size = new Size(Scale(112), Scale(112));
                Label icon = new Label();
                icon.Text = "▤";
                icon.ForeColor = ChatPalette.Accent;
                icon.Font = new Font("Segoe UI Symbol", 34F, FontStyle.Regular);
                icon.TextAlign = ContentAlignment.MiddleCenter;
                icon.Dock = DockStyle.Fill;
                icon.BackColor = Color.Transparent;
                iconPlate.Controls.Add(icon);
                panel.Controls.Add(iconPlate);
                AddCardButton(panel, "Analyze this PC", Scale(160), Scale(105), Scale(135), delegate { BeginSystemDriveAnalysis(); }, true);
                AddCardButton(panel, "Choose a folder", Scale(301), Scale(105), Scale(130), delegate { BeginFolderAnalysis(); }, false);
                AddCardButton(panel, "Review temp files", Scale(437), Scale(105), Scale(145), delegate { BeginTempAnalysis(); }, false);
                AddCardButton(panel, "Show PC usage", Scale(588), Scale(105), Scale(125), delegate { ShowMonitor(); }, false);
            });
        }

        private void AddUserText(string text)
        {
            if (suppressEcho) return;
            AddTextBubble(text, true);
        }

        private void AddAssistantText(string text)
        {
            AddTextBubble(text, false);
        }

        private void AddTextBubble(string text, bool user)
        {
            int maxWidth = Math.Min(user ? Scale(610) : Scale(730), Math.Max(Scale(360), viewport.ClientSize.Width - Scale(90)));
            Font font = new Font("Segoe UI", 9.7F);
            Size measured = TextRenderer.MeasureText(text, font, new Size(maxWidth - Scale(38), 1000), TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);
            RoundedPanel bubble = new RoundedPanel();
            bubble.FillColor = user ? Color.FromArgb(48, 48, 48) : ChatPalette.Window;
            bubble.BorderColor = Color.Transparent;
            bubble.CornerRadius = 18;
            bubble.Padding = new Padding(Scale(16), Scale(13), Scale(16), Scale(13));
            bubble.Size = new Size(maxWidth, Math.Max(Scale(48), measured.Height + Scale(28)));
            Label label = new Label();
            label.Text = text;
            label.ForeColor = user ? ChatPalette.Text : Color.FromArgb(228, 228, 228);
            label.Font = font;
            label.Location = new Point(Scale(16), Scale(13));
            label.Size = new Size(maxWidth - Scale(32), measured.Height + 3);
            label.BackColor = Color.Transparent;
            bubble.Controls.Add(label);
            AddMessageControl(bubble, user);
        }

        private RoundedPanel AddAssistantCard(string title, string description, int height, Action<RoundedPanel> configure)
        {
            int width = Math.Min(Scale(860), Math.Max(Scale(440), viewport.ClientSize.Width - Scale(90)));
            RoundedPanel card = new RoundedPanel();
            card.FillColor = ChatPalette.Surface;
            card.BorderColor = Color.FromArgb(56, 56, 56);
            card.CornerRadius = 18;
            card.Size = new Size(width, height);
            Label head = new Label();
            head.Text = title;
            head.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
            head.ForeColor = ChatPalette.Text;
            head.Location = new Point(Scale(18), Scale(14));
            head.Size = new Size(width - Scale(36), Scale(22));
            head.BackColor = Color.Transparent;
            card.Controls.Add(head);
            if (!String.IsNullOrWhiteSpace(description))
            {
                Label body = new Label();
                body.Text = description;
                body.Font = new Font("Segoe UI", 8.8F);
                body.ForeColor = ChatPalette.Muted;
                body.Location = new Point(Scale(18), Scale(40));
                body.Size = new Size(width - Scale(36), Scale(38));
                body.BackColor = Color.Transparent;
                card.Controls.Add(body);
            }
            if (configure != null) configure(card);
            AddMessageControl(card, false, true, true);
            return card;
        }

        private void AddMessageControl(Control control, bool user)
        {
            AddMessageControl(control, user, !user, false);
        }

        private void AddMessageControl(Control control, bool user, bool centered, bool fillColumn)
        {
            MessageEntry entry = new MessageEntry();
            entry.Control = control;
            entry.IsUser = user;
            entry.Centered = centered;
            entry.FillColumn = fillColumn;
            messages.Add(entry);
            messageCanvas.Controls.Add(control);
            ReflowMessages();
        }

        private void AddCardButton(RoundedPanel parent, string text, int x, int y, int width, EventHandler click, bool primary, bool enabled = true)
        {
            RoundedButton button = new RoundedButton();
            button.Text = text;
            button.Size = new Size(width, Scale(34));
            button.Location = new Point(x, y);
            button.Primary = primary;
            button.CornerRadius = 14;
            button.Enabled = enabled;
            button.Click += click;
            parent.Controls.Add(button);
        }

        private void AddStat(RoundedPanel parent, string title, string value, int x, int y)
        {
            Label heading = new Label();
            heading.Text = title;
            heading.ForeColor = ChatPalette.Muted;
            heading.Font = new Font("Segoe UI Semibold", 7.8F, FontStyle.Bold);
            heading.Location = new Point(x, y);
            heading.Size = new Size(Scale(310), Scale(18));
            heading.BackColor = Color.Transparent;
            parent.Controls.Add(heading);
            Label reading = new Label();
            reading.Text = value;
            reading.ForeColor = ChatPalette.Text;
            reading.Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold);
            reading.Location = new Point(x, y + Scale(20));
            reading.Size = new Size(Scale(320), Scale(24));
            reading.BackColor = Color.Transparent;
            reading.AutoEllipsis = true;
            parent.Controls.Add(reading);
        }

        private CheckedListBox MakeChecklist(int x, int y, int width, int height)
        {
            CheckedListBox list = new CheckedListBox();
            list.CheckOnClick = true;
            list.DrawMode = DrawMode.OwnerDrawFixed;
            list.ItemHeight = Scale(23);
            list.BackColor = ChatPalette.Bubble;
            list.ForeColor = ChatPalette.Text;
            list.BorderStyle = BorderStyle.None;
            list.Location = new Point(x, y);
            list.Size = new Size(width, height);
            list.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            list.DrawItem += delegate(object sender, DrawItemEventArgs e)
            {
                if (e.Index < 0) return;
                using (SolidBrush fill = new SolidBrush((e.State & DrawItemState.Selected) != 0 ? ChatPalette.Hover : ChatPalette.Bubble)) e.Graphics.FillRectangle(fill, e.Bounds);
                ControlPaint.DrawCheckBox(e.Graphics, new Rectangle(e.Bounds.Left + Scale(5), e.Bounds.Top + Scale(3), Scale(16), Scale(16)), list.GetItemChecked(e.Index) ? ButtonState.Checked : ButtonState.Normal);
                TextRenderer.DrawText(e.Graphics, list.Items[e.Index].ToString(), list.Font, new Rectangle(e.Bounds.Left + Scale(28), e.Bounds.Top, e.Bounds.Width - Scale(32), e.Bounds.Height), ChatPalette.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            };
            return list;
        }

        private ComboBox MakeDarkCombo()
        {
            ComboBox combo = new ComboBox();
            combo.DropDownStyle = ComboBoxStyle.DropDownList;
            combo.DrawMode = DrawMode.OwnerDrawFixed;
            combo.ItemHeight = Scale(23);
            combo.DropDownHeight = Scale(200);
            combo.IntegralHeight = false;
            combo.BackColor = ChatPalette.Bubble;
            combo.ForeColor = ChatPalette.Text;
            combo.Font = new Font("Segoe UI", 8.7F);
            combo.DrawItem += delegate(object sender, DrawItemEventArgs e)
            {
                if (e.Index < 0) return;
                using (SolidBrush fill = new SolidBrush(ChatPalette.Bubble)) e.Graphics.FillRectangle(fill, e.Bounds);
                TextRenderer.DrawText(e.Graphics, combo.Items[e.Index].ToString(), combo.Font, Rectangle.Inflate(e.Bounds, -7, 0), ChatPalette.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            };
            return combo;
        }

        private static string DisplayScanLocation(string root)
        {
            if (String.IsNullOrEmpty(root)) return "temporary files";
            string driveRoot = Path.GetPathRoot(root);
            if (String.Equals(root, driveRoot, StringComparison.OrdinalIgnoreCase)) return root;
            string name = Path.GetFileName(root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            return String.IsNullOrEmpty(name) ? root : name;
        }

        private static string FormatBytes(long bytes)
        {
            if (bytes < 0) bytes = 0;
            string[] units = new string[] { "B", "KB", "MB", "GB", "TB" };
            double value = bytes;
            int unit = 0;
            while (value >= 1024 && unit < units.Length - 1) { value /= 1024; unit++; }
            return value.ToString(value >= 10 || unit == 0 ? "F0" : "F1") + " " + units[unit];
        }

        private sealed class TempChoice
        {
            public FileRecord Record;
            public TempChoice(FileRecord record) { Record = record; }
            public override string ToString() { return Path.GetFileName(Record.Path) + "  ·  " + FormatBytes(Record.SizeBytes); }
        }

        private sealed class StartupChoice
        {
            public StartupItem Item;
            public StartupChoice(StartupItem item) { Item = item; }
            public override string ToString() { return (Item.Enabled ? "ON" : "OFF · saved") + "  ·  " + Item.Name + "  ·  " + Item.Source; }
        }
    }
}
