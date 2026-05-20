using System;
using System.Collections.Generic;
using Plunt.Interpreter.Actions;
using Plunt.Interpreter.Bindings;
using Plunt.Interpreter.Sensors;

namespace Plunt.Interpreter.Core
{
    public class BotkaInterpreter : IDisposable
    {
        private readonly TreeSitterBinding _binding;
        private readonly ISensorProvider _sensorProvider;
        private readonly List<BotAction> _actionQueue;
        private readonly Stack<LoopExecutionContext> _loopStack;
        private int _currentActionIndex;
        private bool _isProgramEnded;
        private int _currentLineNumber;
        private int _currentColumn;
        private string _sourceCode;
        private bool _shouldStopParsing;

        private TreeSitterNode? _currentStatementNode;

        public BotkaInterpreter(ISensorProvider? sensorProvider = null)
        {
            _binding = new TreeSitterBinding();
            _sensorProvider = sensorProvider ?? new MockSensorProvider();
            _actionQueue = new List<BotAction>();
            _loopStack = new Stack<LoopExecutionContext>();
            _currentActionIndex = 0;
            _isProgramEnded = false;
            _currentLineNumber = 0;
            _currentColumn = 0;
            _sourceCode = string.Empty;
        }

        public int CurrentLineNumber => _currentLineNumber + 1;
        public int CurrentColumn => _currentColumn + 1;
        public TreeSitterNode? CurrentStatementNode => _currentStatementNode;
        public bool IsProgramEnded => _isProgramEnded;
        public int CurrentStep => _currentActionIndex;
        public int TotalActions => _actionQueue.Count;
        public int RemainingActions => _actionQueue.Count - _currentActionIndex;

        public void LoadSourceCode(string sourceCode)
        {
            _sourceCode = sourceCode;
            _actionQueue.Clear();
            _isProgramEnded = false;
            _loopStack.Clear();
            _currentActionIndex = 0;
            _shouldStopParsing = false;

            // Try Tree-sitter first
            try
            {
                var tree = _binding.Parse(sourceCode);
                if (!tree.HasErrors)
                {
                    ProcessProgramNode(tree.RootNode);
                    _currentActionIndex = 0;
                    return;
                }
            }
            catch (Exception)
            {
                // Fall through to manual parser
            }

            // Fallback: manual parser
            var manualParser = new BotkaManualParser();
            var actions = manualParser.Parse(sourceCode);
            _actionQueue.AddRange(actions);
            _currentActionIndex = 0;
        }

        // ==================== Runtime execution ====================

        public BotAction Next()
        {
            if (_isProgramEnded || _currentActionIndex >= _actionQueue.Count)
            {
                _isProgramEnded = true;
                return BotAction.EndProgram(_currentLineNumber, _currentColumn);
            }

            var action = _actionQueue[_currentActionIndex];
            _currentLineNumber = action.SourceLineNumber;
            _currentColumn = action.SourceColumn;

            switch (action.Type)
            {
                case ActionType.IfCondition:
                    return HandleIfCondition(action);

                case ActionType.Jump:
                    _currentActionIndex = action.TargetIndex >= 0 ? action.TargetIndex : _actionQueue.Count;
                    return Next();

                case ActionType.WhileLoopStart:
                    return HandleWhileLoopStart(action);

                case ActionType.LoopStart:
                    return HandleLoopStart(action);

                case ActionType.LoopEnd:
                    return HandleLoopEnd(action);

                case ActionType.LoopEndWhile:
                    return HandleLoopEndWhile(action);

                case ActionType.ParseError:
                    _isProgramEnded = true;
                    return action;

                // Legacy no-ops
                case ActionType.IfEnd:
                case ActionType.IfElse:
                case ActionType.IfElseIf:
                case ActionType.IfElseEnd:
                    _currentActionIndex++;
                    return Next();

                default:
                    _currentActionIndex++;
                    return action;
            }
        }

