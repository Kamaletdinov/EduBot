using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Plunt.Interpreter.Actions
{
    public enum ActionType
    {
        None, Forward, Backwards, Right, Left, EndProgram,
        IfCondition, IfEnd, IfElse, IfElseIf, IfElseEnd, LoopStart, LoopEnd, LoopEndWhile
    }

    public class BotAction
    {
        public ActionType Type { get; }
        public int Magnitude { get; }
        public string Description { get; }
        public int SourceLineNumber { get; }
        public int TargetIndex { get; }
        public string ConditionInstance { get; }
        public bool IsNegated { get; }
        public int RepeatCount { get; }

        public BotAction(ActionType type, int magnitude = 0, string description = null,
            int sourceLineNumber = -1, int targetIndex = -1, string conditionInstance = null,
            bool isNegated = false, int repeatCount = 0)
        {
            Type = type;
            Magnitude = magnitude;
            Description = description ?? type.ToString();
            SourceLineNumber = sourceLineNumber;
            TargetIndex = targetIndex;
            ConditionInstance = conditionInstance;
            IsNegated = isNegated;
            RepeatCount = repeatCount;
        }

        public static BotAction Forward(int steps, int line = -1) => new BotAction(ActionType.Forward, steps, "Forward " + steps, line);
        public static BotAction Backwards(int steps, int line = -1) => new BotAction(ActionType.Backwards, steps, "Back " + steps, line);
        public static BotAction Right(int deg, int line = -1) => new BotAction(ActionType.Right, deg, "Right " + deg, line);
        public static BotAction Left(int deg, int line = -1) => new BotAction(ActionType.Left, deg, "Left " + deg, line);
        public static BotAction EndProgram(int line = -1) => new BotAction(ActionType.EndProgram, 0, "End", line);
        public static BotAction IfCondition(string inst, bool neg, int idx, int line = -1) =>
            new BotAction(ActionType.IfCondition, 0, "If " + (neg ? "not " : "") + inst, line, idx, inst, neg);
        public static BotAction IfEnd(int idx, int line = -1) => new BotAction(ActionType.IfEnd, 0, "IfEnd", line, idx);
        public static BotAction IfElse(int idx, int line = -1) => new BotAction(ActionType.IfElse, 0, "Else", line, idx);
        public static BotAction IfElseIf(int idx, int line = -1) => new BotAction(ActionType.IfElseIf, 0, "ElseIf", line, idx);
        public static BotAction IfElseEnd(int idx, int line = -1) => new BotAction(ActionType.IfElseEnd, 0, "IfElseEnd", line, idx);
        public static BotAction LoopStart(int count, int line = -1) =>
            new BotAction(ActionType.LoopStart, count, "LoopStart " + count, line, repeatCount: count);
        public static BotAction LoopEnd(int idx, int count, int line = -1) =>
            new BotAction(ActionType.LoopEnd, count, "LoopEnd " + count, line, idx, repeatCount: count);
        public static BotAction LoopEndWhile(int idx, string inst, bool neg, int line = -1) =>
            new BotAction(ActionType.LoopEndWhile, 0, "WhileEnd " + inst, line, idx, inst, neg);
    }
}

namespace Plunt.Interpreter.Core
{
    public interface ISensorProvider
    {
        bool IsCoinInFront();
        bool IsObjectInFront();
        bool IsSpaceInFront();
    }

    public class MockSensorProvider : ISensorProvider
    {
        public bool HasCoin { get; set; } = false;
        public bool HasObject { get; set; } = false;
        public bool HasSpace { get; set; } = true;

        public bool IsCoinInFront() => HasCoin;
        public bool IsObjectInFront() => HasObject;
        public bool IsSpaceInFront() => HasSpace;
    }

    public class BotkaManualParser
    {
        private readonly List<Plunt.Interpreter.Actions.BotAction> _actions = new List<Plunt.Interpreter.Actions.BotAction>();
        private string[] _lines;
        private int _currentLine;
        private bool _programEnded;
        private readonly Stack<LoopCondition> _loopStack = new Stack<LoopCondition>();

        private class LoopCondition
        {
            public int StartIndex { get; set; }
            public int RepeatCount { get; set; }
            public int CurrentIteration { get; set; }
            public string ConditionType { get; set; }
            public string ConditionInstance { get; set; }
            public bool IsNegated { get; set; }
        }

        public List<Plunt.Interpreter.Actions.BotAction> Parse(string sourceCode)
        {
            _actions.Clear();
            _programEnded = false;
            _lines = sourceCode.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.None);
            _currentLine = 0;

