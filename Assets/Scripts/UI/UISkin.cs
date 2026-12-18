using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// สกิน UI แนวไม้ + กระดาษเก่า (cozy) ภาพทั้งหมดวาดใน Aseprite:
/// ไฟล์ต้นฉบับ Assets/Art/UI/Aseprite/*.aseprite  →  export เป็น PNG ที่ Assets/Resources/UI/
/// สคริปต์นี้แค่โหลดภาพและประกอบหน้าต่าง/ปุ่ม

public static class UISkin
{
    private static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
    private const string ArtFolder = "UI/";   // Assets/Resources/UI

    public static readonly Color WoodDark = new Color(0.27f, 0.16f, 0.09f);
    public static readonly Color WoodMid = new Color(0.45f, 0.28f, 0.16f);
    public static readonly Color WoodLight = new Color(0.62f, 0.41f, 0.24f);
    public static readonly Color Parchment = new Color(0.95f, 0.89f, 0.75f);
    public static readonly Color ParchmentDark = new Color(0.88f, 0.79f, 0.62f);
    public static readonly Color Ink = new Color(0.25f, 0.15f, 0.08f);
    public static readonly Color InkSoft = new Color(0.4f, 0.27f, 0.16f);
    public static readonly Color TitleRed = new Color(0.47f, 0.18f, 0.09f);
    public static readonly Color Cream = new Color(1f, 0.95f, 0.85f);

    // ------------------------------------------------------------------ Sprites (ภาพจาก Aseprite)

    /// สี่เหลี่ยมมุมมนสีขาว (ย้อมสีด้วย Image.color) ใช้แบบ Sliced
    public static Sprite Rounded(int radius) => radius > 10 ? Pixel("round_large", radius + 3) : Pixel("round_small", radius + 3);

    /// แผ่นไม้ลายไม้ ขอบเข้ม (light = ไม้สีอ่อน/ส้ม)
    public static Sprite Wood(int radius, bool light = false) => Pixel(light ? "wood_light" : "wood_dark", radius + 6);

    /// กระดาษเก่า ขอบไหม้
    public static Sprite ParchmentSheet(int radius) => Pixel("parchment", radius + 8);

    /// ปุ่มทาสีโทนเทา (ย้อมสีได้ เช่น ปุ่มขายสีเขียวหัวเป็ด)
    public static Sprite Painted(int radius) => Pixel("painted", radius + 4);

    public static Sprite Coin => Art("coin");
    /// เหรียญทองลายปลา (ใช้บน HUD)
    public static Sprite GoldCoin => Art("goldcoin");
    /// เหรียญทองลายปลาขนาดใหญ่ (โลโก้หน้า Title)
    public static Sprite GoldCoinLarge => Art("goldcoin_large");
    /// แสงฟุ้งกลมสีขาว ใช้ทำหิ่งห้อย/แสงเรือง
    public static Sprite Glow => Art("glow");
    /// ขอบจอมืด ยืดเต็มจอ
    public static Sprite Vignette => Art("vignette");
    /// ตะขอเบ็ดสีขาว (ย้อมสีได้)
    public static Sprite Hook => Art("hook");
    /// แม่กุญแจสีขาว
    public static Sprite Lock => Art("lock");
    /// ปลาประดับมุมกรอบ (โทนเทา ย้อมสีได้)
    public static Sprite FishOrnament => Art("fish_ornament");
    /// ไอคอนเหยื่อ: worm / shrimp / golden
    public static Sprite BaitIcon(string id) => Art("bait_" + (id == "worm" || id == "shrimp" ? id : "golden"));

    // ---- บทสนทนา NPC
    /// กล่องข้อความบทสนทนา (กรอบไม้ ขอบทองเหลือง กระดาษด้านใน)
    public static Sprite DialogueBox => Pixel("dialogue_box", 48);
    /// ป้ายชื่อไม้ตอกตะปู
    public static Sprite NamePlate => Pixel("name_plate", 24);
    /// พื้นปุ่มตัวเลือกในบทสนทนา
    public static Sprite ChoiceBg => Pixel("choice_bg", 24);
    /// ลูกศร "ถัดไป"
    public static Sprite NextArrow => Art("next_arrow");

    /// Image แบบ Sliced จากสไปรต์
    public static Image Sliced(string name, Transform parent, Sprite sprite, Vector2 size, Vector2 position, Color color)
    {
        Image img = UIFactory.Panel(name, parent, size, position, color);
        img.sprite = sprite;
        // ไม้กับกระดาษเป็นลายพิกเซล ให้ปูซ้ำ (Tiled) แทนการยืด จะได้ไม่เบลอ
        bool tiled = sprite.name.StartsWith("wood") || sprite.name.StartsWith("parchment") || sprite.name.StartsWith("dialogue");
        img.type = sprite.border.sqrMagnitude > 0f ? (tiled ? Image.Type.Tiled : Image.Type.Sliced) : Image.Type.Simple;
        return img;
    }