        private BotAction HandleIfCondition(BotAction action)
        {
            bool conditionMet = EvaluateCondition(action);
            _currentActionIndex++;

            if (!conditionMet && action.TargetIndex >= 0)
                _currentActionIndex = action.TargetIndex;

            return Next();
        }

        private BotAction HandleWhileLoopStart(BotAction action)
        {
            // Pre-check: if condition is false, skip entire loop body.
            bool conditionMet = EvaluateCondition(action);
            if (!conditionMet)
            {
                _currentActionIndex = action.TargetIndex >= 0 ? action.TargetIndex : _actionQueue.Count;
                return Next();
            }

            _loopStack.Push(new LoopExecutionContext
            {
                StartIndex = _currentActionIndex,
                IsWhileLoop = true,
                ConditionInstance = action.ConditionInstance,
                IsNegated = action.IsNegated
            });
            _currentActionIndex++;
            return Next();
        }

        private BotAction HandleLoopStart(BotAction action)
        {
            // Push for-loop context only on first entry.
            if (_loopStack.Count == 0 || _loopStack.Peek().StartIndex != _currentActionIndex)
            {
                _loopStack.Push(new LoopExecutionContext
                {
                    StartIndex = _currentActionIndex,
                    RepeatCount = action.RepeatCount,
                    CurrentIteration = 0,
                    IsWhileLoop = false
                });
            }
            _currentActionIndex++;
            return Next();
        }

        private BotAction HandleLoopEnd(BotAction action)
        {
            if (_loopStack.Count == 0)
            {
                _currentActionIndex++;
                return Next();
            }

            var ctx = _loopStack.Peek();
            ctx.CurrentIteration++;

            if (ctx.CurrentIteration < ctx.RepeatCount)
            {
                _currentActionIndex = ctx.StartIndex + 1; // back to first body action
            }
            else
            {
                _loopStack.Pop();
                _currentActionIndex++;
            }
            return Next();
        }

        private BotAction HandleLoopEndWhile(BotAction action)
        {
            if (_loopStack.Count == 0)
            {
                _currentActionIndex++;
                return Next();
            }

            var ctx = _loopStack.Peek();

            bool conditionMet;
            if (ctx.ConditionInstance != null)
                conditionMet = EvaluateConditionByParts(ctx.ConditionInstance, ctx.IsNegated);
            else
                conditionMet = EvaluateCondition(action); // legacy fallback

            if (conditionMet)
            {
                _currentActionIndex = ctx.StartIndex + 1; // back to first body action
            }
            else
            {
                _loopStack.Pop();
                _currentActionIndex++;
            }
            return Next();
        }

        // ==================== Condition evaluation ====================

        private bool EvaluateCondition(BotAction action)
        {
            if (action.ConditionInstance == null) return false;
            return EvaluateConditionByParts(action.ConditionInstance, action.IsNegated);
        }

        private bool EvaluateConditionByParts(string instance, bool negated)
        {
            bool result = instance.ToLower() switch
            {
                "coin" or "монета"   => _sensorProvider.IsCoinInFront(),
                "obj"  or "объект"   => _sensorProvider.IsObjectInFront(),
                "space" or "пусто"  => _sensorProvider.IsSpaceInFront(),
                _ => false
            };
            return negated ? !result : result;
        }

        // ==================== TreeSitter AST → action queue ====================

        private void ProcessProgramNode(TreeSitterNode node)
        {
            _shouldStopParsing = false;
            if (node.Type == "program" || node.Type == "source_file")
            {
                foreach (var child in node.Children)
                {
                    if (_shouldStopParsing) break;
                    ProcessNode(child);
                }
            }
            else
            {
                ProcessNode(node);
            }
        }

        private void ProcessNode(TreeSitterNode node)
        {
            if (_shouldStopParsing) return;

            _currentLineNumber = node.StartLine;
            _currentStatementNode = node;

            switch (node.Type)
            {
                case "start_directive":
                    break;

                case "end_directive":
                    _shouldStopParsing = true;
                    break;

                case "if_statement":
                    ProcessIfStatement(node);
                    break;

                case "while_statement":
                    ProcessWhileStatement(node);
                    break;

                case "for_statement":
                    ProcessForStatement(node);
                    break;

                case "action_statement":
                    ProcessActionStatement(node);
                    break;

                case "comment":
                    break;
            }
        }