            while (_currentLine < _lines.Length && !_programEnded)
            {
                string line = _lines[_currentLine].Trim();
                int lineNum = _currentLine + 1;
                _currentLine++;

                if (string.IsNullOrEmpty(line) || line.StartsWith("//")) continue;
                if (line.EndsWith(";")) line = line.Substring(0, line.Length - 1).Trim();

                if (line.StartsWith("@")) { ProcessDirective(line); continue; }
                if (IsIfStatement(line)) { ProcessIfStatement(line, lineNum); continue; }
                if (IsForStatementStart(line)) { ProcessForStatement(line, lineNum); continue; }
                if (IsWhileStatementStart(line)) { ProcessWhileStatement(line, lineNum); continue; }
                if (IsBlockEnd(line)) { ProcessBlockEnd(lineNum); continue; }

                ProcessCommand(line, lineNum);
            }
            return _actions;
        }

        private void ProcessDirective(string line)
        {
            string d = line.ToLower();
            if (d == "@end" || d == "@конец") _programEnded = true;
        }

        private bool IsIfStatement(string line)
        {
            string lower = line.ToLower().Trim();
            return lower.StartsWith("если (") || lower.StartsWith("if (") ||
                   lower.StartsWith("если({") || lower.StartsWith("if({") ||
                   lower.StartsWith("else if (") || lower.StartsWith("иначе если (") ||
                   lower.StartsWith("else if({") || lower.StartsWith("иначе если({");
        }

        private bool IsForStatementStart(string line)
        {
            string trimmed = line.Trim();
            if (Regex.IsMatch(trimmed, @"^(\d+)\s*\{")) return true;
            if (Regex.IsMatch(trimmed.ToLower(), @"^(for|для)\s*\(\s*\d+\s*(times|раз)\s*\)\s*\{")) return true;
            return false;
        }

        private bool IsWhileStatementStart(string line)
        {
            string trimmed = line.ToLower().Trim();
            return trimmed.StartsWith("пока (") || trimmed.StartsWith("while (");
        }

        private bool IsBlockEnd(string line) => line.Trim() == "}";

        private void ProcessIfStatement(string line, int lineNumber)
        {
            Match m = Regex.Match(line.ToLower(), @"(если|if)\s*\(\s*\{\s*(not|не)?\s*\}\s*(монета|coin|объект|obj|пусто|space)\s*\)");
            if (!m.Success)
            {
                m = Regex.Match(line.ToLower(), @"(если|if)\s*\(\s*(не\s+|not\s+)?(монета|coin|объект|obj|пусто|space)\s*\)");
            }
            if (!m.Success) return;
            
            bool neg = m.Groups[2].Success;
            string inst = m.Groups[3].Value;
            int idx = _actions.Count;
            _actions.Add(Plunt.Interpreter.Actions.BotAction.IfCondition(inst, neg, idx, lineNumber - 1));
            _loopStack.Push(new LoopCondition { StartIndex = idx, ConditionType = "if", ConditionInstance = inst, IsNegated = neg });
        }

        private void ProcessForStatement(string line, int lineNumber)
        {
            int count = 0;
            Match m = Regex.Match(line.Trim(), @"^(\d+)\s*\{");
            if (m.Success)
            {
                if (!int.TryParse(m.Groups[1].Value, out count) || count <= 0) return;
            }
            else
            {
                m = Regex.Match(line.Trim().ToLower(), @"^(for|для)\s*\(\s*(\d+)\s*(times|раз)\s*\)\s*\{");
                if (!m.Success) return;
                if (!int.TryParse(m.Groups[2].Value, out count) || count <= 0) return;
            }
            
            int idx = _actions.Count;
            _actions.Add(Plunt.Interpreter.Actions.BotAction.LoopStart(count, lineNumber - 1));
            _loopStack.Push(new LoopCondition { StartIndex = idx, RepeatCount = count, CurrentIteration = 0, ConditionType = "for" });
        }

        private void ProcessWhileStatement(string line, int lineNumber)
        {
            Match m = Regex.Match(line.ToLower(), @"(пока|while)\s*\(\s*(не\s+|not\s+)?(монета|coin|объект|obj|пусто|space)\s*\)");
            if (!m.Success) return;
            bool neg = m.Groups[2].Success;
            string inst = m.Groups[3].Value;
            int idx = _actions.Count;
            _actions.Add(Plunt.Interpreter.Actions.BotAction.LoopStart(0, lineNumber - 1));
            _loopStack.Push(new LoopCondition { StartIndex = idx, ConditionType = "while", ConditionInstance = inst, IsNegated = neg });
        }

