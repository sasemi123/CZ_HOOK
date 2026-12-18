using System.Collections.Generic;
using UnityEngine;

/// คันเบ็ดแต่ละรุ่น (มีชิ้นเดียว ซื้อซ้ำไม่ได้) พร้อมค่าสถานะของตัวเอง:
/// - Cast: แรงเหวี่ยง (เหวี่ยงไกลขึ้น)
/// - Reel: ความเร็วกรอสาย (ดึงปลาเข้ามาเร็วขึ้น)
/// - Durability: ความทนของสาย (แรงตึงขึ้นช้าลง)
/// - Luck: โอกาสได้ปลาหายาก
/// - Lure: ปลากินเบ็ดเร็วขึ้น
/// ค่าทุกตัวเป็นตัวคูณ 1 = เท่าคันเริ่มต้น

public class Rod
{
    public string Id;
    public string Name;
    public string Description;
    public int Price;
    public float Cast = 1f;
    public float Reel = 1f;
    public float Durability = 1f;
    public float Luck = 1f;
    public float Lure = 1f;
    public Color BlankColor;   // สีคัน
    public Color TrimColor;    // สีด้าม/ข้อต่อ

    public const string StarterId = "rod_bamboo";

    public static readonly IReadOnlyList<Rod> All = new List<Rod>
    {
        new Rod { Id = StarterId, Name = "คันไม้ไผ่ของปู่", Price = 0,
            Description = "คันไม้ไผ่เก่าที่ได้มาตั้งแต่เด็ก ใช้ง่ายแต่ไม่มีอะไรพิเศษ",
            BlankColor = new Color(0.72f, 0.6f, 0.36f), TrimColor = new Color(0.35f, 0.24f, 0.14f) },
        new Rod { Id = "rod_willow", Name = "คันหลิวริมน้ำ", Price = 150, Reel = 1.15f, Lure = 1.1f,
            Description = "เหลาจากกิ่งหลิว เบาและกรอสายได้คล่องมือ",
            BlankColor = new Color(0.55f, 0.66f, 0.38f), TrimColor = new Color(0.3f, 0.36f, 0.2f) },
        new Rod { Id = "rod_fiber", Name = "คันไฟเบอร์ฟ้าคราม", Price = 400, Cast = 1.3f, Reel = 1.15f, Durability = 1.1f,
            Description = "คันไฟเบอร์กลาสยืดหยุ่น เหวี่ยงได้ไกลกว่าเดิมมาก",
            BlankColor = new Color(0.2f, 0.45f, 0.75f), TrimColor = new Color(0.12f, 0.14f, 0.2f) },
        new Rod { Id = "rod_carbon", Name = "คันคาร์บอนขนนก", Price = 900, Cast = 1.2f, Reel = 1.4f, Durability = 1.2f,
            Description = "เบาเหมือนขนนก กรอสายเร็วจนปลาตั้งตัวไม่ทัน",
            BlankColor = new Color(0.16f, 0.16f, 0.18f), TrimColor = new Color(0.85f, 0.25f, 0.2f) },
        new Rod { Id = "rod_river", Name = "คันนักล่าแม่น้ำ", Price = 1600, Reel = 1.2f, Durability = 1.25f, Luck = 1.4f, Lure = 1.25f,
            Description = "คันคู่ใจนักตกปลารุ่นเก๋า ปลาชอบมาวนเวียนแถวทุ่น",
            BlankColor = new Color(0.25f, 0.42f, 0.3f), TrimColor = new Color(0.75f, 0.6f, 0.3f) },
        new Rod { Id = "rod_steel", Name = "คันเหล็กกล้าภูผา", Price = 2600, Cast = 1.15f, Reel = 1.1f, Durability = 1.8f,
            Description = "แข็งแรงที่สุดในร้าน สายแทบไม่ขาดแม้เจอปลายักษ์",
            BlankColor = new Color(0.55f, 0.58f, 0.62f), TrimColor = new Color(0.2f, 0.22f, 0.26f) },
        new Rod { Id = "rod_gold", Name = "คันทองคำนำโชค", Price = 5000, Cast = 1.2f, Reel = 1.25f, Durability = 1.3f, Luck = 2.2f, Lure = 1.3f,
            Description = "ชุบทองทั้งคัน ว่ากันว่าเรียกปลาหายากได้",
            BlankColor = new Color(0.95f, 0.75f, 0.25f), TrimColor = new Color(0.55f, 0.35f, 0.1f) },
        new Rod { Id = "rod_legend", Name = "คันตำนานแห่งทะเลสาบ", Price = 12000, Cast = 1.5f, Reel = 1.6f, Durability = 2f, Luck = 2.8f, Lure = 1.6f,
            Description = "คันเบ็ดในตำนาน มีเพียงคันเดียวในโลก",
            BlankColor = new Color(0.45f, 0.3f, 0.75f), TrimColor = new Color(0.95f, 0.85f, 0.45f) },
    };

    public static Rod Get(string id)
    {
        foreach (Rod r in All)
            if (r.Id == id) return r;
        return null;
    }

    /// คันที่ผู้เล่นใช้อยู่ตอนนี้ (ใช้คำนวณการตกปลา)
    public static Rod Current => GameState.Exists ? GameState.Instance.EquippedRod : Get(StarterId);

    /// ชื่อค่าสถานะ + ค่า (ใช้แสดงผล)
    public (string label, float value)[] Stats => new[]
    {
        ("แรงเหวี่ยง", Cast), ("ความเร็วกรอ", Reel), ("ความทนสาย", Durability), ("ดวงปลาหายาก", Luck), ("ล่อปลา", Lure),
    };
}
