using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class VictoryScreen : MonoBehaviour
{
    [Header("UI References")]
    public Button nextLevelButton;
    public Button levelMenuButton;
    public Image[] stars;
    public Sprite starFull;
    public Sprite starEmpty;

    [Header("AI UI")]
    public TextMeshProUGUI commentText;

    [Header("Scene Indices")]
    public int firstLevelBuildIndex = 2;
    public int totalLevels = 5;

    private int currentLevel;

    void Start()
    {
        currentLevel = GameData.currentLevelIndex;
        if (currentLevel == 0) currentLevel = 1;

        var result = ProgressManager.GetLevelResult(currentLevel);
        SetStars(result.stars);

        LoadResults();
        HandleNextButton();

    }

    void LoadResults()
    {
        var result = ProgressManager.GetLevelResult(currentLevel);

        int starsToShow = result.stars;

        if (starsToShow <= 0)
        {
            starsToShow = ProgressManager.LoadStars(currentLevel);
        }

        SetStars(starsToShow);

        if (commentText != null)
        {
            commentText.text = string.IsNullOrEmpty(result.comment)
                ? "Нет рекомендаций"
                : result.comment;
        }
    }

    void HandleNextButton()
    {
        if (currentLevel >= totalLevels)
        {
            nextLevelButton.interactable = false;

            TextMeshProUGUI btnText = nextLevelButton.GetComponentInChildren<TextMeshProUGUI>();
            if (btnText != null) btnText.text = "��� ������ ��������";
        }
    }

    // count of stars
    public void SetStars(int earnedStars)
    {
        for (int i = 0; i < stars.Length; i++)
        {
            if (i < earnedStars)
            {
                stars[i].sprite = starFull;
            }
            else
            {
                stars[i].sprite = starEmpty;
            }
        }
    }

    public void OnNextLevel()
    {
        int currentSceneIndex = firstLevelBuildIndex + (currentLevel - 1);
        int nextSceneIndex = currentSceneIndex + 1;
        int lastLevelIndex = firstLevelBuildIndex + totalLevels - 1;

        if (currentLevel < totalLevels)
        {
            GameData.currentLevelIndex = currentLevel + 1;
            SceneManager.LoadScene(nextSceneIndex);
        }
        else
        {
            OnLevelMenu();
        }
    }

    public void OnLevelMenu()
    {
        SceneManager.LoadScene("LevelMenu");
    }

    public void OnMenu()
    {
        SceneManager.LoadScene(0);
    }
}