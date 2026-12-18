using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public enum FishingResult
{
    Caught,      // ดึงปลาจนความคืบหน้าถึง 100%
    LineSnapped, // ความตึงถึง 100% สายขาด
    Escaped      // ความคืบหน้าลดลงถึง 0% ปลาหนีไป
}

/// ระบบแรงตึงสายเบ็ดตอนปลากินเหยื่อ:
/// - กดคลิกซ้ายค้าง = ม้วนสายดึงทุ่นเข้าหาตัว ความตึงเพิ่มขึ้น
/// - ปล่อยคลิก = ความตึงลดลง แต่ปลาจะลากทุ่นออกไป
/// - ความตึงถึง 100% = สายขาด ปลาหลุด
/// - ความตึงถึงขีด (80%) = ปลาดิ้นแน่นอน, ต่ำกว่าขีด = สุ่มดิ้น 30% ทุกช่วง (มีสัญญาณเตือนก่อน)
/// - ถ้ากดดึงค้างระหว่างปลาดิ้นนานเกินไป สายขาดทันที
/// - ปลาระดับสูงยิ่งดิ้นบ่อย ดิ้นนาน เตือนสั้น และให้เวลากดค้างได้น้อยลง
/// - กดดึง = ความคืบหน้าเพิ่ม, ปล่อย = ปลาดึงกลับ ความคืบหน้าลด
/// - ความคืบหน้าถึง 100% = จับปลาสำเร็จ, ลดถึง 0% = ปลาหนี
/// วางไว้บน GameObject เดียวกับ FishingRodCaster

[RequireComponent(typeof(FishingRodCaster))]
public class FishingLineTension : MonoBehaviour
{
    [Tooltip("ตัวผู้เล่น ใช้วัดระยะทุ่น ถ้าว่างจะใช้ root ของคันเบ็ด")]
    [SerializeField] private Transform player;

    [Header("ความคืบหน้าการดึงปลา (100% = จับได้, 0% = ปลาหนี)")]
    [Tooltip("ความคืบหน้าตอนปลาเพิ่งกินเบ็ด (%)")]
    [SerializeField, Range(1f, 99f)] private float startProgress = 20f;
    [Tooltip("ความคืบหน้าที่เพิ่มขึ้นตอนกดดึง (% ต่อวินาที, คูณความเร็วกรอของคันเบ็ด)")]
    [SerializeField, Min(0f)] private float progressGain = 10f;
    [Tooltip("ความคืบหน้าที่ลดลงตอนปล่อย (% ต่อวินาที, คูณแรงปลา; ตอนปลาดิ้นลดเร็วขึ้น 3 เท่า)")]
    [SerializeField, Min(0f)] private float progressLoss = 2.5f;
    [Tooltip("ระยะทุ่นจากผู้เล่นตอนความคืบหน้าถึง 100% (ใช้ขยับทุ่นให้เห็นภาพเท่านั้น)")]
    [SerializeField, Min(0.1f)] private float catchDistance = 2f;

    [Header("Tension (% ต่อวินาที)")]
    [Tooltip("ความตึงที่เพิ่มขึ้นตอนกดค้าง")]
    [SerializeField, Min(0f)] private float tensionGain = 18f;
    [Tooltip("ความตึงเพิ่มเติมตอนกดดึงระหว่างปลาดิ้นแรง")]
    [SerializeField, Min(0f)] private float thrashGain = 45f;
    [Tooltip("ความตึงที่ลดลงตอนปล่อยคลิก")]
    [SerializeField, Min(0f)] private float tensionDecay = 30f;

    [Header("Fish")]
    [Tooltip("สุ่มความแรงของปลาแต่ละตัวในช่วงนี้ (ค่ากลางของช่วง = ปกติ)")]
    [SerializeField] private Vector2 fishStrengthRange = new Vector2(0.6f, 1.4f);

