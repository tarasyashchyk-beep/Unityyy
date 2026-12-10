using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Рух")]
    public float walkSpeed = 2f;
    public float runSpeed = 5f;
    public float rotationSpeed = 12f;

    [Header("Стрибок і гравітація")]
    public float jumpHeight = 1.2f;
    public float gravity = -20f;

    [Header("Камера (залиш порожнім — візьметься Main Camera)")]
    public Transform cameraTransform;

    [Header("Керування")]
    public KeyCode runKey = KeyCode.LeftShift;
    public KeyCode jumpKey = KeyCode.Space;
    public KeyCode deathTestKey = KeyCode.K; // для тесту смерті

    private CharacterController controller;
    private Animator animator;
    private Vector3 velocity;
    private bool isDead;

    // Хеші параметрів Animator (швидше і без помилок у назвах)
    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int IsFiringHash = Animator.StringToHash("IsFiring");
    private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
    private static readonly int JumpHash = Animator.StringToHash("Jump");
    private static readonly int DeathHash = Animator.StringToHash("Death");

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponentInChildren<Animator>();

        if (animator != null)
            animator.applyRootMotion = false; // інакше персонаж "їде" сам від анімацій

        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;
    }

    void Update()
    {
        if (isDead) return;

        if (Input.GetKeyDown(deathTestKey))
        {
            Die();
            return;
        }

        bool grounded = controller.isGrounded;

        // Притискаємо до землі, щоб isGrounded працював стабільно
        if (grounded && velocity.y < 0f)
            velocity.y = -2f;

        // --- Рух WASD ---
        float h = Input.GetAxisRaw("Horizontal"); // A/D
        float v = Input.GetAxisRaw("Vertical");   // W/S
        Vector3 input = new Vector3(h, 0f, v).normalized;

        bool running = Input.GetKey(runKey);
        float targetSpeed = running ? runSpeed : walkSpeed;

        Vector3 moveDir = Vector3.zero;
        if (input.sqrMagnitude > 0.01f)
        {
            // Рух відносно камери
            float camYaw = cameraTransform != null ? cameraTransform.eulerAngles.y : 0f;
            float targetAngle = Mathf.Atan2(input.x, input.z) * Mathf.Rad2Deg + camYaw;
            moveDir = Quaternion.Euler(0f, targetAngle, 0f) * Vector3.forward;

            // Плавний поворот персонажа
            Quaternion targetRot = Quaternion.Euler(0f, targetAngle, 0f);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
        }

        // --- Стрибок ---
        if (grounded && Input.GetKeyDown(jumpKey))
        {
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            if (animator != null) animator.SetTrigger(JumpHash);
        }

        // --- Гравітація ---
        velocity.y += gravity * Time.deltaTime;

        // --- Фінальне переміщення ---
        Vector3 horizontal = moveDir * targetSpeed;
        controller.Move((horizontal + new Vector3(0f, velocity.y, 0f)) * Time.deltaTime);

        // --- Анімації ---
        if (animator != null)
        {
            // 0 = idle, 0.5 = walk, 1 = run
            float animSpeed = 0f;
            if (input.sqrMagnitude > 0.01f)
                animSpeed = running ? 1f : 0.5f;

            animator.SetFloat(SpeedHash, animSpeed, 0.1f, Time.deltaTime);
            animator.SetBool(IsGroundedHash, grounded);
            animator.SetBool(IsFiringHash, Input.GetMouseButton(0)); // ліва кнопка миші
        }
    }

    public void Die()
    {
        if (isDead) return;
        isDead = true;
        if (animator != null)
        {
            animator.SetFloat(SpeedHash, 0f);
            animator.SetBool(IsFiringHash, false);
            animator.SetTrigger(DeathHash);
        }
        controller.enabled = false;
    }
}
