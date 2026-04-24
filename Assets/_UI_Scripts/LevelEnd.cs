using UnityEngine;

public class LevelEnd : MonoBehaviour
{
    [SerializeField] private AlgorithmEvaluator evaluator;

    public void CompleteLevel(int oldStars)
    {
        Debug.Log("Level completed");

        if (evaluator != null)
        {
            evaluator.Evaluate();
        }
        else
        {
            Debug.LogError("AlgorithmEvaluator not assigned!");
        }
    }

    public void DebugCompleteLevel()
    {
        CompleteLevel(3);
    }
}