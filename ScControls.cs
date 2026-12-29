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
}
