using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;

/// เมนูแอดมิน (สูตรโกง): กด F1 ระหว่างเล่นเพื่อเปิด/ปิด (ทำงานเองอัตโนมัติ ไม่ต้องวางในฉาก)
/// เงิน / เวลา / เหยื่อ / คันเบ็ด / ปลา / ตกปลาง่าย / วิ่งเร็ว / วาร์ป
public class CheatMenu : MonoBehaviour
{
    private const BindingFlags Field = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    private bool open;
    private Rect window = new Rect(20f, 20f, 460f, 640f);
    private Vector2 scroll;
    private int tab;
    private static readonly string[] Tabs = { "Main", "Fish", "Fishing", "Player" };
    private CursorLockMode savedLock;
    private bool savedVisible;

    // สถานะสูตรโกงที่เปิดค้าง
    private bool easyFishing, instantBite, freezeTime;
    private float speedMultiplier = 1f;
    private int timeSpeed = 1;
    private float defaultDayLength;
    private readonly Dictionary<(Object, string), object> originals = new Dictionary<(Object, string), object>();
    private string message = "";
    private float messageTimer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (FindAnyObjectByType<CheatMenu>() != null) return;
        var go = new GameObject("Admin Menu");
        DontDestroyOnLoad(go);
        go.AddComponent<CheatMenu>();
    }

    private void Awake() => defaultDayLength = GameState.DayLengthSeconds;

    private void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb != null && kb.f1Key.wasPressedThisFrame) SetOpen(!open);
        if (messageTimer > 0f) messageTimer -= Time.unscaledDeltaTime;

        // สูตรที่ต้องทำซ้ำทุกเฟรม (ของในฉากถูกสร้างใหม่ได้ เช่น ทุ่น/คันเบ็ด)
        if (!GameState.Exists) return;
        GameState.DayLengthSeconds = freezeTime ? 1e9f : defaultDayLength / timeSpeed;
        ApplyFishing();
        ApplySpeed();
    }

    private void SetOpen(bool value)
    {
        if (open == value) return;
        open = value;
        if (open)
        {
            savedLock = Cursor.lockState;
            savedVisible = Cursor.visible;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            PlayerInputGate.Block();
        }
        else
        {
            Cursor.lockState = savedLock;
            Cursor.visible = savedVisible;
            PlayerInputGate.Unblock();
        }
    }

    private void OnDisable()
    {
        if (open) PlayerInputGate.Unblock();
    }

    // ---------------------------------------------------------------- UI

    private void OnGUI()
    {
        if (!open) return;
        GUI.skin.label.fontSize = GUI.skin.button.fontSize = GUI.skin.toggle.fontSize = 14;
        window = GUI.Window(73001, window, DrawWindow, "ADMIN MENU  (F1 to close)");
    }

    private void DrawWindow(int id)
    {
        if (!GameState.Exists)
        {
            GUILayout.Label("Start a game first.");
            GUI.DragWindow();
            return;
        }
        GameState gs = GameState.Instance;
        GUILayout.Label($"Day {gs.Day}   {gs.ClockText}   Coins {gs.Coins:N0}");
        if (messageTimer > 0f) GUILayout.Label($"> {message}");
        tab = GUILayout.Toolbar(tab, Tabs);
        scroll = GUILayout.BeginScrollView(scroll);
        switch (tab)
        {
            case 0: DrawMain(gs); break;
            case 1: DrawFish(); break;
            case 2: DrawFishing(); break;
            case 3: DrawPlayer(); break;
        }
        GUILayout.EndScrollView();
        GUI.DragWindow(new Rect(0f, 0f, 10000f, 22f));
    }

    private void DrawMain(GameState gs)
    {
        Header("Money");
        GUILayout.BeginHorizontal();
        foreach (int amount in new[] { 100, 1000, 10000, 100000 })
            if (GUILayout.Button($"+{amount:N0}")) { gs.AddCoins(amount); Say($"+{amount:N0} coins"); }
        GUILayout.EndHorizontal();
        if (GUILayout.Button("Coins = 0")) { gs.AddCoins(-gs.Coins); Say("Coins reset"); }

        Header("Time");
        GUILayout.BeginHorizontal();
        foreach (int h in new[] { 6, 9, 12, 15, 18, 21, 24 })
            if (GUILayout.Button($"{h % 24:00}:00")) { gs.SetHour(h); Say($"Time set to {h % 24:00}:00"); }
        GUILayout.EndHorizontal();
        if (GUILayout.Button("Skip to next day (06:00)")) { gs.NextDay(); Say($"Day {gs.Day}"); }
        freezeTime = GUILayout.Toggle(freezeTime, " Freeze time");
        GUILayout.BeginHorizontal();
        GUILayout.Label("Time speed", GUILayout.Width(90f));
        foreach (int s in new[] { 1, 5, 20, 100 })
            if (GUILayout.Toggle(timeSpeed == s, $"x{s}", "Button")) timeSpeed = s;
        GUILayout.EndHorizontal();

        Header("Bait & rods");
        if (GUILayout.Button("All bait +99"))
        {
            foreach (Bait b in Bait.All) gs.AddBait(b.Id, 99);
            Say("Added 99 of every bait");
        }
        if (GUILayout.Button("Unlock every rod (free)"))
        {
            int got = 0;
            foreach (Rod r in Rod.All)
            {
                if (gs.OwnsRod(r.Id)) continue;
                gs.AddCoins(r.Price);                  // คืนเงินค่าคันเบ็ดก่อนซื้อ = ได้ฟรี
                if (gs.BuyRod(r)) got++;
            }
            Say($"Unlocked {got} rods");
        }
        GUILayout.Label("Equip rod:");
        foreach (Rod r in Rod.All)
        {
            if (!gs.OwnsRod(r.Id)) continue;
            bool equipped = gs.EquippedRod != null && gs.EquippedRod.Id == r.Id;
            if (GUILayout.Toggle(equipped, $" {r.Name}  (luck {r.Luck:0.#}, reel {r.Reel:0.#})", "Button") && !equipped)
            {
                gs.EquipRod(r.Id);
                Say($"Equipped {r.Name}");
            }
        }

        Header("Market");
        if (GUILayout.Button("Read today's price board")) { gs.MarkBoardRead(); Say("Price board read"); }
    }

    private void DrawFish()
    {
        FishDatabase db = FishDatabase.Load();
        if (db == null) { GUILayout.Label("FishDatabase not found."); return; }
        var inventory = FindAnyObjectByType<FishInventory>();
        if (inventory != null) GUILayout.Label($"Bag: {inventory.Count}/{inventory.Capacity}");

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("One of every fish (max weight)"))
        {
            int n = 0;
            foreach (FishData f in db.Fish) if (f != null && AddFish(f, inventory)) n++;
            Say($"Added {n} fish");
        }
        if (GUILayout.Button("Empty bag"))
        {
            for (int i = GameState.Instance.Fish.Count - 1; i >= 0; i--) GameState.Instance.RemoveFishAt(i);
            Say("Bag emptied");
        }
        GUILayout.EndHorizontal();

        Header("Add a fish (max weight)");
        foreach (FishData f in db.Fish)
        {
            if (f == null) continue;
            if (GUILayout.Button($"{FishRarityInfo.Stars(f.Rarity)}  {f.Id}  ({f.MaxWeight:0.##} kg)"))
                Say(AddFish(f, inventory) ? $"Added {f.Id}" : "Bag is full");
        }
    }

    private static bool AddFish(FishData f, FishInventory inventory)
    {
        var caught = new CaughtFish(f, f.MaxWeight);
        if (inventory != null) return inventory.TryAdd(caught);
        GameState.Instance.AddFish(caught);
        return true;
    }

    private void DrawFishing()
    {
        easyFishing = GUILayout.Toggle(easyFishing, " Easy fishing (line never snaps, fish reels in fast)");
        instantBite = GUILayout.Toggle(instantBite, " Instant bite (fish bites within a moment)");
        if (GUILayout.Button("Force a bite now (bobber must be in water)"))
        {
            var bobber = FindAnyObjectByType<FishingBobber>();
            MethodInfo bite = typeof(FishingBobber).GetMethod("EnterFishBite", Field);
            if (bobber != null && bobber.State == BobberState.Floating && bite != null) { bite.Invoke(bobber, null); Say("Fish on!"); }
            else Say("Cast into the water first");
        }
        if (GUILayout.Button("Catch a random fish instantly"))
        {
            var manager = FindAnyObjectByType<FishCatchManager>();
            if (manager != null) { manager.CatchRandomFish(); Say("Caught a fish"); }
            else Say("No FishCatchManager in this scene");
        }
    }

    private void DrawPlayer()
    {
        GUILayout.Label($"Move speed x{speedMultiplier:0.0}");
        speedMultiplier = GUILayout.HorizontalSlider(speedMultiplier, 1f, 5f);
        GUILayout.Space(8f);

        Header("Teleport");
        Transform player = FindAnyObjectByType<PlayerInteractor>()?.transform;
        if (player == null) { GUILayout.Label("Player not found."); return; }

        foreach (VendorNPC v in FindObjectsByType<VendorNPC>(FindObjectsInactive.Exclude))
            if (GUILayout.Button($"Vendor: {v.Shop}")) Teleport(player, v.transform);
        foreach (SleepHouse h in FindObjectsByType<SleepHouse>(FindObjectsInactive.Exclude))
            if (GUILayout.Button($"Sleep house: {h.name}")) Teleport(player, h.transform);
        foreach (NoticeBoard b in FindObjectsByType<NoticeBoard>(FindObjectsInactive.Exclude))
            if (GUILayout.Button("Notice board")) Teleport(player, b.transform);
        foreach (SpawnPoint s in FindObjectsByType<SpawnPoint>(FindObjectsInactive.Exclude))
            if (GUILayout.Button($"Spawn point: {s.Id}")) Teleport(player, s.transform);
    }

    private void Teleport(Transform player, Transform target)
    {
        Vector3 to = target.position + target.forward * 1.8f;
        if (Physics.Raycast(to + Vector3.up * 10f, Vector3.down, out RaycastHit hit, 30f, ~0, QueryTriggerInteraction.Ignore))
            to = hit.point + Vector3.up * 0.1f;
        var cc = player.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        player.position = to;
        if (cc != null) cc.enabled = true;
        Say($"Teleported to {target.name}");
    }

    private static void Header(string text)
    {
        GUILayout.Space(6f);
        GUILayout.Label($"<b>{text}</b>", new GUIStyle(GUI.skin.label) { richText = true, fontSize = 15 });
    }

    private void Say(string text)
    {
        message = text;
        messageTimer = 3f;
    }

    // ---------------------------------------------------------------- สูตรที่แก้ค่าในสคริปต์อื่น

    private void ApplyFishing()
    {
        var tension = FindAnyObjectByType<FishingLineTension>();
        if (tension != null)
        {
            Override(tension, "tensionGain", easyFishing, 0f);
            Override(tension, "thrashGain", easyFishing, 0f);
            Override(tension, "thrashChance", easyFishing, 0f);
            Override(tension, "progressGain", easyFishing, 60f);
            Override(tension, "progressLoss", easyFishing, 0f);
        }
        var bobber = FindAnyObjectByType<FishingBobber>();
        if (bobber != null)
        {
            Override(bobber, "minBiteDelay", instantBite, 0.3f);
            Override(bobber, "maxBiteDelay", instantBite, 0.8f);
        }
    }

    private void ApplySpeed()
    {
        var move = FindAnyObjectByType<PlayerMovement>();
        if (move == null) return;
        bool on = speedMultiplier > 1.01f;
        Override(move, "walkSpeed", on, Original(move, "walkSpeed") * speedMultiplier);
        Override(move, "runSpeed", on, Original(move, "runSpeed") * speedMultiplier);
    }

    private float Original(Object target, string field)
    {
        if (originals.TryGetValue((target, field), out object v)) return (float)v;
        FieldInfo f = target.GetType().GetField(field, Field);
        return f != null ? (float)f.GetValue(target) : 1f;
    }

    /// เปิดสูตร: เก็บค่าเดิมไว้แล้วใส่ค่าใหม่ / ปิดสูตร: คืนค่าเดิม
    private void Override(Object target, string field, bool on, float value)
    {
        FieldInfo f = target.GetType().GetField(field, Field);
        if (f == null || f.FieldType != typeof(float)) return;
        var key = (target, field);
        if (on)
        {
            if (!originals.ContainsKey(key)) originals[key] = f.GetValue(target);
            f.SetValue(target, value);
        }
        else if (originals.TryGetValue(key, out object old))
        {
            f.SetValue(target, old);
            originals.Remove(key);
        }
    }
}
