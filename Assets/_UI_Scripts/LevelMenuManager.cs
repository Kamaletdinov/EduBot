using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class LevelMenuManager : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject levelButtonPrefab;
    [SerializeField] private Transform row1;
    [SerializeField] private Transform row2;

    [Header("Settings")]
    [SerializeField] private int totalLevels = 5;
    [SerializeField] private int firstLevelBuildIndex = 2;

    public Sprite starFull;
    public Sprite starEmpty;

    void Start()
    {
        CreateLevelButtons();
    }

    void CreateLevelButtons()
    {
        // removing the old buttons
        ClearRow(row1);
        ClearRow(row2);

        // number of buttons in a row
        int countRow1 = Mathf.Min(3, totalLevels);
        int countRow2 = totalLevels - countRow1; 

        for (int i = 1; i <= countRow1; i++)
        {
            CreateButton(i, row1);
        }
        for (int i = countRow1 + 1; i <= totalLevels; i++)
        {
            CreateButton(i, row2);
        }
    }

    void CreateButton(int levelNumber, Transform parentRow)
    {
        GameObject btnObj = Instantiate(levelButtonPrefab, parentRow);

        // naming the button
        TextMeshProUGUI buttonText = btnObj.GetComponentInChildren<TextMeshProUGUI>();
        if (buttonText != null) 
            buttonText.text = levelNumber.ToString();

        int stars = ProgressManager.LoadStars(levelNumber);
        SetStars(btnObj, stars);

        Button btn = btnObj.GetComponent<Button>();
        if (btn != null)
        {
            // btn.interactable = (levelNumber <= ProgressManager.GetUnlockedLevel());
            btn.onClick.AddListener(() => LoadLevel(levelNumber));
        }
    }

    void ClearRow(Transform row)
    {
        foreach (Transform child in row)
        {
            Destroy(child.gameObject);
        }
    }

    void SetStars(GameObject button, int starsCount)
    {
        Image[] images = button.GetComponentsInChildren<Image>();

        Image star1 = System.Array.Find(images, img => img.name == "star1");
        Image star2 = System.Array.Find(images, img => img.name == "star2");
        Image star3 = System.Array.Find(images, img => img.name == "star3");

        star1.sprite = starsCount >= 1 ? starFull : starEmpty;
        star2.sprite = starsCount >= 2 ? starFull : starEmpty;
        star3.sprite = starsCount >= 3 ? starFull : starEmpty;
    }

    void LoadLevel(int levelIndex)
    {
        // Passing the level number to a static variable (for the victory screen)
        GameData.currentLevelIndex = levelIndex;

        // Loading the level
        int sceneBuildIndex = firstLevelBuildIndex + (levelIndex - 1);
        SceneManager.LoadScene(sceneBuildIndex);
    }

    public void BackToMainMenu()
    {
        SceneManager.LoadScene(0); // scene MainMenu (0)
    }
}