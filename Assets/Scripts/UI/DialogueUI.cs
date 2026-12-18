using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// หน้าบทสนทนากับ NPC:
/// - กล้องค่อยๆ ซูมเข้าไปอยู่ข้างไหล่ผู้เล่น มองหน้า NPC (มุมมองบุคคลที่ 3) แล้วกลับที่เดิมเมื่อจบ
/// - กล่องข้อความกรอบไม้ + ป้ายชื่อ (ภาพจาก Aseprite: dialogue_box, name_plate, choice_bg, next_arrow)
/// - ตัวอักษรค่อยๆ ขึ้น (กด E / Space / คลิก เพื่อข้ามหรือไปต่อ) แล้วเลือก: เปิดร้าน / คุยเล่น / ลาก่อน
/// - Esc จบบทสนทนาทันที

public class DialogueUI : MonoBehaviour
{
    private const float CharsPerSecond = 40f;
    private const float CameraBlendTime = 0.65f;
    private static readonly Vector2 BoxSize = new Vector2(1500f, 250f);
    private static readonly Vector2 ChoiceSize = new Vector2(480f, 68f);

    public static DialogueUI Instance { get; private set; }
    public static bool IsActive => Instance != null && Instance.active;

    // UI
    private GameObject root;
    private CanvasGroup group;
    private RectTransform box;
    private Text nameText, bodyText;
    private RectTransform arrow;
    private readonly List<Choice> choices = new List<Choice>();

    // สถานะ
    private VendorNPC npc;
    private Transform player;
    private bool active, cancelled;
    private int beganFrame;
    private int selected, picked = -1;
    private float showAlpha;

    // กล้อง
    private Camera cam;
    private ThirdPersonCamera orbit;
    private Vector3 savedPos;
    private Quaternion savedRot;
    private float camBlend;
    private Canvas[] hudCanvases;

    private class Choice
    {
        public Button button;
        public Image bg;
        public Text label;
        public RectTransform marker;
    }

    public static DialogueUI GetOrCreate()
    {
        if (Instance == null) new GameObject("Dialogue UI").AddComponent<DialogueUI>();
        return Instance;
    }

    private void Awake()
    {
        Instance = this;
        UIFactory.EnsureEventSystem();
        BuildUI();
        root.SetActive(false);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // ------------------------------------------------------------------ Flow

    public void Begin(VendorNPC who, Transform talker)
    {
        if (active || who == null || talker == null) return;
        npc = who;
        player = talker;
        active = true;
        cancelled = false;
        beganFrame = Time.frameCount;

        PlayerInputGate.MovementLocked = true;

        if (cam == null)   // ถ้ากล้องยังย้อนกลับไม่เสร็จ (ยังบล็อกอยู่) ใช้ตำแหน่งเดิมที่จำไว้
        {
            PlayerInputGate.Block();
            cam = Camera.main;
            if (cam != null)
            {
                orbit = cam.GetComponent<ThirdPersonCamera>();
                savedPos = cam.transform.position;
                savedRot = cam.transform.rotation;
                if (orbit != null) orbit.enabled = false;
            }
        }

        SetHud(false);
        npc.BeginDialogue(player);
        StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        root.SetActive(true);
        nameText.text = npc.NpcName;
        bodyText.text = "";
        ShowChoices(null);

        yield return Say(npc.RandomGreeting());
        while (!cancelled)
        {
            yield return Choose(npc.ShopChoice, "คุยเล่น", "ลาก่อน");
            if (cancelled) break;

            if (picked == 1)
            {
                yield return Say(npc.NextChatter());
                continue;
            }

            if (picked == 0)
            {
                // ซ่อนกล่องข้อความระหว่างเปิดร้าน (กล้องยังจับหน้าพ่อค้าอยู่) แล้วกลับมาคุยต่อเมื่อปิดร้าน
                showAlpha = 0f;
                npc.SetTalking(false);
                GameWindow window = npc.OpenShop();
                yield return null;
                while (window != null && window.IsOpen) yield return null;
                if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) break;
                cancelled = false;
            }

            yield return Say(npc.RandomFarewell());
            break;
        }
        End();
    }

