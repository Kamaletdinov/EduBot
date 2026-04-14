using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class ResultsMenu : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private TextMeshProUGUI levelText;
    [SerializeField] private TextMeshProUGUI algorithmText;
    [SerializeField] private TextMeshProUGUI commentText;
    [SerializeField] private TextMeshProUGUI starsText;

    [Header("Navigation")]
    [SerializeField] private int currentLevel = 1;
    [SerializeField] private int totalLevels = 5;

    void Start()
    {
        ShowLevel(currentLevel);
    }

    public void NextLevel()
    {
        if (currentLevel < totalLevels)
        {
            currentLevel++;
            ShowLevel(currentLevel);
        }
    }

    public void PrevLevel()
    {
        if (currentLevel > 1)
        {
            currentLevel--;
            ShowLevel(currentLevel);
        }
    }

    void ShowLevel(int level)
    {
        var result = ProgressManager.GetLevelResult(level);

        levelText.text = $"Level {level}";
        algorithmText.text = result.algorithm;
        commentText.text = result.comment;
        starsText.text = $"⭐ {result.stars}/3";
    }
}