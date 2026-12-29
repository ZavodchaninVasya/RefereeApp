using System;
using System.Drawing;
using System.Windows.Forms;

namespace RefereeApp
{
    /// <summary>
    /// Диалог ручного ввода значения: NumericUpDown + OK/Cancel.
    /// Используется для каждого судьи и каждого счётчика.
    /// </summary>
    public class ManualScoreDialog : Form
    {
        private readonly Label _lblTitle = new();
        private readonly NumericUpDown _num = new();
        private readonly Button _btnOk = new();
        private readonly Button _btnCancel = new();
        private int _currentValue;

        public event EventHandler<int>? OkClicked;

        public ManualScoreDialog(string title, int initialValue, int min, int max)
        {
            _currentValue = initialValue;
            InitUI(title, initialValue, min, max);
        }

        private void InitUI(string title, int initialValue, int min, int max)
        {
            Text = "Ввод значения";
            ClientSize = new Size(320, 140);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.FromArgb(30, 30, 30);
            ForeColor = Color.White;
            Font = new Font("Segoe UI", 10);
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;

            _lblTitle.Text = title;
            _lblTitle.Font = new Font("Segoe UI", 12, FontStyle.Bold);
            _lblTitle.ForeColor = Color.White;
            _lblTitle.Dock = DockStyle.Top;
            _lblTitle.Height = 36;

            _num.Minimum = min;
            _num.Maximum = max;
            _num.Value = Math.Max(min, Math.Min(max, initialValue));
            _num.Dock = DockStyle.Fill;
            _num.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            _num.BackColor = Color.FromArgb(50, 50, 50);
            _num.ForeColor = Color.White;
            _num.TextAlign = HorizontalAlignment.Center;
            _num.Margin = new Padding(0, 8, 0, 0);

            _btnOk.Text = "OK";
            _btnOk.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            _btnOk.Dock = DockStyle.Fill;
            _btnOk.BackColor = Color.FromArgb(0, 150, 0);
            _btnOk.ForeColor = Color.White;
            _btnOk.Click += (s, e) =>
            {
                DialogResult = DialogResult.OK;
                OkClicked?.Invoke(this, (int)_num.Value);
                Close();
            };

            _btnCancel.Text = "Отмена";
            _btnCancel.Font = new Font("Segoe UI", 10);
            _btnCancel.Dock = DockStyle.Fill;
            _btnCancel.BackColor = Color.FromArgb(80, 80, 80);
            _btnCancel.ForeColor = Color.White;
            _btnCancel.Click += (s, e) =>
            {
                DialogResult = DialogResult.Cancel;
                Close();
            };

            var numPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(16)
            };
            numPanel.BackColor = Color.FromArgb(30, 30, 30);
            numPanel.Controls.Add(_num);

            var btnPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Bottom,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(12),
                BackColor = Color.FromArgb(30, 30, 30)
            };
            btnPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            btnPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            btnPanel.Controls.Add(_btnOk, 0, 0);
            btnPanel.Controls.Add(_btnCancel, 1, 0);

            Controls.Add(numPanel);
            Controls.Add(btnPanel);
            Controls.Add(_lblTitle);
        }

        public void SetValue(int value)
        {
            _num.Value = Math.Max(_num.Minimum, Math.Min(_num.Maximum, value));
        }
    }
}
