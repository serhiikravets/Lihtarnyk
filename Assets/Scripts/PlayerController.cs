using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Ліхтарник: рух, запалювання ліхтарів, удари тіней.</summary>
[RequireComponent(typeof(Rigidbody2D), typeof(OilTank))]
public class PlayerController : MonoBehaviour
{
    private const float InvulnerableTime = 2f;

    [SerializeField] private float speed = 3f;
    [SerializeField] private UIManager ui;
    [SerializeField] private LevelGrid grid;
    [SerializeField] private SpriteRenderer body;
    [SerializeField] private Transform glow;
    [SerializeField] private Sprite[] walkFrames;

    private Rigidbody2D rigidBody;
    private OilTank oilTank;
    private StreetLamp nearestLamp;
    private InputAction moveAction;
    private InputAction interactAction;
    private float invulnerableUntil;
    private bool isInvulnerable;
    private float walkTime;
    private Vector2 direction;

    public OilTank Tank => oilTank;
    public bool IsInvulnerable => isInvulnerable;
    public bool IsSafe => grid.IsSafe((Vector2)transform.position);

    /// <summary>Якщо true, клавіатура не читається: ліхтарником керує демонстрація.</summary>
    public bool ExternalControl { get; set; }

    private void Awake()
    {
        rigidBody = GetComponent<Rigidbody2D>();
        oilTank = GetComponent<OilTank>();
        moveAction = new InputAction("Move", InputActionType.Value);
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
            .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
        interactAction = new InputAction("Interact", InputActionType.Button, "<Keyboard>/e");
    }

    private void OnEnable() { moveAction.Enable(); interactAction.Enable(); }
    private void OnDisable() { moveAction.Disable(); interactAction.Disable(); }

    private void Update()
    {
        if (Time.timeScale == 0f) return;
        if (!ExternalControl)
        {
            Move(moveAction.ReadValue<Vector2>());
            if (interactAction.WasPressedThisFrame()) Interact();
        }
        isInvulnerable = Time.time < invulnerableUntil;
        UpdateNearestLamp();
        Animate();
        oilTank.Burn(Time.deltaTime);
    }

    private void FixedUpdate() => rigidBody.linearVelocity = (direction + CornerHelp()) * speed;

    /// <summary>Підправляє ліхтарника до середини вулиці, щоб він не чіплявся за кути будинків.</summary>
    private Vector2 CornerHelp()
    {
        bool isHorizontal = Mathf.Abs(direction.x) > 0.99f, isVertical = Mathf.Abs(direction.y) > 0.99f;
        if (!isHorizontal && !isVertical) return Vector2.zero;
        Vector2Int cell = grid.ToCell(rigidBody.position);
        if (!grid.IsRoad(cell + Vector2Int.RoundToInt(direction))) return Vector2.zero;
        Vector2 offset = grid.ToPoint(cell) - rigidBody.position;
        float side = isHorizontal ? offset.y : offset.x;
        if (Mathf.Abs(side) < 0.18f) return Vector2.zero;
        return isHorizontal ? new Vector2(0f, Mathf.Sign(side) * 0.8f) : new Vector2(Mathf.Sign(side) * 0.8f, 0f);
    }

    /// <summary>Рух у восьми напрямках з однаковою швидкістю.</summary>
    public void Move(Vector2 newDirection) =>
        direction = newDirection.sqrMagnitude > 0.01f ? newDirection.normalized : Vector2.zero;

    /// <summary>Запалює найближчий згаслий ліхтар, якщо вистачає олії.</summary>
    public void Interact()
    {
        if (nearestLamp == null) return;
        if (oilTank.TrySpend(nearestLamp.OilCost))
        {
            nearestLamp.Ignite();
            AudioManager.Instance?.PlaySound("ignite");
            nearestLamp = null;
            ui.HideHint();
        }
        else
        {
            AudioManager.Instance?.PlaySound("deny");
            ui.ShowHint("Замало олії", 1.5f);
        }
    }

    public void TakeHit(float amount)
    {
        if (isInvulnerable) return;
        isInvulnerable = true;
        invulnerableUntil = Time.time + InvulnerableTime;
        AudioManager.Instance?.PlaySound("hit");
        ui.FlashDamage();
        oilTank.Remove(amount);
    }

    private void UpdateNearestLamp()
    {
        const float reach = 1.1f;
        StreetLamp found = null;
        float best = reach;
        foreach (StreetLamp lamp in grid.Lamps)
        {
            float distance = Vector2.Distance(transform.position, lamp.transform.position);
            if (lamp.IsLit || distance > best) continue;
            best = distance;
            found = lamp;
        }
        if (found == nearestLamp) return;
        nearestLamp = found;
        if (nearestLamp != null) ui.ShowHint("E – запалити ліхтар (10 олії)");
        else ui.HideHint();
    }

    private void Animate()
    {
        bool isWalking = direction != Vector2.zero;
        walkTime = isWalking ? walkTime + Time.deltaTime : 0f;
        body.sprite = walkFrames[isWalking ? 1 + (int)(walkTime * 6f) % 2 : 0];
        if (Mathf.Abs(direction.x) > 0.1f)
        {
            float side = Mathf.Sign(direction.x);
            body.flipX = side < 0f;
            glow.localPosition = new Vector3(0.36f * side, glow.localPosition.y, 0f);
        }
        body.enabled = !isInvulnerable || Mathf.Repeat(Time.time, 0.2f) > 0.08f;
        body.sortingOrder = 1000 - Mathf.RoundToInt(transform.position.y * 10f);
        glow.localScale = Vector3.one * (0.75f + 0.06f * Mathf.Sin(Time.time * 9f));
    }
}
