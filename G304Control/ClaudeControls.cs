using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace G304Control
{
    public class ClaudeTheme
    {
        public bool IsDark { get; private set; }
        public Color WindowBg { get; private set; }
        public Color CardBg { get; private set; }
        public Color CardBorder { get; private set; }
        public Color InputBg { get; private set; }
        public Color InputBorder { get; private set; }
        public Color SubtleBg { get; private set; }
        public Color SubtleHover { get; private set; }
        public Color TextPrimary { get; private set; }
        public Color TextSecondary { get; private set; }
        public Color TextMuted { get; private set; }
        public Color Accent { get; private set; }
        public Color AccentHover { get; private set; }
        public Color AccentSoftBg { get; private set; }
        public Color Success { get; private set; }
        public Color Warning { get; private set; }
        public Color Danger { get; private set; }
        public Color TrackBg { get; private set; }

        public static readonly ClaudeTheme Light = new ClaudeTheme
        {
            IsDark = false,
            WindowBg = Color.FromArgb(250, 249, 245),     // #FAF9F5 warm parchment
            CardBg = Color.FromArgb(255, 255, 255),       // #FFFFFF clean card
            CardBorder = Color.FromArgb(229, 226, 218),   // #E5E2DA warm hairline
            InputBg = Color.FromArgb(247, 245, 240),      // #F7F5F0
            InputBorder = Color.FromArgb(216, 212, 202),  // #D8D4CA
            SubtleBg = Color.FromArgb(240, 238, 230),     // #F0EEE6 warm stone
            SubtleHover = Color.FromArgb(229, 226, 216),
            TextPrimary = Color.FromArgb(20, 20, 19),     // #141413 deep ink
            TextSecondary = Color.FromArgb(82, 80, 74),   // #52504A
            TextMuted = Color.FromArgb(128, 125, 117),    // #807D75
            Accent = Color.FromArgb(217, 119, 87),        // #D97757 Claude terracotta
            AccentHover = Color.FromArgb(199, 101, 70),   // #C76546
            AccentSoftBg = Color.FromArgb(251, 239, 234), // #FBEFEA
            Success = Color.FromArgb(46, 125, 91),        // #2E7D5B warm sage green
            Warning = Color.FromArgb(194, 120, 3),
            Danger = Color.FromArgb(196, 69, 69),
            TrackBg = Color.FromArgb(232, 229, 220)
        };

        public static readonly ClaudeTheme Dark = new ClaudeTheme
        {
            IsDark = true,
            WindowBg = Color.FromArgb(31, 30, 28),        // #1F1E1C warm charcoal
            CardBg = Color.FromArgb(42, 41, 38),          // #2A2926
            CardBorder = Color.FromArgb(64, 62, 57),      // #403E39
            InputBg = Color.FromArgb(51, 49, 46),         // #33312E
            InputBorder = Color.FromArgb(78, 75, 69),
            SubtleBg = Color.FromArgb(56, 54, 50),
            SubtleHover = Color.FromArgb(69, 67, 62),
            TextPrimary = Color.FromArgb(244, 242, 236),  // #F4F2EC warm ivory
            TextSecondary = Color.FromArgb(194, 190, 180),
            TextMuted = Color.FromArgb(145, 141, 132),
            Accent = Color.FromArgb(217, 119, 87),        // #D97757 Claude terracotta
            AccentHover = Color.FromArgb(228, 134, 103),
            AccentSoftBg = Color.FromArgb(64, 46, 39),
            Success = Color.FromArgb(86, 179, 135),
            Warning = Color.FromArgb(234, 179, 8),
            Danger = Color.FromArgb(224, 102, 102),
            TrackBg = Color.FromArgb(64, 62, 57)
        };
    }

    public static class DrawUtil
    {
        public static GraphicsPath RoundedRect(RectangleF bounds, float radius)
        {
            float d = radius * 2f;
            GraphicsPath path = new GraphicsPath();
            if (d <= 0.5f)
            {
                path.AddRectangle(bounds);
                return path;
            }
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    public class ClaudeCard : Panel
    {
        public ClaudeTheme Theme { get; set; }
        public int Radius { get; set; }

        public ClaudeCard()
        {
            Theme = ClaudeTheme.Light;
            Radius = 12;
            DoubleBuffered = true;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath path = DrawUtil.RoundedRect(rect, Radius))
            using (SolidBrush bg = new SolidBrush(Theme.CardBg))
            using (Pen border = new Pen(Theme.CardBorder, 1f))
            {
                e.Graphics.FillPath(bg, path);
                e.Graphics.DrawPath(border, path);
            }
        }
    }

    public enum ClaudeButtonKind
    {
        Primary,
        Secondary,
        Outline
    }

    public class ClaudeButton : Control
    {
        private bool _hover = false;
        private bool _pressed = false;

        public ClaudeTheme Theme { get; set; }
        public ClaudeButtonKind Kind { get; set; }
        public int Radius { get; set; }

        public ClaudeButton()
        {
            Theme = ClaudeTheme.Light;
            Kind = ClaudeButtonKind.Secondary;
            Radius = 8;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _pressed = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            Color fill;
            Color borderCol;
            Color textCol;

            if (Kind == ClaudeButtonKind.Primary)
            {
                fill = _pressed ? ControlPaint.Dark(Theme.Accent, 0.08f) : (_hover ? Theme.AccentHover : Theme.Accent);
                borderCol = fill;
                textCol = Color.White;
            }
            else if (Kind == ClaudeButtonKind.Outline)
            {
                fill = _hover ? Theme.SubtleBg : Theme.CardBg;
                borderCol = Theme.InputBorder;
                textCol = Theme.TextPrimary;
            }
            else
            {
                fill = _pressed ? Theme.InputBorder : (_hover ? Theme.SubtleHover : Theme.SubtleBg);
                borderCol = Theme.CardBorder;
                textCol = Theme.TextPrimary;
            }

            if (!Enabled)
            {
                fill = Theme.SubtleBg;
                textCol = Theme.TextMuted;
            }

            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath path = DrawUtil.RoundedRect(rect, Radius))
            using (SolidBrush bg = new SolidBrush(fill))
            using (Pen border = new Pen(borderCol, 1f))
            {
                e.Graphics.FillPath(bg, path);
                e.Graphics.DrawPath(border, path);
            }

            using (SolidBrush tb = new SolidBrush(textCol))
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                e.Graphics.DrawString(Text, Font, tb, new RectangleF(0, 0, Width, Height), sf);
            }
        }
    }

    public class ClaudeBadge : Label
    {
        public ClaudeTheme Theme { get; set; }
        public bool AccentStyle { get; set; }

        public ClaudeBadge()
        {
            Theme = ClaudeTheme.Light;
            AutoSize = true;
            Padding = new Padding(8, 3, 8, 3);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Color bg = AccentStyle ? Theme.AccentSoftBg : Theme.SubtleBg;
            Color fg = AccentStyle ? Theme.Accent : Theme.TextSecondary;
            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath path = DrawUtil.RoundedRect(rect, Height / 2f))
            using (SolidBrush b = new SolidBrush(bg))
            {
                e.Graphics.FillPath(b, path);
            }
            using (SolidBrush tb = new SolidBrush(fg))
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                e.Graphics.DrawString(Text, Font, tb, new RectangleF(0, 0, Width, Height), sf);
            }
        }
    }

    public class ClaudeProgressBar : Control
    {
        private int _value = 0;
        public ClaudeTheme Theme { get; set; }
        public Color FillColor { get; set; }

        public int Value
        {
            get { return _value; }
            set { _value = Math.Max(0, Math.Min(100, value)); Invalidate(); }
        }

        public ClaudeProgressBar()
        {
            Theme = ClaudeTheme.Light;
            FillColor = Color.FromArgb(46, 125, 91);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF track = new RectangleF(0, 0, Width - 1, Height - 1);
            float rad = Math.Min(Height / 2f, 6f);
            using (GraphicsPath tp = DrawUtil.RoundedRect(track, rad))
            using (SolidBrush tb = new SolidBrush(Theme.TrackBg))
            {
                e.Graphics.FillPath(tb, tp);
            }

            if (_value > 0)
            {
                float fw = Math.Max(Height, (Width - 1) * (_value / 100f));
                RectangleF fill = new RectangleF(0, 0, Math.Min(Width - 1, fw), Height - 1);
                using (GraphicsPath fp = DrawUtil.RoundedRect(fill, rad))
                using (SolidBrush fb = new SolidBrush(FillColor))
                {
                    e.Graphics.FillPath(fb, fp);
                }
            }
        }
    }

    public class ClaudeSlider : Control
    {
        private int _min = 200;
        private int _max = 12000;
        private int _step = 50;
        private int _value = 1800;
        private bool _dragging = false;

        public ClaudeTheme Theme { get; set; }
        public event EventHandler ValueChanged;

        public int Minimum { get { return _min; } set { _min = value; Invalidate(); } }
        public int Maximum { get { return _max; } set { _max = value; Invalidate(); } }
        public int Step { get { return _step; } set { _step = Math.Max(1, value); } }

        public int Value
        {
            get { return _value; }
            set
            {
                int snapped = SnapValue(value);
                if (snapped != _value)
                {
                    _value = snapped;
                    Invalidate();
                    if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
                }
            }
        }

        public ClaudeSlider()
        {
            Theme = ClaudeTheme.Light;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }

        private int SnapValue(int v)
        {
            v = Math.Max(_min, Math.Min(_max, v));
            int offset = v - _min;
            offset = ((offset + _step / 2) / _step) * _step;
            return Math.Max(_min, Math.Min(_max, _min + offset));
        }

        private void UpdateFromX(int x)
        {
            float pad = Height * 0.42f;
            float usable = Math.Max(1f, Width - pad * 2f);
            float ratio = Math.Max(0f, Math.Min(1f, (x - pad) / usable));
            Value = (int)Math.Round(_min + ratio * (_max - _min));
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                _dragging = true;
                UpdateFromX(e.X);
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (_dragging) UpdateFromX(e.X);
            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            _dragging = false;
            base.OnMouseUp(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            float pad = Height * 0.42f;
            float usable = Math.Max(1f, Width - pad * 2f);
            float ratio = (_max > _min) ? (float)(_value - _min) / (_max - _min) : 0f;
            float cx = pad + ratio * usable;
            float cy = Height / 2f;
            float trackH = Math.Max(4f, Height * 0.22f);

            RectangleF trackRect = new RectangleF(pad, cy - trackH / 2f, usable, trackH);
            using (GraphicsPath tp = DrawUtil.RoundedRect(trackRect, trackH / 2f))
            using (SolidBrush tb = new SolidBrush(Theme.TrackBg))
            {
                e.Graphics.FillPath(tb, tp);
            }

            if (cx > pad)
            {
                RectangleF activeRect = new RectangleF(pad, cy - trackH / 2f, cx - pad, trackH);
                using (GraphicsPath ap = DrawUtil.RoundedRect(activeRect, trackH / 2f))
                using (SolidBrush ab = new SolidBrush(Theme.Accent))
                {
                    e.Graphics.FillPath(ab, ap);
                }
            }

            float thumbR = Math.Max(6f, Height * 0.34f);
            RectangleF thumbRect = new RectangleF(cx - thumbR, cy - thumbR, thumbR * 2f, thumbR * 2f);
            using (SolidBrush shadow = new SolidBrush(Color.FromArgb(28, 0, 0, 0)))
            {
                RectangleF sr = thumbRect;
                sr.Offset(0, 1.5f);
                e.Graphics.FillEllipse(shadow, sr);
            }
            using (SolidBrush fill = new SolidBrush(Color.White))
            using (Pen ring = new Pen(Theme.Accent, 2.2f))
            {
                e.Graphics.FillEllipse(fill, thumbRect);
                e.Graphics.DrawEllipse(ring, thumbRect);
            }
        }
    }

    public class ClaudeSegmentedControl : Control
    {
        private string[] _items = new string[0];
        private int _selectedIndex = 0;
        private int _hoverIndex = -1;

        public ClaudeTheme Theme { get; set; }
        public event EventHandler SelectedIndexChanged;

        public string[] Items
        {
            get { return _items; }
            set { _items = value ?? new string[0]; Invalidate(); }
        }

        public int SelectedIndex
        {
            get { return _selectedIndex; }
            set
            {
                if (_items.Length == 0) return;
                int next = Math.Max(0, Math.Min(_items.Length - 1, value));
                if (next != _selectedIndex)
                {
                    _selectedIndex = next;
                    Invalidate();
                    if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
                }
            }
        }

        public ClaudeSegmentedControl()
        {
            Theme = ClaudeTheme.Light;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (_items.Length > 0)
            {
                int idx = Math.Max(0, Math.Min(_items.Length - 1, (int)(e.X / ((float)Width / _items.Length))));
                if (idx != _hoverIndex) { _hoverIndex = idx; Invalidate(); }
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hoverIndex = -1;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && _items.Length > 0)
            {
                SelectedIndex = Math.Max(0, Math.Min(_items.Length - 1, (int)(e.X / ((float)Width / _items.Length))));
            }
            base.OnMouseDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            RectangleF outer = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath op = DrawUtil.RoundedRect(outer, 8f))
            using (SolidBrush ob = new SolidBrush(Theme.SubtleBg))
            using (Pen border = new Pen(Theme.CardBorder, 1f))
            {
                e.Graphics.FillPath(ob, op);
                e.Graphics.DrawPath(border, op);
            }

            if (_items.Length == 0) return;
            float segW = (Width - 6f) / _items.Length;

            for (int i = 0; i < _items.Length; i++)
            {
                RectangleF sr = new RectangleF(3f + i * segW, 3f, segW, Height - 6f);
                if (i == _selectedIndex)
                {
                    using (GraphicsPath sp = DrawUtil.RoundedRect(sr, 6f))
                    using (SolidBrush sb = new SolidBrush(Theme.CardBg))
                    using (Pen spen = new Pen(Theme.InputBorder, 1f))
                    {
                        e.Graphics.FillPath(sb, sp);
                        e.Graphics.DrawPath(spen, sp);
                    }
                }
                else if (i == _hoverIndex)
                {
                    using (GraphicsPath sp = DrawUtil.RoundedRect(sr, 6f))
                    using (SolidBrush hb = new SolidBrush(Theme.SubtleHover))
                    {
                        e.Graphics.FillPath(hb, sp);
                    }
                }

                Color tc = (i == _selectedIndex) ? Theme.Accent : Theme.TextSecondary;
                Font f = (i == _selectedIndex) ? new Font(Font, FontStyle.Bold) : Font;
                try
                {
                    using (SolidBrush tb = new SolidBrush(tc))
                    using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    {
                        e.Graphics.DrawString(_items[i], f, tb, sr, sf);
                    }
                }
                finally
                {
                    if (i == _selectedIndex) f.Dispose();
                }
            }
        }
    }

    public class ClaudeSwitch : Control
    {
        private bool _checked = false;
        public ClaudeTheme Theme { get; set; }
        public event EventHandler CheckedChanged;

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked != value)
                {
                    _checked = value;
                    Invalidate();
                    if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
                }
            }
        }

        public ClaudeSwitch()
        {
            Theme = ClaudeTheme.Light;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) Checked = !Checked;
            base.OnMouseDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            float h = Height - 2f;
            float w = Width - 2f;
            RectangleF pill = new RectangleF(1f, 1f, w, h);
            Color bg = _checked ? Theme.Accent : Theme.InputBorder;
            using (GraphicsPath pp = DrawUtil.RoundedRect(pill, h / 2f))
            using (SolidBrush b = new SolidBrush(bg))
            {
                e.Graphics.FillPath(b, pp);
            }

            float knobSize = h - 4f;
            float kx = _checked ? (w - knobSize - 1f) : 3f;
            using (SolidBrush kb = new SolidBrush(Color.White))
            {
                e.Graphics.FillEllipse(kb, kx, 3f, knobSize, knobSize);
            }
        }
    }
}
