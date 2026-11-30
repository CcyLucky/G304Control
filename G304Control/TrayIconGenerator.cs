using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace G304Control
{
    public static class TrayIconGenerator
    {
        [DllImport("user32.dll", SetLastError = true)]
        static extern bool DestroyIcon(IntPtr hIcon);

        public static Icon CreateBatteryIcon(int? percentage, bool isOffline)
        {
            int size = Math.Max(16, Math.Min(64, SystemInformation.SmallIconSize.Width));
            using (Bitmap bmp = new Bitmap(size, size))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                Color accent;
                if (isOffline || !percentage.HasValue)
                    accent = Color.FromArgb(148, 163, 184);
                else if (percentage.Value <= 20)
                    accent = Color.FromArgb(248, 113, 113);
                else if (percentage.Value <= 40)
                    accent = Color.FromArgb(251, 191, 36);
                else
                    accent = Color.FromArgb(74, 222, 128);

                g.Clear(Color.Transparent);
                string text = (isOffline || !percentage.HasValue) ? "--" : percentage.Value.ToString();

                if (size <= 20)
                {
                    g.SmoothingMode = SmoothingMode.None;
                    g.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;

                    int barH = 2;
                    int textAreaH = size - barH - 1;

                    using (SolidBrush bgBrush = new SolidBrush(Color.FromArgb(245, 24, 24, 27)))
                        g.FillRectangle(bgBrush, 0, 0, size, size);

                    using (SolidBrush trackBrush = new SolidBrush(Color.FromArgb(63, 63, 70)))
                        g.FillRectangle(trackBrush, 1, size - barH, size - 2, barH);

                    if (!isOffline && percentage.HasValue)
                    {
                        int barMaxW = size - 2;
                        int barW = Math.Max(1, (int)Math.Round(barMaxW * (Math.Max(0, Math.Min(100, percentage.Value)) / 100.0)));
                        using (SolidBrush fillBrush = new SolidBrush(accent))
                            g.FillRectangle(fillBrush, 1, size - barH, barW, barH);
                    }

                    float fontSize = text.Length >= 3 ? 7.5f : (size >= 20 ? 11.0f : 9.5f);
                    using (Font font = new Font("Tahoma", fontSize, FontStyle.Bold, GraphicsUnit.Pixel))
                    using (SolidBrush textBrush = new SolidBrush(Color.White))
                    using (StringFormat sf = new StringFormat(StringFormat.GenericTypographic))
                    {
                        sf.Alignment = StringAlignment.Center;
                        sf.LineAlignment = StringAlignment.Center;
                        sf.FormatFlags |= StringFormatFlags.NoWrap;
                        g.DrawString(text, font, textBrush, new RectangleF(0, 0, size, textAreaH), sf);
                    }
                }
                else
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

                    int border = Math.Max(1, (int)Math.Round(size / 18.0));
                    int radius = Math.Max(3, size / 6);
                    int barH = Math.Max(2, size / 10);
                    int barY = size - border - barH - 2;

                    using (GraphicsPath bgPath = CreateRoundedRect(new Rectangle(1, 1, size - 2, size - 2), radius))
                    using (SolidBrush bgBrush = new SolidBrush(Color.FromArgb(240, 24, 24, 27)))
                    using (Pen borderPen = new Pen(accent, border))
                    {
                        g.FillPath(bgBrush, bgPath);
                        g.DrawPath(borderPen, bgPath);
                    }

                    if (!isOffline && percentage.HasValue)
                    {
                        int barX = border + 3;
                        int barMaxW = size - barX * 2;
                        int barW = Math.Max(2, (int)Math.Round(barMaxW * (Math.Max(0, Math.Min(100, percentage.Value)) / 100.0)));
                        using (SolidBrush trackBrush = new SolidBrush(Color.FromArgb(63, 63, 70)))
                        using (SolidBrush fillBrush = new SolidBrush(accent))
                        {
                            g.FillRectangle(trackBrush, barX, barY, barMaxW, barH);
                            g.FillRectangle(fillBrush, barX, barY, barW, barH);
                        }
                    }

                    float fontSize = text.Length >= 3 ? size * 0.34f : size * 0.44f;
                    RectangleF textRect = new RectangleF(border + 1, border + 1, size - (border + 1) * 2, barY - border - 2);
                    using (Font font = new Font("Segoe UI", fontSize, FontStyle.Bold, GraphicsUnit.Pixel))
                    using (SolidBrush textBrush = new SolidBrush(Color.White))
                    using (StringFormat sf = new StringFormat(StringFormat.GenericTypographic))
                    {
                        sf.Alignment = StringAlignment.Center;
                        sf.LineAlignment = StringAlignment.Center;
                        sf.FormatFlags |= StringFormatFlags.NoWrap;
                        g.DrawString(text, font, textBrush, textRect, sf);
                    }
                }

                IntPtr hIcon = bmp.GetHicon();
                try
                {
                    using (Icon temp = Icon.FromHandle(hIcon))
                    {
                        return (Icon)temp.Clone();
                    }
                }
                finally
                {
                    DestroyIcon(hIcon);
                }
            }
        }

        public static void SaveStaticAppIcon(string outputPath)
        {
            const int size = 32;
            using (Bitmap bmp = new Bitmap(size, size))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                Color accent = Color.FromArgb(56, 189, 248);
                using (GraphicsPath bgPath = CreateRoundedRect(new Rectangle(1, 1, size - 2, size - 2), 6))
                using (SolidBrush bgBrush = new SolidBrush(Color.FromArgb(24, 24, 27)))
                using (Pen borderPen = new Pen(accent, 2.0f))
                {
                    g.FillPath(bgBrush, bgPath);
                    g.DrawPath(borderPen, bgPath);
                }

                using (Font f = new Font("Segoe UI", 10.5f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (SolidBrush b = new SolidBrush(Color.White))
                using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    g.DrawString("G304", f, b, new RectangleF(0, 0, size, size), sf);
                }

                using (MemoryStream ms = new MemoryStream())
                using (BinaryWriter bw = new BinaryWriter(ms))
                {
                    bw.Write((ushort)0);
                    bw.Write((ushort)1);
                    bw.Write((ushort)1);

                    byte[] pngBytes;
                    using (MemoryStream pngMs = new MemoryStream())
                    {
                        bmp.Save(pngMs, System.Drawing.Imaging.ImageFormat.Png);
                        pngBytes = pngMs.ToArray();
                    }

                    bw.Write((byte)size);
                    bw.Write((byte)size);
                    bw.Write((byte)0);
                    bw.Write((byte)0);
                    bw.Write((ushort)1);
                    bw.Write((ushort)32);
                    bw.Write((uint)pngBytes.Length);
                    bw.Write((uint)22);
                    bw.Write(pngBytes);

                    File.WriteAllBytes(outputPath, ms.ToArray());
                }
            }
        }

        private static GraphicsPath CreateRoundedRect(Rectangle bounds, int radius)
        {
            int d = radius * 2;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
