using UnityEngine;

public static class ProgressManager
{
    private const string STARS_PREFIX = "LevelStars_";
    private const string UNLOCKED_KEY = "UnlockedLevel";

    private const string ALGO_PREFIX = "LevelAlgo_";
    private const string COMMENT_PREFIX = "LevelComment_";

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

    public static void SaveAlgorithm(int levelIndex, string algorithm)
    {
        PlayerPrefs.SetString(ALGO_PREFIX + levelIndex, algorithm);
        PlayerPrefs.Save();
    }

    public static string LoadAlgorithm(int levelIndex)
    {
        return PlayerPrefs.GetString(ALGO_PREFIX + levelIndex, "Нет данных");
    }

    public static void SaveComment(int levelIndex, string comment)
    {
        PlayerPrefs.SetString(COMMENT_PREFIX + levelIndex, comment);
        PlayerPrefs.Save();
    }

    public static string LoadComment(int levelIndex)
    {
        return PlayerPrefs.GetString(COMMENT_PREFIX + levelIndex, "Нет комментария");
    }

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

}