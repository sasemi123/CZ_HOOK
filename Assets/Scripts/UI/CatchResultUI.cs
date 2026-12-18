using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// หน้าต่างแสดงผลเมื่อจับปลาได้ (สไตล์กรอบไม้ + กระดาษเก่า):
/// ภาพ 3D ของปลาหมุนช้าๆ ในกรอบรูปไม้, ชื่อ, ความหายาก, น้ำหนัก (ช่วงน้ำหนักของชนิดนี้),
/// โอกาสพบ และสถานะการเก็บเข้ากระเป๋า ปิดเองอัตโนมัติ หรือกด "ตกลง" / Space / Enter
/// ระหว่างเปิด เมาส์จะแสดงให้กดปุ่มได้ และจะไม่เหวี่ยงเบ็ด

public class CatchResultUI : MonoBehaviour
{
    [SerializeField] private FishCatchManager catchManager;
    [Tooltip("ปิดหน้าต่างเองหลังจากกี่วินาที (0 = ไม่ปิดเอง)")]
    [SerializeField, Min(0f)] private float autoCloseSeconds = 7f;

    private static readonly Vector2 Size = new Vector2(760f, 780f);

    private GameObject window;
    private CanvasGroup group;
    private RectTransform panel;
    private Image glow;
    private RawImage preview;
    private Text nameText;
    private Text rarityText;
    private Text weightText;
    private Text statusText;
    private Text chanceText;
    private float closeTimer;
    private bool isOpen;

    public bool IsOpen => isOpen;

    private void Awake()
    {
        if (catchManager == null) catchManager = FindAnyObjectByType<FishCatchManager>();
        UIFactory.EnsureEventSystem();
        BuildUI();
        window.SetActive(false);
    }

    private void OnEnable()
    {
        if (catchManager != null) catchManager.FishCaught += Show;
    }

    private void OnDisable()
    {
        if (catchManager != null) catchManager.FishCaught -= Show;
        Close();
    }

