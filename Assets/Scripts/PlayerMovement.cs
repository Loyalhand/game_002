using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(LookSettings), typeof(CharacterController), typeof(PlayerStamina))]
[RequireComponent(typeof(PlayerInventory), typeof(PlayerClass))]
public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float speed = 5f;
    [SerializeField] private float sprintSpeed = 8f;
    [Tooltip("Speed multiplier while exhausted.")]
    [SerializeField, Range(0.1f, 1f)] private float exhaustedSpeedMultiplier = 0.5f;
    [SerializeField] private float jumpHeight = 1.3f;
    [SerializeField] private float gravity = 20f;
    [Tooltip("Landing faster than this hurts.")]
    [SerializeField] private float safeFallSpeed = 12f;
    [SerializeField] private float damagePerExtraSpeed = 10f;
    private float verticalVelocity;
    private bool flying;
    private bool skipFallDamage;
    private PlayerHealth health;
    private PlayerStamina stamina;
    private LookSettings settings;

    private CharacterController controller;
    private Transform eye;
    private float yaw;
    private float pitch;

    private void Start()
    {
        eye = GetComponentInChildren<Camera>().transform;
        settings = GetComponent<LookSettings>();
        controller = GetComponent<CharacterController>();
        stamina = GetComponent<PlayerStamina>();
        if (!TryGetComponent<PlayerAttack>(out _)) gameObject.AddComponent<PlayerAttack>();
        if (!TryGetComponent(out health)) health = gameObject.AddComponent<PlayerHealth>();
        yaw = transform.eulerAngles.y;
    }

    private void Update()
    {
        Look();
        Move();
    }

    public void StopFalling() => verticalVelocity = 0f;

    // A CharacterController doesn't push physics objects by itself.
    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        Rigidbody body = hit.rigidbody;
        if (body == null || body.isKinematic || hit.moveDirection.y < -0.3f) return;
        Vector3 push = new Vector3(hit.moveDirection.x, 0f, hit.moveDirection.z);
        body.AddForce(push * 2f, ForceMode.Force);
    }

    private void Look()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        if (settings.IsOpen || Cursor.lockState != CursorLockMode.Locked) return;

        // Mouse delta is already per frame, so no Time.deltaTime here.
        Vector2 delta = mouse.delta.ReadValue() * settings.mouseSensitivity;
        yaw += delta.x;
        pitch = Mathf.Clamp(pitch - delta.y, -89f, 89f);

        // The body turns left and right; only the camera tilts up and down.
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        eye.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    private void Move()
    {
        Keyboard keyboard = Keyboard.current;
        bool canInput = keyboard != null && !DebugView.MouseMode && !settings.IsOpen && !GetComponent<PlayerInventory>().IsOpen;

        Vector3 direction = Vector3.zero;
        if (canInput)
        {
            if (keyboard.aKey.isPressed) direction.x -= 1f;
            if (keyboard.dKey.isPressed) direction.x += 1f;
            if (keyboard.sKey.isPressed) direction.z -= 1f;
            if (keyboard.wKey.isPressed) direction.z += 1f;
        }

        // A small downward speed on the ground keeps isGrounded reliable.
        if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;

        if (canInput && controller.isGrounded && keyboard.spaceKey.wasPressedThisFrame)
            verticalVelocity = Mathf.Sqrt(2f * gravity * jumpHeight);

        verticalVelocity -= gravity * Time.deltaTime;

        // F6 toggles flight in dev view. Space rises, Left Ctrl descends.
        if (!DebugView.IsActive) flying = false;
        else if (keyboard != null && keyboard.f6Key.wasPressedThisFrame) { flying = !flying; verticalVelocity = 0f; }
        if (flying)
        {
            skipFallDamage = true;
            verticalVelocity = 0f;
            if (canInput && keyboard.spaceKey.isPressed) verticalVelocity += sprintSpeed;
            if (canInput && keyboard.leftCtrlKey.isPressed) verticalVelocity -= sprintSpeed;
        }

        // Relative to where the body faces, so looking up or down doesn't lift you off the ground.
        // Stamina is only spent when actually moving.
        bool sprinting = canInput && keyboard.leftShiftKey.isPressed && direction != Vector3.zero && stamina.TryUse();
        float currentSpeed = sprinting ? sprintSpeed : speed;
        if (stamina.IsExhausted) currentSpeed = speed * exhaustedSpeedMultiplier;
        Vector3 velocity = transform.rotation * direction.normalized * currentSpeed;
        velocity.y = verticalVelocity;

        // CharacterController.Move stops at colliders and slides along them.
        CollisionFlags hit = controller.Move(velocity * Time.deltaTime);
        if (!flying && (hit & CollisionFlags.Below) != 0 && skipFallDamage) skipFallDamage = false;
        else if (!flying && (hit & CollisionFlags.Below) != 0 && -verticalVelocity > safeFallSpeed)
        {
            float impact = -verticalVelocity;
            verticalVelocity = -2f;
            health.TakeDamage((impact - safeFallSpeed) * damagePerExtraSpeed);
        }
        if ((hit & CollisionFlags.Above) != 0 && verticalVelocity > 0f) verticalVelocity = 0f;
    }
}
