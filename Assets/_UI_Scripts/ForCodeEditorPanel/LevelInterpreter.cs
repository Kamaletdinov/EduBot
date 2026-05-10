using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.Collections;
using System.Collections.Generic;
using Plunt.Interpreter.Core;
using Plunt.Interpreter.Actions;
using Plunt.Interpreter.Sensors;
using UnityEngine.SceneManagement;

public class LevelInterpreter : MonoBehaviour
{
    [Header("UI References")]
    public TMP_InputField codeInput;
    public TMP_Text errorText;
    public TMP_Text statsText;
    public TMP_Text currentLineText;
    public Button runButton;
    public Button stopButton;
    public Button resetButton;
    public Button clearButton;

    [Header("Robot & Map")]
    public RobotController robot;
    public TileMapManager tileMap;

    [Header("Level End")]
    public LevelEnd levelEnd;

    private BotkaInterpreter interpreter;
    private SensorProvider sensorProvider;
    private Coroutine executionCoroutine;
    private bool isRunning = false;
    private bool programExecuted = false; // флаг, что программа уже была единажды запущена

    // Статистика
    private int totalCoins = 0;
    private int stepsTaken = 0; // шаги если захотим учитывать в дальнейшем

    private bool levelCompleted = false;   // цель достигнута (условие для конца уровня)
    private bool isCompleting = false;     // индикатор того, что уже запущен процесс завершения

    private MoveResult lastActionResult = MoveResult.Success; //для вывода подсказок при ошибках

    // ==================== ЖИЗНЕННЫЙ ЦИКЛ =========================
    void Start()
    {
        sensorProvider = new SensorProvider(tileMap, robot);
        interpreter = new BotkaInterpreter(sensorProvider);

        robot.OnStepDone += OnRobotStepDone;

        // Подсчёт монет на уровне
        totalCoins = CountTotalCoins();

        /// <summary>
        /// Для сохранения кода
        /// </summary>
        /// <returns></returns>

        // Подписка на изменение текста
        codeInput.onValueChanged.AddListener(OnCodeChanged);
        // Загрузка сохранённого кода для текущего уровня
        string savedCode = ProgressManager.LoadCode(GameData.currentLevelIndex);
        if (!string.IsNullOrEmpty(savedCode))
        {
            codeInput.text = savedCode;
        }

        robot.OnCoinCollected += OnCoinCollected;
        robot.OnCommandDone += OnRobotCommandDone;

        // Связываем с кнопками UI
        runButton.onClick.AddListener(RunProgram);
        stopButton.onClick.AddListener(StopProgram);
        resetButton.onClick.AddListener(ResetLevel);
        clearButton.onClick.AddListener(() => codeInput.text = "");

        errorText.text = "<color=yellow>Введите программу</color>";
        UpdateStatsUI();
    }

    void OnDestroy()
    {
        if (interpreter != null)
            //    !!!! строка ниже включена только при оригинальном интерпретаторе
            interpreter.Dispose();
        if (robot != null)
        {
            robot.OnCoinCollected -= OnCoinCollected;
            robot.OnCommandDone -= OnRobotCommandDone;
            robot.OnStepDone -= OnRobotStepDone;
        }

        if (codeInput != null)
            codeInput.onValueChanged.RemoveListener(OnCodeChanged);
    }

    // ==================== ПУБЛИЧНЫЕ МЕТОДЫ ДЛЯ КНОПОК ====================

    //------------ Загрузка и выполнение программы ---------------------

    public void RunProgram()
    {
        if (isRunning || programExecuted) return; //нельзя запускать повторно 
        string source = codeInput.text;
      
        if (string.IsNullOrWhiteSpace(source))
        {
            errorText.text = "<color=yellow>Введите программу!</color>";
            return;
        }
        errorText.text = "";
        isRunning = true;
        programExecuted = true;          // запоминаем, что программа уже была запущена 1 раз
        runButton.interactable = false;  // делаем кнопку Run неактивной 
        // ===== используем временный парсер (закомментирован после исправления оригинального) =====

        ///executionCoroutine = StartCoroutine(ExecuteCustomProgram(source));

        // ==================================================

        // ===== ОРИГИНАЛЬНЫЙ ИНТЕРПРЕТАТОР =====
        // Логи для баг-репорта
        Debug.Log("-----Botka Interpreter Test-----");
        Debug.Log($"Code length: {source.Length}");
        Debug.Log($"Code preview: {source.Substring(0, Mathf.Min(200, source.Length))}");
        Debug.Log($"First 5 chars as bytes: {string.Join(",", System.Text.Encoding.UTF8.GetBytes(source.Substring(0, Mathf.Min(5, source.Length))))}");
        Debug.Log($"Total actions before Load: {interpreter.TotalActions}");
        try
        {
            interpreter.LoadSourceCode(source);
            Debug.Log($"Total actions after Load: {interpreter.TotalActions}");
            executionCoroutine = StartCoroutine(ExecuteProgram());
        }
        catch (Exception ex)
        {
            Debug.LogError($"Interpreter ERROR: {ex.Message}\n{ex.StackTrace}");
            errorText.text = $"<color=red>Ошибка в коде: {ex.Message}</color>";
            isRunning = false;
            return;
        }
    }

