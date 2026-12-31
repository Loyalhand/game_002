using UnityEngine;

// A pick-up item with its own damage. Any player class can equip it.
[RequireComponent(typeof(Item))]
public class Weapon : MonoBehaviour
{
    [SerializeField] private ClassType weaponClass = ClassType.Warrior;
    [SerializeField, Min(0f)] private float damage = 30f;

    [SerializeField, Min(1f)] private float range = 2.5f;
    [SerializeField, Min(0.05f)] private float cooldown = 0.5f;

    public float Range => range;
    public float Cooldown => cooldown;
    public ClassType WeaponClass => weaponClass;
    public float Damage => damage;
}
