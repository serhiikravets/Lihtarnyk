using UnityEngine;

/// <summary>Дані рівня: номер, назва, сцена та короткий текст сюжету.</summary>
[CreateAssetMenu(menuName = "Ліхтарник/Дані рівня")]
public class LevelData : ScriptableObject
{
    public int index;
    public string title;
    public string sceneName;
    [TextArea] public string story;
}