        private void ProcessBlockEnd(int lineNumber)
        {
            if (_loopStack.Count == 0) return;
            var ctx = _loopStack.Pop();
            switch (ctx.ConditionType)
            {
                case "if": _actions.Add(Plunt.Interpreter.Actions.BotAction.IfEnd(ctx.StartIndex, lineNumber - 1)); break;
                case "for": _actions.Add(Plunt.Interpreter.Actions.BotAction.LoopEnd(ctx.StartIndex, ctx.RepeatCount, lineNumber - 1)); break;
                case "while": _actions.Add(Plunt.Interpreter.Actions.BotAction.LoopEndWhile(ctx.StartIndex, ctx.ConditionInstance, ctx.IsNegated, lineNumber - 1)); break;
            }
        }

        private void ProcessCommand(string line, int lineNumber)
        {
            string[] p = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (p.Length == 0) return;
            string cmd = p[0].ToLower();
            int mag = 0;
            if (p.Length > 1) int.TryParse(p[1], out mag);

            if (cmd == "вперед" || cmd == "forward")
            {
                int steps = p.Length > 1 ? mag : 1;
                if (steps > 0) _actions.Add(Plunt.Interpreter.Actions.BotAction.Forward(steps, lineNumber - 1));
            }
            else if (cmd == "назад" || cmd == "backward" || cmd == "backwards")
            {
                int steps = p.Length > 1 ? mag : 1;
                if (steps > 0) _actions.Add(Plunt.Interpreter.Actions.BotAction.Backwards(steps, lineNumber - 1));
            }
            else if (cmd == "вправо" || cmd == "right")
            {
                int deg = p.Length > 1 ? mag : 90;
                _actions.Add(Plunt.Interpreter.Actions.BotAction.Right(deg, lineNumber - 1));
            }
            else if (cmd == "влево" || cmd == "left")
            {
                int deg = p.Length > 1 ? mag : 90;
                _actions.Add(Plunt.Interpreter.Actions.BotAction.Left(deg, lineNumber - 1));
            }
        }
    }

    public class SimpleInterpreter
    {
        private readonly List<Plunt.Interpreter.Actions.BotAction> _actions;
        private readonly ISensorProvider _sensor;
        private int _idx;
        private readonly Stack<LoopCtx> _stack = new Stack<LoopCtx>();

        private class LoopCtx { public int Start; public int Count; public int Iter; public string Inst; public bool Neg; public bool While; }

        public SimpleInterpreter(ISensorProvider sensor) { _sensor = sensor; _actions = new List<Plunt.Interpreter.Actions.BotAction>(); }

        public void Load(string code) { _actions.Clear(); _actions.AddRange(new BotkaManualParser().Parse(code)); _idx = 0; _stack.Clear(); }

        public List<Plunt.Interpreter.Actions.BotAction> Run()
        {
            var result = new List<Plunt.Interpreter.Actions.BotAction>();
            _idx = 0; _stack.Clear();
            int max = 1000;

            while (_idx < _actions.Count && result.Count < max)
            {
                var a = _actions[_idx];
                _idx++;

                switch (a.Type)
                {
                    case Plunt.Interpreter.Actions.ActionType.IfCondition:
                        if (!Eval(a))
                        {
                            int d = 1;
                            while (_idx < _actions.Count && d > 0)
                            {
                                if (_actions[_idx].Type == Plunt.Interpreter.Actions.ActionType.IfCondition) d++;
                                else if (_actions[_idx].Type == Plunt.Interpreter.Actions.ActionType.IfEnd || 
                                         _actions[_idx].Type == Plunt.Interpreter.Actions.ActionType.IfElseEnd) d--;
                                _idx++;
                            }
                        }
                        break;
                    case Plunt.Interpreter.Actions.ActionType.IfEnd:
                    case Plunt.Interpreter.Actions.ActionType.IfElse:
                    case Plunt.Interpreter.Actions.ActionType.IfElseIf:
                    case Plunt.Interpreter.Actions.ActionType.IfElseEnd:
                        break;
                    case Plunt.Interpreter.Actions.ActionType.LoopStart:
                        _stack.Push(new LoopCtx { Start = _idx, Count = a.RepeatCount, Iter = 0, Inst = a.ConditionInstance, Neg = a.IsNegated, While = a.RepeatCount == 0 });
                        break;
                    case Plunt.Interpreter.Actions.ActionType.LoopEnd:
                        var l = _stack.Pop();
                        l.Iter++;
                        if (l.While)
                        {
                            if (EvalWhile(a)) { _stack.Push(l); }
                        }
                        else if (l.Iter < l.Count)
                        {
                            _stack.Push(l);
                            _idx = l.Start;
                        }
                        break;
                    case Plunt.Interpreter.Actions.ActionType.LoopEndWhile:
                        var w = _stack.Pop();
                        if (EvalWhile(a)) { _stack.Push(w); _idx = w.Start; }
                        break;
                    default:
                        result.Add(a);
                        break;
                }
            }
            return result;
        }

        private bool Eval(Plunt.Interpreter.Actions.BotAction a)
        {
            bool r = false;
            string inst = a.ConditionInstance.ToLower();
            if (inst == "coin" || inst == "монета") r = _sensor.IsCoinInFront();
            else if (inst == "obj" || inst == "объект") r = _sensor.IsObjectInFront();
            else if (inst == "space" || inst == "пусто") r = _sensor.IsSpaceInFront();
            return a.IsNegated ? !r : r;
        }

        private bool EvalWhile(Plunt.Interpreter.Actions.BotAction a) => Eval(a);
    }
}

