using System.Collections.Generic;
using Fusion;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(NetworkCharacterController))]
public class PlayerController : NetworkBehaviour
{
    public static PlayerController LocalPlayer { get; private set; }
    public static readonly HashSet<PlayerController> All = new HashSet<PlayerController>();

    [Header("References")]
    public Camera playerCamera;
    public GameObject characterModel;
    public GameObject firstPersonGun;
    public NetworkCharacterController networkController;

    [Header("Movement & Look Settings")]
    public float moveSpeed = 6f;
    public float mouseSensitivity = 0.15f;

    [Header("Gameplay References")]
    public PlayerHealth health;
    public Transform fireOrigin;

    [Header("Model Animation")]
    public Animator[] modelAnimators;
    public string speedParameter = "Speed";
    public string firingParameter = "Firing";

    [Networked] private NetworkBool AnimMoving { get; set; }
    [Networked] private NetworkBool Firing { get; set; }

    private float yaw;
    private float pitch;
    private bool spectatorMode;
    private bool lastDead;

    public float CurrentYaw => yaw;
    public float CurrentPitch => pitch;
    public bool IsSpectator => spectatorMode;

    private void Awake()
    {
        if (networkController == null)
            networkController = GetComponent<NetworkCharacterController>();

        if (networkController != null)
        {
            networkController.maxSpeed = moveSpeed;
            networkController.rotationSpeed = 0f;
        }

        if (health == null) health = GetComponent<PlayerHealth>();

        if (modelAnimators == null || modelAnimators.Length == 0)
            modelAnimators = GetComponentsInChildren<Animator>(true);
    }

    public override void Spawned()
    {
        if (!All.Contains(this))
            All.Add(this);

        if (Object.HasInputAuthority)
        {
            LocalPlayer = this;
            yaw = transform.eulerAngles.y;
            SetCameraActive(true);
            if (characterModel != null) characterModel.SetActive(false);
            if (firstPersonGun != null) firstPersonGun.SetActive(true);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        else
        {
            SetCameraActive(false);
            if (characterModel != null) characterModel.SetActive(true);
            if (firstPersonGun != null) firstPersonGun.SetActive(false);
        }
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        All.Remove(this);

        if (LocalPlayer == this)
            LocalPlayer = null;
    }

    public void SetSpectatorMode(bool value)
    {
        spectatorMode = value;

        if (value)
            SetCameraActive(false);
    }

    public static PlayerController FindForRunnerLocalPlayer(NetworkRunner runner)
    {
        if (runner == null)
            return null;

        PlayerRef local = runner.LocalPlayer;

        foreach (PlayerController controller in All)
        {
            if (controller == null || controller.Object == null || !controller.Object.IsValid)
                continue;

            if (controller.Object.InputAuthority == local)
                return controller;
        }

        return null;
    }

    private bool CanAct()
    {
        if (spectatorMode) return false;
        if (health != null && health.IsDead) return false;
        return true;
    }

    private void SetCameraActive(bool active)
    {
        if (playerCamera == null) return;

        playerCamera.enabled = active;

        if (playerCamera.TryGetComponent(out AudioListener listener))
        {
            listener.enabled = active;
        }
    }

    private void Update()
    {
        if (Object == null || !Object.HasInputAuthority) return;
        if (!CanAct()) return;

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        if (Mouse.current == null)
            return;

        Vector2 mouseDelta = Mouse.current.delta.ReadValue();

        yaw += mouseDelta.x * mouseSensitivity;
        pitch -= mouseDelta.y * mouseSensitivity;
        pitch = Mathf.Clamp(pitch, -80f, 80f);
    }

    private void LateUpdate()
    {
        if (Object == null || !Object.HasInputAuthority) return;
        if (spectatorMode || playerCamera == null) return;

        playerCamera.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    public override void FixedUpdateNetwork()
    {
        if (Object == null) return;
        if (!Object.HasStateAuthority && !Object.HasInputAuthority) return;

        if (spectatorMode) return;
        if (health != null && health.IsDead) return;

        if (!GetInput(out NetworkInputData data))
            return;

        transform.rotation = Quaternion.Euler(0f, data.yaw, 0f);

        if (playerCamera != null)
            playerCamera.transform.localRotation = Quaternion.Euler(data.pitch, 0f, 0f);

        if (fireOrigin != null)
            fireOrigin.localRotation = Quaternion.Euler(data.pitch, 0f, 0f);

        if (networkController != null)
        {
            Vector3 moveDirection = transform.forward * data.move.y + transform.right * data.move.x;
            networkController.Move(moveDirection);
        }

        if (Object.HasStateAuthority)
        {
            AnimMoving = data.move.sqrMagnitude > 0.01f;
            Firing = data.fire;
        }
    }

    public override void Render()
    {
        bool dead = health != null && health.IsDead;
        if (dead != lastDead)
        {
            lastDead = dead;

            if (dead)
            {
                if (characterModel != null) characterModel.SetActive(false);
                if (firstPersonGun != null) firstPersonGun.SetActive(false);
            }
        }

        if (modelAnimators == null)
            return;

        float speed = AnimMoving ? 1f : 0f;

        foreach (Animator animator in modelAnimators)
        {
            if (animator == null)
                continue;

            animator.SetFloat(speedParameter, speed);
            animator.SetBool(firingParameter, Firing);
        }
    }
}
