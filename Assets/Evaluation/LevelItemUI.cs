using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class LevelItemUI : MonoBehaviour
{
    public TextMeshProUGUI levelText;
    public Image[] stars;
    public GameObject lockOverlay;

    public Sprite starFull;
    public Sprite starEmpty;

    public void Setup(int level, int starsCount, bool locked)
    {
        levelText.text = $"Level {level}";

        for (int i = 0; i < stars.Length; i++)
        {
            stars[i].sprite = (i < starsCount) ? starFull : starEmpty;
        }

        lockOverlay.SetActive(locked);
    }
}