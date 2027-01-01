using UnityEngine;
using UnityEngine.Serialization;

// A pick-up item with its own base damage. Any player class can equip it.
public class Weapon : Equipment
{
    [SerializeField] private ClassType weaponClass = ClassType.Warrior;
    [Tooltip("Multiplied by the scaling below.")]
    [FormerlySerializedAs("damage")]
    [SerializeField, Min(0f)] private float baseDamage = 30f;

    [Header("Damage scaling (how much each stat counts)")]
    [SerializeField, Min(0f)] private float strengthScaling = 1f;
    [SerializeField, Min(0f)] private float dexterityScaling = 0f;
    [SerializeField, Min(0f)] private float intelligenceScaling = 0f;
    [SerializeField, Min(0f)] private float enduranceScaling = 0f;


    [Tooltip("Multiplies the player's attack reach.")]
    [SerializeField, Min(0.1f)] private float reachMultiplier = 1f;
    [SerializeField, Min(0.05f)] private float cooldown = 0.5f;

    public override EquipmentType Type => EquipmentType.Weapon;
    public float ReachMultiplier => reachMultiplier;
    public float Cooldown => cooldown;
    public ClassType WeaponClass => weaponClass;
    public float StrengthScaling => strengthScaling;
    public float DexterityScaling => dexterityScaling;
    public float IntelligenceScaling => intelligenceScaling;
    public float EnduranceScaling => enduranceScaling;
    public float BaseDamage => baseDamage;
}
