using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// หน้าต่างร้านคันเบ็ด (คุยกับลุงสมศักดิ์): คันเบ็ด 8 รุ่น แต่ละรุ่นมีชิ้นเดียว ซื้อซ้ำไม่ได้
/// แสดงค่าสถานะเป็นแถบ ซื้อแล้วใช้ทันที และสลับคันที่มีอยู่ได้

public class RodShopUI : GameWindow
{
    public static RodShopUI Instance { get; private set; }

    private static readonly Vector2 Size = new Vector2(1560f, 940f);
    private const float MaxStat = 2.8f;

    private Text titleText, coinsText, bannerText;
    private readonly List<Card> cards = new List<Card>();
    private VendorNPC vendor;

    private class Card
    {
        public Rod rod;
        public Image border;
        public Text price;
        public Image coin;
        public Button action;
        public Text actionLabel;
        public GameObject ownedTag;
    }

    public static RodShopUI GetOrCreate()
    {
        if (Instance == null) new GameObject("Rod Shop UI").AddComponent<RodShopUI>();
        return Instance;
    }

    protected override void Awake()
    {
        Instance = this;
        base.Awake();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void Open(VendorNPC from)
    {
        vendor = from;
        titleText.text = from != null ? $"ร้านคันเบ็ดของ{from.NpcName}" : "ร้านคันเบ็ด";
        SetOpen(true);
    }

    protected override void Refresh()
    {
        GameState state = GameState.Instance;
        Rod current = state.EquippedRod;
        coinsText.text = $"เหรียญของคุณ  <b>{state.Coins:N0}</b>";
        bannerText.text = $"กำลังใช้: <b>{current.Name}</b>  •  คันเบ็ดทุกรุ่นมีชิ้นเดียว ซื้อซ้ำไม่ได้  •  ซื้อแล้วใช้ทันที";

        foreach (Card c in cards)
        {
            bool owned = state.OwnsRod(c.rod.Id);
            bool equipped = current == c.rod;
            c.ownedTag.SetActive(owned);
            c.price.gameObject.SetActive(!owned);
            if (!owned)
            {
                c.price.text = $"{c.rod.Price:N0} เหรียญ";
                UISkin.PlaceCoin(c.price, c.coin);
            }

            if (equipped)
            {
                UISkin.SetButton(c.action, false, new Color(0.72f, 0.95f, 0.6f));
                c.actionLabel.text = "กำลังใช้";
            }
            else if (owned)
            {
                UISkin.SetButton(c.action, true, Color.white);
                c.actionLabel.text = "ใช้คันนี้";
            }
            else
            {
                UISkin.SetButton(c.action, state.Coins >= c.rod.Price, Color.white);
                c.actionLabel.text = state.Coins >= c.rod.Price ? "ซื้อ" : "เงินไม่พอ";
            }
            c.border.color = equipped ? new Color(0.85f, 0.62f, 0.18f) : new Color(0.68f, 0.52f, 0.34f);
        }
    }

    private void OnAction(Rod rod)
    {
        GameState state = GameState.Instance;
        if (state.OwnsRod(rod.Id))
        {
            state.EquipRod(rod.Id);
            if (vendor != null) vendor.Say($"{rod.Name} เหมาะกับเธอดีนะ");
        }
        else if (state.BuyRod(rod))
        {
            if (vendor != null) vendor.Say($"ได้{rod.Name}ไปแล้ว ดูแลมันดีๆ ล่ะ!");
            if (GameHUD.Instance != null) GameHUD.Instance.ShowToast($"ซื้อ{rod.Name} ราคา {rod.Price:N0} เหรียญ", new Color(1f, 0.9f, 0.55f));
        }
        else if (vendor != null) vendor.Say("เงินยังไม่พอนะ ไปตกปลามาขายก่อน");
        Refresh();
    }

    // ------------------------------------------------------------------ Build

    protected override void BuildUI()
    {
        Canvas canvas = UIFactory.CreateCanvas(transform, "Rod Shop Canvas", 25);
        Image dim = UIFactory.Panel("Dim", canvas.transform, Vector2.zero, Vector2.zero, new Color(0.02f, 0.03f, 0.05f, 0.55f));
        UIFactory.Stretch(dim.rectTransform);
        window = dim.gameObject;

        RectTransform paper = UISkin.WoodWindow(window.transform, Size, out Image frame);
        float top = paper.sizeDelta.y / 2f, right = paper.sizeDelta.x / 2f;

        titleText = UIFactory.Label("Title", paper, "ร้านคันเบ็ด", 56, TextAnchor.MiddleLeft, new Vector2(760f, 80f), new Vector2(-right + 40f + 380f, top - 52f), UISkin.TitleRed, FontStyle.Bold);
        UISkin.Shadowed(titleText, new Color(1f, 0.97f, 0.88f, 0.9f), 2.5f);

        Image plaque = UISkin.Sliced("Coins", paper, UISkin.Wood(22), new Vector2(370f, 70f), new Vector2(right - 120f - 185f, top - 52f), Color.white);
        coinsText = UIFactory.Label("Text", plaque.transform, "", 28, TextAnchor.MiddleRight, new Vector2(280f, 60f), new Vector2(-26f, 0f), UISkin.Cream);
        UISkin.Shadowed(coinsText, new Color(0f, 0f, 0f, 0.5f));
        UISkin.Sliced("CoinIcon", plaque.transform, UISkin.Coin, new Vector2(42f, 42f), new Vector2(148f, 0f), Color.white);
        UISkin.CloseButton(paper, new Vector2(right - 52f, top - 52f), () => SetOpen(false));

        Vector2 bannerPos = new Vector2(0f, top - 120f);
        foreach (float side in new[] { -1f, 1f })
            UISkin.Sliced("Roll", paper, UISkin.Rounded(12), new Vector2(28f, 56f), bannerPos + new Vector2(side * 600f, 0f), UISkin.ParchmentDark * 0.9f);
        Image banner = UISkin.Sliced("Banner", paper, UISkin.ParchmentSheet(8), new Vector2(1190f, 46f), bannerPos, Color.white);
        bannerText = UIFactory.Label("Text", banner.transform, "", 22, TextAnchor.MiddleCenter, new Vector2(1170f, 44f), Vector2.zero, UISkin.Ink);

        Vector2 cardSize = new Vector2(712f, 168f);
        for (int i = 0; i < Rod.All.Count; i++)
        {
            int col = i % 2, row = i / 2;
            Vector2 pos = new Vector2((col == 0 ? -1f : 1f) * (cardSize.x / 2f + 12f), top - 250f - row * (cardSize.y + 14f));
            cards.Add(BuildCard(paper, Rod.All[i], cardSize, pos));
        }

        UISkin.WoodButton("Close", frame.transform, "Esc / E ปิด", new Vector2(190f, 58f), new Vector2(Size.x / 2f - 130f, -Size.y / 2f + 10f), () => SetOpen(false), 24, true)
            .transform.SetAsLastSibling();
    }

    private Card BuildCard(Transform parent, Rod rod, Vector2 size, Vector2 position)
    {
        var card = new Card { rod = rod };
        card.border = UISkin.Card("Rod " + rod.Id, parent, size, position, out Transform t);
        float left = -size.x / 2f, right = size.x / 2f;

        // ภาพคันเบ็ด (เรนเดอร์จากโมเดลใน Blender: Resources/UI/Rods/<id>.png)
        Image frame = UISkin.Sliced("IconFrame", t, UISkin.Wood(12), new Vector2(120f, 148f), new Vector2(left + 72f, 0f), Color.white);
        UISkin.Sliced("IconBg", frame.transform, UISkin.ParchmentSheet(8), new Vector2(104f, 132f), Vector2.zero, new Color(0.9f, 0.84f, 0.7f));
        Sprite icon = Resources.Load<Sprite>("UI/Rods/" + rod.Id);
        if (icon != null)
        {
            Image pic = UIFactory.Rect("Rod", frame.transform, new Vector2(104f, 128f), Vector2.zero).gameObject.AddComponent<Image>();
            pic.sprite = icon;
            pic.preserveAspect = true;
            pic.raycastTarget = false;
        }

        float textX = left + 148f;
        UIFactory.Label("Name", t, rod.Name, 30, TextAnchor.MiddleLeft, new Vector2(360f, 40f), new Vector2(textX + 180f, 58f), UISkin.Ink, FontStyle.Bold);
        UIFactory.Label("Desc", t, rod.Description, 16, TextAnchor.MiddleLeft, new Vector2(360f, 24f), new Vector2(textX + 180f, 28f), UISkin.InkSoft).horizontalOverflow = HorizontalWrapMode.Wrap;

        // ค่าสถานะ 5 อย่าง
        var stats = rod.Stats;
        for (int i = 0; i < stats.Length; i++)
        {
            int row = i;
            float x = textX, y = 4f - row * 18f;
            UIFactory.Label("Stat", t, stats[i].label, 15, TextAnchor.MiddleLeft, new Vector2(110f, 18f), new Vector2(x + 55f, y), UISkin.Ink);
            Image bar = UISkin.Sliced("Bar", t, UISkin.Rounded(5), new Vector2(160f, 10f), new Vector2(x + 114f + 80f, y), new Color(0.42f, 0.3f, 0.18f, 0.35f));
            float fill = Mathf.Clamp01(stats[i].value / MaxStat);
            Image f = UISkin.Sliced("Fill", bar.transform, UISkin.Rounded(5), new Vector2(160f * fill, 10f), new Vector2(-80f + 80f * fill, 0f), Color.Lerp(new Color(0.85f, 0.65f, 0.3f), new Color(0.35f, 0.62f, 0.25f), fill));
            f.raycastTarget = false;
        }

        // ราคา + ปุ่ม
        card.price = UISkin.CoinLabel("Price", t, 24, new Vector2(190f, 36f), new Vector2(right - 100f - 20f, 44f), out card.coin);
        card.price.fontStyle = FontStyle.Bold;
        card.price.alignment = TextAnchor.MiddleLeft;
        Image tag = UISkin.Sliced("Owned", t, UISkin.Rounded(10), new Vector2(150f, 34f), new Vector2(right - 95f, 44f), new Color(0.35f, 0.55f, 0.3f));
        UIFactory.Label("Text", tag.transform, "มีแล้ว", 20, TextAnchor.MiddleCenter, new Vector2(150f, 34f), Vector2.zero, UISkin.Cream, FontStyle.Bold);
        card.ownedTag = tag.gameObject;
        card.action = UISkin.WoodButton("Action", t, "ซื้อ", new Vector2(170f, 60f), new Vector2(right - 95f, -30f), () => OnAction(rod), 24, true);
        card.actionLabel = card.action.GetComponentInChildren<Text>();
        return card;
    }
}
