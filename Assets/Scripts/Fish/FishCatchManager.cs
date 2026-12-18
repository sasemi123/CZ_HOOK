using System;
using System.Collections.Generic;
using UnityEngine;

/// เมื่อจับปลาได้ จะสุ่มระดับความหายากตามน้ำหนักโอกาส
/// แล้วสุ่มชนิดปลาในระดับนั้น สุ่มน้ำหนัก และเก็บเข้ากระเป๋า

public class FishCatchManager : MonoBehaviour
{
    [Serializable]
    public struct RarityChance
    {
        public FishRarity rarity;
        [Min(0f)] public float weight;

        public RarityChance(FishRarity rarity, float weight)
        {
            this.rarity = rarity;
            this.weight = weight;
        }
    }

    [Tooltip("ปลาทั้งหมดที่จับได้ในบริเวณนี้")]
    [SerializeField] private List<FishData> fishPool = new List<FishData>();

    [Tooltip("น้ำหนักโอกาสของแต่ละระดับ (ไม่จำเป็นต้องรวมเป็น 100)")]
    [SerializeField] private RarityChance[] rarityChances =
    {
        new RarityChance(FishRarity.Common, 60f),
        new RarityChance(FishRarity.Uncommon, 25f),
        new RarityChance(FishRarity.Rare, 10f),
        new RarityChance(FishRarity.Epic, 4f),
        new RarityChance(FishRarity.Legendary, 1f),
    };

    [SerializeField] private FishingLineTension lineTension;
    [SerializeField] private FishInventory inventory;

    /// จับปลาได้ : (ปลา, เก็บเข้ากระเป๋าได้หรือไม่)
    public event Action<CaughtFish, bool> FishCaught;

    public FishInventory Inventory => inventory;

    /// ปลาที่ติดเบ็ดอยู่ตอนนี้ (สุ่มตอนปลากินเบ็ด เพื่อให้ความยากของการเย่อตรงกับระดับปลา)
    public FishData Hooked { get; private set; }

    private void Awake()
    {
        if (lineTension == null) lineTension = FindAnyObjectByType<FishingLineTension>();
        if (inventory == null) inventory = FindAnyObjectByType<FishInventory>();
    }

    private void OnEnable()
    {
        if (lineTension == null) return;
        lineTension.onFightStarted.AddListener(OnFightStarted);
        lineTension.onFishCaught.AddListener(CatchRandomFish);
        lineTension.FightEnded += OnFightEnded;
    }

    private void OnDisable()
    {
        if (lineTension == null) return;
        lineTension.onFightStarted.RemoveListener(OnFightStarted);
        lineTension.onFishCaught.RemoveListener(CatchRandomFish);
        lineTension.FightEnded -= OnFightEnded;
    }

    /// ปลากินเบ็ด: สุ่มปลาตอนนี้เลย แล้วบอกระบบเย่อปลาว่าปลาตัวนี้ระดับไหน
    private void OnFightStarted()
    {
        Hooked = RollFish();
        if (Hooked != null) lineTension.SetFishDifficulty((int)Hooked.Rarity);
    }

    private void OnFightEnded(FishingResult result)
    {
        if (result != FishingResult.Caught) Hooked = null;   // ปลาหลุดไปแล้ว
    }

    /// เก็บปลาที่ติดเบ็ดเข้ากระเป๋า (ถ้าไม่มี เช่นเรียกจากเมนูทดสอบ จะสุ่มใหม่)
    public void CatchRandomFish()
    {
        FishData data = Hooked != null ? Hooked : RollFish();
        Hooked = null;
        if (data == null)
        {
            Debug.LogWarning("[FishCatchManager] ยังไม่มี FishData ใน fishPool");
            return;
        }

        Bait.OnHook = null;   // เหยื่อถูกกินไปแล้ว
        var caught = new CaughtFish(data, data.RollWeight());
        bool added = inventory != null && inventory.TryAdd(caught);
        Debug.Log($"[FishCatchManager] จับได้ {data.FishName} ({FishRarityInfo.DisplayName(data.Rarity)}) {caught.Weight:F2} กก. เก็บเข้ากระเป๋า={added}");
        FishCaught?.Invoke(caught, added);
    }

    /// สุ่มระดับความหายาก (เฉพาะระดับที่มีปลาอยู่จริง) แล้วสุ่มชนิดในระดับนั้น
    public FishData RollFish()
    {
        float total = 0f;
        foreach (RarityChance chance in rarityChances)
            if (HasFishOf(chance.rarity)) total += WeightOf(chance);

        if (total <= 0f) return RandomFrom(fishPool);

        float roll = UnityEngine.Random.value * total;
        foreach (RarityChance chance in rarityChances)
        {
            if (!HasFishOf(chance.rarity)) continue;
            roll -= WeightOf(chance);
            if (roll <= 0f) return RandomFrom(fishPool.FindAll(f => f != null && f.Rarity == chance.rarity));
        }
        return RandomFrom(fishPool);
    }

    /// โอกาสจริงของแต่ละระดับ (%) หลังตัดระดับที่ไม่มีปลาออก
    public float ChancePercent(FishRarity rarity)
    {
        float total = 0f, mine = 0f;
        foreach (RarityChance chance in rarityChances)
        {
            if (!HasFishOf(chance.rarity)) continue;
            total += WeightOf(chance);
            if (chance.rarity == rarity) mine += WeightOf(chance);
        }
        return total > 0f ? mine / total * 100f : 0f;
    }

    /// น้ำหนักโอกาสหลังคิดผลของเหยื่อบนเบ็ด (เหยื่อดีเพิ่มโอกาสระดับ Rare ขึ้นไป)
    private static float WeightOf(RarityChance chance)
    {
        Bait bait = Bait.OnHook;
        if (chance.rarity < FishRarity.Rare) return chance.weight;
        Rod rod = Rod.Current;
        return chance.weight * (bait != null ? bait.RareLuck : 1f) * (rod != null ? rod.Luck : 1f) * FishingSpot.CurrentRareMultiplier;
    }

    private bool HasFishOf(FishRarity rarity) => fishPool.Exists(f => f != null && f.Rarity == rarity);

    private static FishData RandomFrom(List<FishData> list)
    {
        list = list.FindAll(f => f != null);
        return list.Count == 0 ? null : list[UnityEngine.Random.Range(0, list.Count)];
    }
}
