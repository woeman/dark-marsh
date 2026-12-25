using UnityEngine;
using UnityEngine.Rendering;

namespace DarkMarsh
{
    /// <summary>Rings that spread over still water from anything that touches it.</summary>
    public sealed class Ripples
    {
        struct Ring { public Vector3 Centre; public float Age, Life, From, To, Alpha; }

        /// <summary>Just above the swell, and below the light the creatures cast.</summary>
        const float Lift = 0.05f;
        static readonly int ColourId = Shader.PropertyToID("_UnlitColor");
        readonly Ring[] rings;
        readonly Transform[] sheets;
        readonly MeshRenderer[] renderers;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        int next;

        public Ripples(int count, Transform world)
        {
            rings = new Ring[count];
            sheets = new Transform[count];
            renderers = new MeshRenderer[count];
            Transform parent = new GameObject("Ripples").transform;
            parent.SetParent(world, false);
            Mesh quad = RigView.ToMesh(new Shape().Card(Vector3.zero, Vector3.right, Vector3.forward));
            Material material = Materials.SeeThrough("Ripple", Texture(), Color.white, 3, true);
            for (int i = 0; i < count; i++)
            {
                var sheet = new GameObject("Ripple");
                sheet.transform.SetParent(parent, false);
                sheet.AddComponent<MeshFilter>().sharedMesh = quad;
                renderers[i] = sheet.AddComponent<MeshRenderer>();
                renderers[i].sharedMaterial = material;
                renderers[i].shadowCastingMode = ShadowCastingMode.Off;
                renderers[i].enabled = false;
                sheets[i] = sheet.transform;
            }
        }

        /// <summary>A bright crest with two fainter ones inside it, broken up so it never looks drawn with a compass.</summary>
        static Texture2D Texture()
        {
            const int size = 256;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = x / (size - 1f) * 2f - 1f, v = y / (size - 1f) * 2f - 1f;
                    float r = Mathf.Sqrt(u * u + v * v) + (Noise.Fbm(u * 2.2f + 7f, v * 2.2f + 7f, 3f, 3) - 0.5f) * 0.05f;
                    float Crest(float at, float wide) => Mathf.Exp(-(r - at) * (r - at) / (wide * wide));
                    float alpha = (Crest(0.9f, 0.022f) + Crest(0.72f, 0.026f) * 0.5f + Crest(0.55f, 0.03f) * 0.22f) * Mathf.Lerp(0.45f, 1.1f, Noise.Fbm(u * 3f + 20f, v * 3f + 20f, 9f, 3));
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha) * 255f));
                }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "ripple", wrapMode = TextureWrapMode.Clamp, anisoLevel = 8 };
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        /// <param name="reach">How wide the ring gets, in metres from its middle.</param>
        public void Add(Vector3 at, float reach, float strength = 1f)
        {
            if (MarshMap.DepthAt(at) < 0.03f) return;
            at.y = Lift;
            rings[next] = new Ring { Centre = at, Life = 0.9f + reach * 0.55f, From = reach * 0.12f, To = reach, Alpha = 0.34f * strength };
            next = (next + 1) % rings.Length;
        }

        /// <summary>Several rings from one heavy blow, one after another.</summary>
        public void Splash(Vector3 at, float reach)
        {
            for (int i = 0; i < 3; i++)
            {
                Add(at, reach * (1f - i * 0.22f), 1f - i * 0.2f);
                // A negative age is a ring still waiting to start.
                rings[(next + rings.Length - 1) % rings.Length].Age = -0.22f * i;
            }
        }

        public void Clear()
        {
            for (int i = 0; i < rings.Length; i++) rings[i] = default;
        }

        public void Tick(float dt, Color dawn)
        {
            for (int i = 0; i < rings.Length; i++)
            {
                ref Ring ring = ref rings[i];
                ring.Age += dt;
                bool shown = ring.Age >= 0f && ring.Age < ring.Life;
                renderers[i].enabled = shown;
                if (!shown) continue;
                float t = ring.Age / ring.Life;
                // Fast at first, then slowing as it spends itself.
                float radius = Mathf.Lerp(ring.From, ring.To, 1f - (1f - t) * (1f - t));
                sheets[i].localPosition = ring.Centre;
                sheets[i].localScale = new Vector3(radius, 1f, radius);
                Color colour = new Color(0.62f, 0.7f, 0.68f) * dawn;
                colour.a = ring.Alpha * Mathf.Clamp01(t * 10f) * (1f - t) * (1f - t);
                block.SetColor(ColourId, colour);
                renderers[i].SetPropertyBlock(block);
            }
        }
    }
}
