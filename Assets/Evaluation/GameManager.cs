using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("Level Settings")]
    public string victorySceneName = "VictoryScene";

    [Header("Coins")]
    public int totalCoinsOnLevel = 0;
    private int collectedCoins = 0;


    private bool levelFinished = false;

    void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    public void RegisterCoin()
    {
        totalCoinsOnLevel++;
    }

    public void CollectCoin()
    {
        collectedCoins++;
    }

    public int GetMissedCoins()
    {
        return totalCoinsOnLevel - collectedCoins;
    }

    public void FinishLevel()
    {
        if (levelFinished) return;
        levelFinished = true;

        Debug.Log("LEVEL FINISHED");

        var evaluator = FindObjectOfType<AlgorithmEvaluator>();
        var grader = FindObjectOfType<AlgorithmGrader>();

        if (grader != null)
        {
            grader.SetMissedCoins(GetMissedCoins());
        }

        if (evaluator != null)
        {
            evaluator.Evaluate();
        }

        SceneManager.LoadScene(7);
    }
}