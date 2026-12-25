using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>HUD, підказки та вікна паузи, перемоги й поразки.</summary>
public class UIManager : MonoBehaviour
{
    [Header("HUD")]
    [SerializeField] private RectTransform oilFill;
    [SerializeField] private Image oilFillImage;
    [SerializeField] private Text oilText;
    [SerializeField] private Text lampsText;
    [SerializeField] private Text titleText;
    [SerializeField] private GameObject hintBox;
    [SerializeField] private Text hintText;
    [SerializeField] private Image damageFlash;

    [Header("Вікна")]
    [SerializeField] private GameObject shade;
    [SerializeField] private GameObject pauseWindow;
    [SerializeField] private GameObject victoryWindow;
    [SerializeField] private GameObject defeatWindow;
    [SerializeField] private Image[] stars;
    [SerializeField] private Sprite starOn;
    [SerializeField] private Text victoryText;
    [SerializeField] private Text defeatText;
    [SerializeField] private GameObject nextButton;

    private static readonly Color FullColor = new Color(1f, 0.79f, 0.3f), LowColor = new Color(0.95f, 0.36f, 0.27f);

    private float oilWidth;
    private int litCount, lampTotal;
    private string stickyHint;       // показується, доки гравець біля ліхтаря
    private float temporaryUntil;    // тимчасова підказка важливіша за постійну

    private void Awake()
    {
        oilWidth = oilFill.sizeDelta.x;
        HideHint();
    }

    private void Update()
    {
        if (temporaryUntil > 0f && Time.time >= temporaryUntil)
        {
            temporaryUntil = 0f;
            Present(stickyHint);
        }
        Color flash = damageFlash.color;
        flash.a = Mathf.MoveTowards(flash.a, 0f, Time.deltaTime * 0.9f);
        damageFlash.color = flash;
    }

    public void SetTitle(string text) => titleText.text = text;

    public void UpdateOil(float value)
    {
        oilFill.sizeDelta = new Vector2(oilWidth * value / 100f, oilFill.sizeDelta.y);
        oilFill.gameObject.SetActive(value > 1f);
        oilFillImage.color = value <= 25f ? LowColor : FullColor;
        oilText.text = $"Олія {Mathf.CeilToInt(value)} / 100";
    }

    public void UpdateLamps(int lit, int total)
    {
        litCount = lit;
        lampTotal = total;
        lampsText.text = $"Ліхтарі {lit} / {total}";
    }

    /// <summary>Постійна підказка. Зникає після HideHint().</summary>
    public void ShowHint(string text)
    {
        stickyHint = text;
        temporaryUntil = 0f;
        Present(text);
    }

    /// <summary>Підказка на кілька секунд.</summary>
    public void ShowHint(string text, float seconds)
    {
        temporaryUntil = Time.time + seconds;
        Present(text);
    }

    public void HideHint()
    {
        stickyHint = null;
        if (temporaryUntil <= 0f) Present(null);
    }

    private void Present(string text)
    {
        hintBox.SetActive(!string.IsNullOrEmpty(text));
        if (!string.IsNullOrEmpty(text)) hintText.text = text;
    }

    public void FlashDamage() => damageFlash.color = new Color(0.75f, 0.12f, 0.12f, 0.45f);

    public void ShowPause(bool visible)
    {
        shade.SetActive(visible);
        pauseWindow.SetActive(visible);
    }

    public void ShowVictory(int count, float oil)
    {
        shade.SetActive(true);
        victoryWindow.SetActive(true);
        victoryText.text = $"Залишок олії: {Mathf.CeilToInt(oil)}\nЛіхтарі: {litCount} / {lampTotal}";
        StartCoroutine(LightStars(count));
    }

    /// <summary>Після останнього рівня замість кнопки показується кінець історії.</summary>
    public void ShowEnding()
    {
        nextButton.SetActive(false);
        victoryText.text += "\nУ місті знову світло, і тіні зникли!";
    }

    public void ShowDefeat(int lit)
    {
        shade.SetActive(true);
        defeatWindow.SetActive(true);
        defeatText.text = $"Олія скінчилася\nЗапалено ліхтарів: {lit} / {lampTotal}";
    }

    // Ігровий час у вікні перемоги стоїть, тому анімація йде за реальним часом (або за кроком запису відео).
    private static float FrameTime => Time.captureDeltaTime > 0f ? Time.captureDeltaTime : Time.unscaledDeltaTime;

    private IEnumerator LightStars(int count)
    {
        for (int i = 0; i < count; i++)
        {
            for (float t = 0f; t < 0.25f; t += FrameTime) yield return null;
            stars[i].sprite = starOn;
            for (float t = 0f; t < 0.2f; t += FrameTime)
            {
                stars[i].transform.localScale = Vector3.one * Mathf.Lerp(1.5f, 1f, t / 0.2f);
                yield return null;
            }
            stars[i].transform.localScale = Vector3.one;
        }
    }
}
