using UnityEngine;

/// ข้อมูลจุดที่ทุ่นตกล่าสุด: ความลึกของน้ำตรงนั้น
/// น้ำลึกมีโอกาสได้ปลาหายาก (ระดับ Rare ขึ้นไป) มากกว่าน้ำตื้น — ออกเรือไปกลางทะเลสาบจึงคุ้มกว่าตกริมฝั่ง

public static class FishingSpot
{
    /// ความลึกของน้ำที่ทุ่นลอยอยู่ (เมตร) ติดลบ = ยังไม่รู้
    public static float Depth { get; private set; } = -1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Depth = -1f;

    /// วัดความลึกจากผิวน้ำลงไปถึงพื้น (Terrain) ที่ตำแหน่งนี้
    public static float Measure(Vector3 surface)
    {
        Terrain terrain = Terrain.activeTerrain;
        if (terrain == null) return 3f;
        float bottom = terrain.SampleHeight(surface) + terrain.transform.position.y;
        return Mathf.Max(0f, surface.y - bottom);
    }

    public static void SetDepth(float depth) => Depth = depth;

    /// ตัวคูณโอกาสปลาหายาก: น้ำตื้นกว่า 1.5 ม. ลดเหลือ x0.5, ลึก 5 ม. = x1, ลึก 11.5 ม. ขึ้นไป (กลางทะเลสาบ) = x3
    
    public static float RareMultiplier(float depth)
    {
        if (depth < 0f) return 1f;
        if (depth < 5f) return Mathf.Lerp(0.5f, 1f, Mathf.InverseLerp(1.5f, 5f, depth));
        return Mathf.Lerp(1f, 3f, Mathf.InverseLerp(5f, 11.5f, depth));
    }

    public static float CurrentRareMultiplier => RareMultiplier(Depth);

    /// คำบรรยายความลึกสำหรับผู้เล่น
    public static string Describe(float depth)
    {
        float m = RareMultiplier(depth);
        string zone = depth < 2f ? "น้ำตื้น" : depth < 5f ? "น้ำลึกปานกลาง" : depth < 9f ? "น้ำลึก" : "น้ำลึกมาก";
        return $"{zone} {depth:0.0} ม.  •  โอกาสปลาหายาก x{m:0.0}";
    }
}
