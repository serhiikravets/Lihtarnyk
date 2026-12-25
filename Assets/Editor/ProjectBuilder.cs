using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

/// <summary>
/// Складає сцени гри з карт у папці Levels: меню «Ліхтарник» у редакторі.
/// Символи карти: # будинок, S старт, L ліхтар, O бідон, E брама, T U V тіні, 1 2 3 краї їхніх маршрутів.
/// </summary>
public static class ProjectBuilder
{
    private static readonly Color Ink = Hex("0f1528"), Gold = Hex("ffc94d"), Paper = Hex("e8e2d0"), White = Color.white;
    private static readonly string[] Titles = { "Рибальська вулиця", "Ринкова площа", "Портовий квартал" };
    private static readonly string[] Stories =
    {
        "Вітер із моря загасив усі ліхтарі. Запали їх знову!",
        "На Ринковій площі тіней більше. Світло тебе захистить.",
        "Останній квартал. Поверни місту світло!"
    };

    [MenuItem("Ліхтарник/1. Налаштувати проєкт")]
    public static void Configure()
    {
        PlayerSettings.companyName = "Kravets KNT-24-1";
        PlayerSettings.productName = "Ліхтарник";
        PlayerSettings.bundleVersion = "0.1";
        PlayerSettings.colorSpace = ColorSpace.Gamma;
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = false;
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
        PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown,
            new[] { AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/icon.png") }, IconKind.Any);
        // 1 = новий Input System. Набуває чинності після перезапуску редактора.
        var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
        settings.FindProperty("activeInputHandler").intValue = 1;
        settings.ApplyModifiedPropertiesWithoutUndo();
        QualitySettings.vSyncCount = 1;
        AssetDatabase.SaveAssets();
        Debug.Log("CONFIGURED");
    }

    [MenuItem("Ліхтарник/2. Зібрати сцени")]
    public static void BuildScenes()
    {
        foreach (string folder in new[] { "Tiles", "Prefabs", "Scenes" }) Directory.CreateDirectory("Assets/" + folder);
        for (int i = 1; i <= 3; i++) MakeLevelData(i);
        AssetDatabase.SaveAssets();
        MakePrefabs();
        BuildMenu();
        for (int i = 1; i <= 3; i++) BuildLevel(i);
        EditorBuildSettings.scenes = new[] { "MainMenu", "Level1", "Level2", "Level3" }
            .Select(n => new EditorBuildSettingsScene($"Assets/Scenes/{n}.unity", true)).ToArray();
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
        Debug.Log("SCENES BUILT");
    }

    [MenuItem("Ліхтарник/3. Зібрати гру для Windows")]
    public static void BuildGame()
    {
        var report = BuildPipeline.BuildPlayer(EditorBuildSettings.scenes, "Build/Lihtarnyk.exe",
            BuildTarget.StandaloneWindows64, BuildOptions.None);
        Debug.Log($"BUILD {report.summary.result} errors={report.summary.totalErrors} size={report.summary.totalSize}");
        if (Application.isBatchMode && report.summary.totalErrors > 0) EditorApplication.Exit(1);
    }

    public static void BuildAll() { BuildScenes(); BuildGame(); }

    // --- дані та префаби

    private static void MakeLevelData(int index)
    {
        string path = $"Assets/Levels/Level{index}Data.asset";
        var data = AssetDatabase.LoadAssetAtPath<LevelData>(path);
        if (data == null) AssetDatabase.CreateAsset(data = ScriptableObject.CreateInstance<LevelData>(), path);
        data.index = index;
        data.title = Titles[index - 1];
        data.sceneName = "Level" + index;
        data.story = Stories[index - 1];
        EditorUtility.SetDirty(data);
    }

    // Читати після NewScene: нова сцена вивантажує завантажені раніше ресурси.
    private static LevelData LoadData(int index) =>
        AssetDatabase.LoadAssetAtPath<LevelData>($"Assets/Levels/Level{index}Data.asset");

    private static void MakePrefabs()
    {
        var lamp = new GameObject("StreetLamp");
        var lampBody = Picture(lamp, "Body", "lamp_off", 0, new Vector3(0f, 0.22f));
        var zone = Picture(lamp, "SafeZone", "zone", 5);
        var lampGlow = Picture(lamp, "Glow", "glow", 3000, new Vector3(0f, 0.45f));
        Set(lamp.AddComponent<StreetLamp>(), ("body", lampBody), ("glow", lampGlow), ("zone", zone), ("litSprite", Load("lamp_on")));
        SavePrefab(lamp);

        var can = new GameObject("OilCan");
        Picture(can, "Blob", "blob", 6, new Vector3(0f, -0.28f)).transform.localScale = Vector3.one * 0.8f;
        var canPicture = Picture(can, "Picture", "can", 500);
        Trigger(can, 0.35f);
        Set(can.AddComponent<OilCan>(), ("picture", canPicture.transform));
        SavePrefab(can);

        var gate = new GameObject("Gate");
        var gatePicture = Picture(gate, "Picture", "gate_closed", 500, new Vector3(0f, 0.2f));
        var gateGlow = Picture(gate, "Glow", "glow", 3000, Vector3.zero);
        gateGlow.enabled = false;
        var barrier = gate.AddComponent<BoxCollider2D>();
        barrier.offset = new Vector2(0.15f, 0f);
        barrier.size = new Vector2(0.7f, 1f);
        var entrance = gate.AddComponent<BoxCollider2D>();
        entrance.isTrigger = true;
        entrance.offset = new Vector2(-0.1f, 0f);
        entrance.size = new Vector2(0.8f, 0.9f);
        Set(gate.AddComponent<Gate>(), ("picture", gatePicture), ("glow", gateGlow), ("openSprite", Load("gate_open")), ("barrier", barrier));
        SavePrefab(gate);

        var shadow = new GameObject("Shadow");
        Picture(shadow, "Blob", "blob", 6, new Vector3(0f, -0.36f));
        var shadowBody = Picture(shadow, "Body", "shadow_calm", 1000);
        Picture(shadowBody.gameObject, "Eyes", "eyes_calm", 2500);
        var shadowRigid = shadow.AddComponent<Rigidbody2D>();
        shadowRigid.bodyType = RigidbodyType2D.Kinematic;
        shadowRigid.interpolation = RigidbodyInterpolation2D.Interpolate;
        Trigger(shadow, 0.32f);
        Set(shadow.AddComponent<ShadowEnemy>(), ("body", shadowBody), ("calmSprite", Load("shadow_calm")), ("angrySprite", Load("shadow_red")),
            ("eyes", shadowBody.transform.Find("Eyes").GetComponent<SpriteRenderer>()), ("calmEyes", Load("eyes_calm")), ("angryEyes", Load("eyes_red")));
        SavePrefab(shadow);

        var player = new GameObject("Player");
        Picture(player, "Blob", "blob", 6, new Vector3(0f, -0.27f));
        var body = Picture(player, "Body", "hero_0", 1000, new Vector3(0f, 0.16f));
        var glow = Picture(player, "Glow", "glow", 3000, new Vector3(0.36f, 0.16f));
        var rigid = player.AddComponent<Rigidbody2D>();
        rigid.gravityScale = 0f;
        rigid.freezeRotation = true;
        rigid.interpolation = RigidbodyInterpolation2D.Interpolate;
        rigid.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rigid.sleepMode = RigidbodySleepMode2D.NeverSleep;
        var circle = player.AddComponent<CircleCollider2D>();
        circle.radius = 0.29f;
        var slippery = new PhysicsMaterial2D { friction = 0f, bounciness = 0f };
        AssetDatabase.CreateAsset(slippery, "Assets/Prefabs/Slippery.physicsMaterial2D");
        circle.sharedMaterial = slippery;
        player.AddComponent<OilTank>();
        Set(player.AddComponent<PlayerController>(), ("body", body), ("glow", glow.transform),
            ("walkFrames", new UnityEngine.Object[] { Load("hero_0"), Load("hero_1"), Load("hero_2") }));
        SavePrefab(player);

        var audio = new GameObject("AudioManager");
        var music = audio.AddComponent<AudioSource>();
        music.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/music.wav");
        music.loop = true;
        music.playOnAwake = false;
        var sound = audio.AddComponent<AudioSource>();
        sound.playOnAwake = false;
        UnityEngine.Object[] clips = new[] { "ignite", "can", "hit", "gate", "victory", "defeat", "click", "alert", "deny" }
            .Select(n => (UnityEngine.Object)AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/{n}.wav")).ToArray();
        Set(audio.AddComponent<AudioManager>(), ("musicSource", music), ("soundSource", sound), ("clips", clips));
        SavePrefab(audio);
    }

    // --- рівень

    private static void BuildLevel(int index)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        LevelData data = LoadData(index), next = index < 3 ? LoadData(index + 1) : null;
        string[] map = File.ReadAllLines($"Assets/Levels/level{data.index}.txt").Where(l => l.Length > 0).ToArray();
        int height = map.Length, width = map[0].Length;
        Vector3 Point(int x, int y) => new Vector3(x + 0.5f, height - 1 - y + 0.5f, 0f);
        bool IsHouse(int x, int y) => x < 0 || y < 0 || x >= width || y >= height || map[y][x] == '#';

        var gridObject = new GameObject("LevelGrid", typeof(Grid));
        Tilemap roads = MakeTilemap(gridObject, "Roads", 0), houses = MakeTilemap(gridObject, "Houses", 10);
        var random = new System.Random(data.index);
        var details = new GameObject("RoofDetails");
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                var cell = new Vector3Int(x, height - 1 - y, 0);
                if (IsHouse(x, y))
                {
                    int mask = (IsHouse(x, y - 1) ? 1 : 0) | (IsHouse(x + 1, y) ? 2 : 0) | (IsHouse(x, y + 1) ? 4 : 0) | (IsHouse(x - 1, y) ? 8 : 0);
                    houses.SetTile(cell, MakeTile("roof_" + mask, Tile.ColliderType.Grid));
                    int roll = random.Next(10);
                    if (roll < 3) Picture(details, roll == 0 ? "Chimney" : "Skylight", roll == 0 ? "chimney" : "skylight", 11, Point(x, y));
                }
                else roads.SetTile(cell, MakeTile("road_" + random.Next(4), Tile.ColliderType.None));
            }
        var housesCollider = houses.gameObject.AddComponent<TilemapCollider2D>();
        houses.gameObject.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
        houses.gameObject.AddComponent<CompositeCollider2D>().geometryType = CompositeCollider2D.GeometryType.Polygons;
        housesCollider.compositeOperation = Collider2D.CompositeOperation.Merge;
        var grid = gridObject.AddComponent<LevelGrid>();

        var ui = BuildHud(out GameObject canvas);
        var manager = new GameObject("GameManager").AddComponent<GameManager>();
        AddPrefab("AudioManager", Vector3.zero);
        PlayerController player = null;
        Gate gate = null;
        var lamps = new List<StreetLamp>();
        var shadows = new Dictionary<int, ShadowEnemy>();
        var points = new Dictionary<int, List<Transform>>();
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                char c = map[y][x];
                Vector3 p = Point(x, y);
                if (c == 'S') player = AddPrefab("Player", p).GetComponent<PlayerController>();
                else if (c == 'E') gate = AddPrefab("Gate", p).GetComponent<Gate>();
                else if (c == 'O') AddPrefab("OilCan", p);
                else if (c == 'L')
                {
                    var lamp = AddPrefab("StreetLamp", p).GetComponent<StreetLamp>();
                    lamp.transform.Find("Body").GetComponent<SpriteRenderer>().sortingOrder = 1001 - Mathf.RoundToInt((p.y + 0.1f) * 10f);
                    lamps.Add(lamp);
                }
                else if ("TUV".IndexOf(c) >= 0) shadows["TUV".IndexOf(c)] = AddPrefab("Shadow", p).GetComponent<ShadowEnemy>();
                else if (c >= '1' && c <= '3')
                {
                    var point = new GameObject("PatrolPoint" + c).transform;
                    point.position = p;
                    if (!points.ContainsKey(c - '1')) points[c - '1'] = new List<Transform>();
                    points[c - '1'].Add(point);
                }
            }

