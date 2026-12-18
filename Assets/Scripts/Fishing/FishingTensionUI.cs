using UnityEngine;
using UnityEngine.UI;

/// UI แสดงความตึงสายเบ็ดตอนสู้กับปลา: แถบความตึง (เขียว → เหลือง → แดง), เปอร์เซ็นต์,
/// ความคืบหน้าการดึงปลา (100% = จับได้), คำแนะนำ และข้อความผลลัพธ์ (จับได้ / สายขาด / ปลาหนี)
/// สร้าง UI เองตอนเริ่มเกม วางสคริปต์นี้บน GameObject ใดก็ได้ในฉาก

public class FishingTensionUI : MonoBehaviour
{
    [SerializeField] private FishingLineTension tension;
    [SerializeField] private Gradient tensionColors = DefaultGradient();
    [SerializeField, Min(0.1f)] private float messageDuration = 2.5f;
    [Tooltip("แสดงข้อความ 'จับปลาได้แล้ว!' (ปิดได้ถ้ามีหน้าต่างผลการจับปลาแยก)")]
    [SerializeField] private bool showCaughtMessage = true;
    [Tooltip("ฟอนต์จากระบบที่รองรับภาษาไทย (เลือกตัวแรกที่มี)")]

    private RectTransform panel;
    private CanvasGroup panelGroup;
    private RectTransform fill;
    private Image fillImage;
    private Text percentText;
    private Text hintText;
    private RectTransform progressFill;
    private Text progressText;
    private Text messageText;
    private Text starsText;
    private Text alertText;
    private Image thrashFill;
    private Vector2 panelBasePosition;
    private float messageTimer;
    private bool wasFighting;

    private void Awake()
    {
        if (tension == null) tension = FindAnyObjectByType<FishingLineTension>();
        tensionColors = DefaultGradient(); // ใช้โทนสีให้เข้ากับธีมไม้ (ค่าที่บันทึกในฉากเป็นของเก่า)
        BuildUI();
    }

    private void OnEnable()
    {
        if (tension != null) tension.FightEnded += OnFightEnded;
    }

    private void OnDisable()
    {
        if (tension != null) tension.FightEnded -= OnFightEnded;
    }

    private void Update()
    {
        bool fighting = tension != null && tension.IsFighting;
        if (fighting && !wasFighting) ShowMessage("ปลากินเบ็ด!", new Color(1f, 0.86f, 0.3f));
        wasFighting = fighting;

        panelGroup.alpha = Mathf.MoveTowards(panelGroup.alpha, fighting ? 1f : 0f, Time.deltaTime * 4f);

        if (fighting)
        {
            float t = tension.Tension01;
            fill.anchorMax = new Vector2(t, 1f);
            fillImage.color = tensionColors.Evaluate(t);
            percentText.text = Mathf.RoundToInt(t * 100f) + "%";
            float prog = tension.Progress01;
            progressFill.anchorMax = new Vector2(prog, 1f);
            progressText.text = Mathf.FloorToInt(prog * 100f) + "%";

            int tier = tension.FishTier;
            starsText.text = "แรงปลา <color=#c8891a>" + new string('★', tier + 1) + "</color><color=#00000033>" + new string('★', 4 - tier) + "</color>";

            bool thrash = tension.IsThrashing, warn = tension.IsThrashWarning;
            if (thrash && tension.IsReeling) hintText.text = "<color=#b3261e><b>ปลาดิ้นแรง! ปล่อยคลิกเดี๋ยวนี้!</b></color>";
            else if (thrash) hintText.text = "<color=#8a4b12><b>ปลากำลังดิ้น... รอให้สงบก่อนค่อยดึง</b></color>";
            else if (warn) hintText.text = "<color=#b36b00><b>ระวัง! ปลากำลังจะดิ้น</b></color>";
            else if (t >= tension.ThrashThreshold01 - 0.15f) hintText.text = "<color=#b3261e><b>ใกล้ถึงขีดแล้ว! ถึงขีดปลาจะดิ้นแน่นอน</b></color>";
            else if (prog < 0.15f && !tension.IsReeling) hintText.text = "<color=#b36b00><b>ปลากำลังจะหนี! รีบดึง</b></color>";
            else if (tension.IsReeling) hintText.text = "กำลังดึงปลาขึ้นมา...";
            else hintText.text = "กดคลิกซ้ายค้างเพื่อดึง  •  ปล่อยเพื่อลดความตึง";

            // ป้ายเตือนเหนือแผง: กะพริบตอนเตือน แดงสั่นตอนปลาดิ้น
            float blink = 0.55f + 0.45f * Mathf.Sin(Time.time * 18f);
            alertText.text = thrash ? (tension.IsReeling ? "ปล่อย!" : "ปลาดิ้น!") : warn ? "!" : "";
            alertText.color = thrash ? new Color(1f, 0.35f, 0.25f, 1f) : new Color(1f, 0.82f, 0.3f, blink);
            alertText.rectTransform.localScale = Vector3.one * (thrash ? 1f + 0.08f * Mathf.Sin(Time.time * 30f) : 1f);

            // แถบอันตรายตอนกดค้างระหว่างปลาดิ้น (เต็ม = สายขาด)
            thrashFill.fillAmount = tension.ThrashDanger01;
            thrashFill.transform.parent.gameObject.SetActive(thrash || tension.ThrashDanger01 > 0.01f);

            float shake = thrash ? (tension.IsReeling ? 9f : 4f) : t >= tension.ThrashThreshold01 - 0.15f ? 3f : warn ? 1.5f : 0f;
            panel.anchoredPosition = panelBasePosition + Random.insideUnitCircle * shake;
        }
        else
        {
            panel.anchoredPosition = panelBasePosition;
        }

        if (messageTimer > 0f)
        {
            messageTimer -= Time.deltaTime;
            Color c = messageText.color;
            c.a = Mathf.Clamp01(messageTimer / 0.5f);
            messageText.color = c;
        }
    }

