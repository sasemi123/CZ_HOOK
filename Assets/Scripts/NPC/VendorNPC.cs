using UnityEngine;

/// ร้านที่พ่อค้าแต่ละคนเปิดเมื่อคุยด้วย
public enum VendorShop
{
    FishMarket,
    BaitShop,
    RodShop,
}

/// NPC พ่อค้า/แม่ค้าที่ยืนประจำแผง (โมเดลและท่าทางทำใน Blender: Assets/Models/NPC)
/// - ท่ายืนประจำตัว / ท่าพูด / โบกมือ เล่นผ่าน Animator (NPC.controller + override ของแต่ละคน)
/// - หันตัวและหันหน้ามองผู้เล่นเมื่อเดินเข้าใกล้ ตะโกนเรียกลูกค้าพร้อมโบกมือ
/// - กด E คุย: เปิดหน้าบทสนทนา (DialogueUI) แล้วเลือกเปิดร้าน / คุยเล่น / ลาก่อน

public class VendorNPC : Interactable
{
    private static readonly int TalkingHash = Animator.StringToHash("Talking");
    private static readonly int WaveHash = Animator.StringToHash("Wave");

    [Header("Vendor")]
    [SerializeField] private string npcName = "พ่อค้า";
    [SerializeField] private VendorShop shop = VendorShop.FishMarket;
    [Tooltip("ข้อความบนปุ่มเปิดร้านในบทสนทนา (ว่าง = ใช้ค่าตามชนิดร้าน)")]
    [SerializeField] private string shopChoice = "";
    [Tooltip("คำทักทายตอนเริ่มคุย (สุ่ม)")]
    [SerializeField, TextArea] private string[] greetings = { "สวัสดีจ้า วันนี้รับอะไรดี?" };
    [Tooltip("เรื่องเล่า/คำแนะนำตอนเลือก 'คุยเล่น' (สุ่มไม่ซ้ำกับครั้งก่อน)")]
    [SerializeField, TextArea] private string[] chatter = { "อากาศดีแบบนี้ ปลากินเบ็ดดีนะ" };
    [Tooltip("คำลาตอนจบบทสนทนา (สุ่ม)")]
    [SerializeField, TextArea] private string[] farewells = { "แล้วแวะมาใหม่นะ!" };
    [Tooltip("คำตะโกนเรียกลูกค้าตอนผู้เล่นเดินผ่าน (สุ่ม)")]
    [SerializeField, TextArea] private string[] callouts = { "แวะก่อนจ้า!" };

    [Header("Model")]
    [SerializeField] private Animator animator;
    [Tooltip("กระดูกหัว (หาชื่อ Head อัตโนมัติถ้าเว้นว่าง) ใช้หันหน้ามองผู้เล่น")]
    [SerializeField] private Transform head;
    [Tooltip("ความสูงใบหน้าจากพื้น (ใช้เล็งกล้องตอนคุย)")]
    [SerializeField] private float faceHeight = 1.65f;

    [Header("Behaviour")]
    [SerializeField, Min(1f)] private float noticeRange = 7f;
    [SerializeField, Min(0f)] private float turnSpeed = 140f;
    [SerializeField, Min(0f)] private float maxTurnFromHome = 70f;
    [SerializeField, Min(0f)] private float maxHeadTurn = 50f;
    [SerializeField, Min(0f)] private float calloutCooldown = 25f;
    [SerializeField] private float bubbleHeight = 2.55f;

    private Quaternion homeRotation;
    private Transform player;
    private SpeechBubble bubble;
    private float nextCalloutTime;
    private bool playerWasNear;
    private float headWeight;
    private int lastChatter = -1;

    public string NpcName => npcName;
    public VendorShop Shop => shop;
    public bool InDialogue { get; private set; }
    public Vector3 FacePoint => transform.position + Vector3.up * faceHeight;
    public override string Prompt => $"คุยกับ{npcName}";

    public string ShopChoice
    {
        get
        {
            if (!string.IsNullOrEmpty(shopChoice)) return shopChoice;
            switch (shop)
            {
                case VendorShop.BaitShop: return "ซื้อเหยื่อ";
                case VendorShop.RodShop: return "ดูคันเบ็ด";
                default: return "ซื้อ-ขายปลา";
            }
        }
    }

