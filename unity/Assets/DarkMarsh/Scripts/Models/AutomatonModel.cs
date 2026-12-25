using System;
using UnityEngine;

namespace DarkMarsh
{
    public enum AutomatonKind { Crawler, Warden }

    /// <summary>
    /// The smaller machines. A warden (3.4 m) is a sexton in a torn shroud, far too tall and thin, whose right arm is long enough
    /// to drag its shears along the ground behind it; its feet hang toes down like a hanged man's. A crawler (1.4 m) is a little
    /// shrine carried on six long limbs that end in human hands, with a death mask hung upside down over its door.
    /// Each has a fire sprite shut behind a pointed arch in its chest. Origin at the feet.
    /// </summary>
    public sealed class AutomatonModel : MachineRig
    {
        public readonly AutomatonKind Kind;
        public readonly Part Root, Body, Head;
        /// <summary>The two striking limbs, right first. A crawler's are its front pair.</summary>
        public readonly Part[] Arms = new Part[2], Forearms = new Part[2];
        /// <summary>A warden's thighs and shins.</summary>
        public readonly Part[] Legs = new Part[2], Shins = new Part[2];
        public readonly SpriteBody Sprite;
        readonly Part jaw, mask, skirt, bell, blade;
        readonly Part[] uppers = new Part[6], lowers = new Part[6], hands = new Part[6];

        public struct Pose
        {
            public float Time, Stride, StrideAmount;
            /// <summary>Degrees the head is turned from the body.</summary>
            public float Look;
            public float Anger, Flinch, Broken;
            /// <summary>0 at rest, 1 raised, 2 landed.</summary>
            public float Strike;
            /// <summary>1 while a crawler lies folded up in the water with only its candles showing.</summary>
            public float Folded;
            /// <summary>1 at the height of a warden's toll, head thrown back and pipes sounding.</summary>
            public float Toll;
            public bool Empty;
        }

        bool Small => Kind == AutomatonKind.Crawler;
        public Vector3 CageMiddle => Small ? new Vector3(0f, 0.02f, 0f) : new Vector3(0f, 0.56f, 0.02f);
        public float CageRadius => Small ? 0.22f : 0.3f;

        // A crawler's upper limb, lower limb and the height its wrists are carried at.
        const float Upper = 0.74f, Lower = 1.16f, Wrist = 0.115f;
        // A warden's hip height, leg bones, arm bones and the reach from its right elbow to the tip of the shears.
        const float Hip = 1.53f, Thigh = 0.80f, Shin = 0.83f, ArmBone = 0.80f, ShearReach = 1.98f, ShortArm = 0.56f, ShortFore = 0.52f;
        const float ShearTurn = 58f, Pivot = 1.02f;
        static readonly Vector3 ShearTip = new Vector3(0f, -ShearReach, 0f);

        public AutomatonModel(AutomatonKind kind) : base(kind == AutomatonKind.Crawler ? 19 : 23)
        {
            Kind = kind;
            Root = Add(kind.ToString(), null, Vector3.zero);
            Body = Add("Body", Root, new Vector3(0f, Small ? 0.72f : Hip, 0f));
            Head = Add("Head", Body, Small ? new Vector3(0f, 0.29f, 0.04f) : new Vector3(0f, 1.05f, 0.10f));
            Sprite = new SpriteBody(this, Body, CageMiddle + (Small ? new Vector3(0f, -0.05f, 0.13f) : new Vector3(0f, -0.05f, 0.01f)), Small ? 0.32f : 0.42f);
            if (Small)
            {
                mask = Add("Mask", Head, new Vector3(0f, 0.15f, 0.28f));
                jaw = Add("Jaw", mask, Vector3.zero);
                BuildCrawler();
            }
            else
            {
                jaw = Add("Jaw", Head, new Vector3(-0.13f, 0.27f, 0.11f));
                skirt = Add("Shroud", Body, Vector3.zero);
                bell = Add("Bell", Body, new Vector3(-0.33f, 1.13f, -0.30f));
                BuildWarden();
                blade = Add("Upper blade", Forearms[0], new Vector3(0f, -Pivot, 0f));
                ShearBlade(blade, Vector3.zero, 1f);
            }
            foreach (Part part in Parts) GothicCraft.ProjectPart(part, Small ? 1.8f : 1.15f);
            Apply(default);
        }

        // ---- shared craft ----

        /// <summary>A long bone with swollen ends.</summary>
        static void LongBone(Shape shape, Vector3 from, Vector3 to, float radius, Vector3 bow, int sides = 7)
        {
            Vector3 middle = (from + to) * 0.5f + bow;
            shape.Sweep(Curve.Through(9, from, Vector3.Lerp(from, middle, 0.5f) + bow * 0.25f, middle, Vector3.Lerp(to, middle, 0.5f) + bow * 0.25f, to),
                Curve.Radii(9, V(1.35f, 1.35f) * radius, V(1.05f, 0.95f) * radius, V(0.72f, 0.66f) * radius, V(1.0f, 0.95f) * radius, V(1.5f, 1.35f) * radius), Vector3.right, sides, 1.4f);
        }

        /// <summary>A strip of grave linen wound round a limb.</summary>
        static void Wrap(Shape shape, Vector3 from, Vector3 to, float radius, int turns, float width)
        {
            Vector3 along = (to - from).normalized, east = Vector3.Cross(along, Mathf.Abs(along.y) > 0.9f ? Vector3.forward : Vector3.up).normalized, north = Vector3.Cross(east, along);
            int count = turns * 7;
            shape.Surface(count, 2, false, (u, v) =>
            {
                float a = u * turns * Mathf.PI * 2f, w = (v - 0.5f) * width, slack = 1f + 0.12f * Mathf.Sin(a * 2.3f);
                return Vector3.Lerp(from, to, u) + along * w + (east * Mathf.Cos(a) + north * Mathf.Sin(a)) * (radius * slack * (v == 0.5f ? 1.08f : 1f));
            }, (from + to) * 0.5f, null, turns * 1.5f, 0.3f);
        }

        /// <summary>A ragged strip of cloth, thin at its torn end.</summary>
        static void Tatter(Shape shape, Vector3 root, Vector3 across, Vector3 fall, float width, int seed)
        {
            Vector3 out_ = Vector3.Cross(across, fall).normalized;
            shape.Surface(3, 8, false, (u, v) =>
            {
                float edge = 1f - 0.75f * v * v - 0.4f * Noise.Value(v * 7f + seed, u * 2f + seed * 1.7f) * v, sway = Mathf.Sin(v * 5f + seed) * 0.05f * v;
                return root + fall * (v * (1f - 0.12f * Mathf.Abs(u - 0.5f))) + across * ((u - 0.5f) * width * edge + sway) + out_ * (Mathf.Sin(v * 4f + seed * 2f + u * 2f) * width * 0.35f * v);
            }, root + fall * 0.5f - out_ * 5f, null, 0.5f, 1.2f);
        }

        /// <summary>Thin church candles of uneven height, standing in the wax they have lost.</summary>
        void Candles(Part part, Vector3 at, Vector2 spread, int count, float height, float thick)
        {
            part[Slot.Wax].Blob(at, new Vector3(spread.x * 1.1f, thick * 1.3f, spread.y * 1.15f), 0.4f, count, 6, 10);
            for (int i = 0; i < count; i++)
            {
                float a = i * 2.4f, far = i == 0 ? 0f : Mathf.Sqrt(i / (float)count);
                Vector3 root = at + new Vector3(Mathf.Cos(a) * spread.x * far, 0f, Mathf.Sin(a) * spread.y * far), tip = root + new Vector3(rng.Signed() * 0.015f, height * rng.Range(0.35f, 1f), rng.Signed() * 0.015f);
                float r = thick * rng.Range(0.75f, 1.15f);
                part[Slot.Wax].Tube(new[] { root, Vector3.Lerp(root, tip, 0.3f), Vector3.Lerp(root, tip, 0.8f), tip }, new[] { r * 1.7f, r * 1.05f, r, r * 1.12f }, 7, 0.2f, i + 3);
                if (i % 3 == 0) part[Slot.Wax].Blob(Vector3.Lerp(tip, root, 0.25f) + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r * 0.9f, new Vector3(r * 0.4f, (tip.y - root.y) * 0.26f, r * 0.4f), 0f, 0, 4, 5);
                part[Slot.Lantern].Blob(tip + Vector3.up * thick * 1.5f, new Vector3(0.36f, 1.25f, 0.36f) * thick, 0f, 0, 4, 5);
            }
        }

        /// <summary>
        /// The bones of a human hand from the wrist at the origin, fingers along +z and back of the hand up. Drop is how far the
        /// fingertips fall below the wrist.
        /// </summary>
        static void BoneHand(Shape bone, Vector3 at, Vector3 euler, float length, float drop, float spread, float side)
        {
            bone.Place(at, euler);
            bone.Blob(new Vector3(0f, 0f, 0.05f * length), new Vector3(0.13f, 0.075f, 0.15f) * length, 0.12f, 3, 5, 8);
            for (int f = 0; f < 5; f++)
            {
                bool thumb = f == 0;
                float turn = (thumb ? -58f : (f - 2.4f) * 15f) * spread * side * Mathf.Deg2Rad, long_ = length * (thumb ? 0.66f : f == 1 ? 0.95f : f == 2 ? 1.06f : f == 3 ? 1f : 0.8f);
                Vector3 out_ = new Vector3(Mathf.Sin(turn), 0f, Mathf.Cos(turn)), root = new Vector3((thumb ? -0.08f : (f - 2.4f) * 0.055f) * side, 0f, 0.06f) * length;
                // Knuckle, two finger joints and the nail bone, arched so that only the tip touches.
                Vector3 a = root + out_ * long_ * 0.40f + Vector3.up * (0.05f * length - drop * 0.12f), b = root + out_ * long_ * 0.70f + Vector3.up * (0.10f * length - drop * 0.25f), c = root + out_ * long_ * 0.90f + Vector3.up * (-drop * 0.62f), d = root + out_ * long_ * 0.97f + Vector3.down * drop;
                float r = length * (thumb ? 0.042f : 0.036f);
                bone.Tube(new[] { root, Vector3.Lerp(root, a, 0.5f), a, Vector3.Lerp(a, b, 0.5f), b, Vector3.Lerp(b, c, 0.5f), c, d },
                    new[] { r * 1.1f, r * 0.72f, r * 1.32f, r * 0.66f, r * 1.12f, r * 0.58f, r * 0.9f, r * 0.2f }, 6, 0f, 0, false, true, 1.4f);
            }
            bone.ResetPlace();
        }