        Set(grid, ("roads", roads), ("size", new Vector2Int(width, height)), ("lamps", lamps.ToArray<UnityEngine.Object>()));
        Set(player, ("ui", ui), ("grid", grid));
        Set(gate, ("gameManager", manager), ("ui", ui));
        foreach (var pair in shadows)
            Set(pair.Value, ("player", player), ("grid", grid), ("patrolPoints", points[pair.Key].ToArray<UnityEngine.Object>()));
        Set(manager, ("levelData", data), ("nextLevel", next), ("lamps", lamps.ToArray<UnityEngine.Object>()),
            ("player", player), ("gate", gate), ("ui", ui));

        Camera camera = MakeCamera(4.5f);
        Set(camera.gameObject.AddComponent<CameraFollow>(), ("target", player.transform), ("grid", grid));

        string materialPath = "Assets/Shaders/Night.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null) AssetDatabase.CreateAsset(material = new Material(Shader.Find("Lihtarnyk/Night")), materialPath);
        var night = Picture(new GameObject("Night"), "Overlay", "white", 2000, new Vector3(width / 2f, height / 2f));
        night.transform.localScale = new Vector3((width + 16) * 145f / 24f, (height + 12) * 145f / 24f, 1f);
        night.sharedMaterial = material;
        Set(night.gameObject.AddComponent<NightOverlay>(), ("player", player), ("grid", grid), ("gate", gate));

