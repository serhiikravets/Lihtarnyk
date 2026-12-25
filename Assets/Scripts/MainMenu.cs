using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Головне меню, вибір рівня та налаштування.</summary>
public class MainMenu : MonoBehaviour
{
    [SerializeField] private LevelData[] levels;
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject levelPanel;
    [SerializeField] private GameObject settingsPanel;

    [Header("Картки рівнів")]
    [SerializeField] private Button[] cards;
    [SerializeField] private GameObject[] openParts;
    [SerializeField] private GameObject[] lockedParts;
    [SerializeField] private Image[] stars; // по три на рівень
    [SerializeField] private Sprite starOn;

    [Header("Налаштування")]
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider soundSlider;
    [SerializeField] private Text musicText;
    [SerializeField] private Text soundText;

    private void Start()
    {
        for (int i = 0; i < levels.Length; i++)
        {
            bool isUnlocked = SaveSystem.IsUnlocked(levels[i].index);
            cards[i].interactable = isUnlocked;
            openParts[i].SetActive(isUnlocked);
            lockedParts[i].SetActive(!isUnlocked);
            for (int s = 0; s < SaveSystem.GetStars(levels[i].index); s++) stars[i * 3 + s].sprite = starOn;
        }
        Vector2 volume = SaveSystem.GetVolume();
        musicSlider.SetValueWithoutNotify(volume.x);
        soundSlider.SetValueWithoutNotify(volume.y);
        ShowVolume();
        Show(mainPanel);
    }

    /// <summary>Запускає перший непройдений рівень, а якщо пройдено всі – останній.</summary>
    public void Play()
    {
        foreach (LevelData level in levels)
            if (SaveSystem.GetStars(level.index) == 0) { SelectLevel(level.index); return; }
        SelectLevel(levels[levels.Length - 1].index);
    }

    public void SelectLevel(int index)
    {
        if (!SaveSystem.IsUnlocked(index)) return;
        Click();
        SceneManager.LoadScene(levels[index - 1].sceneName);
    }

    public void OpenMain() { Click(); Show(mainPanel); }
    public void OpenLevels() { Click(); Show(levelPanel); }
    public void OpenSettings() { Click(); Show(settingsPanel); }

    /// <summary>Гучність змінюється одразу, поки гравець тягне повзунок.</summary>
    public void PreviewVolume(float _)
    {
        AudioManager.Instance?.SetVolume(musicSlider.value, soundSlider.value);
        ShowVolume();
    }

    public void SaveSettings()
    {
        SaveSystem.SaveVolume(musicSlider.value, soundSlider.value);
        OpenMain();
    }

    public void Quit()
    {
        Click();
        Application.Quit();
    }

    private void ShowVolume()
    {
        musicText.text = Mathf.RoundToInt(musicSlider.value * 100f) + "%";
        soundText.text = Mathf.RoundToInt(soundSlider.value * 100f) + "%";
    }

    private void Show(GameObject panel)
    {
        mainPanel.SetActive(panel == mainPanel);
        levelPanel.SetActive(panel == levelPanel);
        settingsPanel.SetActive(panel == settingsPanel);
    }

    private static void Click() => AudioManager.Instance?.PlaySound("click");
}