    public void StopProgram()
    {
        if (executionCoroutine != null)
            StopCoroutine(executionCoroutine);
        isRunning = false;
        currentLineText.text = "Остановлено";
    }

    public void ResetLevel()
    {
        StopProgram();
        //Сброс флагов при рестарте уровня
        levelCompleted = false;
        isCompleting = false;
        programExecuted = false; 
        runButton.interactable = true; // активируем кнопку Run
        // Перезагружаем сцену (проще всего)
        UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }

    public void GoToMainMenu()
    {
        // Останавим выполнение программ, если те имеются
        StopProgram();
        // Сбрасываем флаги завершения уровня (чтобы при следующем запуске уровня всё было чисто)
        levelCompleted = false;
        isCompleting = false;
        // Загружаем главное меню
        SceneManager.LoadScene(0);
    }

    //тест кнопка 
    public void TestMove()
    {
        if (robot != null)
        {
            robot.TurnLeft(1);
            robot.MoveForward(1);
            Debug.Log("Тест движения: робот должен сделать шаг");
        }
        else
        {
            Debug.LogError("Robot не назначен в LevelInterpreter!");
        }
    }

    // ==================== ОБРАБОТЧИКИ СОБЫТИЙ РОБОТА И UI ================
    private void OnCoinCollected(int collectedCount)
    {
        UpdateStatsUI();
        // Проверка, все ли монеты собраны
        if (collectedCount >= totalCoins && totalCoins > 0)
        {
            levelCompleted = true; // цель достигнута
            Debug.Log("Все монеты собраны. Ждём окончания команд");
            //CompleteLevelSuccess();
        }
    }

    private void OnRobotCommandDone(MoveResult result)
    {
        // Если команда завершилась с Finished – уровень пройден
        lastActionResult = result;
        Debug.Log($"[LevelInterpreter] OnRobotCommandDone: {result}");
        if (result == MoveResult.Finished)
        {
            levelCompleted = true;
            Debug.Log("Робот достиг финиша. Ждём окончания команд.");
        }
    }

    private void OnRobotStepDone(MoveResult result)
    {
        if (result == MoveResult.Finished)
        {
            CompleteLevelSuccess();
        }
    }

    /// <summary>
    /// Для сохранения кода
    /// </summary>
    /// <returns></returns>
    private void OnCodeChanged(string newCode)
    {
        // Сохраняем код при каждом изменении
        ProgressManager.SaveCode(GameData.currentLevelIndex, newCode);
    }

    private void UpdateStatsUI()
    {
        if (statsText != null)
            statsText.text = $"Монет: {robot.CoinsCollected}/{totalCoins}";
    }

    // ==================== ВСПОМОГАТЕЛЬНЫЕ МЕТОДЫ (ОБЩИЕ) =================
    private int CountTotalCoins()
    {
        // Ищем все объекты с тегом coin_tile/через Map
        GameObject[] coins = GameObject.FindGameObjectsWithTag("coin_tile");
        return coins.Length;
    }

    private bool CheckFinishTile()
    {
        Vector2Int pos = tileMap.RobotGridPosition;
        TileData tile = tileMap.GetTile(pos);
        return tile != null && tile.Type == TileType.End;
    }

    private int CalculateStars()
    {
        int stars = 0;
        if (robot.CoinsCollected == totalCoins)
            stars += 3; // 3 звезды за все монеты
                        // ещё условия...
                        // Можно вычислить на основе шагов, но пока 
        return stars;
    }

