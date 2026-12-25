using System;
using UnityEngine;

/// <summary>Запас олії: одночасно життя, таймер і плата за ліхтарі.</summary>
public class OilTank : MonoBehaviour
{
    [SerializeField] private float maxOil = 100f;
    [SerializeField] private float burnRate = 1f;

    private float currentOil;

    public event Action<float> OilChanged;
    public event Action OilEmpty;

    public float Current => currentOil;
    public float Max => maxOil;

    private void Awake() => currentOil = maxOil;

    public void Refill() => Set(maxOil);

    /// <summary>Згоряння олії з часом.</summary>
    public void Burn(float deltaTime) => Remove(burnRate * deltaTime);

    /// <summary>Витрачає олію, лише якщо її більше, ніж треба.</summary>
    public bool TrySpend(float amount)
    {
        if (currentOil <= amount) return false;
        Remove(amount);
        return true;
    }

    public void Add(float amount) => Set(currentOil + amount);

    public void Remove(float amount)
    {
        if (currentOil <= 0f) return;
        Set(currentOil - amount);
        if (currentOil <= 0f) OilEmpty?.Invoke();
    }

    private void Set(float value)
    {
        currentOil = Mathf.Clamp(value, 0f, maxOil);
        OilChanged?.Invoke(currentOil);
    }
}
