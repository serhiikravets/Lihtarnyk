using UnityEngine;

/// <summary>Бідон з олією. Підбирається дотиком.</summary>
public class OilCan : MonoBehaviour
{
    [SerializeField] private float amount = 25f;
    [SerializeField] private Transform picture;

    private void Update() =>
        picture.localPosition = new Vector3(0f, 0.06f * Mathf.Sin(Time.time * 3f + transform.position.x), 0f);

    public void Collect(OilTank tank)
    {
        tank.Add(amount);
        AudioManager.Instance?.PlaySound("can");
        Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.TryGetComponent(out OilTank tank)) Collect(tank);
    }
}
