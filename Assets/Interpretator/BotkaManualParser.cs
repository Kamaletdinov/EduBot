using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Plunt.Interpreter.Actions;

namespace Plunt.Interpreter.Core
{
    /// <summary>
    /// Fallback line-by-line parser for the Botka language.
    /// Supports all grammar constructs: if/else-if/else, while, for, action statements,
    /// bilingual keywords, comments, and produces ParseError actions for invalid code.
    /// </summary>
    public class BotkaManualParser
    {
        private readonly List<BotAction> _actions = new List<BotAction>();
        private string[] _lines = Array.Empty<string>();
        private int _currentLine;
        private bool _programEnded;
        private readonly Stack<BlockContext> _blockStack = new Stack<BlockContext>();

        public bool HasErrors { get; private set; }
        public string Error { get; private set; } = string.Empty;

        // Tracks a pending open block (if / else / for / while).
        private class BlockContext
        {
            // Index in _actions of the IfCondition or WhileLoopStart or LoopStart action.
            public int ActionIndex { get; set; }
            // For else/else-if chains: all Jump actions that need to be patched to the final end.
            public List<int> PendingJumps { get; set; } = new List<int>();
            public string Kind { get; set; } = ""; // "if" | "else" | "for" | "while"
            public int RepeatCount { get; set; }
            public string ConditionInstance { get; set; } = "";
            public bool IsNegated { get; set; }
        }

        public List<BotAction> Parse(string sourceCode)
        {
            _actions.Clear();
            HasErrors = false;
            Error = string.Empty;
            _programEnded = false;
            _lines = sourceCode.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.None);
            _currentLine = 0;

            bool inBlockComment = false;

            while (_currentLine < _lines.Length && !_programEnded)
            {
                string rawLine = _lines[_currentLine];
                int lineNum = _currentLine + 1; // 1-based for error messages
                _currentLine++;

                string line = rawLine.Trim();

                // ---- Multi-line block comment handling ----
                if (inBlockComment)
                {
                    int endIdx = line.IndexOf("*/");
                    if (endIdx >= 0)
                    {
                        inBlockComment = false;
                        line = line.Substring(endIdx + 2).Trim();
                        if (string.IsNullOrEmpty(line)) continue;
                    }
                    else
                    {
                        continue;
                    }
                }

                // Remove inline block comment (same line: /* ... */)
                while (line.Contains("/*"))
                {
                    int bStart = line.IndexOf("/*");
                    int bEnd = line.IndexOf("*/", bStart + 2);
                    if (bEnd >= 0)
                        line = (line.Substring(0, bStart) + line.Substring(bEnd + 2)).Trim();
                    else
                    {
                        inBlockComment = true;
                        line = line.Substring(0, bStart).Trim();
                        break;
                    }
                }

                // Remove single-line comment
                int slComment = line.IndexOf("//");
                if (slComment >= 0)
                    line = line.Substring(0, slComment).Trim();

                if (string.IsNullOrEmpty(line)) continue;

                // Strip trailing semicolon (empty statement ';' is a no-op)
                if (line == ";") continue;
                if (line.EndsWith(";"))
                    line = line.Substring(0, line.Length - 1).Trim();

                if (string.IsNullOrEmpty(line)) continue;

                // ---- Directives ----
                if (line.StartsWith("@"))
                {
                    string dir = line.ToLower();
                    if (dir == "@end" || dir == "@конец")
                        _programEnded = true;
                    // @start / @начало are silently skipped
                    continue;
                }

                // ---- Closing brace (may be followed by else/else-if on same line) ----
                if (line.StartsWith("}"))
                {
                    string afterBrace = line.Substring(1).Trim();
                    string afterLower = afterBrace.ToLower();

                    if (IsElseIf(afterLower))
                    {
                        // "} else if(cond) {" — ProcessElseIf handles closing the previous block.
                        ProcessElseIf(afterBrace, afterLower, lineNum);
                    }
                    else if (IsElse(afterLower))
                    {
                        // "} else {" — ProcessElse handles closing the previous block.
                        ProcessElse(lineNum);
                    }
                    else
                    {
                        ProcessBlockEnd(lineNum);
                    }
                    continue;
                }

                string lineLower = line.ToLower();

                // ---- else if ----
                if (IsElseIf(lineLower))
                {
                    ProcessElseIf(line, lineLower, lineNum);
                    continue;
                }

                // ---- else ----
                if (IsElse(lineLower))
                {
                    ProcessElse(lineNum);
                    continue;
                }

                // ---- if ----
                if (IsIf(lineLower))
                {
                    ProcessIf(line, lineLower, lineNum);
                    continue;
                }

                // ---- while ----
                if (IsWhile(lineLower))
                {
                    ProcessWhile(line, lineLower, lineNum);
                    continue;
                }

                // ---- for ----
                if (IsFor(lineLower))
                {
                    ProcessFor(line, lineNum);
                    continue;
                }

                // ---- action command ----
                ProcessCommand(line, lineNum);
            }

