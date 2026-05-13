using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Plunt.Interpreter.Actions;

namespace Plunt.Interpreter.Core
{
    /// <summary>
    /// Ручной парсер языка Botka с поддержкой условий и циклов.
    /// Поддерживает русские и английские ключевые слова, директивы @start/@end и @начало/@конец.
    /// </summary>
    public class BotkaManualParser
    {
        private readonly List<BotAction> _actions = new List<BotAction>();
        private string[] _lines;
        private int _currentLine;
        private bool _programEnded;
        private readonly Stack<LoopCondition> _loopStack = new Stack<LoopCondition>();

        private class LoopCondition
        {
            public int StartIndex { get; set; }
            public int RepeatCount { get; set; }
            public int CurrentIteration { get; set; }
            public string ConditionType { get; set; } // "for", "while", "if"
            public string ConditionInstance { get; set; } // "coin", "obj", "space"
            public bool IsNegated { get; set; }
        }

        public List<BotAction> Parse(string sourceCode)
        {
            _actions.Clear();
            _programEnded = false;
            _lines = SplitLines(sourceCode);
            _currentLine = 0;

            while (_currentLine < _lines.Length && !_programEnded)
            {
                string line = _lines[_currentLine].Trim();
                int lineNum = _currentLine + 1;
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

                // Обработка if-условий
                if (IsIfStatement(line))
                {
                    ProcessIfStatement(line, lineNum);
                    continue;
                }

                // Обработка циклов for (число { ... })
                if (IsForStatementStart(line))
                {
                    ProcessForStatement(line, lineNum);
                    continue;
                }

                // Обработка циклов while
                if (IsWhileStatementStart(line))
                {
                    ProcessWhileStatement(line, lineNum);
                    continue;
                }

                // Обработка конца блока (закрытая скобка)
                if (IsBlockEnd(line))
                {
                    ProcessBlockEnd(lineNum);
                    continue;
                }

                // Обработка команд
                ProcessCommand(line, lineNum);
            }

            return _actions;
        }

        private string[] SplitLines(string sourceCode)
        {
            // Разбиваем на строки, сохраняя пустые для корректных номеров строк
            return sourceCode.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.None);
        }

        private void ProcessDirective(string line)
        {
            string directive = line.ToLower();

            if (directive == "@start" || directive == "@начало")
            {
                // Просто пропускаем
            }
            else if (directive == "@end" || directive == "@конец")
            {
                _programEnded = true;
            }
        }

        private bool IsIfStatement(string line)
        {
            string trimmed = line.ToLower().Trim();
            return trimmed.StartsWith("если (") || trimmed.StartsWith("if (");
        }

        private bool IsForStatementStart(string line)
        {
            // Проверяем формат: число {
            string trimmed = line.Trim();
            Match match = Regex.Match(trimmed, @"^(\d+)\s*\{");
            return match.Success;
        }

        private bool IsWhileStatementStart(string line)
        {
            string trimmed = line.ToLower().Trim();
            return trimmed.StartsWith("пока (") || trimmed.StartsWith("while (");
        }

        private bool IsBlockEnd(string line)
        {
            return line.Trim() == "}" || line.Trim() == "}";
        }

        private void ProcessIfStatement(string line, int lineNumber)
        {
            // Парсим условие: если (не монета) или if (not coin)
            Match match = Regex.Match(line.ToLower(), @"(если|if)\s*\(\s*(не\s+|not\s+)?(монета|coin|объект|obj|пусто|space)\s*\)");
            
            if (!match.Success)
                return;

            bool isNegated = match.Groups[2].Success;
            string instanceType = match.Groups[3].Value;

            // Сохраняем текущий индекс действий
            int startIndex = _actions.Count;

            // Создаем метку для условия (будет заполнена позже)
            var conditionAction = BotAction.IfCondition(
                instanceType,
                isNegated,
                startIndex,
                lineNumber - 1,
                0
            );
            _actions.Add(conditionAction);

            // Сохраняем контекст цикла для обработки блока
            _loopStack.Push(new LoopCondition
            {
                StartIndex = startIndex,
                ConditionType = "if",
                ConditionInstance = instanceType,
                IsNegated = isNegated
            });
        }

        private void ProcessForStatement(string line, int lineNumber)
        {
            // Парсим: число {
            Match match = Regex.Match(line.Trim(), @"^(\d+)\s*\{");
            
            if (!match.Success)
                return;

            if (!int.TryParse(match.Groups[1].Value, out int count) || count <= 0)
                return;

            int startIndex = _actions.Count;

            // Добавляем метку начала цикла
            _actions.Add(BotAction.LoopStart(count, lineNumber - 1, 0));

            _loopStack.Push(new LoopCondition
            {
                StartIndex = startIndex,
                RepeatCount = count,
                CurrentIteration = 0,
                ConditionType = "for"
            });
        }

        private void ProcessWhileStatement(string line, int lineNumber)
        {
            // Парсим условие: пока (монета) или while (coin)
            Match match = Regex.Match(line.ToLower(), @"(пока|while)\s*\(\s*(не\s+|not\s+)?(монета|coin|объект|obj|пусто|space)\s*\)");
            
            if (!match.Success)
                return;

            bool isNegated = match.Groups[2].Success;
            string instanceType = match.Groups[3].Value;

            int startIndex = _actions.Count;

            // Добавляем метку начала цикла while
            _actions.Add(BotAction.LoopStart(0, lineNumber - 1, 0));

            _loopStack.Push(new LoopCondition
            {
                StartIndex = startIndex,
                ConditionType = "while",
                ConditionInstance = instanceType,
                IsNegated = isNegated
            });
        }

        private void ProcessBlockEnd(int lineNumber)
        {
            if (_loopStack.Count == 0)
                return;

            var loopContext = _loopStack.Pop();

            int endIndex = _actions.Count;

            switch (loopContext.ConditionType)
            {
                case "if":
                    // Добавляем метку конца if
                    _actions.Add(BotAction.IfEnd(loopContext.StartIndex, lineNumber - 1, 0));
                    break;

                case "for":
                    // Добавляем метку конца цикла for с информацией о повторении
                    _actions.Add(BotAction.LoopEnd(loopContext.StartIndex, loopContext.RepeatCount, lineNumber - 1, 0));
                    break;

                case "while":
                    // Добавляем метку конца цикла while
                    _actions.Add(BotAction.LoopEndWhile(loopContext.StartIndex, loopContext.ConditionInstance, loopContext.IsNegated, lineNumber - 1, 0));
                    break;
            }
        }

        private void ProcessCommand(string line, int lineNumber)
        {
            string[] parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
                return;

            string command = parts[0].ToLower();
            int magnitude = 0;

            if (parts.Length > 1 && int.TryParse(parts[1], out int parsedValue))
            {
                magnitude = parsedValue;
            }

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