class Program
{
    static void Main()
    {
        Console.WriteLine("=== Botka Interpreter Tests ===\n");

        // Test 1: For loop
        Console.WriteLine("Test 1: For loop (3 times)");
        var s1 = new Plunt.Interpreter.Core.MockSensorProvider();
        var i1 = new Plunt.Interpreter.Core.SimpleInterpreter(s1);
        i1.Load("@start\r\n3 {\r\nвперед 1\r\n}\r\n@end");
        var r1 = i1.Run();
        Console.WriteLine("  Result: " + r1.Count + " actions - " + (r1.Count == 3 ? "PASS" : "FAIL"));

        // Test 2: If coin
        Console.WriteLine("Test 2: If coin (present)");
        var s2 = new Plunt.Interpreter.Core.MockSensorProvider { HasCoin = true };
        var i2 = new Plunt.Interpreter.Core.SimpleInterpreter(s2);
        i2.Load("@start\r\nесли (монета) {\r\nвперед 5\r\n}\r\n@end");
        var r2 = i2.Run();
        int mag2 = r2.Count > 0 ? r2[0].Magnitude : -1;
        Console.WriteLine("  Result: " + r2.Count + " actions, mag=" + mag2 + " - " + (r2.Count == 1 && r2[0].Magnitude == 5 ? "PASS" : "FAIL"));

        // Test 3: If not coin
        Console.WriteLine("Test 3: If not coin (absent)");
        var s3 = new Plunt.Interpreter.Core.MockSensorProvider { HasCoin = false };
        var i3 = new Plunt.Interpreter.Core.SimpleInterpreter(s3);
        i3.Load("@start\r\nесли (не монета) {\r\nвперед 3\r\n}\r\n@end");
        var r3 = i3.Run();
        int mag3 = r3.Count > 0 ? r3[0].Magnitude : -1;
        Console.WriteLine("  Result: " + r3.Count + " actions, mag=" + mag3 + " - " + (r3.Count == 1 && r3[0].Magnitude == 3 ? "PASS" : "FAIL"));

        // Test 4: Nested loops
        Console.WriteLine("Test 4: Nested loops (2 * 3 = 6)");
        var s4 = new Plunt.Interpreter.Core.MockSensorProvider();
        var i4 = new Plunt.Interpreter.Core.SimpleInterpreter(s4);
        i4.Load("@start\r\n2 {\r\n3 {\r\nвперед 1\r\n}\r\n}\r\n@end");
        var r4 = i4.Run();
        Console.WriteLine("  Result: " + r4.Count + " actions - " + (r4.Count == 6 ? "PASS" : "FAIL"));

        // Test 5: English keywords
        Console.WriteLine("Test 5: English keywords (if not coin)");
        var s5 = new Plunt.Interpreter.Core.MockSensorProvider { HasCoin = false };
        var i5 = new Plunt.Interpreter.Core.SimpleInterpreter(s5);
        i5.Load("@start\r\nif (not coin) {\r\nforward 7\r\n}\r\n@end");
        var r5 = i5.Run();
        int mag5 = r5.Count > 0 ? r5[0].Magnitude : -1;
        Console.WriteLine("  Result: " + r5.Count + " actions, mag=" + mag5 + " - " + (r5.Count == 1 && r5[0].Magnitude == 7 ? "PASS" : "FAIL"));

        // Test 6: For with times keyword
        Console.WriteLine("Test 6: For with times keyword");
        var s6 = new Plunt.Interpreter.Core.MockSensorProvider();
        var i6 = new Plunt.Interpreter.Core.SimpleInterpreter(s6);
        i6.Load("@start\r\nfor(4 times) {\r\nвперед 1\r\n}\r\n@end");
        var r6 = i6.Run();
        Console.WriteLine("  Result: " + r6.Count + " actions - " + (r6.Count == 4 ? "PASS" : "FAIL"));

        Console.WriteLine("\n=== All tests completed ===");
    }
}
