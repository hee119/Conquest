using UnityEngine;

public sealed class SettingsPause : MonoBehaviour
{
    private static int openCount;
    private static float gameplayTimeScale = 1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetPauseState()
    {
        openCount = 0;
        gameplayTimeScale = 1f;
    }

    public static void SetGameplayTimeScale(float value)
    {
        gameplayTimeScale = value;
        Time.timeScale = openCount > 0 ? 0f : value;
    }
    private bool pauseApplied;
    private SoundManager soundManager;

    private void OnEnable()
    {
        if (!Application.isPlaying)
            return;

        if (openCount++ == 0) gameplayTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        pauseApplied = true;

        soundManager = SoundManager.Instance;
        if (soundManager != null)
            soundManager.BeginSettingsAudio();
    }

    private void OnDisable()
    {
        if (!Application.isPlaying || !pauseApplied)
            return;

        openCount = Mathf.Max(0, openCount - 1);
        if (openCount == 0) Time.timeScale = gameplayTimeScale;
        pauseApplied = false;

        if (soundManager != null)
            soundManager.EndSettingsAudio();

        soundManager = null;
        PlayerPrefs.Save();
    }
}