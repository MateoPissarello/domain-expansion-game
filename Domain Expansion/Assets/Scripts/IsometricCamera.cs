using UnityEngine;
using UnityEngine.InputSystem;

public class IsometricCamera : MonoBehaviour
{
    [Header("Objetivo")]
    public Transform target;
    public Vector3 targetOffset = Vector3.zero;

    [Header("Ángulo Isométrico")]
    public float pitch = 45f;
    public float yaw = 45f;
    public float distance = 15f;

    [Header("Zoom")]
    public float zoomSpeed = 0.05f;
    public float minDistance = 6f;
    public float maxDistance = 40f;

    [Header("Rotación con Click Derecho")]
    public float rotationSpeed = 0.3f;
    public float minPitch = 10f;
    public float maxPitch = 80f;

    [Header("Reset")]
    public float resetPitch = 45f;   // posición inicial que quieres recuperar
    public float resetYaw = 45f;
    public float resetDistance = 15f;
    public float resetSpeed = 8f;    // qué tan rápido vuelve (lerp)

    // ── Privadas ──────────────────────────────────
    private Vector2 lastMousePos;
    private bool isDragging = false;
    private bool isResetting = false;   // ← activa la animación de vuelta

    void LateUpdate()
    {
        HandleZoom();
        HandleRotation();
        HandleResetInput();     // ← nuevo
        HandleResetAnimation(); // ← nuevo
        ApplyPosition();
    }

    void HandleZoom()
    {
        if (Mouse.current == null || isResetting) return;

        float scroll = Mouse.current.scroll.ReadValue().y;
        if (Mathf.Abs(scroll) > 0.1f)
        {
            distance -= scroll * zoomSpeed;
            distance = Mathf.Clamp(distance, minDistance, maxDistance);
        }
    }

    void HandleRotation()
    {
        if (Mouse.current == null || isResetting) return;

        if (Mouse.current.rightButton.wasPressedThisFrame)
        {
            isDragging = true;
            lastMousePos = Mouse.current.position.ReadValue();
        }

        if (Mouse.current.rightButton.wasReleasedThisFrame)
            isDragging = false;

        if (isDragging && Mouse.current.rightButton.isPressed)
        {
            Vector2 currentMousePos = Mouse.current.position.ReadValue();
            Vector2 delta = currentMousePos - lastMousePos;
            lastMousePos = currentMousePos;

            yaw += delta.x * rotationSpeed;
            pitch -= delta.y * rotationSpeed;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        }
    }

    // ── RESET ─────────────────────────────────────

    // Tecla F o R para resetear desde el teclado (opcional)
    void HandleResetInput()
    {
        if (Keyboard.current == null) return;

        if (Keyboard.current.fKey.wasPressedThisFrame ||
            Keyboard.current.rKey.wasPressedThisFrame)
        {
            ResetCamera();
        }
    }

    // Llamado por el botón de UI también
    public void ResetCamera()
    {
        isResetting = true;
        isDragging = false;
    }

    void HandleResetAnimation()
    {
        if (!isResetting) return;

        // Interpolar suavemente hacia los valores iniciales
        pitch = Mathf.Lerp(pitch, resetPitch, Time.deltaTime * resetSpeed);
        yaw = Mathf.Lerp(yaw, resetYaw, Time.deltaTime * resetSpeed);
        distance = Mathf.Lerp(distance, resetDistance, Time.deltaTime * resetSpeed);

        // Cuando está suficientemente cerca, parar
        bool pitchOk = Mathf.Abs(pitch - resetPitch) < 0.05f;
        bool yawOk = Mathf.Abs(yaw - resetYaw) < 0.05f;
        bool distanceOk = Mathf.Abs(distance - resetDistance) < 0.05f;

        if (pitchOk && yawOk && distanceOk)
        {
            pitch = resetPitch;
            yaw = resetYaw;
            distance = resetDistance;
            isResetting = false;
        }
    }

    void ApplyPosition()
    {
        float pitchRad = pitch * Mathf.Deg2Rad;
        float yawRad = yaw * Mathf.Deg2Rad;

        Vector3 offset = new Vector3(
            Mathf.Sin(yawRad) * Mathf.Cos(pitchRad),
            Mathf.Sin(pitchRad),
            Mathf.Cos(yawRad) * Mathf.Cos(pitchRad)
        ) * distance;

        Vector3 center = (target != null) ? target.position + targetOffset : targetOffset;

        transform.position = center + offset;
        transform.LookAt(center);
    }
}