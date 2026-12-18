using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// หน้าต่างป้ายประกาศหมู่บ้าน (สไตล์กระดาษบนบอร์ดไม้):
/// ข่าวเด่นประจำวัน + ตารางราคาปลาทุกชนิดต่อกิโลกรัม เทียบกับเมื่อวาน (▲ ▼)
/// เห็นทีละ 5 ชนิด เลื่อนลงดูชนิดอื่นด้วยลูกกลิ้งเมาส์หรือแถบเลื่อนด้านขวา

public class NoticeBoardUI : GameWindow
{
    public static NoticeBoardUI Instance { get; private set; }

    private static readonly Vector2 Size = new Vector2(1400f, 900f);
    private const int VisibleRows = 5;
    private static readonly Color Ink = UISkin.Ink;
    private const int MaxRows = 20;

    private Text subtitle;
    private Text headline;
    private Text footer;
    private readonly List<Row> rows = new List<Row>();
    private ScrollRect scroll;
    private RectTransform content;
    private float pitch;

    private class Row
    {
        public GameObject root;
        public RawImage icon;
        public Text name;
        public Text rarity;
        public Text price;
        public Text change;
    }

    protected override void Awake()
    {
        Instance = this;
        base.Awake();
    }

    protected override void Update()
    {
        base.Update();
        if (IsOpen)
        {
            int minutes = Mathf.CeilToInt(GameState.Instance.SecondsUntilNextDay / 60f);
            footer.text = $"ราคาจะเปลี่ยนเมื่อขึ้นวันใหม่ (อีกประมาณ {minutes} นาที)";
        }
    }

    protected override void OnOpened()
    {
        FishDatabase db = FishDatabase.Load();
        if (db == null) return;
        bool rendered = false;
        foreach (FishData f in db.Fish) rendered |= FishPreviewRenderer.Instance.EnsureIcon(f);
        if (rendered) RefreshNextFrame();
        scroll.verticalNormalizedPosition = 1f;   // เปิดใหม่ให้เริ่มที่ปลาตัวแรก
    }

    protected override void Refresh()
    {
        int day = GameState.Instance.Day;
        FishDatabase db = FishDatabase.Load();
        IReadOnlyList<FishData> fish = db != null ? db.Fish : new List<FishData>();

        subtitle.text = $"ราคารับซื้อปลาประจำวันที่ {day}";
        headline.text = FishMarket.Headline(fish, day);

        content.sizeDelta = new Vector2(content.sizeDelta.x, Mathf.Min(fish.Count, rows.Count) * pitch);
        for (int i = 0; i < rows.Count; i++)
        {
            Row row = rows[i];
            bool has = i < fish.Count && fish[i] != null;
            row.root.SetActive(has);
            if (!has) continue;

            FishData f = fish[i];
            row.icon.texture = FishPreviewRenderer.Instance.GetIcon(f);
            row.name.text = f.FishName;
            row.rarity.text = $"<color=#{ColorUtility.ToHtmlStringRGB(Color.Lerp(FishRarityInfo.Color(f.Rarity), new Color(0.85f, 0.6f, 0.1f), f.Rarity == FishRarity.Common ? 0.8f : 0.15f))}><size={row.rarity.fontSize + 4}>{FishRarityInfo.Stars(f.Rarity)}</size></color>  {FishRarityInfo.DisplayName(f.Rarity)}";
            row.rarity.color = UISkin.RarityInk(f.Rarity);
            row.price.text = $"{FishMarket.PricePerKg(f, day):0.#} เหรียญ/กก.";

            float change = FishMarket.ChangePercent(f, day);
            FishMarket.PriceEvent e = FishMarket.EventOf(f, day);
            string tag = e == FishMarket.PriceEvent.Boom ? "  พุ่ง!" : e == FishMarket.PriceEvent.Crash ? "  ร่วง!" : "";
            if (day <= 1 || Mathf.Abs(change) < 0.5f)
            {
                row.change.text = "—  คงที่" + tag;
                row.change.color = new Color(0.4f, 0.35f, 0.3f);
            }
            else if (change > 0f)
            {
                row.change.text = $"▲ +{change:0}%{tag}";
                row.change.color = new Color(0.12f, 0.5f, 0.15f);
            }
            else
            {
                row.change.text = $"▼ {change:0}%{tag}";
                row.change.color = new Color(0.7f, 0.15f, 0.1f);
            }
        }
    }

