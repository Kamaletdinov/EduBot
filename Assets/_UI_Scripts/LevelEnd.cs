using UnityEngine;
using UnityEngine.SceneManagement;

public class LevelEnd : MonoBehaviour
{
    [SerializeField] private AlgorithmEvaluator evaluator;

    public void CompleteLevel(int oldStars)
    {
        CompleteLevel(oldStars, null);
    }

    public void CompleteLevel(int oldStars, string code)
    {
        Debug.Log("Level completed");

        if (evaluator == null)
            evaluator = FindFirstObjectByType<AlgorithmEvaluator>();

        if (evaluator != null)
        {
            evaluator.Evaluate(oldStars, code);
        }
        else
        {
            Debug.LogError("AlgorithmEvaluator not assigned!");
            int levelIndex = GameData.currentLevelIndex;

            ProgressManager.SaveStars(levelIndex, oldStars);
            ProgressManager.SaveAlgorithm(levelIndex, code ?? "");
            ProgressManager.SaveComment(levelIndex, "AI suggestions are unavailable: level evaluator was not found.");
            ProgressManager.UnlockNextLevel(levelIndex);

            SceneManager.LoadScene("VictoryScreen");
        }
    }

    public void DebugCompleteLevel()
    {
        CompleteLevel(3);
    }
}
