using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class HelpPanController : MonoBehaviour
{
    [Header("UI элементы")]
    public Button[] tabButtons;
    public TextMeshProUGUI contentText;
    [TextArea(5, 30)]
    public string[] tabTexts;

    private Color normalColor = new Color(0.8f, 0.8f, 0.8f);
    private Color selectedColor = Color.white;
    private Button activeButton;

    void Start()
    {
        // Назначаются обработчики и настраиваем цвета кнопок
        for (int i = 0; i < tabButtons.Length; i++)
        {
            int index = i;
            tabButtons[i].onClick.AddListener(() => SelectTab(index));

            // сохраним исходные цвета
            var colors = tabButtons[i].colors;
            colors.normalColor = normalColor;
            colors.selectedColor = selectedColor;
            tabButtons[i].colors = colors;
        }

        // Активируем первую вкладку
        SelectTab(0);
    }

    public void SelectTab(int tabIndex)
    {
        if (tabIndex < 0 || tabIndex >= tabButtons.Length) return;

        // Обновляем текст + добавляем подсветку синтаксиса к нему
        string rawText = tabTexts[tabIndex];
        string highlighted = SyncHighlightScript.HighlightSyntax(rawText);
        contentText.text = highlighted;

        // Меняем визуал кнопок обратно на исходный
        if (activeButton != null)
        {
            var colors = activeButton.colors;
            colors.normalColor = normalColor;
            activeButton.colors = colors;
        }

        activeButton = tabButtons[tabIndex];
        var newColors = activeButton.colors;
        newColors.normalColor = selectedColor;
        activeButton.colors = newColors;
    }

    public void LoadLevelMenu()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene("LevelMenu");
    }
}
