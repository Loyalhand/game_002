using UnityEngine;

public enum EquipmentType { Head, Arms, Chest, Legs, Weapon, OffHand, Ring, Pendant }

// An item that goes into one of the player's equipment slots. Bonuses count only while it is equipped.
[RequireComponent(typeof(Item))]
public abstract class Equipment : MonoBehaviour
{
    [Tooltip("Added to the player's experience multiplier while equipped. 0.1 = 10% more.")]
    [SerializeField] private float experienceBonus = 0f;

    public abstract EquipmentType Type { get; }
    public float ExperienceBonus => experienceBonus;

    private Item item;
    public Item Item => item != null ? item : item = GetComponent<Item>();
}
