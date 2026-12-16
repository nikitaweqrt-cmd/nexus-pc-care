using System;
using System.Drawing;
using System.Windows.Forms;

namespace NexusPcCare
{
    public enum NikoState
    {
        Calm,
        Worried,
        Scanning,
        Sleeping,
        Alert
    }

    public class NikoForm : Form
    {
        private PictureBox robotPicture;
        private Label bubbleLabel;
        private Timer animationTimer;
        private Timer bubbleTimer;
        private Image[] currentFrames;
        private int currentFrameIndex;
        private Point dragStart;
        private Point formStart;
        private bool dragging;
        private bool compactMode;
        private Point expandedLocation;

        public NikoForm()
        {
            InitializeNiko();
        }

        private void InitializeNiko()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = Color.Magenta;
            TransparencyKey = Color.Magenta;
            Size = new Size(96, 120);

            robotPicture = new PictureBox();
            robotPicture.Size = new Size(96, 96);
            robotPicture.Location = new Point(0, 24);
            robotPicture.SizeMode = PictureBoxSizeMode.Zoom;
            robotPicture.BackColor = Color.Magenta;
            robotPicture.TabStop = false;
            Controls.Add(robotPicture);

            bubbleLabel = new Label();
            bubbleLabel.Location = new Point(0, 0);
            bubbleLabel.Size = new Size(96, 23);
            bubbleLabel.BackColor = Color.FromArgb(25, 45, 60);
            bubbleLabel.ForeColor = Color.White;
            bubbleLabel.TextAlign = ContentAlignment.MiddleCenter;
            bubbleLabel.Font = new Font("Segoe UI", 8, FontStyle.Bold);
            bubbleLabel.Visible = false;
            Controls.Add(bubbleLabel);

            animationTimer = new Timer();
            animationTimer.Interval = 150;
            animationTimer.Tick += AnimationTimer_Tick;

            bubbleTimer = new Timer();
            bubbleTimer.Interval = 4000;
            bubbleTimer.Tick += BubbleTimer_Tick;

            MouseDown += Drag_MouseDown;
            MouseMove += Drag_MouseMove;
            MouseUp += Drag_MouseUp;
            robotPicture.MouseDown += Drag_MouseDown;
            robotPicture.MouseMove += Drag_MouseMove;
            robotPicture.MouseUp += Drag_MouseUp;
            bubbleLabel.MouseDown += Drag_MouseDown;
            bubbleLabel.MouseMove += Drag_MouseMove;
            bubbleLabel.MouseUp += Drag_MouseUp;

            MouseDoubleClick += ToggleCompactMode;
            robotPicture.MouseDoubleClick += ToggleCompactMode;

            Rectangle screen = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(screen.Right - Width - 20,
                                 screen.Bottom - Height - 20);
            expandedLocation = Location;

            SetState(NikoState.Calm);
            animationTimer.Start();
        }

        private void AnimationTimer_Tick(object sender, EventArgs e)
        {
            if (currentFrames == null || currentFrames.Length == 0)
                return;

            currentFrameIndex++;
            if (currentFrameIndex >= currentFrames.Length)
                currentFrameIndex = 0;

            Image oldImage = robotPicture.Image;
            robotPicture.Image = currentFrames[currentFrameIndex];
            if (oldImage != null)
                oldImage.Dispose();
        }

        public void SetState(NikoState state)
        {
            Image[] newFrames;

            switch (state)
            {
                case NikoState.Calm:
                    newFrames = NikoSprites.GetCalmFrames();
                    break;
                case NikoState.Worried:
                    newFrames = NikoSprites.GetWorriedFrames();
                    break;
                case NikoState.Scanning:
                    newFrames = NikoSprites.GetScanningFrames();
                    break;
                case NikoState.Sleeping:
                    newFrames = NikoSprites.GetSleepingFrames();
                    break;
                case NikoState.Alert:
                    newFrames = NikoSprites.GetAlertFrames();
                    break;
                default:
                    newFrames = NikoSprites.GetCalmFrames();
                    break;
            }

            if (currentFrames != null)
            {
                foreach (Image image in currentFrames)
                {
                    if (image != null)
                        image.Dispose();
                }
            }

            currentFrames = newFrames;
            currentFrameIndex = 0;

            Image previous = robotPicture.Image;
            robotPicture.Image = currentFrames[0];
            if (previous != null && previous != robotPicture.Image)
                previous.Dispose();

            animationTimer.Start();
        }

        public void ShowBubble(string message)
        {
            bubbleLabel.Text = message;
            bubbleLabel.Visible = true;
            bubbleLabel.BringToFront();
            bubbleTimer.Stop();
            bubbleTimer.Start();
        }

        private void BubbleTimer_Tick(object sender, EventArgs e)
        {
            bubbleTimer.Stop();
            bubbleLabel.Visible = false;
        }

        private void Drag_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
                return;

            dragging = true;
            dragStart = Cursor.Position;
            formStart = Location;
        }

        private void Drag_MouseMove(object sender, MouseEventArgs e)
        {
            if (!dragging || e.Button != MouseButtons.Left)
                return;

            Point current = Cursor.Position;
            Location = new Point(formStart.X + current.X - dragStart.X,
                                 formStart.Y + current.Y - dragStart.Y);

            if (!compactMode)
                expandedLocation = Location;
        }

        private void Drag_MouseUp(object sender, MouseEventArgs e)
        {
            dragging = false;
        }

        private void ToggleCompactMode(object sender, MouseEventArgs e)
        {
            ToggleCompact();
        }

        public void ToggleCompact()
        {
            Rectangle screen = Screen.PrimaryScreen.WorkingArea;

            if (!compactMode)
            {
                expandedLocation = Location;
                compactMode = true;
                Size = new Size(96, 48);
                Location = new Point(screen.Right - Width - 20,
                                     screen.Bottom - Height);
                bubbleLabel.Visible = false;
            }
            else
            {
                compactMode = false;
                Size = new Size(96, 120);
                Location = expandedLocation;
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            animationTimer.Stop();
            bubbleTimer.Stop();
            animationTimer.Dispose();
            bubbleTimer.Dispose();

            if (currentFrames != null)
            {
                foreach (Image image in currentFrames)
                {
                    if (image != null)
                        image.Dispose();
                }
            }

            base.OnFormClosing(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Color.Magenta);
            base.OnPaint(e);
        }
    }
}