    private void OnFightEnded(FishingResult result)
    {
        switch (result)
        {
            case FishingResult.Caught:
                if (showCaughtMessage) ShowMessage("จับปลาได้แล้ว!", new Color(0.55f, 1f, 0.55f));
                break;
            case FishingResult.LineSnapped:
                ShowMessage(tension.SnappedByThrash ? "สายขาด! ดึงค้างตอนปลาดิ้นแรง" : "สายขาด! ปลาหลุดไปแล้ว", new Color(1f, 0.45f, 0.4f));
                break;
            default:
                ShowMessage("ปลาว่ายหนีไปแล้ว...", new Color(0.7f, 0.85f, 1f));
                break;
        }
    }

    private void ShowMessage(string text, Color color)
    {
        messageText.text = text;
        messageText.color = color;
        messageTimer = messageDuration;
    }

    // ------------------------------------------------------------------ Build

    private void BuildUI()
    {
        Font font = UIFactory.Font;
        Canvas canvas = UIFactory.CreateCanvas(transform, "Fishing Canvas", 10);
        canvas.GetComponent<GraphicRaycaster>().enabled = false;
        Transform root = canvas.transform;

        // แผงไม้ + กระดาษ (ล่างกลางจอ)
        Vector2 size = new Vector2(900f, 300f);
        Image wood = UISkin.Sliced("Tension Panel", root, UISkin.Wood(20), size, Vector2.zero, Color.white);
        panel = wood.rectTransform;
        panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0f);
        panel.anchoredPosition = new Vector2(0f, 185f);
        panelBasePosition = panel.anchoredPosition;
        panelGroup = wood.gameObject.AddComponent<CanvasGroup>();
        panelGroup.alpha = 0f;
        panelGroup.blocksRaycasts = false;
        Transform paper = UISkin.Sliced("Paper", panel, UISkin.ParchmentSheet(12), size - new Vector2(40f, 40f), Vector2.zero, Color.white).transform;

