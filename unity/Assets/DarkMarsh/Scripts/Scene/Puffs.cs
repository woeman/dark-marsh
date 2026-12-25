using UnityEngine;
using UnityEngine.Rendering;

namespace DarkMarsh
{
    /// <summary>A small pool of billboards for steam, mud spray and black fog breath.</summary>
    public sealed class Puffs
    {
        struct Puff { public Vector3 Position, Velocity; public float Age, Life, Size, Grow, Gravity, Turn, Alpha; public Color Tint; public bool FollowsDawn; }

        static readonly int ColourId = Shader.PropertyToID("_UnlitColor");
        readonly Puff[] puffs;
        readonly Transform[] cards;
        readonly MeshRenderer[] renderers;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        int next;

        public Puffs(int count, Transform parent)
        {
            puffs = new Puff[count];
            cards = new Transform[count];
            renderers = new MeshRenderer[count];
            Mesh quad = RigView.ToMesh(new Shape().Card(Vector3.zero, Vector3.right * 0.5f, Vector3.up * 0.5f));
            Material material = Materials.SeeThrough("Steam", Materials.Puff(), Color.white, 20, true);
            for (int i = 0; i < count; i++)
            {
                var card = new GameObject("Puff");
                card.transform.SetParent(parent, false);
                card.AddComponent<MeshFilter>().sharedMesh = quad;
                renderers[i] = card.AddComponent<MeshRenderer>();
                renderers[i].sharedMaterial = material;
                renderers[i].shadowCastingMode = ShadowCastingMode.Off;
                renderers[i].enabled = false;
                cards[i] = card.transform;
            }
        }

        void Add(Puff puff)
        {
            puff.Turn = Random.value * 360f;
            puffs[next] = puff;
            next = (next + 1) % puffs.Length;
        }

        public void Steam(Vector3 at, Vector3 push, float size) => Add(new Puff
        {
            Position = at, Velocity = push + Random.insideUnitSphere * 0.4f, Life = Random.Range(1.6f, 2.8f), Size = size, Grow = size * 1.3f,
            Gravity = -0.5f, Alpha = 0.55f, Tint = Color.white, FollowsDawn = true
        });

        public void Spray(Vector3 at, float strength, int count)
        {
            for (int i = 0; i < count; i++)
                Add(new Puff
                {
                    Position = at + Random.insideUnitSphere * strength * 0.25f,
                    Velocity = new Vector3(Random.Range(-1f, 1f), Random.Range(0.7f, 1.8f), Random.Range(-1f, 1f)) * strength,
                    Life = Random.Range(0.8f, 1.6f), Size = strength * Random.Range(0.25f, 0.6f), Grow = strength * 0.4f, Gravity = 9f, Alpha = 0.7f,
                    Tint = new Color(0.45f, 0.42f, 0.36f), FollowsDawn = true
                });
        }

        /// <summary>Breath breaking the surface over a diver.</summary>
        public void Bubble(Vector3 at) => Add(new Puff
        {
            Position = at + new Vector3(Random.Range(-0.25f, 0.25f), 0f, Random.Range(-0.25f, 0.25f)), Life = Random.Range(0.7f, 1.3f), Size = Random.Range(0.08f, 0.2f), Grow = 0.22f,
            Alpha = 0.8f, Tint = new Color(0.75f, 0.8f, 0.74f), FollowsDawn = true
        });

        /// <summary>The lantern showing through the water, so a diver is never lost from view.</summary>
        public void Glow(Vector3 at) => Add(new Puff { Position = at, Life = 0.5f, Size = 1.1f, Grow = 0.5f, Alpha = 0.5f, Tint = new Color(1.6f, 0.95f, 0.4f), FollowsDawn = true });

        public void BlackBreath(Vector3 at, Vector3 push, float size) => Add(new Puff
        {
            Position = at, Velocity = push, Life = Random.Range(3f, 5f), Size = size, Grow = size * 0.6f, Gravity = 0.25f, Alpha = 0.75f, Tint = new Color(0.004f, 0.004f, 0.006f)
        });

        public void Tick(float dt, Quaternion facing, Color dawn)
        {
            for (int i = 0; i < puffs.Length; i++)
            {
                ref Puff puff = ref puffs[i];
                bool alive = puff.Age < puff.Life;
                renderers[i].enabled = alive;
                if (!alive) continue;
                puff.Age += dt;
                puff.Velocity += Vector3.down * puff.Gravity * dt;
                puff.Velocity *= 1f - 0.6f * dt;
                puff.Position += puff.Velocity * dt;
                puff.Size += puff.Grow * dt;
                float life = Mathf.Clamp01(puff.Age / puff.Life);
                Color colour = puff.FollowsDawn ? puff.Tint * dawn : puff.Tint;
                colour.a = puff.Alpha * Mathf.Clamp01(life * 8f) * (1f - life);
                cards[i].SetPositionAndRotation(puff.Position, facing * Quaternion.Euler(0f, 0f, puff.Turn + life * 40f));
                cards[i].localScale = Vector3.one * puff.Size;
                block.SetColor(ColourId, colour);
                renderers[i].SetPropertyBlock(block);
            }
        }
    }
}
