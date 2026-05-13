using System;
using System.Collections.Generic;
using Plunt.Interpreter.Actions;
using Plunt.Interpreter.Bindings;
using Plunt.Interpreter.Sensors;

namespace Plunt.Interpreter.Core
{
    /// <summary>
    /// Main interpreter class that parses Botka language and executes commands step by step.
    /// </summary>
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

        /// <summary>
        /// Gets the current line number in the source code.
        /// </summary>
        public int CurrentLineNumber => _currentLineNumber + 1;

        /// <summary>
        /// Gets the current column in the source code.
        /// </summary>
        public int CurrentColumn => _currentColumn + 1;

        /// <summary>
        /// Gets the current statement node being processed.
        /// </summary>
        public TreeSitterNode? CurrentStatementNode => _currentStatementNode;

        /// <summary>
        /// Gets whether the program has ended.
        /// </summary>
        public bool IsProgramEnded => _isProgramEnded;

        /// <summary>
        /// Gets the current action index (step number).
        /// </summary>
        public int CurrentStep => _currentActionIndex;

        /// <summary>
        /// Loads and parses the source code.
        /// Falls back to manual parser if Tree-sitter fails.
        /// </summary>
        public void LoadSourceCode(string sourceCode)
        {
            _sourceCode = sourceCode;
            _actionQueue.Clear();
            _isProgramEnded = false;
            _loopStack.Clear();
            _currentActionIndex = 0;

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
                // Tree-sitter failed, fall back to manual parser
            }