        /// <summary>
        /// The arched door in front of the sprite: thin carved mouldings, dark behind, four bars of which two are bent out and one
        /// has snapped. Face gives the depth of the front at x and y from the middle.
        /// </summary>
        void Door(Part part, Vector3 middle, float halfW, float bottom, float spring, float apex, float scale, Func<float, float, float> face)
        {
            GothicCraft.PointedArch(part[Slot.Stone], middle, halfW * 1.16f, bottom, spring, apex + 0.10f * scale, face, 0f, V(0.10f, 0.13f) * scale, 24, 7);
            GothicCraft.PointedArch(part[Slot.Gilt], middle, halfW * 1.02f, bottom, spring, apex, face, 0.07f * scale, V(0.035f, 0.045f) * scale, 24, 6);
            Vector3 On(float x, float y, float lift) => middle + new Vector3(x, y, face(x, y) + lift);
            for (int i = 0; i < 4; i++)
            {
                float x = new[] { -0.74f, -0.36f, 0.36f, 0.74f }[i] * halfW, top = GothicCraft.ArchTop(x, halfW, spring, apex), bend = i == 1 ? -0.16f * halfW : i == 2 ? 0.10f * halfW : 0f, push = (i == 1 ? 0.22f : i == 2 ? 0.13f : 0.03f) * scale;
                Vector3[] path = Curve.Through(9, On(x, bottom, 0f), On(x + bend, Mathf.Lerp(bottom, top, 0.4f), push), On(x + bend * 0.7f, Mathf.Lerp(bottom, top, 0.7f), push * 0.8f), On(x, top, 0f));
                if (i == 1)
                {
                    // The snapped bar leaves a gap, and its lower half is bent out towards you.
                    part[Slot.DarkMetal].Tube(new[] { path[0], path[1], path[2], path[3] + new Vector3(-0.03f, 0f, 0.16f) * scale }, new[] { 0.034f * scale, 0.034f * scale, 0.032f * scale, 0.010f * scale }, 6);
                    part[Slot.DarkMetal].Tube(new[] { path[8], path[7], path[6] }, new[] { 0.034f * scale, 0.034f * scale, 0.012f * scale }, 6);
                }
                else part[Slot.DarkMetal].Tube(path, Curve.Taper(9, 0.034f * scale, 0.034f * scale), 6);
            }
            part[Slot.Stone].Sweep(new[] { On(-halfW * 1.3f, bottom, 0.03f * scale), On(-halfW * 0.5f, bottom, 0.08f * scale), On(halfW * 0.5f, bottom, 0.08f * scale), On(halfW * 1.3f, bottom, 0.03f * scale) }, Curve.Radii(4, V(0.09f, 0.10f) * scale, V(0.10f, 0.12f) * scale, V(0.09f, 0.10f) * scale), Vector3.up, 7, 0.8f);
        }

        /// <summary>The hunter's own face, pulled long: deep sockets, hollow cheeks and a jaw that hangs too far.</summary>
        static Vector3 Drawn(Vector3 p)
        {
            float x = Mathf.Abs(p.x), front = Mathf.Clamp01(p.z * 25f);
            float Near(float cx, float cy, float w, float h) { float dx = (x - cx) / w, dy = (p.y - cy) / h; return Mathf.Exp(-0.5f * (dx * dx + dy * dy)) * front; }
            p.z += -0.017f * Near(Face.EyeSpread, 0.112f, 0.016f, 0.015f) - 0.007f * Near(0.045f, 0.062f, 0.011f, 0.018f) + 0.004f * Near(0.030f, 0.137f, 0.016f, 0.005f);
            p.y = p.y < Face.EyeHeight ? Face.EyeHeight - (Face.EyeHeight - p.y) * 1.32f : Face.EyeHeight + (p.y - Face.EyeHeight) * 1.10f;
            return p;
        }

        static Vector3 OnFace(float x, float y) => Drawn(Face.Front(x, y, 1f));
        /// <summary>Where the lit eye burns, in the face's own space.</summary>
        static Vector3 LitEye => OnFace(Face.EyeSpread, 0.112f) + new Vector3(0f, 0f, 0.008f);

        /// <summary>
        /// A cracked death mask with two pits for eyes and one point of light in them. The jaw is a piece of its own, below a mouth
        /// that runs slanting across the whole face. Chin is the face's origin in each part's space.
        /// </summary>
        void DeathMask(Part face, Part jaw, Vector3 chin, Vector3 jawChin, Vector3 euler, float scale)
        {
            float Mouth(float x) => 0.0235f + x * 0.42f + (Noise.Value(x * 70f + 9f, 4f) - 0.5f) * 0.007f;
            Vector3 At(float turn, float polar) => Drawn(Face.Point(new Vector3(Mathf.Sin(polar) * Mathf.Sin(turn), Mathf.Cos(polar), Mathf.Sin(polar) * Mathf.Cos(turn)), 1f));
            // The angle down the face at which the mouth cuts it.
            float Cut(float turn)
            {
                float above = 0.9f, below = 3.0f;
                for (int i = 0; i < 14; i++) { float half = (above + below) * 0.5f; Vector3 p = At(turn, half); if (p.y > Mouth(p.x)) above = half; else below = half; }
                return above;
            }
            int across = Small ? 38 : 46;
            float Turn(float u) { float x = u * 2f - 1f; return (x * 0.62f + x * x * x * 0.38f) * 1.95f; }
            var cut = new float[across + 1];
            for (int i = 0; i <= across; i++) cut[i] = Cut(Turn(i / (float)across));
            face[Slot.OldBone].Place(chin, euler, scale).Surface(across, Small ? 25 : 30, false, (u, v) => At(Turn(u), Mathf.Lerp(0.02f, cut[Mathf.RoundToInt(u * across)] - 0.012f, v)), new Vector3(0f, 0.1f, 0f));
            jaw[Slot.OldBone].Place(jawChin, euler, scale).Surface(across, Small ? 8 : 12, false, (u, v) => At(Turn(u), Mathf.Lerp(cut[Mathf.RoundToInt(u * across)] + 0.012f, 3.1f, v)), new Vector3(0f, 0.04f, 0f));

            Frame f = Frame.At(chin, euler), j = Frame.At(jawChin, euler);
            Vector3 On(Frame frame, Vector3 p) => frame.Point(p * scale);
            Shape dark = face[Slot.Pupil];
            for (int s = -1; s <= 1; s += 2)
                dark.Place(On(f, OnFace(s * Face.EyeSpread, 0.111f) + new Vector3(s * 0.001f, 0f, -0.0030f)), euler).Blob(Vector3.zero, new Vector3(0.0225f, 0.0205f, 0.0100f) * scale, 0f, 0, 7, 12);
            dark.Place(On(f, new Vector3(0f, 0.115f, 0.010f)), euler).Blob(Vector3.zero, new Vector3(0.060f, 0.095f, 0.040f) * scale, 0f, 0, 7, 12);
            face[Slot.Eye].Place(On(f, LitEye), euler).Blob(Vector3.zero, new Vector3(0.0056f, 0.0070f, 0.0036f) * scale, 0f, 0, 6, 9);
            dark.ResetPlace();
            void Line(float thick, params Vector2[] keys)
            {
                var path = new Vector3[keys.Length * 3 - 2];
                for (int i = 0; i < path.Length; i++)
                {
                    int k = Mathf.Min(i / 3, keys.Length - 2);
                    Vector2 q = Vector2.Lerp(keys[k], keys[k + 1], i / 3f - k) + V(Noise.Value(i * 1.9f, thick * 9000f) - 0.5f, 0f) * 0.004f;
                    path[i] = On(f, OnFace(q.x, q.y));
                }
                dark.Tube(path, Curve.Taper(path.Length, thick * scale, thick * 0.3f * scale), 5);
            }
            // Cracks out of the dark eye, and the black tears that have run from it.
            Line(0.0016f, V(-0.032f, 0.120f), V(-0.022f, 0.150f), V(-0.034f, 0.176f), V(-0.018f, 0.210f));
            Line(0.0011f, V(-0.024f, 0.152f), V(-0.004f, 0.168f), V(0.006f, 0.192f));
            Line(0.0012f, V(0.044f, 0.104f), V(0.054f, 0.086f), V(0.050f, 0.064f));
            for (int k = 0; k < 4; k++) Line(0.0018f - k % 2 * 0.0006f, V(-0.040f + k * 0.0055f, 0.106f), V(-0.041f + k * 0.0062f, 0.088f), V(-0.040f + k * 0.0066f, 0.080f - k % 3 * 0.010f));

            // Behind the mouth, a wet throat and too many small teeth.
            face[Slot.Flesh].Place(On(f, new Vector3(0f, 0.030f, 0.030f)), euler).Blob(Vector3.zero, new Vector3(0.044f, 0.034f, 0.050f) * scale, 0.25f, 5, 7, 11);
            jaw[Slot.Flesh].Place(On(j, new Vector3(0f, 0.000f, 0.036f)), euler).Blob(Vector3.zero, new Vector3(0.034f, 0.014f, 0.046f) * scale, 0.25f, 8, 6, 10);
            for (int i = 0; i < 13; i++)
            {
                float a = Mathf.Lerp(-78f, 78f, i / 12f) * Mathf.Deg2Rad, x = Mathf.Sin(a) * 0.040f, z = 0.046f + Mathf.Cos(a) * 0.050f, y = Mouth(x), l = 0.011f + i * 7 % 5 * 0.0014f;
                face[Slot.Fang].Tube(new[] { On(f, new Vector3(x, y + 0.012f, z)), On(f, new Vector3(x, y + 0.006f, z)), On(f, new Vector3(x * 0.98f, y + 0.012f - l * 1.5f, z)) }, new[] { 0.0040f * scale, 0.0042f * scale, 0.0018f * scale }, 5);
                jaw[Slot.Fang].Tube(new[] { On(j, new Vector3(x, y - 0.014f, z - 0.005f)), On(j, new Vector3(x, y - 0.006f, z - 0.005f)), On(j, new Vector3(x * 0.98f, y - 0.014f + l, z - 0.005f)) }, new[] { 0.0040f * scale, 0.0040f * scale, 0.0020f * scale }, 5);
            }
        }

