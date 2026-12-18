using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// วัฏจักรกลางวัน-กลางคืนตามเวลาในเกม (วางไว้บน Directional Light):
/// - พระอาทิตย์ขึ้นทิศตะวันออก 06:00 ขึ้นสูงสุดตอนเที่ยง ตกทิศตะวันตก 18:00
/// - เช้า/เย็นแสงส้ม กลางคืนมืด มีแสงจันทร์สีฟ้าอ่อน ท้องฟ้า หมอก และแสงรอบข้างเปลี่ยนตาม
/// - กลางคืนเปิดไฟตะเกียงตามถนน (วัตถุชื่อ "Lamp" หรือขึ้นต้นด้วย "Lamp_") อัตโนมัติ

[RequireComponent(typeof(Light))]
public class SunCycle : MonoBehaviour
{
    [Tooltip("ทิศที่พระอาทิตย์อยู่ตอนเที่ยง (องศารอบแกน Y)")]
    [SerializeField] private float yaw = 135f;
    [SerializeField, Range(20f, 90f)] private float maxElevation = 62f;
    [SerializeField] private float sunIntensity = 1.45f;
    [SerializeField] private float moonIntensity = 0.28f;
    [SerializeField] private Color moonColor = new Color(0.62f, 0.72f, 1f);
    [SerializeField] private Color noonColor = new Color(1f, 0.96f, 0.88f);
    [SerializeField] private Color sunsetColor = new Color(1f, 0.55f, 0.3f);

    [Header("กลางคืน")]
    [SerializeField] private Color nightSky = new Color(0.07f, 0.09f, 0.17f);
    [SerializeField] private Color nightEquator = new Color(0.05f, 0.06f, 0.11f);
    [SerializeField] private Color nightGround = new Color(0.03f, 0.03f, 0.05f);
    [SerializeField] private Color nightFog = new Color(0.05f, 0.07f, 0.12f);
    [SerializeField] private Color sunsetFog = new Color(0.86f, 0.62f, 0.48f);

    private Light sun;
    private Material sky;
    private float skyExposure = 1.25f;
    private Color skyTint;
    private Color daySky, dayEquator, dayGround, dayFog;
    private float dayShadow;
    private readonly List<Light> lamps = new List<Light>();
    private bool lampsOn;

    /// ความสว่างกลางวัน 0 (กลางคืน) ถึง 1 (กลางวัน)
    public static float Daylight { get; private set; } = 1f;

    private void Awake()
    {
        sun = GetComponent<Light>();
        daySky = RenderSettings.ambientSkyColor;
        dayEquator = RenderSettings.ambientEquatorColor;
        dayGround = RenderSettings.ambientGroundColor;
        dayFog = RenderSettings.fogColor;
        dayShadow = sun.shadowStrength;

        // ใช้สำเนาของ skybox เพื่อไม่ให้ไฟล์วัสดุเปลี่ยนตาม
        if (RenderSettings.skybox != null)
        {
            sky = new Material(RenderSettings.skybox);
            RenderSettings.skybox = sky;
            if (sky.HasProperty("_Exposure")) skyExposure = sky.GetFloat("_Exposure");
            if (sky.HasProperty("_SkyTint")) skyTint = sky.GetColor("_SkyTint");
        }
        RenderSettings.sun = sun;
    }

    private void Start() => CreateLampLights();

    private void Update()
    {
        if (!GameState.Exists && !Application.isPlaying) return;
        float hour = GameState.Instance.Hour24;

        // มุมพระอาทิตย์: 06:00 = ขอบฟ้าตะวันออก, 12:00 = สูงสุด, 18:00 = ขอบฟ้าตะวันตก
        float angle = (hour - 6f) / 24f * Mathf.PI * 2f;
        float elevation = Mathf.Sin(angle) * maxElevation;               // ติดลบ = ใต้ขอบฟ้า
        float azimuth = yaw + Mathf.Cos(angle) * -90f;                   // ตะวันออก → ตะวันตก

        float day = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-7f, 8f, elevation));
        float horizon = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Abs(elevation) / 22f); // ใกล้ขอบฟ้า = แสงส้ม
        Daylight = day;

        if (day > 0.02f)
        {
            // พระอาทิตย์
            transform.rotation = Quaternion.Euler(Mathf.Max(elevation, 2f), azimuth, 0f);
            sun.color = Color.Lerp(noonColor, sunsetColor, horizon);
            sun.intensity = sunIntensity * day * Mathf.Lerp(1f, 0.7f, horizon);
        }
        else
        {
            // พระจันทร์ (ใช้ไฟดวงเดียวกัน หันจากอีกฝั่งของฟ้า)
            float moonElevation = Mathf.Clamp(-elevation, 15f, 55f);
            transform.rotation = Quaternion.Euler(moonElevation, azimuth + 180f, 0f);
            sun.color = moonColor;
            sun.intensity = moonIntensity;
        }
        sun.shadowStrength = Mathf.Lerp(0.45f, dayShadow, day);

        // ท้องฟ้า แสงรอบข้าง หมอก
        RenderSettings.ambientSkyColor = Color.Lerp(nightSky, daySky, day);
        RenderSettings.ambientEquatorColor = Color.Lerp(nightEquator, Color.Lerp(dayEquator, sunsetFog * 0.7f, horizon * 0.5f), day);
        RenderSettings.ambientGroundColor = Color.Lerp(nightGround, dayGround, day);
        RenderSettings.reflectionIntensity = Mathf.Lerp(0.08f, 0.45f, day);   // กลางคืนพื้นไม่สะท้อนฟ้ากลางวัน
        RenderSettings.fogColor = Color.Lerp(nightFog, Color.Lerp(dayFog, sunsetFog, horizon * 0.65f), day);
        if (sky != null)
        {
            if (sky.HasProperty("_Exposure")) sky.SetFloat("_Exposure", Mathf.Lerp(0.12f, skyExposure, day));
            if (sky.HasProperty("_SkyTint")) sky.SetColor("_SkyTint", Color.Lerp(new Color(0.2f, 0.25f, 0.45f), Color.Lerp(skyTint, new Color(0.75f, 0.5f, 0.45f), horizon * 0.6f), day));
        }

        // ไฟตะเกียงเปิดตอนพลบค่ำ
        bool wantLamps = day < 0.55f;
        if (wantLamps != lampsOn)
        {
            lampsOn = wantLamps;
            foreach (Light l in lamps) if (l != null) l.enabled = lampsOn;
        }
    }

    /// ใส่ไฟ Point Light ให้เสาตะเกียง (วัตถุชื่อ "Lamp") ที่ยังไม่มีไฟ
    private void CreateLampLights()
    {
        foreach (Transform t in FindObjectsByType<Transform>(FindObjectsInactive.Exclude))
        {
            if (t.name != "Lamp" && !t.name.StartsWith("Lamp_")) continue;   // เสาตะเกียงเก่า หรือ prefab โคมไฟ (Lamp_Street, Lamp_Lakeside, Lamp_Pier)
            Light existing = t.GetComponentInChildren<Light>();
            if (existing != null)
            {
                lamps.Add(existing);
                continue;
            }
            var go = new GameObject("Lamp Light");
            go.transform.SetParent(t, false);
            go.transform.localPosition = new Vector3(0f, 3.3f, 0f);
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.72f, 0.4f);
            light.range = 11f;
            light.intensity = 2.2f;
            light.shadows = LightShadows.None;
            light.renderMode = LightRenderMode.ForcePixel;
            lamps.Add(light);
        }
        lampsOn = true;
        Update();
    }
}
