using System.Collections.Generic;
using UnityEngine;

public class InteractableHighlighter : MonoBehaviour
{
    [Header("Кольори обводки")]
    public Color idleColor = new Color(0.25f, 0.9f, 1f, 0.45f);
    public Color focusColor = new Color(1f, 0.88f, 0.25f, 0.95f);

    [Header("Товщина обводки")]
    public float idleWidth = 0.015f;
    public float focusWidth = 0.032f;
    public float visibleDistance = 11f;
    public bool scaleCompensated = true;

    private readonly List<Renderer> outlineRenderers = new List<Renderer>();
    private Material outlineMat;
    private bool isFocused = false;
    private bool initialized = false;
    private float widthScaleFactor = 1f;

    void Start()
    {
        BuildOutline();
    }

    public void BuildOutline()
    {
        if (initialized) return;
        initialized = true;

        Material resMat = Resources.Load<Material>("InteractableOutline_Mat");
        if (resMat != null)
        {
            outlineMat = new Material(resMat);
        }
        else
        {
            Shader outlineShader = Shader.Find("Hidden/ShadowRefuge/Outline");
            if (outlineShader == null) return;
            outlineMat = new Material(outlineShader);
        }
        outlineMat.SetColor("_OutlineColor", idleColor);

        if (scaleCompensated)
        {
            float avgScale = (Mathf.Abs(transform.lossyScale.x) + Mathf.Abs(transform.lossyScale.y) + Mathf.Abs(transform.lossyScale.z)) / 3f;
            if (avgScale > 0.0001f)
                widthScaleFactor = 1f / avgScale;
        }

        // Static / regular MeshRenderers
        MeshFilter[] meshFilters = GetComponentsInChildren<MeshFilter>(true);
        foreach (MeshFilter mf in meshFilters)
        {
            if (mf.sharedMesh == null) continue;
            if (mf.gameObject.name.EndsWith("_OutlineOverlay")) continue;

            MeshRenderer mr = mf.GetComponent<MeshRenderer>();
            if (mr == null || !mr.enabled) continue;

            GameObject overlay = new GameObject(mf.gameObject.name + "_OutlineOverlay");
            overlay.transform.SetParent(mf.transform, false);
            overlay.transform.localPosition = Vector3.zero;
            overlay.transform.localRotation = Quaternion.identity;
            overlay.transform.localScale = Vector3.one;
            overlay.layer = 2; // Ignore Raycast

            MeshFilter omf = overlay.AddComponent<MeshFilter>();
            omf.sharedMesh = mf.sharedMesh;

            MeshRenderer omr = overlay.AddComponent<MeshRenderer>();
            int subCount = Mathf.Max(1, mf.sharedMesh.subMeshCount);
            Material[] mats = new Material[subCount];
            for (int i = 0; i < subCount; i++) mats[i] = outlineMat;
            omr.sharedMaterials = mats;
            omr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            omr.receiveShadows = false;

            outlineRenderers.Add(omr);
        }

        // SkinnedMeshRenderers (e.g., Cat Vakich)
        SkinnedMeshRenderer[] skinnedRenderers = GetComponentsInChildren<SkinnedMeshRenderer>(true);
        foreach (SkinnedMeshRenderer smr in skinnedRenderers)
        {
            if (smr.sharedMesh == null) continue;
            if (smr.gameObject.name.EndsWith("_OutlineOverlay")) continue;

            GameObject overlay = new GameObject(smr.gameObject.name + "_OutlineOverlay");
            overlay.transform.SetParent(smr.transform.parent, false);
            overlay.transform.localPosition = smr.transform.localPosition;
            overlay.transform.localRotation = smr.transform.localRotation;
            overlay.transform.localScale = smr.transform.localScale;
            overlay.layer = 2; // Ignore Raycast

            SkinnedMeshRenderer osmr = overlay.AddComponent<SkinnedMeshRenderer>();
            osmr.sharedMesh = smr.sharedMesh;
            osmr.bones = smr.bones;
            osmr.rootBone = smr.rootBone;
            int subCount = Mathf.Max(1, smr.sharedMesh.subMeshCount);
            Material[] mats = new Material[subCount];
            for (int i = 0; i < subCount; i++) mats[i] = outlineMat;
            osmr.sharedMaterials = mats;
            osmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            osmr.receiveShadows = false;

            outlineRenderers.Add(osmr);
        }
    }

    public void SetFocused(bool focused)
    {
        isFocused = focused;
    }

    void Update()
    {
        if (outlineMat == null || outlineRenderers.Count == 0) return;

        bool show = true;
        if (!isFocused && Camera.main != null && visibleDistance > 0f)
        {
            float dist = Vector3.Distance(Camera.main.transform.position, transform.position);
            show = dist <= visibleDistance;
        }

        for (int i = 0; i < outlineRenderers.Count; i++)
        {
            if (outlineRenderers[i] != null && outlineRenderers[i].enabled != show)
                outlineRenderers[i].enabled = show;
        }

        if (!show) return;

        float pulse = 0.85f + 0.15f * Mathf.Sin(Time.time * (isFocused ? 7f : 3f));
        Color targetCol = isFocused ? focusColor : idleColor;
        targetCol.a *= pulse;
        float targetWidth = (isFocused ? focusWidth : idleWidth) * pulse * widthScaleFactor;

        outlineMat.SetColor("_OutlineColor", targetCol);
        outlineMat.SetFloat("_OutlineWidth", targetWidth);
    }

    void OnDestroy()
    {
        if (outlineMat != null)
            Destroy(outlineMat);
    }
}
