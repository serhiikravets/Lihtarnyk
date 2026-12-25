using UnityEngine;

/// <summary>Брама – вихід з рівня. Відкривається, коли горять усі ліхтарі.</summary>
public class Gate : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private UIManager ui;
    [SerializeField] private SpriteRenderer picture;
    [SerializeField] private SpriteRenderer glow;
    [SerializeField] private Sprite openSprite;
    [SerializeField] private Collider2D barrier;

    private bool isOpen;

    public bool IsOpen => isOpen;

    public void Open()
    {
        isOpen = true;
        picture.sprite = openSprite;
        glow.enabled = true;
        barrier.enabled = false;
        AudioManager.Instance?.PlaySound("gate");
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.TryGetComponent(out PlayerController _)) return;
        if (isOpen) gameManager.CompleteLevel();
        else ui.ShowHint("Запаліть усі ліхтарі", 2.5f);
    }
}
