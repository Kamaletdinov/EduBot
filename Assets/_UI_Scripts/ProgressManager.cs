using UnityEngine;

public static class ProgressManager
{
    private const string STARS_PREFIX = "LevelStars_";
    private const string UNLOCKED_KEY = "UnlockedLevel";

    // save the stars (only if there are more new ones, in case of repeated passage)
    public static void SaveStars(int levelIndex, int stars)
    {
        int current = LoadStars(levelIndex);
        if (stars > current)
        {
            PlayerPrefs.SetInt(STARS_PREFIX + levelIndex, stars);
            PlayerPrefs.Save();
        }
    }

    // displaying stars
    public static int LoadStars(int levelIndex)
    {
        return PlayerPrefs.GetInt(STARS_PREFIX + levelIndex, 0);
    }

    // unlock next level in the end of actual
    public static void UnlockNextLevel(int completedLevel)
    {
        int maxUnlocked = PlayerPrefs.GetInt(UNLOCKED_KEY, 1);
        if (completedLevel >= maxUnlocked && completedLevel < 5)
        {
            PlayerPrefs.SetInt(UNLOCKED_KEY, completedLevel + 1);
            PlayerPrefs.Save();
        }
    }

    // the maximum open-level index
    public static int GetUnlockedLevel()
    {
        return PlayerPrefs.GetInt(UNLOCKED_KEY, 1);
    }

    public static void ResetProgress()
    {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
    }

    // методы для сохранения кода игрока
    public static void SaveCode(int levelIndex, string code)
    {
        PlayerPrefs.SetString("LevelCode_" + levelIndex, code);
        PlayerPrefs.Save(); // сразу записываем на диск
    }

    public static string LoadCode(int levelIndex)
    {
        return PlayerPrefs.GetString("LevelCode_" + levelIndex, "");
    }

    public static void ResetGameProgress()
    {
        // Удаляем звёзды и код для всех уровней (например, для 5 уровней)
        for (int i = 1; i <= 5; i++)
        {
            PlayerPrefs.DeleteKey(STARS_PREFIX + i);
            PlayerPrefs.DeleteKey("LevelCode_" + i);
        }
        PlayerPrefs.DeleteKey(UNLOCKED_KEY);
        PlayerPrefs.Save();
    }
}