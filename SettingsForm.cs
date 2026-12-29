using System;
using System.Drawing;
using System.Windows.Forms;

namespace RefereeApp
{
    /// <summary>
    /// Окно «Настройки категории» — как в исходнике (SettingsForm):
    /// имена бойцов, регламент (раунды/время), дисквалификация.
    /// При нажатии «Начать поединок» данные передаются в RefereeForm.
    /// </summary>
    public class SettingsForm : Form
    {
        private readonly TextBox _redName = new();
        private readonly TextBox _blueName = new();
        private readonly NumericUpDown _roundsNum = new();
        private readonly NumericUpDown _roundTimeNum = new();
        private readonly NumericUpDown _breakTimeNum = new();
        private readonly CheckBox _chkDisqualify = new();
        private readonly ScButton _btnStart = new();
        private readonly ScButton _btnCancel = new();
        private readonly Label _lblRed = new();
        private readonly Label _lblBlue = new();
        private readonly Label _lblRounds = new();
        private readonly Label _lblRoundTime = new();
        private readonly Label _lblBreakTime = new();
        private readonly Label _lblDisqualify = new();

        private readonly Action<string, string, int, int, int, bool> _onStart;

        public SettingsForm(string redName, string blueName, int roundTimeSec, int breakTimeSec, int rounds)
            : this(redName, blueName, roundTimeSec, breakTimeSec, rounds, null)
        {
        }

        public SettingsForm(string redName, string blueName, int roundTimeSec, int breakTimeSec, int rounds,
                            Action<string, string, int, int, int, bool> onStart)
        {
            _onStart = onStart;
            InitUI(redName, blueName, roundTimeSec, breakTimeSec, rounds);
        }

        private void InitUI(string redName, string blueName, int roundTimeSec, int breakTimeSec, int rounds)
        {
            Text = "НАСТРОЙКИ КАТЕГОРИИ";
            ClientSize = new Size(520, 420);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.FromArgb(240, 240, 240);
            ForeColor = Color.FromArgb(30, 30, 30);
            Font = new Font("Segoe UI", 11);
            DoubleBuffered = true;
            MinimizeBox = false;
            MaximizeBox = false;

            _lblRed.Text = "КРАСНЫЙ";
            _lblRed.Font = new Font("Segoe UI", 12, FontStyle.Bold);
            _lblRed.ForeColor = Color.Red;
            _lblRed.AutoSize = true;

            _redName.Text = redName;
            _redName.Font = new Font("Segoe UI", 11);
            _redName.Dock = DockStyle.Fill;
            _redName.Margin = new Padding(0, 0, 0, 6);

            _lblBlue.Text = "СИНИЙ";
            _lblBlue.Font = new Font("Segoe UI", 12, FontStyle.Bold);
            _lblBlue.ForeColor = Color.Blue;
            _lblBlue.AutoSize = true;

            _blueName.Text = blueName;
            _blueName.Font = new Font("Segoe UI", 11);
            _blueName.Dock = DockStyle.Fill;
            _blueName.Margin = new Padding(0, 0, 0, 6);

            _lblRounds.Text = "Количество раундов";
            _lblRounds.AutoSize = true;
            _roundsNum.Minimum = 1;
            _roundsNum.Maximum = 5;
            _roundsNum.Value = Math.Max(1, Math.Min(5, rounds));
            _roundsNum.Dock = DockStyle.Fill;
            _roundsNum.Width = 60;

            _lblRoundTime.Text = "Время раунда (сек)";
            _lblRoundTime.AutoSize = true;
            _roundTimeNum.Minimum = 10;
            _roundTimeNum.Maximum = 600;
            _roundTimeNum.Value = Math.Max(10, Math.Min(600, roundTimeSec));
            _roundTimeNum.Dock = DockStyle.Fill;
            _roundTimeNum.Width = 60;

            _lblBreakTime.Text = "Перерыв (сек)";
            _lblBreakTime.AutoSize = true;
            _breakTimeNum.Minimum = 0;
            _breakTimeNum.Maximum = 300;
            _breakTimeNum.Value = Math.Max(0, Math.Min(300, breakTimeSec));
            _breakTimeNum.Dock = DockStyle.Fill;
            _breakTimeNum.Width = 60;

            _chkDisqualify.Text = "Включить дисквалификацию по пенальти";
            _chkDisqualify.AutoSize = true;
            _chkDisqualify.Checked = false;

            _btnStart.Text = "▶ Начать поединок";
            _btnStart.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            _btnStart.Dock = DockStyle.Fill;
            _btnStart.BackColor = Color.White;
            _btnStart.ForeColor = Color.Black;
            _btnStart.Click += (s, e) => OnStart();

            _btnCancel.Text = "Отмена";
            _btnCancel.Font = new Font("Segoe UI", 11);
            _btnCancel.Dock = DockStyle.Fill;
            _btnCancel.BackColor = Color.FromArgb(80, 80, 80);
            _btnCancel.ForeColor = Color.White;
            _btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            // Сетка: [подпись | поле] × 6 строк
            var grid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 7,
                Padding = new Padding(12)
            };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55f));
            for (int i = 0; i < 7; i++)
                grid.RowStyles.Add(new RowStyle(SizeType.Percent, 14.2f));

            grid.Controls.Add(_lblRed, 0, 0);
            grid.Controls.Add(_redName, 1, 0);
            grid.Controls.Add(_lblBlue, 0, 1);
            grid.Controls.Add(_blueName, 1, 1);
            grid.Controls.Add(_lblRounds, 0, 2);
            grid.Controls.Add(_roundsNum, 1, 2);
            grid.Controls.Add(_lblRoundTime, 0, 3);
            grid.Controls.Add(_roundTimeNum, 1, 3);
            grid.Controls.Add(_lblBreakTime, 0, 4);
            grid.Controls.Add(_breakTimeNum, 1, 4);
            grid.Controls.Add(_chkDisqualify, 0, 5);
            grid.SetColumnSpan(_chkDisqualify, 2);

            var btnPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(0, 4, 0, 0)
            };
            var btnTlp = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1
            };
            btnTlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60f));
            btnTlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40f));
            btnTlp.Controls.Add(_btnStart, 0, 0);
            btnTlp.Controls.Add(_btnCancel, 1, 0);
            btnPanel.Controls.Add(btnTlp);

            var mainPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(0)
            };
            mainPanel.Controls.Add(grid);
            mainPanel.Controls.Add(btnPanel);
            grid.Height = (int)(mainPanel.Height * 0.85f);
            btnPanel.Height = (int)(mainPanel.Height * 0.15f);
            grid.Location = new Point(0, 0);
            btnPanel.Location = new Point(0, grid.Height);

            Controls.Add(mainPanel);
        }

        private void OnStart()
        {
            _onStart?.Invoke(
                _redName.Text,
                _blueName.Text,
                (int)_roundTimeNum.Value,
                (int)_breakTimeNum.Value,
                (int)_roundsNum.Value,
                _chkDisqualify.Checked);
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
