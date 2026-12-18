using System;
using System.Collections.Generic;
using UnityEngine;

/// เปลี่ยนรูปคันเบ็ดตามรุ่นที่ใช้อยู่
/// - รุ่นที่มีโมเดลของตัวเองใน models: สลับโมเดล (ลูกชื่อ RodModel) และย้ายจุดปลายคันไปที่ RodTip ของโมเดลนั้น
/// - รุ่นที่ไม่มี (คันเริ่มต้น): ใช้โมเดลเดิมแล้วย้อมสีตัวคัน (RodBlank) / ด้าม (RodDark) ด้วย MaterialPropertyBlock

public class RodAppearance : MonoBehaviour
{
    [Serializable]
    public class RodModel
    {
        public string rodId;
        public GameObject prefab;
    }

    [Tooltip("โมเดลของคันแต่ละรุ่น (ด้ามอยู่ที่จุดกำเนิด มีลูกชื่อขึ้นต้นด้วย RodTip ที่ปลายคัน)")]
    [SerializeField] private List<RodModel> models = new List<RodModel>();

    private Transform rodRoot, tip, baseModel;
    private Vector3 baseTipPosition;
    private Quaternion baseTipRotation;
    private Renderer[] baseRenderers;
    private MaterialPropertyBlock block;
    private readonly Dictionary<string, GameObject> spawned = new Dictionary<string, GameObject>();

    private void Start()
    {
        rodRoot = FindRodRoot();
        baseModel = rodRoot.Find("RodModel");
        tip = rodRoot.Find("RodTip");
        if (tip != null) { baseTipPosition = tip.localPosition; baseTipRotation = tip.localRotation; }
        baseRenderers = baseModel != null ? baseModel.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
        block = new MaterialPropertyBlock();
        GameState.Instance.RodChanged += Apply;
        Apply();
    }

    private void OnDestroy()
    {
        if (GameState.Exists) GameState.Instance.RodChanged -= Apply;
    }

    private Transform FindRodRoot()
    {
        // สคริปต์เหวี่ยงเบ็ดอยู่บนวัตถุ FishingRod หรือลูกของมัน
        Transform t = transform;
        while (t != null && t.name != "FishingRod") t = t.parent;
        return t != null ? t : transform;
    }

    public void Apply()
    {
        Rod rod = Rod.Current;
        if (rod == null || rodRoot == null) return;

        GameObject current = GetModel(rod.Id);
        if (baseModel != null) baseModel.gameObject.SetActive(current == null);
        foreach (var pair in spawned) pair.Value.SetActive(pair.Value == current);

        if (current != null)
        {
            Transform modelTip = FindTip(current.transform);
            if (tip != null && modelTip != null) tip.SetPositionAndRotation(modelTip.position, rodRoot.rotation * baseTipRotation);
            return;
        }

        if (tip != null) { tip.localPosition = baseTipPosition; tip.localRotation = baseTipRotation; }
        Tint(rod);
    }

    private GameObject GetModel(string rodId)
    {
        if (spawned.TryGetValue(rodId, out GameObject go)) return go;
        RodModel entry = models.Find(m => m.rodId == rodId && m.prefab != null);
        if (entry == null) return null;

        go = Instantiate(entry.prefab, rodRoot, false);
        go.name = "RodModel_" + rodId;
        if (baseModel != null)
        {
            // วางให้ตรงกับโมเดลเดิม (ด้ามอยู่ที่มือ)
            go.transform.localPosition = baseModel.localPosition;
            go.transform.localRotation = baseModel.localRotation;
        }
        foreach (Transform t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = rodRoot.gameObject.layer;
        spawned[rodId] = go;
        return go;
    }

    private static Transform FindTip(Transform model)
    {
        foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
            if (t != model && t.name.StartsWith("RodTip")) return t;
        return null;
    }

    private void Tint(Rod rod)
    {
        foreach (Renderer r in baseRenderers)
        {
            Material m = r.sharedMaterial;
            if (m == null) continue;
            Color? color = m.name.StartsWith("RodBlank") ? rod.BlankColor : m.name.StartsWith("RodDark") ? rod.TrimColor : (Color?)null;
            if (color == null) continue;
            r.GetPropertyBlock(block);
            block.SetColor("_BaseColor", color.Value);
            r.SetPropertyBlock(block);
        }
    }
}
