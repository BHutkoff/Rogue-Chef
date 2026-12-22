using UnityEngine;

[CreateAssetMenu(fileName = "New Enemy", menuName = "Enemy/Enemy Data")]
public class EnemyData : ScriptableObject
{
    public string enemyName;     // Name of the enemy
    [UnityEngine.Serialization.FormerlySerializedAs("maxHealth")] public int capacity;
    [UnityEngine.Serialization.FormerlySerializedAs("burnDamage")] public int satiationPerTurn;
    [UnityEngine.Serialization.FormerlySerializedAs("burnDuration")] public float duration;

    public Sprite portrait;
    public Texture2D blunderbussSheet;
    public bool cycleAttacks;

    // Array of attacks for the enemy
    public Attack[] attacks;
}

[System.Serializable]
public class Attack
{
    public string attackName;  // Name of the attack (e.g., Fireball)
    [Min(0)] public int damage; // Damage per hit
    [Min(1)] public int hits = 1;
    public int HitCount => Mathf.Max(1, hits);
    [Min(0)] public int spicy;
    [Min(0)] public int damagePerIngredient;
    [Min(0)] public int nextHitBonus; // Per hit of the next damaging action.
    [Min(0)] public float cooldown; // Turns skipped after use.
}
