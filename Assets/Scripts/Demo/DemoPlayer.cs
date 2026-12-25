using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Автоматична демонстрація гри для перевірки рівнів і запису відео.
/// У звичайній грі не працює. Вмикається параметрами запуску:
///   -demo tour            меню та проходження всіх рівнів
///   -demo 1 | 2 | 3       лише один рівень, для перевірки
///   -demo idle            ліхтарник стоїть, доки не скінчиться олія (поразка)
///   -demo keys            перевірка клавіатури та миші
///   -demoLog файл         журнал подій і звуків
///   -record файл.mp4 -ffmpeg шлях   запис кадрів у відео
/// </summary>
public class DemoPlayer : MonoBehaviour
{
    private const int FrameRate = 60;
    private static readonly string[] Args = Environment.GetCommandLineArgs();

    private StreamWriter log;
    private Process encoder;
    private Texture2D frame;
    private int frames;
    private bool isDone;
    private float Now => (float)frames / FrameRate;

    private static string Arg(string name)
    {
        int i = Array.IndexOf(Args, name);
        return i >= 0 && i + 1 < Args.Length ? Args[i + 1] : null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void UseOwnSaves()
    {
        if (Arg("-demo") != null) SaveSystem.Profile = "demo" + Process.GetCurrentProcess().Id + "_";
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Launch()
    {
        if (Arg("-demo") == null) return;
        var host = new GameObject("DemoPlayer");
        DontDestroyOnLoad(host);
        host.AddComponent<DemoPlayer>();
    }

    private IEnumerator Start()
    {
        Application.runInBackground = true;
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = -1;
        Time.captureFramerate = FrameRate;
        log = new StreamWriter(Arg("-demoLog") ?? "demo.log") { AutoFlush = true };
        AudioManager.SoundPlayed += id => Log("SOUND " + id);
        StartCoroutine(CountFrames());
        yield return Arg("-demo") == "tour" ? Tour() : Arg("-demo") == "keys" ? Keys() : Test(Arg("-demo"));
        Log("END");
        isDone = true;
        if (encoder != null) { encoder.StandardInput.Close(); encoder.WaitForExit(); }
        SaveSystem.Clear();
        log.Close();
        Application.Quit();
    }

    private void Log(string text) =>
        log.WriteLine(Now.ToString("F3", System.Globalization.CultureInfo.InvariantCulture) + " " + text);

    private IEnumerator CountFrames()
    {
        string output = Arg("-record");
        var wait = new WaitForEndOfFrame();
        while (!isDone)
        {
            if (output != null) { yield return wait; if (!isDone) Capture(output); }
            else yield return null;
            frames++;
        }
    }

    private void Capture(string output)
    {
        if (encoder == null)
        {
            frame = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            encoder = Process.Start(new ProcessStartInfo(Arg("-ffmpeg"),
                $"-y -loglevel error -f rawvideo -pix_fmt rgb24 -s {Screen.width}x{Screen.height} -r {FrameRate} -i - " +
                $"-vf vflip -c:v libx264 -preset veryfast -crf 16 -pix_fmt yuv420p \"{output}\"")
            { UseShellExecute = false, RedirectStandardInput = true, CreateNoWindow = true });
        }
        frame.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0, false);
        byte[] data = frame.GetRawTextureData();
        encoder.StandardInput.BaseStream.Write(data, 0, data.Length);
    }

    // --- сценарії

    private IEnumerator Test(string mode)
    {
        SceneManager.LoadScene(mode == "idle" ? "Level1" : "Level" + mode);
        yield return null;
        yield return null;
        if (mode != "idle") { yield return PlayLevel(false); yield break; }
        var manager = FindFirstObjectByType<GameManager>();
        FindFirstObjectByType<PlayerController>().ExternalControl = true;
        float start = Now;
        while (manager.State == GameState.Playing && Now - start < 130f) yield return null;
        Log($"IDLE state={manager.State} time={Now - start:F1}");
    }

    private IEnumerator Tour()
    {
        yield return Wait(2.5f);
        yield return Press("Налаштування");
        yield return Wait(2f);
        yield return Press("Зберегти");
        yield return Wait(0.8f);
        yield return Press("Вибір рівня");
        yield return Wait(2f);
        yield return Press("Рівень 1");
        for (int level = 1; level <= SaveSystem.LevelCount; level++)
        {
            yield return Wait(0.3f);
            yield return PlayLevel(level == 1);
            yield return Wait(3.2f);
            if (level < SaveSystem.LevelCount) yield return Press("Наступний рівень");
        }
        yield return Press("Головне меню");
        yield return Wait(1f);
        yield return Press("Вибір рівня");
        yield return Wait(2.5f);
    }

    /// <summary>Імітує справжні натискання через Input System: рух, E, Esc, кнопки та повзунок.</summary>
    private IEnumerator Keys()
    {
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var mouse = InputSystem.AddDevice<Mouse>();
        IEnumerator Hold(float seconds, params Key[] keys)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
            yield return Wait(seconds);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return Wait(0.1f);
        }
        IEnumerator Click(string name, float shift = 0f)
        {
            var rect = (RectTransform)FindObjectsByType<Selectable>(FindObjectsSortMode.None).First(b => b.name == name).transform;
            Vector2 point = rect.TransformPoint(rect.rect.center + new Vector2(rect.rect.width * shift, 0f));
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point });
            yield return Wait(0.1f);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point }.WithButton(MouseButton.Left));
            yield return Wait(0.1f);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point });
            yield return Wait(0.3f);
        }
        void Check(string what, bool passed) => Log((passed ? "PASS " : "FAIL ") + what);

        yield return Wait(0.5f);
        yield return Click("Налаштування");
        yield return Click("Музика", -0.25f);
        yield return Click("Зберегти");
        Check("гучність збережено " + SaveSystem.GetVolume(), Mathf.Abs(SaveSystem.GetVolume().x - 0.25f) < 0.06f);
        yield return Click("Вибір рівня");
        yield return Click("Рівень 2");
        Check("закритий рівень не запускається", SceneManager.GetActiveScene().name == "MainMenu");
        yield return Click("Назад");
        yield return Click("Грати");
        Check("«Грати» запускає рівень 1", SceneManager.GetActiveScene().name == "Level1");
        var player = FindFirstObjectByType<PlayerController>();
        var manager = FindFirstObjectByType<GameManager>();
        var grid = FindFirstObjectByType<LevelGrid>();
        Vector2 At() => player.transform.position;
        Vector2 from = At();
        yield return Hold(1f, Key.D);
        Check("D: праворуч зі швидкістю 3, пройдено " + (At() - from).x, Mathf.Abs((At() - from).x - 3f) < 0.2f);
        yield return Hold(1.5f, Key.LeftArrow);
        Check("стіна зупиняє, x=" + At().x, At().x > 1.2f && At().x < 1.4f);
        yield return Hold(4f / 3f, Key.S);
        yield return Hold(0.25f, Key.UpArrow);
        yield return Hold(0.25f, Key.DownArrow);
        yield return Hold(1f, Key.D);
        float oil = player.Tank.Current;
        yield return Hold(0.1f, Key.E);
        Check($"E запалює ліхтар, олія {oil:F0} -> {player.Tank.Current:F0}", grid.Lamps.Count(l => l.IsLit) == 1 && oil - player.Tank.Current > 10f);
        yield return Hold(0.1f, Key.Escape);
        oil = player.Tank.Current;
        yield return Wait(1f);
        Check("Esc ставить паузу, олія не згоряє", manager.State == GameState.Paused && player.Tank.Current == oil);
        yield return Hold(0.1f, Key.Escape);
        Check("Esc знімає паузу", manager.State == GameState.Playing);
        yield return Click("Пауза");
        Check("кнопка паузи", manager.State == GameState.Paused);
        yield return Click("Почати спочатку");
        Check("«Почати спочатку»", FindFirstObjectByType<PlayerController>().Tank.Current > 99f);
        yield return Hold(0.1f, Key.Escape);
        yield return Click("Головне меню");
        Check("«Головне меню»", SceneManager.GetActiveScene().name == "MainMenu");
    }

    private IEnumerator Wait(float seconds)
    {
        for (float end = Now + seconds; Now < end;) yield return null;
    }

    private IEnumerator Press(string caption)
    {
        Button button = FindObjectsByType<Button>(FindObjectsSortMode.None)
            .First(b => b.name == caption && b.isActiveAndEnabled);
        button.Select();
        yield return Wait(0.45f);
        Log("PRESS " + caption);
        button.onClick.Invoke();
        yield return null;
        yield return null;
    }

    // --- проходження рівня

    private IEnumerator PlayLevel(bool showPause)
    {
        var manager = FindFirstObjectByType<GameManager>();
        var player = FindFirstObjectByType<PlayerController>();
        var grid = FindFirstObjectByType<LevelGrid>();
        var gate = FindFirstObjectByType<Gate>();
        ShadowEnemy[] shadows = FindObjectsByType<ShadowEnemy>(FindObjectsSortMode.None);
        player.ExternalControl = true;
        float start = Now, oilBefore = player.Tank.Current;
        int hits = 0;
        var seen = new HashSet<ShadowState>();
        Vector2Int step = grid.ToCell(player.transform.position);
        yield return Wait(0.8f);

        while (manager.State == GameState.Playing && Now - start < 150f)
        {
            foreach (ShadowEnemy shadow in shadows)
            {
                seen.Add(shadow.State);
                if (grid.IsSafe((Vector2)shadow.transform.position) && shadow.State == ShadowState.Chase) Log("BUG chase in light");
            }
            if (player.Tank.Current < oilBefore - 15f) hits++;
            oilBefore = player.Tank.Current;

            StreetLamp lamp = grid.Lamps.FirstOrDefault(l => !l.IsLit &&
                Vector2.Distance(l.transform.position, player.transform.position) < 0.75f);
            if (lamp != null && player.Tank.Current > lamp.OilCost)
            {
                player.Move(Vector2.zero);
                yield return Wait(0.35f);
                player.Interact();
                yield return Wait(0.45f);
                if (showPause && grid.Lamps.Count(l => l.IsLit) == 2)
                {
                    showPause = false;
                    manager.PauseGame();
                    yield return Wait(1.5f);
                    yield return Press("Продовжити");
                }
            }

            Vector2 position = player.transform.position;
            if (Vector2.Distance(position, grid.ToPoint(step)) < 0.09f || Vector2.Distance(position, grid.ToPoint(step)) > 1.3f)
                step = NextStep(grid, gate, shadows, grid.ToCell(position), player.Tank.Current);
            player.Move(grid.ToPoint(step) - position);
            yield return null;
        }
        Log($"LEVEL {manager.Level.index} state={manager.State} time={Now - start:F1} oil={player.Tank.Current:F1} " +
            $"hits={hits} lamps={grid.Lamps.Count(l => l.IsLit)}/{grid.Lamps.Count} shadows=[{string.Join(",", seen)}]");
    }

    /// <summary>Дейкстра: клітинки поруч із тінями дорожчі, тому шлях їх обходить.</summary>
    private static Vector2Int NextStep(LevelGrid grid, Gate gate, ShadowEnemy[] shadows, Vector2Int start, float oil)
    {
        var cost = new Dictionary<Vector2Int, float> { [start] = 0f };
        var from = new Dictionary<Vector2Int, Vector2Int>();
        var open = new List<Vector2Int> { start };
        while (open.Count > 0)
        {
            Vector2Int cell = open.OrderBy(c => cost[c]).First();
            open.Remove(cell);
            foreach (Vector2Int next in grid.Neighbours(cell))
            {
                float price = 1f;
                if (!grid.IsSafe(next))
                    foreach (ShadowEnemy shadow in shadows)
                    {
                        float distance = Vector2.Distance(shadow.transform.position, grid.ToPoint(next));
                        price += distance < 1.6f ? 25f : distance < 3f ? 7f : distance < 4.5f ? 2f : 0f;
                    }
                float total = cost[cell] + price;
                if (cost.TryGetValue(next, out float known) && known <= total) continue;
                cost[next] = total;
                from[next] = cell;
                if (!open.Contains(next)) open.Add(next);
            }
        }

        List<Vector2Int> lamps = grid.Lamps.Where(l => !l.IsLit).Select(l => grid.ToCell(l.transform.position)).ToList();
        List<Vector2Int> cans = FindObjectsByType<OilCan>(FindObjectsSortMode.None).Select(c => grid.ToCell(c.transform.position)).ToList();
        Vector2Int target = lamps.Count > 0 ? lamps.OrderBy(c => cost[c]).First() : grid.ToCell(gate.transform.position);
        if (cans.Count > 0)
        {
            Vector2Int can = cans.OrderBy(c => cost[c]).First();
            if (oil < 30f || oil < 80f && cost[can] < 9f) target = can;
        }
        if (target == start) return start;
        while (from[target] != start) target = from[target];
        return target;
    }
}