        private void ProcessIfStatement(TreeSitterNode node)
        {
            var conditionNode = GetChildByType(node, "condition");
            if (conditionNode == null) return;

            var (instance, isNegated) = ExtractCondition(conditionNode);
            if (instance == null)
            {
                _actionQueue.Add(BotAction.ParseError("Could not resolve if-condition instance", node.StartLine, node.StartColumn));
                return;
            }

            // Emit IfCondition with placeholder target (filled in below via backpatching).
            int condIdx = _actionQueue.Count;
            _actionQueue.Add(BotAction.IfCondition(instance, isNegated, -1, node.StartLine, node.StartColumn));

            // Emit then-block.
            var thenBlock = GetChildByType(node, "block");
            if (thenBlock != null) ProcessBlock(thenBlock);

            var elseClause = GetChildByType(node, "else_clause");
            if (elseClause != null)
            {
                // Emit Jump to skip else block when if-branch was taken.
                int jumpIdx = _actionQueue.Count;
                _actionQueue.Add(BotAction.Jump(-1, node.StartLine, node.StartColumn));

                // IfCondition jumps to the first action of the else block (right after Jump).
                _actionQueue[condIdx].TargetIndex = _actionQueue.Count;

                var nestedIf = GetChildByType(elseClause, "if_statement");
                if (nestedIf != null)
                    ProcessIfStatement(nestedIf); // else-if chain (recursive)
                else
                {
                    var elseBlock = GetChildByType(elseClause, "block");
                    if (elseBlock != null) ProcessBlock(elseBlock);
                }

                // Jump targets the action after the entire if-else construct.
                _actionQueue[jumpIdx].TargetIndex = _actionQueue.Count;
            }
            else
            {
                // No else: IfCondition jumps past the then-block.
                _actionQueue[condIdx].TargetIndex = _actionQueue.Count;
            }
        }

        private void ProcessWhileStatement(TreeSitterNode node)
        {
            var conditionNode = GetChildByType(node, "condition");
            var bodyNode = GetChildByType(node, "block");
            if (conditionNode == null || bodyNode == null) return;

            var (instance, isNegated) = ExtractCondition(conditionNode);
            if (instance == null)
            {
                _actionQueue.Add(BotAction.ParseError("Could not resolve while-condition instance", node.StartLine, node.StartColumn));
                return;
            }

            // Emit WhileLoopStart with placeholder skip-target.
            int loopStartIdx = _actionQueue.Count;
            _actionQueue.Add(BotAction.WhileLoopStart(instance, isNegated, -1, node.StartLine, node.StartColumn));

            ProcessBlock(bodyNode);

            // LoopEndWhile re-checks condition and jumps back to body start (StartIndex+1) if still true.
            _actionQueue.Add(BotAction.LoopEndWhile(loopStartIdx, instance, isNegated, node.StartLine, node.StartColumn));

            // WhileLoopStart skip-target = first action after LoopEndWhile.
            _actionQueue[loopStartIdx].TargetIndex = _actionQueue.Count;
        }

        private void ProcessForStatement(TreeSitterNode node)
        {
            var countNode = GetChildByType(node, "number");
            var bodyNode = GetChildByType(node, "block");
            if (countNode == null || bodyNode == null) return;

            if (!int.TryParse(countNode.Text, out int count) || count <= 0)
            {
                _actionQueue.Add(BotAction.ParseError(
                    $"for loop requires a positive integer, got: '{countNode.Text}'",
                    node.StartLine, node.StartColumn));
                return;
            }

            int loopStartIdx = _actionQueue.Count;
            _actionQueue.Add(BotAction.LoopStart(count, node.StartLine, node.StartColumn));

            ProcessBlock(bodyNode);

            _actionQueue.Add(BotAction.LoopEnd(loopStartIdx, count, node.StartLine, node.StartColumn));
        }

