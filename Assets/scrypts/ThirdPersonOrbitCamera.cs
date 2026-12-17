using UnityEngine;
using UnityEngine.InputSystem;

public class ThirdPersonOrbitCamera : MonoBehaviour
{
    public enum ViewMode
    {
        ThirdPerson,
        FirstPerson
    }

    [Header("Ціль і режими виду")]
    public Transform target;
    public Transform headPoint;
    public ViewMode currentView = ViewMode.ThirdPerson;

    [Header("Налаштування 3-ї особи")]
    public Vector3 thirdPersonOffset = new Vector3(0f, 1.6f, 0f);
    public float thirdPersonDistance = 5f;
    public float minDistance = 1.5f;
    public float maxDistance = 10f;

    [Header("Налаштування 1-ї особи (від лиця)")]
    public Vector3 firstPersonOffset = new Vector3(0f, 0.12f, 0.18f);

    [Header("Обертання мишкою")]
    public float mouseSensitivity = 0.15f;
    public float minPitch = -75f;
    public float maxPitch = 75f;
    public float smoothTime = 0.04f;

    [Header("Дії нового Input System (Player)")]
    public InputActionReference lookAction;       // Vector2 (Mouse Delta)
    public InputActionReference zoomAction;       // Vector2 або Float (Scroll)
    public InputActionReference toggleViewAction; // Button (V)

    [Header("Приховування лише голови у 1-й особі")]
    public GameObject headMeshToHide;

    private float yaw;
    private float pitch = 15f;
    private float activeDistance;
    private Vector3 currentEuler;
    private Vector3 eulerVelocity;

    public bool IsFirstPerson => currentView == ViewMode.FirstPerson;

    void Start()
    {
        Vector3 angles = transform.eulerAngles;
        yaw = angles.y;
        pitch = angles.x;
        currentEuler = new Vector3(pitch, yaw, 0f);
        activeDistance = (currentView == ViewMode.FirstPerson) ? 0f : thirdPersonDistance;

        ApplyVisualState();

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void OnEnable()
    {
        SetActionsEnabled(true);
        if (toggleViewAction != null) toggleViewAction.action.performed += OnToggleView;
    }

    void OnDisable()
    {
        if (toggleViewAction != null) toggleViewAction.action.performed -= OnToggleView;
        SetActionsEnabled(false);
    }

    private void SetActionsEnabled(bool enabled)
    {
        InputActionReference[] refs = { lookAction, zoomAction, toggleViewAction };
        foreach (var r in refs)
        {
            if (r == null || r.action == null) continue;
            if (enabled) r.action.Enable();
            else r.action.Disable();
        }
    }

    private void OnToggleView(InputAction.CallbackContext ctx)
    {
        currentView = (currentView == ViewMode.ThirdPerson)
            ? ViewMode.FirstPerson
            : ViewMode.ThirdPerson;
        ApplyVisualState();
    }

    void LateUpdate()
    {
        if (target == null) return;

        Vector2 lookDelta = lookAction != null ? lookAction.action.ReadValue<Vector2>() : Vector2.zero;
        yaw += lookDelta.x * mouseSensitivity;
        pitch -= lookDelta.y * mouseSensitivity;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

        float targetDistance = 0f;
        Vector3 pivot;

        if (currentView == ViewMode.ThirdPerson)
        {
            float scrollY = 0f;
            if (zoomAction != null)
            {
                if (zoomAction.action.expectedControlType == "Vector2")
                    scrollY = zoomAction.action.ReadValue<Vector2>().y;
                else
                    scrollY = zoomAction.action.ReadValue<float>();
            }

            if (Mathf.Abs(scrollY) > 0.01f)
            {
                thirdPersonDistance = Mathf.Clamp(thirdPersonDistance - Mathf.Sign(scrollY) * 0.5f, minDistance, maxDistance);
            }

            targetDistance = thirdPersonDistance;
            pivot = target.position + thirdPersonOffset;
        }
        else
        {
            Transform basePoint = (headPoint != null) ? headPoint : target;
            Vector3 extraOffset = (headPoint != null)
                ? firstPersonOffset
                : new Vector3(firstPersonOffset.x, 1.65f + firstPersonOffset.y,

firstPersonOffset.z);

            pivot = basePoint.position + (basePoint.rotation * extraOffset);
        }

        activeDistance = Mathf.Lerp(activeDistance, targetDistance, 14f * Time.deltaTime);

        Vector3 targetEuler = new Vector3(pitch, yaw, 0f);
        currentEuler = Vector3.SmoothDamp(currentEuler, targetEuler, ref eulerVelocity, smoothTime);

        Quaternion rotation = Quaternion.Euler(currentEuler.x, currentEuler.y, 0f);

        transform.position = pivot - (rotation * Vector3.forward * activeDistance);
        transform.rotation = rotation;
    }

    private void ApplyVisualState()
    {
        if (headMeshToHide != null)
        {
            headMeshToHide.SetActive(currentView == ViewMode.ThirdPerson);
        }
    }
}