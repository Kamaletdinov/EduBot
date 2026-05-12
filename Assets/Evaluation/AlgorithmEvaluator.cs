using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using Plunt.Interpreter.Tests;
using UnityEngine.UI;
using TMPro;

public class AlgorithmEvaluator : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GigaChatAPI api;
    [SerializeField] private TextMeshProUGUI codeText;
    [SerializeField] private AlgorithmGrader grader;

    private string lastCode;
    private int lastStars;
    private string fallbackCode;
    private int fallbackStars = -1;

    [ContextMenu("Evaluate Algorithm")]
    public void Evaluate()
    {
        Evaluate(-1, null);
    }

    public void Evaluate(int stars, string code = null)
    {
        if (codeText == null || grader == null)
        {
            Debug.LogWarning("AlgorithmEvaluator references are not fully set. Using fallback level result.");
            lastCode = code ?? "";
            lastStars = Mathf.Max(stars, 0);
            FinishEvaluation("AI suggestions are unavailable: evaluator is not configured.");
            return;
        }

        fallbackStars = stars;
        fallbackCode = code;
        StartCoroutine(EvaluateRoutine());
    }

    private IEnumerator EvaluateRoutine()
    {
        string code = !string.IsNullOrEmpty(fallbackCode)
            ? fallbackCode
            : codeText.text;

        lastCode = code;
        lastStars = grader != null
            ? grader.Evaluate(code)
            : Mathf.Max(fallbackStars, 0);

        string payload =
        $@"Algorithm:
        {code}

        Analysis:
        TotalCommands: {grader.TotalCommands}
        Loops: {grader.LoopCount}
        Ifs: {grader.IfCount}
        Complexity: {grader.ComplexityScore}

        Stars: {lastStars}/3";

        Debug.Log("Sending to AI:\n" + payload);

        if (api == null)
        {
            Debug.LogWarning("GigaChatAPI not assigned. Opening VictoryScreen without AI suggestions.");
            FinishEvaluation("AI suggestions are unavailable: service is not configured.");
            yield break;
        }

        yield return api.SendAlgorithm(
            payload,
            OnSuccess,
            OnError
        );
    }

    private void OnSuccess(string response)
    {
        
        Debug.Log("=== AI SUGGESTIONS ===");
        Debug.Log(response);

        FinishEvaluation(response);

    }

    private void OnError(string error)
    {
        Debug.LogError(error);
        FinishEvaluation("AI suggestions are unavailable: " + error);
    }

    private void FinishEvaluation(string comment)
    {
        int levelIndex = GameData.currentLevelIndex;

        ProgressManager.SaveStars(levelIndex, lastStars);
        ProgressManager.SaveAlgorithm(levelIndex, lastCode);
        ProgressManager.SaveComment(levelIndex, comment);
        ProgressManager.UnlockNextLevel(levelIndex);

        SceneManager.LoadScene("VictoryScreen");
    }

}
