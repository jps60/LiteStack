using UnityEngine;
using UnityEngine.UI;

namespace LiteStack;

// A single, reusable UI mesh per tab. No world particles or gameplay camera required.
internal sealed class StackDust : MaskableGraphic
{
    private const float Duration = .42f;
    private float start;

    internal static StackDust Attach(RectTransform face)
    {
        var obj = new GameObject("Stack dust", typeof(RectTransform), typeof(CanvasRenderer));
        obj.layer = face.gameObject.layer;
        obj.transform.SetParent(face, false);
        obj.transform.SetAsFirstSibling(); // Keep the lettering in front of the dust.
        var dust = obj.AddComponent<StackDust>();
        dust.rectTransform.sizeDelta = new Vector2(90, 84);
        dust.raycastTarget = false;
        dust.enabled = false;
        return dust;
    }

    internal void Play()
    {
        start = Time.unscaledTime;
        enabled = true;
        SetVerticesDirty();
    }

    private void Update()
    {
        if (Time.unscaledTime - start >= Duration)
            enabled = false;
        else
            SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        float age = Mathf.Clamp01((Time.unscaledTime - start) / Duration);
        for (int i = 0; i < 14; i++)
        {
            // Fixed variation avoids consuming Valheim's random numbers.
            float side = i % 2 == 0 ? -1 : 1;
            float variation = i * 7 % 13 / 13f;
            float t = (age - .13f * variation) / (1 - .13f * variation);
            if (t < 0 || t >= 1) continue;
            bool mote = i >= 8;
            float x = side * (15 + 11 * variation + (8 + i % 4) * t * (2 - t));
            float y = 7 + i % 5 + (10 + 17 * variation) * t - 5 * t * t;
            float radius = mote ? 1.8f - t : 4 + 5 * t;
            float opacity = (1 - t) * (mote ? .96f : .56f);
            Puff(mesh, new Vector2(x, y), radius, new Color(1f, .82f, .54f, opacity));
        }
    }

    private static void Puff(VertexHelper mesh, Vector2 center, float radius, Color tint)
    {
        int first = mesh.currentVertCount;
        mesh.AddVert(center, tint, Vector2.zero);
        tint.a = 0;
        const int sides = 8;
        for (int i = 0; i < sides; i++)
        {
            float angle = i * (2 * Mathf.PI / sides);
            var offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            mesh.AddVert(center + offset, tint, Vector2.zero);
        }
        for (int i = 0; i < sides; i++)
            mesh.AddTriangle(first, first + 1 + (i + 1) % sides, first + 1 + i);
    }
}
