using UnityEngine;
using UnityEngine.InputSystem;

/// กล้องมุมมองบุคคลที่สามแบบอิสระ:
/// - เลื่อนเมาส์ (ตอนเมาส์ถูกล็อก) หรือคลิกขวาลาก = หมุนรอบตัวละครได้รอบทิศ ก้มมองจากด้านบนจนเกือบตั้งฉาก หรือมุดต่ำเงยมองท้องฟ้า
/// - ลูกกลิ้งเมาส์ = ซูมเข้าใกล้จนเกือบมุมมองไหล่ หรือถอยออกไปไกลเพื่อดูวิว (ซูมแบบนุ่ม)
/// - กล้องหลบสิ่งกีดขวาง (ต้นไม้ บ้าน พื้น) อัตโนมัติ และไม่มุดลงใต้พื้น

public class ThirdPersonCamera : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float targetHeight = 1.55f;

    [Header("Free orbit")]
    [SerializeField, Min(0f)] private float lookSensitivity = 0.16f;
    [SerializeField] private float lowestPitch = -70f;
    [SerializeField] private float highestPitch = 85f;

    [Header("Zoom")]
    [SerializeField, Min(0.3f)] private float startDistance = 5f;
    [SerializeField, Min(0.3f)] private float closestDistance = 0.9f;
    [SerializeField, Min(1f)] private float farthestDistance = 22f;
    [Tooltip("ซูมต่อการหมุนลูกกลิ้งหนึ่งคลิก (สัดส่วนของระยะปัจจุบัน)")]
    [SerializeField, Range(0.02f, 0.5f)] private float zoomStep = 0.14f;
    [SerializeField, Min(0f)] private float zoomSharpness = 10f;

    [Header("Follow")]
    [SerializeField, Min(0f)] private float followSharpness = 14f;
    [SerializeField, Min(0f)] private float collisionRadius = 0.22f;
    [SerializeField, Min(0f)] private float groundClearance = 0.35f;

    private float yaw;
    private float pitch = 15f;
    private float distance;
    private float targetDistance;
    private float collisionDistance;
    private Vector3 smoothedPivot;

    public Transform Target
    {
        get => target;
        set => target = value;
    }

    private void Start()
    {
        Vector3 e = transform.eulerAngles;
        yaw = e.y;
        pitch = Mathf.Clamp(e.x > 180f ? e.x - 360f : e.x, lowestPitch, highestPitch);
        distance = targetDistance = collisionDistance = startDistance;
        if (target != null) smoothedPivot = target.position + Vector3.up * targetHeight;
    }

    /// วางกล้องไว้ข้างหลังตัวละครทันที (ใช้ตอนเกิด/วาร์ป)
    public void SnapBehindTarget()
    {
        if (target == null) return;
        yaw = target.eulerAngles.y;
        if (distance <= 0f) distance = targetDistance = collisionDistance = startDistance;
        smoothedPivot = target.position + Vector3.up * targetHeight;
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        transform.SetPositionAndRotation(smoothedPivot + rotation * Vector3.back * distance, rotation);
    }

    private void LateUpdate()
    {
        if (target == null) return;
        if (distance <= 0f) distance = targetDistance = collisionDistance = startDistance;
        float dt = Time.unscaledDeltaTime;

        Mouse mouse = Mouse.current;
        if (mouse != null && !PlayerInputGate.IsBlocked)
        {
            if (Cursor.lockState == CursorLockMode.Locked || mouse.rightButton.isPressed)
            {
                Vector2 delta = mouse.delta.ReadValue() * lookSensitivity;
                yaw = Mathf.Repeat(yaw + delta.x, 360f);
                pitch = Mathf.Clamp(pitch - delta.y, lowestPitch, highestPitch);
            }

            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f)
            {
                float clicks = Mathf.Clamp(scroll / 120f, -3f, 3f);
                if (Mathf.Abs(scroll) < 2f) clicks = Mathf.Sign(scroll);   // บางระบบให้ค่า ±1 ต่อคลิก
                targetDistance = Mathf.Clamp(targetDistance * Mathf.Pow(1f - zoomStep, clicks), closestDistance, farthestDistance);
            }
        }
        distance = Mathf.Lerp(distance, targetDistance, 1f - Mathf.Exp(-zoomSharpness * dt));

        // ซูมเข้าใกล้มากๆ ให้จุดหมุนขยับไปที่ระดับไหล่ (มุมมองข้ามไหล่)
        float close = Mathf.InverseLerp(2.2f, closestDistance, distance);
        Vector3 shoulder = Quaternion.Euler(0f, yaw, 0f) * Vector3.right * Mathf.Lerp(0f, 0.6f, close);
        Vector3 pivot = target.position + Vector3.up * Mathf.Lerp(targetHeight, targetHeight + 0.2f, close) + shoulder;
        smoothedPivot = Vector3.Lerp(smoothedPivot, pivot, 1f - Mathf.Exp(-followSharpness * Time.deltaTime));

        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 back = rotation * Vector3.back;

        // หลบสิ่งกีดขวาง: ดึงกล้องเข้าทันที แต่ถอยออกช้าๆ (ไม่กระตุก)
        float allowed = distance;
        foreach (RaycastHit hit in Physics.SphereCastAll(smoothedPivot, collisionRadius, back, distance, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform.IsChildOf(target)) continue;
            allowed = Mathf.Min(allowed, Mathf.Max(0.3f, hit.distance - 0.05f));
        }
        collisionDistance = allowed < collisionDistance ? allowed : Mathf.Lerp(collisionDistance, allowed, 1f - Mathf.Exp(-6f * dt));

        Vector3 position = smoothedPivot + back * collisionDistance;

        // ไม่ให้กล้องมุดลงใต้พื้นดิน/ผิวน้ำ ตอนก้มมองจากต่ำ
        Terrain terrain = Terrain.activeTerrain;
        if (terrain != null)
        {
            float ground = terrain.SampleHeight(position) + terrain.transform.position.y + groundClearance;
            if (position.y < ground) position.y = ground;
        }

        transform.SetPositionAndRotation(position, Quaternion.LookRotation(smoothedPivot + Vector3.up * 0.05f - position, Vector3.up));
    }
}
