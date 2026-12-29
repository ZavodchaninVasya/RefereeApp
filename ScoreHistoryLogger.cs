using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace RefereeApp
{
    /// <summary>
    /// Лёгкий журнал событий поединка для каждого судьи и счётчиков.
    /// Сохраняется в CSV-файл рядом с исполняемым файлом — читается через Excel.
    /// </summary>
    public class ScoreHistoryLogger
    {
        private readonly string _csvPath;
        private StreamWriter? _writer;

        public ScoreHistoryLogger(string? csvPath = null)
        {
            // По умолчанию: RefereeApp_score_history.csv в каталоге приложения
            if (string.IsNullOrWhiteSpace(csvPath))
            {
                csvPath = Path.Combine(AppContext.BaseDirectory, "RefereeApp_score_history.csv");
            }
            _csvPath = csvPath;

            // Если файла нет или он пуст — запишем заголовок
            if (!File.Exists(_csvPath) || new FileInfo(_csvPath).Length == 0)
            {
                using var w = new StreamWriter(_csvPath, false);
                WriteHeader(w);
            }
        }

        private void WriteHeader(StreamWriter writer)
        {
            string header = string.Join(",",
                "Timestamp", "RedName", "BlueName", "Round", "Judge", "Side", "Delta", "Value", "Action");
            writer.WriteLine(header);
        }

        public void Log(string redName, string blueName, int round,
                       string judge, string side, int delta, int newValue, string action)
        {
            try
            {
                if (_writer == null)
                {
                    _writer = new StreamWriter(_csvPath, true);
                }

                string line = string.Join(",",
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                    CsvEscape(redName),
                    CsvEscape(blueName),
                    round.ToString(),
                    CsvEscape(judge),
                    CsvEscape(side),
                    delta.ToString(),
                    newValue.ToString(),
                    CsvEscape(action));
                _writer.WriteLine(line);
                _writer.Flush();
            }
            catch
            {
                // Журнал не должен ломать приложение
            }
        }

        public void LogCounter(string redName, string blueName, int round,
                               int counterIdx, string side, int delta, int newValue, string action)
        {
            string counterNames = counterIdx switch
            {
                0 => "Strike",
                1 => "Note",
                2 => "Warning",
                _ => "Counter" + counterIdx
            };
            Log(redName, blueName, round, counterNames, side, delta, newValue, action);
        }

        public void Flush()
        {
            try { _writer?.Flush(); } catch { }
        }

        public void Close()
        {
            try { _writer?.Flush(); _writer?.Close(); } catch { }
            _writer = null;
        }

        private static string CsvEscape(string value)
        {
            if (string.IsNullOrEmpty(value)) return "null";
            if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
            {
                return "\"" + value.Replace("\"", "\"\"") + "\"";
            }
            return value;
        }
    }
}
