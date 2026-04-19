using UnityEngine;
using Plunt.Interpreter.Core;
using Plunt.Interpreter.Sensors;
using Plunt.Interpreter.Bindings;
using Plunt.Interpreter.Actions;
using System.Collections.Generic;

namespace Plunt.Interpreter.Tests
{
    /// <summary>
    /// Unity MonoBehaviour для интерактивного тестирования интерпретатора Botka.
    /// Прикрепите к любому GameObject и используйте кнопки в Inspector для тестирования.
    /// </summary>
    public class BotkaInterpreterDebugger : MonoBehaviour
    {
        [Header("Code Editor")]
        [TextArea(10, 20)]
        [SerializeField] private string _sourceCode = @"@start

// Движение вперед
вперед 5

// Проверка на монету
если (монета) {
    вправо 1
} иначе {
    вперед 1
}

// Цикл for
5 {
    вперед 1
}

// Проверка на объект с отрицанием
если (не объект) {
    влево 2
}

@end";

        [Header("Quick Load Templates")]
        [SerializeField] private bool _loadSimpleExample = false;
        [SerializeField] private bool _loadEnglishExample = false;
        [SerializeField] private bool _loadConditionsExample = false;

        [Header("Sensor Settings")]
        [SerializeField] private InstanceType _currentSensorState = InstanceType.None;

        [Header("Debug Info")]
        [SerializeField] private bool _showDebugInfo = true;
        [SerializeField] private bool _showCodeEditorInGame = true;
        [SerializeField] private List<string> _debugLogs = new List<string>();

        private Vector2 _codeScrollPosition;
        private Vector2 _logScrollPosition;

        private BotkaInterpreter _interpreter;
        private MockSensorProvider _sensorProvider;
        private bool _isInitialized;
        private int _currentStep;
        private int _totalSteps;

        #region Unity Messages

        private void OnEnable()
        {
            Initialize();
        }

        private void OnDisable()
        {
            Dispose();
        }

        private void OnValidate()
        {
            if (_sensorProvider != null)
            {
                _sensorProvider.SetInstance(_currentSensorState);
            }

            // Handle template loading
            if (_loadSimpleExample)
            {
                _loadSimpleExample = false;
                _sourceCode = GetSimpleExampleTemplate();
            }
            if (_loadEnglishExample)
            {
                _loadEnglishExample = false;
                _sourceCode = GetEnglishExampleTemplate();
            }
            if (_loadConditionsExample)
            {
                _loadConditionsExample = false;
                _sourceCode = GetConditionsExampleTemplate();
            }
        }

        #endregion

        #region Code Templates

        private string GetSimpleExampleTemplate() => @"@start

// Простые команды
вперед 3
вправо 2
назад 1
влево 1

@end";

        private string GetEnglishExampleTemplate() => @"@start

// English keywords
forward 5
if (coin) {
    right 1
} else {
    forward 1
}
3 {
    forward 1
}

@end";

        private string GetConditionsExampleTemplate() => @"@start

// Проверка на монету
если (монета) {
    вправо 1
} иначе {
    влево 1
}

// Проверка с отрицанием
если (не пусто) {
    вперед 2
}

// Вложенные условия
если (объект) {
    если (не монета) {
        назад 1
    }
}

@end";

        #endregion

        #region Initialization

        /// <summary>
        /// Инициализирует интерпретатор.
        /// </summary>
        public void Initialize()
        {
            if (_isInitialized)
            {
                Dispose();
            }

            _debugLogs.Clear();
            Log("=== Инициализация интерпретатора ===");

            try
            {
                _sensorProvider = new MockSensorProvider();
                _sensorProvider.SetInstance(_currentSensorState);
                _interpreter = new BotkaInterpreter(_sensorProvider);
                _isInitialized = true;
                Log("Интерпретатор успешно инициализирован");
            }
            catch (System.Exception ex)
            {
                Log($"Ошибка инициализации: {ex.Message}");
                _isInitialized = false;
            }
        }

        /// <summary>
        /// Освобождает ресурсы интерпретатора.
        /// </summary>
        public void Dispose()
        {
            if (_interpreter != null)
            {
                _interpreter.Dispose();
                _interpreter = null;
                _isInitialized = false;
                Log("Интерпретатор освобожден");
            }
        }

        #endregion

        #region Inspector Buttons (ContextMenu)

        [ContextMenu("▶ Initialize Interpreter")]
        public void InitializeFromInspector()
        {
            Initialize();
        }

