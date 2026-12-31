using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO.Ports;
using System.Linq;
using System.Windows.Forms;
using OfficeOpenXml;

namespace RefereeApp
{
    public class RefereeForm : Form
    {
        private enum AppState { IDLE, FIGHT, BREAK, PAUSE, MED_PAUSE, FINISHED }
        private AppState _state = AppState.IDLE;

        private ScLabel _redName = new();
        private ScLabel _blueName = new();
        private ScLabel _dojangLabel = new();
        private ScLabel _categoryLabel = new();

        // Шлемы между именами
        private HelmetPanel _redHelmet = new();
        private HelmetPanel _blueHelmet = new();

        // Счетчики (замечания / предупреждения) — красная/синяя стороны
        private ScLabel[] _redCounters = new ScLabel[2];  // 0=замечания, 1=предупреждения
        private ScLabel[] _blueCounters = new ScLabel[2];

        // Зачетные удары (отдельный счётчик, как lZachetR/lZachetB в оригинале)
        private ScLabel _redZachet = new();
        private ScLabel _blueZachet = new();

        // Судьи 1-4: 1/2 слева, 3/4 справа — как в оригинале
        private ScLabel[] _judgeRed = new ScLabel[4];
        private ScLabel[] _judgeBlue = new ScLabel[4];
        private ScLabel[] _judgeCaption = new ScLabel[4];

        private ScLabel _trophyRed = new();
        private ScLabel _trophyBlue = new();

        // Большой общий счёт (красный | синий) — обычные Label без автомасштаба, чтобы цифра была крупной
        private Label _redBig = new();
        private Label _blueBig = new();

        private ScLabel _timerLabel = new();
        private ScLabel _roundLabel = new();
        private ScLabel _roundCaptionLabel = new();
        private ScLabel _clockLabel = new();
        private ScLabel _pultStatusLabel = new();
        private ScLabel _activeJudgesLabel = new();
        private MenuStrip _menu = new();

        // Кнопки центральной/боковой колонки
        private ScButton _btnMedRed = new();
        private ScButton _btnMedBlue = new();
        private ScButton _btnStopMed = new();
        private ScButton _btnMain = new();
        private ScButton _btnRescan = new();
        private ScButton _btnAbort = new();
        private ScButton _btnGong = new();
        private ScButton? _btnSettings;
        // Кнопки центральной/боковой колонки
        private ScButton _btnZachetR = new();
        private ScButton _btnZachetB = new();
        private ScButton _btnWarnR = new();
        private ScButton _btnWarnB = new();
        private ScButton _btnPenR = new();
        private ScButton _btnPenB = new();
        private ScLabel _capZachet = new();
        private ScLabel _capWarn = new();
        private ScLabel _capPen = new();
        private ScLabel _capDq = new();
        private ManualScoreDialog[,] _manualJudge = new ManualScoreDialog[4, 2];
        private ManualScoreDialog[,] _manualCounter = new ManualScoreDialog[2, 2];

        // Счётчики: 0=замечания, 1=предупреждения
        private int[] _redCnt = new int[2], _blueCnt = new int[2];
        private int _redZachetVal = 0, _blueZachetVal = 0;

        private CheckBox _chkRedDq = new CheckBox();
        private CheckBox _chkBlueDq = new CheckBox();

        private RoboRefereeController? _controller;
        private ScLabel _serialStatus = new();

        // Статус 8 пультов (по 2 на каждого из 4 судей): index = id пульта 0..7.
        private bool[] _pultOk = new bool[8];

        private System.Windows.Forms.Timer _timer = new();
        private System.Windows.Forms.Timer _clockTimer = new();
        private System.Windows.Forms.Timer _controllerPollTimer = new();
        private System.Windows.Forms.Timer _controllerDrainTimer = new();

        private int _roundNum = 1;
        private int _roundTimeSec = 60;
        private int _breakTimeSec = 45;
        private int _timeLeft = 60;
        private int _savedTimeBeforeMed = 60;
        private bool _roundFinished = false;
        private int _redVotes = 0, _blueVotes = 0;
        private bool _redDq = false, _blueDq = false;
        private int[,] _judgeScores = new int[4, 2]; // 4 судьи, 2 стороны

        private List<Dictionary<string, string>> _participants = new();
        private ScoreHistoryLogger _historyLogger;

        public RefereeForm()
        {
            _historyLogger = new ScoreHistoryLogger();
            InitUI();
            InitTimers();
            RefreshAll();
            UpdateSerialStatus();
        }