    /// ใส่เงาตัวอักษร
    public static T Shadowed<T>(T graphic, Color color, float distance = 2f) where T : Graphic
    {
        var s = graphic.gameObject.AddComponent<Shadow>();
        s.effectColor = color;
        s.effectDistance = new Vector2(distance, -distance);
        return graphic;
    }

    // ------------------------------------------------------------------ Window building blocks

    /// สีความหายากที่อ่านออกบนกระดาษ (เข้มขึ้น)
    public static Color RarityInk(FishRarity rarity) => Color.Lerp(FishRarityInfo.Color(rarity), Ink, rarity == FishRarity.Common ? 0.7f : 0.4f);

    /// สร้างหน้าต่างแบบกรอบไม้ + กระดาษ (เงา ปลาประดับมุม) ใต้ root
    /// คืนกระดาษด้านในสำหรับวางเนื้อหา (ขนาด size - 56)

    public static RectTransform WoodWindow(Transform root, Vector2 size, out Image frame)
    {
        Sliced("Shadow", root, Rounded(30), size + new Vector2(16f, 16f), new Vector2(8f, -12f), new Color(0f, 0f, 0f, 0.45f)).raycastTarget = false;
        frame = Sliced("Frame", root, Wood(30), size, Vector2.zero, Color.white);
        Image paper = Sliced("Paper", frame.transform, ParchmentSheet(16), size - new Vector2(56f, 56f), Vector2.zero, Color.white);
        foreach (float side in new[] { -1f, 1f })
        {
            foreach (float vert in new[] { -1f, 1f })
            {
                Image fish = Sliced("Fish Ornament", frame.transform, FishOrnament, new Vector2(110f, 55f),
                    new Vector2(side * (size.x / 2f - 38f), vert * (size.y / 2f - 22f)), new Color(0.72f, 0.52f, 0.32f));
                fish.rectTransform.localRotation = Quaternion.Euler(0f, side > 0f ? 0f : 180f, vert > 0f ? -35f : 35f);
                fish.raycastTarget = false;
            }
        }
        return paper.rectTransform;
    }

    /// ปุ่มไม้ (light = ไม้สีส้มอ่อน)
    public static Button WoodButton(string name, Transform parent, string text, Vector2 size, Vector2 position, UnityEngine.Events.UnityAction onClick, int fontSize, bool light)
        => MakeButton(name, parent, Wood(14, light), Color.white, text, size, position, onClick, fontSize);

    /// ปุ่มทาสี ย้อมด้วย color
    public static Button PaintedButton(string name, Transform parent, string text, Vector2 size, Vector2 position, Color color, UnityEngine.Events.UnityAction onClick, int fontSize)
        => MakeButton(name, parent, Painted(14), color, text, size, position, onClick, fontSize);

    private static Button MakeButton(string name, Transform parent, Sprite sprite, Color color, string text, Vector2 size, Vector2 position, UnityEngine.Events.UnityAction onClick, int fontSize)
    {
        Image bg = Sliced(name, parent, sprite, size, position, color);
        var button = bg.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;   // ย้อมสีเองตอน Refresh
        button.onClick.AddListener(onClick);
        bg.gameObject.AddComponent<ButtonPress>();

        Text label = UIFactory.Label("Text", bg.transform, text, fontSize, TextAnchor.MiddleCenter, size, Vector2.zero, Cream, FontStyle.Bold);
        UIFactory.Stretch(label.rectTransform);
        Shadowed(label, new Color(0.12f, 0.06f, 0.02f, 0.8f));
        return button;
    }

    /// ตั้งสถานะปุ่ม: กดไม่ได้จะกลายเป็นสีเทา
    public static void SetButton(Button button, bool interactable, Color tint)
    {
        button.interactable = interactable;
        button.targetGraphic.color = interactable ? tint : new Color(tint.r * 0.62f + 0.05f, tint.g * 0.6f + 0.05f, tint.b * 0.58f + 0.05f, tint.a);
    }

    /// ปุ่มปิดสี่เหลี่ยมไม้มีกากบาท
    public static Button CloseButton(Transform parent, Vector2 position, UnityEngine.Events.UnityAction onClick)
    {
        Button b = WoodButton("Close X", parent, "✕", new Vector2(66f, 66f), position, onClick, 34, true);
        return b;
    }

    /// คานไม้หัวคอลัมน์
    public static Text HeaderBar(Transform parent, string text, Vector2 size, Vector2 position, int fontSize = 28)
    {
        Image bar = Sliced("Header", parent, Wood(10), size, position, Color.white);
        Text label = UIFactory.Label("Text", bar.transform, text, fontSize, TextAnchor.MiddleLeft, size - new Vector2(40f, 0f), Vector2.zero, Cream, FontStyle.Bold);
        Shadowed(label, new Color(0f, 0f, 0f, 0.55f));
        return label;
    }