    private void Update()
    {
        if (!isOpen) return;

        float dt = Time.unscaledDeltaTime;
        group.alpha = Mathf.MoveTowards(group.alpha, 1f, dt * 5f);
        panel.localScale = Vector3.one * Mathf.Lerp(panel.localScale.x, 1f, 1f - Mathf.Exp(-14f * dt));
        Color g = glow.color;
        g.a = 0.55f + Mathf.Sin(Time.unscaledTime * 3f) * 0.2f;
        glow.color = g;

        Keyboard kb = Keyboard.current;
        if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)) Close();

        if (autoCloseSeconds > 0f)
        {
            closeTimer -= dt;
            if (closeTimer <= 0f) Close();
        }
    }

    public void Show(CaughtFish fish, bool addedToBag)
    {
        FishData data = fish.Data;
        Color rarityColor = FishRarityInfo.Color(data.Rarity);

        glow.color = new Color(rarityColor.r, rarityColor.g, rarityColor.b, 0.6f);
        preview.texture = FishPreviewRenderer.Instance.StartLive(data);
        nameText.text = data.FishName;
        rarityText.text = FishRarityInfo.Label(data.Rarity);
        rarityText.color = UISkin.RarityInk(data.Rarity);
        weightText.text = $"น้ำหนัก <b>{fish.Weight:F2}</b> กก.  <size=22><color=#6b5440>({data.MinWeight:0.##}-{data.MaxWeight:0.##} กก.)</color></size>";
        chanceText.text = catchManager != null ? $"โอกาสพบระดับนี้ {catchManager.ChancePercent(data.Rarity):0.#}%" : "";

        FishInventory bag = catchManager != null ? catchManager.Inventory : null;
        statusText.text = addedToBag
            ? $"<color=#2f6b2a>เก็บเข้ากระเป๋าแล้ว</color> ({bag?.Count}/{bag?.Capacity})"
            : "<color=#a3261c>กระเป๋าเต็ม! ปล่อยปลากลับลงน้ำไปแล้ว</color>";

        if (!isOpen) PlayerInputGate.Block();
        window.SetActive(true);
        group.alpha = 0f;
        panel.localScale = Vector3.one * 0.85f;
        closeTimer = autoCloseSeconds;
        isOpen = true;
    }

    public void Close()
    {
        if (!isOpen) return;
        isOpen = false;
        window.SetActive(false);
        PlayerInputGate.Unblock();
        if (FishPreviewRenderer.Exists) FishPreviewRenderer.Instance.StopLive();
    }

    // ------------------------------------------------------------------ Build

    private void BuildUI()
    {
        Canvas canvas = UIFactory.CreateCanvas(transform, "Catch Result Canvas", 20);
        Image dim = UIFactory.Panel("Dim", canvas.transform, Vector2.zero, Vector2.zero, new Color(0.02f, 0.03f, 0.05f, 0.35f));
        UIFactory.Stretch(dim.rectTransform);
        window = dim.gameObject;
        group = window.AddComponent<CanvasGroup>();

        panel = UIFactory.Rect("Catch Window", window.transform, Size, new Vector2(0f, -10f));
        RectTransform paper = UISkin.WoodWindow(panel, Size, out Image frame);
        float top = paper.sizeDelta.y / 2f;
        float w = paper.sizeDelta.x;

        Text title = UIFactory.Label("Title", paper, "จับปลาได้!", 54, TextAnchor.MiddleCenter, new Vector2(w - 60f, 70f), new Vector2(0f, top - 56f), UISkin.Ink, FontStyle.Bold);
        UISkin.Shadowed(title, new Color(1f, 0.97f, 0.88f, 0.9f), 2.5f);

        // กรอบรูปไม้ พื้นเข้ม + แสงเรืองตามความหายาก
        Vector2 picSize = new Vector2(w - 150f, 330f);
        Vector2 picPos = new Vector2(0f, top - 270f);
        glow = UISkin.Sliced("Rarity Glow", paper, UISkin.Rounded(22), picSize + new Vector2(26f, 26f), picPos, Color.white);
        UISkin.Sliced("Picture Frame", paper, UISkin.Wood(18), picSize, picPos, Color.white);
        UISkin.Sliced("Picture Bg", paper, UISkin.Rounded(10), picSize - new Vector2(40f, 40f), picPos, new Color(0.11f, 0.07f, 0.04f));
        preview = UIFactory.RawImage("Preview", paper, new Vector2((picSize.y - 40f) * 512f / 384f, picSize.y - 40f), picPos);

        nameText = UIFactory.Label("Name", paper, "", 50, TextAnchor.MiddleCenter, new Vector2(w - 60f, 64f), new Vector2(0f, top - 485f), UISkin.Ink, FontStyle.Bold);
        rarityText = UIFactory.Label("Rarity", paper, "", 30, TextAnchor.MiddleCenter, new Vector2(w - 60f, 40f), new Vector2(0f, top - 532f), UISkin.Ink, FontStyle.Bold);
        weightText = UIFactory.Label("Weight", paper, "", 32, TextAnchor.MiddleCenter, new Vector2(w - 60f, 44f), new Vector2(0f, top - 576f), UISkin.Ink);
        chanceText = UIFactory.Label("Chance", paper, "", 23, TextAnchor.MiddleCenter, new Vector2(w - 60f, 32f), new Vector2(0f, top - 614f), UISkin.InkSoft);
        statusText = UIFactory.Label("Status", paper, "", 26, TextAnchor.MiddleCenter, new Vector2(w - 60f, 36f), new Vector2(0f, top - 650f), UISkin.Ink, FontStyle.Bold);

        // ปุ่ม "ตกลง" สีเขียว วางทับขอบล่างของกรอบไม้
        Button ok = UISkin.PaintedButton("OK Button", frame.transform, "ตกลง", new Vector2(280f, 78f), new Vector2(0f, -Size.y / 2f + 22f), new Color(0.34f, 0.6f, 0.32f), Close, 34);
        ok.transform.SetAsLastSibling();
        UIFactory.Label("Key Hint", frame.transform, "Space / Enter", 18, TextAnchor.MiddleCenter, new Vector2(240f, 26f), new Vector2(0f, -Size.y / 2f - 30f), new Color(1f, 0.95f, 0.85f, 0.85f));
    }
}
