using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// ปล่อยชาวบ้าน 6 คน (ชาย 3 หญิง 3) ให้เดินเล่นในหมู่บ้าน — ทำงานเองอัตโนมัติ ไม่ต้องตั้งค่าในฉาก
/// - โมเดลมาจาก Assets/Resources/Villagers (ทำใน Blender: Blender/make_villagers.py)
/// - จุดเดินเล่น = ข้างเสาไฟถนน/ริมทะเลสาบ (วัตถุชื่อ Lamp_Street / Lamp_Lakeside) ในฉาก
/// - ถ้าอยากวางเองในฉาก: สร้าง GameObject เปล่าแล้ว Add Component → VillagerManager (จะไม่สร้างซ้ำ)
public class VillagerManager : MonoBehaviour
{
    private const string ResourceFolder = "Villagers";
    private static readonly string[] WaypointPrefixes = { "Lamp_Street", "Lamp_Lakeside", "Bench" };

    [Tooltip("ระยะสูงสุดที่เดินไปจุดถัดไป (เมตร)")]
    [SerializeField, Min(5f)] private float maxWalkDistance = 28f;
    [Tooltip("ระยะห่างจากเสาไฟที่ใช้เป็นจุดยืน (เมตร)")]
    [SerializeField, Min(0.5f)] private float spotOffset = 1.6f;

    private class Profile
    {
        public string file, name; public float speed; public string[] lines;
        public Profile(string f, string n, float s, params string[] l) { file = f; name = n; speed = s; lines = l; }
    }

    private static readonly Profile[] Profiles =
    {
        new Profile("Villager_Tawan", "ตะวัน", 1.4f,
            "วันนี้จะไปตกปลาที่ท่าเรือ ไปด้วยกันไหม?", "เป้ใบนี้หนักชะมัด มีแต่ขนมทั้งนั้น!", "ได้ยินว่าทะเลสาบฝั่งโน้นมีปลาตัวใหญ่นะ"),
        new Profile("Villager_LungMek", "ลุงเมฆ", 0.85f,
            "สมัยลุงหนุ่ม ๆ ตกปลาได้ทั้งวันเลยนะ", "เดินช้า ๆ ไม่ต้องรีบ ชีวิตไม่ได้หนีไปไหน", "ตอนเย็นปลากินเบ็ดดี ลองดูสิหลาน"),
        new Profile("Villager_Krit", "กฤษ", 1.3f,
            "ไม้ในป่านี้ดีที่สุดในหุบเขาเลย", "ฮ่า ๆ! วันนี้อากาศดีจริง", "เหนื่อยก็กลับไปนอนพักที่บ้านนะ ตื่นมาจะได้สดชื่น"),
        new Profile("Villager_Mali", "มะลิ", 1.45f,
            "สวัสดีค่ะ! พี่ตกปลาเก่งไหม?", "หนูอยากได้ปลาสีทองสักตัวจัง", "เดี๋ยวหนูจะไปเล่นที่ท่าเรือ"),
        new Profile("Villager_Pim", "พิม", 1.2f,
            "ดอกไม้สด ๆ จากสวนเลยจ้ะ", "ตลาดวันนี้คึกคักดีนะ", "อย่าลืมดูป้ายราคาปลาก่อนขายล่ะ"),
        new Profile("Villager_YaiNoi", "ยายน้อย", 0.8f,
            "หลานกินข้าวหรือยังจ๊ะ?", "แดดแรงนะ ระวังไม่สบายล่ะ", "ยายเดินเล่นทุกวัน แข็งแรงดีจ้ะ"),
    };

    private static readonly string[] Hellos = { "สวัสดี!", "หวัดดีจ้า!", "อากาศดีนะวันนี้", "ได้ปลาเยอะไหม?", "ไปไหนมาจ๊ะ?" };

    private readonly List<Vector3> spots = new List<Vector3>();
    private readonly List<Villager> villagers = new List<Villager>();
    private readonly RaycastHit[] hits = new RaycastHit[16];
    private readonly Collider[] overlaps = new Collider[16];

