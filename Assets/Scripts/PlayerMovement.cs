using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float speed = 5f;
    [SerializeField] private float mouseSensitivity = 0.1f;

    private Transform eye;
    private float yaw;
    private float pitch;

    private void Start()
    {
        eye = GetComponentInChildren<Camera>().transform;
        yaw = transform.eulerAngles.y;
        LockCursor(true);
    }

    private void Update()
    {
        Look();
        Move();
    }

    private void Look()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        // Escape frees the cursor, clicking captures it again.
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) LockCursor(false);
        else if (mouse.leftButton.wasPressedThisFrame) LockCursor(true);

        if (Cursor.lockState != CursorLockMode.Locked) return;

        // Mouse delta is already per frame, so no Time.deltaTime here.
        Vector2 delta = mouse.delta.ReadValue() * mouseSensitivity;
        yaw += delta.x;
        pitch = Mathf.Clamp(pitch - delta.y, -89f, 89f);

        // The body turns left and right; only the camera tilts up and down.
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        eye.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    private void Move()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        Vector3 direction = Vector3.zero;
        if (keyboard.aKey.isPressed) direction.x -= 1f;
        if (keyboard.dKey.isPressed) direction.x += 1f;
        if (keyboard.sKey.isPressed) direction.z -= 1f;
        if (keyboard.wKey.isPressed) direction.z += 1f;

        // Relative to where the body faces, so looking up or down doesn't lift you off the ground.
        Vector3 move = transform.rotation * direction.normalized;
        transform.position += move * (speed * Time.deltaTime);
    }

    private static void LockCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}
