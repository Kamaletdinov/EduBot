using UnityEngine;
using System.Collections.Generic;

public class AlgorithmGrader : MonoBehaviour
{
    public int Stars { get; private set; }

    public float ComplexityScore { get; private set; }
    public int TotalCommands { get; private set; }
    public int LoopCount { get; private set; }
    public int IfCount { get; private set; }
    public int MoveCommands { get; private set; }
    public int TurnCommands { get; private set; }
    public int MissedCoins { get; set; }

    [SerializeField] private float baseThresholdEasy = 5f;
    [SerializeField] private float baseThresholdMedium = 10f;
    [SerializeField] private float difficultyGrowth = 1.5f;
    private int missedCoins = 0;

    public int Evaluate(string code)
    {
        Reset();

        string lower = code.ToLower();
        string[] lines = lower.Split('\n');

        Stack<float> loopStack = new Stack<float>();
        float currentMultiplier = 1f;

        foreach (var rawLine in lines)
        {
            string line = rawLine.Trim();

            if (string.IsNullOrEmpty(line)) continue;
            if (line.StartsWith("//")) continue;

            if (line.Contains("}"))
            {
                if (loopStack.Count > 0)
                {
                    currentMultiplier /= loopStack.Pop();
                }
                continue;
            }

            float localCost = 0f;

            if (line.Contains("вперед") || line.Contains("forward"))
            {
                localCost += 1f;
                TotalCommands++;
                MoveCommands++;
            }

            if (line.Contains("влево") || line.Contains("вправо") ||
                line.Contains("left") || line.Contains("right"))
            {
                localCost += 1.5f;
                TotalCommands++;
                TurnCommands++;
            }

            if (line.Contains("если") || line.Contains("if"))
            {
                localCost += 2f;
                IfCount++;
            }

            if (line.Contains("for"))
            {
                LoopCount++;

                float loopMultiplier = 0.7f;
                loopStack.Push(loopMultiplier);
                currentMultiplier *= loopMultiplier;
            }

            localCost *= currentMultiplier;

            ComplexityScore += localCost;
        }

        ComplexityScore += MissedCoins * 2f;

        Stars = CalculateStars();

        Debug.Log($"[Grader] Complexity: {ComplexityScore}");
        Debug.Log($"[Grader] Commands: {TotalCommands}");
        Debug.Log($"[Grader] Loops: {LoopCount}, Ifs: {IfCount}");
        Debug.Log($"[Grader] Stars: {Stars}/3");

        return Stars;
    }

    private int CalculateStars()
    {
        int level = GameData.currentLevelIndex;

        float multiplier = 1f + (level - 1) * difficultyGrowth;

        float easyThreshold = baseThresholdEasy * multiplier;
        float mediumThreshold = baseThresholdMedium * multiplier;

        if (ComplexityScore <= easyThreshold)
            return 3;

        if (ComplexityScore <= mediumThreshold)
            return 2;

        return 1;
    }

    private void Reset()
    {
        ComplexityScore = 0f;
        TotalCommands = 0;
        LoopCount = 0;
        IfCount = 0;
        Stars = 0;
        MoveCommands = 0;
        TurnCommands = 0;
    }

    public void SetMissedCoins(int value)
    {
        missedCoins = value;
    }

}