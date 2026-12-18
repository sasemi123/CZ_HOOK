using UnityEngine;
using UnityEngine.InputSystem;

/// เรือที่ผู้เล่นขึ้นไปขับได้: กด E ใกล้เรือเพื่อขึ้น, W/S เดินหน้า/ถอย, A/D เลี้ยว, กด E อีกครั้งเพื่อลงที่ฝั่งหรือท่าเรือใกล้ๆ
/// ตกปลาบนเรือได้ (ระหว่างมีทุ่นอยู่ในน้ำ เรือจะหยุดนิ่ง) เรือแล่นได้เฉพาะในน้ำที่ลึกพอและไม่ชนท่าเรือ

public class RideableBoat : Interactable
{
    [SerializeField] private Vector3 seatOffset = new Vector3(0f, 0.35f, -0.4f);
    [SerializeField, Min(0f)] private float maxSpeed = 6f;
    [SerializeField, Min(0f)] private float reverseSpeed = 2.5f;
    [SerializeField, Min(0f)] private float acceleration = 3f;
    [SerializeField, Min(0f)] private float turnSpeed = 55f;
    [SerializeField, Min(0f)] private float hullRadius = 1.4f;
    [SerializeField, Min(0f)] private float floatOffset = -0.25f;

    private Transform seat;
    private WorldLabel label;
    private PlayerMovement rider;
    private CharacterController riderController;
    private Transform riderParent;
    private float speed;
    private float waterLevel = float.NaN;
    private Collider waterCollider;
    private float seed;

    public bool IsRidden => rider != null;
    public static RideableBoat Ridden { get; private set; }

    public override string Prompt => IsRidden ? "ลงจากเรือ" : "ขึ้นเรือ";

    private void Awake()
    {
        seed = Random.value * 10f;
        seat = new GameObject("Seat").transform;
        seat.SetParent(transform, false);
        seat.localPosition = seatOffset;
        label = GetComponentInChildren<WorldLabel>(true);
    }

    private void Start() => FindWater();

    private void FindWater()
    {
        GameObject water = null;
        try { water = GameObject.FindGameObjectWithTag("Water"); } catch (UnityException) { }
        waterCollider = water != null ? water.GetComponent<Collider>() : null;
        waterLevel = waterCollider != null ? waterCollider.bounds.max.y : transform.position.y;
    }

    public override void Interact(PlayerInteractor player)
    {
        if (IsRidden) TryDisembark();
        else Board(player.GetComponent<PlayerMovement>());
    }

    // ------------------------------------------------------------------ Board / leave

    private void Board(PlayerMovement player)
    {
        if (player == null || Ridden != null) return;
        rider = player;
        Ridden = this;
        riderController = player.GetComponent<CharacterController>();
        riderParent = player.transform.parent;
        if (riderController != null) riderController.enabled = false;
        player.enabled = false;
        player.transform.SetParent(seat, false);
        player.transform.localPosition = Vector3.zero;
        player.transform.localRotation = Quaternion.identity;
        SetSitting(player, true);
        speed = 0f;
        Toast("ขึ้นเรือแล้ว  •  W/S เดินหน้า/ถอย  •  A/D เลี้ยว  •  E ลงเรือ (ใกล้ฝั่งหรือท่าเรือ)");
    }