            // Unclosed blocks are errors.
            while (_blockStack.Count > 0)
            {
                var ctx = _blockStack.Pop();
                AddError($"Unclosed '{ctx.Kind}' block — missing closing '}}'", 0);
            }

            return _actions;
        }

        // ==================== Recognizers ====================

        private static bool IsIf(string lower) =>
            lower.StartsWith("if(") || lower.StartsWith("if (") ||
            lower.StartsWith("если(") || lower.StartsWith("если (");

        private static bool IsElseIf(string lower) =>
            lower.StartsWith("else if(") || lower.StartsWith("else if (") ||
            lower.StartsWith("иначе если(") || lower.StartsWith("иначе если (");

        private static bool IsElse(string lower) =>
            lower == "else" || lower == "else {" ||
            lower == "иначе" || lower == "иначе {";

        private static bool IsWhile(string lower) =>
            lower.StartsWith("while(") || lower.StartsWith("while (") ||
            lower.StartsWith("пока(") || lower.StartsWith("пока (");

        private static bool IsFor(string lower) =>
            Regex.IsMatch(lower, @"^(for|для)\s*\(\s*[+\-]?\d") ||
            Regex.IsMatch(lower, @"^\d+\s*\{");

        // ==================== Processors ====================

        private void ProcessIf(string line, string lineLower, int lineNum)
        {
            if (!TryParseCondition(lineLower, @"(if|если)\s*", out string instance, out bool negated))
            {
                AddError($"Invalid if-condition syntax on line {lineNum}: '{line}'", lineNum);
                return;
            }

            int condIdx = _actions.Count;
            _actions.Add(BotAction.IfCondition(instance, negated, -1, lineNum - 1, 0));

            _blockStack.Push(new BlockContext
            {
                ActionIndex = condIdx,
                Kind = "if",
                ConditionInstance = instance,
                IsNegated = negated
            });
        }

        private void ProcessElseIf(string line, string lineLower, int lineNum)
        {
            if (_blockStack.Count == 0 || _blockStack.Peek().Kind != "if")
            {
                AddError($"'else if' without matching 'if' on line {lineNum}", lineNum);
                return;
            }

            if (!TryParseCondition(lineLower, @"(else if|иначе если)\s*", out string instance, out bool negated))
            {
                AddError($"Invalid else-if condition on line {lineNum}: '{line}'", lineNum);
                return;
            }

            var prev = _blockStack.Pop();

            // Jump that skips this else-if (and everything after) after executing the previous block.
            int jumpIdx = _actions.Count;
            _actions.Add(BotAction.Jump(-1, lineNum - 1, 0));

            // Previous IfCondition's false-jump goes to start of this else-if condition.
            _actions[prev.ActionIndex].TargetIndex = _actions.Count;

            // Inherit all pending jumps from chain so far.
            var pendingJumps = new List<int>(prev.PendingJumps) { jumpIdx };

            int condIdx = _actions.Count;
            _actions.Add(BotAction.IfCondition(instance, negated, -1, lineNum - 1, 0));

            _blockStack.Push(new BlockContext
            {
                ActionIndex = condIdx,
                Kind = "if",
                PendingJumps = pendingJumps,
                ConditionInstance = instance,
                IsNegated = negated
            });
        }

