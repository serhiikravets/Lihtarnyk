using System.Collections.Generic;
using UnityEngine;

/// <summary>Тінь: патрулює, переслідує ліхтарника, відступає після дотику та повертається.</summary>
[RequireComponent(typeof(Rigidbody2D))]
public class ShadowEnemy : MonoBehaviour
{
    private const float RetreatTime = 3f;

    [SerializeField] private Transform[] patrolPoints;
    [SerializeField] private float detectRadius = 4f;
    [SerializeField] private float loseRadius = 6f;
    [SerializeField] private float oilDamage = 20f;
    [SerializeField] private float patrolSpeed = 1.5f;
    [SerializeField] private float chaseSpeed = 2.5f;
    [SerializeField] private PlayerController player;
    [SerializeField] private LevelGrid grid;
    [SerializeField] private SpriteRenderer body;
    [SerializeField] private SpriteRenderer eyes; // над темрявою, тому їх видно здалеку
    [SerializeField] private Sprite calmSprite;
    [SerializeField] private Sprite angrySprite;
    [SerializeField] private Sprite calmEyes;
    [SerializeField] private Sprite angryEyes;

    private ShadowState state = ShadowState.Patrol;
    private Rigidbody2D rigidBody;
    private int patrolIndex;
    private float retreatUntil;
    private Vector2Int cell;      // клітинка, з якої тінь вийшла
    private Vector2Int nextCell;  // клітинка, до якої вона рухається
    private HashSet<Vector2Int> route;

    public ShadowState State => state;

    private void Start()
    {
        rigidBody = GetComponent<Rigidbody2D>();
        cell = nextCell = grid.ToCell(transform.position);
        Vector2Int first = grid.ToCell(patrolPoints[0].position), last = grid.ToCell(patrolPoints[1].position);
        route = new HashSet<Vector2Int>(grid.FindPath(first, c => c == last, c => true)) { first };
    }

    private void FixedUpdate()
    {
        // Якщо ліхтар запалили поруч, тінь спершу виходить зі світла.
        if (grid.IsSafe(cell) && grid.IsSafe(nextCell)) { LeaveLight(); return; }

        switch (state)
        {
            case ShadowState.Patrol: Patrol(); break;
            case ShadowState.Chase: Chase(); break;
            case ShadowState.Retreat: Retreat(); break;
            case ShadowState.Return: Return(); break;
        }
    }

    private void Update()
    {
        body.sprite = state == ShadowState.Chase ? angrySprite : calmSprite;
        eyes.sprite = state == ShadowState.Chase ? angryEyes : calmEyes;
        body.transform.localPosition = new Vector3(0f, 0.08f * Mathf.Sin(Time.time * 2.6f + detectRadius), 0f);
        body.sortingOrder = 1000 - Mathf.RoundToInt(transform.position.y * 10f);
        Color color = body.color;
        color.a = Mathf.MoveTowards(color.a, state == ShadowState.Retreat ? 0.45f : 0.95f, Time.deltaTime * 2f);
        body.color = eyes.color = color;
    }

    private void Patrol()
    {
        if (CanSeePlayer())
        {
            state = ShadowState.Chase;
            AudioManager.Instance?.PlaySound("alert");
            return;
        }
        if (!Advance(patrolSpeed)) return;
        Vector2Int target = grid.ToCell(patrolPoints[patrolIndex].position);
        if (cell == target || !StepAlongRoute(target))
        {
            // Дійшла до краю маршруту або до межі безпечної зони – розвертається.
            patrolIndex = 1 - patrolIndex;
            StepAlongRoute(grid.ToCell(patrolPoints[patrolIndex].position));
        }
    }

    private void Chase()
    {
        if (Vector2.Distance(transform.position, player.transform.position) > loseRadius || player.IsSafe)
        {
            state = ShadowState.Return;
            return;
        }
        if (!Advance(chaseSpeed)) return;
        Vector2Int target = grid.ToCell(player.transform.position);
        if (target != cell && !StepTo(c => c == target, IsDark)) state = ShadowState.Return;
    }

    private void Retreat()
    {
        if (Time.time >= retreatUntil) { state = ShadowState.Return; return; }
        if (!Advance(chaseSpeed)) return;
        // Крок у той бік, де відстань до ліхтарника найбільша.
        Vector2 danger = player.transform.position;
        float best = Vector2.Distance(grid.ToPoint(cell), danger);
        foreach (Vector2Int next in grid.Neighbours(cell))
        {
            float distance = Vector2.Distance(grid.ToPoint(next), danger);
            if (!IsDark(next) || distance <= best) continue;
            best = distance;
            nextCell = next;
        }
    }

    private void Return()
    {
        if (!Advance(patrolSpeed)) return;
        if (route.Contains(cell)) { state = ShadowState.Patrol; return; }
        // Якщо шлях до маршруту перекрито світлом, тінь чекає на місці.
        StepTo(route.Contains, IsDark);
    }

    private bool CanSeePlayer() =>
        !player.IsSafe && Vector2.Distance(transform.position, player.transform.position) <= detectRadius;

    private void OnTouchPlayer()
    {
        if (state == ShadowState.Retreat || player.IsInvulnerable || player.IsSafe) return;
        player.TakeHit(oilDamage);
        state = ShadowState.Retreat;
        retreatUntil = Time.time + RetreatTime;
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (other.gameObject == player.gameObject) OnTouchPlayer();
    }

    private bool IsDark(Vector2Int target) => !grid.IsSafe(target);

    private void LeaveLight()
    {
        if (state != ShadowState.Retreat) state = ShadowState.Return;
        if (Advance(chaseSpeed)) StepTo(IsDark, c => true);
    }

    /// <summary>Рух до nextCell. Повертає true, коли тінь стоїть у центрі клітинки.</summary>
    private bool Advance(float speed)
    {
        // Попереду щойно запалили світло – назад.
        if (!IsDark(nextCell) && IsDark(cell)) (cell, nextCell) = (nextCell, cell);
        Vector2 target = grid.ToPoint(nextCell);
        Vector2 position = Vector2.MoveTowards(rigidBody.position, target, speed * Time.fixedDeltaTime);
        rigidBody.MovePosition(position);
        if (Vector2.Distance(position, target) > 0.001f) return false;
        cell = nextCell;
        return true;
    }

    private bool StepAlongRoute(Vector2Int target)
    {
        List<Vector2Int> path = grid.FindPath(cell, c => c == target, c => true);
        if (path == null || path.Count == 0 || !IsDark(path[0])) return false;
        nextCell = path[0];
        return true;
    }

    private bool StepTo(System.Func<Vector2Int, bool> isGoal, System.Func<Vector2Int, bool> isAllowed)
    {
        List<Vector2Int> path = grid.FindPath(cell, isGoal, isAllowed);
        if (path == null || path.Count == 0) return false;
        nextCell = path[0];
        return true;
    }
}
