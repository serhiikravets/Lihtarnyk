using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>Керує станом рівня: гра, пауза, перемога, поразка.</summary>
public class GameManager : MonoBehaviour
{
    [SerializeField] private LevelData levelData;
    [SerializeField] private LevelData nextLevel;
    [SerializeField] private List<StreetLamp> lamps;
    [SerializeField] private PlayerController player;
    [SerializeField] private Gate gate;
    [SerializeField] private UIManager ui;

    private GameState state;
    private int litCount;

    public GameState State => state;
    public LevelData Level => levelData;

    private void Start() => StartLevel();

    private void OnDestroy() => Time.timeScale = 1f;

    private void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
        if (state == GameState.Playing) PauseGame();
        else if (state == GameState.Paused) ResumeGame();
    }

    public void StartLevel()
    {
        litCount = 0;
        foreach (StreetLamp lamp in lamps) lamp.LampLit += OnLampLit;
        player.Tank.OilChanged += ui.UpdateOil;
        player.Tank.OilEmpty += FailLevel;
        player.Tank.Refill();
        ui.SetTitle($"Рівень {levelData.index}. {levelData.title}");
        ui.UpdateLamps(litCount, lamps.Count);
        ui.ShowHint(levelData.story, 6f);
        SetState(GameState.Playing);
    }

    public void PauseGame()
    {
        if (state != GameState.Playing) return;
        AudioManager.Instance?.PlaySound("click");
        SetState(GameState.Paused);
        ui.ShowPause(true);
    }

    public void ResumeGame()
    {
        if (state != GameState.Paused) return;
        AudioManager.Instance?.PlaySound("click");
        ui.ShowPause(false);
        SetState(GameState.Playing);
    }

    public void RestartLevel() => Load(levelData.sceneName);

    public void LoadNextLevel()
    {
        if (nextLevel != null) Load(nextLevel.sceneName);
    }

    public void LoadMenu() => Load("MainMenu");

    public void OnLampLit()
    {
        litCount++;
        ui.UpdateLamps(litCount, lamps.Count);
        if (litCount < lamps.Count) return;
        gate.Open();
        ui.ShowHint("Усі ліхтарі горять. Браму відкрито!", 3f);
    }

    public void CompleteLevel()
    {
        if (state != GameState.Playing) return;
        SetState(GameState.Victory);
        int stars = CalculateStars(player.Tank.Current);
        SaveSystem.SaveResult(levelData.index, stars);
        AudioManager.Instance?.PlaySound("victory");
        ui.ShowVictory(stars, player.Tank.Current);
        if (nextLevel == null) ui.ShowEnding();
    }

    public void FailLevel()
    {
        if (state != GameState.Playing) return;
        SetState(GameState.Defeat);
        AudioManager.Instance?.PlaySound("defeat");
        ui.ShowDefeat(litCount);
    }

    private static int CalculateStars(float oil) => oil >= 50f ? 3 : oil >= 25f ? 2 : 1;

    // Поза станом Playing ігровий час стоїть: олія не згоряє, тіні не рухаються.
    private void SetState(GameState newState)
    {
        state = newState;
        Time.timeScale = state == GameState.Playing ? 1f : 0f;
    }

    private static void Load(string sceneName)
    {
        AudioManager.Instance?.PlaySound("click");
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }
}
