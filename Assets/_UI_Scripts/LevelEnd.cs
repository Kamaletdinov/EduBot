using UnityEngine;
using UnityEngine.SceneManagement;

public class LevelEnd : MonoBehaviour
{
    public void CompleteLevel(int stars)
    {

        int levelIndex = GameData.currentLevelIndex;
        ProgressManager.SaveStars(levelIndex, stars);
        Debug.Log($"Сохраняем звёзды для уровня {levelIndex}: {stars}");
        
        ProgressManager.UnlockNextLevel(levelIndex);
        Debug.Log($"Новый разблокированный уровень: {ProgressManager.GetUnlockedLevel()}");

        GameData.earnedStars = stars;
        Debug.Log($"Загрузка VictoryScreen, уровень {levelIndex}, звёзд {stars}");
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
