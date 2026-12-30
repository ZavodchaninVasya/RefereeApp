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

        private TextBox _redName = new TextBox();
        private TextBox _blueName = new TextBox();
        private ScLabel _dojangLabel = new();

        // Шлемы между именами
        private HelmetPanel _redHelmet = new();
        private HelmetPanel _blueHelmet = new();

        // Счетчики (замечания / предупреждения) — красная/синяя стороны
        private ScLabel[] _redCounters = new ScLabel[2];  // 0=замечания, 1=предупреждения
        private ScLabel[] _blueCounters = new ScLabel[2];

        // Судьи 1-4: 1/2 слева (красные), 3/4 справа (синие) — как в оригинале
        private ScLabel[] _judgeRed = new ScLabel[4];
        private ScLabel[] _judgeBlue = new ScLabel[4];
        private ScLabel[] _judgeNote = new ScLabel[4];
        private ScLabel[] _judgeNoteBlue = new ScLabel[4];

        private ManualScoreDialog[,] _manualJudge = new ManualScoreDialog[4, 2];
        private ManualScoreDialog[,] _manualCounter = new ManualScoreDialog[2, 2];

        private ScLabel _trophyRed = new();
        private ScLabel _trophyBlue = new();

        // Большой общий счёт (красный | синий)
        private ScLabel _redBig = new();
        private ScLabel _blueBig = new();

        private ScLabel _timerLabel = new();
        private ScLabel _roundLabel = new();
        private ScLabel _clockLabel = new();

        private ScButton _btnMedRed = new();
        private ScButton _btnMedBlue = new();
        private ScButton _btnStopMed = new();
        private ScButton _btnMain = new();
        private ScButton _btnRescan = new();
        private ScButton _btnAbort = new();
        private ScButton _btnGong = new();
        private ScButton? _btnSettings;

        // Счётчики: 0=замечания, 1=предупреждения
        private int[] _redCnt = new int[2], _blueCnt = new int[2];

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
        private int _roundTimeSec = 120;
        private int _breakTimeSec = 30;
        private int _timeLeft = 120;
        private int _savedTimeBeforeMed = 120;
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
            Text = "Раунд";
            ClientSize = new Size(960, 620);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.Black;
            ForeColor = Color.White;
            Font = new Font("Segoe UI", 12);
            DoubleBuffered = true;

            _redName.Text = "Иванова Есения";
            _blueName.Text = "Коротаева Есения";
            _dojangLabel.Text = "Донг№1";

            // ── Плашки имён бойцов (красная полоса слева, синяя справа) ──
            _redName.BorderStyle = BorderStyle.None;
            _redName.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            _redName.BackColor = Color.FromArgb(160, 0, 0);
            _redName.ForeColor = Color.White;
            _redName.TextAlign = HorizontalAlignment.Center;
            _redName.Dock = DockStyle.Fill;

            _blueName.BorderStyle = BorderStyle.None;
            _blueName.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            _blueName.BackColor = Color.FromArgb(0, 0, 160);
            _blueName.ForeColor = Color.White;
            _blueName.TextAlign = HorizontalAlignment.Center;
            _blueName.Dock = DockStyle.Fill;

            // ── Шлемы ──
            _redHelmet.Dock = DockStyle.Fill;
            _redHelmet.SetRed(true);
            _blueHelmet.Dock = DockStyle.Fill;
            _blueHelmet.SetRed(false);

            // ── Кнопки ──
            _btnMain.Text = "▶ Пуск";
            _btnMain.Font = new Font("Segoe UI", 16, FontStyle.Bold);
            _btnMain.Dock = DockStyle.Fill;
            _btnMain.BackColor = Color.White;
            _btnMain.ForeColor = Color.Black;
            _btnMain.Click += (s, e) => OnMainButton();

            _btnGong.Text = "🔔 Гонг";
            _btnGong.Font = new Font("Segoe UI", 11);
            _btnGong.Dock = DockStyle.Fill;
            _btnGong.BackColor = Color.White;
            _btnGong.ForeColor = Color.Black;
            _btnGong.TextAlign = ContentAlignment.MiddleCenter;
            _btnGong.Click += (s, e) => Gong();

            _btnMedRed.Text = "🏥 Мед. пауза";
            _btnMedRed.Font = new Font("Segoe UI", 11);
            _btnMedRed.Dock = DockStyle.Fill;
            _btnMedRed.BackColor = Color.White;
            _btnMedRed.ForeColor = Color.Red;
            _btnMedRed.Click += (s, e) => StartMedPause("red");

            _btnMedBlue.Text = "🏥 Мед. пауза";
            _btnMedBlue.Font = new Font("Segoe UI", 11);
            _btnMedBlue.Dock = DockStyle.Fill;
            _btnMedBlue.BackColor = Color.White;
            _btnMedBlue.ForeColor = Color.Blue;
            _btnMedBlue.Click += (s, e) => StartMedPause("blue");

            _btnStopMed.Text = "⏹ Стоп мед.";
            _btnStopMed.Font = new Font("Segoe UI", 11);
            _btnStopMed.Dock = DockStyle.Fill;
            _btnStopMed.BackColor = Color.White;
            _btnStopMed.ForeColor = Color.Black;
            _btnStopMed.Visible = false;
            _btnStopMed.Click += (s, e) => StopMedPause();

            _btnAbort.Text = "✖ Прервать встречу";
            _btnAbort.Font = new Font("Segoe UI", 12);
            _btnAbort.Dock = DockStyle.Fill;
            _btnAbort.BackColor = Color.White;
            _btnAbort.ForeColor = Color.Red;
            _btnAbort.Click += (s, e) => AbortMatch();

            _btnRescan.Text = "🔄 Контроллер";
            _btnRescan.Font = new Font("Segoe UI", 9);
            _btnRescan.Dock = DockStyle.Fill;
            _btnRescan.BackColor = Color.FromArgb(50, 50, 50);
            _btnRescan.ForeColor = Color.White;
            _btnRescan.Click += (s, e) => ConnectController();

            _btnSettings = new ScButton
            {
                Text = "⚙ Настройка",
                Font = new Font("Segoe UI", 9),
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(50, 50, 50),
                ForeColor = Color.White,
                TextAlign = ContentAlignment.MiddleCenter
            };
            _btnSettings.Click += (s, e) => OpenSettings();

            _chkRedDq.Text = "Дисквал.";
            _chkRedDq.Font = new Font("Segoe UI", 10);
            _chkRedDq.Dock = DockStyle.Fill;
            _chkRedDq.TextAlign = ContentAlignment.MiddleLeft;
            _chkRedDq.BackColor = Color.FromArgb(40, 0, 0);
            _chkRedDq.ForeColor = Color.FromArgb(255, 82, 82);
            _chkRedDq.Margin = new Padding(2);
            _chkRedDq.CheckedChanged += (s, e) => { _redDq = _chkRedDq.Checked; };

            _chkBlueDq.Text = "Дисквал.";
            _chkBlueDq.Font = new Font("Segoe UI", 10);
            _chkBlueDq.Dock = DockStyle.Fill;
            _chkBlueDq.TextAlign = ContentAlignment.MiddleRight;
            _chkBlueDq.BackColor = Color.FromArgb(0, 0, 40);
            _chkBlueDq.ForeColor = Color.FromArgb(66, 165, 245);
            _chkBlueDq.Margin = new Padding(2);
            _chkBlueDq.CheckedChanged += (s, e) => { _blueDq = _chkBlueDq.Checked; };

            _serialStatus.Font = new Font("Segoe UI", 9);
            _serialStatus.ForeColor = Color.FromArgb(150, 150, 150);
            _serialStatus.Text = "Контроллер: не подключён";
            _serialStatus.Dock = DockStyle.Fill;
            _serialStatus.TextAlign = ContentAlignment.MiddleRight;
            _serialStatus.AutoEllipsis = false;
            _serialStatus.Padding = new Padding(0, 0, 4, 0);

            _clockLabel.Font = new Font("Segoe UI", 10);
            _clockLabel.ForeColor = Color.FromArgb(0, 192, 0);
            _clockLabel.Dock = DockStyle.Fill;
            _clockLabel.TextAlign = ContentAlignment.BottomCenter;
            _clockLabel.Text = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

            _dojangLabel.Font = new Font("Segoe UI", 10);
            _dojangLabel.ForeColor = Color.FromArgb(0, 192, 0);
            _dojangLabel.Dock = DockStyle.Fill;
            _dojangLabel.TextAlign = ContentAlignment.MiddleLeft;
            _dojangLabel.Padding = new Padding(4, 0, 0, 0);

            // ── Центральный блок: РАУНД / ВРЕМЯ ──
            _roundLabel.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            _roundLabel.ForeColor = Color.Lime;
            _roundLabel.TextAlign = ContentAlignment.MiddleCenter;
            _roundLabel.Text = "РАУНД";
            _roundLabel.Dock = DockStyle.Fill;

            _timerLabel.Font = new Font("Segoe UI", 36, FontStyle.Bold);
            _timerLabel.ForeColor = Color.Lime;
            _timerLabel.TextAlign = ContentAlignment.MiddleCenter;
            _timerLabel.Text = "02:00";
            _timerLabel.Dock = DockStyle.Fill;

            // ── Большой общий счёт (красный | синий) ──
            _redBig.Font = new Font("Segoe UI", 72, FontStyle.Bold);
            _redBig.BackColor = Color.FromArgb(198, 0, 0);
            _redBig.ForeColor = Color.White;
            _redBig.TextAlign = ContentAlignment.MiddleCenter;
            _redBig.Dock = DockStyle.Fill;
            _redBig.Text = "0";

            _blueBig.Font = new Font("Segoe UI", 72, FontStyle.Bold);
            _blueBig.BackColor = Color.FromArgb(0, 0, 198);
            _blueBig.ForeColor = Color.White;
            _blueBig.TextAlign = ContentAlignment.MiddleCenter;
            _blueBig.Dock = DockStyle.Fill;
            _blueBig.Text = "0";

            _trophyRed.Font = new Font("Segoe UI", 24);
            _trophyRed.Text = "🏆";
            _trophyRed.Visible = false;
            _trophyRed.Dock = DockStyle.Fill;
            _trophyRed.TextAlign = ContentAlignment.MiddleCenter;

            _trophyBlue.Font = new Font("Segoe UI", 24);
            _trophyBlue.Text = "🏆";
            _trophyBlue.Visible = false;
            _trophyBlue.Dock = DockStyle.Fill;
            _trophyBlue.TextAlign = ContentAlignment.MiddleCenter;

            // ── Судейские ячейки (4 судьи × красный/синий) ──
            for (int i = 0; i < 4; i++)
            {
                int displayIdx = i + 1;
                _judgeRed[i] = MakeJudgeScore(i, 0, Color.FromArgb(204, 0, 0), displayIdx);
                _judgeBlue[i] = MakeJudgeScore(i, 1, Color.FromArgb(0, 0, 204), displayIdx);

                string noteText = "Судья " + displayIdx;
                _judgeNote[i] = new ScLabel
                {
                    Font = new Font("Segoe UI", 10, FontStyle.Bold),
                    ForeColor = Color.White,
                    Text = noteText,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Dock = DockStyle.Fill
                };
                _judgeNoteBlue[i] = new ScLabel
                {
                    Font = new Font("Segoe UI", 10, FontStyle.Bold),
                    ForeColor = Color.White,
                    Text = noteText,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Dock = DockStyle.Fill
                };
            }

            // ── Счётчики (замечания / предупреждения) ──
            for (int i = 0; i < 2; i++)
            {
                _redCounters[i] = new ScLabel
                {
                    Font = new Font("Segoe UI", 14, FontStyle.Bold),
                    BackColor = Color.FromArgb(204, 0, 0),
                    ForeColor = Color.White,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Text = "0",
                    Dock = DockStyle.Fill
                };
                _blueCounters[i] = new ScLabel
                {
                    Font = new Font("Segoe UI", 14, FontStyle.Bold),
                    BackColor = Color.FromArgb(0, 0, 204),
                    ForeColor = Color.White,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Text = "0",
                    Dock = DockStyle.Fill
                };
            }

        // ── Собираем сетку ──
        var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 8,
                BackColor = Color.Black,
                Padding = new Padding(8)
            };
            // 3 колонки: [Судьи 1-2 (красные, слева) | Центр (имена, шлемы, время, счет) | Судьи 3-4 (синие, справа)]
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30f)); // 0: красные
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40f)); // 1: центр
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30f)); // 2: синие

            // Фиксированные высоты строк (8 строк):
            // 0: имена, 1: шлемы+раунд/время, 2: большой счёт, 3-4: судьи, 5: кнопки-1, 6: кнопки-2, 7: низ
            float[] rowH = { 40f, 60f, 70f, 60f, 60f, 55f, 55f, 30f };
            for (int i = 0; i < 8; i++)
                root.RowStyles.Add(new RowStyle(SizeType.Absolute, rowH[i]));

            // Строка 0: имена бойцов
            root.Controls.Add(_redName, 0, 0);
            root.Controls.Add(_blueName, 2, 0);

            // Строка 1: шлемы + РАУНД/ВРЕМЯ в центре
            var centerRow1 = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 1,
                BackColor = Color.Black
            };
            centerRow1.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 50f));
            centerRow1.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            centerRow1.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 50f));

            // Шлемы
            _redHelmet.Dock = DockStyle.Fill;
            _blueHelmet.Dock = DockStyle.Fill;

            // РАУНД / ВРЕМЯ
            var roundPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                BackColor = Color.Black
            };
            roundPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            roundPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 20f));
            roundPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            roundPanel.Controls.Add(_roundLabel, 0, 0);
            roundPanel.Controls.Add(_timerLabel, 0, 1);

            centerRow1.Controls.Add(_redHelmet, 0, 0);
            centerRow1.Controls.Add(roundPanel, 1, 0);
            centerRow1.Controls.Add(_blueHelmet, 2, 0);
            root.Controls.Add(centerRow1, 1, 1);

            // Строка 2: большой счёт (красный | синий)
            var bigScorePanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Color.Black
            };
            bigScorePanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            bigScorePanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            bigScorePanel.Controls.Add(_redBig, 0, 0);
            bigScorePanel.Controls.Add(_blueBig, 1, 0);
            root.Controls.Add(bigScorePanel, 0, 2);
            root.SetColumnSpan(bigScorePanel, 3);

            // Строки 3–6: судьи (4 судьи) и счётчики
            // Оригинальная схема: 
            // Rows 3-4: Судьи 1-2 (слева) + Счётчики (центр) + Судьи 3-4 (справа) — НЕТ, в оригинале иначе.
            // В RefereeFormITF: 
            // Col 0: Judge 1 (R), Judge 2 (R)
            // Col 1: Judge 1 (B), Judge 2 (B) -- НЕВЕРНО. 
            // Давайте посмотрим на RefereeFormITF.cs:
            // lScoreR1 (Col 0, Row 8), lScoreR2 (Col 0, Row 5)
            // lScoreB1 (Col 1, Row 8), lScoreB2 (Col 1, Row 5)
            // lScoreR3 (Col 5, Row 5), lScoreR4 (Col 5, Row 8)
            // lScoreB3 (Col 6, Row 5), lScoreB4 (Col 6, Row 8)
            // То есть: 
            // Левая группа (Cols 0-1): Судья 1 (R/B) и Судья 2 (R/B)
            // Правая группа (Cols 5-6): Судья 3 (R/B) и Судья 4 (R/B)
            
            // Адаптируем нашу сетку из 3 колонок:
            // Col 0: Судьи 1 и 2 (Красные и Синие очки)
            // Col 1: Счётчики (Замечания/Предупреждения)
            // Col 2: Судьи 3 и 4 (Красные и Синие очки)

            // Строка 3: Судья 1 (Left), Счётчики 1 (Center), Судья 3 (Right)
            // Строка 4: Судья 2 (Left), Счётчики 2 (Center), Судья 4 (Right)
            
            // Для компактности разместим по 2 судьи в одной ячейке левой/правой колонки через вложенные панели
            
            // Левая панель (Судьи 1 и 2)
            var leftJudgesPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                BackColor = Color.Black
            };
            leftJudgesPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
            leftJudgesPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
            
            // Панель для Судьи 1 (Красный + Синий)
            var j1Panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.Black };
            j1Panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            j1Panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            var j1r = MakeJudgePanel(0, 0, _judgeRed[0]); _manualJudge[0, 0] = j1r.btnManual;
            var j1b = MakeJudgePanel(0, 1, _judgeBlue[0]); _manualJudge[0, 1] = j1b.btnManual;
            j1Panel.Controls.Add(j1r.panel, 0, 0);
            j1Panel.Controls.Add(j1b.panel, 1, 0);
            
            // Панель для Судьи 2 (Красный + Синий)
            var j2Panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.Black };
            j2Panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            j2Panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            var j2r = MakeJudgePanel(1, 0, _judgeRed[1]); _manualJudge[1, 0] = j2r.btnManual;
            var j2b = MakeJudgePanel(1, 1, _judgeBlue[1]); _manualJudge[1, 1] = j2b.btnManual;
            j2Panel.Controls.Add(j2r.panel, 0, 0);
            j2Panel.Controls.Add(j2b.panel, 1, 0);

            leftJudgesPanel.Controls.Add(j1Panel, 0, 0);
            leftJudgesPanel.Controls.Add(j2Panel, 0, 1);
            root.Controls.Add(leftJudgesPanel, 0, 3);
            root.SetRowSpan(leftJudgesPanel, 2); // Занимает строки 3 и 4

            // Правая панель (Судьи 3 и 4)
            var rightJudgesPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                BackColor = Color.Black
            };
            rightJudgesPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
            rightJudgesPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));

            // Панель для Судьи 3
            var j3Panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.Black };
            j3Panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            j3Panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            var j3r = MakeJudgePanel(2, 0, _judgeRed[2]); _manualJudge[2, 0] = j3r.btnManual;
            var j3b = MakeJudgePanel(2, 1, _judgeBlue[2]); _manualJudge[2, 1] = j3b.btnManual;
            j3Panel.Controls.Add(j3r.panel, 0, 0);
            j3Panel.Controls.Add(j3b.panel, 1, 0);

            // Панель для Судьи 4
            var j4Panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.Black };
            j4Panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            j4Panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            var j4r = MakeJudgePanel(3, 0, _judgeRed[3]); _manualJudge[3, 0] = j4r.btnManual;
            var j4b = MakeJudgePanel(3, 1, _judgeBlue[3]); _manualJudge[3, 1] = j4b.btnManual;
            j4Panel.Controls.Add(j4r.panel, 0, 0);
            j4Panel.Controls.Add(j4b.panel, 1, 0);

            rightJudgesPanel.Controls.Add(j3Panel, 0, 0);
            rightJudgesPanel.Controls.Add(j4Panel, 0, 1);
            root.Controls.Add(rightJudgesPanel, 2, 3);
            root.SetRowSpan(rightJudgesPanel, 2); // Занимает строки 3 и 4

            // Центр: Счётчики (Замечания/Предупреждения) для строк 3-4
            var centerCountersPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                BackColor = Color.Black
            };
            centerCountersPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
            centerCountersPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));

            for (int j = 0; j < 2; j++)
            {
                var rowPanel = new TableLayoutPanel
                {
                    Dock = DockStyle.Fill,
                    ColumnCount = 2,
                    RowCount = 1,
                    BackColor = Color.Black
                };
                rowPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
                rowPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));

                var capLabel = new ScLabel
                {
                    Font = new Font("Segoe UI", 9, FontStyle.Bold),
                    ForeColor = Color.White,
                    Text = j == 0 ? "Замечания" : "Предупр.",
                    Dock = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleCenter
                };
                rowPanel.Controls.Add(capLabel, 0, 0);
                rowPanel.Controls.Add(capLabel, 1, 0);

                var redCntPanel = MakeCounterPanel(j, 0, _redCounters[j]);
                _manualCounter[j, 0] = redCntPanel.btnManual;
                var blueCntPanel = MakeCounterPanel(j, 1, _blueCounters[j]);
                _manualCounter[j, 1] = blueCntPanel.btnManual;

                rowPanel.Controls.Add(redCntPanel.panel, 0, 0);
                rowPanel.Controls.Add(blueCntPanel.panel, 1, 0);
                centerCountersPanel.Controls.Add(rowPanel, 0, j);
            }
            root.Controls.Add(centerCountersPanel, 1, 3);
            root.SetRowSpan(centerCountersPanel, 2);

            // Строка 5: Мед-К | Дисквал-К | Стоп-мед | Контроллер | Дисквал-С | Мед-С
            var btnRow1 = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 6,
                RowCount = 1,
                BackColor = Color.Black
            };
            for (int c = 0; c < 6; c++)
                btnRow1.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16.6f));
            btnRow1.Controls.Add(_btnMedRed, 0, 0);
            btnRow1.Controls.Add(_chkRedDq, 1, 0);
            btnRow1.Controls.Add(_btnStopMed, 2, 0);
            btnRow1.Controls.Add(_btnRescan, 3, 0);
            btnRow1.Controls.Add(_chkBlueDq, 4, 0);
            btnRow1.Controls.Add(_btnMedBlue, 5, 0);
            root.Controls.Add(btnRow1, 0, 5);
            root.SetColumnSpan(btnRow1, 3);

            // Строка 6: Гонг | Пуск (center, large) | Прервать встречу
            var btnRow2 = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 1,
                BackColor = Color.Black
            };
            btnRow2.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            btnRow2.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            btnRow2.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            btnRow2.Controls.Add(_btnGong, 0, 0);
            btnRow2.Controls.Add(_btnMain, 1, 0);
            btnRow2.Controls.Add(_btnAbort, 2, 0);
            root.Controls.Add(btnRow2, 0, 6);
            root.SetColumnSpan(btnRow2, 3);

            // Строка 7: низ (Донг + дата + статус контроллера)
            var bottomRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 1,
                BackColor = Color.Black
            };
            bottomRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            bottomRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35f));
            bottomRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40f));
            bottomRow.Controls.Add(_dojangLabel, 0, 0);
            bottomRow.Controls.Add(_clockLabel, 1, 0);
            bottomRow.Controls.Add(_serialStatus, 2, 0);
            root.Controls.Add(bottomRow, 0, 7);
            root.SetColumnSpan(bottomRow, 3);

            Controls.Add(root);

            // Автоскал: при изменении размера формы пересчитываем шрифты всех ScLabel/ScButton.
            // ScLabel/ScButton уже делают это в OnResize (через Dock=Fill), здесь — страховка.
            Resize += (s, e) => ScaleAllFonts();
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

            for (int i = 0; i < 4; i++)
            {
                _judgeRed[i].Text = _judgeScores[i, 0].ToString();
                _judgeBlue[i].Text = _judgeScores[i, 1].ToString();
            }

            _roundLabel.Text = "РАУНД " + _roundNum;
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
            if (_controller == null || !_controller.IsOpen)
            {
                _serialStatus.Text = "Контроллер: не подключён";
                _serialStatus.ForeColor = Color.FromArgb(150, 150, 150);
                return;
            }

            // Показываем, какие пульты (0..7) сейчас OK.
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < _pultOk.Length; i++)
            {
                if (_pultOk[i])
                {
                    if (sb.Length > 0) sb.Append(", ");
                    sb.Append((i + 1).ToString());
                }
            }

            if (sb.Length == 0)
            {
                _serialStatus.Text = "Контроллер: OK, пультов нет";
                _serialStatus.ForeColor = Color.FromArgb(0, 200, 100);
            }
            else
            {
                _serialStatus.Text = "Контроллер: OK, пультов: " + sb.ToString();
                _serialStatus.ForeColor = Color.FromArgb(0, 200, 100);
            }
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