            // Fallback to manual parser
            var manualParser = new BotkaManualParser();
            var actions = manualParser.Parse(sourceCode);
            _actionQueue.AddRange(actions);
            _currentActionIndex = 0;
        }

        /// <summary>
        /// Gets the next action to execute.
        /// Handles conditions and loops at runtime.
        /// Returns None action if program is ended or no more actions.
        /// </summary>
        public BotAction Next()
        {
            // Если программа завершена
            if (_isProgramEnded || _currentActionIndex >= _actionQueue.Count)
            {
                _isProgramEnded = true;
                return BotAction.EndProgram(_currentLineNumber, _currentColumn);
            }

            var action = _actionQueue[_currentActionIndex];
            _currentLineNumber = action.SourceLineNumber;
            _currentColumn = action.SourceColumn;

            // Обработка разных типов действий
            switch (action.Type)
            {
                case ActionType.IfCondition:
                    return HandleIfCondition(action);

                case ActionType.IfEnd:
                    // Просто переходим к следующему действию
                    _currentActionIndex++;
                    return Next();

                case ActionType.IfElse:
                    // Else блок начинается - просто продолжаем
                    _currentActionIndex++;
                    return Next();

                case ActionType.IfElseIf:
                    // Else-if блок начинается - просто продолжаем
                    _currentActionIndex++;
                    return Next();

                case ActionType.IfElseEnd:
                    // Конец if-else-if-else конструкции
                    _currentActionIndex++;
                    return Next();

                case ActionType.LoopStart:
                    // Если это начало нового цикла (не возврат), добавляем в стек
                    // Проверяем: если верхний элемент стека уже указывает на этот же LoopStart, значит это возврат - пропускаем
                    if (_loopStack.Count == 0 || _loopStack.Peek().StartIndex != _currentActionIndex)
                    {
                        _loopStack.Push(new LoopExecutionContext
                        {
                            StartIndex = _currentActionIndex,
                            RepeatCount = action.RepeatCount,
                            CurrentIteration = 0,
                            IsWhileLoop = false,
                            ConditionInstance = null,
                            IsNegated = false
                        });
                    }
                    _currentActionIndex++;
                    return Next();

                case ActionType.LoopEnd:
                    return HandleLoopEnd(action);

                case ActionType.LoopEndWhile:
                    return HandleLoopEndWhile(action);

                default:
                    // Обычное действие (движение)
                    _currentActionIndex++;
                    return action;
            }
        }

        private BotAction HandleIfCondition(BotAction conditionAction)
        {
            bool conditionMet = EvaluateCondition(conditionAction);
            _currentActionIndex++;

            if (conditionMet)
            {
                // Условие истинно - выполняем блок, переходим к следующему действию
                return Next();
            }
            else
            {
                // Условие ложно - пропускаем блок if
                // Ищем соответствующий IfEnd и переходим к нему
                int skipIndex = FindMatchingIfEnd(_currentActionIndex);
                if (skipIndex >= 0)
                {
                    _currentActionIndex = skipIndex + 1;
                }
                return Next();
            }
        }

        private BotAction HandleLoopEnd(BotAction loopEndAction)
        {
            if (_loopStack.Count == 0)
            {
                _currentActionIndex++;
                return Next();
            }

            var loopContext = _loopStack.Peek(); // Не弹出, проверяем
            loopContext.CurrentIteration++;

            if (loopContext.CurrentIteration < loopContext.RepeatCount)
            {
                // Ещё есть итерации - возвращаемся к началу тела цикла (после LoopStart)
                _currentActionIndex = loopContext.StartIndex + 1;
            }
            else
            {
                // Цикл завершён -弹出 из стека и продолжаем с следующего действия после LoopEnd
                _loopStack.Pop();
                _currentActionIndex++;
            }

            return Next();
        }

        private BotAction HandleLoopEndWhile(BotAction loopEndAction)
        {
            if (_loopStack.Count == 0)
            {
                _currentActionIndex++;
                return Next();
            }

            var loopContext = _loopStack.Peek();

            // Проверяем условие while снова
            bool conditionMet = EvaluateWhileCondition(loopEndAction);

            if (conditionMet)
            {
                // Условие истинно - возвращаемся к началу тела цикла (после LoopStart)
                _currentActionIndex = loopContext.StartIndex + 1;
            }
            else
            {
                // Условие ложно - цикл завершён,弹出 из стека
                _loopStack.Pop();
                _currentActionIndex++;
            }

            return Next();
        }

        private bool EvaluateCondition(BotAction conditionAction)
        {
            if (conditionAction.ConditionInstance == null)
                return false;

            bool result = conditionAction.ConditionInstance.ToLower() switch
            {
                "coin" or "монета" => _sensorProvider.IsCoinInFront(),
                "obj" or "объект" => _sensorProvider.IsObjectInFront(),
                "space" or "пусто" => _sensorProvider.IsSpaceInFront(),
                _ => false
            };

            return conditionAction.IsNegated ? !result : result;
        }

        private bool EvaluateWhileCondition(BotAction loopEndAction)
        {
            if (loopEndAction.ConditionInstance == null)
                return false;

            bool result = loopEndAction.ConditionInstance.ToLower() switch
            {
                "coin" or "монета" => _sensorProvider.IsCoinInFront(),
                "obj" or "объект" => _sensorProvider.IsObjectInFront(),
                "space" or "пусто" => _sensorProvider.IsSpaceInFront(),
                _ => false
            };

            return loopEndAction.IsNegated ? !result : result;
        }

        private int FindMatchingIfEnd(int startIndex)
        {
            int depth = 1;
            for (int i = startIndex; i < _actionQueue.Count; i++)
            {
                var action = _actionQueue[i];
                if (action.Type == ActionType.IfCondition)
                {
                    depth++;
                }
                else if (action.Type == ActionType.IfEnd || action.Type == ActionType.IfElseEnd)
                {
                    depth--;
                    if (depth == 0)
                    {
                        return i;
                    }
                }
                else if (action.Type == ActionType.IfElse || action.Type == ActionType.IfElseIf)
                {
                    // Else и else-if сбрасывают глубину на 0, так как это альтернативные ветки
                    // Но мы должны продолжить поиск IfEnd после else/else-if блока
                    if (depth == 1)
                    {
                        // Мы в верхнем уровне if, else/else-if означает переход к альтернативной ветке
                        // Пропускаем этот блок и ищем его конец
                        int elseDepth = 1;
                        for (int j = i + 1; j < _actionQueue.Count; j++)
                        {
                            var elseAction = _actionQueue[j];
                            if (elseAction.Type == ActionType.IfCondition)
                            {
                                elseDepth++;
                            }
                            else if (elseAction.Type == ActionType.IfEnd || elseAction.Type == ActionType.IfElseEnd)
                            {
                                elseDepth--;
                                if (elseDepth == 0)
                                {
                                    return j;
                                }
                            }
                        }
                    }
                }
            }
            return -1; // Не найдено
        }

        /// <summary>
        /// Peeks at the next action without advancing the counter.
        /// </summary>
        public BotAction PeekNext()
        {
            if (_isProgramEnded || _currentActionIndex >= _actionQueue.Count)
            {
                return BotAction.EndProgram(_currentLineNumber, _currentColumn);
            }

            return _actionQueue[_currentActionIndex];
        }

        /// <summary>
        /// Gets the total number of actions in the program.
        /// </summary>
        public int TotalActions => _actionQueue.Count;

        /// <summary>
        /// Gets the remaining number of actions.
        /// </summary>
        public int RemainingActions => _actionQueue.Count - _currentActionIndex;

        private void ProcessProgramNode(TreeSitterNode node)
        {
            if (node.Type == "program" || node.Type == "source_file")
            {
                foreach (var child in node.Children)
                {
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
            _currentLineNumber = node.StartLine;
            _currentStatementNode = node;

            switch (node.Type)
            {
                case "start_directive":
                    break;

                case "end_directive":
                    _isProgramEnded = true;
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
            var thenBlockNode = GetChildByType(node, "block");
            var elseBlockNode = GetChildByType(node, "else_clause");

            if (conditionNode == null)
                return;

            bool conditionResult = EvaluateCondition(conditionNode);

            if (conditionResult)
            {
                if (thenBlockNode != null)
                {
                    ProcessBlock(thenBlockNode);
                }
            }
            else
            {
                if (elseBlockNode != null)
                {
                    var elseIfNode = GetChildByType(elseBlockNode, "if_statement");
                    if (elseIfNode != null)
                    {
                        ProcessIfStatement(elseIfNode);
                    }
                    else
                    {
                        var elseBlock = GetChildByType(elseBlockNode, "block");
                        if (elseBlock != null)
                        {
                            ProcessBlock(elseBlock);
                        }
                    }
                }
            }
        }

        private void ProcessWhileStatement(TreeSitterNode node)
        {
            var conditionNode = GetChildByType(node, "condition");
            var bodyNode = GetChildByType(node, "block");

            if (conditionNode == null || bodyNode == null)
                return;

            int maxIterations = 1000;
            int iterations = 0;

            while (EvaluateCondition(conditionNode) && iterations < maxIterations)
            {
                ProcessBlock(bodyNode);
                iterations++;
            }
        }

        private void ProcessForStatement(TreeSitterNode node)
        {
            var countNode = GetChildByType(node, "number");
            var bodyNode = GetChildByType(node, "block");

            if (countNode == null || bodyNode == null)
                return;

            if (int.TryParse(countNode.Text, out int count) && count > 0)
            {
                for (int i = 0; i < count; i++)
                {
                    ProcessBlock(bodyNode);
                }
            }
        }

        private void ProcessBlock(TreeSitterNode blockNode)
        {
            foreach (var child in blockNode.Children)
            {
                if (child.Type != "{" && child.Type != "}")
                {
                    ProcessNode(child);
                }
            }
        }

        private void ProcessActionStatement(TreeSitterNode node)
        {
            var actionType = GetChildByType(node, "action_type");
            var numberNode = GetChildByType(node, "number");

            if (actionType == null)
                return;

            int magnitude = 0;
            if (numberNode != null && int.TryParse(numberNode.Text, out int parsedNumber))
            {
                magnitude = parsedNumber;
            }

            _currentLineNumber = node.StartLine;
            _currentColumn = node.StartColumn;

            var actionText = actionType.Text.ToLower().Trim();

            BotAction action = actionText switch
            {
                "forward" or "вперед" => BotAction.Forward(magnitude, _currentLineNumber, _currentColumn),
                "backwards" or "назад" => BotAction.Backwards(magnitude, _currentLineNumber, _currentColumn),
                "right" or "вправо" => BotAction.Right(magnitude, _currentLineNumber, _currentColumn),
                "left" or "влево" => BotAction.Left(magnitude, _currentLineNumber, _currentColumn),
                _ => BotAction.None(_currentLineNumber, _currentColumn)
            };

            _actionQueue.Add(action);
        }

        private bool EvaluateCondition(TreeSitterNode conditionNode)
        {
            var notNode = GetChildByType(conditionNode, "not_modifier");
            var instanceNode = GetChildByType(conditionNode, "instance");

            if (instanceNode == null)
                return false;

            var instanceText = instanceNode.Text.ToLower().Trim();

            bool result = instanceText switch
            {
                "coin" or "монета" => _sensorProvider.IsCoinInFront(),
                "obj" or "объект" => _sensorProvider.IsObjectInFront(),
                "space" or "пусто" => _sensorProvider.IsSpaceInFront(),
                _ => false
            };

            return notNode != null ? !result : result;
        }

        private TreeSitterNode? GetChildByType(TreeSitterNode node, string type)
        {
            foreach (var child in node.Children)
            {
                if (child.Type == type)
                {
                    return child;
                }

                var found = GetChildByType(child, type);
                if (found != null)
                {
                    return found;
                }
            }
            return null;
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