using System;
using UnityEngine;
using UnityEngine.Serialization;

// Every number that describes the player lives here. The other player scripts read from it.
// Base stats are the same for everyone; the player's class multiplies them.
[DisallowMultipleComponent]
public class PlayerStats : MonoBehaviour
{
    [Serializable]
    public struct ClassMultipliers
    {
        [Min(0.01f)] public float healthMultiplier;
        [Tooltip("Multiplies fist damage.")]
        [Min(0f)] public float strengthMultiplier;
        [Tooltip("Multiplies walking and sprinting speed.")]
        [Min(0f)] public float speedMultiplier;
        [Min(0f)] public float jumpMultiplier;
        [Min(0.01f)] public float staminaMultiplier;
        [Tooltip("Multiplies how much weight the player can carry.")]
        [Min(0f)] public float weightMultiplier;
        [Tooltip("Share of the weight limit the player can carry before slowing down.")]
        [Range(0f, 1f)] public float weightThreshold;
    }

    [Header("Class multipliers (1 = same as base)")]
    public ClassMultipliers warrior = new ClassMultipliers { healthMultiplier = 1f, strengthMultiplier = 2f, speedMultiplier = 1f, jumpMultiplier = 1f, staminaMultiplier = 1f, weightMultiplier = 1.2f, weightThreshold = 0.7f };
    public ClassMultipliers tank = new ClassMultipliers { healthMultiplier = 1.5f, strengthMultiplier = 3f, speedMultiplier = 1f, jumpMultiplier = 0.8f, staminaMultiplier = 1f, weightMultiplier = 1.5f, weightThreshold = 0.8f };
    public ClassMultipliers rogue = new ClassMultipliers { healthMultiplier = 0.75f, strengthMultiplier = 1.5f, speedMultiplier = 1f, jumpMultiplier = 1.3f, staminaMultiplier = 1f, weightMultiplier = 0.8f, weightThreshold = 0.6f };
    public ClassMultipliers mage = new ClassMultipliers { healthMultiplier = 0.6f, strengthMultiplier = 1f, speedMultiplier = 1f, jumpMultiplier = 1.1f, staminaMultiplier = 1f, weightMultiplier = 0.6f, weightThreshold = 0.5f };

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
    [Tooltip("How far punches go, measured from the camera like a weapon's range.")]
    [Min(0.1f)] public float fistReach = 0.8f;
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
    public float MaxHealth => baseHealth * Current.healthMultiplier;
    public float PunchDamage => baseFistDamage * Current.strengthMultiplier;
    public float Speed => baseSpeed * Current.speedMultiplier;
    public float SprintSpeed => baseSprintSpeed * Current.speedMultiplier;
    public float JumpHeight => baseJumpHeight * Current.jumpMultiplier;
    public float MaxStamina => baseStamina * Current.staminaMultiplier;
    public float WeightLimit => baseWeightLimit * Current.weightMultiplier;
    public float WeightThreshold => WeightLimit * Current.weightThreshold;

    // The small margin allows for rounding.
    private const float Margin = 0.001f;
    public bool CanCarry(float weight) => weight <= WeightLimit + Margin;
    public bool IsOverloaded(float weight) => weight > 0f && weight >= WeightLimit - Margin;
    public bool IsSlowed(float weight) => weight > 0f && !IsOverloaded(weight) && weight >= WeightThreshold - Margin;
    public float WeightSpeed(float weight) => IsOverloaded(weight) ? overloadedSpeed : IsSlowed(weight) ? weightPenalty : 1f;

    private ClassMultipliers Current
    {
        get
        {
            ClassType type = TryGetComponent(out PlayerClass chosen) ? chosen.Type : ClassType.Warrior;
            return type == ClassType.Tank ? tank : type == ClassType.Rogue ? rogue : type == ClassType.Mage ? mage : warrior;
        }
    }
}