        private void ProcessBlock(TreeSitterNode blockNode)
        {
            foreach (var child in blockNode.Children)
            {
                if (_shouldStopParsing) break;
                if (child.Type != "{" && child.Type != "}")
                    ProcessNode(child);
            }
        }

        private void ProcessActionStatement(TreeSitterNode node)
        {
            var actionTypeNode = GetChildByType(node, "action_type");
            var numberNode = GetChildByType(node, "number");
            if (actionTypeNode == null) return;

            int magnitude = 0;
            if (numberNode != null)
            {
                string numText = numberNode.Text.Trim();
                if (!int.TryParse(numText, out magnitude))
                {
                    _actionQueue.Add(BotAction.ParseError(
                        $"Invalid number: '{numText}'. Only integers are supported.",
                        node.StartLine, node.StartColumn));
                    return;
                }
                if (numText == "-0" || numText == "+0")
                {
                    _actionQueue.Add(BotAction.ParseError(
                        $"Invalid number: '{numText}'.",
                        node.StartLine, node.StartColumn));
                    return;
                }
            }

            string actionText = actionTypeNode.Text.ToLower().Trim();
            BotAction action = actionText switch
            {
                "forward"   or "вперед"  => BotAction.Forward(magnitude, node.StartLine, node.StartColumn),
                "backwards" or "назад"   => BotAction.Backwards(magnitude, node.StartLine, node.StartColumn),
                "right"     or "вправо"  => BotAction.Right(magnitude, node.StartLine, node.StartColumn),
                "left"      or "влево"   => BotAction.Left(magnitude, node.StartLine, node.StartColumn),
                _ => BotAction.None(node.StartLine, node.StartColumn)
            };

            _actionQueue.Add(action);
        }

        // ==================== Helpers ====================

        private static readonly HashSet<string> _knownInstances =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { "coin", "монета", "obj", "объект", "space", "пусто" };

        private static readonly HashSet<string> _negationKeywords =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { "not", "не" };

        private (string? instance, bool isNegated) ExtractCondition(TreeSitterNode conditionNode)
        {
            // Primary lookup: tree-sitter typed nodes.
            var notNode = GetChildByType(conditionNode, "not_modifier");
            var instanceNode = GetChildByType(conditionNode, "instance");

            string? instance = instanceNode?.Text.ToLower().Trim();
            bool isNegated = notNode != null;

            // Fallback: scan every descendant's text for a recognised instance keyword.
            // Handles formats like (coin) where tree-sitter may not wrap in an "instance" node.
            if (instance == null)
            {
                ScanDescendantsForCondition(conditionNode, ref instance, ref isNegated);
            }

            return (instance, isNegated);
        }

        private void ScanDescendantsForCondition(TreeSitterNode node, ref string? instance, ref bool isNegated)
        {
            string text = node.Text.ToLower().Trim();

            if (_knownInstances.Contains(text))
            {
                instance ??= text;
                return;
            }
            if (_negationKeywords.Contains(text))
            {
                isNegated = true;
            }

            foreach (var child in node.Children)
                ScanDescendantsForCondition(child, ref instance, ref isNegated);
        }

        private TreeSitterNode? GetChildByType(TreeSitterNode node, string type)
        {
            foreach (var child in node.Children)
            {
                if (child.Type == type) return child;
                var found = GetChildByType(child, type);
                if (found != null) return found;
            }
            return null;
        }

        public BotAction PeekNext()
        {
            if (_isProgramEnded || _currentActionIndex >= _actionQueue.Count)
                return BotAction.EndProgram(_currentLineNumber, _currentColumn);
            return _actionQueue[_currentActionIndex];
        }

        public void Dispose()
        {
            _binding.Dispose();
        }

        private class LoopExecutionContext
        {
            public int StartIndex { get; set; }
            public int RepeatCount { get; set; }
            public int CurrentIteration { get; set; }
            public bool IsWhileLoop { get; set; }
            public string? ConditionInstance { get; set; }
            public bool IsNegated { get; set; }
        }
    }
}