    // ---------------------------------------------------------------- auto start

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        TrySpawnManager();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => TrySpawnManager();

    private static void TrySpawnManager()
    {
        if (FindAnyObjectByType<VillagerManager>() != null) return;
        if (CountWaypoints() < 4) return;              // ฉากที่ไม่มีถนน/หมู่บ้าน (เช่นหน้าเมนู)
        new GameObject("Villagers").AddComponent<VillagerManager>();
    }

    private static int CountWaypoints()
    {
        int n = 0;
        foreach (Transform t in FindObjectsByType<Transform>(FindObjectsInactive.Exclude))
            if (IsWaypoint(t)) n++;
        return n;
    }

    private static bool IsWaypoint(Transform t)
    {
        foreach (string p in WaypointPrefixes)
            if (t.name.StartsWith(p)) return t.parent == null || !t.parent.name.StartsWith(p);
        return false;
    }

    // ---------------------------------------------------------------- setup

    private void Start()
    {
        CollectSpots();
        if (spots.Count == 0)
        {
            Debug.LogWarning("[Villagers] ไม่พบจุดเดินเล่น (เสาไฟ Lamp_Street / Lamp_Lakeside) ในฉาก");
            return;
        }

        var used = new List<Vector3>();
        foreach (Profile p in Profiles)
        {
            GameObject prefab = Resources.Load<GameObject>($"{ResourceFolder}/{p.file}");
            if (prefab == null)
            {
                Debug.LogWarning($"[Villagers] ไม่พบโมเดล Resources/{ResourceFolder}/{p.file}");
                continue;
            }
            AnimationClip idle = null, walk = null, wave = null;
            foreach (AnimationClip clip in Resources.LoadAll<AnimationClip>($"{ResourceFolder}/{p.file}"))
            {
                if (clip.name.StartsWith("__preview__")) continue;
                if (clip.name.Contains("Idle")) idle = clip;
                else if (clip.name.Contains("Walk")) walk = clip;
                else if (clip.name.Contains("Wave")) wave = clip;
            }

            // จุดเกิดห่างจากคนอื่น
            Vector3 start = spots[Random.Range(0, spots.Count)];
            for (int tries = 0; tries < 20; tries++)
            {
                Vector3 s = spots[Random.Range(0, spots.Count)];
                bool far = true;
                foreach (Vector3 u in used) if ((u - s).sqrMagnitude < 64f) far = false;
                start = s;
                if (far) break;
            }
            used.Add(start);

            var go = new GameObject($"Villager {p.name}");
            go.transform.SetParent(transform, false);
            go.transform.SetPositionAndRotation(start, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            var v = go.AddComponent<Villager>();
            v.Setup(this, prefab, idle, walk, wave, p.name, p.lines, p.speed);
            villagers.Add(v);
        }
    }

    /// หาจุดยืนข้างเสาไฟทุกต้น (บนพื้น ไม่ใช่น้ำ ไม่ชนอะไร)
    private void CollectSpots()
    {
        spots.Clear();
        foreach (Transform t in FindObjectsByType<Transform>(FindObjectsInactive.Exclude))
        {
            if (!IsWaypoint(t)) continue;
            float angle = Random.Range(0f, 360f);
            for (int i = 0; i < 8; i++, angle += 45f)
            {
                Vector3 p = t.position + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * spotOffset;
                if (TryGetGround(p, null, out Vector3 ground) && IsFree(ground, null))
                {
                    spots.Add(ground);
                    break;
                }
            }
        }
    }

    // ---------------------------------------------------------------- queries ที่ Villager ใช้

    public string RandomHello() => Hellos[Random.Range(0, Hellos.Length)];

    public bool TryRandomSpot(Villager self, out Vector3 spot)
    {
        spot = default;
        if (spots.Count == 0) return false;
        spot = spots[Random.Range(0, spots.Count)];
        return true;
    }

    /// เลือกจุดหมายถัดไปที่อยู่ไม่ไกลและเดินเป็นเส้นตรงไปได้
    public bool TryPickDestination(Vector3 from, Villager self, out Vector3 destination)
    {
        destination = from;
        for (int tries = 0; tries < 12; tries++)
        {
            Vector3 s = spots[Random.Range(0, spots.Count)];
            Vector3 d = s - from; d.y = 0f;
            float dist = d.magnitude;
            if (dist < 3f || dist > maxWalkDistance) continue;
            if (!PathClear(from, s, self)) continue;
            // เลื่อนจุดหมายสุ่มนิดหน่อย จะได้ไม่ยืนตรงเดิมทุกครั้ง
            destination = s + new Vector3(Random.Range(-0.6f, 0.6f), 0f, Random.Range(-0.6f, 0.6f));
            return true;
        }
        return false;
    }

    /// เส้นทางตรงไม่มีอาคาร/สิ่งของขวาง และไม่ผ่านน้ำ
    private bool PathClear(Vector3 a, Vector3 b, Villager self)
    {
        foreach (float h in new[] { 0.7f, 1.4f })
        {
            Vector3 p0 = a + Vector3.up * h, p1 = b + Vector3.up * h;
            Vector3 dir = p1 - p0;
            int n = Physics.SphereCastNonAlloc(p0, 0.25f, dir.normalized, hits, dir.magnitude, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (!Ignore(hits[i].collider, self, true)) return false;
        }
        // เช็กพื้นตลอดเส้นทางว่าไม่ใช่น้ำ
        int steps = Mathf.CeilToInt(Vector3.Distance(a, b) / 2f);
        for (int i = 1; i < steps; i++)
            if (!TryGetGround(Vector3.Lerp(a, b, i / (float)steps), self, out _)) return false;
        return true;
    }

    public bool IsBlocked(Vector3 pos, Vector3 forward, float distance, Villager self)
    {
        Vector3 p0 = pos + Vector3.up * 0.9f;
        int n = Physics.SphereCastNonAlloc(p0, 0.3f, forward, hits, distance, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            Collider c = hits[i].collider;
            if (c.GetComponentInParent<Villager>() == self) continue;
            if (c is TerrainCollider) continue;
            if (hits[i].distance <= 0f) continue;      // เริ่มต้นซ้อนกันอยู่แล้ว ปล่อยเดินออกไป
            return true;                               // รวมถึงผู้เล่นและชาวบ้านคนอื่น
        }
        return false;
    }

    /// หาพื้นใต้จุดนี้ (ไม่นับน้ำ) คืนค่า false ถ้าเป็นน้ำหรือไม่มีพื้น
    public bool TryGetGround(Vector3 p, Villager self, out Vector3 ground)
    {
        ground = p;
        int n = Physics.RaycastNonAlloc(p + Vector3.up * 3f, Vector3.down, hits, 8f, ~0, QueryTriggerInteraction.Collide);
        float best = float.MaxValue;
        Collider bestCol = null;
        for (int i = 0; i < n; i++)
        {
            Collider c = hits[i].collider;
            bool water = c.CompareTag("Water");
            if (!water && (c.isTrigger || Ignore(c, self, false))) continue;
            if (hits[i].distance < best)
            {
                best = hits[i].distance;
                bestCol = c;
                ground = hits[i].point;
            }
        }
        if (bestCol == null || bestCol.CompareTag("Water")) return false;
        return true;
    }

    private bool IsFree(Vector3 ground, Villager self)
    {
        int n = Physics.OverlapCapsuleNonAlloc(ground + Vector3.up * 0.5f, ground + Vector3.up * 1.5f, 0.3f, overlaps, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
            if (!Ignore(overlaps[i], self, true)) return false;
        return true;
    }

    /// สิ่งที่ไม่นับเป็นสิ่งกีดขวาง: พื้น Terrain, ตัวเอง, ชาวบ้าน, ผู้เล่น
    private static bool Ignore(Collider c, Villager self, bool ignoreTerrain)
    {
        if (ignoreTerrain && c is TerrainCollider) return true;
        if (c is CharacterController) return true;
        if (c.GetComponentInParent<Villager>() != null) return true;
        return false;
    }
}
