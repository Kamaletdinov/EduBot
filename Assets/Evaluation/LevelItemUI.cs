using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class LevelItemUI : MonoBehaviour
{
    public TextMeshProUGUI levelText;
    public TextMeshProUGUI algorithmText;
    public TextMeshProUGUI commentText;

    public Image[] stars;

    public Sprite starFull;
    public Sprite starEmpty;

    public void Setup(int level, int starsCount, string algorithm, string comment)
    {
        levelText.text = $"Level {level}";

        for (int i = 0; i < stars.Length; i++)
        {
            stars[i].sprite = (i < starsCount) ? starFull : starEmpty;
        }

        if (starsCount == 0)
        {
            algorithmText.text = "";
            commentText.text = "";
        }
        else
        {
            algorithmText.text = algorithm;
            commentText.text = comment;
        }
    }
}