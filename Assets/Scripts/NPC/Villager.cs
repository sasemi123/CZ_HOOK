using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

/// ชาวบ้านเดินเล่นไปมาในหมู่บ้าน (สร้างโดย VillagerManager ไม่ต้องวางเอง)
/// - สุ่มเดินไปยังจุดเดินเล่น (ข้างเสาไฟถนน) ที่ไม่มีสิ่งกีดขวางคั่น แล้วหยุดพักสักครู่
/// - เดินตามพื้นจริง ไม่ลงน้ำ เจอสิ่งกีดขวางก็เปลี่ยนเส้นทาง
/// - ผู้เล่นเดินเข้าใกล้: หยุด หันมามอง โบกมือทักทาย / กด E คุยได้
/// - กลางคืนกลับบ้าน (หายไปเมื่ออยู่ไกลจากผู้เล่น) เช้ากลับมาเดินใหม่
public class Villager : Interactable
{
    private enum State { Idle, Walk, Greet }

    private string displayName;
    private string[] lines;
    private float walkSpeed = 1.3f;
    private VillagerManager manager;

    private Transform model;
    private Transform player;
    private SpeechBubble bubble;
    private State state = State.Idle;
    private Vector3 target;
    private float stateTimer;
    private float stuckTimer;
    private Vector3 lastPos;
    private float nextGreetTime;
    private int lastLine = -1;
    private bool hiddenForNight;

    private PlayableGraph graph;
    private AnimationMixerPlayable mixer;
    private AnimationClipPlayable[] clipPlayables;
    private readonly float[] weights = new float[3];   // 0 Idle, 1 Walk, 2 Wave
    private float waveTimer;

    public override string Prompt => $"คุยกับ{displayName}";
    public string DisplayName => displayName;

    public void Setup(VillagerManager owner, GameObject modelPrefab, AnimationClip idle, AnimationClip walk, AnimationClip wave,
                      string villagerName, string[] talk, float speed)
    {
        manager = owner;
        displayName = villagerName;
        lines = talk;
        walkSpeed = speed;

        model = Instantiate(modelPrefab, transform).transform;
        model.localPosition = Vector3.zero;
        model.localRotation = Quaternion.identity;
        model.name = "Model";

        float height = 1.7f;
        var renderers = model.GetComponentsInChildren<Renderer>();
        if (renderers.Length > 0)
        {
            Bounds b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            height = Mathf.Max(1f, b.max.y - transform.position.y);
        }
        var capsule = gameObject.AddComponent<CapsuleCollider>();
        capsule.height = height;
        capsule.radius = 0.28f;
        capsule.center = new Vector3(0f, height * 0.5f, 0f);
        var body = gameObject.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;

        bubble = SpeechBubble.Create(transform, new Vector3(0f, height + 0.5f, 0f));
        SetupAnimation(idle, walk, wave);
        stateTimer = Random.Range(1f, 4f);
        lastPos = transform.position;
    }

    private void SetupAnimation(AnimationClip idle, AnimationClip walk, AnimationClip wave)
    {
        var animator = model.GetComponentInChildren<Animator>();
        if (animator == null) animator = model.gameObject.AddComponent<Animator>();
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

        graph = PlayableGraph.Create($"Villager {displayName}");
        graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
        mixer = AnimationMixerPlayable.Create(graph, 3);
        clipPlayables = new AnimationClipPlayable[3];
        AnimationClip[] clips = { idle, walk, wave };
        for (int i = 0; i < 3; i++)
        {
            if (clips[i] == null) continue;
            clipPlayables[i] = AnimationClipPlayable.Create(graph, clips[i]);
            clipPlayables[i].SetApplyFootIK(false);
            graph.Connect(clipPlayables[i], 0, mixer, i);
            clipPlayables[i].SetTime(Random.Range(0f, clips[i].length));
        }
        var output = AnimationPlayableOutput.Create(graph, "Anim", animator);
        output.SetSourcePlayable(mixer);
        weights[0] = 1f;
        graph.Play();
    }

    private void OnDestroy()
    {
        if (graph.IsValid()) graph.Destroy();
    }

    private void Update()
    {
        if (player == null)
        {
            var interactor = FindAnyObjectByType<PlayerInteractor>();
            if (interactor != null) player = interactor.transform;
        }

        UpdateNight();
        if (hiddenForNight) return;

        switch (state)
        {
            case State.Idle: UpdateIdle(); break;
            case State.Walk: UpdateWalk(); break;
            case State.Greet: UpdateGreet(); break;
        }
        CheckPlayerNearby();
        UpdateAnimation();
    }

    // behaviour

    private void UpdateIdle()
    {
        stateTimer -= Time.deltaTime;
        if (stateTimer > 0f) return;
        if (manager != null && manager.TryPickDestination(transform.position, this, out target))
        {
            state = State.Walk;
            stuckTimer = 0f;
            lastPos = transform.position;
        }
        else stateTimer = Random.Range(1.5f, 3f);
    }