    private void End()
    {
        active = false;
        showAlpha = 0f;
        ShowChoices(null);
        if (npc != null) npc.EndDialogue();
        SetHud(true);
        // ปลดล็อกการเดิน/เมาส์ตอนกล้องกลับถึงที่เดิม (ใน LateUpdate)
    }

    private IEnumerator Say(string line)
    {
        if (string.IsNullOrEmpty(line) || cancelled) yield break;
        showAlpha = 1f;
        ShowChoices(null);
        arrow.gameObject.SetActive(false);
        npc.SetTalking(true);

        float shown = 0f;
        while (shown < line.Length && !cancelled)
        {
            yield return null;
            if (AdvancePressed()) break;
            shown += Time.deltaTime * CharsPerSecond;
            bodyText.text = line.Substring(0, Mathf.Min(line.Length, Mathf.FloorToInt(shown)));
        }
        bodyText.text = line;
        npc.SetTalking(false);
        if (cancelled) yield break;

        arrow.gameObject.SetActive(true);
        do yield return null; while (!AdvancePressed() && !cancelled);
        arrow.gameObject.SetActive(false);
    }

    private IEnumerator Choose(params string[] options)
    {
        picked = -1;
        selected = 0;
        ShowChoices(options);
        yield return null;
        while (picked < 0 && !cancelled)
        {
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) picked = 0;
                else if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) picked = 1;
                else if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) picked = 2;
                else if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) selected = (selected + options.Length - 1) % options.Length;
                else if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) selected = (selected + 1) % options.Length;
                else if (kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame) picked = selected;
            }
            UpdateChoiceLook();
            if (picked < 0) yield return null;
        }
        ShowChoices(null);
    }

    private bool AdvancePressed()
    {
        if (Time.frameCount == beganFrame) return false;
        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;
        return (kb != null && (kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
               || (mouse != null && mouse.leftButton.wasPressedThisFrame);
    }

    private void Update()
    {
        if (!active) return;
        Keyboard kb = Keyboard.current;
        bool shopOpen = showAlpha <= 0f;
        if (kb != null && kb.escapeKey.wasPressedThisFrame && !shopOpen) cancelled = true;

        // กล่องข้อความค่อยๆ ปรากฏ/หาย และลูกศรเด้งขึ้นลง
        group.alpha = Mathf.MoveTowards(group.alpha, showAlpha, Time.unscaledDeltaTime * 5f);
        box.anchoredPosition = new Vector2(0f, 36f - (1f - group.alpha) * 30f);
        arrow.anchoredPosition = new Vector2(BoxSize.x / 2f - 64f, -BoxSize.y / 2f + 52f + Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)) * 8f);
    }

    // ------------------------------------------------------------------ Camera

    private void LateUpdate()
    {
        if (!active && group.alpha > 0f)
        {
            group.alpha = Mathf.MoveTowards(group.alpha, 0f, Time.unscaledDeltaTime * 5f);
            if (group.alpha <= 0f) root.SetActive(false);
        }
        if (cam == null) return;

        float dt = Time.unscaledDeltaTime;
        camBlend = Mathf.MoveTowards(camBlend, active ? 1f : 0f, dt / CameraBlendTime);

        if (!active && camBlend <= 0f)
        {
            cam.transform.SetPositionAndRotation(savedPos, savedRot);
            if (orbit != null) orbit.enabled = true;
            cam = null;
            PlayerInputGate.MovementLocked = false;
            PlayerInputGate.Unblock();
            return;
        }

        // ผู้เล่นหันหน้าเข้าหา NPC
        if (active && player != null && npc != null)
        {
            Vector3 to = Vector3.ProjectOnPlane(npc.transform.position - player.position, Vector3.up);
            if (to.sqrMagnitude > 0.01f)
                player.rotation = Quaternion.RotateTowards(player.rotation, Quaternion.LookRotation(to, Vector3.up), 400f * dt);
        }

        if (npc == null || player == null) return;
        ShotPose(out Vector3 pos, out Quaternion rot);
        float k = Mathf.SmoothStep(0f, 1f, camBlend);
        cam.transform.SetPositionAndRotation(Vector3.Lerp(savedPos, pos, k), Quaternion.Slerp(savedRot, rot, k));
    }

    /// กล้องข้างไหล่ขวาของผู้เล่น มองหน้า NPC
    private void ShotPose(out Vector3 pos, out Quaternion rot)
    {
        Vector3 me = player.position;
        Vector3 face = npc.FacePoint;
        Vector3 dir = Vector3.ProjectOnPlane(face - me, Vector3.up);
        dir = dir.sqrMagnitude > 0.01f ? dir.normalized : -npc.transform.forward;
        Vector3 right = Vector3.Cross(Vector3.up, dir);

        Vector3 head = me + Vector3.up * 1.6f;
        Vector3 shoulder = me + Vector3.up * 1.92f + right * 1.0f - dir * 1.05f;
        Vector3 offset = shoulder - head;
        foreach (RaycastHit hit in Physics.SphereCastAll(head, 0.18f, offset.normalized, offset.magnitude, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform.IsChildOf(player) || hit.transform.IsChildOf(npc.transform)) continue;
            shoulder = head + offset.normalized * Mathf.Min((shoulder - head).magnitude, Mathf.Max(0.3f, hit.distance - 0.05f));
        }

        Vector3 look = Vector3.Lerp(head, face, 0.86f) + Vector3.down * 0.1f;
        pos = shoulder;
        rot = Quaternion.LookRotation(look - shoulder, Vector3.up);
    }

    private void SetHud(bool visible)
    {
        if (hudCanvases == null || hudCanvases.Length == 0)
        {
            GameHUD hud = FindAnyObjectByType<GameHUD>();
            // วัตถุ Game UI มีหลายหน้าต่างอยู่ด้วยกัน (ตลาด ป้ายประกาศ) ซ่อนเฉพาะแคนวาส HUD
            hudCanvases = hud != null
                ? System.Array.FindAll(hud.GetComponentsInChildren<Canvas>(true), c => c.name == "HUD Canvas")
                : new Canvas[0];
        }
        foreach (Canvas c in hudCanvases) if (c != null) c.enabled = visible;
    }

    // ------------------------------------------------------------------ UI

    private void ShowChoices(string[] options)
    {
        for (int i = 0; i < choices.Count; i++)
        {
            bool on = options != null && i < options.Length;
            choices[i].button.gameObject.SetActive(on);
            if (on) choices[i].label.text = $"{i + 1}.  {options[i]}";
        }
        if (options != null) UpdateChoiceLook();
    }

    private void UpdateChoiceLook()
    {
        for (int i = 0; i < choices.Count; i++)
        {
            bool sel = i == selected;
            Choice c = choices[i];
            c.bg.color = sel ? Color.white : new Color(0.86f, 0.82f, 0.74f);
            c.marker.gameObject.SetActive(sel);
            float s = Mathf.MoveTowards(c.button.transform.localScale.x, sel ? 1.04f : 1f, Time.unscaledDeltaTime * 1.5f);
            c.button.transform.localScale = Vector3.one * s;
        }
    }

    private void BuildUI()
    {
        Canvas canvas = UIFactory.CreateCanvas(transform, "Dialogue Canvas", 22);
        root = canvas.gameObject;
        group = root.AddComponent<CanvasGroup>();
        group.alpha = 0f;

        // กล่องข้อความชิดล่างจอ
        Image boxImg = UISkin.Sliced("Dialogue Box", canvas.transform, UISkin.DialogueBox, BoxSize, Vector2.zero, Color.white);
        box = boxImg.rectTransform;
        box.anchorMin = box.anchorMax = new Vector2(0.5f, 0f);
        box.pivot = new Vector2(0.5f, 0f);
        box.anchoredPosition = new Vector2(0f, 36f);
        UISkin.Sliced("Shadow", box, UISkin.Rounded(24), BoxSize + new Vector2(10f, 10f), new Vector2(6f, -8f), new Color(0f, 0f, 0f, 0.35f))
            .transform.SetAsFirstSibling();

        // ป้ายชื่อ
        Image plate = UISkin.Sliced("Name Plate", box, UISkin.NamePlate, new Vector2(360f, 76f), new Vector2(-BoxSize.x / 2f + 220f, BoxSize.y / 2f + 10f), Color.white);
        nameText = UIFactory.Label("Name", plate.transform, "", 34, TextAnchor.MiddleCenter, new Vector2(320f, 64f), new Vector2(0f, 2f), UISkin.Cream, FontStyle.Bold);
        UISkin.Shadowed(nameText, new Color(0.2f, 0.1f, 0.03f, 0.85f));

        // ข้อความ
        bodyText = UIFactory.Label("Text", box, "", 36, TextAnchor.UpperLeft, new Vector2(BoxSize.x - 150f, BoxSize.y - 92f), new Vector2(0f, -10f), UISkin.Ink);
        bodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
        bodyText.lineSpacing = 1.15f;

        Text hint = UIFactory.Label("Hint", box, "E / Space ถัดไป   ·   Esc จบบทสนทนา", 20, TextAnchor.MiddleRight, new Vector2(600f, 28f),
            new Vector2(BoxSize.x / 2f - 420f, -BoxSize.y / 2f + 34f), new Color(UISkin.InkSoft.r, UISkin.InkSoft.g, UISkin.InkSoft.b, 0.75f));
        hint.raycastTarget = false;

        Image arrowImg = UISkin.Sliced("Next", box, UISkin.NextArrow, new Vector2(44f, 32f), Vector2.zero, Color.white);
        arrowImg.raycastTarget = false;
        arrow = arrowImg.rectTransform;

        // ตัวเลือก (เรียงขึ้นด้านบนขวาของกล่อง)
        for (int i = 0; i < 3; i++)
        {
            int index = i;
            Vector2 pos = new Vector2(BoxSize.x / 2f - ChoiceSize.x / 2f - 30f, BoxSize.y / 2f + 34f + ChoiceSize.y / 2f + (2 - i) * (ChoiceSize.y + 12f));
            Image bg = UISkin.Sliced("Choice " + (i + 1), box, UISkin.ChoiceBg, ChoiceSize, pos, Color.white);
            var button = bg.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => picked = index);
            bg.gameObject.AddComponent<Hover>().onEnter = () => selected = index;

            Text label = UIFactory.Label("Text", bg.transform, "", 30, TextAnchor.MiddleLeft, ChoiceSize - new Vector2(80f, 0f), new Vector2(22f, 0f), UISkin.Ink, FontStyle.Bold);
            label.raycastTarget = false;
            Image marker = UISkin.Sliced("Marker", bg.transform, UISkin.NextArrow, new Vector2(32f, 24f), new Vector2(-ChoiceSize.x / 2f - 6f, 0f), Color.white);
            marker.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            marker.raycastTarget = false;
            choices.Add(new Choice { button = button, bg = bg, label = label, marker = marker.rectTransform });
        }
    }

    /// รับเหตุการณ์เมาส์ชี้ปุ่ม
    private class Hover : MonoBehaviour, IPointerEnterHandler
    {
        public Action onEnter;
        public void OnPointerEnter(PointerEventData e) => onEnter?.Invoke();
    }
}
