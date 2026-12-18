using UnityEngine;

/// ซ่อนและล็อกเมาส์ไว้กลางจอระหว่างเล่น (เลื่อนเมาส์ = หมุนกล้อง)
/// และคืนเมาส์ให้เมื่อมีหน้าต่างเปิด (พักเกม, กระเป๋า, ตลาด, ผลการจับปลา) หรืออยู่หน้า Title
/// สร้างตัวเองอัตโนมัติ ไม่ต้องใส่ในฉาก

public class CursorController : MonoBehaviour
{
    private bool? lastLocked;
    private PlayerMovement player;
    private float nextPlayerSearch;

    /// เมาส์ถูกล็อกอยู่ (อยู่ในโหมดควบคุมตัวละคร)
    public static bool IsLocked => Cursor.lockState == CursorLockMode.Locked;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (FindAnyObjectByType<CursorController>() != null) return;
        var go = new GameObject("Cursor Controller");
        DontDestroyOnLoad(go);
        go.AddComponent<CursorController>();
    }

    private void Update()
    {
        if (player == null && Time.unscaledTime >= nextPlayerSearch)
        {
            player = FindAnyObjectByType<PlayerMovement>();
            nextPlayerSearch = Time.unscaledTime + 1f;
        }

        bool gameplay = player != null && (player.isActiveAndEnabled || RideableBoat.Ridden != null)
                        && !PlayerInputGate.IsBlocked && !TitleScreen.IsShowing && !PauseMenu.IsOpen
                        && Application.isFocused;
        if (lastLocked == gameplay) return;
        lastLocked = gameplay;
        Cursor.lockState = gameplay ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !gameplay;
    }

    private void OnApplicationFocus(bool focus)
    {
        if (focus) lastLocked = null; // กลับมาโฟกัสแล้วตั้งค่าเมาส์ใหม่
    }

    private void OnDestroy()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
