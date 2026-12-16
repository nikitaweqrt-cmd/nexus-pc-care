using System;
using System.Drawing;
using System.IO;

namespace NexusPcCare
{
    public static class NikoSprites
    {
        private static Image[] DecodeFrames(string[] frames)
        {
            Image[] result = new Image[frames.Length];

            for (int i = 0; i < frames.Length; i++)
            {
                string data = frames[i];

                if (data.StartsWith("FRAME_"))
                {
                    result[i] = new Bitmap(96, 96);
                    continue;
                }

                byte[] bytes = Convert.FromBase64String(data);

                using (MemoryStream stream = new MemoryStream(bytes))
                using (Image original = Image.FromStream(stream))
                {
                    result[i] = new Bitmap(original);
                }
            }

            return result;
        }

        public static Image[] GetCalmFrames()
        {
            return DecodeFrames(new string[] {
                "FRAME_0", "FRAME_1", "FRAME_2", "FRAME_3"
            });
        }

        public static Image[] GetWorriedFrames()
        {
            return DecodeFrames(new string[] {
                "FRAME_0", "FRAME_1", "FRAME_2", "FRAME_3"
            });
        }

        public static Image[] GetScanningFrames()
        {
            return DecodeFrames(new string[] {
                "FRAME_0", "FRAME_1", "FRAME_2", "FRAME_3"
            });
        }

        public static Image[] GetSleepingFrames()
        {
            return DecodeFrames(new string[] {
                "FRAME_0", "FRAME_1", "FRAME_2", "FRAME_3"
            });
        }

        public static Image[] GetAlertFrames()
        {
            return DecodeFrames(new string[] {
                "FRAME_0", "FRAME_1", "FRAME_2", "FRAME_3"
            });
        }
    }
}