using System;
using UnityEngine;
using UnityEngine.Serialization;

public enum PlayerAttribute { Strength, Intelligence, Dexterity, Vitality, Endurance }

// Every number that describes the player lives here. The other player scripts read from it.
// Base stats are the same for everyone; the player's class multiplies them.
[DisallowMultipleComponent]
public class PlayerStats : MonoBehaviour
{
    [Serializable]
    public struct ClassMultipliers
    {
        [Min(0f)] public float strengthMultiplier;
        [Min(0f)] public float intelligenceMultiplier;
        [Min(0f)] public float dexterityMultiplier;
        [Min(0.01f)] public float vitalityMultiplier;
        [Min(0.01f)] public float enduranceMultiplier;
        [Tooltip("Multiplies walking and sprinting speed, on top of dexterity.")]
        [Min(0f)] public float speedMultiplier;
        [Min(0f)] public float jumpMultiplier;
        [Tooltip("Multiplies how much weight the player can carry.")]
        [Min(0f)] public float weightMultiplier;
        [Tooltip("Share of the weight limit the player can carry before slowing down.")]
        [Range(0f, 1f)] public float weightThreshold;
    }

    [Header("Class multipliers (1 = same as base)")]
    public ClassMultipliers warrior = new ClassMultipliers { strengthMultiplier = 2f, intelligenceMultiplier = 0.8f, dexterityMultiplier = 1f, vitalityMultiplier = 1f, enduranceMultiplier = 1.2f, speedMultiplier = 1f, jumpMultiplier = 1f, weightMultiplier = 1.2f, weightThreshold = 0.7f };
    public ClassMultipliers tank = new ClassMultipliers { strengthMultiplier = 3f, intelligenceMultiplier = 0.6f, dexterityMultiplier = 0.7f, vitalityMultiplier = 1.5f, enduranceMultiplier = 0.9f, speedMultiplier = 1f, jumpMultiplier = 0.8f, weightMultiplier = 1.5f, weightThreshold = 0.8f };
    public ClassMultipliers rogue = new ClassMultipliers { strengthMultiplier = 1.5f, intelligenceMultiplier = 1.1f, dexterityMultiplier = 1.6f, vitalityMultiplier = 0.75f, enduranceMultiplier = 1.4f, speedMultiplier = 1f, jumpMultiplier = 1.3f, weightMultiplier = 0.8f, weightThreshold = 0.6f };
    public ClassMultipliers mage = new ClassMultipliers { strengthMultiplier = 1f, intelligenceMultiplier = 2f, dexterityMultiplier = 0.9f, vitalityMultiplier = 0.6f, enduranceMultiplier = 0.8f, speedMultiplier = 1f, jumpMultiplier = 1.1f, weightMultiplier = 0.6f, weightThreshold = 0.5f };

    [Header("Level")]
    [Tooltip("Goes up with experience. Each level gives points to spend on attributes.")]
    [Min(1)] public int level = 1;
    [Tooltip("Experience needed to go from level 1 to 2. Level 2 to 3 needs twice this, 3 to 4 three times, and so on.")]
    [Min(1f)] public float baseExperienceToLevel = 100f;
    [Min(0)] public int pointsPerLevel = 1;
    [Tooltip("Multiplies the experience gained from defeating enemies. 2 = double. Equipment adds to it.")]
    [FormerlySerializedAs("experienceMultiplier")]
    [Min(0f)] public float baseExperienceMultiplier = 1f;

    [Header("Attributes")]
    [Tooltip("Scales fist damage, and damage of weapons that use strength. 10 = base damage.")]
    [Min(0f)] public float baseStrength = 10f;
    [Tooltip("Scales damage of weapons that use intelligence. 10 = their base damage.")]
    [Min(0f)] public float baseIntelligence = 10f;
    [Tooltip("Scales movement speed, and damage of weapons that use dexterity. 10 = base speed and damage.")]
    [Min(0f)] public float baseDexterity = 10f;
    [Tooltip("Scales max health. 10 = base health.")]
    [Min(0.1f)] public float baseVitality = 10f;
    [Tooltip("Scales max stamina, and damage of weapons that use endurance. 10 = base stamina.")]
    [Min(0.1f)] public float baseEndurance = 10f;

    [Header("Health")]
    [Min(1f)] public float baseHealth = 100f;
    [Tooltip("Damage per second anywhere outside a safe zone.")]
    [Min(0f)] public float worldDamagePerSecond = 5f;
    [Tooltip("Falling below this height kills the player.")]
    public float killHeight = -20f;
    [Tooltip("Landing faster than this hurts.")]
    [Min(0f)] public float safeFallSpeed = 12f;
    [Min(0f)] public float damagePerExtraSpeed = 10f;

    [Header("Movement")]
    [FormerlySerializedAs("speed")]
    [Min(0f)] public float baseSpeed = 5f;
    [FormerlySerializedAs("sprintSpeed")]
    [Min(0f)] public float baseSprintSpeed = 8f;
    [Tooltip("Speed multiplier while exhausted.")]
    [Range(0.1f, 1f)] public float exhaustedSpeedMultiplier = 0.5f;
    [FormerlySerializedAs("jumpHeight")]
    [Min(0f)] public float baseJumpHeight = 1.3f;
    [Min(0f)] public float gravity = 20f;