        [ContextMenu("⏹ Dispose Interpreter")]
        public void DisposeFromInspector()
        {
            Dispose();
        }

        [ContextMenu("▶ Load & Parse Code")]
        public void LoadAndParseCode()
        {
            if (!_isInitialized)
            {
                Log("Сначала инициализируйте интерпретатор!");
                return;
            }

            try
            {
                _interpreter.LoadSourceCode(_sourceCode);
                _currentStep = 0;
                _totalSteps = _interpreter.TotalActions;
                Log($"Код загружен и распарсен!");
                Log($"Всего действий: {_totalSteps}");
                Log($"Дерево разбора: {_interpreter.CurrentStatementNode?.Type ?? "null"}");
                
                // Показать первые несколько действий
                int previewCount = Mathf.Min(_totalSteps, 5);
                for (int i = 0; i < previewCount; i++)
                {
                    var action = _interpreter.Next();
                    Log($"  [{i + 1}] {GetActionDescription(action)} {action.Magnitude} @ line {action.SourceLineNumber}");
                }
                
                if (_totalSteps > previewCount)
                {
                    Log($"  ... и ещё {_totalSteps - previewCount} действий");
                }
                
                // Сбросить интерпретатор для последующего выполнения
                _interpreter.LoadSourceCode(_sourceCode);
            }
            catch (System.Exception ex)
            {
                Log($"Ошибка парсинга: {ex.Message}");
                Log($"Проверьте синтаксис кода в редакторе!");
            }
        }

        [ContextMenu("📋 Load Simple Example")]
        public void LoadSimpleExample()
        {
            _sourceCode = GetSimpleExampleTemplate();
            Log("Загружен простой пример");
        }

        [ContextMenu("📋 Load English Example")]
        public void LoadEnglishExample()
        {
            _sourceCode = GetEnglishExampleTemplate();
            Log("Загружен пример на английском");
        }

        [ContextMenu("📋 Load Conditions Example")]
        public void LoadConditionsExample()
        {
            _sourceCode = GetConditionsExampleTemplate();
            Log("Загружен пример с условиями");
        }

        [ContextMenu("📋 Clear Code")]
        public void ClearCode()
        {
            _sourceCode = "@start\n\n@end";
            Log("Код очищен");
        }

        [ContextMenu("▶ Execute Next Step")]
        public void ExecuteNextStep()
        {
            if (!_isInitialized)
            {
                Log("Сначала инициализируйте интерпретатор!");
                return;
            }

            if (_interpreter == null || _interpreter.IsProgramEnded)
            {
                Log("Программа завершена или не загружена");
                return;
            }

            try
            {
                var action = _interpreter.Next();
                _currentStep++;

                Log($"[Step {_currentStep}] {GetActionDescription(action)}");
                Log($"  Line: {action.SourceLineNumber}, Column: {action.SourceColumn}");
                Log($"  Magnitude: {action.Magnitude}");

                if (_interpreter.IsProgramEnded)
                {
                    Log("=== Программа завершена ===");
                }
            }
            catch (System.Exception ex)
            {
                Log($"Ошибка выполнения: {ex.Message}");
            }
        }

        [ContextMenu("▶ Execute All Steps")]
        public void ExecuteAllSteps()
        {
            if (!_isInitialized)
            {
                Log("Сначала инициализируйте интерпретатор!");
                return;
            }

            if (_interpreter == null)
            {
                Log("Загрузите код сначала!");
                return;
            }

            _debugLogs.Clear();
            Log("=== Запуск выполнения программы ===");

            int stepCount = 0;
            int maxSteps = 1000;

            try
            {
                while (!_interpreter.IsProgramEnded && stepCount < maxSteps)
                {
                    var action = _interpreter.Next();
                    stepCount++;
                    Log($"[Step {stepCount}] {GetActionDescription(action)} (mag: {action.Magnitude}) @ line {action.SourceLineNumber}");

                    if (stepCount >= maxSteps)
                    {
                        Log("Превышен лимит шагов (защита от бесконечного цикла)");
                        break;
                    }
                }

                Log($"=== Программа завершена. Всего шагов: {stepCount} ===");
            }
            catch (System.Exception ex)
            {
                Log($"Ошибка выполнения: {ex.Message}");
            }
        }

        [ContextMenu("▶ Peek Next Action")]
        public void PeekNextAction()
        {
            if (!_isInitialized || _interpreter == null)
            {
                Log("Сначала инициализируйте интерпретатор и загрузите код!");
                return;
            }

            var action = _interpreter.PeekNext();
            Log($"[PEEK] {GetActionDescription(action)} (mag: {action.Magnitude}) @ line {action.SourceLineNumber}");
        }

