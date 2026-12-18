using System;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;

/// ตั้งค่าประสิทธิภาพตอนเริ่มเกม: ปิด VSync และปลดล็อกเฟรมเรต (เป้าหมาย 240 FPS)
/// และแสดงตัวนับ FPS / draw call กด F3 (สร้างตัวเองอัตโนมัติ ไม่ต้องใส่ในฉาก)

public class PerformanceSettings : MonoBehaviour
{
    public const int TargetFps = 240;

    public static float AverageFps { get; private set; }
    public static long Batches { get; private set; }
    public static long SetPassCalls { get; private set; }
    public static long Triangles { get; private set; }
    public static long ShadowCasters { get; private set; }

    private ProfilerRecorder batches, setPass, triangles, shadowCasters, cpuMain, cpuRender, gpu;
    public static float CpuMainMs { get; private set; }
    public static float CpuRenderMs { get; private set; }
    public static float GpuMs { get; private set; }
    private bool show;
    private float accum;
    private int frames;
    private GUIStyle style;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = TargetFps;
        var go = new GameObject("Performance Settings");
        DontDestroyOnLoad(go);
        go.AddComponent<PerformanceSettings>();
    }

    private void OnEnable()
    {
        batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
        setPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
        triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
        shadowCasters = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Shadow Casters Count");
        cpuMain = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "CPU Main Thread Frame Time");
        cpuRender = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "CPU Render Thread Frame Time");
        gpu = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "GPU Frame Time");
    }

    private void OnDisable()
    {
        batches.Dispose();
        setPass.Dispose();
        triangles.Dispose();
        shadowCasters.Dispose();
        cpuMain.Dispose();
        cpuRender.Dispose();
        gpu.Dispose();
    }

    private void Update()
    {
        accum += Time.unscaledDeltaTime;
        frames++;
        if (accum >= 0.5f)
        {
            AverageFps = frames / accum;
            accum = 0f;
            frames = 0;
            Batches = batches.LastValue;
            SetPassCalls = setPass.LastValue;
            Triangles = triangles.LastValue;
            ShadowCasters = shadowCasters.LastValue;
            CpuMainMs = cpuMain.LastValue * 1e-6f;
            CpuRenderMs = cpuRender.LastValue * 1e-6f;
            GpuMs = gpu.LastValue * 1e-6f;
        }
        if (Keyboard.current != null && Keyboard.current.f3Key.wasPressedThisFrame) show = !show;
        if (IsBenchmark) RunBenchmark();
    }

    // ------------------------------------------------------------------ Benchmark
    // เปิดเกมด้วย -benchmark: ข้ามหน้า Title วัด FPS เฉลี่ยวินาทีที่ 5-15 เขียนลง Player.log แล้วปิดเกม

    public static bool IsBenchmark => Array.IndexOf(Environment.GetCommandLineArgs(), "-benchmark") >= 0;
    private float benchTime;
    private int benchFrames;
    private float benchWorst;

    private void RunBenchmark()
    {
        float t = Time.realtimeSinceStartup;
        if (t < 5f) return;
        benchTime += Time.unscaledDeltaTime;
        benchFrames++;
        benchWorst = Mathf.Max(benchWorst, Time.unscaledDeltaTime);
        if (t < 15f) return;
        Debug.Log($"[Benchmark] avgFps={benchFrames / benchTime:F1} worstMs={benchWorst * 1000f:F1} cpuMs={CpuMainMs:F2} gpuMs={GpuMs:F2} tris={Triangles} setpass={SetPassCalls} res={Screen.width}x{Screen.height}");
        Application.Quit();
        enabled = false;
    }

    private void OnGUI()
    {
        if (!show) return;
        style ??= new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold };
        GUI.color = AverageFps >= 120f ? new Color(0.6f, 1f, 0.6f) : AverageFps >= 60f ? Color.yellow : new Color(1f, 0.5f, 0.45f);
        GUI.Label(new Rect(Screen.width - 420f, 10f, 410f, 130f),
            $"FPS {AverageFps:F0}  ({1000f / Mathf.Max(1f, AverageFps):F1} ms)\nBatches {Batches}  SetPass {SetPassCalls}\nTris {Triangles / 1000}k  Shadow casters {ShadowCasters}", style);
    }
}