    [Header("ปลาดิ้นแรง (ค่า x = ปลาธรรมดา, y = ปลาตำนาน)")]
    [Tooltip("ความตึงถึงขีดนี้ (%) ปลาจะดิ้นทันทีแน่นอน (ขีดบนแถบความตึง)")]
    [SerializeField, Range(1f, 99f)] private float thrashTensionThreshold = 80f;
    [Tooltip("โอกาสที่ปลาจะดิ้นเองในแต่ละช่วง ตอนความตึงยังไม่ถึงขีด (%)")]
    [SerializeField, Range(0f, 100f)] private float thrashChance = 30f;
    [Tooltip("ความยาวของแต่ละช่วงที่สุ่มว่าปลาจะดิ้นหรือไม่ (วินาที)")]
    [SerializeField] private Vector2 calmTime = new Vector2(1.5f, 0.8f);
    [Tooltip("เวลาเตือนก่อนปลาจะดิ้น (วินาที)")]
    [SerializeField] private Vector2 warningTime = new Vector2(0.9f, 0.35f);
    [Tooltip("ระยะเวลาที่ปลาดิ้นแต่ละครั้ง (วินาที)")]
    [SerializeField] private Vector2 thrashTime = new Vector2(1f, 1.8f);
    [Tooltip("กดดึงค้างระหว่างปลาดิ้นได้นานสุดกี่วินาทีก่อนสายขาด (คูณกับความทนสายของคันเบ็ด)")]
    [SerializeField] private Vector2 thrashHoldLimit = new Vector2(0.7f, 0.25f);
    [Tooltip("แรงของปลา (คูณกับแรงลากและความตึงตอนดิ้น)")]
    [SerializeField] private Vector2 strengthByRarity = new Vector2(0.8f, 1.8f);

    [Header("Effects")]
    [SerializeField] private ParticleSystem splashPrefab;

    [Header("Events")]
    public UnityEvent onFightStarted;
    public UnityEvent onFishCaught;
    public UnityEvent onLineSnapped;
    public UnityEvent onFishEscaped;

    private FishingRodCaster caster;
    private FishingBobber bobber;
    private enum ThrashPhase { Calm, Warning, Thrash }

    private float fishStrength = 1f;
    private float difficulty;
    private ThrashPhase phase;
    private float phaseTimer;
    private float holdDuringThrash;
    private float farDistance;

    /// กำลังสู้กับปลาอยู่หรือไม่ (ระหว่างนี้คลิกซ้ายใช้ดึงสาย ไม่ใช่เหวี่ยง)
    public bool IsFighting { get; private set; }
    /// ความตึงสาย 0-1
    public float Tension01 { get; private set; }
    public bool IsReeling { get; private set; }
    /// ปลากำลังดิ้นแรง: ห้ามกดดึงค้าง
    public bool IsThrashing => IsFighting && phase == ThrashPhase.Thrash;
    /// ปลากำลังจะดิ้น (สัญญาณเตือนให้เตรียมปล่อยคลิก)
    public bool IsThrashWarning => IsFighting && phase == ThrashPhase.Warning;
    /// กดค้างระหว่างปลาดิ้นไปแล้วกี่ % ของเวลาที่ทนได้ (1 = สายขาด)
    public float ThrashDanger01 { get; private set; }
    /// ขีดความตึง 0-1 ที่ปลาจะดิ้นแน่นอน
    public float ThrashThreshold01 => thrashTensionThreshold / 100f;
    /// ระดับปลาที่ติดเบ็ด 0 (ธรรมดา) - 4 (ตำนาน)
    public int FishTier { get; private set; }
    /// สายขาดเพราะกดดึงค้างตอนปลาดิ้น
    public bool SnappedByThrash { get; private set; }
    /// ความคืบหน้าการดึงปลา 0-1 (1 = จับได้)
    public float Progress01 { get; private set; }
    public float DistanceToPlayer { get; private set; }
    public float CatchDistance => catchDistance;

    /// กดดึงจากปุ่มอื่นนอกจากเมาส์ (เช่นปุ่มบนจอมือถือ หรือเมนูทดสอบ)
    public bool ReelButtonHeld { get; set; }

    /// ระบบนี้ต้องการใช้คลิกซ้ายหรือไม่: ระหว่างสู้ หรือทันทีที่ปลากินเบ็ด
    /// (FishingRodCaster จะไม่ใช้คลิกนั้นเหวี่ยงหรือเก็บทุ่น)

    public bool WantsInput
    {
        get
        {
            if (!isActiveAndEnabled) return false;
            if (IsFighting) return true;
            Rigidbody rb = caster != null ? caster.CurrentBobber : null;
            if (rb == null) return false;
            var b = rb.GetComponent<FishingBobber>();
            return b != null && b.State == BobberState.FishBite;
        }
    }