        // ---- crawler ----

        static float LimbTurn(int i) => (i / 2 == 0 ? 34f : i / 2 == 1 ? 88f : 142f) * (i % 2 == 0 ? 1f : -1f);
        static Vector3 Around(float turn) => new Vector3(Mathf.Sin(turn * Mathf.Deg2Rad), 0f, Mathf.Cos(turn * Mathf.Deg2Rad));

        void BuildCrawler()
        {
            const float wide = 0.245f, front = 0.30f, back = -0.36f, floor = -0.22f, eaves = 0.10f, ridge = 0.42f;
            Vector3 middle = new Vector3(0f, 0f, -0.03f);
            // Seen from the end the shrine is one tall pointed arch, narrow at the foot like a coffin.
            float Wide(float y) => y < eaves ? Mathf.Lerp(0.185f, wide, Mathf.Pow(Mathf.Clamp01((y - floor) / (eaves - floor)), 0.7f)) : wide * (1f - Mathf.Pow(Mathf.Clamp01((y - eaves) / (ridge - eaves)), 1.7f));
            float Sag(float z) => Mathf.Sin(Mathf.InverseLerp(back, front, z) * Mathf.PI) * 0.035f;
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * wide;
                Body[Slot.Stone].Surface(7, 4, false, (u, v) => { float y = Mathf.Lerp(floor, eaves, v); return new Vector3(s * (Wide(y) + (Noise.Value(u * 5f, v * 4f + s) - 0.5f) * 0.02f), y, Mathf.Lerp(back, front, u)); }, middle, null, 1f, 1f);
                Body[Slot.OldBrass].Surface(12, 10, false, (u, v) =>
                {
                    // Rows of tiles, each lifting a little over the one below, sagging along the ridge.
                    float row = v * 5f, step = (row - Mathf.Floor(Mathf.Min(row, 4.999f))) * 0.016f, z = Mathf.Lerp(back - 0.04f, front + 0.05f, u), y = Mathf.Lerp(eaves - 0.03f, ridge, v);
                    return new Vector3(s * (Wide(y) + 0.032f * (1f - v) + 0.014f - step), y + 0.012f - step * 0.5f - Sag(z) * v, z);
                }, middle, null, 3f, 1.5f);
                Body[Slot.Stone].Sweep(new[] { new Vector3(x * 1.10f, eaves - 0.02f, back - 0.03f), new Vector3(x * 1.10f, eaves - 0.025f, 0f), new Vector3(x * 1.10f, eaves - 0.02f, front + 0.03f) }, Curve.Radii(3, V(0.028f, 0.022f), V(0.028f, 0.022f)), Vector3.up, 6, 1f);
                // A soaked pall has been thrown over the back and hangs down past the floor in tongues.
                Body[Slot.Shroud].Surface(24, 10, false, (u, v) =>
                {
                    float z = Mathf.Lerp(back - 0.07f, 0.10f, u), fold = Mathf.Sin(u * 21f + s) * 0.5f + Mathf.Sin(u * 9f) * 0.5f, torn = 1f - 0.60f * Noise.Value(u * 9f + s * 3f, 2f) - 0.25f * Noise.Value(u * 23f, 7f);
                    float over = Mathf.Clamp01(v / 0.5f), fall = Mathf.Max(0f, v - 0.5f) / 0.5f, y = Mathf.Lerp(ridge, eaves - 0.02f, Mathf.Pow(over, 1.4f));
                    return new Vector3(s * (Wide(y) + 0.055f * over + 0.010f + fold * 0.012f * over + fall * (0.03f * fold - 0.01f)), y + 0.020f - Sag(z) * (1f - over) - fall * 0.60f * torn, z + fall * 0.03f * Mathf.Sin(u * 13f));
                }, middle, null, 2f, 2f);
                // Ribs have grown out over the roof from the backbone, and hold it shut.
                for (int k = 0; k < 4; k++)
                {
                    float z = 0.20f - k * 0.155f;
                    var rib = new Vector3[8];
                    for (int i = 0; i < 8; i++) { float v = i / 7f, y = Mathf.Lerp(ridge - 0.01f, -0.10f - k % 2 * 0.05f, Mathf.Pow(v, 1.3f)); rib[i] = new Vector3(s * (Wide(y) + 0.045f + 0.030f * Mathf.Sin(v * Mathf.PI) - 0.035f * Mathf.Max(0f, v - 0.75f) * 4f), y + 0.02f * (1f - v), z + 0.05f * v); }
                    Body[Slot.OldBone].Tube(rib, new[] { 0.014f, 0.013f, 0.012f, 0.011f, 0.012f, 0.011f, 0.009f, 0.003f }, 6);
                }
            }
            bool Hole(Vector3 p, float margin) => GothicCraft.InArch(p.x, p.y - CageMiddle.y, 0.150f, -0.185f, 0.0f, 0.195f, margin);
            Vector3 Gable(float u, float v, float z, float size) { float y = Mathf.Lerp(floor, ridge * size, v), w = Wide(y); return new Vector3((u * 2f - 1f) * w * size, y, z); }
            Body[Slot.Stone].Surface(22, 20, false, (u, v) => Gable(u, v, front, 1f), middle, p => !Hole(p, 0.012f), 1f, 1f);
            Body[Slot.Stone].Surface(4, 8, false, (u, v) => Gable(u, v, back, 1f), middle, null, 1f, 1f);
            // The dark room behind the door.
            Body[Slot.Shroud].Surface(14, 8, false, (u, v) =>
            {
                float a = Mathf.Lerp(-90f, 90f, u) * Mathf.Deg2Rad;
                return new Vector3(Mathf.Sin(a) * 0.19f, Mathf.Lerp(floor + 0.01f, 0.27f, v), front - 0.01f - Mathf.Cos(a) * 0.36f);
            }, new Vector3(0f, 0f, 3f), null, 1f, 1f);
            Body[Slot.Shroud].Box(new Vector3(0f, floor + 0.01f, 0.08f), new Vector3(0.40f, 0.02f, 0.42f));
            Body[Slot.Furnace].Blob(CageMiddle + new Vector3(0f, -0.21f, 0.17f), new Vector3(0.13f, 0.030f, 0.09f), 0.35f, 3, 5, 9);
            Door(Body, CageMiddle, 0.150f, -0.185f, 0.0f, 0.195f, 0.26f, (x, y) => front + 0.012f);
            // A backbone lies along the ridge, and runs on into the neck of the mask.
            for (int k = 0; k < 10; k++)
            {
                float z = Mathf.Lerp(back - 0.02f, front - 0.09f, k / 9f);
                Vector3 at = new Vector3(0f, ridge - Sag(z) + 0.012f, z);
                Body[Slot.OldBone].Blob(at, new Vector3(0.030f, 0.026f, 0.026f), 0.15f, k, 4, 7);
                Body[Slot.OldBone].Tube(new[] { at, at + new Vector3(0f, 0.045f, -0.018f) }, new[] { 0.013f, 0.004f }, 4);
            }
            // Candles along the back of the roof, their wax run down over the tiles.
            Candles(Body, new Vector3(0f, ridge - 0.02f, -0.19f), new Vector2(0.075f, 0.13f), 7, 0.24f, 0.016f);
            Candles(Body, new Vector3(0.155f, 0.32f, -0.03f), new Vector2(0.04f, 0.07f), 3, 0.17f, 0.014f);
            Candles(Body, new Vector3(-0.165f, 0.31f, -0.20f), new Vector2(0.04f, 0.07f), 3, 0.15f, 0.015f);
            for (int k = 0; k < 9; k++)
            {
                float s = k % 2 == 0 ? 1f : -1f, z = -0.33f + k * 0.042f, down = rng.Range(0.4f, 1f);
                Vector3 On(float v) => new Vector3(s * (Wide(Mathf.Lerp(ridge, eaves, v)) + 0.05f * v + 0.022f), Mathf.Lerp(ridge, eaves, v) + 0.014f, z);
                Body[Slot.Wax].Tube(new[] { On(0f), On(down * 0.4f), On(down * 0.8f), On(down) }, new[] { 0.018f, 0.012f, 0.010f, 0.014f }, 5);
            }
            // Under the floor, the wet thing that wears the shrine.
            Body[Slot.Flesh].Blob(new Vector3(0f, -0.235f, -0.04f), new Vector3(0.25f, 0.085f, 0.32f), 0.30f, 7, 8, 14);
            for (int k = 0; k < 5; k++)
                Tatter(Body[Slot.Cloth], new Vector3((k - 2) * 0.09f, -0.27f, -0.18f + k % 3 * 0.13f), Quarter(k * 40f), Vector3.down * (0.14f + k % 3 * 0.07f), 0.07f, 3 + k);