    protected override void BuildUI()
    {
        Canvas canvas = UIFactory.CreateCanvas(transform, "Notice Board Canvas", 25);
        Image dim = UIFactory.Panel("Dim", canvas.transform, Vector2.zero, Vector2.zero, new Color(0.02f, 0.03f, 0.05f, 0.55f));
        UIFactory.Stretch(dim.rectTransform);
        window = dim.gameObject;

        RectTransform paper = UISkin.WoodWindow(window.transform, Size, out Image frame);
        float top = paper.sizeDelta.y / 2f, right = paper.sizeDelta.x / 2f, left = -right;

        // หัวเรื่อง
        Text title = UIFactory.Label("Title", paper, "ป้ายประกาศหมู่บ้าน", 58, TextAnchor.MiddleLeft, new Vector2(700f, 76f), new Vector2(left + 40f + 350f, top - 50f), Ink, FontStyle.Bold);
        UISkin.Shadowed(title, new Color(1f, 0.97f, 0.88f, 0.9f), 2.5f);
        subtitle = UIFactory.Label("Subtitle", paper, "", 28, TextAnchor.MiddleLeft, new Vector2(700f, 40f), new Vector2(left + 40f + 350f, top - 104f), Ink);
        UISkin.CloseButton(paper, new Vector2(right - 52f, top - 52f), () => SetOpen(false));

        // ข่าววันนี้ (ม้วนกระดาษ)
        Vector2 newsPos = new Vector2(0f, top - 162f);
        float newsWidth = paper.sizeDelta.x - 110f;
        foreach (float side in new[] { -1f, 1f })
            UISkin.Sliced("Roll", paper, UISkin.Rounded(12), new Vector2(28f, 66f), newsPos + new Vector2(side * (newsWidth / 2f + 6f), 0f), UISkin.ParchmentDark * 0.9f);
        Image news = UISkin.Sliced("News", paper, UISkin.ParchmentSheet(8), new Vector2(newsWidth, 58f), newsPos, new Color(1.03f, 1f, 0.95f));
        UIFactory.Label("NewsTag", news.transform, "ข่าววันนี้", 28, TextAnchor.MiddleLeft, new Vector2(160f, 54f), new Vector2(-newsWidth / 2f + 24f + 80f, 0f), UISkin.TitleRed, FontStyle.Bold);
        headline = UIFactory.Label("Headline", news.transform, "", 26, TextAnchor.MiddleLeft, new Vector2(newsWidth - 230f, 54f), new Vector2(90f, 0f), Ink);

        // หัวตาราง
        float headerY = top - 228f;
        float colIcon = left + 114f, colName = left + 170f + 150f, colRarity = left + 520f + 150f, colPrice = left + 820f + 150f, colChange = left + 1070f + 100f;
        Color headerColor = Ink;
        UIFactory.Label("H_Name", paper, "ปลา", 26, TextAnchor.MiddleLeft, new Vector2(300f, 34f), new Vector2(colName, headerY), headerColor);
        UIFactory.Label("H_Rarity", paper, "ความหายาก", 26, TextAnchor.MiddleLeft, new Vector2(300f, 34f), new Vector2(colRarity, headerY), headerColor);
        UIFactory.Label("H_Price", paper, "ราคาวันนี้", 26, TextAnchor.MiddleLeft, new Vector2(300f, 34f), new Vector2(colPrice, headerY), headerColor);
        UIFactory.Label("H_Change", paper, "เทียบเมื่อวาน", 26, TextAnchor.MiddleCenter, new Vector2(200f, 34f), new Vector2(colChange, headerY), headerColor);

        // พื้นที่เลื่อนดูรายการปลา: เห็นทีละ 5 แถว
        float viewTop = headerY - 22f, viewBottom = -top + 76f;
        float viewHeight = viewTop - viewBottom;
        float rowWidth = paper.sizeDelta.x - 140f;
        pitch = viewHeight / VisibleRows;
        Image viewport = UIFactory.Panel("Viewport", paper, new Vector2(rowWidth, viewHeight), new Vector2(-20f, (viewTop + viewBottom) / 2f), new Color(1f, 1f, 1f, 0.001f));
        viewport.gameObject.AddComponent<RectMask2D>();
        content = UIFactory.Rect("Content", viewport.transform, new Vector2(rowWidth, pitch * MaxRows), Vector2.zero);
        content.anchorMin = content.anchorMax = content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;

        scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport.rectTransform;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = pitch * 0.5f;

        // แถบเลื่อนไม้ด้านขวา
        Image track = UISkin.Sliced("Scroll Track", paper, UISkin.Rounded(8), new Vector2(26f, viewHeight), new Vector2(rowWidth / 2f + 8f, (viewTop + viewBottom) / 2f), new Color(0.55f, 0.4f, 0.25f, 0.45f));
        RectTransform slide = UIFactory.Rect("Sliding Area", track.transform, Vector2.zero, Vector2.zero);
        UIFactory.Stretch(slide);
        Image handle = UISkin.Sliced("Handle", slide, UISkin.Wood(4, true), new Vector2(26f, 60f), Vector2.zero, Color.white);
        UIFactory.Stretch(handle.rectTransform);
        var scrollbar = track.gameObject.AddComponent<Scrollbar>();
        scrollbar.handleRect = handle.rectTransform;
        scrollbar.targetGraphic = handle;
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scroll.verticalScrollbar = scrollbar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

        for (int i = 0; i < MaxRows; i++)
        {
            var row = new Row();
            Image bg = UISkin.Sliced("Row " + i, content, UISkin.Rounded(10), new Vector2(rowWidth, pitch - 6f), Vector2.zero,
                i % 2 == 0 ? new Color(0.78f, 0.63f, 0.42f, 0.4f) : new Color(0.78f, 0.63f, 0.42f, 0.0f));
            RectTransform rt = bg.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -pitch * 0.5f - i * pitch);
            row.root = bg.gameObject;
            // ตำแหน่งคอลัมน์อ้างอิงกึ่งกลางกระดาษ (แถวกว้างเกือบเต็มกระดาษ เลื่อนซ้าย 20 ให้ตรงกับหัวตาราง)
            Transform t = bg.transform;
            Vector2 o = new Vector2(20f, 0f);
            row.icon = UIFactory.RawImage("Icon", t, new Vector2(150f, 84f), new Vector2(colIcon, 0f) + o);
            row.name = UIFactory.Label("Name", t, "", 34, TextAnchor.MiddleLeft, new Vector2(300f, 56f), new Vector2(colName, 0f) + o, Ink, FontStyle.Bold);
            row.rarity = UIFactory.Label("Rarity", t, "", 28, TextAnchor.MiddleLeft, new Vector2(300f, 56f), new Vector2(colRarity, 0f) + o, Ink);
            row.price = UIFactory.Label("Price", t, "", 32, TextAnchor.MiddleLeft, new Vector2(300f, 56f), new Vector2(colPrice, 0f) + o, Ink);
            row.change = UIFactory.Label("Change", t, "", 30, TextAnchor.MiddleCenter, new Vector2(220f, 56f), new Vector2(colChange, 0f) + o, Ink);
            rows.Add(row);
        }

        // แถบล่าง
        Image bar = UISkin.Sliced("Footer", paper, UISkin.Wood(12), new Vector2(620f, 56f), new Vector2(left + 24f + 310f, -top + 40f), Color.white);
        footer = UIFactory.Label("Text", bar.transform, "", 22, TextAnchor.MiddleCenter, new Vector2(600f, 50f), Vector2.zero, UISkin.Cream);
        UISkin.Shadowed(footer, new Color(0f, 0f, 0f, 0.5f));
        UIFactory.Label("Note", paper, "•  ตลาดรับซื้อตามราคานี้ × น้ำหนักปลา", 22, TextAnchor.MiddleLeft, new Vector2(500f, 40f), new Vector2(left + 24f + 620f + 20f + 250f, -top + 40f), Ink);

        UISkin.WoodButton("Close", frame.transform, "Esc / E ปิด", new Vector2(190f, 58f), new Vector2(Size.x / 2f - 130f, -Size.y / 2f + 10f), () => SetOpen(false), 24, true)
            .transform.SetAsLastSibling();
    }
}