        private void ProcessElse(int lineNum)
        {
            if (_blockStack.Count == 0 || _blockStack.Peek().Kind != "if")
            {
                AddError($"'else' without matching 'if' on line {lineNum}", lineNum);
                return;
            }

            var prev = _blockStack.Pop();

            // Jump that skips else block after executing the if/else-if block.
            int jumpIdx = _actions.Count;
            _actions.Add(BotAction.Jump(-1, lineNum - 1, 0));

            // Previous IfCondition's false-jump goes to first action of else block.
            _actions[prev.ActionIndex].TargetIndex = _actions.Count;

            var pendingJumps = new List<int>(prev.PendingJumps) { jumpIdx };

            _blockStack.Push(new BlockContext
            {
                ActionIndex = -1,
                Kind = "else",
                PendingJumps = pendingJumps
            });
        }

        private void ProcessWhile(string line, string lineLower, int lineNum)
        {
            if (!TryParseCondition(lineLower, @"(while|пока)\s*", out string instance, out bool negated))
            {
                AddError($"Invalid while-condition on line {lineNum}: '{line}'", lineNum);
                return;
            }

            int startIdx = _actions.Count;
            _actions.Add(BotAction.WhileLoopStart(instance, negated, -1, lineNum - 1, 0));

            _blockStack.Push(new BlockContext
            {
                ActionIndex = startIdx,
                Kind = "while",
                ConditionInstance = instance,
                IsNegated = negated
            });
        }

        private void ProcessFor(string line, int lineNum)
        {
            int count = 0;
            bool parsed = false;

            // New syntax: for(N times) { or для(N раз) {
            var m = Regex.Match(line, @"^(for|для)\s*\(\s*([+\-]?\d+)\s*(times|раз)\s*\)", RegexOptions.IgnoreCase);
            if (m.Success && int.TryParse(m.Groups[2].Value, out count))
                parsed = true;

            // Legacy syntax: N {
            if (!parsed)
            {
                var m2 = Regex.Match(line, @"^(\d+)\s*\{");
                if (m2.Success && int.TryParse(m2.Groups[1].Value, out count))
                    parsed = true;
            }

            if (!parsed)
            {
                AddError($"Cannot parse for-loop count on line {lineNum}: '{line}'", lineNum);
                return;
            }

            if (count <= 0)
            {
                AddError($"for loop requires a positive count (got {count}) on line {lineNum}", lineNum);
                return;
            }

            int startIdx = _actions.Count;
            _actions.Add(BotAction.LoopStart(count, lineNum - 1, 0));

            _blockStack.Push(new BlockContext
            {
                ActionIndex = startIdx,
                Kind = "for",
                RepeatCount = count
            });
        }

        private void ProcessBlockEnd(int lineNum)
        {
            if (_blockStack.Count == 0)
            {
                AddError($"Unexpected '}}' on line {lineNum} — no matching opening statement", lineNum);
                return;
            }

            var ctx = _blockStack.Pop();

            switch (ctx.Kind)
            {
                case "if":
                    // if block closed (no else follows) — patch IfCondition and all accumulated
                    // Jump actions from the else-if chain to jump past this point.
                    _actions[ctx.ActionIndex].TargetIndex = _actions.Count;
                    foreach (int jIdx in ctx.PendingJumps)
                        _actions[jIdx].TargetIndex = _actions.Count;
                    break;

                case "else":
                    // else block closed — patch all pending Jumps to jump here.
                    foreach (int jIdx in ctx.PendingJumps)
                        _actions[jIdx].TargetIndex = _actions.Count;
                    break;

                case "for":
                    _actions.Add(BotAction.LoopEnd(ctx.ActionIndex, ctx.RepeatCount, lineNum - 1, 0));
                    break;

                case "while":
                    _actions.Add(BotAction.LoopEndWhile(ctx.ActionIndex, ctx.ConditionInstance, ctx.IsNegated, lineNum - 1, 0));
                    // WhileLoopStart skip-target = first action after LoopEndWhile.
                    _actions[ctx.ActionIndex].TargetIndex = _actions.Count;
                    break;
            }
        }