            // The mask hangs upside down on a stalk of neck bones that comes out from under the gable.
            for (int k = 0; k < 5; k++)
            {
                float v = k / 4f;
                Head[Slot.OldBone].Blob(new Vector3(0f, Mathf.Lerp(0.05f, 0.17f, v), Mathf.Lerp(0.05f, 0.17f, v)), new Vector3(0.036f, 0.022f, 0.028f), 0.2f, k, 5, 7);
            }
            Head[Slot.Flesh].Tube(Curve.Through(6, new Vector3(0.012f, 0.0f, -0.02f), new Vector3(0.03f, 0.10f, 0.10f), new Vector3(0f, 0.16f, 0.20f)), Curve.Taper(6, 0.034f, 0.026f), 7, 0.1f, 4);
            const float size = 1.7f, tilt = 168f;
            // The lit eye sits on the middle line, where the beam starts, so the face itself hangs a little to one side.
            Vector3 chin = -Frame.At(Vector3.zero, new Vector3(0f, 0f, tilt)).Direction(LitEye * size);
            DeathMask(mask, jaw, chin, chin, new Vector3(0f, 0f, tilt), size);
            // Grave linen is wound about the head behind it, and has come loose.
            Frame turned = Frame.At(chin, new Vector3(0f, 0f, tilt));
            mask[Slot.Cloth].Place(chin, new Vector3(0f, 0f, tilt), size).Surface(22, 8, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, open = Mathf.Max(0f, Mathf.Cos(v * Mathf.PI * 0.5f)), fold = 1f + 0.05f * Mathf.Sin(a * 3f + v * 14f) + 0.10f * (Noise.Value(Mathf.Cos(a) * 3f + 5f, Mathf.Sin(a) * 3f + 5f, v * 4f) - 0.5f);
                return new Vector3(Mathf.Sin(a) * 0.076f * open * fold, 0.108f + Mathf.Cos(a) * 0.146f * Mathf.Pow(open, 0.8f) * fold, 0.008f - v * 0.105f);
            }, new Vector3(0f, 0.1f, 0f), null, 3f, 1f);
            for (int k = 0; k < 4; k++) Tatter(mask[Slot.Cloth], turned.Point(new Vector3((k - 1.5f) * 0.045f, k % 3 * 0.02f - 0.01f, -0.04f) * size), Vector3.right, new Vector3((k - 1.5f) * 0.05f, -0.26f - k % 2 * 0.12f, -0.07f), 0.055f, k + 40);

