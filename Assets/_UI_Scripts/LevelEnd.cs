using UnityEngine;
using UnityEngine.SceneManagement;

public class LevelEnd : MonoBehaviour
{
    public void CompleteLevel(int stars)
    {

        int levelIndex = GameData.currentLevelIndex;
        ProgressManager.SaveStars(levelIndex, stars);
        ProgressManager.UnlockNextLevel(levelIndex);

        GameData.earnedStars = stars;
        SceneManager.LoadScene("VictoryScreen"); 
             
        //здесь ещё будет сохранение прогресса (код игрока)
    }

    // Временный метод для тестирования (можно повесить на кнопку на сцене уровня)
    public void DebugCompleteLevel()
    {
        GameData.earnedStars = 3;   // или другое число (0..3) при условии...
        CompleteLevel(3); // пока завершение с 3 звёздами
    }
}
