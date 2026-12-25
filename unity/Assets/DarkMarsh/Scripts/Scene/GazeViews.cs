using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace DarkMarsh
{
    /// <summary>Draws what each creature can see: a wedge of light lying on the ground, and a beam from its eye. Amber is calm, red is hunting.</summary>
    public sealed class GazeViews
    {
        const int Rays = 28, Rings = 10;
        static readonly int ColourId = Shader.PropertyToID("_UnlitColor");
        static readonly Color Calm = new Color(1f, 0.62f, 0.2f), Hunting = new Color(1f, 0.1f, 0.03f);

        sealed class View { public Mesh Mesh; public MeshRenderer Fan; public Light Beam; public float Candela, Fade; }

        readonly Dictionary<Gaze, View> views = new Dictionary<Gaze, View>();
        readonly Vector3[] points = new Vector3[(Rays + 1) * (Rings + 1)];
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Material material = Materials.SeeThrough("Gaze", Materials.Wedge(), Color.white, 5, true);
        readonly Transform root;

        public GazeViews(Transform parent)
        {
            root = new GameObject("Gazes").transform;
            root.SetParent(parent, false);
        }

        View Make(Gaze gaze)
        {
            var view = new View { Candela = gaze.Range * gaze.Range * 1.1f };
            var fan = new GameObject("Light on the ground");
            fan.transform.SetParent(root, false);
            var uvs = new Vector2[points.Length];
            var triangles = new int[Rays * Rings * 6];
            for (int ring = 0, t = 0; ring <= Rings; ring++)
                for (int ray = 0; ray <= Rays; ray++)
                {
                    int a = ring * (Rays + 1) + ray;
                    uvs[a] = new Vector2(ray / (float)Rays, ring / (float)Rings);
                    if (ring == Rings || ray == Rays) continue;
                    foreach (int corner in new[] { a, a + Rays + 1, a + 1, a + 1, a + Rays + 1, a + Rays + 2 }) triangles[t++] = corner;
                }
            view.Mesh = new Mesh { vertices = points, uv = uvs, triangles = triangles };
            view.Mesh.MarkDynamic();
            fan.AddComponent<MeshFilter>().sharedMesh = view.Mesh;
            view.Fan = fan.AddComponent<MeshRenderer>();
            view.Fan.sharedMaterial = material;
            view.Fan.shadowCastingMode = ShadowCastingMode.Off;

            var beam = new GameObject("Beam");
            beam.SetActive(false);
            beam.transform.SetParent(root, false);
            view.Beam = beam.AddComponent<Light>();
            view.Beam.type = LightType.Spot;
            view.Beam.spotAngle = gaze.HalfAngle * 2f;
            view.Beam.innerSpotAngle = gaze.HalfAngle * 1.2f;
            view.Beam.range = gaze.Range * 1.4f;
            beam.AddComponent<HDAdditionalLightData>();
            view.Beam.lightUnit = LightUnit.Candela;
            view.Beam.intensity = 0f;
            beam.SetActive(true);
            return views[gaze] = view;
        }

        public void Clear()
        {
            foreach (View view in views.Values)
            {
                Object.Destroy(view.Mesh);
                Object.Destroy(view.Fan.gameObject);
                Object.Destroy(view.Beam.gameObject);
            }
            views.Clear();
        }

        /// <param name="lamp">Where the creature's eye is.</param>
        public void Show(Gaze gaze, Vector3 lamp, float dt, float time)
        {
            if (!views.TryGetValue(gaze, out View view)) view = Make(gaze);
            view.Fade = Mathf.MoveTowards(view.Fade, gaze.Open ? 1f : 0f, dt * 1.5f);
            bool lit = view.Fade > 0f;
            view.Fan.enabled = view.Beam.enabled = lit;
            if (!lit) return;

            if (gaze.Open)
            {
                for (int ray = 0; ray <= Rays; ray++)
                {
                    float yaw = gaze.Yaw + (ray / (float)Rays * 2f - 1f) * gaze.HalfAngle, reach = Mathf.Max(gaze.Near, gaze.Reach(yaw));
                    Vector3 way = Gaze.Forward(yaw);
                    for (int ring = 0; ring <= Rings; ring++)
                    {
                        Vector3 at = gaze.Eye + way * Mathf.Lerp(gaze.Near, reach, ring / (float)Rings);
                        at.y = MarshMap.Surface(at.x, at.z) + 0.09f;
                        points[ring * (Rays + 1) + ray] = at;
                    }
                }
                view.Mesh.vertices = points;
                view.Mesh.RecalculateBounds();
                Vector3 middle = gaze.Eye + Gaze.Forward(gaze.Yaw) * Mathf.Lerp(gaze.Near, gaze.Range, 0.55f);
                middle.y = 0f;
                view.Beam.transform.SetPositionAndRotation(lamp, Quaternion.LookRotation(middle - lamp));
            }
            float alarm = gaze.Hunting ? 1f : gaze.Notice * 0.75f;
            Color colour = Color.Lerp(Calm, Hunting, alarm);
            // It pulses faster as it becomes surer.
            float pulse = 1f + 0.25f * alarm * Mathf.Sin(time * (6f + alarm * 10f));
            view.Beam.color = colour;
            view.Beam.intensity = view.Candela * view.Fade * pulse;
            colour.a = Mathf.Lerp(0.3f, 0.5f, alarm) * view.Fade * pulse;
            block.SetColor(ColourId, colour);
            view.Fan.SetPropertyBlock(block);
        }
    }
}
