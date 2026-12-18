using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// บ้านพัก: ใส่ไว้ที่วัตถุบ้าน (Add Component → SleepHouse)
/// เดินไปใกล้บ้านแล้วกด E ตอนกลางคืน เพื่อนอนข้ามไปเช้าวันถัดไป (06:00)
/// จุดกด E อยู่กลางตัวบ้านอัตโนมัติ ไม่ว่าจุดหมุน (pivot) ของโมเดลจะอยู่ตรงไหน
public class SleepHouse : MonoBehaviour
{
    [Tooltip("นอนได้ตั้งแต่กี่โมง (กลางคืนถึง 06:00)")]
    [SerializeField, Range(12f, 23f)] private float sleepFromHour = 18f;
    [Tooltip("ระยะกด E เพิ่มจากขอบบ้าน (เมตร)")]
    [SerializeField, Min(0.5f)] private float extraRange = 2.5f;
    [SerializeField, Min(0.1f)] private float fadeSeconds = 1f;

    public static bool IsSleeping { get; private set; }

    /// ชั่วโมงในเกม 6-30 (เลยเที่ยงคืนนับต่อเป็น 24+)
    public bool CanSleep => GameState.Instance.Hour >= sleepFromHour;
    public string SleepTimeText => $"{Mathf.FloorToInt(sleepFromHour):00}:00";

    private void Start()
    {
        // หาขนาดบ้านจากโมเดล แล้ววางจุดกด E ไว้กลางบ้านที่ระดับพื้น
        var renderers = GetComponentsInChildren<Renderer>();
        Bounds bounds = new Bounds(transform.position, Vector3.zero);
        bool first = true;
        foreach (Renderer r in renderers)
        {
            if (r is ParticleSystemRenderer) continue;
            if (first) { bounds = r.bounds; first = false; }
            else bounds.Encapsulate(r.bounds);
        }

        var spotGo = new GameObject("Sleep Spot");
        spotGo.transform.SetParent(transform, false);
        spotGo.transform.position = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        var spot = spotGo.AddComponent<SleepSpot>();
        spot.Setup(this, Mathf.Max(bounds.extents.x, bounds.extents.z) + extraRange);
    }

    public void TrySleep()
    {
        if (IsSleeping) return;
        if (!CanSleep)
        {
            if (GameHUD.Instance != null)
                GameHUD.Instance.ShowToast($"ยังไม่ง่วงเลย... นอนได้ตั้งแต่ {SleepTimeText} เป็นต้นไป", new Color(1f, 0.85f, 0.6f));
            return;
        }
        StartCoroutine(SleepRoutine());
    }

    private IEnumerator SleepRoutine()
    {
        IsSleeping = true;
        PlayerInputGate.Block();

        Canvas canvas = UIFactory.CreateCanvas(null, "Sleep Fade", 900);
        Image black = UIFactory.Panel("Black", canvas.transform, Vector2.zero, Vector2.zero, new Color(0.02f, 0.02f, 0.05f, 0f));
        UIFactory.Stretch(black.rectTransform);
        Text label = UIFactory.Label("Zzz", canvas.transform, "Zzz...", 64, TextAnchor.MiddleCenter,
            new Vector2(900f, 200f), Vector2.zero, new Color(1f, 1f, 1f, 0f), FontStyle.Bold);

        yield return Fade(black, label, 0f, 1f);
        GameState.Instance.NextDay();                         // วันใหม่ 06:00 (เซฟเกม + แจ้ง HUD)
        yield return new WaitForSecondsRealtime(1.2f);
        yield return Fade(black, label, 1f, 0f);

        Destroy(canvas.gameObject);
        PlayerInputGate.Unblock();
        IsSleeping = false;
    }

    private IEnumerator Fade(Image black, Text label, float from, float to)
    {
        for (float t = 0f; t < fadeSeconds; t += Time.unscaledDeltaTime)
        {
            SetAlpha(black, label, Mathf.Lerp(from, to, t / fadeSeconds));
            yield return null;
        }
        SetAlpha(black, label, to);
    }

    private static void SetAlpha(Image black, Text label, float a)
    {
        Color c = black.color; c.a = a; black.color = c;
        Color l = label.color; l.a = a; label.color = l;
    }

    private void OnDisable()
    {
        // ถ้าบ้านถูกปิด/เปลี่ยนฉากระหว่างนอน คืนการควบคุมให้ผู้เล่น
        if (IsSleeping)
        {
            IsSleeping = false;
            PlayerInputGate.Unblock();
        }
    }
}

/// จุดกด E ของบ้านพัก (SleepHouse สร้างให้เอง ไม่ต้องใส่เอง)
public class SleepSpot : Interactable
{
    private SleepHouse house;
    private float range = 4f;

    public override float Range => range;

    public override string Prompt => house == null ? "บ้านพัก"
        : house.CanSleep ? $"นอนพักผ่อน (ข้ามไปเช้าวันที่ {GameState.Instance.Day + 1})"
        : $"บ้านพัก (นอนได้ตั้งแต่ {house.SleepTimeText})";

    public void Setup(SleepHouse owner, float interactRange)
    {
        house = owner;
        range = interactRange;
    }

    public override void Interact(PlayerInteractor player)
    {
        if (house != null) house.TrySleep();
    }
}