    /// แผงกระดาษมีขอบสีน้ำตาลอ่อน (การ์ด)
    public static Image Card(string name, Transform parent, Vector2 size, Vector2 position, out Transform inner)
    {
        Image border = Sliced(name, parent, Rounded(12), size + new Vector2(6f, 6f), position, new Color(0.68f, 0.52f, 0.34f));
        inner = Sliced("Inner", border.transform, ParchmentSheet(10), size, Vector2.zero, new Color(1f, 0.98f, 0.93f)).transform;
        return border;
    }

    /// กรอบไม้ใส่รูปปลา (คืน RawImage สำหรับไอคอน)
    public static RawImage PictureFrame(Transform parent, Vector2 size, Vector2 position)
    {
        Image frame = Sliced("PictureFrame", parent, Wood(12), size, position, Color.white);
        Sliced("PictureBg", frame.transform, ParchmentSheet(10), size - new Vector2(14f, 14f), Vector2.zero, new Color(0.93f, 0.86f, 0.72f));
        return UIFactory.RawImage("Picture", frame.transform, size - new Vector2(18f, 18f), Vector2.zero);
    }

    /// ข้อความ + ไอคอนเหรียญต่อท้าย
    public static Text CoinLabel(string name, Transform parent, int fontSize, Vector2 size, Vector2 position, out Image coin)
    {
        Text label = UIFactory.Label(name, parent, "", fontSize, TextAnchor.MiddleLeft, size, position, Ink);
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        coin = Sliced("Coin", label.transform, Coin, new Vector2(fontSize * 1.15f, fontSize * 1.15f), Vector2.zero, Color.white);
        coin.rectTransform.anchorMin = coin.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        coin.raycastTarget = false;
        return label;
    }

    /// วางไอคอนเหรียญต่อท้ายข้อความ (เรียกหลังเปลี่ยนข้อความ)
    public static void PlaceCoin(Text label, Image coin)
    {
        coin.gameObject.SetActive(!string.IsNullOrEmpty(label.text));
        coin.rectTransform.anchoredPosition = new Vector2(label.preferredWidth + coin.rectTransform.sizeDelta.x * 0.5f + 8f, 0f);
    }

    /// เอฟเฟกต์ปุ่ม: เมาส์ชี้ขยายเล็กน้อย กดแล้วยุบ
    public class ButtonPress : MonoBehaviour, UnityEngine.EventSystems.IPointerEnterHandler, UnityEngine.EventSystems.IPointerExitHandler,
        UnityEngine.EventSystems.IPointerDownHandler, UnityEngine.EventSystems.IPointerUpHandler
    {
        private Button button;
        private float target = 1f;

        private void Awake() => button = GetComponent<Button>();
        private void OnDisable() { target = 1f; transform.localScale = Vector3.one; }
        private void Update() => transform.localScale = Vector3.one * Mathf.MoveTowards(transform.localScale.x, target, Time.unscaledDeltaTime * 1.5f);

        public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData e) { if (button.interactable) target = 1.05f; }
        public void OnPointerExit(UnityEngine.EventSystems.PointerEventData e) => target = 1f;
        public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e) { if (button.interactable) target = 0.94f; }
        public void OnPointerUp(UnityEngine.EventSystems.PointerEventData e) => target = button.interactable ? 1.05f : 1f;
    }

    // ------------------------------------------------------------------ Loading

    /// โหลดภาพจาก Assets/Resources/UI (แก้ภาพได้ที่ Assets/Art/UI/Aseprite แล้ว export ทับ PNG)
    private static Sprite Art(string file) => Get(file, () =>
    {
        Sprite s = Resources.Load<Sprite>(ArtFolder + file);
        if (s == null) Debug.LogWarning($"[UISkin] ไม่พบภาพ UI: Resources/{ArtFolder}{file}.png");
        return s;
    });

    /// ภาพที่มีขอบ 9 ช่อง ขยายพิกเซลเป็นจำนวนเต็มเท่า ให้ขอบหนาประมาณ borderSize หน่วย UI
    private static Sprite Pixel(string file, float borderSize)
    {
        Sprite src = Art(file);
        if (src == null) return null;
        int scale = Mathf.Max(1, Mathf.RoundToInt(borderSize / Mathf.Max(1f, src.border.x)));
        if (scale == 1) return src;
        return Get(file + "@" + scale, () =>
        {
            Sprite s = Sprite.Create(src.texture, src.rect, new Vector2(0.5f, 0.5f), src.pixelsPerUnit / scale, 0, SpriteMeshType.FullRect, src.border);
            s.name = src.name;
            return s;
        });
    }

    private static Sprite Get(string key, Func<Sprite> make)
    {
        if (!cache.TryGetValue(key, out Sprite s) || s == null) cache[key] = s = make();
        return s;
    }
}
