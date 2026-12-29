using System;
using System.Drawing;
using System.Windows.Forms;

namespace RefereeApp
{
    /// <summary>
    /// Label с авто-масштабированием шрифта при изменении размера — как ScLabel в исходнике.
    /// При resize пересчитывает размер шрифта пропорционально отношению (текущая шир. / базовая шир.).
    /// </summary>
    public class ScLabel : Label
    {
        private Size _sourceSize;
        private float _baseFontSize;

        public ScLabel()
        {
            AutoSize = false;
            _sourceSize = Size;
            _baseFontSize = Font?.Size ?? 0f;
        }

        public override Font Font
        {
            get => base.Font;
            set
            {
                if (value == null) return;
                base.Font = value;
                if (_sourceSize.Width <= 0 || _sourceSize.Height <= 0)
                    _sourceSize = base.Size;
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (base.DesignMode) return;
            try
            {
                if (_sourceSize.Width <= 0 || _sourceSize.Height <= 0) return;
                float ratioW = (float)base.Width / _sourceSize.Width;
                float ratioH = (float)base.Height / _sourceSize.Height;
                float ratio = Math.Min(ratioW, ratioH);
                if (ratio > 0.05f && ratio < 10f && _baseFontSize > 0)
                {
                    float newSize = _baseFontSize * ratio;
                    if (Math.Abs(newSize - base.Font.Size) > 0.5f)
                    {
                        var f = base.Font;
                        base.Font = new Font(f.FontFamily, Math.Max(6f, newSize), f.Style);
                    }
                }
            }
            catch { }
        }
    }

    /// <summary>Кнопка с авто-масштабированием шрифта при изменении размера — как ScButton в исходнике.</summary>
    public class ScButton : Button
    {
        private Size _sourceSize;
        private float _baseFontSize;

        public ScButton()
        {
            _sourceSize = Size;
            _baseFontSize = Font?.Size ?? 0f;
        }

        public override Font Font
        {
            get => base.Font;
            set
            {
                if (value == null) return;
                base.Font = value;
                if (_sourceSize.Width <= 0 || _sourceSize.Height <= 0)
                    _sourceSize = base.Size;
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (base.DesignMode) return;
            try
            {
                if (_sourceSize.Width <= 0 || _sourceSize.Height <= 0) return;
                float ratioW = (float)base.Width / _sourceSize.Width;
                float ratioH = (float)base.Height / _sourceSize.Height;
                float ratio = Math.Min(ratioW, ratioH);
                if (ratio > 0.05f && ratio < 10f && _baseFontSize > 0)
                {
                    float newSize = _baseFontSize * ratio;
                    if (Math.Abs(newSize - base.Font.Size) > 0.5f)
                    {
                        var f = base.Font;
                        base.Font = new Font(f.FontFamily, Math.Max(6f, newSize), f.Style);
                    }
                }
            }
            catch { }
        }
    }

    /// <summary>
    /// Panel, который рисует красный или синий шлем (каска) для бойца.
    /// </summary>
    public class HelmetPanel : Panel
    {
        public bool IsRed;

        public HelmetPanel()
        {
            DoubleBuffered = true;
            BackColor = Color.Black;
        }

        public void SetRed(bool red)
        {
            IsRed = red;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            int w = Width, h = Height;
            int cx = w / 2, cy = h / 2;
            int r = Math.Min(w, h) / 2 - 4;
            if (r <= 0) return;

            var main = IsRed ? Color.FromArgb(200, 0, 0) : Color.FromArgb(0, 0, 200);
            var dark = IsRed ? Color.FromArgb(120, 0, 0) : Color.FromArgb(0, 0, 120);

            // Шлем (овал)
            using var br = new System.Drawing.Drawing2D.LinearGradientBrush(
                new Point(cx - r, cy - r), new Point(cx + r, cy + r), main, dark);
            g.FillEllipse(br, cx - r, cy - r, r * 2, r * 2);

            // Дуга/полоса
            using var pen = new Pen(Color.Black, 2f);
            g.DrawEllipse(pen, cx - r, cy - r, r * 2, r * 2);
        }
    }
}