    /// แจ้งผลการสู้กับปลา (ใช้กับ UI)
    public event System.Action<FishingResult> FightEnded;

    private void Awake()
    {
        caster = GetComponent<FishingRodCaster>();
        if (player == null) player = transform.root;
    }

    private void OnDisable()
    {
        EndFight();
    }

    private void Update()
    {
        if (!IsFighting)
        {
            TryStartFight();
            return;
        }

        if (bobber == null)
        {
            // ทุ่นหายไป (เช่นเก็บคันเบ็ด) ระหว่างสู้
            EndFight();
            return;
        }

        Mouse mouse = Mouse.current;
        IsReeling = (mouse != null && mouse.leftButton.isPressed && !PlayerInputGate.IsBlocked) || ReelButtonHeld;
        UpdateThrashPhase();
        bool thrashing = phase == ThrashPhase.Thrash;
        Rod rod = Rod.Current;   // คันเบ็ด: ความทนสาย + ความเร็วกรอ
        float durability = rod != null ? rod.Durability : 1f;
        float reel = rod != null ? rod.Reel : 1f;

        if (IsReeling)
        {
            float gain = tensionGain * Mathf.Lerp(0.85f, 1.3f, difficulty) + (thrashing ? thrashGain * fishStrength : 0f);
            Tension01 += gain / 100f / durability * Time.deltaTime;
            // ปลายิ่งหายากยิ่งดึงขึ้นช้า ตอนปลาดิ้นแทบดึงไม่ขึ้น
            Progress01 += progressGain / 100f * reel / Mathf.Lerp(1f, 1.3f, difficulty) * (thrashing ? 0.1f : 1f) * Time.deltaTime;
            if (thrashing) holdDuringThrash += Time.deltaTime;
        }
        else
        {
            Tension01 -= tensionDecay / 100f * Time.deltaTime;
            Progress01 -= progressLoss / 100f * fishStrength * (thrashing ? 1.5f : 0.5f) * Time.deltaTime;
            holdDuringThrash = Mathf.Max(0f, holdDuringThrash - Time.deltaTime * 2f);
        }
        Progress01 = Mathf.Clamp01(Progress01);

        // ความตึงถึงขีด: ปลาดิ้นทันที (ไม่มีเตือน เพราะขีดคือคำเตือนอยู่แล้ว)
        if (!thrashing && Tension01 >= ThrashThreshold01) { BeginThrash(); thrashing = true; }

        float holdLimit = Mathf.Lerp(thrashHoldLimit.x, thrashHoldLimit.y, difficulty) * durability;
        ThrashDanger01 = Mathf.Clamp01(holdDuringThrash / holdLimit);
        Tension01 = Mathf.Clamp01(Tension01);
        if (thrashing && IsReeling && ThrashDanger01 >= 1f)
        {
            SnappedByThrash = true;
            Finish(FishingResult.LineSnapped);
            return;
        }
        MoveBobber();

        if (Tension01 >= 1f) Finish(FishingResult.LineSnapped);
        else if (Progress01 >= 1f) Finish(FishingResult.Caught);
        else if (Progress01 <= 0f) Finish(FishingResult.Escaped);
    }

    private void TryStartFight()
    {
        Rigidbody rb = caster.CurrentBobber;
        if (rb == null || caster.IsReeling) return;

        var b = rb.GetComponent<FishingBobber>();
        if (b == null || b.State != BobberState.FishBite) return;

        bobber = b;
        IsFighting = true;
        Tension01 = 0f;
        Progress01 = startProgress / 100f;
        // ทุ่นอยู่ที่ระยะปัจจุบันเมื่อความคืบหน้าเท่าค่าเริ่ม: 0% ไกลกว่านี้, 100% ใกล้ตัว
        float startDistance = Vector3.ProjectOnPlane(player.position - b.RestPosition, Vector3.up).magnitude;
        farDistance = Mathf.Max(startDistance, (startDistance - Progress01 * catchDistance) / (1f - Progress01));
        SnappedByThrash = false;
        SetFishDifficulty(0);
        onFightStarted?.Invoke();   // FishCatchManager จะสุ่มปลาแล้วเรียก SetFishDifficulty ตามระดับปลา
        phase = ThrashPhase.Calm;
        phaseTimer = PhaseLength(ThrashPhase.Calm);
    }

