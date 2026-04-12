using UnityEngine;
using TMPro;

public class EvaluationMenu : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI text;

    public void ShowLevel(int levelIndex)
    {
        var result = ProgressManager.GetLevelResult(levelIndex);

        text.text =
        $@"LEVEL {levelIndex}

⭐ Stars: {result.stars}/3

--- Algorithm ---
{result.algorithm}

--- AI Suggestions ---
{result.comment}";
    }
}