        // หมุดไม้สี่มุม
        foreach (float sx in new[] { -1f, 1f })
        foreach (float sy in new[] { -1f, 1f })
        {
            Image peg = UISkin.Sliced("Peg", panel, UISkin.Wood(8, true), new Vector2(46f, 30f), new Vector2(sx * (size.x / 2f - 8f), sy * (size.y / 2f - 6f)), Color.white);
            peg.rectTransform.localRotation = Quaternion.Euler(0f, 0f, sx * sy * 40f);
        }

        float w = size.x - 40f;
        NewText("Title", paper, font, "แรงตึงสายเบ็ด", 46, TextAnchor.MiddleLeft, new Vector2(-w / 2f + 30f + 200f, 95f), new Vector2(400f, 60f)).color = UISkin.Ink;
        percentText = NewText("Percent", paper, font, "0%", 52, TextAnchor.MiddleRight, new Vector2(w / 2f - 30f - 80f, 95f), new Vector2(160f, 60f));
        percentText.color = UISkin.Ink;
        foreach (Text t in paper.GetComponentsInChildren<Text>()) t.fontStyle = FontStyle.Bold;

        // แถบความตึง: ราวไม้ ข้างในเป็นร่องสีเข้ม เติมสีตามความตึง
        Image barWood = UISkin.Sliced("Bar", paper, UISkin.Wood(14), new Vector2(w - 50f, 54f), new Vector2(0f, 42f), Color.white);
        Image track = UISkin.Sliced("Track", barWood.transform, UISkin.Rounded(10), new Vector2(w - 80f, 34f), Vector2.zero, new Color(0.12f, 0.07f, 0.04f));
        fill = UIFactory.Rect("Fill", track.transform, Vector2.zero, Vector2.zero);
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = new Vector2(0f, 1f);
        fill.offsetMin = new Vector2(3f, 3f);
        fill.offsetMax = new Vector2(-3f, -3f);
        fillImage = fill.gameObject.AddComponent<Image>();
        fillImage.sprite = UISkin.Rounded(8);
        fillImage.type = Image.Type.Sliced;

        // เส้นโซนอันตราย (ไม้)
        RectTransform marker = UIFactory.Rect("Danger Marker", track.transform, Vector2.zero, Vector2.zero);
        float threshold = tension != null ? tension.ThrashThreshold01 : 0.8f;   // ขีดที่ปลาจะดิ้นแน่นอน
        marker.anchorMin = new Vector2(threshold, 0f);
        marker.anchorMax = new Vector2(threshold, 1f);
        marker.offsetMin = new Vector2(-4f, -8f);
        marker.offsetMax = new Vector2(4f, 8f);
        var markerImage = marker.gameObject.AddComponent<Image>();
        markerImage.sprite = UISkin.Wood(4, true);
        markerImage.type = Image.Type.Sliced;

        starsText = NewText("Stars", paper, font, "", 34, TextAnchor.MiddleLeft, new Vector2(110f, 95f), new Vector2(240f, 60f));
        starsText.color = UISkin.Ink;
        starsText.fontStyle = FontStyle.Bold;

        // แถบเวลาที่เหลือก่อนสายขาดตอนกดค้างระหว่างปลาดิ้น (ใต้แถบความตึง)
        Image dangerTrack = UISkin.Sliced("Thrash Danger", paper, UISkin.Rounded(6), new Vector2(w - 80f, 12f), new Vector2(0f, 5f), new Color(0.12f, 0.07f, 0.04f, 0.6f));
        thrashFill = UISkin.Sliced("Fill", dangerTrack.transform, UISkin.Rounded(6), new Vector2(w - 84f, 8f), Vector2.zero, new Color(0.85f, 0.2f, 0.15f));
        thrashFill.type = Image.Type.Filled;
        thrashFill.fillMethod = Image.FillMethod.Horizontal;
        thrashFill.fillAmount = 0f;
        dangerTrack.gameObject.SetActive(false);

