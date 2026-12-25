using UnityEngine;

/// <summary>Нічна темрява над рівнем. Лампа гравця, ліхтарі та брама її розсіюють.</summary>
[RequireComponent(typeof(SpriteRenderer))]
public class NightOverlay : MonoBehaviour
{
    private const int MaxLights = 16;

    [SerializeField] private PlayerController player;
    [SerializeField] private LevelGrid grid;
    [SerializeField] private Gate gate;

    private readonly Vector4[] lights = new Vector4[MaxLights];
    private Material material;

    private void Start() => material = GetComponent<SpriteRenderer>().material;

    private void LateUpdate()
    {
        int count = 0;
        // Що менше олії, то слабше світить лампа.
        float oil = player.Tank.Current / player.Tank.Max;
        Vector3 position = player.transform.position;
        lights[count++] = new Vector4(position.x, position.y, Mathf.Lerp(1.6f, 3.4f, oil), 0.95f);
        foreach (StreetLamp lamp in grid.Lamps)
        {
            if (!lamp.IsLit) continue;
            Vector3 p = lamp.transform.position;
            lights[count++] = new Vector4(p.x, p.y, (lamp.SafeRadius + 1.3f) * lamp.Power, 1f);
        }
        if (gate.IsOpen)
            lights[count++] = new Vector4(gate.transform.position.x, gate.transform.position.y, 2.4f, 0.9f);
        material.SetVectorArray("_Lights", lights);
        material.SetInt("_LightCount", count);
    }
}
