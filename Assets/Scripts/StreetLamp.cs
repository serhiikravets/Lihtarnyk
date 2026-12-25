using System;
using UnityEngine;

/// <summary>Ліхтар. Запалений ліхтар не гасне й утворює безпечну зону.</summary>
public class StreetLamp : MonoBehaviour
{
    [SerializeField] private float oilCost = 10f;
    [SerializeField] private float safeRadius = 2.5f;
    [SerializeField] private SpriteRenderer body;
    [SerializeField] private SpriteRenderer glow;
    [SerializeField] private SpriteRenderer zone;
    [SerializeField] private Sprite litSprite;

    private bool isLit;
    private float litTime;

    public event Action LampLit;

    public bool IsLit => isLit;
    public float OilCost => oilCost;
    public float SafeRadius => safeRadius;

    /// <summary>Сила світла від 0 до 1, плавно зростає після запалювання.</summary>
    public float Power { get; private set; }

    private void Awake()
    {
        glow.enabled = false;
        zone.enabled = false;
    }

    public void Ignite()
    {
        if (isLit) return;
        isLit = true;
        litTime = Time.time;
        body.sprite = litSprite;
        glow.enabled = true;
        zone.enabled = true;
        LampLit?.Invoke();
    }

    public bool IsInSafeZone(Vector2 point) =>
        isLit && Vector2.Distance(point, transform.position) <= safeRadius;

    private void Update()
    {
        if (!isLit) return;
        float grow = Mathf.SmoothStep(0f, 1f, (Time.time - litTime) / 0.6f);
        float flicker = 1f + 0.05f * (Mathf.PerlinNoise(Time.time * 4f, transform.position.x * 7f) - 0.5f);
        Power = grow * flicker;
        glow.transform.localScale = Vector3.one * (1.5f * Power);
        // Спрайт зони має радіус 1 клітинку, тому масштаб дорівнює радіусу.
        zone.transform.localScale = Vector3.one * (safeRadius * grow);
    }
}
