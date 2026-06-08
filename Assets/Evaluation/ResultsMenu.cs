using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class ResultsMenu : MonoBehaviour
{
    [Header("Setup")]
    [SerializeField] private GameObject levelItemPrefab;
    [SerializeField] private Transform container;

    [SerializeField] private int totalLevels = 5;

    void Start()
    {
        GenerateLevels();
    }

    void GenerateLevels()
    {
        for (int i = 1; i <= totalLevels; i++)
        {
            CreateLevelItem(i);
        }
    }

    void CreateLevelItem(int level)
    {

        var result = ProgressManager.GetLevelResult(level);
        if (result.stars == 0)
            return;

        GameObject item = Instantiate(levelItemPrefab, container);

        int unlocked = ProgressManager.GetUnlockedLevel();

        var ui = item.GetComponent<LevelItemUI>();

        ui.Setup(
            level,
            result.stars,
            result.algorithm,
            result.comment
        );
    }

    public void BackToMainMenu()
    {
        SceneManager.LoadScene(0);
    }

}