    /// ขยับทุ่นตามความคืบหน้า (ให้เห็นว่าปลาถูกดึงเข้ามาหรือว่ายหนีออกไป)
    private void MoveBobber()
    {
        Vector3 pos = bobber.RestPosition;
        Vector3 fromPlayer = Vector3.ProjectOnPlane(pos - player.position, Vector3.up);
        float current = fromPlayer.magnitude;
        if (current < 0.001f) return;
        float target = Mathf.Lerp(farDistance, catchDistance, Progress01);
        float next = Mathf.MoveTowards(current, target, 4f * Time.deltaTime);
        bobber.SetRestPositionXZ(pos + fromPlayer / current * (next - current));
        DistanceToPlayer = next;
    }

    /// ตั้งความยากตามระดับปลา 0 (ธรรมดา) - 4 (ตำนาน)
    public void SetFishDifficulty(int tier)
    {
        FishTier = Mathf.Clamp(tier, 0, 4);
        difficulty = FishTier / 4f;
        fishStrength = Mathf.Lerp(strengthByRarity.x, strengthByRarity.y, difficulty) * Random.Range(fishStrengthRange.x, fishStrengthRange.y) / Mathf.Lerp(fishStrengthRange.x, fishStrengthRange.y, 0.5f);
    }

    private float PhaseLength(ThrashPhase p)
    {
        Vector2 range = p == ThrashPhase.Calm ? calmTime : p == ThrashPhase.Warning ? warningTime : thrashTime;
        float baseTime = Mathf.Lerp(range.x, range.y, difficulty);
        return p == ThrashPhase.Warning ? baseTime : baseTime * Random.Range(0.7f, 1.3f);
    }

    /// สงบ → เตือน → ดิ้นแรง → สงบ ...
    private void UpdateThrashPhase()
    {
        phaseTimer -= Time.deltaTime;
        if (phaseTimer > 0f) return;
        switch (phase)
        {
            case ThrashPhase.Calm:
                // จบช่วงสงบ: สุ่ม 30% ว่าปลาจะดิ้น (เตือนก่อน) ไม่งั้นสงบต่ออีกช่วง
                if (Random.value * 100f < thrashChance) SetPhase(ThrashPhase.Warning);
                else phaseTimer = PhaseLength(ThrashPhase.Calm);
                break;
            case ThrashPhase.Warning: BeginThrash(); break;
            default: SetPhase(ThrashPhase.Calm); holdDuringThrash = 0f; break;
        }
    }

    private void SetPhase(ThrashPhase p)
    {
        phase = p;
        phaseTimer = PhaseLength(p);
    }

    private void BeginThrash()
    {
        SetPhase(ThrashPhase.Thrash);
        Splash(bobber.RestPosition, 0.8f);
    }

    private void Splash(Vector3 pos, float scale)
    {
        if (splashPrefab == null) return;
        ParticleSystem splash = Instantiate(splashPrefab, pos, Quaternion.identity);
        splash.transform.localScale = Vector3.one * scale;
        splash.Play(true);
        Destroy(splash.gameObject, 3f);
    }

    private void Finish(FishingResult result)
    {
        Vector3 pos = bobber != null ? bobber.RestPosition : transform.position;
        Splash(pos, result == FishingResult.Caught ? 1.6f : 1.1f);

        Debug.Log($"[FishingLineTension] ผลการสู้กับปลา: {result}{(SnappedByThrash ? " (ดึงตอนปลาดิ้น)" : "")} ระดับปลา {FishTier} (ความตึง {Tension01:P0}, ความคืบหน้า {Progress01:P0})");
        EndFight();
        caster.ReelInImmediate(); // ทุ่นหายไป (ปลาขึ้นมาแล้ว หรือสายขาด)

        if (result == FishingResult.Caught) onFishCaught?.Invoke();
        else if (result == FishingResult.LineSnapped) onLineSnapped?.Invoke();
        else onFishEscaped?.Invoke();
        FightEnded?.Invoke(result);
    }

    private void EndFight()
    {
        IsFighting = false;
        IsReeling = false;
        phase = ThrashPhase.Calm;
        holdDuringThrash = 0f;
        ThrashDanger01 = 0f;
        Tension01 = 0f;
        Progress01 = 0f;
        bobber = null;
    }
}
