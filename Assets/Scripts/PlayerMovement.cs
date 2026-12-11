using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
public sealed class PlayerMovement : MonoBehaviour
{
    [SerializeField, Min(0f)] private float moveSpeed = 4.5f;
    [SerializeField] private Transform visual;
    [SerializeField, Min(0f)] private float turnSpeed = 720f;
    private Rigidbody2D body;
    private Vector2 input;

    private void Awake() => body = GetComponent<Rigidbody2D>();

    private void Update()
    {
        input = Vector2.zero;
        if (PaperTransition.IsBusy) return;
        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) input.x -= 1f;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) input.x += 1f;
            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) input.y -= 1f;
            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) input.y += 1f;
        }
        if (Gamepad.current != null && Gamepad.current.leftStick.ReadValue().sqrMagnitude > 0.04f)
            input = Gamepad.current.leftStick.ReadValue();
        input = Vector2.ClampMagnitude(input, 1f);
        // Four directions, retaining the last facing direction while standing still.
        if (Mathf.Abs(input.x) > Mathf.Abs(input.y)) input.y = 0;
        else input.x = 0;
        if (visual != null && input.sqrMagnitude > 0.01f)
        {
            float angle = Mathf.Atan2(input.y, input.x) * Mathf.Rad2Deg - 90f;
            visual.localRotation = Quaternion.RotateTowards(visual.localRotation,
                Quaternion.Euler(0, 0, angle), turnSpeed * Time.deltaTime);
        }
    }

    private void FixedUpdate() => body.linearVelocity = PaperTransition.IsBusy ? Vector2.zero : input * moveSpeed;

    private void OnDisable()
    {
        input = Vector2.zero;
        if (body != null) body.linearVelocity = Vector2.zero;
    }
}
