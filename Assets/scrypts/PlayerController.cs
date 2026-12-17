using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(Animator))]
public class PlayerController : MonoBehaviour
{
    [Header("Налаштування руху")]
    public float walkSpeed = 3f;
    public float runSpeed = 6f;
    public float bodyTurnSpeed = 12f;
    public float jumpHeight = 1.5f;
    public float gravity = -9.81f;

    [Header("Зброя та перезарядка")]
    public float reloadDuration = 1.8f; // Тривалість анімації перезарядки в секундах
    public int magazineSize = 30;
    public int currentAmmo = 30;

    [Header("Камера (1-ша / 3-тя особа)")]
    public Transform cameraTransform;
    public ThirdPersonOrbitCamera orbitCamera;
    public bool faceCameraWhileFiring = true;

    [Header("Дії нового Input System (Player)")]
    public InputActionReference moveAction;   // Vector2 (WASD / Стрілки)
    public InputActionReference sprintAction; // Button (Left Shift)
    public InputActionReference jumpAction;   // Button (Space)
    public InputActionReference fireAction;   // Button (ЛКМ)
    public InputActionReference reloadAction; // Button (R)

    private CharacterController controller;
    private Animator animator;
    private Vector3 velocity;
    private bool isGrounded;
    private bool isDead = false;
    private bool isReloading = false;
    private Coroutine reloadCoroutine;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponent<Animator>();

        if (cameraTransform == null && orbitCamera != null)
        {
            cameraTransform = orbitCamera.transform;
        }
        else if (cameraTransform == null)
        {
            Camera mainCam = Camera.main;
            if (mainCam != null) cameraTransform = mainCam.transform;
        }
    }


    private void SetActionsEnabled(bool enabled)
    {
        InputActionReference[] refs = { moveAction, sprintAction, jumpAction, fireAction, reloadAction };
        foreach (var r in refs)
        {
            if (r == null || r.action == null) continue;
            if (enabled) r.action.Enable();
            else r.action.Disable();
        }
    }

    void Update()
    {
        if (isDead) return;

        HandleMovementAndGravity();
        HandleActions();
    }

    private void HandleMovementAndGravity()
    {
        isGrounded = controller.isGrounded;
        animator.SetBool("IsGraunde", isGrounded);

        if (isGrounded && velocity.y < 0)
        {
            velocity.y = -2f;
        }

        Vector2 moveInput = moveAction != null ? moveAction.action.ReadValue<Vector2>() : Vector2.zero;
        float x = moveInput.x; // A / D
        float z = moveInput.y; // W / S

        Vector3 camForward = Vector3.forward;
        Vector3 camRight = Vector3.right;

        if (cameraTransform != null)
        {
            camForward = cameraTransform.forward;
            camForward.y = 0f;
            if (camForward.sqrMagnitude > 0.0001f) camForward.Normalize();

            camRight = cameraTransform.right;
            camRight.y = 0f;
            if (camRight.sqrMagnitude > 0.0001f) camRight.Normalize();
        }

        Vector3 moveDir = camRight * x + camForward * z;
        if (moveDir.magnitude > 1f) moveDir.Normalize();

        bool isMoving = moveDir.magnitude > 0.1f;
        bool isRunning = sprintAction != null && sprintAction.action.IsPressed() && isMoving && !isReloading;
        bool isFiring = !isReloading && fireAction != null && fireAction.action.IsPressed();
        bool isFirstPerson = orbitCamera != null &&

orbitCamera.IsFirstPerson;

        if ((isFirstPerson || (faceCameraWhileFiring && isFiring)) && camForward.sqrMagnitude > 0.001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(camForward);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, bodyTurnSpeed * Time.deltaTime);
        }
        else if (isMoving)
        {
            Quaternion targetRot = Quaternion.LookRotation(moveDir);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, bodyTurnSpeed * Time.deltaTime);
        }

        float currentSpeed = isRunning ? runSpeed : (isMoving ? walkSpeed : 0f);
        controller.Move(moveDir * currentSpeed * Time.deltaTime);

        animator.SetFloat("Speed", currentSpeed, 0.1f, Time.deltaTime);

        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);
    }
    private IEnumerator ReloadRoutine()
    {
        isReloading = true;
        animator.SetBool("IsFliering", false);

        yield return new WaitForSeconds(reloadDuration);

        currentAmmo = magazineSize;
        isReloading = false;
        reloadCoroutine = null;
    }

    private void HandleActions()
    {

        bool isFiring = !isReloading && fireAction != null && fireAction.action.IsPressed();
        animator.SetBool("IsFliering", isFiring);

        if (Keyboard.current != null && Keyboard.current.kKey.wasPressedThisFrame)
        {
            Die();
        }
    }

    public void Die()
    {
        if (isDead) return;
        isDead = true;
        isReloading = false;
        if (reloadCoroutine != null)
        {
            StopCoroutine(reloadCoroutine);
            reloadCoroutine = null;
        }
        animator.SetBool("IsFliering", false);
        animator.SetTrigger("Death");

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
