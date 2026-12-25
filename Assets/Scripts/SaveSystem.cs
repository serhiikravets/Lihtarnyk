using UnityEngine;

/// <summary>Збереження зірок і гучності між запусками гри (PlayerPrefs).</summary>
public static class SaveSystem
{
    public const int LevelCount = 3;

    /// <summary>Префікс ключів. Демонстрація має власний, тому не змінює прогрес гравця.</summary>
    public static string Profile { get; set; } = "";

    public static void SaveResult(int level, int stars)
    {
        // Гірший результат не затирає кращий.
        if (stars <= GetStars(level)) return;
        PlayerPrefs.SetInt(Profile + "stars" + level, stars);
        PlayerPrefs.Save();
    }

    public static int GetStars(int level) => PlayerPrefs.GetInt(Profile + "stars" + level, 0);

    /// <summary>Перший рівень відкрито завжди, інші – після проходження попереднього.</summary>
    public static bool IsUnlocked(int level) => level <= 1 || GetStars(level - 1) > 0;

    /// <summary>x – музика, y – звуки, значення від 0 до 1.</summary>
    public static Vector2 GetVolume() =>
        new Vector2(PlayerPrefs.GetFloat(Profile + "music", 0.6f), PlayerPrefs.GetFloat(Profile + "sound", 0.8f));

    public static void SaveVolume(float music, float sound)
    {
        PlayerPrefs.SetFloat(Profile + "music", music);
        PlayerPrefs.SetFloat(Profile + "sound", sound);
        PlayerPrefs.Save();
    }

    public static void Clear()
    {
        for (int level = 1; level <= LevelCount; level++) PlayerPrefs.DeleteKey(Profile + "stars" + level);
        PlayerPrefs.DeleteKey(Profile + "music");
        PlayerPrefs.DeleteKey(Profile + "sound");
        PlayerPrefs.Save();
    }
}
