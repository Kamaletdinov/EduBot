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
    private bool programExecuted = false; // ����, ��� ��������� ��� ���� �������� ��������

    // ����������
    private int totalCoins = 0;
    private int stepsTaken = 0; // ���� ���� ������� ��������� � ����������

    private bool levelCompleted = false;   // ���� ���������� (������� ��� ����� ������)
    private bool isCompleting = false;     // ��������� ����, ��� ��� ������� ������� ����������

    private MoveResult lastActionResult = MoveResult.Success; //��� ������ ��������� ��� �������

    // ==================== ��������� ���� =========================
    void Start()
    {
        sensorProvider = new SensorProvider(tileMap, robot);
        interpreter = new BotkaInterpreter(sensorProvider);

        robot.OnStepDone += OnRobotStepDone;

        // ������� ����� �� ������
        totalCoins = CountTotalCoins();

        /// <summary>
        /// ��� ���������� ����
        /// </summary>
        /// <returns></returns>

        // �������� �� ��������� ������
        codeInput.onValueChanged.AddListener(OnCodeChanged);
        // �������� ������������ ���� ��� �������� ������
        string savedCode = ProgressManager.LoadCode(GameData.currentLevelIndex);
        if (!string.IsNullOrEmpty(savedCode))
        {
            codeInput.text = savedCode;
        }

        robot.OnCoinCollected += OnCoinCollected;
        robot.OnCommandDone += OnRobotCommandDone;

        // ��������� � �������� UI
        runButton.onClick.AddListener(RunProgram);
        stopButton.onClick.AddListener(StopProgram);
        resetButton.onClick.AddListener(ResetLevel);
        clearButton.onClick.AddListener(() => codeInput.text = "");

        errorText.text = "<color=yellow>������� ���������</color>";
        UpdateStatsUI();
    }

    void OnDestroy()
    {
        if (interpreter != null)
            //    !!!! ������ ���� �������� ������ ��� ������������ ��������������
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

    // ==================== ��������� ������ ��� ������ ====================

    //------------ �������� � ���������� ��������� ---------------------

    public void RunProgram()
    {
        if (isRunning || programExecuted) return; //������ ��������� �������� 
        string source = codeInput.text;
      
        if (string.IsNullOrWhiteSpace(source))
        {
            errorText.text = "<color=yellow>������� ���������!</color>";
            return;
        }
        errorText.text = "";
        isRunning = true;
        programExecuted = true;          // ����������, ��� ��������� ��� ���� �������� 1 ���
        runButton.interactable = false;  // ������ ������ Run ���������� 
        // ===== ���������� ��������� ������ (��������������� ����� ����������� �������������) =====

        ///executionCoroutine = StartCoroutine(ExecuteCustomProgram(source));

        // ==================================================

        // ===== ������������ ������������� =====
        // ���� ��� ���-�������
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
            errorText.text = $"<color=red>������ � ����: {ex.Message}</color>";
            isRunning = false;
            return;
        }
    }

    public void StopProgram()
    {
        if (executionCoroutine != null)
            StopCoroutine(executionCoroutine);
        isRunning = false;
        currentLineText.text = "�����������";
    }

    public void ResetLevel()
    {
        StopProgram();
        //����� ������ ��� �������� ������
        levelCompleted = false;
        isCompleting = false;
        programExecuted = false; 
        runButton.interactable = true; // ���������� ������ Run
        // ������������� ����� (����� �����)
        UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }

    public void GoToMainMenu()
    {
        // ��������� ���������� ��������, ���� �� �������
        StopProgram();
        // ���������� ����� ���������� ������ (����� ��� ��������� ������� ������ �� ���� �����)
        levelCompleted = false;
        isCompleting = false;
        // ��������� ������� ����
        SceneManager.LoadScene(0);
    }

    //���� ������ 
    public void TestMove()
    {
        if (robot != null)
        {
            robot.TurnLeft(1);
            robot.MoveForward(1);
            Debug.Log("���� ��������: ����� ������ ������� ���");
        }
        else
        {
            Debug.LogError("Robot �� �������� � LevelInterpreter!");
        }
    }

    // ==================== ����������� ������� ������ � UI ================
    private void OnCoinCollected(int collectedCount)
    {
        UpdateStatsUI();
        // ��������, ��� �� ������ �������
        if (collectedCount >= totalCoins && totalCoins > 0)
        {
            levelCompleted = true; // ���� ����������
            Debug.Log("��� ������ �������. ��� ��������� ������");
            //CompleteLevelSuccess();
        }
    }

    private void OnRobotCommandDone(MoveResult result)
    {
        // ���� ������� ����������� � Finished � ������� �������
        lastActionResult = result;
        Debug.Log($"[LevelInterpreter] OnRobotCommandDone: {result}");
        if (result == MoveResult.Finished)
        {
            levelCompleted = true;
            Debug.Log("����� ������ ������. ��� ��������� ������.");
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
    /// ��� ���������� ����
    /// </summary>
    /// <returns></returns>
    private void OnCodeChanged(string newCode)
    {
        // ��������� ��� ��� ������ ���������
        ProgressManager.SaveCode(GameData.currentLevelIndex, newCode);
    }

    private void UpdateStatsUI()
    {
        if (statsText != null)
            statsText.text = $"�����: {robot.CoinsCollected}/{totalCoins}";
    }

    // ==================== ��������������� ������ (�����) =================
    private int CountTotalCoins()
    {
        // ���� ��� ������� � ����� coin_tile/����� Map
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
            stars += 3; // 3 ������ �� ��� ������
                        // ��� �������...
                        // ����� ��������� �� ������ �����, �� ���� 
        return stars;
    }

    private void CompleteLevelSuccess()
    {
        Debug.Log($"CompleteLevelSuccess: levelEnd = {levelEnd?.name ?? "null"}, isRunning = {isRunning}");
        if (levelEnd != null)
        {
            ProgressManager.SaveCode(GameData.currentLevelIndex, codeInput.text); // ������������ ���������� ���� ������
            int stars = CalculateStars();
            Debug.Log($"����� levelEnd.CompleteLevel �� ������� {stars}");
            errorText.text = $"<color=green>������� �������! �������� {stars} ������.</color>";
            levelEnd.CompleteLevel(stars, codeInput.text);
        }
        else
        {
            Debug.LogError("LevelEnd �� �������� � ����������");
        }
    }

    // ==================== ��������� ������ (��������� ������) ==============
    private IEnumerator ExecuteCustomProgram(string source)
    {
        string[] lines = source.Split('\n');
        List<CustomCommand> commands = ParseCommands(lines);

        int step = 0;
        for (int i = 0; i < commands.Count; i++)
        {
            var cmd = commands[i];
            currentLineText.text = $"������: {cmd.LineNumber} (������� {step + 1})";
            // ��������� ������: ����� ������ ���� ���� � InputField, �� ����� ���� ������ �����
            bool success = ExecuteCustomCommand(cmd);
            if (!success)
            {
                errorText.text = $"������ �� ������ {cmd.LineNumber}: {cmd.RawText}";
                yield break;
            }
            step++;
            yield return new WaitUntil(() => !robot.IsMoving);
            yield return new WaitForSeconds(0.2f);
            UpdateStatsUI();
        }
        currentLineText.text = "��������� ���������";

        // ���������� ��������� �������� ���������� �������� (�� ������, ���� ��� ��� ���)
        while (robot.IsMoving)
            yield return null;

        // ������ ���������, ���������� �� ����
        if (levelCompleted && !isCompleting)
        {
            isCompleting = true;
            CompleteLevelSuccess();
        }
        else if (!levelCompleted)
        {
            errorText.text = "��������� ���������, �� ���� �� ����������!";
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
            if (line.StartsWith("@")) continue; // ���������� ���� @start, @end 

            // ������� ����� � ������� � �����?
            if (line.EndsWith(";")) line = line.Substring(0, line.Length - 1);

            // ��������� ������ "������� N"
            if (line.StartsWith("�������"))
            {
                var parts = line.Split(' ');
                if (parts.Length >= 2 && int.TryParse(parts[1], out int count))
                {
                    repeatCount = count;
                    repeatBlock = new List<CustomCommand>();
                    continue;
                }
            }
            else if (line == "�����")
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

            // ���� �� ������ ����� ����������, ��������� � ����
            if (repeatBlock != null)
            {
                repeatBlock.Add(ParseSingleCommand(line, i + 1));
            }
            else
            {
                commands.Add(ParseSingleCommand(line, i + 1));
            }
        }
        Debug.Log($"������ ����������: {commands.Count}");
        foreach (var c in commands) Debug.Log($"{c.Type} {c.Value}");
        return commands;
    }

    private CustomCommand ParseSingleCommand(string line, int lineNum)
    {
        var cmd = new CustomCommand { RawText = line, LineNumber = lineNum };
        if (line.StartsWith("forward") || line.StartsWith("������"))
        {
            cmd.Type = "forward";
            var parts = line.Split(' ');
            cmd.Value = parts.Length > 1 ? int.Parse(parts[1]) : 1;
        }
        else if (line.StartsWith("backward") || line.StartsWith("�����"))
        {
            cmd.Type = "backward";
            var parts = line.Split(' ');
            cmd.Value = parts.Length > 1 ? int.Parse(parts[1]) : 1;
        }
        else if (line.StartsWith("left") || line.StartsWith("�����"))
        {
            cmd.Type = "left";
            var parts = line.Split(' ');
            cmd.Value = parts.Length > 1 ? int.Parse(parts[1]) : 1;
        }
        else if (line.StartsWith("right") || line.StartsWith("������"))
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
                robot.MoveBackward(cmd.Value);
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
        public int Value;    // ���������� �����/�������� ��� ����� ����������
        public int LineNumber;
        public string RawText;
    }

    /// <summary>
    /// ���, ��� ���� �������� ������������� ��� UI � ���� ����� �������� ��� ������.
    /// ����� ������������ �� ��������������� ��������������� ������ ����� ���������� ��� ������� ��� ����� ����.
    /// </summary>
    /// <returns></returns>

    // ==================== ������������ ������������� (BotkaInterpreter) ====================

    private IEnumerator ExecuteProgram()
    {
        Debug.Log("ExecuteProgram: ����� ����������");
        int step = 0;
        while (!interpreter.IsProgramEnded && isRunning)
        {
            BotAction action = interpreter.Next();
            step++;
            Debug.Log($"Step {step}: {action.Type} (magnitude {action.Magnitude}) line {interpreter.CurrentLineNumber}");
            currentLineText.text = $"������: {interpreter.CurrentLineNumber}";

            if (action.Type == ActionType.ParseError)
            {
                errorText.text = $"<color=red>������ ���������: {action.Description}\n������� 'Reset' ����� ����������.</color>";
                StopProgram();
                yield break;
            }

            bool success = ExecuteAction(action);
            if (!success)
            {
                errorText.text = $"<color=red>������: ���������� ��������� ������� {action.Type} (��� {step}). ������� 'Reset' ����� ������ ������� ������.</color>";
                StopProgram();
                yield break;
            }

            // ���, ���� ����� �������� ������� (��������)
            yield return new WaitUntil(() => !robot.IsMoving);
            if (lastActionResult == MoveResult.BlockedByWall)
            {
                errorText.text = "<color=red>������: ����� ����� � �����. ������� 'Reset', ����� ����������� ������ ������� �����.</color>";
                StopProgram();
                yield break;
            }
            else if (lastActionResult == MoveResult.BlockedByObject)
            {
                errorText.text = "<color=red>������: ����� ���������� � ������������. ������� 'Reset', ����� ����������� ������ ������� �����.</color>";
                StopProgram();
                yield break;
            }
            // ��� Finished ������������ �����

            // ��������� �������� ��� ����������
            yield return new WaitForSeconds(0.2f);

            UpdateStatsUI();
        }

        if (interpreter.IsProgramEnded)
        {
            currentLineText.text = "��������� ���������";
            if (robot.CoinsCollected >= totalCoins || CheckFinishTile())
            {
                CompleteLevelSuccess();
            }
            else
            {
                errorText.text = "<color=orange>��������� ���������, �� ���� �� ����������! ������� 'Reset', ����� ����������� ������ ������� �����.";
            }
        }
        isRunning = false;
        Debug.Log("ExecuteProgram: ��������");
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
                    robot.MoveBackward(action.Magnitude);
                return true;

            case ActionType.Right:
                if (action.Magnitude > 0)
                    robot.TurnRight(action.Magnitude / 90); // magnitude � ��������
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
    // ���������� interpreter, sensorProvider ��� ��������� � �����
}