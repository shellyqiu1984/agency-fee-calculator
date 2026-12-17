using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AgencyFee
{
    /// <summary>白底圆角卡片。</summary>
    internal class CardPanel : Panel
    {
        public int Radius = 12;
        public Color FillColor = Color.White;
        public Color BorderColor = Theme.Border;
        public bool DrawBorder = true;

        public CardPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint |
                     ControlStyles.ResizeRedraw, true);
            BackColor = Color.White;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateRegion();
        }

        private void UpdateRegion()
        {
            if (Width <= 0 || Height <= 0) return;
            using (GraphicsPath path = Theme.RoundedPath(new RectangleF(0, 0, Width, Height), Radius))
            {
                Region old = Region;
                Region = new Region(path);
                if (old != null) old.Dispose();
            }
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(FillColor);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using (GraphicsPath path = Theme.RoundedPath(rect, Radius))
            {
                using (SolidBrush brush = new SolidBrush(FillColor))
                {
                    e.Graphics.FillPath(brush, path);
                }
                if (DrawBorder)
                {
                    using (Pen pen = new Pen(BorderColor, 1f))
                    {
                        e.Graphics.DrawPath(pen, path);
                    }
                }
            }
            base.OnPaint(e);
        }
    }

    /// <summary>浅色渐变结果卡。</summary>
    internal class GradientCard : Panel
    {
        public int Radius = 12;
        public Color Color1 = Theme.MintPale;
        public Color Color2 = Theme.SkyPale;

        public GradientCard()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint |
                     ControlStyles.ResizeRedraw, true);
            BackColor = Color1;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateRegion();
        }

        private void UpdateRegion()
        {
            if (Width <= 0 || Height <= 0) return;
            using (GraphicsPath path = Theme.RoundedPath(new RectangleF(0, 0, Width, Height), Radius))
            {
                Region old = Region;
                Region = new Region(path);
                if (old != null) old.Dispose();
            }
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(Color1);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = new Rectangle(0, 0, Width, Height);
            using (LinearGradientBrush brush = new LinearGradientBrush(rect, Color1, Color2, 18f))
            {
                e.Graphics.FillRectangle(brush, rect);
            }

            using (GraphicsPath path = Theme.RoundedPath(new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), Radius))
            using (Pen pen = new Pen(Theme.BorderStrong, 1f))
            {
                e.Graphics.DrawPath(pen, path);
            }
            base.OnPaint(e);
        }
    }

    internal enum ButtonKind
    {
        Primary,
        Outline,
        Ghost,
        Gold
    }

    /// <summary>圆角按钮，自绘以避免系统按钮的陈旧外观。</summary>
    internal class AccentButton : Button
    {
        private bool _hover;
        private bool _pressed;
        public ButtonKind Kind = ButtonKind.Primary;
        public int Radius = 8;

        public AccentButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint |
                     ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
            Cursor = Cursors.Hand;
            Font = Theme.F(9.5f, FontStyle.Bold);
            ForeColor = Color.White;
            Height = 38;
            TabStop = true;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (Width <= 0 || Height <= 0) return;
            using (GraphicsPath path = Theme.RoundedPath(new RectangleF(0, 0, Width, Height), Radius))
            {
                Region old = Region;
                Region = new Region(path);
                if (old != null) old.Dispose();
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            _pressed = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs mevent)
        {
            _pressed = true;
            Invalidate();
            base.OnMouseDown(mevent);
        }

        protected override void OnMouseUp(MouseEventArgs mevent)
        {
            _pressed = false;
            Invalidate();
            base.OnMouseUp(mevent);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            Invalidate();
            base.OnEnabledChanged(e);
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            pevent.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            pevent.Graphics.Clear(Parent != null ? Parent.BackColor : Theme.Card);

            Color fill;
            Color border = Color.Transparent;
            Color text;

            if (!Enabled)
            {
                fill = Color.FromArgb(234, 242, 249);
                text = Color.FromArgb(163, 181, 198);
            }
            else if (Kind == ButtonKind.Primary)
            {
                fill = _pressed ? Color.FromArgb(39, 111, 166) : (_hover ? Color.FromArgb(62, 141, 208) : Theme.Teal);
                text = Color.White;
            }
            else if (Kind == ButtonKind.Gold)
            {
                fill = _pressed ? Color.FromArgb(39, 111, 166) : (_hover ? Color.FromArgb(107, 180, 240) : Theme.Teal);
                text = Color.White;
            }
            else if (Kind == ButtonKind.Outline)
            {
                fill = _hover ? Color.FromArgb(243, 250, 255) : Color.White;
                border = _hover ? Theme.Teal : Theme.BorderStrong;
                text = Theme.TealDark;
            }
            else
            {
                fill = _hover ? Color.FromArgb(242, 248, 254) : Color.White;
                border = Theme.Border;
                text = Theme.Muted;
            }

            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Theme.RoundedPath(rect, Radius))
            {
                using (SolidBrush brush = new SolidBrush(fill))
                {
                    pevent.Graphics.FillPath(brush, path);
                }
                if (border != Color.Transparent)
                {
                    using (Pen pen = new Pen(border, 1f))
                    {
                        pevent.Graphics.DrawPath(pen, path);
                    }
                }
            }

            TextFormatFlags flags = TextFormatFlags.HorizontalCenter |
                                    TextFormatFlags.VerticalCenter |
                                    TextFormatFlags.NoPadding |
                                    TextFormatFlags.SingleLine;
            Rectangle textRect = new Rectangle(2, 0, Width - 4, Height);
            TextRenderer.DrawText(pevent.Graphics, Text, Font, textRect, text, flags);
        }
    }

    internal enum NavIcon
    {
        Calculator,
        Layers,
        Table
    }

    /// <summary>左侧导航按钮。</summary>
    internal class NavButton : Button
    {
        private bool _hover;
        private bool _selected;
        public NavIcon IconKind = NavIcon.Calculator;

        public bool Selected
        {
            get { return _selected; }
            set
            {
                if (_selected != value)
                {
                    _selected = value;
                    Invalidate();
                }
            }
        }

        public NavButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint |
                     ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
            Cursor = Cursors.Hand;
            Font = Theme.F(10f);
            ForeColor = Theme.Muted;
            Height = 48;
            TextAlign = ContentAlignment.MiddleLeft;
            TabStop = true;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            Graphics g = pevent.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.Sidebar);

            Rectangle rect = new Rectangle(8, 2, Width - 16, Height - 4);
            Color fill = _selected ? Theme.SidebarSelected : (_hover ? Theme.SidebarHover : Theme.Sidebar);
            using (GraphicsPath path = Theme.RoundedPath(rect, 8))
            using (SolidBrush brush = new SolidBrush(fill))
            {
                g.FillPath(brush, path);
            }

            if (_selected)
            {
                using (SolidBrush accent = new SolidBrush(Theme.Teal))
                {
                    g.FillRectangle(accent, 0, 14, 3, Height - 28);
                }
            }

            Color iconColor = _selected ? Theme.TealDark : Color.FromArgb(143, 169, 192);
            DrawIcon(g, new Rectangle(22, Height / 2 - 9, 18, 18), iconColor);
            TextRenderer.DrawText(g, Text, Font,
                new Rectangle(50, 0, Width - 58, Height),
                _selected ? Theme.TealDark : Theme.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }

        private void DrawIcon(Graphics g, Rectangle r, Color color)
        {
            using (Pen pen = new Pen(color, 1.6f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;

                if (IconKind == NavIcon.Calculator)
                {
                    g.DrawRectangle(pen, r.X + 3, r.Y + 1, r.Width - 6, r.Height - 2);
                    g.DrawLine(pen, r.X + 3, r.Y + 6, r.Right - 3, r.Y + 6);
                    g.DrawLine(pen, r.X + 6, r.Y + 10, r.X + 7, r.Y + 10);
                    g.DrawLine(pen, r.X + 11, r.Y + 10, r.X + 12, r.Y + 10);
                    g.DrawLine(pen, r.X + 6, r.Y + 14, r.X + 7, r.Y + 14);
                    g.DrawLine(pen, r.X + 11, r.Y + 14, r.X + 12, r.Y + 14);
                }
                else if (IconKind == NavIcon.Layers)
                {
                    g.DrawRectangle(pen, r.X + 2, r.Y + 5, r.Width - 4, r.Height - 8);
                    g.DrawLine(pen, r.X + 5, r.Y + 2, r.Right - 2, r.Y + 2);
                    g.DrawLine(pen, r.X + 7, r.Y + 9, r.Right - 5, r.Y + 9);
                    g.DrawLine(pen, r.X + 7, r.Y + 13, r.Right - 5, r.Y + 13);
                }
                else
                {
                    g.DrawRectangle(pen, r.X + 2, r.Y + 2, r.Width - 4, r.Height - 4);
                    g.DrawLine(pen, r.X + 2, r.Y + 7, r.Right - 2, r.Y + 7);
                    g.DrawLine(pen, r.X + 7, r.Y + 7, r.X + 7, r.Bottom - 2);
                }
            }
        }
    }

    /// <summary>带边框、提示文字和焦点态的输入框。</summary>
    internal class InputShell : Panel
    {
        private readonly TextBox _box;
        private bool _focused;
        private bool _error;
        private string _cue;
        private const int EM_SETCUEBANNER = 0x1501;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        public event EventHandler ValueChanged;

        public InputShell(string cue, float fontSize, int height)
        {
            _cue = cue;
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint |
                     ControlStyles.ResizeRedraw, true);
            BackColor = Color.White;
            Height = height;
            _box = new TextBox();
            _box.BorderStyle = BorderStyle.None;
            _box.Font = Theme.F(fontSize);
            _box.ForeColor = Theme.Text;
            _box.BackColor = Color.White;
            _box.AutoSize = false;
            _box.TextChanged += delegate
            {
                if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
            };
            _box.GotFocus += delegate { _focused = true; Invalidate(); };
            _box.LostFocus += delegate { _focused = false; Invalidate(); };
            Controls.Add(_box);
        }

        public TextBox Box
        {
            get { return _box; }
        }

        public string Value
        {
            get { return _box.Text; }
            set { _box.Text = value; }
        }

        public bool Error
        {
            get { return _error; }
            set
            {
                if (_error != value)
                {
                    _error = value;
                    Invalidate();
                }
            }
        }

        public void FocusInput()
        {
            _box.Focus();
            _box.SelectAll();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (!string.IsNullOrEmpty(_cue))
            {
                SendMessage(_box.Handle, EM_SETCUEBANNER, (IntPtr)1, _cue);
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (_box == null) return;
            int boxHeight = _box.Font.Height + 6;
            int y = (Height - boxHeight) / 2;
            if (y < 2) y = 2;
            _box.SetBounds(14, y, Math.Max(20, Width - 28), boxHeight);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
            Color border = _error ? Theme.Danger : (_focused ? Theme.Teal : Theme.BorderStrong);
            using (GraphicsPath path = Theme.RoundedPath(rect, 9))
            {
                using (SolidBrush brush = new SolidBrush(Color.White))
                {
                    e.Graphics.FillPath(brush, path);
                }
                using (Pen pen = new Pen(border, _focused || _error ? 1.6f : 1f))
                {
                    e.Graphics.DrawPath(pen, path);
                }
            }
            base.OnPaint(e);
        }
    }

    /// <summary>轻量圆角标签按钮，用于快速填入金额。</summary>
    internal class ChipButton : Button
    {
        private bool _hover;

        public ChipButton(string text)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint |
                     ControlStyles.ResizeRedraw, true);
            Text = text;
            Font = Theme.F(8.5f);
            Height = 26;
            Width = TextRenderer.MeasureText(text, Font).Width + 20;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
            Cursor = Cursors.Hand;
            TabStop = false;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (Width <= 0 || Height <= 0) return;
            using (GraphicsPath path = Theme.RoundedPath(new RectangleF(0, 0, Width, Height), Height / 2f))
            {
                Region old = Region;
                Region = new Region(path);
                if (old != null) old.Dispose();
            }
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            pevent.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            pevent.Graphics.Clear(Parent != null ? Parent.BackColor : Color.White);
            Color fill = _hover ? Color.FromArgb(223, 240, 255) : Color.FromArgb(238, 247, 255);
            using (GraphicsPath path = Theme.RoundedPath(new RectangleF(0, 0, Width, Height), Height / 2f))
            using (SolidBrush brush = new SolidBrush(fill))
            {
                pevent.Graphics.FillPath(brush, path);
            }
            TextRenderer.DrawText(pevent.Graphics, Text, Font,
                new Rectangle(0, 0, Width, Height), Theme.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

    /// <summary>顶部浅薄荷渐变标题栏。</summary>
    internal class HeaderPanel : Panel
    {
        public HeaderPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint |
                     ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Navy;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(Theme.Navy);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = new Rectangle(0, 0, Width, Height);
            using (LinearGradientBrush brush = new LinearGradientBrush(rect, Theme.Navy, Theme.Navy2, 0f))
            {
                g.FillRectangle(brush, rect);
            }

            using (SolidBrush glow = new SolidBrush(Color.FromArgb(105, 255, 255, 255)))
            {
                g.FillEllipse(glow, Width - 300, -130, 420, 420);
                g.FillEllipse(glow, Width - 90, 10, 150, 150);
            }
            using (SolidBrush sky = new SolidBrush(Color.FromArgb(26, 74, 157, 224)))
            {
                g.FillEllipse(sky, Width - 235, 8, 190, 190);
            }

            using (SolidBrush line = new SolidBrush(Color.FromArgb(90, 74, 157, 224)))
            {
                g.FillRectangle(line, 0, Height - 3, Width, 3);
            }

            base.OnPaint(e);
        }
    }

    /// <summary>标题栏左侧的 ¥ 徽标。</summary>
    internal class LogoBadge : Control
    {
        public LogoBadge()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            Size = new Size(46, 46);
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);

            using (GraphicsPath shadow = Theme.RoundedPath(new RectangleF(2, 3, Width - 3, Height - 3), 11))
            using (SolidBrush shadowBrush = new SolidBrush(Color.FromArgb(30, 45, 127, 191)))
            {
                e.Graphics.FillPath(shadowBrush, shadow);
            }

            using (GraphicsPath path = Theme.RoundedPath(rect, 11))
            {
                using (LinearGradientBrush fill = new LinearGradientBrush(rect, Theme.Teal, Theme.TealLight, 45f))
                {
                    e.Graphics.FillPath(fill, path);
                }
                using (Pen pen = new Pen(Color.FromArgb(120, 255, 255, 255), 1f))
                {
                    e.Graphics.DrawPath(pen, path);
                }
            }

            using (Font font = Theme.Number(19f, FontStyle.Bold))
            {
                TextRenderer.DrawText(e.Graphics, "¥", font,
                    new Rectangle(0, -2, Width, Height), Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
            using (SolidBrush dot = new SolidBrush(Color.FromArgb(235, 255, 255, 255)))
            {
                e.Graphics.FillEllipse(dot, Width - 14, Height - 15, 6, 6);
            }
        }
    }
}
