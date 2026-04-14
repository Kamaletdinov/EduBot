using UnityEngine;
using System.Collections;
using Plunt.Interpreter.Tests;

public class AlgorithmEvaluator : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GigaChatAPI api;
    [SerializeField] private BotkaInterpreterDebugger debugger;
    [SerializeField] private AlgorithmGrader grader;

    private string lastCode;
    private int lastStars;

    [ContextMenu("Evaluate Algorithm")]
    public void Evaluate()
    {
        if (api == null || debugger == null || grader == null)
        {
            Debug.LogError("References not set!");
            return;
        }

        StartCoroutine(EvaluateRoutine());
    }

    private IEnumerator EvaluateRoutine()
    {
        string code = debugger.GetSourceCode();

        lastCode = code;
        lastStars = grader.Evaluate(code);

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

        int levelIndex = GameData.currentLevelIndex;

        ProgressManager.SaveStars(levelIndex, lastStars);
        ProgressManager.SaveAlgorithm(levelIndex, lastCode);
        ProgressManager.SaveComment(levelIndex, response);

        Debug.Log("Result saved!");

        // Действительно ли прогрузка после подсчета нужна?
        // Не забыть прописать вызов этой процедуры после достижения финиша роботом
        //SceneManager.LoadScene("VictoryScene");

    }

    private void OnError(string error)
    {
        Debug.LogError(error);
    }

}