    private void UpdateWalk()
    {
        Vector3 to = target - transform.position;
        to.y = 0f;
        if (to.magnitude < 0.4f)
        {
            StopAndRest();
            return;
        }

        Vector3 dir = to.normalized;
        TurnTowards(dir, 220f);

        // มีอะไรขวางข้างหน้า (คน ผู้เล่น สิ่งของ) ให้หยุดรอแล้วเลือกทางใหม่
        if (manager != null && manager.IsBlocked(transform.position, transform.forward, 0.75f, this))
        {
            StopAndRest(1f, 2.5f);
            return;
        }

        Vector3 next = transform.position + transform.forward * walkSpeed * Time.deltaTime;
        if (manager == null || !manager.TryGetGround(next, this, out Vector3 ground))
        {
            StopAndRest(1f, 2f);
            return;
        }
        if (ground.y - transform.position.y > 0.45f)
        {
            StopAndRest(1f, 2f);
            return;
        }
        transform.position = ground;

        // เดินไม่ไปไหน (ติด) ให้เลือกที่ใหม่
        stuckTimer += Time.deltaTime;
        if (stuckTimer > 1.5f)
        {
            if ((transform.position - lastPos).sqrMagnitude < 0.25f) StopAndRest(0.5f, 1.5f);
            stuckTimer = 0f;
            lastPos = transform.position;
        }
    }

    private void UpdateGreet()
    {
        stateTimer -= Time.deltaTime;
        if (player != null)
        {
            Vector3 to = player.position - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.01f) TurnTowards(to.normalized, 300f);
        }
        if (stateTimer <= 0f) StopAndRest(0.5f, 1.5f);
    }

    private void StopAndRest(float min = 2.5f, float max = 7f)
    {
        state = State.Idle;
        stateTimer = Random.Range(min, max);
    }

    private void TurnTowards(Vector3 dir, float degPerSec)
    {
        if (dir.sqrMagnitude < 0.0001f) return;
        Quaternion want = Quaternion.LookRotation(dir, Vector3.up);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, want, degPerSec * Time.deltaTime);
    }

    private void CheckPlayerNearby()
    {
        if (player == null || state == State.Greet || Time.time < nextGreetTime) return;
        Vector3 to = player.position - transform.position;
        to.y = 0f;
        if (to.magnitude > 3f) return;
        nextGreetTime = Time.time + Random.Range(25f, 45f);
        Greet(manager != null ? manager.RandomHello() : "สวัสดี!", 3f);
    }

    private void Greet(string text, float seconds)
    {
        state = State.Greet;
        stateTimer = seconds;
        waveTimer = clipPlayables[2].IsValid() ? clipPlayables[2].GetAnimationClip().length : 0f;
        if (clipPlayables[2].IsValid()) clipPlayables[2].SetTime(0f);
        if (bubble != null && !string.IsNullOrEmpty(text)) bubble.Show(text, seconds);
    }

    public override void Interact(PlayerInteractor who)
    {
        if (lines == null || lines.Length == 0) return;
        int i = Random.Range(0, lines.Length);
        if (lines.Length > 1 && i == lastLine) i = (i + 1) % lines.Length;
        lastLine = i;
        nextGreetTime = Time.time + 30f;
        Greet(lines[i], 4.5f);
    }

    // กลางคืน: หายกลับบ้านเมื่ออยู่ไกลผู้เล่น / เช้า: กลับมา
    private void UpdateNight()
    {
        bool night = SunCycle.Daylight < 0.25f;
        float distance = player != null ? Vector3.Distance(player.position, transform.position) : 999f;
        if (night && !hiddenForNight && distance > 25f) SetHidden(true);
        else if (!night && hiddenForNight) SetHidden(false);
    }

    private void SetHidden(bool hide)
    {
        hiddenForNight = hide;
        model.gameObject.SetActive(!hide);
        foreach (var c in GetComponents<Collider>()) c.enabled = !hide;
        if (bubble != null) bubble.Hide();
        if (!hide && manager != null && manager.TryRandomSpot(this, out Vector3 spot)) transform.position = spot;
        state = State.Idle;
        stateTimer = Random.Range(0.5f, 3f);
        enabledForInteract = !hide;
    }

    private bool enabledForInteract = true;
    public override float Range => enabledForInteract ? base.Range : 0f;

    // animation

    private void UpdateAnimation()
    {
        if (!graph.IsValid()) return;
        float dt = Time.deltaTime;
        if (waveTimer > 0f) waveTimer -= dt;

        int want = waveTimer > 0f ? 2 : state == State.Walk ? 1 : 0;
        for (int i = 0; i < 3; i++)
        {
            float goal = i == want ? 1f : 0f;
            weights[i] = Mathf.MoveTowards(weights[i], goal, dt * 5f);
            mixer.SetInputWeight(i, clipPlayables[i].IsValid() ? weights[i] : 0f);
        }
        if (clipPlayables[1].IsValid()) clipPlayables[1].SetSpeed(walkSpeed / 1.3f);

        for (int i = 0; i < 2; i++)
        {
            if (!clipPlayables[i].IsValid()) continue;
            float len = clipPlayables[i].GetAnimationClip().length;
            double t = clipPlayables[i].GetTime();
            if (len > 0f && t > len) clipPlayables[i].SetTime(t % len);
        }
    }
}
