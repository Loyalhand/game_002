using UnityEngine;

// Put this on any object with a collider to make it something the player can pick up.
public class Item : MonoBehaviour
{
    public string itemName = "Item";
    [TextArea] public string description = "";
    [Min(0f)] public float weight = 1f;
    public Color iconColor = Color.white;
    [Tooltip("How many fit in one inventory slot. Weapons and other equipment never stack, whatever this says.")]
    [Min(1)] public int maxStack = 10;

    public int StackLimit => TryGetComponent(out Equipment _) ? 1 : maxStack;

    private void Awake()
    {
        // Every item falls, rolls and can be pushed. Heavier items are harder to shove.
        if (!TryGetComponent(out Rigidbody body)) body = gameObject.AddComponent<Rigidbody>();
        body.mass = Mathf.Max(0.1f, weight);
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        if (!string.IsNullOrWhiteSpace(description) || string.IsNullOrEmpty(itemName)) return;
        string article = "AEIOUaeiou".IndexOf(itemName[0]) >= 0 ? "an" : "a";
        description = "is " + article + " " + itemName;
    }
}