        private void InitUI()
        {
            Text = "Рефери ITF_Sparring (версия 2.10.13)";
            ClientSize = new Size(960, 640);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.Black;
            ForeColor = Color.White;
            Font = new Font("Segoe UI", 12);
            DoubleBuffered = true;

            _redName.Text = "Аббазов Амир";
            _blueName.Text = "Абидуллина Амина";
            _dojangLabel.Text = "Долич № 1";

            // ── Меню (Файл, Окно, Вид, Настройка, Справка) ──
            _menu = new MenuStrip { BackColor = Color.FromArgb(45, 45, 48), ForeColor = Color.White };
            var mFile = new ToolStripMenuItem("Файл");
            var mExit = new ToolStripMenuItem("Выйти");
            mExit.Click += (s, e) => Close();
            mFile.DropDownItems.Add(mExit);
            var mWindow = new ToolStripMenuItem("Окно");
            var mWinCat = new ToolStripMenuItem("Настройки категории");
            mWinCat.Click += (s, e) => OpenSettings();
            mWindow.DropDownItems.Add(mWinCat);
            var mView = new ToolStripMenuItem("Вид");
            var mFull = new ToolStripMenuItem("Полноэкранный режим");
            mFull.Click += (s, e) => { WindowState = WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized; };
            mView.DropDownItems.Add(mFull);
            var mSettings = new ToolStripMenuItem("Настройка");
            var mSet = new ToolStripMenuItem("Настройки поединка…");
            mSet.Click += (s, e) => OpenSettings();
            mSettings.DropDownItems.Add(mSet);
            var mHelp = new ToolStripMenuItem("Справка");
            var mAbout = new ToolStripMenuItem("О программе");
            mAbout.Click += (s, e) => MessageBox.Show("Рефери ITF_Sparring (версия 2.10.13)", "Справка");
            mHelp.DropDownItems.Add(mAbout);
            _menu.Items.AddRange(new ToolStripItem[] { mFile, mWindow, mView, mSettings, mHelp });
            Controls.Add(_menu);

            // ── Имена бойцов (плашки) ──
            _redName.Font = new Font("Segoe UI", 13, FontStyle.Bold);
            _redName.BackColor = Color.Red;
            _redName.ForeColor = Color.White;
            _redName.TextAlign = ContentAlignment.MiddleCenter;
            _redName.Dock = DockStyle.Fill;

            _blueName.Font = new Font("Segoe UI", 13, FontStyle.Bold);
            _blueName.BackColor = Color.Blue;
            _blueName.ForeColor = Color.White;
            _blueName.TextAlign = ContentAlignment.MiddleCenter;
            _blueName.Dock = DockStyle.Fill;

            // ── Шлемы ──
            _redHelmet.Dock = DockStyle.Fill;
            _redHelmet.SetRed(true);
            _blueHelmet.Dock = DockStyle.Fill;
            _blueHelmet.SetRed(false);

            // ── Трофеи ──
            _trophyRed.Font = new Font("Segoe UI", 18);
            _trophyRed.Text = "🏆";
            _trophyRed.Visible = false;
            _trophyRed.Dock = DockStyle.Fill;
            _trophyRed.TextAlign = ContentAlignment.MiddleCenter;
            _trophyBlue.Font = new Font("Segoe UI", 18);
            _trophyBlue.Text = "🏆";
            _trophyBlue.Visible = false;
            _trophyBlue.Dock = DockStyle.Fill;
            _trophyBlue.TextAlign = ContentAlignment.MiddleCenter;

            // ── Крупные табло счёта (обычные Label, фиксированный крупный шрифт) ──
            _redBig.Font = new Font("Segoe UI", 56, FontStyle.Bold);
            _redBig.BackColor = Color.FromArgb(192, 0, 0);
            _redBig.ForeColor = Color.White;
            _redBig.TextAlign = ContentAlignment.MiddleCenter;
            _redBig.Dock = DockStyle.Fill;
            _redBig.AutoSize = false;
            _redBig.Text = "0";

            _blueBig.Font = new Font("Segoe UI", 56, FontStyle.Bold);
            _blueBig.BackColor = Color.FromArgb(0, 0, 192);
            _blueBig.ForeColor = Color.White;
            _blueBig.TextAlign = ContentAlignment.MiddleCenter;
            _blueBig.Dock = DockStyle.Fill;
            _blueBig.AutoSize = false;
            _blueBig.Text = "0";

            // ── Кнопки ──
            _btnMain.Text = "▶ Пуск";
            _btnMain.Font = new Font("Segoe UI", 16, FontStyle.Bold);
            _btnMain.Dock = DockStyle.Fill;
            _btnMain.BackColor = Color.White;
            _btnMain.ForeColor = Color.Blue;
            _btnMain.Click += (s, e) => OnMainButton();

            _btnGong.Text = "🔔 Гонг";
            _btnGong.Font = new Font("Segoe UI", 12);
            _btnGong.Dock = DockStyle.Fill;
            _btnGong.BackColor = Color.White;
            _btnGong.ForeColor = Color.Black;
            _btnGong.TextAlign = ContentAlignment.MiddleCenter;
            _btnGong.Click += (s, e) => Gong();

            _btnAbort.Text = "✖ Прервать";
            _btnAbort.Font = new Font("Segoe UI", 13, FontStyle.Bold);
            _btnAbort.Dock = DockStyle.Fill;
            _btnAbort.BackColor = Color.White;
            _btnAbort.ForeColor = Color.Red;
            _btnAbort.TextAlign = ContentAlignment.MiddleCenter;
            _btnAbort.Click += (s, e) => AbortMatch();

            _btnMedRed.Text = "Мед. пауза";
            _btnMedRed.Font = new Font("Segoe UI", 10);
            _btnMedRed.Dock = DockStyle.Fill;
            _btnMedRed.BackColor = Color.White;
            _btnMedRed.ForeColor = Color.Red;
            _btnMedRed.TextAlign = ContentAlignment.MiddleCenter;
            _btnMedRed.Click += (s, e) => StartMedPause("red");

            _btnMedBlue.Text = "Мед. пауза";
            _btnMedBlue.Font = new Font("Segoe UI", 10);
            _btnMedBlue.Dock = DockStyle.Fill;
            _btnMedBlue.BackColor = Color.White;
            _btnMedBlue.ForeColor = Color.Blue;
            _btnMedBlue.TextAlign = ContentAlignment.MiddleCenter;
            _btnMedBlue.Click += (s, e) => StartMedPause("blue");

            _btnStopMed.Text = "⏹ Стоп мед.";
            _btnStopMed.Font = new Font("Segoe UI", 10);
            _btnStopMed.Dock = DockStyle.Fill;
            _btnStopMed.BackColor = Color.White;
            _btnStopMed.ForeColor = Color.Black;
            _btnStopMed.Visible = false;
            _btnStopMed.Click += (s, e) => StopMedPause();

            _btnRescan.Text = "🔄";
            _btnRescan.Font = new Font("Segoe UI", 12);
            _btnRescan.Dock = DockStyle.Fill;
            _btnRescan.BackColor = Color.FromArgb(50, 50, 50);
            _btnRescan.ForeColor = Color.White;
            _btnRescan.Width = 28;
            _btnRescan.Height = 24;
            _btnRescan.Click += (s, e) => ConnectController();

            _btnSettings = new ScButton
            {
                Text = "⚙",
                Font = new Font("Segoe UI", 12),
                Dock = DockStyle.None,
                BackColor = Color.FromArgb(50, 50, 50),
                ForeColor = Color.White,
                TextAlign = ContentAlignment.MiddleCenter,
                Width = 28,
                Height = 24
            };
            _btnSettings.Click += (s, e) => OpenSettings();

            // Кнопки центральной колонки
            _btnZachetR.Text = "+";
            _btnZachetR.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            _btnZachetR.Dock = DockStyle.Fill;
            _btnZachetR.BackColor = Color.White;
            _btnZachetR.ForeColor = Color.Red;
            _btnZachetR.TextAlign = ContentAlignment.MiddleCenter;
            _btnZachetR.Click += (s, e) => { _redZachetVal++; RefreshAll(); };

            _btnZachetB.Text = "+";
            _btnZachetB.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            _btnZachetB.Dock = DockStyle.Fill;
            _btnZachetB.BackColor = Color.White;
            _btnZachetB.ForeColor = Color.Blue;
            _btnZachetB.TextAlign = ContentAlignment.MiddleCenter;
            _btnZachetB.Click += (s, e) => { _blueZachetVal++; RefreshAll(); };

            _btnWarnR.Text = "!";
            _btnWarnR.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            _btnWarnR.Dock = DockStyle.Fill;
            _btnWarnR.BackColor = Color.White;
            _btnWarnR.ForeColor = Color.Red;
            _btnWarnR.TextAlign = ContentAlignment.MiddleCenter;
            _btnWarnR.Click += (s, e) => { _redCnt[0]++; if (_redCnt[0] < 0) _redCnt[0] = 0; RefreshAll(); };

            _btnWarnB.Text = "!";
            _btnWarnB.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            _btnWarnB.Dock = DockStyle.Fill;
            _btnWarnB.BackColor = Color.White;
            _btnWarnB.ForeColor = Color.Blue;
            _btnWarnB.TextAlign = ContentAlignment.MiddleCenter;
            _btnWarnB.Click += (s, e) => { _blueCnt[0]++; if (_blueCnt[0] < 0) _blueCnt[0] = 0; RefreshAll(); };

            _btnPenR.Text = "−!";
            _btnPenR.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            _btnPenR.Dock = DockStyle.Fill;
            _btnPenR.BackColor = Color.White;
            _btnPenR.ForeColor = Color.Red;
            _btnPenR.TextAlign = ContentAlignment.MiddleCenter;
            _btnPenR.Click += (s, e) => { _redCnt[1]++; if (_redCnt[1] < 0) _redCnt[1] = 0; RefreshAll(); };

            _btnPenB.Text = "−!";
            _btnPenB.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            _btnPenB.Dock = DockStyle.Fill;
            _btnPenB.BackColor = Color.White;
            _btnPenB.ForeColor = Color.Blue;
            _btnPenB.TextAlign = ContentAlignment.MiddleCenter;
            _btnPenB.Click += (s, e) => { _blueCnt[1]++; if (_blueCnt[1] < 0) _blueCnt[1] = 0; RefreshAll(); };

            _capZachet = MakeActionCaption("Зачетный удар");
            _capWarn = MakeActionCaption("Замечания");
            _capPen = MakeActionCaption("Предупреждения");
            _capDq = MakeActionCaption("Дисквалификация");

            _chkRedDq.Text = "Дисквал.";
            _chkRedDq.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            _chkRedDq.Dock = DockStyle.Fill;
            _chkRedDq.TextAlign = ContentAlignment.MiddleCenter;
            _chkRedDq.BackColor = Color.White;
            _chkRedDq.ForeColor = Color.Red;
            _chkRedDq.Margin = new Padding(2);
            _chkRedDq.CheckedChanged += (s, e) => { _redDq = _chkRedDq.Checked; };

            _chkBlueDq.Text = "Дисквал.";
            _chkBlueDq.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            _chkBlueDq.Dock = DockStyle.Fill;
            _chkBlueDq.TextAlign = ContentAlignment.MiddleCenter;
            _chkBlueDq.BackColor = Color.White;
            _chkBlueDq.ForeColor = Color.Blue;
            _chkBlueDq.Margin = new Padding(2);
            _chkBlueDq.CheckedChanged += (s, e) => { _blueDq = _chkBlueDq.Checked; };

            // ── Статусная строка ──
            _serialStatus.Font = new Font("Segoe UI", 9);
            _serialStatus.ForeColor = Color.FromArgb(0, 192, 0);
            _serialStatus.Text = "Контроллер: не подключён";
            _serialStatus.Dock = DockStyle.Fill;
            _serialStatus.TextAlign = ContentAlignment.MiddleLeft;

            _pultStatusLabel.Font = new Font("Segoe UI", 9);
            _pultStatusLabel.ForeColor = Color.FromArgb(0, 192, 0);
            _pultStatusLabel.Text = "Пульты: не подключены";
            _pultStatusLabel.Dock = DockStyle.Fill;
            _pultStatusLabel.TextAlign = ContentAlignment.MiddleLeft;

            _activeJudgesLabel.Font = new Font("Segoe UI", 9);
            _activeJudgesLabel.ForeColor = Color.FromArgb(0, 192, 0);
            _activeJudgesLabel.Text = "Активные судьи: 1, 2, 3, 4";
            _activeJudgesLabel.Dock = DockStyle.Fill;
            _activeJudgesLabel.TextAlign = ContentAlignment.MiddleLeft;

            _clockLabel.Font = new Font("Segoe UI", 9);
            _clockLabel.ForeColor = Color.FromArgb(0, 192, 0);
            _clockLabel.Dock = DockStyle.Fill;
            _clockLabel.TextAlign = ContentAlignment.MiddleCenter;
            _clockLabel.Text = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

            _dojangLabel.Font = new Font("Segoe UI", 9);
            _dojangLabel.ForeColor = Color.FromArgb(0, 192, 0);
            _dojangLabel.Dock = DockStyle.Fill;
            _dojangLabel.TextAlign = ContentAlignment.MiddleLeft;
            _dojangLabel.Padding = new Padding(4, 0, 0, 0);

            // ── Судейские ячейки и подписи ──
            _judgeRed[0] = MakeJudgeScore(0, 0, Color.FromArgb(192, 0, 0), 1);
            _judgeBlue[0] = MakeJudgeScore(0, 1, Color.FromArgb(0, 0, 192), 1);
            _judgeRed[1] = MakeJudgeScore(1, 0, Color.FromArgb(192, 0, 0), 2);
            _judgeBlue[1] = MakeJudgeScore(1, 1, Color.FromArgb(0, 0, 192), 2);
            _judgeRed[2] = MakeJudgeScore(2, 0, Color.FromArgb(192, 0, 0), 3);
            _judgeBlue[2] = MakeJudgeScore(2, 1, Color.FromArgb(0, 0, 192), 3);
            _judgeRed[3] = MakeJudgeScore(3, 0, Color.FromArgb(192, 0, 0), 4);
            _judgeBlue[3] = MakeJudgeScore(3, 1, Color.FromArgb(0, 0, 192), 4);

            _judgeCaption[0] = MakeJudgeCaption("Судья 1");
            _judgeCaption[1] = MakeJudgeCaption("Судья 2");
            _judgeCaption[2] = MakeJudgeCaption("Судья 3");
            _judgeCaption[3] = MakeJudgeCaption("Судья 4");

            // Зачетные счётчики
            _redZachet = MakeZachetLabel(0);
            _blueZachet = MakeZachetLabel(1);

            // Счётчики (замечания / предупреждения)
            _redCounters[0] = MakeCounter(0, 0, Color.FromArgb(192, 0, 0));
            _blueCounters[0] = MakeCounter(0, 1, Color.FromArgb(0, 0, 192));
            _redCounters[1] = MakeCounter(1, 0, Color.FromArgb(192, 0, 0));
            _blueCounters[1] = MakeCounter(1, 1, Color.FromArgb(0, 0, 192));

            // ══════════ ТЕЛО (bands) ══════════
            var body = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 4,
                BackColor = Color.Black,
                Padding = new Padding(6, 4, 6, 4)
            };
            body.RowStyles.Add(new RowStyle(SizeType.Percent, 14f));   // имена
            body.RowStyles.Add(new RowStyle(SizeType.Percent, 52f)); // табло + судьи
            body.RowStyles.Add(new RowStyle(SizeType.Percent, 24f)); // действия
            body.RowStyles.Add(new RowStyle(SizeType.Percent, 10f)); // низ

