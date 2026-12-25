using UnityEngine;

/// <summary>Камера плавно рухається за ліхтарником і не виходить за межі рівня.</summary>
[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private LevelGrid grid;
    [SerializeField] private float hudHeight = 1f; // клітинки, які закриває HUD

    private Camera view;

    private void Start()
    {
        view = GetComponent<Camera>();
        transform.position = Goal();
    }

    private void LateUpdate() => Follow();

    private void Follow() =>
        transform.position = Vector3.Lerp(transform.position, Goal(), 1f - Mathf.Exp(-6f * Time.deltaTime));

    private Vector3 Goal()
    {
        float halfHeight = view.orthographicSize, halfWidth = halfHeight * view.aspect;
        float x = Limit(target.position.x, halfWidth, grid.Size.x - halfWidth);
        float y = Limit(target.position.y + hudHeight / 2f, halfHeight, grid.Size.y - halfHeight + hudHeight);
        return new Vector3(x, y, -10f);
    }

    private static float Limit(float value, float min, float max) =>
        min > max ? (min + max) / 2f : Mathf.Clamp(value, min, max);
}