        [ContextMenu("▶ Show Current Node Info")]
        public void ShowCurrentNodeInfo()
        {
            if (!_isInitialized || _interpreter == null)
            {
                Log("Сначала инициализируйте интерпретатор и загрузите код!");
                return;
            }

            var node = _interpreter.CurrentStatementNode;
            if (node == null)
            {
                Log("Текущий узел: null");
                return;
            }

            Log("=== Информация о текущем узле ===");
            Log($"Type: {node.Type}");
            Log($"Text: \"{node.Text}\"");
            Log($"Start Line: {node.StartLine}");
            Log($"Start Column: {node.StartColumn}");
            Log($"Is Error: {node.IsError}");
            Log($"Child Count: {node.ChildCount}");

            Log("--- Children ---");
            int childIndex = 0;
            foreach (var child in node.Children)
            {
                Log($"  [{childIndex}] Type: {child.Type}, Text: \"{child.Text}\"");
                childIndex++;
            }
        }

        [ContextMenu("▶ Show Full AST")]
        public void ShowFullAST()
        {
            if (!_isInitialized || _interpreter == null)
            {
                Log("Сначала инициализируйте интерпретатор и загрузите код!");
                return;
            }

            Log("=== Полное AST дерево ===");
            // Примечание: для полноценного вывода AST нужен доступ к корневому узлу дерева
            // Это можно добавить в BotkaInterpreter как свойство
        }

        [ContextMenu("▶ Test Sensor Provider")]
        public void TestSensorProvider()
        {
            Log("=== Тестирование Sensor Provider ===");

            var testSensor = new MockSensorProvider();

            Log($"Default: {testSensor.GetInstanceInFront()}");
            Log($"  IsCoin: {testSensor.IsCoinInFront()}");
            Log($"  IsObject: {testSensor.IsObjectInFront()}");
            Log($"  IsSpace: {testSensor.IsSpaceInFront()}");

            testSensor.SetInstance(InstanceType.Coin);
            Log($"After Coin: {testSensor.GetInstanceInFront()}");
            Log($"  IsCoin: {testSensor.IsCoinInFront()}");

            testSensor.SetInstance(InstanceType.Object);
            Log($"After Object: {testSensor.GetInstanceInFront()}");
            Log($"  IsObject: {testSensor.IsObjectInFront()}");

            testSensor.SetInstance(InstanceType.Space);
            Log($"After Space: {testSensor.GetInstanceInFront()}");
            Log($"  IsSpace: {testSensor.IsSpaceInFront()}");

            Log("=== Тест завершен ===");
        }

        [ContextMenu("▶ Test English Keywords")]
        public void TestEnglishKeywords()
        {
            if (!_isInitialized)
            {
                Initialize();
            }

            string englishCode = @"
@start
forward 5
if (coin) {
    right 1
} else {
    forward 1
}
3 {
    backward 2
}
if (not obj) {
    left 3
}
@end
";

            try
            {
                _interpreter.LoadSourceCode(englishCode);
                Log("English code parsed successfully!");
                Log($"Total actions: {_interpreter.TotalActions}");

                int stepCount = 0;
                while (!_interpreter.IsProgramEnded && stepCount < 50)
                {
                    var action = _interpreter.Next();
                    stepCount++;
                    Log($"  Step {stepCount}: {GetActionDescription(action)} (mag: {action.Magnitude}) @ line {action.SourceLineNumber}");

                    if (stepCount >= 50)
                        break;
                }
            }
            catch (System.Exception ex)
            {
                Log($"Error: {ex.Message}");
            }
        }

        [ContextMenu("▶ Clear Debug Logs")]
        public void ClearDebugLogs()
        {
            _debugLogs.Clear();
            Log("Debug logs cleared");
        }

        #endregion

        #region Helper Methods

        private string GetActionDescription(BotAction action)
        {
            return action.Type switch
            {
                ActionType.Forward => $"Forward",
                ActionType.Backwards => $"Backwards",
                ActionType.Right => $"Right",
                ActionType.Left => $"Left",
                ActionType.None => $"None",
                ActionType.EndProgram => $"EndProgram",
                _ => action.Type.ToString()
            };
        }

