using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Plunt.Interpreter.Actions;

namespace Plunt.Interpreter.Core
{
    /// <summary>
    /// Ручной парсер языка Botka как временное решение для обхода проблем с Tree-sitter грамматикой.
    /// Поддерживает русские и английские ключевые слова, директивы @start/@end и @начало/@конец.
    /// </summary>
    public class BotkaManualParser
    {
        private readonly List<BotAction> _actions = new List<BotAction>();
        private string[] _lines;
        private int _currentLine;
        private bool _programEnded;

        public List<BotAction> Parse(string sourceCode)
        {
            _actions.Clear();
            _programEnded = false;
            _lines = sourceCode.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            _currentLine = 0;

            while (_currentLine < _lines.Length && !_programEnded)
            {
                string line = _lines[_currentLine].Trim();
                _currentLine++;

                // Пропускаем пустые строки и комментарии
                if (string.IsNullOrEmpty(line) || line.StartsWith("//"))
                    continue;

                // Удаляем точку с запятой в конце
                if (line.EndsWith(";"))
                    line = line.Substring(0, line.Length - 1).Trim();

                // Обработка директив
                if (line.StartsWith("@"))
                {
                    ProcessDirective(line);
                    continue;
                }

                // Обработка команд
                ProcessCommand(line, _currentLine);
            }

            return _actions;
        }

        private void ProcessDirective(string line)
        {
            string directive = line.ToLower();

            // Английские директивы
            if (directive == "@start" || directive == "@начало")
            {
                // Просто пропускаем
            }
            else if (directive == "@end" || directive == "@конец")
            {
                _programEnded = true;
            }
            // Можно добавить поддержку других директив в будущем
        }

        private void ProcessCommand(string line, int lineNumber)
        {
            string[] parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
                return;

            string command = parts[0].ToLower();
            int magnitude = 0;

            // Пытаемся распарсить число
            if (parts.Length > 1 && int.TryParse(parts[1], out int parsedValue))
            {
                magnitude = parsedValue;
            }

            // Обработка команд движения
            switch (command)
            {
                case "вперед" or "forward":
                    int steps = parts.Length > 1 ? magnitude : 1;
                    if (steps > 0)
                        _actions.Add(BotAction.Forward(steps, lineNumber - 1, 0));
                    break;

                case "назад" or "backward" or "backwards":
                    int backSteps = parts.Length > 1 ? magnitude : 1;
                    if (backSteps > 0)
                        _actions.Add(BotAction.Backwards(backSteps, lineNumber - 1, 0));
                    break;

                case "вправо" or "right":
                    int rightDegrees = parts.Length > 1 ? magnitude : 90;
                    _actions.Add(BotAction.Right(rightDegrees, lineNumber - 1, 0));
                    break;

                case "влево" or "left":
                    int leftDegrees = parts.Length > 1 ? magnitude : 90;
                    _actions.Add(BotAction.Left(leftDegrees, lineNumber - 1, 0));
                    break;
            }
        }

        public bool HasErrors { get; private set; }
        public string Error { get; private set; }
    }
}