            for (int i = 0; i < 6; i++)
            {
                float s = i % 2 == 0 ? 1f : -1f;
                Vector3 out_ = Around(LimbTurn(i));
                Part upper = uppers[i] = Add("Limb " + (i + 1), Body, new Vector3(s * (0.235f + 0.03f * Mathf.Abs(out_.x)), -0.20f, out_.z * 0.30f - 0.04f));
                Part lower = lowers[i] = Add("Forelimb " + (i + 1), upper, new Vector3(0f, -Upper, 0f));
                Part hand = hands[i] = Add("Hand " + (i + 1), lower, new Vector3(0f, -Lower, 0f));
                if (i < 2) { Arms[i] = upper; Forearms[i] = lower; }
                upper[Slot.Flesh].Tube(new[] { new Vector3(0f, 0.03f, 0f), new Vector3(0f, -0.06f, 0f), new Vector3(0f, -0.20f, 0f) }, new[] { 0.055f, 0.050f, 0.018f }, 8, 0.2f, i);
                LongBone(upper[Slot.DarkMetal], new Vector3(0f, -0.04f, 0f), new Vector3(0f, -Upper, 0f), 0.026f, new Vector3(0f, 0f, 0.020f), 8);
                Wrap(upper[Slot.Cloth], new Vector3(0f, -0.24f - i % 3 * 0.10f, 0.012f), new Vector3(0f, -0.52f - i % 2 * 0.07f, 0.012f), 0.031f, 5, 0.085f);
                // Elbow, then the paired bones of a forearm.
                lower[Slot.OldBone].Blob(Vector3.zero, new Vector3(0.040f, 0.048f, 0.042f), 0.12f, i, 6, 9);
                LongBone(lower[Slot.OldBone], new Vector3(s * 0.014f, -0.02f, 0.004f), new Vector3(s * 0.016f, -Lower, 0f), 0.019f, new Vector3(s * 0.010f, 0f, 0.022f));
                LongBone(lower[Slot.OldBone], new Vector3(-s * 0.014f, -0.02f, -0.008f), new Vector3(-s * 0.014f, -Lower, -0.004f), 0.014f, new Vector3(-s * 0.010f, 0f, -0.004f), 6);
                if (i % 2 == 0) Wrap(lower[Slot.Cloth], new Vector3(0f, -0.70f, 0.012f), new Vector3(0f, -0.98f, 0.006f), 0.033f, 5, 0.085f);
                BoneHand(hand[Slot.OldBone], Vector3.zero, Vector3.zero, i < 2 ? 0.34f : 0.30f, Wrist, 1f, s);
            }
        }

        // ---- warden ----

        /// <summary>The oval of a warden's chest at a height above its hips.</summary>
        static Vector2 ChestSize(float y)
        {
            float v = Mathf.Clamp01((y - 0.12f) / 0.86f);
            return new Vector2(Mathf.Lerp(0.16f, 0.265f, Mathf.Sin(v * Mathf.PI * 0.62f)) * (1f - 0.35f * Mathf.Pow(v, 6f)), Mathf.Lerp(0.13f, 0.215f, Mathf.Sin(v * Mathf.PI * 0.7f)));
        }

        /// <summary>One blade of the shears, from the pivot down. Side is which way its back faces.</summary>
        static void ShearBlade(Part part, Vector3 at, float side)
        {
            const float length = ShearReach - Pivot;
            part[Slot.DarkMetal].Place(at, new Vector3(0f, ShearTurn, 0f)).Surface(5, 22, true, (u, v) =>
            {
                // A flat blade: thick straight back, hollow-ground edge with old notches, long point.
                float wide = Mathf.Lerp(0.062f, 0.135f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(v * 3.2f))) * Mathf.Pow(1f - Mathf.Pow(v, 3.2f), 0.8f) + 0.001f, bite = Noise.Value(v * 26f, side * 3f + 8f) > 0.72f ? 0.020f : 0f;
                Vector2 p = u < 0.1f ? V(0.012f, 0f) : u < 0.3f ? V(0.009f, 0.3f) : u < 0.5f ? V(0f, 1f) : u < 0.7f ? V(-0.009f, 0.3f) : V(-0.012f, 0f);
                float z = side * (p.y * wide - (p.y >= 1f ? Mathf.Min(bite, wide * 0.5f) : 0f)) - side * v * v * 0.02f;
                return new Vector3(p.x * (1f - v * 0.8f) + side * 0.011f, -length * v, z);
            }, new Vector3(side * 0.011f, -length * 0.5f, side * 0.04f), null, 1f, 3f);
        }

        void BuildWarden()
        {
            // Spine and pelvis, bare between the shroud and the ribs.
            for (int k = 0; k < 13; k++)
            {
                float y = -0.02f + k * 0.088f;
                Vector3 at = new Vector3(0f, y, Mathf.Lerp(-0.02f, -0.185f, Mathf.Sin(Mathf.Clamp01(y / 0.9f) * Mathf.PI * 0.75f)));
                Body[Slot.OldBone].Blob(at, new Vector3(0.045f, 0.034f, 0.045f), 0.15f, k, 5, 8);
                Body[Slot.OldBone].Tube(new[] { at, at + new Vector3(0f, -0.035f, -0.085f) }, new[] { 0.018f, 0.006f }, 4);
            }
            Body[Slot.DarkMetal].Sweep(Curve.Through(7, new Vector3(-0.17f, 0f, 0f), new Vector3(0f, -0.05f, 0.01f), new Vector3(0.17f, 0f, 0f)), Curve.Radii(7, V(0.05f, 0.06f), V(0.07f, 0.085f), V(0.05f, 0.06f)), Vector3.up, 9, 0.8f);
            for (int k = 0; k < 4; k++)
                Body[Slot.Flesh].Tube(Curve.Through(6, new Vector3((k - 1.5f) * 0.075f, 0.24f, 0.05f), new Vector3((k - 1.5f) * 0.045f, 0.10f, 0.03f + k % 2 * 0.03f), new Vector3((k - 1.5f) * 0.07f, -0.05f, 0.02f)), Curve.Taper(6, 0.026f, 0.018f), 6, 0.15f, k);

            // A narrow rib cage that parts in front into a pointed arch. Darkness inside.
            const float halfW = 0.165f, bottom = -0.30f, spring = 0.05f, apex = 0.33f;
            Vector3 On(float turn, float y, float lift) { Vector2 r = ChestSize(y); float a = turn * Mathf.Deg2Rad; return new Vector3(Mathf.Sin(a) * (r.x + lift), y, Mathf.Cos(a) * (r.y + lift)); }
            float Front(float x, float y) { Vector2 r = ChestSize(y + CageMiddle.y); float n = Mathf.Clamp(x / r.x, -0.93f, 0.93f); return Mathf.Sqrt(1f - n * n) * r.y - CageMiddle.z; }
            Vector3 inside = new Vector3(0f, 0.56f, 0f);
            Body[Slot.Shroud].Surface(30, 16, true, (u, v) => On(u * 360f, Mathf.Lerp(0.18f, 0.99f, v), -0.014f), inside, p => p.z < 0f || !GothicCraft.InArch(p.x, p.y - CageMiddle.y, halfW, bottom, spring, apex, 0.012f), 1f, 1f);
            Body[Slot.Shroud].Surface(20, 14, false, (u, v) => On(Mathf.Lerp(64f, 296f, u), Mathf.Lerp(0.18f, 0.99f, v), -0.03f), new Vector3(0f, 0.56f, 6f), null, 1f, 1f);
            Body[Slot.Shroud].Place(new Vector3(0f, 0.205f, 0f)).Lathe(14, false, V(0.02f, 0f), V(0.15f, 0.004f), V(0.02f, 0.01f));
            Body[Slot.Furnace].Blob(new Vector3(0f, 0.225f, 0.06f), new Vector3(0.13f, 0.035f, 0.09f), 0.35f, 3, 5, 9);
            for (int s = -1; s <= 1; s += 2)
                for (int r = 0; r < 9; r++)
                {
                    float y = 0.25f + r * 0.082f, reach = GothicCraft.ArchTop(0f, 1f, 0f, 1f), jamb = y - CageMiddle.y, open = 0f;
                    // Each rib stops where the arch cuts it, except two that never grew back.
                    for (float x = halfW * 1.12f; x > 0f; x -= 0.01f) if (GothicCraft.InArch(x, jamb, halfW * 1.12f, bottom, spring, apex + 0.04f)) { open = x; break; }
                    float end = Mathf.Asin(Mathf.Clamp(open / ChestSize(y).x, 0f, 0.97f)) * Mathf.Rad2Deg + (s > 0 && r == 6 ? 40f : s < 0 && r == 2 ? 52f : 0f);
                    var path = new Vector3[11];
                    for (int k = 0; k <= 10; k++)
                    {
                        float turn = Mathf.Lerp(174f, end, k / 10f);
                        path[k] = On(s * turn, y + Mathf.Sin(k / 10f * Mathf.PI) * 0.045f - k / 10f * 0.05f * reach, 0.012f);
                    }
                    Body[Slot.OldBone].Sweep(path, Curve.Radii(11, V(0.017f, 0.012f), V(0.022f, 0.011f), V(0.017f, 0.012f)), Vector3.up, 6, 1.4f);
                }
            Door(Body, CageMiddle, halfW, bottom, spring, apex, 0.32f, (x, y) => Front(x, y) + 0.022f);
            // Neck: cords and bones running up into the dark of the hood.
            Body[Slot.Flesh].Tube(Curve.Through(6, new Vector3(0f, 0.92f, -0.05f), new Vector3(0f, 1.03f, 0.02f), new Vector3(0f, 1.14f, 0.12f)), Curve.Taper(6, 0.070f, 0.055f), 9, 0.25f, 4);

            // The mantle: soaked cloth over the shoulders, open down the front, torn long at the back.
            Body[Slot.Shroud].Surface(60, 18, false, (u, v) =>
            {
                float turn = Mathf.Lerp(26f, 334f, u) * Mathf.Deg2Rad, side = Mathf.Abs(Mathf.Sin(turn)), rear = Mathf.Max(0f, -Mathf.Cos(turn));
                float fold = Mathf.Sin(turn * 11f + Mathf.Sin(turn * 3f)) * 0.020f * v + (Noise.Value(turn * 2f, v * 3f) - 0.5f) * 0.05f * v;
                float over = Mathf.Sin(Mathf.Clamp01(v * 2.1f) * Mathf.PI * 0.5f), torn = 1f - 0.40f * Noise.Value(turn * 4.5f, 3f) - 0.12f * Noise.Value(turn * 17f, 5f);
                float x = Mathf.Lerp(0.12f, 0.37f, over) + fold, z = Mathf.Lerp(0.11f, 0.25f, over) + fold + 0.05f * rear * v;
                float y = 1.10f - 0.11f * Mathf.Pow(over, 2f) - Mathf.Pow(Mathf.Max(0f, v - 0.28f) / 0.72f, 1.1f) * Mathf.Lerp(0.34f, 0.85f, rear) * torn * (0.75f + 0.25f * side);
                return new Vector3(Mathf.Sin(turn) * x, y, Mathf.Cos(turn) * z - 0.02f);
            }, new Vector3(0f, 0.7f, 0f), null, 3f, 1.5f);
            Body[Slot.Rope].Tube(Curve.Through(13, new Vector3(-0.17f, 1.02f, 0.13f), new Vector3(-0.09f, 0.97f, 0.20f), new Vector3(0f, 0.955f, 0.215f), new Vector3(0.09f, 0.97f, 0.20f), new Vector3(0.17f, 1.02f, 0.13f)), Curve.Taper(13, 0.013f, 0.013f), 6, 0.3f, 2);

            // The shroud below the waist hangs from its own part, so it stays upright when the body stoops.
            Vector3 Skirt(float u, float v, float lift, float far)
            {
                float turn = Mathf.Lerp(24f, 336f, u) * Mathf.Deg2Rad, rear = Mathf.Max(0f, -Mathf.Cos(turn));
                float fold = Mathf.Sin(turn * 10f + Mathf.Sin(turn * 2f) * 1.5f) * 0.030f * (0.25f + v) + (Noise.Value(turn * 2.2f + 7f, v * 2.5f) - 0.5f) * 0.08f * v;
                float torn = 1f - 0.34f * Noise.Value(turn * 4f + 11f, 1f) - 0.12f * Noise.Value(turn * 19f, 2f) - 0.42f * Mathf.Pow(Noise.Value(turn * 9f + 3f, 6f), 5f);
                float length = Mathf.Lerp(1.10f, 1.56f, Mathf.Clamp01(rear * 1.4f)) * far * Mathf.Lerp(1f, torn, v * v * (rear > 0.6f ? 0.45f : 1f));
                float x = Mathf.Lerp(0.135f, 0.31f, Mathf.Pow(v, 0.7f)) + fold + lift * v, z = Mathf.Lerp(0.105f, 0.27f, Mathf.Pow(v, 0.8f)) + fold + lift * v + rear * v * v * 0.34f;
                return new Vector3(Mathf.Sin(turn) * x, 0.13f - length * v, Mathf.Cos(turn) * z);
            }
            skirt[Slot.Shroud].Surface(84, 18, false, (u, v) => Skirt(u, v, 0f, 1f), new Vector3(0f, -0.6f, 0f), null, 4f, 3f);
            skirt[Slot.Cloth].Surface(40, 12, false, (u, v) => Skirt(u, v, -0.05f, 0.80f), new Vector3(0f, -0.6f, 0f), null, 3f, 2f);
            for (int k = 0; k < 9; k++)
            {
                float turn = (k * 37f + 30f) % 300f + 30f;
                Tatter(skirt[k % 3 == 0 ? Slot.Cloth : Slot.Shroud], Around(turn) * 0.30f + new Vector3(0f, -0.72f - k % 4 * 0.07f, 0f), Around(turn + 90f), new Vector3(0f, -0.42f - k % 3 * 0.09f, 0f) + Around(turn) * 0.05f, 0.10f, k + 5);
            }
            // A rope belt with the keys of every grave it has dug.
            var belt = new Vector3[25];
            for (int i = 0; i < 25; i++) { Vector3 p = Around(i % 24 * 15f); belt[i] = new Vector3(p.x * 0.150f, 0.07f - 0.03f * p.z, p.z * 0.120f); }
            skirt[Slot.Rope].Tube(belt, Curve.Taper(25, 0.016f, 0.016f), 6, 0.3f, 3, false, false);
            skirt[Slot.Rope].Tube(Curve.Through(7, new Vector3(-0.07f, 0.05f, 0.115f), new Vector3(-0.10f, -0.20f, 0.20f), new Vector3(-0.09f, -0.42f, 0.23f)), Curve.Taper(7, 0.012f, 0.009f), 5);
            for (int k = 0; k < 5; k++)
            {
                Vector3 top = new Vector3(-0.09f, -0.42f, 0.23f), foot = top + new Vector3((k - 2) * 0.030f, -0.16f - k % 2 * 0.03f, (k % 3 - 1) * 0.02f);
                skirt[Slot.OldBrass].Tube(new[] { top, foot }, new[] { 0.007f, 0.006f }, 5);
                skirt[Slot.OldBrass].Box(foot + new Vector3(0.014f, 0.012f, 0f), new Vector3(0.026f, 0.030f, 0.007f));
            }

            // Hood: a tall point that leans back and to one side, open in a narrow arch with nothing to see inside but the mask.
            float Open(float y) => y < 0.02f ? 34f : y < 0.36f ? Mathf.Lerp(34f, 50f, (y - 0.02f) / 0.34f) : 50f * Mathf.Pow(Mathf.Clamp01((0.60f - y) / 0.24f), 0.55f);
            Vector3 Hood(float u, float v, float lift)
            {
                float y = Mathf.Lerp(-0.13f, 0.84f, v), up = Mathf.Clamp01((y - 0.34f) / 0.50f), low = Mathf.Clamp01((0.1f - y) / 0.23f), open = Open(y), turn = Mathf.Lerp(open, 360f - open, u) * Mathf.Deg2Rad;
                float cos = Mathf.Cos(turn), sin = Mathf.Sin(turn), wide = 0.180f * Mathf.Pow(1f - up, 0.80f) + 0.05f * low + 0.004f, fore = 0.325f * Mathf.Pow(1f - up, 1.05f) - 0.09f * low + 0.004f, aft = 0.17f * Mathf.Pow(1f - up, 0.9f) + 0.05f * low + 0.004f;
                float fold = 1f + (Noise.Value(turn * 2.5f, y * 5f + 20f) - 0.5f) * 0.20f + Mathf.Sin(turn * 9f) * 0.03f * low;
                return new Vector3(Mathf.Sign(sin) * Mathf.Pow(Mathf.Abs(sin), 0.8f) * (wide + lift) * fold - 0.04f * (1f - low) + 0.09f * up * up, y, Mathf.Sign(cos) * Mathf.Pow(Mathf.Abs(cos), cos > 0f ? 0.42f : 0.9f) * (cos > 0f ? fore + lift : aft + lift) * (cos > 0f ? 1f : fold) - 0.17f * Mathf.Pow(up, 1.6f));
            }
            Head[Slot.Shroud].Surface(44, 30, false, (u, v) => Hood(u, v, 0f), new Vector3(0f, 0.3f, 0f), null, 3f, 2f);
            var rim = new Vector3[41];
            for (int i = 0; i <= 40; i++) { float v = i <= 20 ? i / 20f : (40 - i) / 20f; rim[i] = Hood(i <= 20 ? 0f : 1f, Mathf.Lerp(0.03f, 0.785f, v), 0.004f); }
            Head[Slot.Shroud].Tube(rim, Curve.Taper(41, 0.015f, 0.015f), 6, 0.2f, 5, false, false);
            const float size = 1.42f;
            var faceTurn = new Vector3(4f, 10f, 8f);
            Vector3 chin = new Vector3(0f, 0.34f, 0.215f) - Frame.At(Vector3.zero, faceTurn).Direction(LitEye * size);
            DeathMask(Head, jaw, chin, chin - jaw.RestPosition, faceTurn, size);

            // Three organ pipes strapped to its back, uneven as broken teeth, and a small bell on a crook.
            OrganPipes();
            Body[Slot.DarkMetal].Tube(Curve.Through(11, new Vector3(-0.16f, 0.66f, -0.27f), new Vector3(-0.21f, 1.08f, -0.33f), new Vector3(-0.27f, 1.27f, -0.32f), new Vector3(-0.34f, 1.25f, -0.30f), new Vector3(-0.33f, 1.13f, -0.30f)), Curve.Taper(11, 0.017f, 0.012f), 7);
            bell[Slot.OldBrass].Lathe(14, false, V(0.082f, -0.185f), V(0.074f, -0.175f), V(0.058f, -0.13f), V(0.047f, -0.07f), V(0.036f, -0.035f), V(0.012f, -0.02f));
            bell[Slot.DarkMetal].Tube(new[] { new Vector3(0f, 0.02f, 0f), new Vector3(0f, -0.03f, 0f) }, new[] { 0.010f, 0.014f }, 6);
            LongBone(bell[Slot.OldBone], new Vector3(0f, -0.12f, 0f), new Vector3(0.01f, -0.235f, 0f), 0.012f, Vector3.zero, 5);

            BuildWardenLimbs();
        }

        void OrganPipes()
        {
            for (int k = 0; k < 3; k++)
            {
                float r = 0.044f - k * 0.006f;
                Vector3 foot = new Vector3(0.02f + k * 0.085f, 0.36f + k * 0.06f, -0.27f), top = foot + new Vector3(0.05f + k * 0.035f, 1.02f - k * 0.21f, -0.13f - k * 0.02f), along = (top - foot).normalized;
                Body[Slot.OldBrass].Tube(new[] { foot, foot + along * 0.10f, foot + along * 0.13f, Vector3.Lerp(foot, top, 0.6f), top }, new[] { r * 0.4f, r * 0.95f, r, r, r * 0.97f }, 11, 0f, 0, true, false);
                Body[Slot.Pupil].Blob(top - along * 0.012f, new Vector3(r * 0.9f, 0.012f, r * 0.9f), 0f, 0, 4, 9);
                // The mouth of the pipe, cut like lips.
                Body[Slot.Pupil].Blob(foot + along * 0.19f + Vector3.back * r * 0.86f, new Vector3(r * 0.62f, r * 0.42f, r * 0.25f), 0f, 0, 5, 8);
                for (int s = -1; s <= 1; s += 2) Body[Slot.OldBrass].Blob(foot + along * (0.19f + s * r * 0.48f) + Vector3.back * r * 0.92f, new Vector3(r * 0.72f, r * 0.16f, r * 0.24f), 0f, 0, 5, 8);
            }
            foreach (float y in new[] { 0.60f, 0.86f })
                Body[Slot.Rope].Tube(Curve.Through(9, new Vector3(-0.16f, y, -0.20f), new Vector3(0f, y, -0.33f), new Vector3(0.16f, y - 0.01f, -0.36f), new Vector3(0.27f, y, -0.30f), new Vector3(0.25f, y, -0.12f)), Curve.Taper(9, 0.012f, 0.012f), 5, 0.3f, 7);
        }

        void BuildWardenLimbs()
        {
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? 1f : -1f, upper = i == 0 ? ArmBone : ShortArm, fore = i == 0 ? 0.80f : ShortFore;
                Part arm = Arms[i] = Add(i == 0 ? "Shear arm" : "Withered arm", Body, new Vector3(s * 0.285f, 0.93f, -0.02f));
                Part lower = Forearms[i] = Add(i == 0 ? "Shear forearm" : "Withered forearm", arm, new Vector3(0f, -upper, 0f));
                arm[Slot.DarkMetal].Blob(Vector3.zero, new Vector3(0.062f, 0.070f, 0.062f), 0.1f, i, 7, 10);
                LongBone(arm[Slot.DarkMetal], Vector3.zero, new Vector3(0f, -upper, 0f), i == 0 ? 0.036f : 0.029f, new Vector3(0f, 0f, 0.012f), 9);
                arm[Slot.Flesh].Tube(Curve.Through(7, new Vector3(0f, -0.02f, 0.035f), new Vector3(0.012f, -upper * 0.42f, 0.040f), new Vector3(0f, -upper * 0.94f, 0.018f)), new[] { 0.016f, 0.021f, 0.027f, 0.028f, 0.024f, 0.016f, 0.010f }, 6, 0.2f, i + 3);
                Wrap(arm[Slot.Cloth], new Vector3(0f, -upper * 0.40f, 0.012f), new Vector3(0f, -upper * 0.86f, 0.010f), i == 0 ? 0.046f : 0.040f, 6, 0.075f);
                // Loose sleeve ends blow about at the shoulder.
                for (int k = 0; k < 3; k++) Tatter(arm[Slot.Shroud], Around(k * 110f + 40f) * 0.045f + Vector3.down * 0.02f, Around(k * 110f + 130f), Vector3.down * (0.34f + k * 0.06f), 0.10f, k + 20 + i);
                lower[Slot.OldBone].Blob(Vector3.zero, new Vector3(0.050f, 0.060f, 0.052f), 0.12f, i, 7, 9);
                LongBone(lower[Slot.OldBone], new Vector3(0.018f, -0.02f, 0f), new Vector3(0.018f, -fore, 0f), 0.024f, new Vector3(0.010f, 0f, 0.014f));
                LongBone(lower[Slot.OldBone], new Vector3(-0.018f, -0.02f, -0.006f), new Vector3(-0.018f, -fore, 0f), 0.018f, new Vector3(-0.012f, 0f, -0.006f));
                if (i == 0)
                {
                    // The hand is bound to the shears, which it will never put down.
                    BoneHand(lower[Slot.OldBone], new Vector3(0f, -fore, 0f), new Vector3(78f, ShearTurn, 0f), 0.24f, 0.10f, 0.45f, 1f);
                    Wrap(lower[Slot.Cloth], new Vector3(0f, -fore + 0.05f, 0f), new Vector3(0f, -fore - 0.12f, 0.01f), 0.052f, 4, 0.05f);
                    foreach (float side in new[] { 1f, -1f })
                    {
                        // Two bowed handles meet at the pivot.
                        var bow = new Vector3[9];
                        Frame turn = Frame.At(new Vector3(0f, -Pivot, 0f), new Vector3(0f, ShearTurn, 0f));
                        for (int k = 0; k < 9; k++) { float a = k / 8f; bow[k] = turn.Point(new Vector3(0f, a * 0.30f, side * Mathf.Sin(a * Mathf.PI) * 0.075f)); }
                        lower[Slot.DarkMetal].Tube(bow, Curve.Taper(9, 0.016f, 0.012f), 7);
                    }
                    lower[Slot.OldBrass].Place(new Vector3(0f, -Pivot, 0f), new Vector3(0f, ShearTurn, 90f)).Lathe(10, false, V(0.034f, -0.030f), V(0.036f, 0f), V(0.034f, 0.030f));
                    ShearBlade(lower, new Vector3(0f, -Pivot, 0f), -1f);
                }
                else BoneHand(lower[Slot.OldBone], new Vector3(0f, -fore, 0f), new Vector3(90f, -100f, 0f), 0.36f, 0.085f, 0.6f, 1f);

                Part leg = Legs[i] = Add(i == 0 ? "Right thigh" : "Left thigh", Body, new Vector3(s * 0.12f, -0.03f, 0f));
                Part shin = Shins[i] = Add(i == 0 ? "Right shin" : "Left shin", leg, new Vector3(0f, -Thigh, 0f));
                LongBone(leg[Slot.DarkMetal], Vector3.zero, new Vector3(0f, -Thigh, 0f), 0.040f, new Vector3(0f, 0f, 0.02f), 9);
                shin[Slot.OldBone].Blob(new Vector3(0f, 0f, 0.012f), new Vector3(0.048f, 0.060f, 0.052f), 0.12f, i, 7, 9);
                float ankle = -Shin + 0.27f;
                LongBone(shin[Slot.OldBone], new Vector3(0f, -0.02f, 0f), new Vector3(0f, ankle, 0f), 0.032f, new Vector3(0f, 0f, 0.018f), 8);
                LongBone(shin[Slot.OldBone], new Vector3(s * 0.030f, -0.05f, -0.012f), new Vector3(s * 0.026f, ankle, -0.008f), 0.015f, new Vector3(s * 0.008f, 0f, 0f), 6);
                Wrap(shin[Slot.Cloth], new Vector3(0f, -0.18f - i * 0.12f, 0.010f), new Vector3(0f, ankle + 0.02f, 0f), 0.047f, 6 - i, 0.07f);
                Tatter(shin[Slot.Cloth], new Vector3(0f, ankle + 0.08f, -0.045f), Vector3.right, new Vector3(0.02f, -0.24f, -0.05f), 0.06f, 9 + i);
                // Toes down, only just touching.
                shin[Slot.OldBone].Blob(new Vector3(0f, ankle - 0.015f, -0.012f), new Vector3(0.038f, 0.040f, 0.050f), 0.15f, i, 6, 8);
                for (int f = 0; f < 5; f++)
                {
                    float x = (f - 2f) * 0.021f, end = -Shin + (f == 0 || f == 4 ? 0.035f : f == 2 ? 0f : 0.012f);
                    shin[Slot.OldBone].Tube(Curve.Through(7, new Vector3(x * 0.6f, ankle, 0f), new Vector3(x * 1.1f, ankle - 0.12f, 0.030f), new Vector3(x * 1.4f, end + 0.055f, 0.022f), new Vector3(x * 1.45f, end, 0f)), new[] { 0.013f, 0.010f, 0.012f, 0.016f, 0.011f, 0.013f, 0.005f }, 6);
                }
            }
        }

        // ---- posing ----

        /// <summary>
        /// Bends a two-bone limb so that a point on its lower half reaches a target, with the joint towards pole. Limbs are built
        /// hanging down with their joint to the front. Returns the lower half's frame.
        /// </summary>
        static Frame Bend(Frame body, Part upper, Part lower, Vector3 end, Vector3 target, Vector3 pole)
        {
            Vector3 hip = body.Point(upper.Position), to = target - hip;
            float a = lower.RestPosition.magnitude, b = end.magnitude, far = Mathf.Clamp(to.magnitude, Mathf.Abs(a - b) + 0.01f, a + b - 0.002f);
            Vector3 dir = to.normalized, out_ = (pole - dir * Vector3.Dot(pole, dir)).normalized, across = Vector3.Cross(dir, out_);
            float along = (a * a + far * far - b * b) / (2f * far), high = Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
            Vector3 knee = hip + dir * along + out_ * high, thigh = knee - hip, shin = hip + dir * far - knee;
            Frame top = Frame.Matching(hip, lower.RestPosition, Vector3.forward, thigh, Vector3.Cross(across, thigh));
            Frame low = Frame.Matching(knee, end, Vector3.forward, shin, Vector3.Cross(across, shin));
            upper.Euler = body.Local(top).Euler;
            lower.Euler = top.Local(low).Euler;
            return low;
        }

        static float Ease(float t) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
        /// <summary>How far through a window of time, 0 to 1.</summary>
        static float Span(float t, float from, float to) => Mathf.Clamp01((t - from) / (to - from));
        /// <summary>A value that holds still, then snaps to a new one. Between -1 and 1.</summary>
        static float Tick(float t, float seed)
        {
            float step = Mathf.Floor(t), a = Noise.Value(step * 1.7f + 0.5f, seed), b = Noise.Value((step + 1f) * 1.7f + 0.5f, seed);
            return Mathf.Lerp(a, b, Ease((t - step - 0.9f) * 10f)) * 2f - 1f;
        }

        public void Apply(in Pose pose)
        {
            Sprite.Root.Hidden = pose.Empty || Small && pose.Folded > 0.62f;
            Sprite.Apply(new SpriteBody.Pose { Time = pose.Time * 1.15f, Fury = Mathf.Clamp01(pose.Anger + pose.Flinch + pose.Toll) });
            if (Small) PoseCrawler(pose);
            else PoseWarden(pose);
        }

        void PoseCrawler(in Pose pose)
        {
            const float cycle = 3.6f, perStride = 0.3125f, step = cycle * 0.5f * perStride;
            float t = pose.Time, alive = 1f - pose.Broken, fall = Ease(pose.Broken), anger = pose.Anger * alive, risen = 1f - pose.Folded, gait = pose.StrideAmount * alive * risen;
            float up = Ease(pose.Strike), down = Mathf.Clamp01(pose.Strike - 1f), lift = up * (1f - down);

            // The body moves in bursts and stops dead between them, though the machine as a whole keeps its pace.
            float half = Mathf.Repeat(pose.Stride / (cycle * 0.5f), 1f), surge = (Ease(half / 0.5f) - half - 0.14f) * step * gait;
            // Getting up: four heaves, each falling back a little.
            float rise = 0f;
            for (int k = 0; k < 4; k++) { float h = Span(risen, 0.44f + k * 0.12f, 0.50f + k * 0.12f); rise += 0.25f * (Ease(h) + 0.35f * Mathf.Sin(h * Mathf.PI)); }
            float stand = rise * (1f - fall);
            float high = Mathf.Lerp(0.27f, 0.72f, stand) - anger * 0.10f * risen + lift * 0.14f - down * 0.11f + Mathf.Sin(t * 1.3f) * 0.006f * stand;
            Body.Position = new Vector3(Mathf.Sin(risen * 40f) * 0.03f * stand * (1f - rise), high, surge - lift * 0.16f + down * 0.24f - pose.Flinch * 0.12f);
            Body.Euler = new Vector3((1f - rise) * 14f + fall * 12f - anger * 5f * (1f - up) - lift * 32f + down * 16f - pose.Flinch * 18f, (1f - rise) * 8f, (1f - rise) * -9f + fall * 17f + Mathf.Sin(risen * 26f) * 9f * rise * (1f - rise) + Tick(t * 0.6f, 3f) * 2f * stand);
            Frame body = Frame.At(Body.Position, Body.Euler);

            // The mask is face down until the very end, then turns to the front.
            float face = Ease(Span(risen, 0.80f, 0.94f)), spin = Ease(Span(risen, 0.90f, 1f)), limp = fall;
            Head.Position = Head.RestPosition + new Vector3(0f, -0.13f, 0.10f) * (1f - face);
            Head.Euler = new Vector3((1f - face) * 82f + limp * 40f - pose.Flinch * 25f + down * 8f + lift * 24f, pose.Look * alive * face, Tick(t * 1.1f, 5f) * 5f * alive);
            // Seen from the front it ticks round like the hand of a clock, and shivers when it hunts.
            mask.Euler = new Vector3(0f, 0f, (1f - spin) * 200f + Tick(t * 0.45f, 9f) * 16f * alive * (1f - anger) + anger * (Tick(t * 3f, 2f) * 26f + Mathf.Sin(t * 37f) * 2.5f));
            float gape = Mathf.Clamp01(anger * 0.45f + lift + down * 0.7f + pose.Flinch * 0.6f);
            jaw.Position = new Vector3(0f, gape * 0.038f, gape * 0.015f);
            jaw.Euler = new Vector3(gape * 20f, 0f, gape * 14f);

            for (int i = 0; i < 6; i++)
            {
                float s = i % 2 == 0 ? 1f : -1f, turn = LimbTurn(i), late = i / 2 * 0.03f;
                Vector3 out_ = Around(turn);
                // Where the hand stands, wrist above its fingertips.
                float reach = 1.16f - (i / 2 == 1 ? 0.06f : 0f) + (Noise.Value(i * 3.7f, 1f) - 0.5f) * 0.16f;
                Vector3 wrist = new Vector3(out_.x * reach, Wrist, out_.z * reach * 0.92f - 0.02f);
                // Three hands go forward at once, in the first quarter of the cycle. They are planted for the rest.
                float phase = Mathf.Repeat(pose.Stride / cycle + ((i / 2 + i % 2) % 2 == 0 ? 0f : 0.5f) - late, 1f), swing = Mathf.Clamp01(phase / 0.25f), held = Mathf.Clamp01((phase - 0.25f) / 0.75f);
                const float stance = cycle * 0.75f * perStride;
                wrist.z += (phase < 0.25f ? Mathf.Lerp(-0.5f, 0.5f, Ease(swing)) : 0.5f - held) * stance * gait;
                float air = Mathf.Sin(swing * Mathf.PI) * (phase < 0.25f ? 1f : 0f) * gait;
                // Standing still, one hand at a time feels about.
                float idle = (1f - gait) * alive * risen * (1f - up), beat = Mathf.Repeat(t * 0.37f + i * 0.61803f, 1f), feel = Mathf.Sin(Span(beat, 0.90f, 1f) * Mathf.PI) * idle;
                wrist += new Vector3(0f, air * 0.24f + feel * 0.10f, 0f);
                Vector3 pole = Vector3.up + out_ * 0.25f, point = out_;
                float flat = air * 0.5f + feel * 0.25f;
                if (i < 2)
                {
                    // The front pair rises, spread like a preacher's, and comes down together.
                    Vector3 raised = new Vector3(s * 0.62f, 1.92f, 0.62f), landed = new Vector3(s * 0.15f, Wrist, 1.06f);
                    wrist = Vector3.Lerp(wrist, raised, up);
                    wrist = Vector3.Lerp(wrist, landed, down * down);
                    pole = Vector3.Lerp(pole, new Vector3(s * 1.2f, 0.5f, -0.2f), lift);
                    point = Vector3.Lerp(point, Vector3.forward, up);
                    flat = Mathf.Lerp(flat, -0.9f, lift);
                }

                // Folded, the limbs lie woven round the shrine. Each hand comes out in its own time and slaps down.
                float start = new[] { 0.02f, 0.26f, 0.34f, 0.10f, 0.18f, 0.42f }[i], move = Span(risen, start, start + 0.20f), curl = (1f - Mathf.Lerp(Ease(move), move * move * move, 0.4f)) * (1f - fall);
                Vector3 elbow = Around(turn + 58f) * 0.80f + Vector3.up * (0.09f + i % 3 * 0.045f), tucked = Around(turn + 150f) * 0.80f + Vector3.up * (0.08f + i % 2 * 0.05f);
                float thrown = Mathf.Sin((1f - curl) * Mathf.PI) * (1f - fall);
                wrist = Vector3.Lerp(wrist, tucked, curl) + (out_ * 0.35f + Vector3.up * 0.62f) * thrown;
                pole = Vector3.Lerp(pole, elbow - body.Point(uppers[i].Position), curl) + Vector3.up * (thrown * 1.5f);
                point = Vector3.Lerp(point, Around(turn + 195f), curl);
                flat -= thrown * 0.8f;
                // Broken, they draw up over it.
                wrist = Vector3.Lerp(wrist, out_ * (0.62f + i % 3 * 0.10f) + Vector3.up * (0.13f + i % 2 * 0.05f), fall);

                Frame lower = Bend(body, uppers[i], lowers[i], hands[i].RestPosition, wrist, pole);
                // The hand lies flat whatever the limb does, and droops from the wrist in the air.
                Frame hand = Frame.At(Vector3.zero, new Vector3(flat * 62f + curl * 14f, Mathf.Atan2(point.x, point.z) * Mathf.Rad2Deg, curl * s * 30f));
                hands[i].Euler = lower.Local(new Frame(hand.X, hand.Y, hand.Z, lower.Origin)).Euler;
            }
        }

        void PoseWarden(in Pose pose)
        {
            const float cycle = 3.6f, perStride = 0.5f, standing = 0.6f;
            float t = pose.Time, alive = 1f - pose.Broken, fall = Ease(pose.Broken), toll = pose.Toll * alive, anger = pose.Anger * alive * (1f - toll), gait = pose.StrideAmount * alive * (1f - toll);
            float up = Ease(pose.Strike), down = Mathf.Clamp01(pose.Strike - 1f), lift = up * (1f - down);
            float shake = toll * toll * (Mathf.Sin(t * 71f) + 0.6f * Mathf.Sin(t * 53f + 1f));

            // It glides, held level, but catches once in every step as if on a chain.
            float half = Mathf.Repeat(pose.Stride / (cycle * 0.5f), 1f), hitch = half < 0.72f ? -half * 0.10f : Mathf.Lerp(-0.072f, 0f, Ease((half - 0.72f) / 0.16f));
            float dip = Mathf.Sin(Span(half, 0.66f, 0.92f) * Mathf.PI) * gait;
            Body.Position = new Vector3(shake * 0.006f, Hip - anger * 0.17f * (1f - up) - down * 0.22f - dip * 0.022f - fall * 0.80f, (hitch + 0.036f) * gait * 1.4f - anger * 0.10f + down * 0.22f - lift * 0.12f - fall * 0.10f - pose.Flinch * 0.10f);
            Body.Euler = new Vector3(5f + anger * 34f * (1f - up * 0.6f) - lift * 20f + down * 32f - toll * 13f + fall * 30f - pose.Flinch * 16f + Mathf.Sin(t * 0.8f) * 0.8f * alive, lift * 20f - down * 24f, 2.5f + dip * 2.5f + shake * 1.3f + fall * 11f - lift * 6f);
            Frame body = Frame.At(Body.Position, Body.Euler);

            // Whatever the body does, the hood stays level and on what it is looking at.
            float cock = Tick(t * 0.5f, 5f) * 9f * alive * (1f - toll) + anger * Tick(t * 2.6f, 8f) * 15f;
            Frame gaze = Frame.At(Vector3.zero, new Vector3(anger * 4f - toll * 56f + fall * 62f - pose.Flinch * 30f - lift * 6f + down * 14f + shake * 3f, pose.Look * alive + Tick(t * 0.7f, 2f) * 3f * alive, cock + shake * 4f + fall * 24f));
            Head.Position = Head.RestPosition + new Vector3(0f, -0.17f, 0.20f) * anger * (1f - up * 0.7f) + new Vector3(0f, 0.05f, -0.02f) * toll;
            Head.Euler = body.Local(gaze).Euler;
            float gape = Mathf.Clamp01(toll + anger * 0.30f + (lift + down) * 0.5f + pose.Flinch * 0.4f + fall * 0.5f);
            jaw.Position = jaw.RestPosition + new Vector3(0.01f, -0.095f, 0.02f) * gape;
            jaw.Euler = new Vector3(gape * 26f + shake * 5f, -gape * 10f, -gape * 24f);

            float trail = anger * 12f + fall * 6f;
            skirt.Euler = body.Local(Frame.At(Vector3.zero, new Vector3(trail + hitch * -40f * gait + down * 10f, 0f, Mathf.Sin(t * 0.9f) * 1.2f * alive + shake))).Euler;
            // The bell hangs straight, swings with the step and is flung about by the toll.
            bell.Euler = body.Local(Frame.At(Vector3.zero, new Vector3(Mathf.Sin(t * 2.2f) * 3f * alive + dip * 16f + toll * Mathf.Sin(t * 19f) * 38f, 0f, Mathf.Sin(t * 1.7f) * 3f * alive + toll * Mathf.Sin(t * 23f) * 14f + pose.Flinch * 30f))).Euler;

            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? 1f : -1f, phase = Mathf.Repeat(pose.Stride / cycle + i * 0.5f, 1f), travel = cycle * standing * perStride, swing = Mathf.Clamp01((phase - standing) / (1f - standing));
                // The foot is still on the ground for six tenths of the cycle, then is drawn through low.
                float z = phase < standing ? 0.5f - phase / standing : Mathf.Lerp(-0.5f, 0.5f, Ease(swing));
                float rest = (i == 0 ? -0.10f : 0.10f) - anger * s * 0.10f + up * (i == 0 ? -0.16f : 0.30f);
                Vector3 foot = new Vector3(s * (0.105f + anger * 0.07f + up * 0.05f), Mathf.Sin(swing * Mathf.PI) * 0.10f * gait, Mathf.Lerp(rest, z * travel, gait * (1f - up)));
                foot = Vector3.Lerp(foot, new Vector3(s * 0.20f, 0.02f, -0.42f), fall);
                Bend(body, Legs[i], Shins[i], new Vector3(0f, -Shin, 0f), foot, new Vector3(s * (0.10f + anger * 0.5f), 0f, 1f));
            }

            // The shears trail on the ground behind. To strike, the whole arm goes back and over like a bell wheel.
            Vector3 shoulder = body.Point(Arms[0].Position), tip = new Vector3(0.42f + anger * 0.14f + Mathf.Sin(pose.Stride * 2f / cycle * Mathf.PI) * 0.05f * gait, 0.02f, -0.72f - anger * 0.52f);
            tip = Vector3.Lerp(tip, new Vector3(0.42f, 0.02f, -0.30f), toll);
            Vector3 blow = new Vector3(0.10f, 0.04f, 2.1f), from = tip - shoulder, onto = blow - shoulder;
            float rest_ = Mathf.Atan2(from.z, -from.y), over = -3.35f, land = Mathf.Atan2(onto.z, -onto.y) - Mathf.PI * 2f, fallen = down * down;
            float wheel = Mathf.Lerp(Mathf.Lerp(rest_, over, up), land, fallen), far = Mathf.Lerp(Mathf.Lerp(V(from.y, from.z).magnitude, 2.62f, up), V(onto.y, onto.z).magnitude, fallen);
            if (up > 0f) tip = shoulder + new Vector3(Mathf.Lerp(Mathf.Lerp(from.x, 0.10f, up), onto.x, fallen), -Mathf.Cos(wheel) * far, Mathf.Sin(wheel) * far);
            tip = Vector3.Lerp(tip, new Vector3(0.75f, 0.02f, 1.05f), fall);
            Vector3 back = new Vector3(0.55f, 0.1f, -1f), away = up > 0f ? new Vector3(0.8f, Mathf.Sin(wheel), Mathf.Cos(wheel)) : back;
            Bend(body, Arms[0], Forearms[0], ShearTip, tip, Vector3.Lerp(back, away, up));
            // The shears open and shut on nothing.
            float snip = Mathf.Max(0f, Mathf.Sin(t * (3f + anger * 9f)) * Tick(t * 0.8f, 6f)) * (0.35f + anger * 0.9f);
            blade.Euler = Frame.At(Vector3.zero, new Vector3(0f, ShearTurn, 0f)).Then(Frame.At(Vector3.zero, new Vector3(-Mathf.Max(2f + snip * 13f, lift * 30f) * alive, 0f, 0f))).Then(Frame.At(Vector3.zero, new Vector3(0f, -ShearTurn, 0f))).Euler;

            // The short arm is held to its chest like something hurt, until it wants you.
            Vector3 wrist = body.Point(new Vector3(-0.20f, 0.13f, 0.30f)) + new Vector3(0f, Tick(t * 0.9f, 4f) * 0.02f, 0f);
            wrist = Vector3.Lerp(wrist, body.Point(new Vector3(-0.30f, 0.62f, 0.86f)) + new Vector3(Tick(t * 3f, 1f) * 0.05f, Tick(t * 3.4f, 7f) * 0.06f, 0f), anger);
            Vector3 left = body.Point(Arms[1].Position);
            wrist = Vector3.Lerp(wrist, left + new Vector3(-0.05f, -1.05f, 0.05f), toll);
            wrist = Vector3.Lerp(wrist, left + new Vector3(-0.35f, -0.6f, 0.55f), up);
            wrist = Vector3.Lerp(wrist, new Vector3(-0.42f, 0.16f, 0.62f), fall);
            Bend(body, Arms[1], Forearms[1], new Vector3(0f, -ShortFore, 0f), wrist, new Vector3(-0.8f, -0.2f, -1f));
        }
    }
}