        // แถบความคืบหน้าการดึงปลา: เต็ม 100% = จับได้
        Text progressLabel = NewText("Progress Label", paper, font, "ดึงปลาขึ้น", 30, TextAnchor.MiddleLeft, new Vector2(-w / 2f + 30f + 90f, -40f), new Vector2(180f, 44f));
        progressLabel.color = UISkin.Ink;
        progressLabel.fontStyle = FontStyle.Bold;
        Image progressWood = UISkin.Sliced("Progress Bar", paper, UISkin.Wood(12), new Vector2(w - 340f, 40f), new Vector2(45f, -40f), Color.white);
        Image progressTrack = UISkin.Sliced("Track", progressWood.transform, UISkin.Rounded(8), new Vector2(w - 364f, 24f), Vector2.zero, new Color(0.12f, 0.07f, 0.04f));
        progressFill = UIFactory.Rect("Fill", progressTrack.transform, Vector2.zero, Vector2.zero);
        progressFill.anchorMin = Vector2.zero;
        progressFill.anchorMax = new Vector2(0f, 1f);
        progressFill.offsetMin = new Vector2(3f, 3f);
        progressFill.offsetMax = new Vector2(-3f, -3f);
        var progressImage = progressFill.gameObject.AddComponent<Image>();
        progressImage.sprite = UISkin.Rounded(6);
        progressImage.type = Image.Type.Sliced;
        progressImage.color = new Color(0.45f, 0.72f, 0.3f);
        progressText = NewText("Progress", paper, font, "0%", 36, TextAnchor.MiddleRight, new Vector2(w / 2f - 30f - 60f, -40f), new Vector2(120f, 44f));
        progressText.color = UISkin.Ink;
        progressText.fontStyle = FontStyle.Bold;

        hintText = NewText("Hint", paper, font, "", 28, TextAnchor.MiddleCenter, new Vector2(0f, -95f), new Vector2(w - 60f, 44f));
        hintText.color = UISkin.Ink;

        // ข้อความผลลัพธ์กลางจอ
        RectTransform messageRect = NewRect("Message", root, new Vector2(0.5f, 0.5f), new Vector2(1200f, 100f), new Vector2(0f, 200f));
        messageText = messageRect.gameObject.AddComponent<Text>();
        SetupText(messageText, font, "", 60, TextAnchor.MiddleCenter);
        messageText.fontStyle = FontStyle.Bold;
        var outline = messageRect.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.2f, 0.1f, 0.04f, 0.9f);
        outline.effectDistance = new Vector2(3f, -3f);
        messageText.color = new Color(1f, 1f, 1f, 0f);

        // ป้ายเตือนปลาดิ้น เหนือแผงความตึง
        RectTransform alertRect = NewRect("Thrash Alert", panel, new Vector2(0.5f, 1f), new Vector2(600f, 90f), new Vector2(0f, 55f));
        alertText = alertRect.gameObject.AddComponent<Text>();
        SetupText(alertText, font, "", 72, TextAnchor.MiddleCenter);
        alertText.fontStyle = FontStyle.Bold;
        var alertOutline = alertRect.gameObject.AddComponent<Outline>();
        alertOutline.effectColor = new Color(0.25f, 0.08f, 0.03f, 0.95f);
        alertOutline.effectDistance = new Vector2(4f, -4f);
    }

    private static RectTransform NewRect(string name, Transform parent, Vector2 anchor, Vector2 size, Vector2 position)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        return rect;
    }

    private static Text NewText(string name, Transform parent, Font font, string value, int size, TextAnchor align, Vector2 position, Vector2 boxSize)
    {
        RectTransform rect = NewRect(name, parent, new Vector2(0.5f, 0.5f), boxSize, position);
        var text = rect.gameObject.AddComponent<Text>();
        SetupText(text, font, value, size, align);
        return text;
    }

    private static void SetupText(Text text, Font font, string value, int size, TextAnchor align)
    {
        text.font = font;
        UIFactory.ThaiShape(text);
        text.text = value;
        text.fontSize = size;
        text.alignment = align;
        text.color = Color.white;
        text.supportRichText = true;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
    }

    private static Gradient DefaultGradient()
    {
        var g = new Gradient();
        g.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.96f, 0.9f, 0.72f), 0f),
                new GradientColorKey(new Color(0.98f, 0.72f, 0.3f), 0.55f),
                new GradientColorKey(new Color(0.85f, 0.25f, 0.18f), 0.9f),
            },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        return g;
    }
}
