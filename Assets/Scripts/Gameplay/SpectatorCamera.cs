using UnityEngine;
using UnityEngine.InputSystem;

public class SpectatorCamera : MonoBehaviour
{
    public static SpectatorCamera Instance { get; private set; }

    [Header("References")]
    public Camera spectatorCamera;
    public AudioListener audioListener;

    [Header("Movement")]
    public float moveSpeed = 10f;
    public float boostMultiplier = 2.5f;
    public float sensitivity = 0.15f;

    [HideInInspector] public bool controlsEnabled;

    private float yaw;
    private float pitch;

    private void Awake()
    {
        Instance = this;

        if (spectatorCamera == null) spectatorCamera = GetComponent<Camera>();
        if (audioListener == null) audioListener = GetComponent<AudioListener>();

        if (spectatorCamera != null) spectatorCamera.enabled = false;
        if (audioListener != null) audioListener.enabled = false;

        controlsEnabled = false;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void Activate(Vector3 position, Quaternion rotation)
    {
        transform.SetPositionAndRotation(position, rotation);

        Vector3 euler = rotation.eulerAngles;
        yaw = euler.y;
        pitch = euler.x;
        if (pitch > 180f) pitch -= 360f;

        if (spectatorCamera != null) spectatorCamera.enabled = true;
        if (audioListener != null) audioListener.enabled = true;

        controlsEnabled = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void Deactivate()
    {
        controlsEnabled = false;
        if (spectatorCamera != null) spectatorCamera.enabled = false;
        if (audioListener != null) audioListener.enabled = false;
    }

    private void Update()
    {
        if (!controlsEnabled)
            return;

        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;

        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else if (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        if (mouse != null && Cursor.lockState == CursorLockMode.Locked)
        {
            Vector2 delta = mouse.delta.ReadValue();
            yaw += delta.x * sensitivity;
            pitch -= delta.y * sensitivity;
            pitch = Mathf.Clamp(pitch, -85f, 85f);
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }

        if (keyboard == null)
            return;

        float x = (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
        float z = (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);
        float y = (keyboard.spaceKey.isPressed ? 1f : 0f) - (keyboard.leftCtrlKey.isPressed ? 1f : 0f);

        Vector3 move = transform.right * x + transform.forward * z + Vector3.up * y;
        float speed = moveSpeed * (keyboard.leftShiftKey.isPressed ? boostMultiplier : 1f);
        transform.position += move.normalized * speed * Time.deltaTime;
    }
}
