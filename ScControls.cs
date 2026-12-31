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
    /// Panel, который рисует каску (шлем) для бойца: купол + полоса + лицевое отверстие.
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
            if (w < 8 || h < 8) return;

            // Каска занимает центр, слегка вытянута по вертикали
            int m = 3;
            int bw = w - 2 * m;              // ширина купола
            int bh = h - 2 * m;              // высота
            var rect = new Rectangle(m, m, bw, bh);

            Color main, light, dark, hole;
            if (IsRed)
            {
                main = Color.FromArgb(190, 0, 0);
                light = Color.FromArgb(240, 90, 90);
                dark = Color.FromArgb(90, 0, 0);
                hole = Color.FromArgb(20, 0, 0);
            }
            else
            {
                main = Color.FromArgb(0, 0, 190);
                light = Color.FromArgb(90, 90, 240);
                dark = Color.FromArgb(0, 0, 90);
                hole = Color.FromArgb(0, 0, 20);
            }

            // Купол (верхние ~60%)
            int domeH = (int)(bh * 0.62);
            var dome = new Rectangle(rect.X, rect.Y, rect.Width, domeH + 6);
            using var domeBrush = new System.Drawing.Drawing2D.LinearGradientBrush(
                new System.Drawing.RectangleF(dome.X, dome.Y, dome.Width, dome.Height), light, main,
                System.Drawing.Drawing2D.LinearGradientMode.Horizontal);
            g.FillEllipse(domeBrush, dome);

            // Полоса-поперечина (бровь)
            int bandY = rect.Y + domeH;
            using (var bandPen = new Pen(dark, 2f))
            g.DrawLine(bandPen, rect.X + 2, bandY, rect.Right - 2, bandY);

            // Лицевое отверстие (нижняя часть)
            int faceW = (int)(bw * 0.55);
            int faceX = rect.X + (bw - faceW) / 2;
            int faceY = bandY + 3;
            int faceH = Math.Max(4, rect.Bottom - faceY - 2);
            using (var faceBrush = new System.Drawing.Drawing2D.LinearGradientBrush(
                new System.Drawing.RectangleF(faceX, faceY, faceW, faceH), Color.Transparent, hole,
                System.Drawing.Drawing2D.LinearGradientMode.Vertical))
            g.FillEllipse(faceBrush, faceX, faceY, faceW, faceH);
        }
    }
}
