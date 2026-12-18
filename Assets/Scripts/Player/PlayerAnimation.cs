using UnityEngine;

/// <summary>
/// ส่งสถานะผู้เล่นให้ Animator (ท่าทั้งหมดทำใน Blender: Assets/Models/Player/Fisherman.fbx)
/// เดิน/วิ่ง/ยืน, นั่งบนเรือ, ถือคันเบ็ด, ง้าง-เหวี่ยง, กรอสาย
/// </summary>
public class PlayerAnimation : MonoBehaviour
{
    private static readonly int Speed = Animator.StringToHash("Speed");
    private static readonly int Sitting = Animator.StringToHash("Sitting");
    private static readonly int Charging = Animator.StringToHash("Charging");
    private static readonly int Reeling = Animator.StringToHash("Reeling");

    [SerializeField] private Animator animator;
    [SerializeField] private PlayerMovement movement;
    [SerializeField] private FishingRodCaster caster;
    [SerializeField] private FishingLineTension tension;

    private bool holdingRod = true, sitting;
    private float rodWeight = 1f, reelWeight;

    public void SetHoldingRod(bool holding) => holdingRod = holding;
    public void SetSitting(bool value) => sitting = value;

    private void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (movement == null) movement = GetComponent<PlayerMovement>();
        if (caster == null) caster = GetComponentInChildren<FishingRodCaster>(true);
        if (tension == null) tension = GetComponentInChildren<FishingLineTension>(true);
    }

    private void Update()
    {
        bool reeling = holdingRod && tension != null && tension.IsFighting;
        animator.SetFloat(Speed, sitting || movement == null ? 0f : movement.HorizontalSpeed, 0.1f, Time.deltaTime);
        animator.SetBool(Sitting, sitting);
        animator.SetBool(Charging, holdingRod && caster != null && caster.IsCharging);
        animator.SetBool(Reeling, reeling || (caster != null && caster.IsReeling));

        // เลเยอร์แขนขวา (ถือคัน) และแขนซ้าย (หมุนรอก) ค่อยๆ เปิด/ปิด
        rodWeight = Mathf.MoveTowards(rodWeight, holdingRod ? 1f : 0f, Time.deltaTime * 5f);
        reelWeight = Mathf.MoveTowards(reelWeight, reeling ? 1f : 0f, Time.deltaTime * 5f);
        animator.SetLayerWeight(1, rodWeight);
        animator.SetLayerWeight(2, reelWeight);
    }
}
