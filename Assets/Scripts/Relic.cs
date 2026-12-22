using UnityEngine;

[CreateAssetMenu(fileName = "New Relic", menuName = "Rogue Chef/Relic")]
public class Relic : ScriptableObject
{
    public string relicName;
    public Sprite icon;
    [TextArea(2, 5)] public string description;
}
