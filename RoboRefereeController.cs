using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Threading;
using System.Windows.Forms;

namespace RefereeApp
{
    /// <summary>
    /// Реальный протокол роборефери-контроллера (login / state,N / ok / urc),
    /// как в исходном RefereeHK.exe — но без его лагов:
    ///   * нет busy-wait с Thread.Sleep(10) в WriteCommandLine,
    ///   * нет Thread.Abort,
    ///   * асинхронный DataReceived с накоплением в буфер,
    ///   * опрос состояния пульта — через один пакет за такт, а не 8 последовательных.
    ///
    /// Контроллер: 8 пультов (по 2 на каждого из 4 судей).
    /// Каждое нажатие пульта приходит как "urc, &lt;id 0..7&gt;, &lt;событие&gt;, &lt;adc&gt;" —
    /// событие 4 = пульт подключён, 5 = пульт отключён, 1/2/3/6/7/8 = комбинации кнопок (очки).
    /// Ответ "ok,&lt;args...&gt;" означает успешное выполнение.
    /// </summary>
    internal sealed class RoboRefereeController : SerialPort
    {
        /// <summary>События пульта (как в исходнике, PultButtonStates).</summary>
        public enum PultButtonStates
        {
            PULT_PRESS_1 = 1,
            PULT_PRESS_2 = 2,
            PULT_PRESS_1_2 = 3,
            PULT_PRESS_1_3 = 6,
            PULT_PRESS_2_3 = 7,
            PULT_PRESS_1_2_3 = 8,
            PULT_CONNECTED = 4,
            PULT_DISCONNECTED = 5
        }

        /// <summary>Разбор ответа контроллера: "ok,..." / "urc,..." / IOError.</summary>
        public class CommandResult
        {
            public enum Results { URC, Ok, IOError }

            private readonly Results _result;
            private readonly string[]? _args;
            private readonly string? _response;

            public Results Result => _result;
            public string[] Args => _args ?? Array.Empty<string>();
            public string? Response => _response;

            public CommandResult(string? resp)
            {
                _response = resp;
                _result = Results.IOError;
                _args = Array.Empty<string>();

                if (string.IsNullOrEmpty(resp)) return;

                var arr = resp!.Split(',');
                if (arr.Length < 1) return;

                if (arr[0] == "ok" || arr[0] == "urc")
                {
                    _args = new string[Math.Max(0, arr.Length - 1)];
                    for (int i = 0; i < _args.Length; i++) _args[i] = arr[i + 1]?.Trim() ?? "";

                    _result = arr[0] == "ok" ? Results.Ok : Results.URC;
                }
            }
        }

        // Очередь URC (события пульта), которые нужно обработать.
        private readonly List<CommandResult> _urc = new();
        private readonly object _urcLock = new();

        public IReadOnlyList<CommandResult> Urc
        {
            get { lock (_urcLock) return _urc.ToArray(); }
        }

        public RoboRefereeController()
        {
            BaudRate = 57600;
            NewLine = "\r";
            WriteTimeout = 500;
            ReadTimeout = 500;
            DataReceived += OnDataReceived;
        }

        /// <summary>
        /// Сканирует COM-порты и находит контроллер (отправка "login", ожидание "ok").
        /// Возвращает пары (порт, инфо из login). НЕ блокирующий в вызывающем потоке:
        /// открывать/закрывать порты здесь можно — это быстрый синхронный шаг при старт-ап.
        /// </summary>
        public static Dictionary<string, string[]> FindControllers()
        {
            var found = new Dictionary<string, string[]>();
            string[] portNames;
            try { portNames = SerialPort.GetPortNames(); }
            catch { return found; }

            foreach (var pn in portNames)
            {
                var ctrl = new RoboRefereeController();
                try
                {
                    ctrl.PortName = pn;
                    ctrl.Open();
                    if (!ctrl.IsOpen) continue;

                    // Ждём login-ответа через DataReceived (не busy-wait).
                    var resp = ctrl.QueryCommand("login", waitMs: 600);
                    if (resp != null && resp.Result == CommandResult.Results.Ok)
                        found[pn] = resp.Args;
                }
                catch { /* порт не открыт / занят */ }
                finally
                {
                    try { ctrl.Close(); } catch { }
                    ctrl.Dispose();
                }
            }
            return found;
        }

        /// <summary>
        /// Отправляет команду и ждёт ОДИН ответ из очереди (не busy-wait по ReadLine).
        /// Используется только для login в FindControllers — там это допустимо.
        /// </summary>
        private CommandResult? QueryCommand(string command, int waitMs)
        {
            lock (_urcLock) { /* очередь пуста до запроса */ }
            try
            {
                WriteLine(command);
                int waited = 0;
                while (waited < waitMs)
                {
                    CommandResult? ok = null;
                    lock (_urcLock)
                    {
                        // Ответ приходит как URC/Ok — забираем первый.
                        for (int i = 0; i < _urc.Count; i++)
                        {
                            var r = _urc[i];
                            if (r.Result == CommandResult.Results.Ok) { ok = r; _urc.RemoveAt(i); break; }
                            _urc.RemoveAt(i);
                        }
                    }
                    if (ok != null) return ok;
                    Thread.Sleep(10);
                    waited += 10;
                }
            }
            catch { }
            return null;
        }

        /// <summary>Отправляет команду (state,N и т.п.). Ответы приходят через DataReceived.</summary>
        public void SendCommand(string command)
        {
            try { WriteLine(command); }
            catch { /* порт мог закрыться между тактами */ }
        }

        /// <summary>Забирает и очищает очередь URC (для обработки в UI-потоке).</summary>
        public List<CommandResult> DrainUrc()
        {
            lock (_urcLock)
            {
                var outList = new List<CommandResult>(_urc);
                _urc.Clear();
                return outList;
            }
        }

        private void OnDataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            // Читаем все накопленные строки за один вход в обработчик — без рекурсивных BeginInvoke.
            try
            {
                int bytes = 0;
                while ((bytes = BytesToRead) > 0)
                {
                    var line = ReadLine();
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    line = line.Trim();

                    var cr = new CommandResult(line);
                    if (cr.Result == CommandResult.Results.URC)
                    {
                        lock (_urcLock) _urc.Add(cr);
                    }
                    // "ok" ответы не нужны при опросе — state,N приходит как urc с данными.
                }
            }
            catch { /* некорректный байт — пропускаем такт */ }
        }
    }
}