            // ── Band 1: имена + шлемы ──
            var namesPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 6,
                RowCount = 1,
                BackColor = Color.Black
            };
            float[] nameCols = { 5f, 40f, 7f, 7f, 40f, 5f };
            for (int i = 0; i < 6; i++)
                namesPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, nameCols[i]));
            namesPanel.Controls.Add(_trophyRed, 0, 0);
            namesPanel.Controls.Add(_redName, 1, 0);
            namesPanel.Controls.Add(_redHelmet, 2, 0);
            namesPanel.Controls.Add(_blueHelmet, 3, 0);
            namesPanel.Controls.Add(_blueName, 4, 0);
            namesPanel.Controls.Add(_trophyBlue, 5, 0);
            body.Controls.Add(namesPanel, 0, 0);

            // ── Band 2: судьи + большое табло + раунд/время ──
            float[] c7 = { 10.29f, 10.29f, 18.28f, 22.28f, 18.28f, 10.29f, 10.29f };
            var board = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 7,
                RowCount = 1,
                BackColor = Color.Black
            };
            for (int i = 0; i < 7; i++)
                board.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, c7[i]));

            // Левые судьи: Судья 2 (сверху), Судья 1 (снизу)
            var leftJudges = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.Black };
            leftJudges.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
            leftJudges.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
            leftJudges.Controls.Add(MakeJudgeGroup("Судья 2", _judgeCaption[1], _judgeRed[1], _judgeBlue[1]), 0, 0);
            leftJudges.Controls.Add(MakeJudgeGroup("Судья 1", _judgeCaption[0], _judgeRed[0], _judgeBlue[0]), 0, 1);
            board.Controls.Add(leftJudges, 0, 0);
            board.SetColumnSpan(leftJudges, 2);

            // Правые судьи: Судья 3 (сверху), Судья 4 (снизу)
            var rightJudges = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.Black };
            rightJudges.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
            rightJudges.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
            rightJudges.Controls.Add(MakeJudgeGroup("Судья 3", _judgeCaption[2], _judgeRed[2], _judgeBlue[2]), 0, 0);
            rightJudges.Controls.Add(MakeJudgeGroup("Судья 4", _judgeCaption[3], _judgeRed[3], _judgeBlue[3]), 0, 1);
            board.Controls.Add(rightJudges, 5, 0);
            board.SetColumnSpan(rightJudges, 2);

            // Центральные табло
            board.Controls.Add(_redBig, 2, 0);
            board.Controls.Add(_blueBig, 4, 0);

            // Панель раунда/времени в центре
            var roundPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 4,
                BackColor = Color.Black
            };
            for (int i = 0; i < 4; i++)
                roundPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 25f));
            _roundCaptionLabel.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            _roundCaptionLabel.ForeColor = Color.Lime;
            _roundCaptionLabel.Text = "РАУНД";
            _roundCaptionLabel.TextAlign = ContentAlignment.MiddleCenter;
            _roundCaptionLabel.Dock = DockStyle.Fill;
            _roundLabel.Font = new Font("Segoe UI", 20, FontStyle.Bold);
            _roundLabel.ForeColor = Color.Gold;
            _roundLabel.TextAlign = ContentAlignment.MiddleCenter;
            _roundLabel.Text = "1";
            _roundLabel.Dock = DockStyle.Fill;
            var timeCap = new ScLabel { Text = "ВРЕМЯ", Font = new Font("Segoe UI", 10, FontStyle.Bold), ForeColor = Color.Lime, TextAlign = ContentAlignment.MiddleCenter, Dock = DockStyle.Fill };
            _timerLabel.Font = new Font("Segoe UI", 20, FontStyle.Bold);
            _timerLabel.ForeColor = Color.Lime;
            _timerLabel.TextAlign = ContentAlignment.MiddleCenter;
            _timerLabel.Text = FormatTime(_timeLeft);
            _timerLabel.Dock = DockStyle.Fill;
            roundPanel.Controls.Add(_roundCaptionLabel, 0, 0);
            roundPanel.Controls.Add(_roundLabel, 0, 1);
            roundPanel.Controls.Add(timeCap, 0, 2);
            roundPanel.Controls.Add(_timerLabel, 0, 3);
            board.Controls.Add(roundPanel, 3, 0);
            body.Controls.Add(board, 0, 1);

            // ── Band 3: зачётные удары / замечания / предупреждения / дисквал. + мед. пауза ──
            var actions = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 7,
                RowCount = 4,
                BackColor = Color.Black
            };
            for (int i = 0; i < 7; i++)
                actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, c7[i]));
            for (int i = 0; i < 4; i++)
                actions.RowStyles.Add(new RowStyle(SizeType.Percent, 25f));

            // Ряд 0: зачётные удары
            actions.Controls.Add(_redZachet, 0, 0);
            actions.SetColumnSpan(_redZachet, 2);
            actions.Controls.Add(_btnZachetR, 2, 0);
            actions.Controls.Add(_capZachet, 3, 0);
            actions.Controls.Add(_btnZachetB, 4, 0);
            actions.Controls.Add(_blueZachet, 5, 0);
            actions.SetColumnSpan(_blueZachet, 2);
            // Ряд 1: замечания
            actions.Controls.Add(_redCounters[0], 0, 1);
            actions.SetColumnSpan(_redCounters[0], 2);
            actions.Controls.Add(_btnWarnR, 2, 1);
            actions.Controls.Add(_capWarn, 3, 1);
            actions.Controls.Add(_btnWarnB, 4, 1);
            actions.Controls.Add(_blueCounters[0], 5, 1);
            actions.SetColumnSpan(_blueCounters[0], 2);
            // Ряд 2: предупреждения
            actions.Controls.Add(_redCounters[1], 0, 2);
            actions.SetColumnSpan(_redCounters[1], 2);
            actions.Controls.Add(_btnPenR, 2, 2);
            actions.Controls.Add(_capPen, 3, 2);
            actions.Controls.Add(_btnPenB, 4, 2);
            actions.Controls.Add(_blueCounters[1], 5, 2);
            actions.SetColumnSpan(_blueCounters[1], 2);
            // Ряд 3: дисквалификация + мед. пауза
            actions.Controls.Add(_btnMedRed, 0, 3);
            actions.SetColumnSpan(_btnMedRed, 2);
            actions.Controls.Add(_chkRedDq, 2, 3);
            actions.Controls.Add(_capDq, 3, 3);
            actions.Controls.Add(_chkBlueDq, 4, 3);
            actions.Controls.Add(_btnMedBlue, 5, 3);
            actions.SetColumnSpan(_btnMedBlue, 2);
            body.Controls.Add(actions, 0, 2);

            // ── Band 4: Гонг | Пуск | Прервать ──
            var bottom = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 7,
                RowCount = 1,
                BackColor = Color.Black
            };
            for (int i = 0; i < 7; i++)
                bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, c7[i]));
            bottom.Controls.Add(_btnGong, 0, 0);
            bottom.SetColumnSpan(_btnGong, 2);
            bottom.Controls.Add(_btnMain, 2, 0);
            bottom.SetColumnSpan(_btnMain, 3);
            bottom.Controls.Add(_btnAbort, 5, 0);
            bottom.SetColumnSpan(_btnAbort, 2);
            body.Controls.Add(bottom, 0, 3);

            Controls.Add(body);

            // ── Нижняя статусная строка ──
            var statusPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Bottom,
                ColumnCount = 6,
                RowCount = 1,
                Height = 40,
                BackColor = Color.FromArgb(15, 15, 15)
            };
            statusPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16f));  // Донг
            statusPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22f));  // часы
            statusPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 24f));  // контроллер
            statusPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16f));  // пульты
            statusPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 18f));  // активные судьи
            statusPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 64f)); // резкан/настройка
            statusPanel.Controls.Add(_dojangLabel, 0, 0);
            statusPanel.Controls.Add(_clockLabel, 1, 0);
            statusPanel.Controls.Add(_serialStatus, 2, 0);
            statusPanel.Controls.Add(_pultStatusLabel, 3, 0);
            statusPanel.Controls.Add(_activeJudgesLabel, 4, 0);
            var btnBox = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.FromArgb(15, 15, 15) };
            btnBox.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            btnBox.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            btnBox.Controls.Add(_btnRescan, 0, 0);
            btnBox.Controls.Add(_btnSettings, 1, 0);
            statusPanel.Controls.Add(btnBox, 5, 0);
            Controls.Add(statusPanel);

            // Автоскал
            Resize += (s, e) => ScaleAllFonts();
        }

        private ScLabel MakeActionCaption(string text)
        {
            return new ScLabel
            {
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = Color.White,
                Text = text,
                AutoSize = false,
                UseMnemonic = false,
                AutoEllipsis = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Fill
            };
        }

        private TableLayoutPanel MakeJudgeGroup(string caption, ScLabel capLabel, ScLabel red, ScLabel blue)
        {
            var gp = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 2,
                BackColor = Color.Black,
                Margin = new Padding(2)
            };
            gp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            gp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            gp.RowStyles.Add(new RowStyle(SizeType.Percent, 28f));
            gp.RowStyles.Add(new RowStyle(SizeType.Percent, 72f));
            capLabel.Dock = DockStyle.Fill;
            red.Dock = DockStyle.Fill;
            blue.Dock = DockStyle.Fill;
            gp.Controls.Add(capLabel, 0, 0);
            gp.SetColumnSpan(capLabel, 2);
            gp.Controls.Add(red, 0, 1);
            gp.Controls.Add(blue, 1, 1);
            return gp;
        }


        private ScLabel MakeJudgeCaption(string text)
        {
            return new ScLabel
            {
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ForeColor = Color.White,
                Text = text,
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Fill
            };
        }

        private ScLabel MakeZachetLabel(int side)
        {
            var lbl = new ScLabel
            {
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                BackColor = side == 0 ? Color.FromArgb(192, 0, 0) : Color.FromArgb(0, 0, 192),
                ForeColor = Color.White,
                TextAlign = ContentAlignment.MiddleCenter,
                Text = "0",
                Dock = DockStyle.Fill
            };
            lbl.MouseClick += (s, e) =>
            {
                int cur = side == 0 ? _redZachetVal : _blueZachetVal;
                var dlg = new ManualScoreDialog("Зачетные удары", cur, 0, 99);
                dlg.OkClicked += (_, v) => { if (side == 0) _redZachetVal = v; else _blueZachetVal = v; RefreshAll(); };
                dlg.Show(this);
            };
            return lbl;
        }

        private ScLabel MakeCounter(int idx, int side, Color bg)
        {
            var lbl = new ScLabel
            {
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                BackColor = bg,
                ForeColor = Color.White,
                TextAlign = ContentAlignment.MiddleCenter,
                Text = "0",
                Dock = DockStyle.Fill
            };
            lbl.MouseDown += (s, e) =>
            {
                if ((Control.ModifierKeys & Keys.Control) == Keys.Control)
                {
                    int delta = e.Button == MouseButtons.Left ? 1 : -1;
                    StepCounter(idx, side, delta);
                }
            };
            lbl.MouseClick += (s, e) =>
            {
                if ((Control.ModifierKeys & Keys.Control) != Keys.Control)
                {
                    string[] rowNames = { "Замечания", "Предупр." };
                    var dlg = new ManualScoreDialog(rowNames[idx] + " (" + (side == 0 ? "Красный" : "Синий") + ")", side == 0 ? _redCnt[idx] : _blueCnt[idx], 0, 99);
                    dlg.OkClicked += (_, v) => SetCounter(idx, side, v);
                    dlg.Show(this);
                }
            };
            return lbl;
        }


        /// <summary>Масштабирует шрифты всех ScLabel/ScButton пропорционально изменению размера формы.</summary>
        private void ScaleAllFonts()
        {
            var scale = ClientSize.Height / 620f;  // базовая высота
            if (scale < 0.3f || scale > 4f) return;
            ScaleControls(this, scale);
        }

        private static void ScaleControls(Control c, float scale)
        {
            if (c is ScLabel sl && sl.Font != null)
            {
                // ScLabel сам масштабируется в OnResize, не трогаем
            }
            else if (c is ScButton sb && sb.Font != null)
            {
                // ScButton сам масштабируется в OnResize, не трогаем
            }
            else if (c is TextBox tb && tb.Font != null)
            {
                tb.Font = new Font(tb.Font.FontFamily, Math.Max(8f, tb.Font.Size * scale), tb.Font.Style);
            }
            else if (c is CheckBox cb && cb.Font != null)
            {
                cb.Font = new Font(cb.Font.FontFamily, Math.Max(8f, cb.Font.Size * scale), cb.Font.Style);
            }
            foreach (Control child in c.Controls)
                ScaleControls(child, scale);
        }

        private void InitTimers()
        {
            _timer.Interval = 1000;
            _timer.Tick += (s, e) => { Tick(); };

            _clockTimer.Interval = 1000;
            _clockTimer.Tick += (s, e) => { _clockLabel.Text = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"); };

            // Опрос состояния контроллера: один пакет state,0..7 за такт (без busy-wait).
            // 500 мс = 2 Гц — достаточно для статуса пульта, не нагружает COM.
            _controllerPollTimer.Interval = 500;
            _controllerPollTimer.Tick += ControllerPollTimer_Tick;

            // Слив очереди URC (нажатия пульта) в UI-потоке: 50 мс = 20 Гц, пакетно.
            _controllerDrainTimer.Interval = 50;
            _controllerDrainTimer.Tick += ControllerDrainTimer_Tick;

            _clockTimer.Start();
            _controllerPollTimer.Start();
            _controllerDrainTimer.Start();

            ConnectController();
        }

        private void ControllerPollTimer_Tick(object? sender, EventArgs e)
        {
            if (_controller == null || !_controller.IsOpen)
            {
                UpdateSerialStatus();
                return;
            }
            // Один пакет опроса на 8 пультов (в исходнике — 8 последовательных запросов с
            // busy-wait; здесь — 8 команд подряд, ответы прилетают асинхронно в DataReceived).
            for (int i = 0; i < 8; i++)
                _controller.SendCommand("state," + i);
        }

        private void ControllerDrainTimer_Tick(object? sender, EventArgs e)
        {
            if (_controller == null) return;
            var urc = _controller.DrainUrc();
            if (urc.Count == 0) return;

            foreach (var cr in urc)
            {
                // Формат urc: "urc,<pult_id 0..7>,<event>,<adc>"
                if (cr.Args.Length < 3) continue;
                if (!int.TryParse(cr.Args[0], out int pult)) continue;
                if (!int.TryParse(cr.Args[1], out int ev)) continue;
                if (pult < 0 || pult >= 8) continue;

                switch ((RoboRefereeController.PultButtonStates)ev)
                {
                    case RoboRefereeController.PultButtonStates.PULT_CONNECTED:
                        _pultOk[pult] = true;
                        break;
                    case RoboRefereeController.PultButtonStates.PULT_DISCONNECTED:
                        _pultOk[pult] = false;
                        break;
                    case RoboRefereeController.PultButtonStates.PULT_PRESS_1:
                    case RoboRefereeController.PultButtonStates.PULT_PRESS_2:
                    case RoboRefereeController.PultButtonStates.PULT_PRESS_1_2:
                    case RoboRefereeController.PultButtonStates.PULT_PRESS_1_3:
                    case RoboRefereeController.PultButtonStates.PULT_PRESS_2_3:
                    case RoboRefereeController.PultButtonStates.PULT_PRESS_1_2_3:
                        // Очки пульта: 4 судьи, у каждого свой пульт (id 0..7).
                        // Чётные id = очки красного, нечётные = синего (как OnScore в исходнике).
                        int judge = pult / 2;            // 0..3
                        int side = (pult % 2) == 0 ? 0 : 1; // 0=RED, 1=BLUE
                        JudgeHit(judge, side, 1);
                        break;
                }
                UpdateSerialStatus();
            }
        }

        private void ConnectController()
        {
            // Ищем контроллер (быстрый синхронный login на старт-ап — допустимо).
            var found = RoboRefereeController.FindControllers();
            if (found.Count == 0)
            {
                _serialStatus.Text = "Контроллер: не найден";
                _serialStatus.ForeColor = Color.FromArgb(150, 150, 150);
                return;
            }

            var pn = found.Keys.First();
            try
            {
                if (_controller != null)
                {
                    _controller.Close();
                    _controller.Dispose();
                }
                _controller = new RoboRefereeController();
                _controller.PortName = pn;
                _controller.Open();

                _serialStatus.Text = $"Контроллер: {pn} подключён";
                _serialStatus.ForeColor = Color.FromArgb(0, 200, 100);
                Array.Clear(_pultOk, 0, _pultOk.Length);
            }
            catch (Exception ex)
            {
                _serialStatus.Text = "Контроллер: ошибка (" + ex.Message + ")";
                _serialStatus.ForeColor = Color.FromArgb(255, 82, 82);
            }
        }

        private void Tick()
        {
            if (_timeLeft > 0)
            {
                _timeLeft--;
                _timerLabel.Text = FormatTime(_timeLeft);
                return;
            }

            _timer.Stop();

            if (_state == AppState.FIGHT)
            {
                _state = AppState.IDLE;
                _roundFinished = true;
                Gong();
                CheckTieAfterRound();
                RefreshAll();
                UpdateSerialStatus();
            }
            else if (_state == AppState.BREAK)
            {
                _state = AppState.IDLE;
                Gong();
                if (_roundNum < 3 && !_roundFinished)
                {
                    _roundNum++;
                }
                RefreshAll();
                UpdateSerialStatus();
            }
            else if (_state == AppState.MED_PAUSE)
            {
                _state = AppState.FIGHT;
                _timeLeft = _savedTimeBeforeMed;
                _timer.Start();
                RefreshAll();
                UpdateSerialStatus();
            }
        }

        private void TogglePause()
        {
            if (_state == AppState.FIGHT)
            {
                _state = AppState.PAUSE;
                _timer.Stop();
                RefreshAll();
                UpdateSerialStatus();
            }
            else if (_state == AppState.PAUSE)
            {
                _state = AppState.FIGHT;
                _timer.Start();
                RefreshAll();
                UpdateSerialStatus();
            }
        }

        private void StartBreak()
        {
            if (_state != AppState.IDLE) return;
            _state = AppState.BREAK;
            _timeLeft = _breakTimeSec;
            _timer.Start();
            RefreshAll();
            UpdateSerialStatus();
        }

        private void StartMedPause(string side)
        {
            if (_state == AppState.MED_PAUSE || _state == AppState.FINISHED) return;
            if (_state == AppState.FIGHT)
            {
                _savedTimeBeforeMed = _timeLeft;
            }
            else
            {
                _savedTimeBeforeMed = _roundTimeSec;
            }
            _state = AppState.MED_PAUSE;
            _timeLeft = 180;
            _timer.Start();
            RefreshAll();
            UpdateSerialStatus();
        }

        private void StopMedPause()
        {
            if (_state != AppState.MED_PAUSE) return;
            _timer.Stop();
            _state = AppState.FIGHT;
            _timeLeft = _savedTimeBeforeMed;
            _timer.Start();
            RefreshAll();
            UpdateSerialStatus();
        }

        private void OnMainButton()
        {
            if (CanDeclareWinner())
            {
                AnnounceRoundWinner();
                return;
            }

            if (_state != AppState.IDLE && _state != AppState.FINISHED) return;

            if (_state == AppState.FINISHED || _roundFinished)
            {
                if (_roundNum < 3) _roundNum++;
                _roundFinished = false;
                for (int i = 0; i < 4; i++)
                {
                    _judgeScores[i, 0] = 0;
                    _judgeScores[i, 1] = 0;
                }
                RecomputeVotes();
            }

            _trophyRed.Visible = false;
            _trophyBlue.Visible = false;
            _state = AppState.FIGHT;
            _timeLeft = _roundTimeSec;
            _timer.Start();
            RefreshAll();
            UpdateSerialStatus();
        }

        private bool CanDeclareWinner()
        {
            return _roundFinished && _redVotes != _blueVotes;
        }

        private void AnnounceRoundWinner()
        {
            if (!CanDeclareWinner()) return;
            string winner = _redVotes > _blueVotes ? _redName.Text : _blueName.Text;
            if (_redVotes > _blueVotes)
            {
                _trophyRed.Text = "🏆";
                _trophyRed.ForeColor = Color.FromArgb(255, 82, 82);
                _trophyRed.Visible = true;
                _trophyBlue.Visible = false;
                _historyLogger.Log(_redName.Text, _blueName.Text, _roundNum, "RoundWinner", "Red", 0, 0, "Winner");
            }
            else
            {
                _trophyBlue.Text = "🏆";
                _trophyBlue.ForeColor = Color.FromArgb(66, 165, 245);
                _trophyBlue.Visible = true;
                _trophyRed.Visible = false;
                _historyLogger.Log(_redName.Text, _blueName.Text, _roundNum, "RoundWinner", "Blue", 0, 0, "Winner");
            }
            MessageBox.Show($"Раунд {_roundNum}.\nПобедитель: {winner}\nСчёт: красный {_redVotes} : {_blueVotes} синий", "Победитель раунда");
            _roundFinished = false;
            RefreshAll();
            UpdateSerialStatus();
        }

        private void FinishMatch()
        {
            if (_redVotes == _blueVotes)
            {
                MessageBox.Show("Счёт судей равный.\nОбъявить победителя можно только при неровном счёте.", "Нет победителя");
                return;
            }

            _timer.Stop();
            _state = AppState.FINISHED;
            _roundFinished = true;
            UpdateSerialStatus();

            string winner;
            if (_redVotes > _blueVotes)
            {
                winner = _redName.Text;
                _trophyRed.Visible = true;
                _trophyBlue.Visible = false;
                _historyLogger.Log(_redName.Text, _blueName.Text, _roundNum, "MatchWinner", "Red", 0, 0, "Winner");
            }
            else
            {
                winner = _blueName.Text;
                _trophyBlue.Visible = true;
                _trophyRed.Visible = false;
                _historyLogger.Log(_redName.Text, _blueName.Text, _roundNum, "MatchWinner", "Blue", 0, 0, "Winner");
            }

            MessageBox.Show($"Победитель: {winner}\nСчёт: красный {_redVotes} : {_blueVotes} синий", "Победитель");

            ResetMatch();
            _redName.BackColor = Color.FromArgb(160, 0, 0);
            _blueName.BackColor = Color.FromArgb(0, 0, 160);
            RefreshAll();
            UpdateSerialStatus();
        }

        private void AbortMatch()
        {
            ResetMatch();
            _state = AppState.IDLE;
            RefreshAll();
            UpdateSerialStatus();
        }

        private void ResetMatch()
        {
            for (int i = 0; i < 4; i++)
            {
                _judgeScores[i, 0] = 0;
                _judgeScores[i, 1] = 0;
            }
            _redVotes = 0;
            _blueVotes = 0;
            _redCnt = new int[2];
            _blueCnt = new int[2];
            _redZachetVal = 0;
            _blueZachetVal = 0;
            _redDq = false;
            _blueDq = false;
            _chkRedDq.Checked = false;
            _chkBlueDq.Checked = false;
            _roundNum = 1;
            _timeLeft = _roundTimeSec;
            _roundFinished = false;
            _timer.Stop();
        }

        private void RecomputeVotes()
        {
            _redVotes = 0;
            _blueVotes = 0;
            for (int i = 0; i < 4; i++)
            {
                if (_judgeScores[i, 0] > _judgeScores[i, 1]) _redVotes++;
                else if (_judgeScores[i, 1] > _judgeScores[i, 0]) _blueVotes++;
            }
        }

        private void CheckTieAfterRound()
        {
            if (_redVotes == _blueVotes)
            {
                MessageBox.Show("Ничья по раунду!\nСледующий раунд начнётся после перерыва.", "Ничья");
            }
        }

        private void Gong()
        {
            // Звук гонга (если есть)
        }

        private string FormatTime(int seconds)
        {
            int min = seconds / 60;
            int sec = seconds % 60;
            return $"{min:D2}:{sec:D2}";
        }

        private void RefreshAll()
        {
            // Обновляем только нужные ячейки
            _redBig.Text = _redVotes.ToString();
            _blueBig.Text = _blueVotes.ToString();

            _redCounters[0].Text = _redCnt[0].ToString();   // замечания (красные)
            _blueCounters[0].Text = _blueCnt[0].ToString();
            _redCounters[1].Text = _redCnt[1].ToString();   // предупреждения
            _blueCounters[1].Text = _blueCnt[1].ToString();

            _redZachet.Text = _redZachetVal.ToString();
            _blueZachet.Text = _blueZachetVal.ToString();

            for (int i = 0; i < 4; i++)
            {
                _judgeRed[i].Text = _judgeScores[i, 0].ToString();
                _judgeBlue[i].Text = _judgeScores[i, 1].ToString();
            }

            _roundLabel.Text = _roundNum.ToString();
            _timerLabel.Text = FormatTime(_timeLeft);

            _btnStopMed.Visible = _state == AppState.MED_PAUSE;

            // Трофеи: показываются при объявлении победителя
            if (CanDeclareWinner())
            {
                _btnMain.Text = "🏁 Объявить победителя";
                _btnMain.Enabled = true;
                if (_redVotes > _blueVotes)
                {
                    _trophyRed.Visible = true;
                    _trophyBlue.Visible = false;
                }
                else
                {
                    _trophyBlue.Visible = true;
                    _trophyRed.Visible = false;
                }
            }
            else
            {
                _btnMain.Text = "▶ Пуск";
                _btnMain.Enabled = _state == AppState.IDLE && !_roundFinished;
                _trophyRed.Visible = false;
                _trophyBlue.Visible = false;
            }
        }

        private void JudgeHit(int judgeIdx, int side, int delta)
        {
            if (judgeIdx < 0 || judgeIdx >= 4) return;
            _judgeScores[judgeIdx, side] += delta;
            if (_judgeScores[judgeIdx, side] < 0) _judgeScores[judgeIdx, side] = 0;
            RecomputeVotes();
            RefreshAll();

            string sideName = side == 0 ? "Red" : "Blue";
            _historyLogger.Log(
                _redName.Text, _blueName.Text, _roundNum,
                "Judge" + (judgeIdx + 1), sideName, delta, _judgeScores[judgeIdx, side],
                "JudgeHit");
        }

        private void JudgeSet(int judgeIdx, int side, int newValue)
        {
            if (judgeIdx < 0 || judgeIdx >= 4) return;
            int delta = newValue - _judgeScores[judgeIdx, side];
            _judgeScores[judgeIdx, side] = newValue;
            if (_judgeScores[judgeIdx, side] < 0) _judgeScores[judgeIdx, side] = 0;
            if (delta == 0) return;
            RecomputeVotes();
            RefreshAll();

            string sideName = side == 0 ? "Red" : "Blue";
            _historyLogger.Log(
                _redName.Text, _blueName.Text, _roundNum,
                "Judge" + (judgeIdx + 1), sideName, delta, _judgeScores[judgeIdx, side],
                "ManualSet");
        }

        private void SetCounter(int counterIdx, int side, int newValue)
        {
            if (counterIdx < 0 || counterIdx > 1) return;
            int old = side == 0 ? _redCnt[counterIdx] : _blueCnt[counterIdx];
            int delta = newValue - old;
            if (side == 0)
            {
                _redCnt[counterIdx] = newValue;
                if (_redCnt[counterIdx] < 0) _redCnt[counterIdx] = 0;
                delta = _redCnt[counterIdx] - old;
            }
            else
            {
                _blueCnt[counterIdx] = newValue;
                if (_blueCnt[counterIdx] < 0) _blueCnt[counterIdx] = 0;
                delta = _blueCnt[counterIdx] - old;
            }
            if (delta == 0) return;
            RefreshAll();
            string sideName = side == 0 ? "Red" : "Blue";
            _historyLogger.LogCounter(
                _redName.Text, _blueName.Text, _roundNum,
                counterIdx, sideName, delta, side == 0 ? _redCnt[counterIdx] : _blueCnt[counterIdx],
                "ManualSet");
        }

        private void ScanSerialPorts()
        {
            // Оставлен для обратной совместимости, но делегирует в реальный контроллер.
            ConnectController();
        }

        private void UpdateSerialStatus()
        {
            bool connected = _controller != null && _controller.IsOpen;

            // Контроллер
            if (!connected)
            {
                _serialStatus.Text = "Контроллер: нет";
                _serialStatus.ForeColor = Color.FromArgb(0, 200, 100);
                _pultStatusLabel.Text = "Пульты: не подключены";
                _activeJudgesLabel.Text = "Активные судьи: 1, 2, 3, 4";
                return;
            }

            // Пульты (0..7): показываем подключённые
            var pb = new System.Text.StringBuilder();
            for (int i = 0; i < _pultOk.Length; i++)
                if (_pultOk[i]) { if (pb.Length > 0) pb.Append(", "); pb.Append((i + 1).ToString()); }

            _serialStatus.Text = "Контроллер: OK";
            _serialStatus.ForeColor = Color.FromArgb(0, 200, 100);
            _pultStatusLabel.Text = pb.Length == 0 ? "Пульты: не подключены" : "Пульты: " + pb.ToString();
            _pultStatusLabel.ForeColor = Color.FromArgb(0, 200, 100);

            // Активные судьи (судья активен, если подключён хотя бы один его пульт: 2*judge, 2*judge+1)
            var ab = new System.Text.StringBuilder();
            for (int j = 0; j < 4; j++)
            {
                bool ok = _pultOk[j * 2] || _pultOk[j * 2 + 1];
                if (ok) { if (ab.Length > 0) ab.Append(", "); ab.Append((j + 1).ToString()); }
            }
            _activeJudgesLabel.Text = "Активные судьи: " + (ab.Length == 0 ? "—" : ab.ToString());
            _activeJudgesLabel.ForeColor = Color.FromArgb(0, 200, 100);
        }

        private async void ImportParticipants()
        {
            using var dlg = new OpenFileDialog
            {
                Title = "Выберите файл участников (Excel)",
                Filter = "Excel files (*.xlsx *.xlsm);;Все файлы (*)"
            };
            if (dlg.ShowDialog() != DialogResult.OK) return;

            try
            {
                // Оптимизация: читаем Excel асинхронно, чтобы не блокировать UI
                await Task.Run(() =>
                {
                    using var stream = new System.IO.FileStream(dlg.FileName, System.IO.FileMode.Open);
                    using var package = new ExcelPackage(stream);
                    var ws = package.Workbook.Worksheets[0];

                    _participants.Clear();
                    for (int r = 2; r <= ws.Dimension.Rows; r++)
                    {
                        var p = new Dictionary<string, string>
                        {
                            ["name"] = ws.Cells[r, 1].Text ?? "",
                            ["age"] = ws.Cells[r, 2].Text ?? "",
                            ["club"] = ws.Cells[r, 3].Text ?? "",
                            ["qual"] = ws.Cells[r, 4].Text ?? "",
                            ["gender"] = ws.Cells[r, 5].Text ?? ""
                        };
                        if (!string.IsNullOrEmpty(p["name"]))
                            _participants.Add(p);
                    }
                });

                if (_participants.Count == 0)
                {
                    MessageBox.Show("Не удалось найти участников.\nПервая строка должна содержать заголовки: ФИО, Возраст, Клуб, Квалификация, Пол.", "Импорт", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                var dlg2 = new Form
                {
                    Text = "Участники",
                    Width = 640,
                    Height = 420,
                    StartPosition = FormStartPosition.CenterParent,
                    BackColor = Color.FromArgb(27, 27, 27)
                };

                var grid = new DataGridView
                {
                    Dock = DockStyle.Fill,
                    AutoGenerateColumns = false,
                    Columns =
                    {
                        new DataGridViewTextBoxColumn { HeaderText = "ФИО", Width = 200 },
                        new DataGridViewTextBoxColumn { HeaderText = "Возраст", Width = 60 },
                        new DataGridViewTextBoxColumn { HeaderText = "Клуб", Width = 150 },
                        new DataGridViewTextBoxColumn { HeaderText = "Квалификация", Width = 100 },
                        new DataGridViewTextBoxColumn { HeaderText = "Пол", Width = 50 }
                    }
                };
                grid.DefaultCellStyle.BackColor = Color.FromArgb(45, 45, 45);
                grid.DefaultCellStyle.ForeColor = Color.White;
                grid.DefaultCellStyle.Font = new Font("Segoe UI", 10);
                grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(60, 60, 60);
                grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;

                foreach (var p in _participants)
                {
                    grid.Rows.Add(p["name"], p["age"], p["club"], p["qual"], p["gender"]);
                }

                var btnPanel = new Panel { Height = 60, Dock = DockStyle.Bottom };
                var btnRed = new Button
                {
                    Text = "В красный угол",
                    Width = 150,
                    Height = 40,
                    Left = 20,
                    Top = 10,
                    BackColor = Color.FromArgb(198, 40, 40),
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI", 12, FontStyle.Bold)
                };
                var btnBlue = new Button
                {
                    Text = "В синий угол",
                    Width = 150,
                    Height = 40,
                    Left = 180,
                    Top = 10,
                    BackColor = Color.FromArgb(21, 101, 192),
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI", 12, FontStyle.Bold)
                };
                var btnClose = new Button
                {
                    Text = "Закрыть",
                    Width = 100,
                    Height = 40,
                    Left = 340,
                    Top = 10,
                    BackColor = Color.FromArgb(51, 51, 51),
                    ForeColor = Color.White
                };

                btnRed.Click += (s, e) =>
                {
                    var row = grid.CurrentRow;
                    if (row != null)
                    {
                        _redName.Text = row.Cells[0].Value?.ToString() ?? "";
                    }
                    dlg2.Close();
                };

                btnBlue.Click += (s, e) =>
                {
                    var row = grid.CurrentRow;
                    if (row != null)
                    {
                        _blueName.Text = row.Cells[0].Value?.ToString() ?? "";
                    }
                    dlg2.Close();
                };

                btnClose.Click += (s, e) => dlg2.Close();

                btnPanel.Controls.Add(btnRed);
                btnPanel.Controls.Add(btnBlue);
                btnPanel.Controls.Add(btnClose);

                dlg2.Controls.Add(grid);
                dlg2.Controls.Add(btnPanel);
                dlg2.Show(this);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка импорта: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private ScButton MakeStepBtn(string text, Action action)
        {
            var b = new ScButton
            {
                Text = text,
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(60, 60, 60),
                ForeColor = Color.White,
                TextAlign = ContentAlignment.MiddleCenter,
                FlatStyle = FlatStyle.Flat,
                Margin = new Padding(1)
            };
            b.FlatAppearance.BorderSize = 0;
            b.Click += (s, e) => { action(); RefreshAll(); };
            return b;
        }

        private struct JudgePanel
        {
            public TableLayoutPanel panel;
            public ScButton? btnMinus;
            public ScButton? btnPlus;
            public ManualScoreDialog btnManual;
        }

        private ScLabel MakeJudgeScore(int judge, int side, Color backColor, int displayIndex)
        {
            var score = new ScLabel
            {
                Font = new Font("Segoe UI", 28, FontStyle.Bold),
                BackColor = backColor,
                ForeColor = Color.White,
                TextAlign = ContentAlignment.MiddleCenter,
                Text = "0",
                Dock = DockStyle.Fill
            };
            // Ctrl + ЛКМ = +1, Ctrl + ПКМ = -1
            score.MouseDown += (s, e) =>
            {
                if ((Control.ModifierKeys & Keys.Control) == Keys.Control)
                {
                    int delta = e.Button == MouseButtons.Left ? 1 : -1;
                    JudgeHit(judge, side, delta);
                }
            };
            // Обычный клик — открыть ручной ввод
            score.MouseClick += (s, e) =>
            {
                if ((Control.ModifierKeys & Keys.Control) != Keys.Control)
                {
                    var dlg = new ManualScoreDialog(
                        $"Судья {displayIndex} ({(side == 0 ? "Красный" : "Синий")})",
                        _judgeScores[judge, side], 0, 99);
                    dlg.OkClicked += (_, newValue) => JudgeSet(judge, side, newValue);
                    dlg.Show(this);
                }
            };
            return score;
        }

        private JudgePanel MakeJudgePanel(int judge, int side, ScLabel scoreLabel)
        {
            var p = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                BackColor = Color.Black
            };
            p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            p.RowStyles.Add(new RowStyle(SizeType.Percent, 40f));
            p.RowStyles.Add(new RowStyle(SizeType.Percent, 60f));
            scoreLabel.Dock = DockStyle.Fill;

            string title = $"Судья {judge + 1} ({(side == 0 ? "Красный" : "Синий")})";
            int initial = _judgeScores[judge, side];
            var dlg = new ManualScoreDialog(title, initial, 0, 99);
            dlg.OkClicked += (_, newValue) =>
            {
                JudgeSet(judge, side, newValue);
            };

            var btnManual = new ScButton
            {
                Text = "⌨ Ручной ввод",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(40, 80, 120),
                ForeColor = Color.White,
                TextAlign = ContentAlignment.MiddleCenter,
                FlatStyle = FlatStyle.Flat,
                Margin = new Padding(1)
            };
            btnManual.FlatAppearance.BorderSize = 0;
            btnManual.Click += (s, e) =>
            {
                dlg.SetValue(_judgeScores[judge, side]);
                dlg.Show(this);
            };

            p.Controls.Add(scoreLabel, 0, 0);
            p.Controls.Add(btnManual, 0, 1);
            return new JudgePanel { panel = p, btnMinus = null, btnPlus = null, btnManual = dlg };
        }

        private struct CounterPanel
        {
            public TableLayoutPanel panel;
            public ScButton? btnMinus;
            public ScButton? btnPlus;
            public ManualScoreDialog btnManual;
        }

        private CounterPanel MakeCounterPanel(int counterIdx, int side, ScLabel counterLabel)
        {
            var p = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                BackColor = Color.Black
            };
            p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            p.RowStyles.Add(new RowStyle(SizeType.Percent, 40f));
            p.RowStyles.Add(new RowStyle(SizeType.Percent, 60f));
            counterLabel.Dock = DockStyle.Fill;

            // Ctrl + ЛКМ = +1, Ctrl + ПКМ = -1
            counterLabel.MouseDown += (s, e) =>
            {
                if ((Control.ModifierKeys & Keys.Control) == Keys.Control)
                {
                    int delta = e.Button == MouseButtons.Left ? 1 : -1;
                    StepCounter(counterIdx, side, delta);
                }
            };
            // Обычный клик — открыть ручной ввод
            counterLabel.MouseClick += (s, e) =>
            {
                if ((Control.ModifierKeys & Keys.Control) != Keys.Control)
                {
                    string[] rowNames = { "Замечания", "Предупр." };
                    var dlg = new ManualScoreDialog(
                        rowNames[counterIdx] + " (" + (side == 0 ? "Красный" : "Синий") + ")",
                        side == 0 ? _redCnt[counterIdx] : _blueCnt[counterIdx], 0, 99);
                    dlg.OkClicked += (_, newValue) => SetCounter(counterIdx, side, newValue);
                    dlg.Show(this);
                }
            };

            string[] rowNames = { "Замечания", "Предупр." };
            string title = rowNames[counterIdx] + " (" + (side == 0 ? "Красный" : "Синий") + ")";
            int initial = side == 0 ? _redCnt[counterIdx] : _blueCnt[counterIdx];
            var dlg = new ManualScoreDialog(title, initial, 0, 99);
            dlg.OkClicked += (_, newValue) =>
            {
                SetCounter(counterIdx, side, newValue);
            };

            var btnManual = new ScButton
            {
                Text = "⌨ Ручной ввод",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(40, 80, 120),
                ForeColor = Color.White,
                TextAlign = ContentAlignment.MiddleCenter,
                FlatStyle = FlatStyle.Flat,
                Margin = new Padding(1)
            };
            btnManual.FlatAppearance.BorderSize = 0;
            btnManual.Click += (s, e) =>
            {
                dlg.SetValue(side == 0 ? _redCnt[counterIdx] : _blueCnt[counterIdx]);
                dlg.Show(this);
            };

            p.Controls.Add(counterLabel, 0, 0);
            p.Controls.Add(btnManual, 0, 1);
            return new CounterPanel { panel = p, btnMinus = null, btnPlus = null, btnManual = dlg };
        }

        private void StepCounter(int counterIdx, int side, int delta)
        {
            if (counterIdx < 0 || counterIdx > 1) return;
            if (side == 0)
            {
                _redCnt[counterIdx] += delta;
                if (_redCnt[counterIdx] < 0) _redCnt[counterIdx] = 0;
                _historyLogger.LogCounter(
                    _redName.Text, _blueName.Text, _roundNum,
                    counterIdx, "Red", delta, _redCnt[counterIdx], "StepCounter");
            }
            else
            {
                _blueCnt[counterIdx] += delta;
                if (_blueCnt[counterIdx] < 0) _blueCnt[counterIdx] = 0;
                _historyLogger.LogCounter(
                    _redName.Text, _blueName.Text, _roundNum,
                    counterIdx, "Blue", delta, _blueCnt[counterIdx], "StepCounter");
            }
        }

        private void OpenSettings()
        {
            var dlg = new SettingsForm(
                _redName.Text, _blueName.Text, _roundTimeSec, _breakTimeSec, 2,
                (redName, blueName, roundTime, breakTime, rounds, disqualify) =>
                {
                    if (!string.IsNullOrWhiteSpace(redName)) _redName.Text = redName;
                    if (!string.IsNullOrWhiteSpace(blueName)) _blueName.Text = blueName;
                    _roundTimeSec = roundTime;
                    _breakTimeSec = breakTime;
                    _roundNum = 1;
                    _timeLeft = roundTime;
                    RefreshAll();
                });
            dlg.Show(this);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _historyLogger?.Close();
            if (_controller != null)
            {
                try { _controller.Close(); _controller.Dispose(); } catch { }
                _controller = null;
            }
            _timer.Stop();
            _clockTimer.Stop();
            _controllerPollTimer.Stop();
            _controllerDrainTimer.Stop();
            _controller = null;
            base.OnFormClosed(e);
        }
    }
}
