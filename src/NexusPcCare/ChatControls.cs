using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace NexusPcCare
{
    internal static class ChatPalette
    {
        public static readonly Color Window = Color.FromArgb(33, 33, 33);
        public static readonly Color Sidebar = Color.FromArgb(23, 23, 23);
        public static readonly Color Surface = Color.FromArgb(42, 42, 42);
        public static readonly Color Bubble = Color.FromArgb(48, 48, 48);
        public static readonly Color Hover = Color.FromArgb(56, 56, 56);
        public static readonly Color Primary = Color.FromArgb(58, 58, 58);
        public static readonly Color PrimaryHover = Color.FromArgb(70, 70, 70);
        public static readonly Color PrimaryPressed = Color.FromArgb(50, 50, 50);
        public static readonly Color Border = Color.FromArgb(65, 65, 65);
        public static readonly Color Text = Color.FromArgb(236, 236, 236);
        public static readonly Color Muted = Color.FromArgb(160, 160, 160);
        public static readonly Color Quiet = Color.FromArgb(119, 119, 119);
        public static readonly Color Accent = Color.FromArgb(163, 177, 138);
        public static readonly Color Success = Color.FromArgb(117, 201, 149);
        public static readonly Color Warning = Color.FromArgb(229, 181, 103);
        public static readonly Color Error = Color.FromArgb(224, 120, 120);
        public static readonly Color Outline = Color.FromArgb(17, 17, 17);
        public static readonly Color Metal = Color.FromArgb(118, 118, 118);
    }

    internal static class UiTypography
    {
        public const float Display = 18F;
        public const float Heading = 12F;
        public const float Body = 9.5F;
        public const float Secondary = 9F;
        public const float Button = 9F;
        public const float Sidebar = 9F;
        public const float Small = 8.5F;
        public const float Caption = 7.8F;
        public static readonly Font LeadFont = new Font("Segoe UI", 10F, FontStyle.Regular);
        public static readonly Font MetricFont = new Font("Segoe UI Semibold", 12F, FontStyle.Bold);
        public static readonly Font EmphasisFont = new Font("Segoe UI Semibold", Body, FontStyle.Bold);
        public static readonly Font DisplayFont = new Font("Segoe UI", Display, FontStyle.Bold);
        public static readonly Font HeadingFont = new Font("Segoe UI Semibold", Heading, FontStyle.Bold);
        public static readonly Font BodyFont = new Font("Segoe UI", Body, FontStyle.Regular);
        public static readonly Font SecondaryFont = new Font("Segoe UI", Secondary, FontStyle.Regular);
        public static readonly Font ButtonFont = new Font("Segoe UI", Button, FontStyle.Regular);
        public static readonly Font SidebarFont = new Font("Segoe UI", Sidebar, FontStyle.Regular);
        public static readonly Font SmallFont = new Font("Segoe UI", Small, FontStyle.Regular);
        public static readonly Font CaptionFont = new Font("Segoe UI Semibold", Caption, FontStyle.Bold);
    }

    internal static class PixelIcons
    {
        public static string Normalize(string name)
        {
            if (String.IsNullOrEmpty(name)) return "";
            switch (name)
            {
                case "◌": return "chat";
                case "▱": return "storage";
                case "▣": return "monitor";
                case "⌁": return "monitor";
                case "⌗": return "cpu";
                case "▦": return "cpu";
                case "▤": return "ram";
                case "✦": return "cleanup";
                case "✧": return "optimization";
                case "ϟ": return "optimization";
                case "♨": return "warning";
                case "⛶": return "scan";
                case "↑": return "send";
                case "↻": return "refresh";
                case "✓": return "success";
                case "⚙": return "settings";
                case "⌂": return "windows";
                case "📁": return "folder";
                case "📎": return "attachment";
                case "☰": return "advanced";
                case "⌕": return "search";
                case "▧": return "report";
            }
            string key = name.ToLowerInvariant();
            switch (key)
            {
                case "optimize": return "optimization";
                case "temperature": return "temperature";
                case "performance": return "performance";
                case "stats": return "stats";
                case "duplicates": return "duplicates";
                case "large files": return "largefiles";
                case "recycle bin": return "recycle";
                case "startup": return "power";
                case "advanced": return "advanced";
                case "folder scan": return "foldersearch";
                case "task manager": return "taskmanager";
                case "favorites": return "favorite";
                case "notification": return "notifications";
            }
            return key.Replace("-", "").Replace(" ", "");
        }

        public static void Draw(Graphics graphics, Rectangle bounds, string name, Color accent)
        {
            if (graphics == null || bounds.Width < 4 || bounds.Height < 4) return;
            string key = Normalize(name);
            float unit = Math.Min(bounds.Width, bounds.Height) / 16F;
            if (unit <= 0) return;
            int originX = bounds.Left + (int)((bounds.Width - unit * 16) / 2F);
            int originY = bounds.Top + (int)((bounds.Height - unit * 16) / 2F);
            using (SolidBrush outline = new SolidBrush(ChatPalette.Outline))
            using (SolidBrush metal = new SolidBrush(ChatPalette.Metal))
            using (SolidBrush light = new SolidBrush(ChatPalette.Text))
            using (SolidBrush screen = new SolidBrush(ChatPalette.Window))
            using (SolidBrush highlight = new SolidBrush(accent))
            {
                switch (key)
                {
                    case "chat":
                        Block(graphics, outline, originX, originY, unit, 1, 2, 14, 10);
                        Block(graphics, metal, originX, originY, unit, 2, 3, 12, 8);
                        Block(graphics, outline, originX, originY, unit, 3, 4, 10, 5);
                        Block(graphics, outline, originX, originY, unit, 3, 11, 4, 3);
                        Block(graphics, highlight, originX, originY, unit, 4, 6, 2, 2);
                        Block(graphics, highlight, originX, originY, unit, 7, 6, 2, 2);
                        Block(graphics, highlight, originX, originY, unit, 10, 6, 2, 2);
                        break;
                    case "monitor":
                        Block(graphics, outline, originX, originY, unit, 1, 2, 14, 10);
                        Block(graphics, metal, originX, originY, unit, 2, 3, 12, 8);
                        Block(graphics, screen, originX, originY, unit, 3, 4, 10, 6);
                        Block(graphics, highlight, originX, originY, unit, 4, 7, 3, 2);
                        Block(graphics, highlight, originX, originY, unit, 8, 6, 4, 1);
                        Block(graphics, metal, originX, originY, unit, 7, 12, 2, 2);
                        Block(graphics, outline, originX, originY, unit, 5, 14, 6, 1);
                        break;
                    case "settings":
                        Block(graphics, outline, originX, originY, unit, 6, 1, 4, 3);
                        Block(graphics, outline, originX, originY, unit, 6, 12, 4, 3);
                        Block(graphics, outline, originX, originY, unit, 1, 6, 3, 4);
                        Block(graphics, outline, originX, originY, unit, 12, 6, 3, 4);
                        Block(graphics, metal, originX, originY, unit, 4, 3, 8, 10);
                        Block(graphics, outline, originX, originY, unit, 5, 4, 6, 8);
                        Block(graphics, highlight, originX, originY, unit, 7, 6, 3, 4);
                        break;
                    case "cpu":
                        Block(graphics, outline, originX, originY, unit, 3, 3, 10, 10);
                        Block(graphics, metal, originX, originY, unit, 4, 4, 8, 8);
                        Block(graphics, outline, originX, originY, unit, 6, 6, 4, 4);
                        Block(graphics, highlight, originX, originY, unit, 7, 7, 2, 2);
                        for (int i = 0; i < 4; i++)
                        {
                            Block(graphics, outline, originX, originY, unit, 4 + i * 2, 1, 1, 2);
                            Block(graphics, outline, originX, originY, unit, 4 + i * 2, 13, 1, 2);
                            Block(graphics, outline, originX, originY, unit, 1, 4 + i * 2, 2, 1);
                            Block(graphics, outline, originX, originY, unit, 13, 4 + i * 2, 2, 1);
                        }
                        break;
                    case "ram":
                        Block(graphics, outline, originX, originY, unit, 1, 4, 14, 8);
                        Block(graphics, metal, originX, originY, unit, 2, 5, 12, 5);
                        for (int i = 0; i < 4; i++) Block(graphics, highlight, originX, originY, unit, 3 + i * 3, 6, 2, 3);
                        Block(graphics, outline, originX, originY, unit, 3, 12, 1, 2);
                        Block(graphics, outline, originX, originY, unit, 7, 12, 1, 2);
                        Block(graphics, outline, originX, originY, unit, 11, 12, 1, 2);
                        break;
                    case "storage":
                        Block(graphics, outline, originX, originY, unit, 2, 2, 12, 12);
                        Block(graphics, metal, originX, originY, unit, 3, 3, 10, 10);
                        Block(graphics, outline, originX, originY, unit, 4, 5, 8, 1);
                        Block(graphics, highlight, originX, originY, unit, 5, 8, 2, 2);
                        Block(graphics, light, originX, originY, unit, 9, 8, 2, 2);
                        break;
                    case "disk":
                        Block(graphics, outline, originX, originY, unit, 1, 3, 14, 10);
                        Block(graphics, metal, originX, originY, unit, 2, 4, 12, 8);
                        Block(graphics, outline, originX, originY, unit, 4, 5, 2, 6);
                        Block(graphics, highlight, originX, originY, unit, 7, 9, 2, 2);
                        Block(graphics, highlight, originX, originY, unit, 10, 7, 2, 2);
                        break;
                    case "gpu":
                        Block(graphics, outline, originX, originY, unit, 1, 3, 14, 9);
                        Block(graphics, metal, originX, originY, unit, 2, 4, 12, 7);
                        Block(graphics, outline, originX, originY, unit, 3, 5, 4, 5);
                        Block(graphics, metal, originX, originY, unit, 4, 6, 2, 3);
                        Block(graphics, highlight, originX, originY, unit, 4, 7, 2, 1);
                        Block(graphics, outline, originX, originY, unit, 8, 5, 4, 5);
                        Block(graphics, metal, originX, originY, unit, 9, 6, 2, 3);
                        Block(graphics, highlight, originX, originY, unit, 9, 7, 2, 1);
                        Block(graphics, highlight, originX, originY, unit, 13, 5, 1, 4);
                        Block(graphics, outline, originX, originY, unit, 4, 12, 1, 2);
                        Block(graphics, outline, originX, originY, unit, 7, 12, 1, 2);
                        Block(graphics, outline, originX, originY, unit, 10, 12, 1, 2);
                        break;
                    case "fan":
                        Block(graphics, outline, originX, originY, unit, 4, 1, 8, 2);
                        Block(graphics, outline, originX, originY, unit, 2, 3, 12, 10);
                        Block(graphics, metal, originX, originY, unit, 3, 4, 10, 8);
                        Block(graphics, highlight, originX, originY, unit, 7, 3, 2, 3);
                        Block(graphics, highlight, originX, originY, unit, 10, 6, 3, 2);
                        Block(graphics, highlight, originX, originY, unit, 7, 10, 2, 3);
                        Block(graphics, highlight, originX, originY, unit, 3, 7, 3, 2);
                        Block(graphics, outline, originX, originY, unit, 7, 6, 3, 4);
                        Block(graphics, metal, originX, originY, unit, 8, 7, 1, 2);
                        break;
                    case "cleanup":
                        Block(graphics, outline, originX, originY, unit, 9, 1, 2, 9);
                        Block(graphics, metal, originX, originY, unit, 8, 2, 2, 8);
                        Block(graphics, outline, originX, originY, unit, 4, 9, 9, 3);
                        Block(graphics, metal, originX, originY, unit, 5, 10, 7, 1);
                        Block(graphics, highlight, originX, originY, unit, 3, 12, 11, 2);
                        Block(graphics, outline, originX, originY, unit, 4, 14, 1, 1);
                        Block(graphics, outline, originX, originY, unit, 8, 14, 1, 1);
                        Block(graphics, outline, originX, originY, unit, 12, 14, 1, 1);
                        break;
                    case "optimization":
                        Block(graphics, outline, originX, originY, unit, 8, 1, 5, 3);
                        Block(graphics, metal, originX, originY, unit, 9, 2, 3, 3);
                        Block(graphics, outline, originX, originY, unit, 6, 4, 6, 7);
                        Block(graphics, metal, originX, originY, unit, 7, 5, 4, 5);
                        Block(graphics, highlight, originX, originY, unit, 9, 6, 2, 2);
                        Block(graphics, outline, originX, originY, unit, 4, 8, 3, 5);
                        Block(graphics, highlight, originX, originY, unit, 5, 9, 2, 2);
                        Block(graphics, outline, originX, originY, unit, 11, 11, 3, 4);
                        Block(graphics, highlight, originX, originY, unit, 12, 1, 2, 2);
                        Block(graphics, outline, originX, originY, unit, 2, 13, 3, 2);
                        break;
                    case "scan":
                        Block(graphics, highlight, originX, originY, unit, 1, 1, 5, 2);
                        Block(graphics, highlight, originX, originY, unit, 1, 1, 2, 5);
                        Block(graphics, highlight, originX, originY, unit, 10, 1, 5, 2);
                        Block(graphics, highlight, originX, originY, unit, 13, 1, 2, 5);
                        Block(graphics, highlight, originX, originY, unit, 1, 13, 5, 2);
                        Block(graphics, highlight, originX, originY, unit, 1, 10, 2, 5);
                        Block(graphics, highlight, originX, originY, unit, 10, 13, 5, 2);
                        Block(graphics, highlight, originX, originY, unit, 13, 10, 2, 5);
                        break;
                    case "info":
                        Block(graphics, outline, originX, originY, unit, 2, 2, 12, 12);
                        Block(graphics, metal, originX, originY, unit, 3, 3, 10, 10);
                        Block(graphics, outline, originX, originY, unit, 7, 4, 2, 2);
                        Block(graphics, highlight, originX, originY, unit, 7, 7, 2, 5);
                        break;
                    case "startup":
                        Block(graphics, outline, originX, originY, unit, 2, 2, 12, 12);
                        Block(graphics, metal, originX, originY, unit, 3, 3, 10, 10);
                        Block(graphics, highlight, originX, originY, unit, 4, 5, 2, 2);
                        Block(graphics, light, originX, originY, unit, 7, 5, 4, 1);
                        Block(graphics, highlight, originX, originY, unit, 4, 9, 2, 2);
                        Block(graphics, light, originX, originY, unit, 7, 9, 4, 1);
                        break;
                    case "drivers":
                        Block(graphics, outline, originX, originY, unit, 3, 2, 10, 4);
                        Block(graphics, metal, originX, originY, unit, 4, 3, 8, 2);
                        Block(graphics, outline, originX, originY, unit, 2, 6, 11, 4);
                        Block(graphics, metal, originX, originY, unit, 3, 7, 9, 2);
                        Block(graphics, outline, originX, originY, unit, 1, 10, 12, 4);
                        Block(graphics, metal, originX, originY, unit, 2, 11, 10, 2);
                        Block(graphics, highlight, originX, originY, unit, 10, 11, 2, 2);
                        break;
                    case "windows":
                        Block(graphics, outline, originX, originY, unit, 1, 2, 7, 5);
                        Block(graphics, outline, originX, originY, unit, 9, 1, 6, 6);
                        Block(graphics, outline, originX, originY, unit, 1, 9, 7, 5);
                        Block(graphics, outline, originX, originY, unit, 9, 9, 6, 6);
                        Block(graphics, highlight, originX, originY, unit, 2, 3, 5, 3);
                        Block(graphics, metal, originX, originY, unit, 10, 2, 4, 4);
                        Block(graphics, metal, originX, originY, unit, 2, 10, 5, 3);
                        Block(graphics, highlight, originX, originY, unit, 10, 10, 4, 4);
                        break;
                    case "work":
                        Block(graphics, outline, originX, originY, unit, 2, 2, 12, 12);
                        Block(graphics, metal, originX, originY, unit, 3, 3, 10, 10);
                        Block(graphics, outline, originX, originY, unit, 7, 5, 2, 4);
                        Block(graphics, outline, originX, originY, unit, 8, 8, 4, 2);
                        Block(graphics, highlight, originX, originY, unit, 5, 10, 3, 2);
                        break;
                    case "niko":
                        Block(graphics, outline, originX, originY, unit, 4, 1, 8, 2);
                        Block(graphics, outline, originX, originY, unit, 2, 4, 12, 8);
                        Block(graphics, metal, originX, originY, unit, 3, 5, 10, 6);
                        Block(graphics, highlight, originX, originY, unit, 5, 6, 2, 3);
                        Block(graphics, highlight, originX, originY, unit, 9, 6, 2, 3);
                        Block(graphics, outline, originX, originY, unit, 6, 10, 4, 1);
                        Block(graphics, outline, originX, originY, unit, 4, 13, 3, 2);
                        Block(graphics, outline, originX, originY, unit, 9, 13, 3, 2);
                        break;
                    case "file":
                        Block(graphics, outline, originX, originY, unit, 3, 1, 8, 14);
                        Block(graphics, metal, originX, originY, unit, 4, 2, 6, 12);
                        Block(graphics, outline, originX, originY, unit, 8, 2, 3, 1);
                        Block(graphics, highlight, originX, originY, unit, 5, 6, 4, 1);
                        Block(graphics, highlight, originX, originY, unit, 5, 9, 4, 1);
                        Block(graphics, light, originX, originY, unit, 5, 12, 3, 1);
                        break;
                    case "folder":
                        Block(graphics, outline, originX, originY, unit, 1, 4, 14, 10);
                        Block(graphics, metal, originX, originY, unit, 2, 6, 12, 7);
                        Block(graphics, highlight, originX, originY, unit, 2, 5, 5, 2);
                        Block(graphics, outline, originX, originY, unit, 2, 3, 5, 3);
                        break;
                    case "send":
                        Block(graphics, outline, originX, originY, unit, 2, 7, 11, 2);
                        Block(graphics, highlight, originX, originY, unit, 3, 6, 7, 2);
                        Block(graphics, highlight, originX, originY, unit, 8, 4, 2, 3);
                        Block(graphics, highlight, originX, originY, unit, 10, 5, 2, 2);
                        Block(graphics, highlight, originX, originY, unit, 12, 6, 2, 2);
                        Block(graphics, highlight, originX, originY, unit, 10, 9, 2, 2);
                        Block(graphics, highlight, originX, originY, unit, 8, 11, 2, 2);
                        break;
                    case "attachment":
                        Block(graphics, outline, originX, originY, unit, 8, 1, 5, 2);
                        Block(graphics, metal, originX, originY, unit, 10, 3, 2, 8);
                        Block(graphics, outline, originX, originY, unit, 5, 10, 3, 4);
                        Block(graphics, highlight, originX, originY, unit, 6, 7, 2, 5);
                        Block(graphics, outline, originX, originY, unit, 4, 12, 3, 2);
                        break;
                    case "refresh":
                        Block(graphics, highlight, originX, originY, unit, 3, 2, 8, 2);
                        Block(graphics, highlight, originX, originY, unit, 2, 3, 2, 4);
                        Block(graphics, outline, originX, originY, unit, 10, 2, 3, 4);
                        Block(graphics, metal, originX, originY, unit, 4, 4, 8, 2);
                        Block(graphics, metal, originX, originY, unit, 4, 10, 8, 2);
                        Block(graphics, highlight, originX, originY, unit, 11, 10, 2, 4);
                        Block(graphics, outline, originX, originY, unit, 4, 11, 3, 4);
                        break;
                    case "warning":
                        Block(graphics, outline, originX, originY, unit, 7, 1, 3, 2);
                        Block(graphics, outline, originX, originY, unit, 5, 3, 7, 2);
                        Block(graphics, outline, originX, originY, unit, 3, 5, 11, 2);
                        Block(graphics, outline, originX, originY, unit, 2, 7, 13, 2);
                        Block(graphics, highlight, originX, originY, unit, 4, 7, 9, 1);
                        Block(graphics, highlight, originX, originY, unit, 7, 9, 3, 3);
                        Block(graphics, outline, originX, originY, unit, 7, 13, 3, 2);
                        break;
                    case "success":
                        Block(graphics, outline, originX, originY, unit, 2, 6, 4, 3);
                        Block(graphics, highlight, originX, originY, unit, 3, 7, 3, 2);
                        Block(graphics, outline, originX, originY, unit, 5, 9, 3, 3);
                        Block(graphics, highlight, originX, originY, unit, 6, 9, 2, 3);
                        Block(graphics, outline, originX, originY, unit, 7, 7, 3, 3);
                        Block(graphics, highlight, originX, originY, unit, 8, 7, 2, 3);
                        Block(graphics, outline, originX, originY, unit, 10, 4, 3, 3);
                        Block(graphics, highlight, originX, originY, unit, 10, 5, 3, 2);
                        Block(graphics, highlight, originX, originY, unit, 12, 2, 2, 3);
                        break;
                    case "error":
                        Block(graphics, outline, originX, originY, unit, 3, 2, 3, 3);
                        Block(graphics, outline, originX, originY, unit, 10, 2, 3, 3);
                        Block(graphics, outline, originX, originY, unit, 6, 6, 4, 4);
                        Block(graphics, highlight, originX, originY, unit, 4, 3, 3, 3);
                        Block(graphics, highlight, originX, originY, unit, 9, 3, 3, 3);
                        Block(graphics, highlight, originX, originY, unit, 7, 7, 2, 3);
                        Block(graphics, outline, originX, originY, unit, 6, 12, 4, 2);
                        break;
                    case "temperature":
                        Block(graphics, outline, originX, originY, unit, 7, 1, 4, 9);
                        Block(graphics, metal, originX, originY, unit, 8, 2, 2, 7);
                        Block(graphics, outline, originX, originY, unit, 5, 9, 8, 5);
                        Block(graphics, metal, originX, originY, unit, 6, 10, 6, 3);
                        Block(graphics, highlight, originX, originY, unit, 9, 6, 2, 6);
                        Block(graphics, highlight, originX, originY, unit, 7, 11, 4, 2);
                        break;
                    case "performance":
                        Block(graphics, outline, originX, originY, unit, 1, 3, 14, 10);
                        Block(graphics, metal, originX, originY, unit, 2, 4, 12, 8);
                        Block(graphics, screen, originX, originY, unit, 3, 5, 10, 6);
                        Block(graphics, highlight, originX, originY, unit, 3, 8, 2, 1);
                        Block(graphics, highlight, originX, originY, unit, 5, 6, 2, 3);
                        Block(graphics, highlight, originX, originY, unit, 7, 8, 2, 1);
                        Block(graphics, highlight, originX, originY, unit, 9, 6, 2, 3);
                        Block(graphics, highlight, originX, originY, unit, 11, 7, 2, 1);
                        break;
                    case "stats":
                        Block(graphics, outline, originX, originY, unit, 2, 11, 3, 4);
                        Block(graphics, metal, originX, originY, unit, 3, 12, 1, 2);
                        Block(graphics, outline, originX, originY, unit, 6, 7, 3, 8);
                        Block(graphics, metal, originX, originY, unit, 7, 8, 1, 6);
                        Block(graphics, outline, originX, originY, unit, 10, 3, 3, 12);
                        Block(graphics, highlight, originX, originY, unit, 11, 4, 1, 10);
                        break;
                    case "duplicates":
                        Block(graphics, outline, originX, originY, unit, 2, 3, 9, 12);
                        Block(graphics, metal, originX, originY, unit, 3, 4, 7, 10);
                        Block(graphics, outline, originX, originY, unit, 5, 1, 9, 12);
                        Block(graphics, metal, originX, originY, unit, 6, 2, 7, 10);
                        Block(graphics, highlight, originX, originY, unit, 7, 5, 4, 1);
                        Block(graphics, light, originX, originY, unit, 7, 8, 4, 1);
                        Block(graphics, highlight, originX, originY, unit, 7, 11, 3, 1);
                        break;
                    case "largefiles":
                        Block(graphics, outline, originX, originY, unit, 1, 5, 14, 9);
                        Block(graphics, metal, originX, originY, unit, 2, 7, 12, 6);
                        Block(graphics, outline, originX, originY, unit, 2, 3, 7, 4);
                        Block(graphics, highlight, originX, originY, unit, 10, 5, 2, 2);
                        Block(graphics, highlight, originX, originY, unit, 9, 7, 4, 2);
                        Block(graphics, highlight, originX, originY, unit, 10, 9, 2, 2);
                        Block(graphics, highlight, originX, originY, unit, 7, 8, 2, 2);
                        break;
                    case "recycle":
                        Block(graphics, outline, originX, originY, unit, 3, 4, 10, 2);
                        Block(graphics, metal, originX, originY, unit, 4, 6, 8, 7);
                        Block(graphics, outline, originX, originY, unit, 5, 7, 1, 5);
                        Block(graphics, outline, originX, originY, unit, 8, 7, 1, 5);
                        Block(graphics, outline, originX, originY, unit, 11, 7, 1, 5);
                        Block(graphics, highlight, originX, originY, unit, 6, 2, 4, 1);
                        Block(graphics, highlight, originX, originY, unit, 7, 8, 3, 1);
                        break;
                    case "power":
                        Block(graphics, outline, originX, originY, unit, 6, 1, 4, 2);
                        Block(graphics, highlight, originX, originY, unit, 7, 2, 2, 5);
                        Block(graphics, outline, originX, originY, unit, 3, 4, 2, 2);
                        Block(graphics, outline, originX, originY, unit, 11, 4, 2, 2);
                        Block(graphics, outline, originX, originY, unit, 2, 6, 2, 5);
                        Block(graphics, outline, originX, originY, unit, 12, 6, 2, 5);
                        Block(graphics, metal, originX, originY, unit, 4, 11, 8, 3);
                        Block(graphics, outline, originX, originY, unit, 6, 10, 4, 2);
                        break;
                    case "report":
                        Block(graphics, outline, originX, originY, unit, 3, 1, 9, 14);
                        Block(graphics, metal, originX, originY, unit, 4, 2, 7, 12);
                        Block(graphics, light, originX, originY, unit, 6, 5, 4, 1);
                        Block(graphics, light, originX, originY, unit, 6, 8, 4, 1);
                        Block(graphics, light, originX, originY, unit, 6, 11, 3, 1);
                        Block(graphics, highlight, originX, originY, unit, 10, 9, 3, 4);
                        break;
                    case "export":
                        Block(graphics, outline, originX, originY, unit, 2, 10, 12, 4);
                        Block(graphics, metal, originX, originY, unit, 3, 11, 10, 2);
                        Block(graphics, highlight, originX, originY, unit, 7, 2, 2, 8);
                        Block(graphics, highlight, originX, originY, unit, 4, 5, 3, 2);
                        Block(graphics, highlight, originX, originY, unit, 9, 5, 3, 2);
                        break;
                    case "import":
                        Block(graphics, outline, originX, originY, unit, 2, 11, 12, 3);
                        Block(graphics, metal, originX, originY, unit, 3, 12, 10, 1);
                        Block(graphics, highlight, originX, originY, unit, 7, 3, 2, 8);
                        Block(graphics, highlight, originX, originY, unit, 4, 7, 3, 2);
                        Block(graphics, highlight, originX, originY, unit, 9, 7, 3, 2);
                        break;
                    case "history":
                        Block(graphics, outline, originX, originY, unit, 2, 2, 12, 12);
                        Block(graphics, metal, originX, originY, unit, 3, 3, 10, 10);
                        Block(graphics, outline, originX, originY, unit, 7, 5, 2, 5);
                        Block(graphics, outline, originX, originY, unit, 8, 8, 4, 2);
                        Block(graphics, highlight, originX, originY, unit, 8, 6, 1, 3);
                        break;
                    case "favorite":
                        Block(graphics, outline, originX, originY, unit, 7, 1, 3, 3);
                        Block(graphics, highlight, originX, originY, unit, 7, 2, 2, 3);
                        Block(graphics, outline, originX, originY, unit, 4, 4, 9, 3);
                        Block(graphics, highlight, originX, originY, unit, 5, 5, 7, 2);
                        Block(graphics, outline, originX, originY, unit, 5, 7, 7, 3);
                        Block(graphics, highlight, originX, originY, unit, 6, 8, 5, 2);
                        Block(graphics, outline, originX, originY, unit, 6, 10, 5, 4);
                        Block(graphics, highlight, originX, originY, unit, 7, 11, 3, 2);
                        break;
                    case "pin":
                        Block(graphics, outline, originX, originY, unit, 5, 2, 7, 3);
                        Block(graphics, metal, originX, originY, unit, 6, 3, 5, 2);
                        Block(graphics, highlight, originX, originY, unit, 8, 4, 2, 5);
                        Block(graphics, outline, originX, originY, unit, 5, 8, 7, 2);
                        Block(graphics, outline, originX, originY, unit, 8, 9, 2, 5);
                        Block(graphics, highlight, originX, originY, unit, 9, 9, 1, 3);
                        break;
                    case "notifications":
                        Block(graphics, outline, originX, originY, unit, 4, 3, 8, 8);
                        Block(graphics, metal, originX, originY, unit, 5, 4, 6, 6);
                        Block(graphics, outline, originX, originY, unit, 2, 10, 12, 2);
                        Block(graphics, highlight, originX, originY, unit, 7, 12, 3, 2);
                        Block(graphics, outline, originX, originY, unit, 8, 1, 2, 2);
                        break;
                    case "advanced":
                    case "sliders":
                        Block(graphics, metal, originX, originY, unit, 1, 3, 14, 2);
                        Block(graphics, metal, originX, originY, unit, 1, 7, 14, 2);
                        Block(graphics, metal, originX, originY, unit, 1, 11, 14, 2);
                        Block(graphics, outline, originX, originY, unit, 4, 2, 3, 4);
                        Block(graphics, highlight, originX, originY, unit, 5, 3, 2, 2);
                        Block(graphics, outline, originX, originY, unit, 9, 6, 3, 4);
                        Block(graphics, highlight, originX, originY, unit, 10, 7, 2, 2);
                        Block(graphics, outline, originX, originY, unit, 3, 10, 3, 4);
                        Block(graphics, highlight, originX, originY, unit, 4, 11, 2, 2);
                        break;
                    case "menu":
                        Block(graphics, metal, originX, originY, unit, 2, 4, 12, 2);
                        Block(graphics, metal, originX, originY, unit, 2, 7, 12, 2);
                        Block(graphics, metal, originX, originY, unit, 2, 10, 12, 2);
                        break;
                    case "windowminimize":
                        Block(graphics, light, originX, originY, unit, 3, 8, 10, 2);
                        break;
                    case "windowmaximize":
                        Block(graphics, light, originX, originY, unit, 3, 3, 10, 2);
                        Block(graphics, light, originX, originY, unit, 3, 3, 2, 10);
                        Block(graphics, light, originX, originY, unit, 11, 3, 2, 10);
                        Block(graphics, light, originX, originY, unit, 3, 11, 10, 2);
                        break;
                    case "windowclose":
                        Block(graphics, light, originX, originY, unit, 4, 3, 2, 2);
                        Block(graphics, light, originX, originY, unit, 6, 5, 2, 2);
                        Block(graphics, light, originX, originY, unit, 8, 7, 2, 2);
                        Block(graphics, light, originX, originY, unit, 10, 9, 2, 2);
                        Block(graphics, light, originX, originY, unit, 10, 3, 2, 2);
                        Block(graphics, light, originX, originY, unit, 8, 5, 2, 2);
                        Block(graphics, light, originX, originY, unit, 6, 7, 2, 2);
                        Block(graphics, light, originX, originY, unit, 4, 9, 2, 2);
                        break;
                    case "search":
                        Block(graphics, outline, originX, originY, unit, 2, 2, 8, 8);
                        Block(graphics, metal, originX, originY, unit, 3, 3, 6, 6);
                        Block(graphics, screen, originX, originY, unit, 4, 4, 4, 4);
                        Block(graphics, highlight, originX, originY, unit, 5, 5, 2, 2);
                        Block(graphics, outline, originX, originY, unit, 9, 9, 3, 3);
                        Block(graphics, metal, originX, originY, unit, 11, 11, 3, 3);
                        Block(graphics, outline, originX, originY, unit, 13, 13, 2, 2);
                        break;
                    case "foldersearch":
                        Block(graphics, outline, originX, originY, unit, 1, 5, 11, 8);
                        Block(graphics, metal, originX, originY, unit, 2, 7, 9, 5);
                        Block(graphics, highlight, originX, originY, unit, 2, 5, 5, 2);
                        Block(graphics, outline, originX, originY, unit, 2, 3, 5, 3);
                        Block(graphics, outline, originX, originY, unit, 8, 8, 6, 6);
                        Block(graphics, metal, originX, originY, unit, 9, 9, 4, 4);
                        Block(graphics, outline, originX, originY, unit, 12, 12, 3, 3);
                        break;
                    case "filter":
                        Block(graphics, outline, originX, originY, unit, 1, 2, 14, 3);
                        Block(graphics, metal, originX, originY, unit, 3, 3, 10, 1);
                        Block(graphics, outline, originX, originY, unit, 5, 5, 6, 3);
                        Block(graphics, metal, originX, originY, unit, 6, 6, 4, 2);
                        Block(graphics, highlight, originX, originY, unit, 7, 8, 2, 4);
                        Block(graphics, outline, originX, originY, unit, 6, 11, 4, 3);
                        break;
                    case "sort":
                        Block(graphics, highlight, originX, originY, unit, 3, 2, 3, 9);
                        Block(graphics, highlight, originX, originY, unit, 1, 4, 3, 2);
                        Block(graphics, highlight, originX, originY, unit, 5, 4, 3, 2);
                        Block(graphics, metal, originX, originY, unit, 11, 5, 3, 9);
                        Block(graphics, metal, originX, originY, unit, 9, 12, 3, 2);
                        Block(graphics, metal, originX, originY, unit, 13, 12, 3, 2);
                        break;
                    case "more":
                        Block(graphics, metal, originX, originY, unit, 2, 7, 3, 3);
                        Block(graphics, highlight, originX, originY, unit, 3, 8, 1, 1);
                        Block(graphics, metal, originX, originY, unit, 7, 7, 3, 3);
                        Block(graphics, highlight, originX, originY, unit, 8, 8, 1, 1);
                        Block(graphics, metal, originX, originY, unit, 12, 7, 3, 3);
                        Block(graphics, highlight, originX, originY, unit, 13, 8, 1, 1);
                        break;
                    case "pause":
                        Block(graphics, outline, originX, originY, unit, 2, 2, 12, 12);
                        Block(graphics, metal, originX, originY, unit, 3, 3, 10, 10);
                        Block(graphics, highlight, originX, originY, unit, 5, 5, 2, 6);
                        Block(graphics, highlight, originX, originY, unit, 9, 5, 2, 6);
                        break;
                    case "stop":
                        Block(graphics, outline, originX, originY, unit, 2, 2, 12, 12);
                        Block(graphics, metal, originX, originY, unit, 3, 3, 10, 10);
                        Block(graphics, highlight, originX, originY, unit, 5, 5, 6, 6);
                        break;
                    case "start":
                        Block(graphics, outline, originX, originY, unit, 2, 2, 12, 12);
                        Block(graphics, metal, originX, originY, unit, 3, 3, 10, 10);
                        Block(graphics, highlight, originX, originY, unit, 6, 5, 5, 6);
                        break;
                    case "delete":
                        Block(graphics, outline, originX, originY, unit, 3, 4, 10, 2);
                        Block(graphics, metal, originX, originY, unit, 4, 6, 8, 7);
                        Block(graphics, outline, originX, originY, unit, 5, 7, 1, 5);
                        Block(graphics, outline, originX, originY, unit, 8, 7, 1, 5);
                        Block(graphics, outline, originX, originY, unit, 11, 7, 1, 5);
                        Block(graphics, highlight, originX, originY, unit, 6, 2, 4, 1);
                        break;
                    case "copy":
                        Block(graphics, outline, originX, originY, unit, 2, 4, 8, 10);
                        Block(graphics, metal, originX, originY, unit, 3, 5, 6, 8);
                        Block(graphics, outline, originX, originY, unit, 6, 1, 8, 10);
                        Block(graphics, metal, originX, originY, unit, 7, 2, 6, 8);
                        Block(graphics, highlight, originX, originY, unit, 8, 5, 4, 1);
                        Block(graphics, light, originX, originY, unit, 8, 8, 4, 1);
                        break;
                    case "edit":
                        Block(graphics, outline, originX, originY, unit, 2, 11, 3, 3);
                        Block(graphics, metal, originX, originY, unit, 3, 8, 3, 5);
                        Block(graphics, highlight, originX, originY, unit, 5, 5, 8, 3);
                        Block(graphics, metal, originX, originY, unit, 6, 6, 7, 1);
                        Block(graphics, outline, originX, originY, unit, 12, 3, 2, 3);
                        break;
                    case "link":
                        Block(graphics, outline, originX, originY, unit, 2, 3, 5, 4);
                        Block(graphics, metal, originX, originY, unit, 3, 4, 3, 2);
                        Block(graphics, outline, originX, originY, unit, 9, 9, 5, 4);
                        Block(graphics, metal, originX, originY, unit, 10, 10, 3, 2);
                        Block(graphics, highlight, originX, originY, unit, 6, 7, 4, 2);
                        Block(graphics, outline, originX, originY, unit, 5, 6, 2, 2);
                        Block(graphics, outline, originX, originY, unit, 9, 8, 2, 2);
                        break;
                    case "plus":
                        Block(graphics, outline, originX, originY, unit, 6, 2, 4, 12);
                        Block(graphics, outline, originX, originY, unit, 2, 6, 12, 4);
                        Block(graphics, highlight, originX, originY, unit, 7, 3, 2, 10);
                        Block(graphics, highlight, originX, originY, unit, 3, 7, 10, 2);
                        break;
                    case "taskmanager":
                        Block(graphics, outline, originX, originY, unit, 1, 2, 14, 12);
                        Block(graphics, metal, originX, originY, unit, 2, 3, 12, 10);
                        Block(graphics, screen, originX, originY, unit, 3, 4, 10, 8);
                        Block(graphics, highlight, originX, originY, unit, 4, 9, 2, 2);
                        Block(graphics, highlight, originX, originY, unit, 7, 7, 2, 4);
                        Block(graphics, highlight, originX, originY, unit, 10, 5, 2, 6);
                        break;
                    case "shield":
                        Block(graphics, outline, originX, originY, unit, 3, 2, 10, 2);
                        Block(graphics, outline, originX, originY, unit, 2, 4, 12, 6);
                        Block(graphics, metal, originX, originY, unit, 3, 5, 10, 5);
                        Block(graphics, outline, originX, originY, unit, 4, 10, 8, 3);
                        Block(graphics, outline, originX, originY, unit, 6, 13, 4, 2);
                        Block(graphics, highlight, originX, originY, unit, 5, 8, 2, 2);
                        Block(graphics, highlight, originX, originY, unit, 7, 9, 3, 2);
                        break;
                    case "loading":
                        for (int i = 0; i < 8; i++)
                        {
                            int x = i % 4;
                            int y = i / 4;
                            Color color = i % 2 == 0 ? accent : ChatPalette.Metal;
                            using (SolidBrush dot = new SolidBrush(color))
                                Block(graphics, dot, originX, originY, unit, 2 + x * 3, 5 + y * 4, 2, 2);
                        }
                        break;
                    default:
                        Draw(graphics, bounds, "info", accent);
                        break;
                }
            }
        }

        private static void Block(Graphics graphics, Brush brush, int originX, int originY, float unit,
            int x, int y, int width, int height)
        {
            int left = originX + (int)Math.Round(x * unit);
            int top = originY + (int)Math.Round(y * unit);
            int right = originX + (int)Math.Round((x + width) * unit);
            int bottom = originY + (int)Math.Round((y + height) * unit);
            graphics.FillRectangle(brush, left, top, Math.Max(1, right - left), Math.Max(1, bottom - top));
        }
    }

    internal sealed class PixelIconView : Control
    {
        private string iconName = "info";

        public PixelIconView()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        public string IconName
        {
            get { return iconName; }
            set { iconName = value ?? "info"; Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.None;
            PixelIcons.Draw(e.Graphics, ClientRectangle, iconName, ForeColor == Color.Empty ? ChatPalette.Accent : ForeColor);
        }
    }


    internal static class ShapeDrawing
    {
        public static GraphicsPath RoundedRectangle(Rectangle bounds, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int diameter = Math.Max(2, radius * 2);
            path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
            path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    internal class RoundedPanel : Panel
    {
        private Color fillColor = ChatPalette.Surface;
        private Color borderColor = ChatPalette.Border;
        private int radius = 2;

        public RoundedPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Padding = new Padding(12);
        }

        public Color FillColor { get { return fillColor; } set { fillColor = value; Invalidate(); } }
        public Color BorderColor { get { return borderColor; } set { borderColor = value; Invalidate(); } }
        public int CornerRadius { get { return radius; } set { radius = Math.Max(2, value); Invalidate(); } }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Color background = Parent == null ? ChatPalette.Window : Parent.BackColor;
            RoundedPanel roundedParent = Parent as RoundedPanel;
            if (roundedParent != null) background = roundedParent.FillColor;
            e.Graphics.Clear(background);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.None;
            Rectangle bounds = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = ShapeDrawing.RoundedRectangle(bounds, Scale(radius)))
            using (SolidBrush fill = new SolidBrush(fillColor))
            using (Pen border = new Pen(borderColor, Math.Max(1F, Scale(1))))
            {
                e.Graphics.FillPath(fill, path);
                if (borderColor.A > 0) e.Graphics.DrawPath(border, path);
            }
            base.OnPaint(e);
        }

        private int Scale(int value)
        {
            return (int)(value * DeviceDpi / 96.0);
        }
    }

    internal sealed class BrandMark : Control
    {
        public BrandMark()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.None;
            int unit = Math.Max(1, Math.Min(Width, Height) / 8);
            int x = (Width - unit * 8) / 2;
            int y = (Height - unit * 8) / 2;
            using (SolidBrush fill = new SolidBrush(ChatPalette.Surface))
            using (SolidBrush border = new SolidBrush(ChatPalette.Border))
            using (SolidBrush mark = new SolidBrush(ChatPalette.Text))
            using (SolidBrush accent = new SolidBrush(ChatPalette.Accent))
            {
                e.Graphics.FillRectangle(border, x, y, unit * 8, unit * 8);
                e.Graphics.FillRectangle(fill, x + unit, y + unit, unit * 6, unit * 6);
                e.Graphics.FillRectangle(mark, x + unit * 2, y + unit * 2, unit * 4, unit);
                e.Graphics.FillRectangle(mark, x + unit * 2, y + unit * 3, unit * 2, unit * 2);
                e.Graphics.FillRectangle(mark, x + unit * 2, y + unit * 5, unit * 4, unit);
                e.Graphics.FillRectangle(accent, x + unit * 5, y + unit * 3, unit, unit);
                e.Graphics.FillRectangle(accent, x + unit * 4, y + unit * 4, unit * 3, unit);
                e.Graphics.FillRectangle(accent, x + unit * 5, y + unit * 5, unit, unit);
            }
        }
    }

    internal sealed class OrbitGraphic : Control
    {
        private double progress = 1.0;

        public OrbitGraphic()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        public double Progress
        {
            get { return progress; }
            set { progress = Math.Max(0.0, Math.Min(1.0, value)); Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.None;
            int unit = Math.Max(1, Scale(6));
            int x = (Width - unit * 8) / 2;
            int y = (Height - unit * 8) / 2;
            using (SolidBrush shadow = new SolidBrush(ChatPalette.Outline))
            using (SolidBrush shell = new SolidBrush(ChatPalette.Text))
            using (SolidBrush highlight = new SolidBrush(ChatPalette.Accent))
            {
                e.Graphics.FillRectangle(shadow, x + unit * 2, y + unit * 2, unit * 5, unit);
                e.Graphics.FillRectangle(shadow, x + unit, y + unit * 3, unit * 2, unit * 3);
                e.Graphics.FillRectangle(shadow, x + unit * 2, y + unit * 6, unit * 5, unit);
                e.Graphics.FillRectangle(shell, x + unit * 2, y + unit, unit * 5, unit);
                e.Graphics.FillRectangle(shell, x + unit, y + unit * 2, unit * 2, unit * 4);
                e.Graphics.FillRectangle(shell, x + unit * 2, y + unit * 6, unit * 5, unit);
                int star = Math.Max(1, (int)Math.Round(unit * progress));
                e.Graphics.FillRectangle(highlight, x + unit * 6, y + unit * 3, star, unit * 3);
                e.Graphics.FillRectangle(highlight, x + unit * 5, y + unit * 4, unit * 3, star);
            }
        }

        private int Scale(int value)
        {
            return (int)(value * DeviceDpi / 96.0);
        }
    }

    internal sealed class QuickCheckCard : Control
    {
        private string title = "";
        private string description = "";
        private string icon = "";
        private Color iconBackground = ChatPalette.Surface;
        private Color iconForeground = ChatPalette.Accent;
        private bool pressed;
        private double hoverProgress;
        private int hoverAnimationVersion;

        public QuickCheckCard()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor, true);
            SetStyle(ControlStyles.StandardClick | ControlStyles.StandardDoubleClick, false);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            TabStop = true;
            AccessibleRole = AccessibleRole.PushButton;
        }

        public string Title { get { return title; } set { title = value ?? ""; AccessibleName = title; Invalidate(); } }
        public string Description { get { return description; } set { description = value ?? ""; Invalidate(); } }
        public string Icon { get { return icon; } set { icon = value ?? ""; Invalidate(); } }
        public Color IconBackground { get { return iconBackground; } set { iconBackground = value; Invalidate(); } }
        public Color IconForeground { get { return iconForeground; } set { iconForeground = value; Invalidate(); } }

        protected override void OnMouseEnter(EventArgs e) { AnimateHover(1.0); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { AnimateHover(0.0); base.OnMouseLeave(e); }

        private void AnimateHover(double target)
        {
            int version = ++hoverAnimationVersion;
            double start = hoverProgress;
            UiAnimation.Run(this, UiAnimation.HoverDuration, delegate(double progress)
            {
                if (version != hoverAnimationVersion || IsDisposed) return;
                hoverProgress = start + (target - start) * progress;
                Invalidate();
            }, null);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && Enabled)
            {
                pressed = true;
                Capture = true;
                Focus();
                Invalidate();
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            bool click = pressed && e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location);
            pressed = false;
            Capture = false;
            Invalidate();
            if (click && Enabled) OnClick(EventArgs.Empty);
            base.OnMouseUp(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (Enabled && (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space))
            {
                pressed = true;
                Invalidate();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            base.OnKeyDown(e);
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            bool click = pressed && (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space);
            pressed = false;
            Invalidate();
            if (click && Enabled) OnClick(EventArgs.Empty);
            base.OnKeyUp(e);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(Parent == null ? ChatPalette.Window : Parent.BackColor);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.None;
            Rectangle bounds = new Rectangle(0, 0, Width - 1, Height - 1);
            Color fill = pressed ? ChatPalette.Surface : UiAnimation.Blend(ChatPalette.Surface, ChatPalette.Hover, hoverProgress);
            Color border = ChatPalette.Border;
            using (SolidBrush background = new SolidBrush(fill))
            using (Pen outline = new Pen(border, Math.Max(1F, Scale(1))))
            {
                e.Graphics.FillRectangle(background, bounds);
                e.Graphics.DrawRectangle(outline, bounds);
            }
            using (SolidBrush tile = new SolidBrush(iconBackground))
            {
                Rectangle iconBox = new Rectangle(Scale(12), (Height - Scale(32)) / 2, Scale(32), Scale(32));
                e.Graphics.FillRectangle(tile, iconBox);
                PixelIcons.Draw(e.Graphics, new Rectangle(iconBox.X + Scale(7), iconBox.Y + Scale(7), Scale(18), Scale(18)), icon, iconForeground);
            }
            TextRenderer.DrawText(e.Graphics, title, UiTypography.EmphasisFont,
                new Rectangle(Scale(56), Scale(7), Width - Scale(88), Scale(18)), ChatPalette.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(e.Graphics, description, UiTypography.SmallFont,
                new Rectangle(Scale(56), Scale(25), Width - Scale(88), Scale(16)), ChatPalette.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            PixelIcons.Draw(e.Graphics, new Rectangle(Width - Scale(24), (Height - Scale(12)) / 2, Scale(12), Scale(12)), "send", ChatPalette.Quiet);
            if (Focused) ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(bounds, -4, -4));
        }

        private int Scale(int value)
        {
            return (int)(value * DeviceDpi / 96.0);
        }
    }

    internal sealed class StatusPill : RoundedPanel
    {
        private string icon = "";

        public StatusPill()
        {
            FillColor = ChatPalette.Bubble;
            BorderColor = ChatPalette.Border;
            CornerRadius = 1;
            ForeColor = ChatPalette.Text;
            Font = UiTypography.EmphasisFont;
            Size = new Size(96, 32);
            TextAlign = ContentAlignment.MiddleLeft;
        }

        public string Icon { get { return icon; } set { icon = value ?? ""; Invalidate(); } }
        public ContentAlignment TextAlign { get; set; }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            TextFormatFlags flags = TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            if (String.IsNullOrEmpty(icon))
            {
                if (TextAlign == ContentAlignment.MiddleLeft) flags |= TextFormatFlags.Left;
                else flags |= TextFormatFlags.HorizontalCenter;
                TextRenderer.DrawText(e.Graphics, Text, Font, Rectangle.Inflate(ClientRectangle, -6, 0), ForeColor, flags);
                return;
            }

            PixelIcons.Draw(e.Graphics, new Rectangle(Scale(12), (Height - Scale(16)) / 2, Scale(16), Scale(16)), icon, ChatPalette.Accent);
            TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(Scale(42), 0, Width - Scale(50), Height), ForeColor, flags | TextFormatFlags.Left);
        }

        private int Scale(int value)
        {
            return (int)(value * DeviceDpi / 96.0);
        }
    }

    internal sealed class RoundedButton : Control, IButtonControl
    {
        private bool pressed;
        private double hoverProgress;
        private int hoverAnimationVersion;
        private int radius = 1;
        private Color borderColor = Color.Transparent;
        private Color fillColor;
        private Color accentColor;
        private bool primary;
        private bool useCyan;
        private string iconGlyph = "";
        private bool iconAboveText;
        private DialogResult dialogResult;
        public Color FillColor { get { return fillColor; } set { fillColor = value; Invalidate(); } }
        public Color AccentColor { get { return accentColor; } set { accentColor = value; Invalidate(); } }
        public bool Primary { get { return primary; } set { primary = value; Invalidate(); } }
        public bool UseCyan { get { return useCyan; } set { useCyan = value; Invalidate(); } }
        public Color BorderColor { get { return borderColor; } set { borderColor = value; Invalidate(); } }
        public int CornerRadius { get { return radius; } set { radius = Math.Max(2, value); Invalidate(); } }
        public string IconGlyph { get { return iconGlyph; } set { iconGlyph = value ?? ""; Invalidate(); } }
        public bool IconAboveText { get { return iconAboveText; } set { iconAboveText = value; Invalidate(); } }
        public DialogResult DialogResult { get { return dialogResult; } set { dialogResult = value; } }

        public void NotifyDefault(bool value) { }

        public void PerformClick()
        {
            if (Enabled && CanSelect) OnClick(EventArgs.Empty);
        }

        public RoundedButton()
        {
            FillColor = ChatPalette.Bubble;
            AccentColor = ChatPalette.Muted;
            ForeColor = ChatPalette.Text;
            Font = UiTypography.BodyFont;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor, true);
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            SetStyle(ControlStyles.StandardClick | ControlStyles.StandardDoubleClick, false);
            BackColor = Color.Transparent;
            TabStop = true;
            AccessibleRole = AccessibleRole.PushButton;
            TextAlign = ContentAlignment.MiddleCenter;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { AnimateHover(1.0); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { AnimateHover(0.0); base.OnMouseLeave(e); }

        private void AnimateHover(double target)
        {
            int version = ++hoverAnimationVersion;
            double start = hoverProgress;
            UiAnimation.Run(this, UiAnimation.HoverDuration, delegate(double progress)
            {
                if (version != hoverAnimationVersion || IsDisposed) return;
                hoverProgress = start + (target - start) * progress;
                Invalidate();
            }, null);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && Enabled)
            {
                pressed = true;
                Capture = true;
                Focus();
                Invalidate();
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            bool click = pressed && e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location);
            pressed = false;
            Capture = false;
            Invalidate();
            if (click && Enabled) OnClick(EventArgs.Empty);
            base.OnMouseUp(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (Enabled && (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space))
            {
                pressed = true;
                Invalidate();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            base.OnKeyDown(e);
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            bool click = pressed && (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space);
            pressed = false;
            Invalidate();
            if (click && Enabled) OnClick(EventArgs.Empty);
            base.OnKeyUp(e);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Invalidate();
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            Form form = FindForm();
            if (form != null && dialogResult != DialogResult.None) form.DialogResult = dialogResult;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Color background = Parent == null ? ChatPalette.Window : Parent.BackColor;
            RoundedPanel roundedParent = Parent as RoundedPanel;
            if (roundedParent != null) background = roundedParent.FillColor;
            e.Graphics.Clear(background);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.None;
            Rectangle bounds = new Rectangle(0, 0, Width - 1, Height - 1);
            Color resting = ChatPalette.Primary;
            Color hoverFill = ChatPalette.PrimaryHover;
            Color pressFill = ChatPalette.PrimaryPressed;
            Color accent = ChatPalette.Accent;
            Color fill = Primary ? resting : FillColor;
            Color hoverTarget = Primary ? hoverFill : ChatPalette.Hover;
            if (hoverProgress > 0) fill = UiAnimation.Blend(fill, hoverTarget, hoverProgress);
            if (pressed) fill = Primary ? pressFill : ChatPalette.Surface;
            if (!Enabled) fill = Color.FromArgb(42, 42, 42);
            using (GraphicsPath path = ShapeDrawing.RoundedRectangle(bounds, Scale(radius)))
            using (SolidBrush brush = new SolidBrush(fill))
            {
                e.Graphics.FillPath(brush, path);
                if (Primary) using (Pen pen = new Pen(accent, Math.Max(1F, Scale(1)))) e.Graphics.DrawPath(pen, path);
                else if (borderColor.A > 0) using (Pen pen = new Pen(borderColor, Math.Max(1F, Scale(1)))) e.Graphics.DrawPath(pen, path);
            }
            TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            if (TextAlign == ContentAlignment.MiddleLeft) flags |= TextFormatFlags.Left;
            else flags |= TextFormatFlags.HorizontalCenter;
            Rectangle textBounds = Rectangle.Inflate(bounds, -10, 0);
            if (TextAlign == ContentAlignment.MiddleLeft) textBounds = new Rectangle(bounds.Left + Padding.Left, bounds.Top, bounds.Width - Padding.Horizontal, bounds.Height);
            if (iconAboveText && !String.IsNullOrEmpty(iconGlyph))
            {
                PixelIcons.Draw(e.Graphics, new Rectangle((Width - Scale(18)) / 2, Scale(5), Scale(18), Scale(18)), iconGlyph, Enabled ? AccentColor : ChatPalette.Muted);
                TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(Scale(4), Scale(27), Width - Scale(8), Math.Max(Scale(18), Height - Scale(30))), Enabled ? ForeColor : ChatPalette.Muted, flags | TextFormatFlags.HorizontalCenter);
            }
            else if (String.IsNullOrEmpty(iconGlyph))
                TextRenderer.DrawText(e.Graphics, Text, Font, textBounds, Enabled ? ForeColor : ChatPalette.Muted, flags);
            else
            {
                int iconSize = Scale(14);
                int gap = Scale(7);
                Size textSize = TextRenderer.MeasureText(Text, Font, Size.Empty, TextFormatFlags.NoPadding);
                int totalWidth = iconSize + gap + textSize.Width;
                int left = TextAlign == ContentAlignment.MiddleLeft
                    ? bounds.Left + Padding.Left
                    : Math.Max(Scale(8), (Width - totalWidth) / 2);
                Rectangle iconBounds = new Rectangle(left, (Height - iconSize) / 2, iconSize, iconSize);
                Rectangle labelBounds = new Rectangle(left + iconSize + gap, 0, Math.Max(Scale(24), Width - left - iconSize - gap - Scale(6)), Height);
                PixelIcons.Draw(e.Graphics, iconBounds, iconGlyph, Enabled ? AccentColor : ChatPalette.Muted);
                TextRenderer.DrawText(e.Graphics, Text, Font, labelBounds, Enabled ? ForeColor : ChatPalette.Muted, flags | TextFormatFlags.Left);
            }
            if (Focused) ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(bounds, -3, -3));
            base.OnPaint(e);
        }

        public ContentAlignment TextAlign { get; set; }

        private int Scale(int value)
        {
            return (int)(value * DeviceDpi / 96.0);
        }
    }

    internal sealed class CheckmarkIcon : Control
    {
        public CheckmarkIcon()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.None;
            PixelIcons.Draw(e.Graphics, Rectangle.Inflate(ClientRectangle, -2, -2), "success", ChatPalette.Accent);
        }
    }

    internal sealed class PixelNikoIcon : Control
    {
        public PixelNikoIcon()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            float scale = Math.Min(Width / 64F, Height / 72F);
            int offsetX = (int)((Width - 64 * scale) / 2);
            int offsetY = (int)((Height - 72 * scale) / 2);
            e.Graphics.SmoothingMode = SmoothingMode.None;

            using (SolidBrush outline = new SolidBrush(ChatPalette.Outline))
            using (SolidBrush shell = new SolidBrush(ChatPalette.Surface))
            using (SolidBrush metal = new SolidBrush(ChatPalette.Metal))
            using (SolidBrush highlight = new SolidBrush(ChatPalette.Accent))
            using (SolidBrush eye = new SolidBrush(Color.FromArgb(218, 255, 170)))
            {
                Block(e.Graphics, outline, offsetX, offsetY, scale, 31, 7, 3, 10);
                Block(e.Graphics, outline, offsetX, offsetY, scale, 28, 2, 8, 5);
                Block(e.Graphics, highlight, offsetX, offsetY, scale, 30, 0, 4, 3);
                Block(e.Graphics, highlight, offsetX, offsetY, scale, 49, 9, 3, 2);
                Block(e.Graphics, highlight, offsetX, offsetY, scale, 53, 5, 2, 3);

                Block(e.Graphics, outline, offsetX, offsetY, scale, 14, 19, 36, 31);
                Block(e.Graphics, outline, offsetX, offsetY, scale, 10, 24, 4, 20);
                Block(e.Graphics, outline, offsetX, offsetY, scale, 50, 24, 4, 20);
                Block(e.Graphics, shell, offsetX, offsetY, scale, 18, 22, 28, 25);
                Block(e.Graphics, metal, offsetX, offsetY, scale, 21, 25, 22, 18);
                Block(e.Graphics, outline, offsetX, offsetY, scale, 24, 27, 16, 14);
                Block(e.Graphics, highlight, offsetX, offsetY, scale, 26, 29, 3, 9);
                Block(e.Graphics, eye, offsetX, offsetY, scale, 27, 30, 1, 5);
                Block(e.Graphics, highlight, offsetX, offsetY, scale, 36, 29, 3, 9);
                Block(e.Graphics, eye, offsetX, offsetY, scale, 37, 30, 1, 5);
                Block(e.Graphics, highlight, offsetX, offsetY, scale, 28, 43, 3, 2);
                Block(e.Graphics, highlight, offsetX, offsetY, scale, 34, 43, 3, 2);

                Block(e.Graphics, outline, offsetX, offsetY, scale, 21, 51, 22, 13);
                Block(e.Graphics, shell, offsetX, offsetY, scale, 24, 52, 16, 8);
                Block(e.Graphics, highlight, offsetX, offsetY, scale, 28, 55, 3, 3);
                Block(e.Graphics, highlight, offsetX, offsetY, scale, 34, 55, 3, 3);
                Block(e.Graphics, outline, offsetX, offsetY, scale, 17, 61, 11, 8);
                Block(e.Graphics, outline, offsetX, offsetY, scale, 36, 61, 11, 8);
                Block(e.Graphics, metal, offsetX, offsetY, scale, 20, 62, 6, 3);
                Block(e.Graphics, metal, offsetX, offsetY, scale, 38, 62, 6, 3);
                Block(e.Graphics, shell, offsetX, offsetY, scale, 7, 31, 5, 10);
                Block(e.Graphics, shell, offsetX, offsetY, scale, 52, 31, 5, 10);
            }
        }

        private static void Block(Graphics graphics, Brush brush, int offsetX, int offsetY, float scale, int x, int y, int width, int height)
        {
            graphics.FillRectangle(brush, offsetX + x * scale, offsetY + y * scale, width * scale, height * scale);
        }
    }

    internal sealed class MiniTrendLine : Control
    {
        private readonly List<float> values = new List<float>();

        public MiniTrendLine()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        public void AddSample(float value)
        {
            values.Add(Math.Max(0, Math.Min(100, value)));
            if (values.Count > 30) values.RemoveAt(0);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (Width < 2 || Height < 2) return;
            e.Graphics.SmoothingMode = SmoothingMode.None;
            if (values.Count < 2)
            {
                using (Pen idle = new Pen(Color.FromArgb(110, ChatPalette.Accent), 1.4F))
                    e.Graphics.DrawLine(idle, 0, Height / 2, Width, Height / 2);
                return;
            }

            PointF[] points = new PointF[values.Count];
            for (int i = 0; i < values.Count; i++)
            {
                float x = (float)i * (Width - 1) / Math.Max(1, values.Count - 1);
                float y = Height - 1 - values[i] * (Height - 2) / 100F;
                points[i] = new PointF(x, y);
            }
            using (Pen line = new Pen(ChatPalette.Accent, 1F))
            {
                e.Graphics.DrawLines(line, points);
            }
        }
    }
}