    private void CompleteLevelSuccess()
    {
        Debug.Log($"CompleteLevelSuccess: levelEnd = {levelEnd?.name ?? "null"}, isRunning = {isRunning}");
        if (levelEnd != null)
        {
            ProgressManager.SaveCode(GameData.currentLevelIndex, codeInput.text); // страховочное сохранение кода уровня
            int stars = CalculateStars();
            Debug.Log($"Вызов levelEnd.CompleteLevel со звёздами {stars}");
            errorText.text = $"<color=green>Уровень пройден! Получено {stars} звезды.</color>";
            levelEnd.CompleteLevel(stars);
        }
        else
        {
            Debug.LogError("LevelEnd не назначен в инспекторе");
        }
    }

    // ==================== ВРЕМЕННЫЙ ПАРСЕР (НЕАКТИВЕН СЕЙЧАС) ==============
    private IEnumerator ExecuteCustomProgram(string source)
    {
        string[] lines = source.Split('\n');
        List<CustomCommand> commands = ParseCommands(lines);

        int step = 0;
        for (int i = 0; i < commands.Count; i++)
        {
            var cmd = commands[i];
            currentLineText.text = $"Строка: {cmd.LineNumber} (команда {step + 1})";
            // Подсветка строки: можно менять цвет фона в InputField, но проще пока просто текст
            bool success = ExecuteCustomCommand(cmd);
            if (!success)
            {
                errorText.text = $"Ошибка на строке {cmd.LineNumber}: {cmd.RawText}";
                yield break;
            }
            step++;
            yield return new WaitUntil(() => !robot.IsMoving);
            yield return new WaitForSeconds(0.2f);
            UpdateStatsUI();
        }
        currentLineText.text = "Программа завершена";

        // Дожидаемся окончания анимации последнего движения (на случай, если оно ещё идёт)
        while (robot.IsMoving)
            yield return null;

        // Теперь проверяем, достигнута ли цель
        if (levelCompleted && !isCompleting)
        {
            isCompleting = true;
            CompleteLevelSuccess();
        }
        else if (!levelCompleted)
        {
            errorText.text = "Программа завершена, но цель не достигнута!";
        }
        isRunning = false;
    }

