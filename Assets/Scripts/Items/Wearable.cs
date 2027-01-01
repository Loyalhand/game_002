using UnityEngine;

// Armor, off-hand items, rings and pendants. Weapons have their own script.
public class Wearable : Equipment
{
    [SerializeField] private EquipmentType type = EquipmentType.Head;

    public override EquipmentType Type => type;
}
