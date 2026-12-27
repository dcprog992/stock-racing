using UnityEngine;

// Общая громкость игры. Хранится в PlayerPrefs, применяется к AudioListener.
public static class GameAudio
{
    public const string Key = "StockRacing.MasterVolume";
    public static float Volume => Mathf.Clamp01(PlayerPrefs.GetFloat(Key, 1f));

    // Save не вызывается здесь: при перетаскивании ползунка событий десятки в секунду.
    // Меню сохраняет настройки при смене страницы и при сворачивании приложения.
    public static void Set(float value)
    {
        PlayerPrefs.SetFloat(Key, Mathf.Clamp01(value));
        Apply();
    }

    public static void Apply() => AudioListener.volume = Volume;
}
