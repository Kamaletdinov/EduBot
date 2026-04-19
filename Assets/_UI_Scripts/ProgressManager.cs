using UnityEngine;

public static class ProgressManager
{
    private const string STARS_PREFIX = "LevelStars_";
    private const string UNLOCKED_KEY = "UnlockedLevel";
    private const string ALGO_PREFIX = "LevelAlgo_";
    private const string COMMENT_PREFIX = "LevelComment_";
    private const string CODE_PREFIX = "LevelCode_"; // для совместимости со старыми сохранениями

    // ==================== ЗВЁЗДЫ ====================
    public static void SaveStars(int levelIndex, int stars)
    {
        int current = LoadStars(levelIndex);
        if (stars > current)
        {
            PlayerPrefs.SetInt(STARS_PREFIX + levelIndex, stars);
            PlayerPrefs.Save();
        }
    }

    public static int LoadStars(int levelIndex)
    {
        return PlayerPrefs.GetInt(STARS_PREFIX + levelIndex, 0);
    }

    // ==================== РАЗБЛОКИРОВКА УРОВНЕЙ ====================
    public static void UnlockNextLevel(int completedLevel)
    {
        int maxUnlocked = PlayerPrefs.GetInt(UNLOCKED_KEY, 1);
        if (completedLevel >= maxUnlocked && completedLevel < 5)
        {
            PlayerPrefs.SetInt(UNLOCKED_KEY, completedLevel + 1);
            PlayerPrefs.Save();
        }
    }

    public static int GetUnlockedLevel()
    {
        return PlayerPrefs.GetInt(UNLOCKED_KEY, 1);
    }

    // ==================== АЛГОРИТМ / КОД ====================
    // Новый метод (из ветки master)
    public static void SaveAlgorithm(int levelIndex, string algorithm)
    {
        PlayerPrefs.SetString(ALGO_PREFIX + levelIndex, algorithm);
        PlayerPrefs.Save();
    }

    public static string LoadAlgorithm(int levelIndex)
    {
        return PlayerPrefs.GetString(ALGO_PREFIX + levelIndex, "Нет данных");
    }

    // Старый метод (из ветки feature/ui) – для совместимости вызывает SaveAlgorithm
    public static void SaveCode(int levelIndex, string code)
    {
        SaveAlgorithm(levelIndex, code); // используем единое хранилище
    }

    public static string LoadCode(int levelIndex)
    {
        return LoadAlgorithm(levelIndex);
    }

    // ==================== КОММЕНТАРИИ ====================
    public static void SaveComment(int levelIndex, string comment)
    {
        PlayerPrefs.SetString(COMMENT_PREFIX + levelIndex, comment);
        PlayerPrefs.Save();
    }

    public static string LoadComment(int levelIndex)
    {
        return PlayerPrefs.GetString(COMMENT_PREFIX + levelIndex, "Нет комментария");
    }

    // ==================== СТРУКТУРА ДАННЫХ УРОВНЯ ====================
    public struct LevelResult
    {
        public int stars;
        public string algorithm;
        public string comment;

        public LevelResult(int stars, string algorithm, string comment)
        {
            this.stars = stars;
            this.algorithm = algorithm;
            this.comment = comment;
        }
    }

    public static LevelResult GetLevelResult(int levelIndex)
    {
        int stars = LoadStars(levelIndex);
        string algo = LoadAlgorithm(levelIndex);
        string comment = LoadComment(levelIndex);
        return new LevelResult(stars, algo, comment);
    }

    // ==================== СБРОС ПРОГРЕССА ====================
    // Полный сброс всех данных (включая настройки)
    public static void ResetProgress()
    {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
    }

    // Сброс только игрового прогресса (звёзды, разблокировка, алгоритмы, комментарии, коды)
    public static void ResetGameProgress()
    {
        for (int i = 1; i <= 5; i++) // если уровней больше, измените предел
        {
            PlayerPrefs.DeleteKey(STARS_PREFIX + i);
            PlayerPrefs.DeleteKey(ALGO_PREFIX + i);
            PlayerPrefs.DeleteKey(COMMENT_PREFIX + i);
            PlayerPrefs.DeleteKey(CODE_PREFIX + i); // на случай старых сохранений
        }
        PlayerPrefs.DeleteKey(UNLOCKED_KEY);
        PlayerPrefs.Save();
    }
}