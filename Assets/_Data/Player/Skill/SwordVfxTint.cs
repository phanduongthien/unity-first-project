using System.Collections.Generic;
using UnityEngine;

// Goi Free Slash VFX to san mau tim cho nhieu hieu ung (khong phai loi thieu shader).
// Script nay doi cho nao mau tim thanh mau cua cay kiem, cac mau khac giu nguyen.
// Hieu ung dung lai nhieu lan (pool) nen phai nho mau goc, lan nao cung tinh lai tu mau goc.
public class SwordVfxTint : MonoBehaviour
{
    protected static readonly string[] colorNames = { "_Color", "_FrontColor", "_BackColor", "_EmissionColor" };
    protected const float maxGlow = 4f; // mau trang choi hon mau tim nhieu, khong ghim lai thi loa ca man hinh

    protected class Part
    {
        public ParticleSystem particle;
        public Color startColor;
        public bool canTintStart;      // mau dau la 1 mau co dinh (khong phai gradient)
        // Ban rieng cua object nay, khong dung vao file .mat goc. Hat co duoi (trail) thi co 2 material
        public List<Material> materials = new List<Material>();
        public List<Color[]> materialColors = new List<Color[]>(); // cung thu tu voi colorNames
    }

    protected Part[] parts;
    protected Color appliedColor;
    protected bool appliedWhite;
    protected bool isApplied = false;

    // tintWhite: hat mau trang cung nhuom theo kiem (hieu ung dung chung cho ca 3 cay)
    public static void Apply(GameObject vfx, Color color, bool tintWhite)
    {
        SwordVfxTint tint = vfx.GetComponent<SwordVfxTint>();
        if (tint == null) tint = vfx.AddComponent<SwordVfxTint>();
        tint.SetColor(color, tintWhite);
    }

    protected virtual void SetColor(Color color, bool tintWhite)
    {
        if (this.parts == null) this.LoadParts();
        if (this.isApplied && this.appliedColor == color && this.appliedWhite == tintWhite) return;
        this.isApplied = true;
        this.appliedColor = color;
        this.appliedWhite = tintWhite;

        foreach (Part part in this.parts)
        {
            bool isMaterialTinted = this.TintMaterial(part, color);
            if (!part.canTintStart) continue;
            Color start = part.startColor;
            if (IsPurple(start)) start = Recolor(start, color);
            else if (tintWhite && !isMaterialTinted && IsWhite(start)) start = Recolor(start, color);
            ParticleSystem.MainModule main = part.particle.main;
            main.startColor = start;
        }
    }

    protected virtual void LoadParts()
    {
        ParticleSystem[] particles = GetComponentsInChildren<ParticleSystem>(true);
        this.parts = new Part[particles.Length];
        for (int i = 0; i < particles.Length; i++)
        {
            Part part = this.parts[i] = new Part { particle = particles[i] };
            ParticleSystem.MinMaxGradient start = particles[i].main.startColor;
            part.canTintStart = start.mode == ParticleSystemGradientMode.Color;
            part.startColor = start.color;

            ParticleSystemRenderer particleRenderer = particles[i].GetComponent<ParticleSystemRenderer>();
            if (particleRenderer == null) continue;
            // Khong co mau tim thi dung chung material cho nhe
            if (this.HasPurple(particleRenderer.sharedMaterial))
                this.AddMaterial(part, particleRenderer.sharedMaterial = new Material(particleRenderer.sharedMaterial));
            if (this.HasPurple(particleRenderer.trailMaterial)) // tia dien cua duong chem bay nam o day
                this.AddMaterial(part, particleRenderer.trailMaterial = new Material(particleRenderer.trailMaterial));
        }
    }

    protected virtual void AddMaterial(Part part, Material material)
    {
        Color[] colors = new Color[colorNames.Length];
        for (int c = 0; c < colorNames.Length; c++)
            if (material.HasProperty(colorNames[c])) colors[c] = material.GetColor(colorNames[c]);
        part.materials.Add(material);
        part.materialColors.Add(colors);
    }

    protected virtual bool HasPurple(Material material)
    {
        if (material == null) return false;
        foreach (string colorName in colorNames)
            if (material.HasProperty(colorName) && IsPurple(material.GetColor(colorName))) return true;
        return false;
    }

    protected virtual bool TintMaterial(Part part, Color color)
    {
        for (int m = 0; m < part.materials.Count; m++)
            for (int c = 0; c < colorNames.Length; c++)
                if (IsPurple(part.materialColors[m][c])) part.materials[m].SetColor(colorNames[c], Recolor(part.materialColors[m][c], color));
        return part.materials.Count > 0;
    }

    // Material tao rieng thi phai tu xoa, Unity khong don giup
    protected virtual void OnDestroy()
    {
        if (this.parts == null) return;
        foreach (Part part in this.parts)
            foreach (Material material in part.materials) Destroy(material);
    }

    protected static bool IsPurple(Color color)
    {
        Color.RGBToHSV(color, out float hue, out float saturation, out float value);
        return value > 0.02f && saturation > 0.3f && hue > 0.66f && hue < 0.92f; // xanh duong la 0.55 - 0.65
    }

    protected static bool IsWhite(Color color)
    {
        return Mathf.Min(color.r, color.g, color.b) > 0.9f;
    }

    // Giu do sang va do trong suot cu, chi thay mau
    protected static Color Recolor(Color original, Color color)
    {
        float bright = Mathf.Min(maxGlow, original.maxColorComponent) / Mathf.Max(0.01f, color.maxColorComponent);
        return new Color(color.r * bright, color.g * bright, color.b * bright, original.a);
    }
}