        foreach (Button button in canvas.GetComponentsInChildren<Button>(true))
            UnityEventTools.AddPersistentListener(button.onClick, button.name switch
            {
                "Пауза" => manager.PauseGame,
                "Продовжити" => manager.ResumeGame,
                "Почати спочатку" or "Спробувати ще" => manager.RestartLevel,
                "Наступний рівень" => manager.LoadNextLevel,
                _ => new UnityEngine.Events.UnityAction(manager.LoadMenu)
            });
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), $"Assets/Scenes/{data.sceneName}.unity");
    }

    private static UIManager BuildHud(out GameObject canvas)
    {
        canvas = MakeCanvas(out RectTransform root);
        var ui = canvas.AddComponent<UIManager>();
        Image flash = Fullscreen(canvas.transform, "DamageFlash", new Color(0.75f, 0.12f, 0.12f, 0f));
        flash.transform.SetAsFirstSibling();

        RectTransform bar = Fullscreen(canvas.transform, "HudBar", new Color(Ink.r, Ink.g, Ink.b, 0.9f)).rectTransform;
        bar.anchorMin = new Vector2(0f, 1f);
        bar.offsetMin = new Vector2(0f, -80f);
        bar.offsetMax = Vector2.zero;
        bar.SetSiblingIndex(1);

        Img(root, "OilIcon", -12, -17, 112, 112, "can");
        Img(root, "OilBar", 88, 21, 304, 40, "ui_bar", null, true);
        Image fill = Img(root, "OilFill", 93, 26, 294, 30, "ui_fill", Gold, true);
        fill.rectTransform.pivot = new Vector2(0f, 0.5f);
        fill.rectTransform.anchoredPosition = new Vector2(93, -41);
        Text oil = Txt(root, "OilText", 240, 41, "Олія 100 / 100", 21, White, TextAnchor.MiddleCenter, true, true);
        Img(root, "LampIcon", 432, 2, 80, 80, "lamp_on");
        Text lamps = Txt(root, "LampsText", 510, 41, "Ліхтарі 0 / 5", 26, White, TextAnchor.MiddleLeft, true);
        Text title = Txt(root, "TitleText", 930, 41, "Рівень", 24, White);
        Button pause = Btn(root, "Пауза", 1200, 14, 52, 52, false);
        UnityEngine.Object.DestroyImmediate(pause.GetComponentInChildren<Text>().gameObject);
        Img((RectTransform)pause.transform, "Icon", 6, 6, 40, 40, "pause");

        Image hint = Img(root, "HintBox", 290, 636, 700, 54, "ui_hint", null, true);
        Text hintText = Txt(hint.rectTransform, "HintText", 350, 27, "", 24, White);

        GameObject shade = Fullscreen(canvas.transform, "Shade", new Color(Ink.r, Ink.g, Ink.b, 0.6f)).gameObject;
        RectTransform windows = Frame(canvas.transform, "Windows");

        RectTransform pauseWindow = Window(windows, "PauseWindow", "Пауза", Ink);
        Btn(pauseWindow, "Продовжити", 90, 130, 320, 62, true);
        Btn(pauseWindow, "Почати спочатку", 90, 215, 320, 62, false);
        Btn(pauseWindow, "Головне меню", 90, 300, 320, 62, false);
        Txt(pauseWindow, "Note", 250, 415, "Гучність звуку змінюється в налаштуваннях", 18, Ink);

        RectTransform victory = Window(windows, "VictoryWindow", "Рівень пройдено!", Hex("3e7a2c"));
        var stars = new UnityEngine.Object[3];
        for (int i = 0; i < 3; i++) stars[i] = Img(victory, "Star" + i, 126 + i * 84, 95, 80, 80, "star_off");
        Text victoryText = Txt(victory, "VictoryText", 250, 225, "", 23, Ink);
        victoryText.lineSpacing = 1.1f;
        Button next = Btn(victory, "Наступний рівень", 90, 290, 320, 62, true);
        Btn(victory, "Головне меню", 90, 372, 320, 62, false);

        RectTransform defeat = Window(windows, "DefeatWindow", "Світло згасло", Hex("b3352c"));
        Text defeatText = Txt(defeat, "DefeatText", 250, 160, "", 26, Ink);
        Btn(defeat, "Спробувати ще", 90, 240, 320, 62, true);
        Btn(defeat, "Головне меню", 90, 325, 320, 62, false);

        foreach (GameObject hidden in new[] { shade, pauseWindow.gameObject, victory.gameObject, defeat.gameObject }) hidden.SetActive(false);
        Set(ui, ("oilFill", fill.rectTransform), ("oilFillImage", fill), ("oilText", oil), ("lampsText", lamps), ("titleText", title),
            ("hintBox", hint.gameObject), ("hintText", hintText), ("damageFlash", flash), ("shade", shade),
            ("pauseWindow", pauseWindow.gameObject), ("victoryWindow", victory.gameObject), ("defeatWindow", defeat.gameObject),
            ("stars", stars), ("starOn", Load("star_on")), ("victoryText", victoryText), ("defeatText", defeatText), ("nextButton", next.gameObject));
        return ui;
    }

    // --- меню

    private static void BuildMenu()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        LevelData[] levels = Enumerable.Range(1, 3).Select(LoadData).ToArray();
        MakeCamera(5f);
        AddPrefab("AudioManager", Vector3.zero);
        GameObject canvas = MakeCanvas(out RectTransform root);
        Image background = Fullscreen(canvas.transform, "Background", White);
        background.sprite = Load("menu_bg");
        background.transform.SetAsFirstSibling();
        var fitter = background.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fitter.aspectRatio = 16f / 9f;
        var menu = canvas.AddComponent<MainMenu>();

        RectTransform main = Frame(root, "MainPanel");
        Txt(main, "Title", 640, 118, "ЛІХТАРНИК", 92, Gold, TextAnchor.MiddleCenter, true, true);
        Txt(main, "Subtitle", 640, 192, "Запали всі ліхтарі міста", 28, White, TextAnchor.MiddleCenter, false, true);
        On(Btn(main, "Грати", 480, 270, 320, 62, true), menu.Play);
        On(Btn(main, "Вибір рівня", 480, 355, 320, 62, false), menu.OpenLevels);
        On(Btn(main, "Налаштування", 480, 440, 320, 62, false), menu.OpenSettings);
        On(Btn(main, "Вихід", 480, 525, 320, 62, false), menu.Quit);

        RectTransform select = Frame(root, "LevelPanel");
        Fullscreen(select, "Shade", new Color(Ink.r, Ink.g, Ink.b, 0.55f));
        Txt(select, "Title", 640, 92, "Вибір рівня", 56, Gold, TextAnchor.MiddleCenter, true, true);
        var cards = new UnityEngine.Object[3];
        var open = new UnityEngine.Object[3];
        var locked = new UnityEngine.Object[3];
        var stars = new UnityEngine.Object[9];
        for (int i = 0; i < 3; i++)
        {
            Button card = Btn(select, "Рівень " + (i + 1), 100 + i * 370, 170, 340, 350, false);
            var box = (RectTransform)card.transform;
            UnityEngine.Object.DestroyImmediate(card.GetComponentInChildren<Text>().gameObject);
            Txt(box, "Number", 170, 48, "Рівень " + (i + 1), 30, Ink, TextAnchor.MiddleCenter, true);
            Txt(box, "Name", 170, 92, levels[i].title, 25, Ink);
            RectTransform on = Box(box, "Open", 0, 0, 340, 350), off = Box(box, "Locked", 0, 0, 340, 350);
            Img(on, "Lamp", 110, 115, 120, 120, "lamp_on");
            for (int s = 0; s < 3; s++) stars[i * 3 + s] = Img(on, "Star" + s, 77 + s * 64, 255, 58, 58, "star_off");
            Img(off, "Lock", 115, 130, 110, 110, "lock");
            Txt(off, "Text", 170, 285, "закрито", 24, Ink);
            UnityEventTools.AddIntPersistentListener(card.onClick, menu.SelectLevel, i + 1);
            cards[i] = card;
            open[i] = on.gameObject;
            locked[i] = off.gameObject;
        }
        On(Btn(select, "Назад", 500, 590, 280, 62, true), menu.OpenMain);

        RectTransform settings = Frame(root, "SettingsPanel");
        Fullscreen(settings, "Shade", new Color(Ink.r, Ink.g, Ink.b, 0.55f));
        Txt(settings, "Title", 640, 112, "Налаштування", 56, Gold, TextAnchor.MiddleCenter, true, true);
        Img(settings, "Panel", 290, 200, 700, 290, "ui_panel", null, true);
        Slider music = MakeSlider(settings, "Музика", 270, out Text musicText), sound = MakeSlider(settings, "Звуки", 360, out Text soundText);
        UnityEventTools.AddPersistentListener(music.onValueChanged, menu.PreviewVolume);
        UnityEventTools.AddPersistentListener(sound.onValueChanged, menu.PreviewVolume);
        Txt(settings, "Controls", 640, 442, "Керування: WASD або стрілки – рух, E – дія, Esc – пауза", 22, Ink);
        On(Btn(settings, "Зберегти", 500, 550, 280, 62, true), menu.SaveSettings);

        Set(menu, ("levels", levels.ToArray<UnityEngine.Object>()), ("mainPanel", main.gameObject), ("levelPanel", select.gameObject),
            ("settingsPanel", settings.gameObject), ("cards", cards), ("openParts", open), ("lockedParts", locked), ("stars", stars),
            ("starOn", Load("star_on")), ("musicSlider", music), ("soundSlider", sound), ("musicText", musicText), ("soundText", soundText));
        select.gameObject.SetActive(false);
        settings.gameObject.SetActive(false);
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), "Assets/Scenes/MainMenu.unity");
    }

    private static Slider MakeSlider(RectTransform parent, string caption, float y, out Text value)
    {
        Txt(parent, caption + "Label", 340, y, caption, 28, Ink, TextAnchor.MiddleLeft, true);
        value = Txt(parent, caption + "Value", 925, y, "60%", 24, Ink);
        RectTransform box = Box(parent, caption, 500, y - 20, 360, 40);
        var slider = box.gameObject.AddComponent<Slider>();
        Img(box, "Background", 0, 12, 360, 16, "ui_fill", Hex("b9b3a2"), true);
        RectTransform fillArea = Box(box, "FillArea", 0, 12, 360, 16);
        Image fill = Img(fillArea, "Fill", 0, 0, 0, 0, "ui_fill", Gold, true);
        Stretch(fill.rectTransform);
        RectTransform handleArea = Box(box, "HandleArea", 0, 0, 360, 40);
        Image handle = Img(handleArea, "Handle", 0, 0, 38, 0, "ui_knob");
        handle.rectTransform.anchorMin = Vector2.zero;
        handle.rectTransform.anchorMax = new Vector2(0f, 1f);
        handle.rectTransform.sizeDelta = new Vector2(38f, 0f);
        handle.rectTransform.anchoredPosition = Vector2.zero;
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.value = 0.6f;
        return slider;
    }

    // --- допоміжне: сцена

    private static Color Hex(string text) => ColorUtility.TryParseHtmlString("#" + text, out Color c) ? c : Color.magenta;
    private static Sprite Load(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Sprites/{name}.png") ?? throw new Exception("Немає спрайта " + name);

    private static SpriteRenderer Picture(GameObject parent, string name, string sprite, int order, Vector3 position = default)
    {
        var child = new GameObject(name);
        child.transform.SetParent(parent.transform, false);
        child.transform.localPosition = position;
        var renderer = child.AddComponent<SpriteRenderer>();
        renderer.sprite = Load(sprite);
        renderer.sortingOrder = order;
        return renderer;
    }

    private static void Trigger(GameObject target, float radius)
    {
        var circle = target.AddComponent<CircleCollider2D>();
        circle.isTrigger = true;
        circle.radius = radius;
    }

    private static void SavePrefab(GameObject source)
    {
        PrefabUtility.SaveAsPrefabAsset(source, $"Assets/Prefabs/{source.name}.prefab");
        UnityEngine.Object.DestroyImmediate(source);
    }

    private static GameObject AddPrefab(string name, Vector3 position)
    {
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/{name}.prefab"));
        instance.transform.position = position;
        return instance;
    }

    private static Tilemap MakeTilemap(GameObject grid, string name, int order)
    {
        var child = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
        child.transform.SetParent(grid.transform, false);
        child.GetComponent<TilemapRenderer>().sortingOrder = order;
        return child.GetComponent<Tilemap>();
    }

    private static Tile MakeTile(string sprite, Tile.ColliderType collider)
    {
        string path = $"Assets/Tiles/{sprite}.asset";
        var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
        if (tile == null) AssetDatabase.CreateAsset(tile = ScriptableObject.CreateInstance<Tile>(), path);
        tile.sprite = Load(sprite);
        tile.colliderType = collider;
        EditorUtility.SetDirty(tile);
        return tile;
    }

    private static Camera MakeCamera(float size)
    {
        var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
        camera.tag = "MainCamera";
        camera.orthographic = true;
        camera.orthographicSize = size;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Hex("151b30");
        camera.transform.position = new Vector3(0f, 0f, -10f);
        return camera;
    }

    /// <summary>Записує приватні поля [SerializeField].</summary>
    private static void Set(UnityEngine.Object target, params (string name, object value)[] fields)
    {
        var data = new SerializedObject(target);
        foreach ((string name, object value) in fields)
        {
            SerializedProperty property = data.FindProperty(name) ?? throw new Exception($"{target.GetType().Name} не має поля {name}");
            if (value is UnityEngine.Object[] list)
            {
                property.arraySize = list.Length;
                for (int i = 0; i < list.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
            }
            else if (value is Vector2Int vector) property.vector2IntValue = vector;
            else property.objectReferenceValue = (UnityEngine.Object)value;
        }
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    // --- допоміжне: інтерфейс. Координати – від лівого верхнього кута макета 1280 × 720.

    private static GameObject MakeCanvas(out RectTransform root)
    {
        var canvas = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        root = Frame(canvas.transform, "Root");
        return canvas;
    }

    private static RectTransform Frame(Transform parent, string name)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.sizeDelta = new Vector2(1280f, 720f);
        return rect;
    }

    private static RectTransform Box(Transform parent, string name, float x, float y, float width, float height)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition = new Vector2(x + width / 2f, -y - height / 2f);
        return rect;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static Image Fullscreen(Transform parent, string name, Color color)
    {
        Image image = Box(parent, name, 0, 0, 0, 0).gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = name == "Shade" && parent.GetComponent<Canvas>() != null;
        Stretch(image.rectTransform);
        // Затемнення панелі меню має закрити й екрани, ширші за 16:9.
        if (parent.GetComponent<Canvas>() == null) image.rectTransform.sizeDelta = new Vector2(2000f, 1000f);
        return image;
    }

    private static Image Img(RectTransform parent, string name, float x, float y, float width, float height, string sprite, Color? color = null, bool sliced = false)
    {
        Image image = Box(parent, name, x, y, width, height).gameObject.AddComponent<Image>();
        image.sprite = Load(sprite);
        image.color = color ?? White;
        image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
        image.raycastTarget = name == "Handle" || name == "Background";
        return image;
    }

    private static Text Txt(RectTransform parent, string name, float x, float y, string content, int size, Color color,
        TextAnchor anchor = TextAnchor.MiddleCenter, bool bold = false, bool outline = false)
    {
        RectTransform rect = Box(parent, name, x, y, 0, 0);
        rect.sizeDelta = new Vector2(900f, 60f);
        rect.anchoredPosition = new Vector2(anchor == TextAnchor.MiddleLeft ? x + 450f : x, -y);
        var text = rect.gameObject.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = content;
        text.fontSize = size;
        text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        text.color = color;
        text.alignment = anchor;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        if (outline)
        {
            var line = rect.gameObject.AddComponent<Outline>();
            line.effectColor = Ink;
            line.effectDistance = Vector2.one * (size > 50 ? 3f : 1.5f);
        }
        return text;
    }

    private static Button Btn(RectTransform parent, string caption, float x, float y, float width, float height, bool primary)
    {
        Image image = Img(parent, caption, x, y, width, height, "ui_button", White, true);
        image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>();
        Color normal = primary ? Gold : Paper;
        ColorBlock colors = button.colors;
        colors.normalColor = normal;
        colors.highlightedColor = colors.selectedColor = Color.Lerp(normal, primary ? White : Gold, 0.45f);
        colors.pressedColor = Color.Lerp(normal, Ink, 0.25f);
        colors.disabledColor = Hex("8b93ab");
        button.colors = colors;
        Txt((RectTransform)image.transform, "Text", width / 2f, height / 2f, caption, 27, Ink, TextAnchor.MiddleCenter, true);
        return button;
    }

    private static RectTransform Window(RectTransform parent, string name, string title, Color color)
    {
        RectTransform window = Img(parent, name, 390, 130, 500, 470, "ui_panel", null, true).rectTransform;
        Txt(window, "Title", 250, 58, title, 44, color, TextAnchor.MiddleCenter, true);
        return window;
    }

    private static void On(Button button, UnityEngine.Events.UnityAction action) =>
        UnityEventTools.AddPersistentListener(button.onClick, action);
}