        private void Log(string message)
        {
            _debugLogs.Add($"[{System.DateTime.Now:HH:mm:ss}] {message}");
            Debug.Log($"[BotkaDebugger] {message}", this);

            // Ограничиваем количество логов
            if (_debugLogs.Count > 100)
            {
                _debugLogs.RemoveAt(0);
            }
        }

        #endregion

        #region Runtime GUI (для отладки в игре)

        private void OnGUI()
        {
            if (!_showDebugInfo) return;

            // Основное окно отладчика
            GUILayout.BeginArea(new Rect(10, 10, 800, 700));
            GUILayout.BeginVertical("box");

            GUILayout.Label("=== Botka Interpreter Debugger ===", GUILayout.Width(780));

            // Строка состояния
            GUILayout.BeginHorizontal();
            string statusText = _isInitialized ? "✓ Initialized" : "✗ Not Initialized";
            GUILayout.Label($"Status: {statusText}", GUILayout.Width(200));
            GUILayout.Label($"Steps: {_currentStep}/{_totalSteps}", GUILayout.Width(150));
            GUILayout.Label($"Sensor: {_currentSensorState}", GUILayout.Width(150));
            GUILayout.EndHorizontal();

            GUILayout.Space(5);

            // Кнопки управления
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Initialize", GUILayout.Width(95))) Initialize();
            if (GUILayout.Button("Dispose", GUILayout.Width(95))) Dispose();
            if (GUILayout.Button("Load & Parse", GUILayout.Width(95))) LoadAndParseCode();
            if (GUILayout.Button("Next Step", GUILayout.Width(95))) ExecuteNextStep();
            if (GUILayout.Button("Execute All", GUILayout.Width(95))) ExecuteAllSteps();
            if (GUILayout.Button("Peek", GUILayout.Width(95))) PeekNextAction();
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Node Info", GUILayout.Width(95))) ShowCurrentNodeInfo();
            if (GUILayout.Button("Test Sensor", GUILayout.Width(95))) TestSensorProvider();
            if (GUILayout.Button("English Test", GUILayout.Width(95))) TestEnglishKeywords();
            if (GUILayout.Button("Clear Logs", GUILayout.Width(95))) ClearDebugLogs();
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            GUILayout.Space(10);

            // Разделитель
            GUILayout.Box("", GUILayout.Height(2), GUILayout.Width(780));

            GUILayout.Space(5);

            // Редактор кода
            if (_showCodeEditorInGame)
            {
                GUILayout.Label("📝 Code Editor:", GUILayout.Width(780));
                
                GUILayout.BeginHorizontal();
                
                // Кнопки шаблонов
                GUILayout.BeginVertical(GUILayout.Width(150));
                if (GUILayout.Button("Simple Example", GUILayout.Height(30)))
                {
                    _sourceCode = GetSimpleExampleTemplate();
                }
                if (GUILayout.Button("English Example", GUILayout.Height(30)))
                {
                    _sourceCode = GetEnglishExampleTemplate();
                }
                if (GUILayout.Button("Conditions Example", GUILayout.Height(30)))
                {
                    _sourceCode = GetConditionsExampleTemplate();
                }
                if (GUILayout.Button("Clear Code", GUILayout.Height(30)))
                {
                    _sourceCode = "@start\n\n@end";
                }
                GUILayout.EndVertical();

                // Поле редактирования кода
                GUILayout.BeginVertical();
                _codeScrollPosition = GUILayout.BeginScrollView(_codeScrollPosition, GUILayout.Width(620), GUILayout.Height(200));
                _sourceCode = GUILayout.TextArea(_sourceCode, GUILayout.Width(600), GUILayout.Height(300));
                GUILayout.EndScrollView();
                GUILayout.EndVertical();
                
                GUILayout.EndHorizontal();

                GUILayout.Space(5);
            }

            // Разделитель
            GUILayout.Box("", GUILayout.Height(2), GUILayout.Width(780));

            GUILayout.Space(5);

            // Логи
            GUILayout.Label("📋 Debug Logs:", GUILayout.Width(780));
            
            GUILayout.BeginVertical("box", GUILayout.Height(250));
            _logScrollPosition = GUILayout.BeginScrollView(_logScrollPosition, GUILayout.Width(780), GUILayout.Height(250));
            foreach (var log in _debugLogs)
            {
                GUILayout.Label(log, GUILayout.Width(760));
            }
            GUILayout.EndScrollView();
            GUILayout.EndVertical();

            GUILayout.EndVertical();
            GUILayout.EndArea();
        }

        #endregion

        public string GetSourceCode()
        {
            return _sourceCode;
        }

    }
}