    [Header("Stamina")]
    [FormerlySerializedAs("maxStamina")]
    [Min(1f)] public float baseStamina = 100f;
    [Min(0f)] public float drainPerSecond = 25f;
    [Min(0f)] public float regenPerSecond = 15f;
    [Min(0f)] public float regenDelay = 1f;
    [Tooltip("After running out, the fraction needed before sprinting again.")]
    [Range(0f, 1f)] public float recoveryThreshold = 0.25f;

    [Header("Attacking")]
    [Tooltip("Base damage when no weapon is equipped.")]
    [FormerlySerializedAs("fistDamage")]
    [Min(0f)] public float baseFistDamage = 5f;
    [Tooltip("How far attacks go, measured from the camera. The equipped weapon multiplies it; fists use it as it is.")]
    [FormerlySerializedAs("fistReach")]
    [Min(0.1f)] public float attackReach = 0.8f;
    [Min(0.05f)] public float fistCooldown = 0.5f;
    [Tooltip("Size of the attack box, for fists and weapons.")]
    [Min(0.05f)] public float attackWidth = 0.6f;
    [Min(0.05f)] public float attackHeight = 0.6f;

    [Header("Interacting")]
    [Tooltip("How far away the player can interact with things, such as picking up items.")]
    [Min(0f)] public float interactReach = 2.5f;
    [Tooltip("How far off the crosshair an item can be, in degrees.")]
    [Range(0f, 180f)] public float aimAssist = 25f;
    [Tooltip("Total item weight the player can carry.")]
    [Min(0f)] public float baseWeightLimit = 10f;
    [Tooltip("Multiplies speed from the class's weight threshold up to the limit.")]
    [Range(0f, 1f)] public float weightPenalty = 0.6f;
    [Tooltip("Multiplies speed at the weight limit or over it. 0 = can't move.")]
    [Range(0f, 1f)] public float overloadedSpeed = 0f;
    [Tooltip("Read once when the game starts.")]
    [Min(1)] public int slotCount = 20;

    // Base stats multiplied by the player's current class. Other scripts should use these.
    public float MaxHealth => baseHealth * Vitality / 10f;

    // Fists use strength. Weapons add up their share of each stat, where a stat of 10 counts as 1.
    public float AttackDamage(Weapon equipped)
    {
        if (equipped == null) return baseFistDamage * Strength / 10f;
        float scale = equipped.StrengthScaling * Strength + equipped.DexterityScaling * Dexterity
            + equipped.IntelligenceScaling * Intelligence + equipped.EnduranceScaling * Endurance;
        return equipped.BaseDamage * scale / 10f;
    }

    public float ExperienceMultiplier
    {
        get
        {
            if (equipment == null) TryGetComponent(out equipment);
            return Mathf.Max(0f, baseExperienceMultiplier + (equipment != null ? equipment.ExperienceBonus : 0f));
        }
    }

    public float ExperienceToLevel => baseExperienceToLevel * level;

    // The attribute before class multipliers. Can be read or changed.
    public ref float Base(PlayerAttribute attribute)
    {
        switch (attribute)
        {
            case PlayerAttribute.Strength: return ref baseStrength;
            case PlayerAttribute.Intelligence: return ref baseIntelligence;
            case PlayerAttribute.Dexterity: return ref baseDexterity;
            case PlayerAttribute.Vitality: return ref baseVitality;
            default: return ref baseEndurance;
        }
    }

    public float Strength => baseStrength * Current.strengthMultiplier;
    public float Intelligence => baseIntelligence * Current.intelligenceMultiplier;
    public float Dexterity => baseDexterity * Current.dexterityMultiplier;
    public float Vitality => baseVitality * Current.vitalityMultiplier;
    public float Endurance => baseEndurance * Current.enduranceMultiplier;
    // PlayerMovement also multiplies these by exhaustion and carried weight.
    public float Speed => baseSpeed * Dexterity / 10f * Current.speedMultiplier;
    public float SprintSpeed => baseSprintSpeed * Dexterity / 10f * Current.speedMultiplier;
    public float JumpHeight => baseJumpHeight * Current.jumpMultiplier;
    public float MaxStamina => baseStamina * Endurance / 10f;
    public float WeightLimit => baseWeightLimit * Current.weightMultiplier;
    public float WeightThreshold => WeightLimit * Current.weightThreshold;

    // The small margin allows for rounding.
    private const float Margin = 0.001f;
    public bool CanCarry(float weight) => weight <= WeightLimit + Margin;
    public bool IsOverloaded(float weight) => weight > 0f && weight >= WeightLimit - Margin;
    public bool IsSlowed(float weight) => weight > 0f && !IsOverloaded(weight) && weight >= WeightThreshold - Margin;
    public float WeightSpeed(float weight) => IsOverloaded(weight) ? overloadedSpeed : IsSlowed(weight) ? weightPenalty : 1f;

    private PlayerClass chosen;
    private PlayerEquipment equipment;

    private ClassMultipliers Current
    {
        get
        {
            if (chosen == null) TryGetComponent(out chosen);
            ClassType type = chosen != null ? chosen.Type : ClassType.Warrior;
            return type == ClassType.Tank ? tank : type == ClassType.Rogue ? rogue : type == ClassType.Mage ? mage : warrior;
        }
    }
}