    private List<CustomCommand> ParseCommands(string[] lines)
    {
        var commands = new List<CustomCommand>();
        int repeatCount = 0;
        List<CustomCommand> repeatBlock = null;

        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            if (string.IsNullOrEmpty(line) || line.StartsWith("//")) continue;
            if (line.StartsWith("@")) continue; // пропускаем пока @start, @end 

            // Удаляем точку с запятой в конце?
            if (line.EndsWith(";")) line = line.Substring(0, line.Length - 1);

            // Обработка циклов "повтори N"
            if (line.StartsWith("повтори"))
            {
                var parts = line.Split(' ');
                if (parts.Length >= 2 && int.TryParse(parts[1], out int count))
                {
                    repeatCount = count;
                    repeatBlock = new List<CustomCommand>();
                    continue;
                }
            }
            else if (line == "конец")
            {
                if (repeatBlock != null && repeatCount > 0)
                {
                    for (int r = 0; r < repeatCount; r++)
                        commands.AddRange(repeatBlock);
                    repeatBlock = null;
                    repeatCount = 0;
                }
                continue;
            }

            // Если мы внутри блока повторения, добавляем в блок
            if (repeatBlock != null)
            {
                repeatBlock.Add(ParseSingleCommand(line, i + 1));
            }
            else
            {
                commands.Add(ParseSingleCommand(line, i + 1));
            }
        }
        Debug.Log($"Команд распаршено: {commands.Count}");
        foreach (var c in commands) Debug.Log($"{c.Type} {c.Value}");
        return commands;
    }

    private CustomCommand ParseSingleCommand(string line, int lineNum)
    {
        var cmd = new CustomCommand { RawText = line, LineNumber = lineNum };
        if (line.StartsWith("forward") || line.StartsWith("вперед"))
        {
            cmd.Type = "forward";
            var parts = line.Split(' ');
            cmd.Value = parts.Length > 1 ? int.Parse(parts[1]) : 1;
        }
        else if (line.StartsWith("backward") || line.StartsWith("назад"))
        {
            cmd.Type = "backward";
            var parts = line.Split(' ');
            cmd.Value = parts.Length > 1 ? int.Parse(parts[1]) : 1;
        }
        else if (line.StartsWith("left") || line.StartsWith("влево"))
        {
            cmd.Type = "left";
            var parts = line.Split(' ');
            cmd.Value = parts.Length > 1 ? int.Parse(parts[1]) : 1;
        }
        else if (line.StartsWith("right") || line.StartsWith("вправо"))
        {
            cmd.Type = "right";
            var parts = line.Split(' ');
            cmd.Value = parts.Length > 1 ? int.Parse(parts[1]) : 1;
        }
        else
        {
            cmd.Type = "unknown";
        }
        return cmd;
    }

    private bool ExecuteCustomCommand(CustomCommand cmd)
    {
        switch (cmd.Type)
        {
            case "forward":
                robot.MoveForward(cmd.Value);
                return true;
            case "backward":
                // Если нет метода Backward, разворачиваемся на 180 и идём вперёд
                robot.TurnLeft(2);
                robot.MoveForward(cmd.Value);
                return true;
            case "right":
                robot.TurnRight(cmd.Value);
                return true;
            case "left":
                robot.TurnLeft(cmd.Value);
                return true;
            default:
                return false;
        }
    }

    public class CustomCommand
    {
        public string Type; // "forward", "backward", "right", "left", "repeat", "endrepeat", "if", "endif"
        public int Value;    // количество шагов/градусов или число повторений
        public int LineNumber;
        public string RawText;
    }

    /// <summary>
    /// Все, что выше писалось исключительно для UI и того чтобы отладить его работу.
    /// после переключения на предусмотренный интерпретатором парсер стоит закомитить или удалить эти части кода.
    /// </summary>
    /// <returns></returns>

    // ==================== ОРИГИНАЛЬНЫЙ ИНТЕРПРЕТАТОР (BotkaInterpreter) ====================

    private IEnumerator ExecuteProgram()
    {
        Debug.Log("ExecuteProgram: начал выполнение");
        int step = 0;
        while (!interpreter.IsProgramEnded && isRunning)
        {
            BotAction action = interpreter.Next();
            step++;
            Debug.Log($"Step {step}: {action.Type} (magnitude {action.Magnitude}) line {interpreter.CurrentLineNumber}");
            currentLineText.text = $"Строка: {interpreter.CurrentLineNumber}";

            bool success = ExecuteAction(action);
            if (!success)
            {
                errorText.text = $"<color=red>Ошибка: невозможно выполнить команду {action.Type} (шаг {step}). Нажмите 'Reset' чтобы пройти уровень заново.</color>";
                StopProgram();
                yield break;
            }

            // Ждём, пока робот завершит команду (анимацию)
            yield return new WaitUntil(() => !robot.IsMoving);
            if (lastActionResult == MoveResult.BlockedByWall)
            {
                errorText.text = "<color=red>Ошибка: робот упёрся в стену. Нажмите 'Reset', чтобы попробовать пройти уровень снова.</color>";
                StopProgram();
                yield break;
            }
            else if (lastActionResult == MoveResult.BlockedByObject)
            {
                errorText.text = "<color=red>Ошибка: робот столкнулся с препятствием. Нажмите 'Reset', чтобы попробовать пройти уровень снова.</color>";
                StopProgram();
                yield break;
            }
            // Для Finished обработается позже

            // Небольшая задержка для читаемости
            yield return new WaitForSeconds(0.2f);

            UpdateStatsUI();
        }

        if (interpreter.IsProgramEnded)
        {
            currentLineText.text = "Программа завершена";
            if (robot.CoinsCollected >= totalCoins || CheckFinishTile())
            {
                CompleteLevelSuccess();
            }
            else
            {
                errorText.text = "<color=orange>Программа завершена, но цель не достигнута! Нажмите 'Reset', чтобы попробовать пройти уровень снова.";
            }
        }
        isRunning = false;
        Debug.Log("ExecuteProgram: завершён");
    }

    private bool ExecuteAction(BotAction action)
    {
        switch (action.Type)
        {
            case ActionType.Forward:
                if (action.Magnitude > 0)
                    robot.MoveForward(action.Magnitude);
                else
                    Debug.LogWarning("Forward with 0 steps");
                return true;

            case ActionType.Backwards:
                if (action.Magnitude > 0)
                {
                    robot.TurnLeft(2); // 180 градусов
                    robot.MoveForward(action.Magnitude);
                    robot.TurnLeft(2); // 180 градусов
                }
                return true;

            case ActionType.Right:
                if (action.Magnitude > 0)
                    robot.TurnRight(action.Magnitude / 90); // magnitude в градусах
                return true;

            case ActionType.Left:
                if (action.Magnitude > 0)
                    robot.TurnLeft(action.Magnitude / 90);
                return true;

            case ActionType.None:
            case ActionType.EndProgram:
                return true;

            default:
                return false;
        }
    }
    // Переменные interpreter, sensorProvider уже объявлены в полях
}