using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using Plunt.Interpreter.Core;
using Plunt.Interpreter.Actions;
using Plunt.Interpreter.Sensors;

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

    // Статистика
    private int totalCoins = 0;
    private int stepsTaken = 0; // шаги если захотим учитывать в дальнейшем

    void Start()
    {
        sensorProvider = new SensorProvider(tileMap, robot);
        interpreter = new BotkaInterpreter(sensorProvider);

        // Подсчёт монет на уровне
        totalCoins = CountTotalCoins();

        robot.OnCoinCollected += OnCoinCollected;
        robot.OnCommandDone += OnRobotCommandDone;

        // Связываем с кнопками UI
        runButton.onClick.AddListener(RunProgram);
        stopButton.onClick.AddListener(StopProgram);
        resetButton.onClick.AddListener(ResetLevel);
        clearButton.onClick.AddListener(() => codeInput.text = "");

        UpdateStatsUI();
    }

    void OnDestroy()
    {
        if (interpreter != null)
            interpreter.Dispose();
        if (robot != null)
        {
            robot.OnCoinCollected -= OnCoinCollected;
            robot.OnCommandDone -= OnRobotCommandDone;
        }
    }

    //тест
    public void TestMove()
    {
        if (robot != null)
        {
            robot.MoveForward(1);
            robot.MoveForward(1);
            Debug.Log("Тест движения: робот должен сделать шаг");
        }
        else
        {
            Debug.LogError("Robot не назначен в LevelInterpreter!");
        }
    }

    private int CountTotalCoins()
    {
        // Ищем все объекты с тегом coin_tile/через Map
        GameObject[] coins = GameObject.FindGameObjectsWithTag("coin_tile");
        return coins.Length;
    }

    private void OnCoinCollected(int collectedCount)
    {
        UpdateStatsUI();
        // Проверка, все ли монеты собраны
        if (collectedCount >= totalCoins && totalCoins > 0)
        {
            CompleteLevelSuccess();
        }
    }

    private void OnRobotCommandDone(MoveResult result)
    {
        // Если команда завершилась с Finished – уровень пройден
        if (result == MoveResult.Finished)
        {
            CompleteLevelSuccess();
        }
    }

    private void CompleteLevelSuccess()
    {
        if (levelEnd != null && !isRunning) // не вызываем повторно
        {
            StopProgram();
            int stars = CalculateStars(); // пока всегда 3
            levelEnd.CompleteLevel(stars);
        }
    }

    //------------ Загрузка и выполнение программы ---------------------
    public void RunProgram()
    {
        if (isRunning) return;

        string source = codeInput.text;
        if (string.IsNullOrWhiteSpace(source))
        {
            errorText.text = "Введите программу!";
            return;
        }

        try
        {
            interpreter.LoadSourceCode(source);
            errorText.text = "";
            isRunning = true;
            executionCoroutine = StartCoroutine(ExecuteProgram());
        }
        catch (System.Exception ex)
        {
            errorText.text = $"Ошибка: {ex.Message}";
        }
    }

    private IEnumerator ExecuteProgram()
    {
        int step = 0;
        while (!interpreter.IsProgramEnded && isRunning)
        {
            BotAction action = interpreter.Next();
            step++;
            currentLineText.text = $"Строка: {interpreter.CurrentLineNumber}";

            bool success = ExecuteAction(action);
            if (!success)
            {
                errorText.text = $"Ошибка на шаге {step}: невозможно выполнить {action.Type}";
                StopProgram();
                yield break;
            }

            // Ждём, пока робот завершит команду (анимацию)
            yield return new WaitUntil(() => !robot.IsMoving);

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
                errorText.text = "Программа завершена, но цель не достигнута!";
            }
        }
        isRunning = false;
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
                /* Если у робота нет метода Backwards, можно развернуть и идти вперёд
                   Но проще – реализовать метод Backwards в RobotController, либо имитировать.
                   Пока сделаем заглушку – просто повернуть на 180 и пройти вперёд. */
                if (action.Magnitude > 0)
                {
                    robot.TurnLeft(2); // 180 градусов
                    robot.MoveForward(action.Magnitude);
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

    private bool CheckFinishTile()
    {
        Vector2Int pos = tileMap.RobotGridPosition;
        TileData tile = tileMap.GetTile(pos);
        return tile != null && tile.Type == TileType.End;
    }

    private int CalculateStars()
    {
        // Можно вычислить на основе шагов, но пока всегда 3
        return 3;
    }

    private void UpdateStatsUI()
    {
        if (statsText != null)
            statsText.text = $"Монет: {robot.CoinsCollected}/{totalCoins}\nШагов: ???"; // шаги можно добавить в RobotController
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
        // Перезагружаем сцену (проще всего)
        UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }
}