    private void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (head == null) head = FindDeep(transform, "Head");
        homeRotation = transform.rotation;
        bubble = SpeechBubble.Create(transform, Vector3.up * bubbleHeight);
    }

    private void Start()
    {
        var movement = FindAnyObjectByType<PlayerMovement>();
        if (movement != null) player = movement.transform;
        nextCalloutTime = Time.time + 2f;
        // ให้แต่ละคนขยับไม่พร้อมกัน
        if (animator != null) animator.Update(Random.value * 3f);
    }

    public override void Interact(PlayerInteractor interactor)
    {
        if (player == null) player = interactor.transform;
        DialogueUI.GetOrCreate().Begin(this, interactor.transform);
    }

    // ------------------------------------------------------------------ Dialogue hooks

    public void BeginDialogue(Transform talker)
    {
        player = talker;
        InDialogue = true;
        bubble.Hide();
        Wave();
    }

    public void EndDialogue()
    {
        InDialogue = false;
        SetTalking(false);
    }

    public void SetTalking(bool talking)
    {
        if (animator != null) animator.SetBool(TalkingHash, talking);
    }

    public void Wave()
    {
        if (animator != null) animator.SetTrigger(WaveHash);
    }

    public string RandomGreeting() => Pick(greetings);
    public string RandomFarewell() => Pick(farewells);

    public string NextChatter()
    {
        if (chatter == null || chatter.Length == 0) return null;
        int i = Random.Range(0, chatter.Length);
        if (chatter.Length > 1 && i == lastChatter) i = (i + 1) % chatter.Length;
        lastChatter = i;
        return chatter[i];
    }

    /// ให้ NPC พูด (แสดงลูกโป่งคำพูดเหนือหัว)
    public void Say(string line, float seconds = 3.5f)
    {
        if (!string.IsNullOrEmpty(line)) bubble.Show(line, seconds);
    }

    /// เปิดหน้าต่างร้านของ NPC คืนหน้าต่างที่เปิด
    public GameWindow OpenShop()
    {
        switch (shop)
        {
            case VendorShop.FishMarket:
                if (MarketUI.Instance != null) MarketUI.Instance.SetOpen(true);
                return MarketUI.Instance;
            case VendorShop.BaitShop:
                BaitShopUI bait = BaitShopUI.GetOrCreate();
                bait.Open(this);
                return bait;
            default:
                RodShopUI rods = RodShopUI.GetOrCreate();
                rods.Open(this);
                return rods;
        }
    }

    // ------------------------------------------------------------------ Behaviour

    private void Update()
    {
        bool near = false;
        Quaternion target = homeRotation;
        if (player != null)
        {
            Vector3 to = player.position - transform.position;
            to.y = 0f;
            near = to.magnitude < noticeRange;
            if ((near || InDialogue) && to.sqrMagnitude > 0.01f)
            {
                Quaternion look = Quaternion.LookRotation(to, Vector3.up);
                float angle = Quaternion.Angle(homeRotation, look);
                // ตอนคุยหันหน้าเข้าหาผู้เล่นเต็มตัว
                target = InDialogue || angle <= maxTurnFromHome ? look : Quaternion.Slerp(homeRotation, look, maxTurnFromHome / angle);
            }
        }
        transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * Time.deltaTime);

        // ตะโกนเรียกลูกค้าตอนผู้เล่นเพิ่งเดินเข้ามาใกล้
        if (!InDialogue && near && !playerWasNear && Time.time >= nextCalloutTime && !bubble.IsShowing)
        {
            Say(Pick(callouts), 3f);
            Wave();
            nextCalloutTime = Time.time + calloutCooldown;
        }
        playerWasNear = near;

        headWeight = Mathf.MoveTowards(headWeight, near || InDialogue ? 1f : 0f, Time.deltaTime * 2.5f);
    }

    /// หันหัวมองผู้เล่น (ทับท่าจาก Animator)
    private void LateUpdate()
    {
        if (head == null || player == null || headWeight <= 0f) return;
        Vector3 to = player.position + Vector3.up * 1.6f - head.position;
        Vector3 flat = Vector3.ProjectOnPlane(to, Vector3.up);
        if (flat.sqrMagnitude < 0.01f) return;

        float yaw = Mathf.Clamp(Vector3.SignedAngle(transform.forward, flat, Vector3.up), -maxHeadTurn, maxHeadTurn);
        float pitch = Mathf.Clamp(-Mathf.Atan2(to.y, flat.magnitude) * Mathf.Rad2Deg, -20f, 20f);
        Quaternion offset = Quaternion.AngleAxis(yaw, Vector3.up) * Quaternion.AngleAxis(pitch, transform.right);
        head.rotation = Quaternion.Slerp(Quaternion.identity, offset, headWeight) * head.rotation;
    }

    private static string Pick(string[] lines) => lines == null || lines.Length == 0 ? null : lines[Random.Range(0, lines.Length)];

    private static Transform FindDeep(Transform root, string name)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t;
        return null;
    }

#if UNITY_EDITOR
    public void EditorSetupVendor(string displayName, VendorShop shopKind, string[] greetingLines, string[] calloutLines)
    {
        npcName = displayName;
        shop = shopKind;
        greetings = greetingLines;
        callouts = calloutLines;
    }
#endif
}