    private void TryDisembark()
    {
        if (!FindLandingSpot(out Vector3 spot))
        {
            Toast("ต้องเข้าใกล้ฝั่งหรือท่าเรือก่อนถึงจะลงจากเรือได้");
            return;
        }
        Transform p = rider.transform;
        p.SetParent(riderParent, true);
        p.SetPositionAndRotation(spot, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
        SetSitting(rider, false);
        if (riderController != null) riderController.enabled = true;
        rider.enabled = true;
        rider = null;
        Ridden = null;
        speed = 0f;
    }

    /// หาจุดบนบก/ท่าเรือรอบเรือที่ยืนได้ (ไม่จมน้ำ)
    private bool FindLandingSpot(out Vector3 spot)
    {
        spot = Vector3.zero;
        float best = float.MaxValue;
        for (float radius = 2f; radius <= 7.5f; radius += 0.75f)
        {
            for (int i = 0; i < 16; i++)
            {
                float a = i / 16f * Mathf.PI * 2f;
                Vector3 probe = transform.position + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius + Vector3.up * 6f;
                foreach (RaycastHit hit in Physics.RaycastAll(probe, Vector3.down, 12f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (hit.transform.IsChildOf(transform) || (rider != null && hit.transform.IsChildOf(rider.transform))) continue;
                    if (hit.point.y < waterLevel - 0.15f || Vector3.Angle(hit.normal, Vector3.up) > 40f) continue;
                    float d = radius + Mathf.Abs(hit.point.y - waterLevel) * 0.2f;
                    if (d < best)
                    {
                        best = d;
                        spot = hit.point + Vector3.up * 0.08f;
                    }
                }
            }
            if (best < float.MaxValue) return true;
        }
        return false;
    }

    // ------------------------------------------------------------------ Driving

    private void Update()
    {
        if (float.IsNaN(waterLevel)) FindWater();
        if (label != null && label.gameObject.activeSelf == IsRidden) label.gameObject.SetActive(!IsRidden);   // ซ่อนป้ายตอนขี่อยู่
        float dt = Time.deltaTime;
        float input = 0f, steer = 0f;

        if (IsRidden && !PlayerInputGate.IsBlocked && !IsFishing())
        {
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                input = (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1f : 0f);
                steer = (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1f : 0f);
            }
        }

        float targetSpeed = input > 0f ? maxSpeed * input : input < 0f ? reverseSpeed * input : 0f;
        speed = Mathf.MoveTowards(speed, targetSpeed, (input != 0f ? acceleration : acceleration * 0.6f) * dt);

        float yaw = transform.eulerAngles.y;
        if (Mathf.Abs(speed) > 0.05f || steer != 0f)
            yaw += steer * turnSpeed * Mathf.Lerp(0.35f, 1f, Mathf.Abs(speed) / Mathf.Max(0.01f, maxSpeed)) * Mathf.Sign(speed == 0f ? 1f : speed) * dt;

        Vector3 pos = transform.position;
        Vector3 forward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        Vector3 next = pos + forward * speed * dt;
        if (Mathf.Abs(speed) > 0.01f && !CanFloat(next + forward * Mathf.Sign(speed) * hullRadius))
        {
            next = pos;
            speed = -speed * 0.2f;   // ชนแล้วเด้งกลับเล็กน้อย
        }

        // ลอยน้ำ: ขึ้นลงเบาๆ และเอียงตามการเลี้ยว
        float t = Time.time + seed;
        next.y = waterLevel + floatOffset + Mathf.Sin(t * 1.6f) * 0.05f;
        float roll = Mathf.Sin(t * 1.1f) * 2f - steer * Mathf.Clamp01(Mathf.Abs(speed) / maxSpeed) * 6f;
        float pitch = Mathf.Sin(t * 1.3f + 1f) * 1.5f - speed / Mathf.Max(0.01f, maxSpeed) * 2.5f;
        transform.SetPositionAndRotation(next, Quaternion.Euler(pitch, yaw, roll));
    }

    private bool IsFishing()
    {
        if (rider == null) return false;
        var caster = rider.GetComponentInChildren<FishingRodCaster>();
        return caster != null && (caster.CurrentBobber != null || caster.IsCharging);
    }

    /// จุดนี้ลอยเรือได้ไหม: อยู่ในน้ำ ลึกพอ และไม่ชนท่าเรือ/สิ่งก่อสร้าง
    private bool CanFloat(Vector3 p)
    {
        if (waterCollider != null)
        {
            Bounds b = waterCollider.bounds;
            Vector3 local = waterCollider.transform.InverseTransformPoint(p);
            var box = waterCollider as BoxCollider;
            if (box != null && (Mathf.Abs(local.x - box.center.x) > box.size.x / 2f || Mathf.Abs(local.z - box.center.z) > box.size.z / 2f)) return false;
            if (box == null && !b.Contains(new Vector3(p.x, b.center.y, p.z))) return false;
        }
        Terrain terrain = Terrain.activeTerrain;
        if (terrain != null && terrain.SampleHeight(p) + terrain.transform.position.y > waterLevel - 0.6f) return false;

        foreach (Collider c in Physics.OverlapSphere(new Vector3(p.x, waterLevel + 0.4f, p.z), hullRadius * 0.6f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (c.transform.IsChildOf(transform) || c is TerrainCollider) continue;
            if (rider != null && c.transform.IsChildOf(rider.transform)) continue;
            return false;
        }
        return true;
    }

    private static void SetSitting(PlayerMovement player, bool sitting)
    {
        var anim = player != null ? player.GetComponentInChildren<PlayerAnimation>() : null;
        if (anim != null) anim.SetSitting(sitting);
    }

    private static void Toast(string message)
    {
        if (GameHUD.Instance != null) GameHUD.Instance.ShowToast(message, new Color(0.8f, 0.95f, 1f), 4f);
    }

#if UNITY_EDITOR
    public void EditorSetSeat(Vector3 offset, float radius)
    {
        seatOffset = offset;
        hullRadius = radius;
    }
#endif
}
