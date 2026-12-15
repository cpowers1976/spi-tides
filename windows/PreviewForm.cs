using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SPITidesSaver
{
    // The little picture inside Windows' Screen Saver Settings. Drawn by hand (a gently
    // moving wave and the name) instead of loading the whole app into a tiny box.
    class PreviewForm : Form
    {
        readonly IntPtr parent;
        readonly Timer tick;
        float phase;

        public PreviewForm(IntPtr parent)
        {
            this.parent = parent;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            DoubleBuffered = true;
            BackColor = Color.FromArgb(15, 20, 31);
            GetClientRect(parent, out RECT r);
            StartPosition = FormStartPosition.Manual;
            Bounds = new Rectangle(0, 0, r.Right - r.Left, r.Bottom - r.Top);
            tick = new Timer { Interval = 50 };
            tick.Tick += (s, e) =>
            {
                if (!IsWindow(parent)) { Close(); return; }   // settings window went away
                phase += 0.08f;
                Invalidate();
            };
            tick.Start();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.Parent = parent;
                cp.Style = unchecked((int)0x50000000);   // WS_CHILD | WS_VISIBLE
                cp.ExStyle = 0;
                return cp;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int w = ClientSize.Width, h = ClientSize.Height;
            float mid = h * 0.62f;
            var pts = new PointF[w / 2 + 3];
            for (int i = 0; i < pts.Length - 2; i++)
            {
                float x = i * 2;
                pts[i] = new PointF(x, mid + (float)Math.Sin(x / w * Math.PI * 3 + phase) * h * 0.08f);
            }
            pts[pts.Length - 2] = new PointF(w, h);
            pts[pts.Length - 1] = new PointF(0, h);
            using (var b = new LinearGradientBrush(new Rectangle(0, (int)(mid - h * 0.1f), Math.Max(1, w), Math.Max(1, (int)(h * 0.5f))),
                Color.FromArgb(56, 189, 248), Color.FromArgb(14, 60, 110), 90f))
                g.FillPolygon(b, pts);
            using (var f = new Font("Segoe UI", Math.Max(7f, h / 9f), FontStyle.Bold, GraphicsUnit.Pixel))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center })
                g.DrawString("SPI Tides", f, Brushes.White, new RectangleF(0, h * 0.2f, w, h * 0.3f), sf);
        }

        protected override void OnFormClosed(FormClosedEventArgs e) { tick.Stop(); base.OnFormClosed(e); }

        [StructLayout(LayoutKind.Sequential)]
        struct RECT { public int Left, Top, Right, Bottom; }

        [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr hWnd, out RECT r);
        [DllImport("user32.dll")] static extern bool IsWindow(IntPtr hWnd);
    }
}