        private void ProcessCommand(string line, int lineNum)
        {
            string[] parts = line.Split(new[] { ' ', '\t' }, 2, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return;

            string command = parts[0].ToLower();

            // Parse optional number argument.
            bool hasNumber = parts.Length > 1;
            int magnitude = 0;

            if (hasNumber)
            {
                string numStr = parts[1].Trim();

                if (!int.TryParse(numStr, out magnitude))
                {
                    // Decimal or out-of-range integer?
                    if (Regex.IsMatch(numStr, @"^[+\-]?[\d.]+$"))
                    {
                        AddError($"Invalid number '{numStr}' on line {lineNum}. Only integers in [-2147483648..2147483647] are supported.", lineNum);
                        return;
                    }
                    // Not numeric at all — treat as if no argument was given.
                    hasNumber = false;
                }
                else if (numStr == "-0" || numStr == "+0")
                {
                    AddError($"Invalid number '{numStr}' on line {lineNum}.", lineNum);
                    return;
                }
            }

            switch (command)
            {
                case "вперед":
                case "forward":
                {
                    int steps = hasNumber ? magnitude : 1;
                    // forward 0 is a documented no-op; don't add an action.
                    if (steps > 0)
                        _actions.Add(BotAction.Forward(steps, lineNum - 1, 0));
                    break;
                }

                case "назад":
                case "backwards":
                case "backward":
                {
                    int steps = hasNumber ? magnitude : 1;
                    if (steps > 0)
                        _actions.Add(BotAction.Backwards(steps, lineNum - 1, 0));
                    break;
                }

                case "вправо":
                case "right":
                    // Default: 90 degrees. Zero/negative emitted so the game handles it.
                    _actions.Add(BotAction.Right(hasNumber ? magnitude : 90, lineNum - 1, 0));
                    break;

                case "влево":
                case "left":
                    _actions.Add(BotAction.Left(hasNumber ? magnitude : 90, lineNum - 1, 0));
                    break;

                default:
                    // Unknown keyword — silently skip.
                    break;
            }
        }

        // ==================== Helpers ====================

        /// <summary>
        /// Parses a condition like ({} coin), ({not} coin), ({не} монета) from lineLower.
        /// keywordPattern should match the leading keyword, e.g. @"(if|если)\s*"
        /// </summary>
        private static bool TryParseCondition(string lineLower, string keywordPattern,
            out string instance, out bool negated)
        {
            instance = "";
            negated = false;

            // New syntax: keyword({[not|не]} instance)
            var m = Regex.Match(lineLower,
                keywordPattern + @"\(\s*\{\s*(not|не)?\s*\}\s*(монета|coin|объект|obj|пусто|space)\s*\)");
            if (m.Success)
            {
                negated = m.Groups[1].Success && !string.IsNullOrEmpty(m.Groups[1].Value);
                instance = m.Groups[2].Value;
                return true;
            }

            // Legacy syntax: keyword([not|не] instance)
            var m2 = Regex.Match(lineLower,
                keywordPattern + @"\(\s*(не\s+|not\s+)?(монета|coin|объект|obj|пусто|space)\s*\)");
            if (m2.Success)
            {
                negated = m2.Groups[1].Success && !string.IsNullOrEmpty(m2.Groups[1].Value);
                instance = m2.Groups[2].Value;
                return true;
            }

            return false;
        }

        private void AddError(string message, int lineNum)
        {
            HasErrors = true;
            if (string.IsNullOrEmpty(Error)) Error = message;
            _actions.Add(BotAction.ParseError(message, lineNum > 0 ? lineNum - 1 : 0, 0));
        }
    }
}
