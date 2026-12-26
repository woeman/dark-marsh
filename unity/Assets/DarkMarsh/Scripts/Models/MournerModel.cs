using System;
using UnityEngine;

namespace DarkMarsh
{
    /// <summary>
    /// The weeping statue: a tall tomb figure in deep carved drapery, bent over its hands. The face under the veil is calm and
    /// nearly beautiful. People press against the inside of the stone, each arm has a second elbow, and the head is a pod
    /// that something behind the face can open. About 3.6 m. Origin at the feet.
    /// </summary>
    public sealed class MournerModel : MachineRig
    {
        public readonly Part Root, Skirt, Waist, Body, Head;
        public readonly Part[] Arms = new Part[2], Forearms = new Part[2], Hands = new Part[2];
        /// <summary>The length between the two elbows.</summary>
        public readonly Part[] Middles = new Part[2];
        public readonly SpriteBody Sprite;
        readonly Part neck, inside, grasp, maskMount;
        Part barsLeft, barsRight;
        readonly Part[] shards = new Part[3], halves = new Part[2], hoodHalves = new Part[2];
        readonly Part[] fingers = new Part[2], tips = new Part[2];
        Vector3 baseHeadEuler;

        public struct Pose
        {
            /// <summary>Time only passes while nobody is looking.</summary>
            public float Time;
            /// <summary>The sprite's own clock. It is the one thing that never stops moving.</summary>
            public float SpriteTime;
            /// <summary>0 weeping into its hands, 0.3 hands lowered, 0.6 upright with the head tilted, 1 arms open and face split.</summary>
            public float Reach;
            /// <summary>1 while it throws itself at the hunter.</summary>
            public float Lunge;
            public float Broken;
            public bool Empty;
            /// <summary>1 when a sprite rises near the statue: lowers its hands in quiet reverence.</summary>
            public float Reverence;
        }

        public readonly Vector3 CageMiddle = new Vector3(0f, 0.44f, 0f);
        public const float SpriteSize = 0.46f;
        public float CageRadius => 0.27f;

        /// <summary>Shoulder to first elbow, first to second elbow, second elbow to wrist.</summary>
        public const float UpperLength = 0.70f, MiddleLength = 0.64f, ForearmLength = 0.70f;
        const float WaistHeight = 1.3f, FaceSize = 1.62f;
        const float ArchWide = 0.158f, ArchBottom = -0.27f, ArchSpring = 0.1f, ArchTop = 0.43f;
        static readonly Vector3 FaceAt = new Vector3(0f, -0.03f, 0.045f);

        public MournerModel() : base(31)
        {
            Root = Add("Mourner", null, Vector3.zero);
            for (int i = 0; i < 3; i++) shards[i] = Add("Plinth shard", Root, Quarter(ShardTurn(i)) * 0.5f);
            Skirt = Add("Skirt", Root, Vector3.zero);
            Waist = Add("Waist", Skirt, new Vector3(0f, WaistHeight, 0f));
            Body = Add("Body", Waist, new Vector3(0f, 0.6f, 0f));
            neck = Add("Neck", Body, new Vector3(0f, 1.06f, -0.03f));
            Head = Add("Head", neck, new Vector3(0f, 0.15f, 0.03f));
            inside = Add("Inside", Head, FaceAt);
            grasp = Add("Grasp", inside, new Vector3(0f, 0.07f, 0.03f));
            maskMount = Add("Mask mount", Head, new Vector3(0f, 0.22f, 0.04f));
            for (int i = 0; i < 2; i++)
            {
                float s = Side(i);
                hoodHalves[i] = Add("Hood half", Head, new Vector3(s * 0.05f, 0.12f, -0.1f));
                halves[i] = Add("Veil half", maskMount, new Vector3(s * 0.05f, 0.12f, -0.1f) - maskMount.RestPosition);
                Arms[i] = Add("Arm", Body, new Vector3(s * 0.245f, 0.9f, -0.02f));
                Middles[i] = Add("Middle arm", Arms[i], new Vector3(0f, -UpperLength, 0f));
                Forearms[i] = Add("Forearm", Middles[i], new Vector3(0f, -MiddleLength, 0f));
                Hands[i] = Add("Hand", Forearms[i], new Vector3(0f, -ForearmLength, 0f));
                fingers[i] = Add("Fingers", Hands[i], new Vector3(0f, -0.156f, 0.002f));
                tips[i] = Add("Fingertips", fingers[i], new Vector3(0f, -0.140f, 0f));
            }
            Sprite = new SpriteBody(this, Body, CageMiddle + new Vector3(0f, -0.03f, -0.07f), SpriteSize);

            BuildPlinth();
            BuildRobe();
            BuildBody();
            BuildCage();
            BuildHead();
            for (int i = 0; i < 2; i++) { BuildHalf(i); BuildArm(i); BuildHand(i); }
            foreach (Part part in Parts) if (part.Name.StartsWith("Sprite") || part == Sprite.Root) continue; else GothicCraft.ProjectPart(part, 1.15f);
            Apply(default);
        }

        static float Side(int i) => i == 0 ? 1f : -1f;
        static float ShardTurn(int i) => i == 0 ? 62f : i == 1 ? 158f : 300f;
        static float FingerLength(int f) => f == 1 ? 0.15f : f == 0 ? 0.136f : 0.13f;
        static float Smooth(float from, float to, float x) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((x - from) / (to - from)));

        // ---------------------------------------------------------------- cloth

        /// <summary>Soft folds for the tight dress. 0 in a valley, 1 on a crest.</summary>
        static float Fold(float turn, float y, int count, int seed, float wander = 1f)
        {
            float x = Mathf.Sin(turn), z = Mathf.Cos(turn);
            float drift = (Noise.Value(x * 1.6f + 7f, z * 1.6f + 7f, y * 1.1f + seed) - 0.5f) * 3.2f * wander;
            float deep = 0.45f + 0.55f * Noise.Value(x * 2.3f + 3f, z * 2.3f + 3f, y * 0.7f + seed * 2.7f);
            float crest = Mathf.Pow(Mathf.Abs(Mathf.Sin(turn * count * 0.5f + drift)), 0.75f);
            return 1f - deep * (1f - crest);
        }

        /// <summary>
        /// Deep carved pleats of uneven width. The points of the sheet follow the folds, so that every edge stays crisp, and one
        /// lip of each fold hangs over its own valley, which keeps the valley black.
        /// </summary>
        sealed class Pleats
        {
            const int Steps = 4;
            static readonly float[] Along = { 0f, 0.14f, 0.06f, 0.56f }, Down = { 1f, 0.55f, 0f, 0.14f };
            readonly float[] edges, deep;
            readonly float from, to, seed;
            readonly int count;

            public Pleats(int count, int seed, float from = 0f, float to = Mathf.PI * 2f)
            {
                this.count = count; this.from = from; this.to = to; this.seed = seed * 3.7f;
                var rng = new Rng(1200 + seed);
                edges = new float[count + 1]; deep = new float[count + 1];
                for (int i = 0; i < count; i++) { edges[i + 1] = edges[i] + rng.Range(0.55f, 1.5f); deep[i] = rng.Range(0.5f, 1f); }
                for (int i = 1; i <= count; i++) edges[i] /= edges[count];
                deep[count] = deep[0];
            }

            public int Across => count * Steps;

            /// <summary>The turn round the body, and how far below the crest the stone is cut there, from 0 to 1.</summary>
            public Vector2 At(float u, float y, float wander = 1f)
            {
                int i = Mathf.RoundToInt(u * Across), fold = i / Steps, k = i % Steps;
                float at = fold >= count ? 1f : Mathf.Lerp(edges[fold], edges[fold + 1], Along[k]), turn = Mathf.Lerp(from, to, at);
                float drift = (Noise.Value(Mathf.Sin(turn) * 1.3f + 7f, Mathf.Cos(turn) * 1.3f + 7f, y * 1.3f + seed) - 0.5f) * 0.42f * wander;
                // Some folds die away and come back, and the cut wanders along each one.
                float cut = Down[k] * Mathf.Lerp(deep[fold], deep[Mathf.Min(fold + 1, count)], at <= 0f ? 0f : k / (float)Steps) * (0.62f + 0.55f * Noise.Value(fold % count * 1.7f + 2f, y * 1.4f, seed));
                return new Vector2(turn + drift, Mathf.Clamp01(cut));
            }
        }

        /// <summary>Half widths across x and z and the middle's z, read from evenly spaced keys.</summary>
        static Vector3 Section(Vector3[] keys, float t) => Curve.At(keys, Mathf.Clamp01(t));

        static float Ragged(float turn, int seed) => Noise.Fbm(Mathf.Sin(turn) * 2.4f + 9f, Mathf.Cos(turn) * 2.4f + 9f, seed, 3) - 0.5f;

        /// <summary>A thin cord sewn along an edge of the cloth. It follows every fold.</summary>
        static void Piping(Shape shape, Func<float, Vector3> edge, int steps, float thick)
        {
            var path = new Vector3[steps + 1];
            for (int i = 0; i <= steps; i++) path[i] = edge(i / (float)steps);
            shape.Tube(path, Curve.Taper(steps + 1, thick, thick), 3);
        }

        /// <summary>Pointed scallops with a bead in each, along an edge. The skin takes the way along the edge and the way in from it.</summary>
        static void Lace(Shape shape, Func<float, float, Vector3> skin, int count, float deep, float thick)
        {
            for (int i = 0; i < count; i++)
            {
                float width = 1f / count, left = i * width;
                Vector3 On(float t, float d) => skin(left + t * width, d * deep);
                shape.Tube(new[] { On(0f, 0f), On(0.06f, 0.45f), On(0.27f, 0.8f), On(0.5f, 1.05f), On(0.73f, 0.8f), On(0.94f, 0.45f), On(1f, 0f) }, Curve.Taper(7, thick, thick), 3);
                shape.Tube(new[] { On(0.5f, 1f), On(0.5f, 0.5f) }, new[] { thick * 0.7f, thick * 0.7f }, 3);
                shape.Blob(On(0.5f, 0.42f), Vector3.one * (thick * 1.9f), 0f, 0, 3, 4);
            }
            Piping(shape, t => skin(t, 0f), count * 2, thick * 1.35f);
        }

        /// <summary>A jagged crack over a smooth surface, with two short branches.</summary>
        static void Crack(Shape dark, Func<float, float, Vector3> on, Vector2 from, Vector2 to, float wander, float thick, int seed)
        {
            var rng = new Rng(1500 + seed);
            Vector2 across = new Vector2(to.y - from.y, from.x - to.x);
            var keys = new Vector2[8];
            for (int i = 0; i < 8; i++) keys[i] = Vector2.Lerp(from, to, i / 7f) + across * (i == 0 ? 0f : rng.Signed() * wander);
            void Run(params Vector2[] way)
            {
                var path = new Vector3[way.Length];
                for (int i = 0; i < way.Length; i++) path[i] = on(way[i].x, way[i].y);
                dark.Tube(path, Curve.Taper(way.Length, thick, thick * 0.25f), 4);
            }
            Run(keys);
            Run(keys[2], keys[2] + across * 0.13f + (to - from) * 0.05f, keys[2] + across * 0.2f + (to - from) * 0.17f);
            Run(keys[4], keys[4] - across * 0.1f + (to - from) * 0.08f, keys[4] - across * 0.24f + (to - from) * 0.1f);
        }

        // ---------------------------------------------------------------- the people inside

        /// <summary>Spreads a square grid over a disc, so that a patch can sink into the stone on every side.</summary>
        static Vector2 Disc(float u, float v)
        {
            float a = u * 2f - 1f, b = v * 2f - 1f;
            return new Vector2(a * Mathf.Sqrt(1f - b * b * 0.5f), b * Mathf.Sqrt(1f - a * a * 0.5f));
        }

        /// <summary>A face screaming against the inside of the stone, which has given like wet cloth. Its frame looks out.</summary>
        static void PressedFace(Part part, Frame at, float size, int seed)
        {
            Shape stone = part[Slot.Stone];
            stone.Surface(13, 16, false, (u, v) =>
            {
                Vector2 d = Disc(u, v);
                float x = d.x * 0.071f, y = 0.118f + d.y * 0.115f, wide = Mathf.Abs(x), rim = d.magnitude;
                Vector3 p = Face.Front(x, y, 1f);
                float jaw = Smooth(0.062f, 0.02f, y);
                p.y -= jaw * 0.02f;
                p.z -= 0.009f * Dent(wide, y, Face.EyeSpread, 0.112f, 0.014f, 0.012f) + 0.034f * Mathf.Exp(-Mathf.Pow(Mathf.Pow(x / 0.0165f, 2f) + Mathf.Pow((y - 0.036f) / 0.021f, 2f), 1.6f));
                // The cloth is dragged into creases from the brow and the chin.
                float turn = Mathf.Atan2(d.y, d.x), crease = Mathf.Abs(Mathf.Sin(turn * 7f + Noise.Value(d.x * 3f + 5f, d.y * 3f + 5f, seed) * 5f));
                p.z += (crease - 0.5f) * 0.011f * Smooth(0.6f, 1f, rim) - 0.05f - 0.05f * Smooth(0.86f, 1f, rim);
                p.z = p.z * 1.25f + 0.012f;
                p.x *= 1f + 0.25f * Smooth(0.75f, 1f, rim);
                return at.Point(new Vector3(p.x, p.y - 0.118f, p.z) * size);
            }, at.Point(Vector3.back));
            // Damp has settled in the hollows.
            Shape damp = part[Slot.Pupil].Place(at.Origin, at.Euler, size);
            damp.Blob(new Vector3(0f, -0.09f, 0.0475f), new Vector3(0.0155f, 0.024f, 0.007f), 0f, 0, 5, 8);
            for (int s = -1; s <= 1; s += 2) damp.Blob(new Vector3(s * Face.EyeSpread, -0.007f, 0.0335f), new Vector3(0.0125f, 0.0075f, 0.0055f), 0f, 0, 4, 7);
        }

        /// <summary>A hand pushing at the stone from inside, fingers spread. The frame looks out and its y is the way the fingers point.</summary>
        static void PressedHand(Shape stone, Frame at, float size, bool left, int seed)
        {
            var rng = new Rng(1700 + seed);
            var tips = new Vector2[5];
            for (int f = 0; f < 5; f++)
            {
                float turn = f == 4 ? -1.05f : -0.33f + f * 0.22f, far = f == 4 ? 0.085f : new[] { 0.125f, 0.142f, 0.135f, 0.112f }[f];
                tips[f] = new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)) * far * rng.Range(0.94f, 1.06f);
            }
            stone.Surface(14, 14, false, (u, v) =>
            {
                Vector2 d = Disc(u, v), p = new Vector2(d.x * 0.086f, 0.038f + d.y * 0.12f);
                float rise = 0.021f * Mathf.Exp(-Mathf.Pow(p.magnitude / 0.036f, 4f)) + 0.018f * Mathf.Exp(-(p.x * p.x / 0.0006f)) * Smooth(0f, -0.05f, p.y);
                for (int f = 0; f < 5; f++)
                {
                    float t = Mathf.Clamp01((p.x * tips[f].x + p.y * tips[f].y) / tips[f].sqrMagnitude), off = (p - tips[f] * t).magnitude;
                    rise = Mathf.Max(rise, (0.02f + 0.004f * Mathf.Abs(Mathf.Cos(t * 7.8f))) * Mathf.Exp(-Mathf.Pow(off / 0.0125f, 2f)));
                }
                return at.Point(new Vector3(left ? -p.x : p.x, p.y, rise * 1.5f - 0.013f - 0.035f * Smooth(0.8f, 1f, d.magnitude)) * size);
            }, at.Point(Vector3.back));
        }

        // ---------------------------------------------------------------- plinth

        const float PlinthTop = 0.345f;

        /// <summary>A point on one side of the eight-sided plinth. Across is -1 to 1 from corner to corner.</summary>
        static Vector3 OnPlinth(int side, float across, float y, float radius)
        {
            float a = side * Mathf.PI * 0.25f;
            Vector3 out_ = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)), along = new Vector3(Mathf.Cos(a), 0f, -Mathf.Sin(a));
            return out_ * radius + along * (across * radius * 0.4142f) + new Vector3(0f, y, -0.03f);
        }

        void BuildPlinth()
        {
            Shape stone = Root[Slot.Stone];
            // Each moulding is a hard-edged step: radius and height, from the mud to the top.
            var profile = new[] { V(0.745f, -0.25f), V(0.745f, 0.045f), V(0.715f, 0.075f), V(0.7f, 0.075f), V(0.69f, 0.1f), V(0.6f, 0.1f), V(0.6f, 0.265f), V(0.665f, 0.265f), V(0.7f, 0.295f), V(0.7f, 0.335f), V(0.685f, PlinthTop), V(0.12f, PlinthTop) };
            for (int side = 0; side < 8; side++)
                for (int k = 0; k + 1 < profile.Length; k++)
                {
                    int across = k == 5 ? 2 : k == 0 || k == 10 ? 4 : 8, n = side;
                    Vector2 low = profile[k], high = profile[k + 1];
                    stone.Surface(across, 1, false, (u, v) =>
                    {
                        Vector2 p = v < 0.5f ? low : high;
                        float x = u * 2f - 1f, a = n * 0.7854f + x * 0.39f;
                        // Corners and lips are worn, and a few bites are gone.
                        float bite = p.x > 0.66f ? Mathf.Max(0f, Ragged(a, 4 + (p.y > 0.2f ? 9 : 0)) - 0.07f) * 0.42f : 0f;
                        return OnPlinth(n, x, p.y - bite * 0.35f, p.x - bite);
                    }, new Vector3(0f, (low.y + high.y) * 0.5f - (k >= 9 ? 1f : 0f), -0.03f));
                }
            for (int side = 0; side < 8; side++)
            {
                int n = side;
                for (int bay = 0; bay < 2; bay++)
                {
                    float middle = bay - 0.5f;
                    var arch = new Vector3[11];
                    for (int i = 0; i <= 10; i++) { Vector2 p = GothicCraft.ArchOutline(i / 10f, 0.36f, 0.1f, 0.185f, 0.258f); arch[i] = OnPlinth(n, middle + p.x, p.y, 0.655f); }
                    stone.Tube(arch, Curve.Taper(11, 0.0115f, 0.0115f), 4);
                    // Two niches are empty. What stood in one of them has only just gone.
                    int which = side * 2 + bay;
                    if (which == 3 || which == 10) { stone.Blob(OnPlinth(n, middle, 0.105f, 0.63f), new Vector3(0.035f, 0.018f, 0.03f), 0.5f, which, 5, 7); continue; }
                    LittleMourner(Root[Slot.OldBone], Frame.At(OnPlinth(n, middle, 0.1f, 0.628f), new Vector3(0f, n * 45f + (which % 3 - 1) * 16f, 0f)), 0.148f + which % 4 * 0.004f, which);
                }
                foreach (float x in new[] { -1f, 0f }) stone.Tube(new[] { OnPlinth(n, x, 0.09f, 0.668f), OnPlinth(n, x, 0.112f, 0.668f), OnPlinth(n, x, 0.114f, 0.664f), OnPlinth(n, x, 0.268f, 0.664f) }, new[] { 0.03f, 0.028f, 0.018f, 0.018f }, 6);
            }
            // One little hand has come through the wall of an empty niche.
            Ornament.Hand(Root[Slot.OldBone], Frame.Facing(OnPlinth(1, 0.5f, 0.17f, 0.64f), Quarter(45f) + Vector3.down * 0.25f, Vector3.up), 0.1f, 0.75f, 3);
            foreach (int side in new[] { 0, 1, 7 })
                Ornament.Script(Root[Slot.Gilt], (u, v, lift) => OnPlinth(side, u * 1.7f - 0.85f, v, 0.701f + lift), 11, 0.302f, 0.33f, 0.0024f, side);
            for (int k = 0; k < 6; k++)
            {
                int side = new[] { 0, 1, 2, 4, 6, 7 }[k];
                Crack(Root[Slot.Rot], (x, y) => OnPlinth(side, x, y, y < 0.05f ? 0.746f : 0.701f), new Vector2(-0.6f + k * 0.22f, 0.334f), new Vector2(-0.45f + k * 0.2f, 0.297f), 0.8f, 0.0035f, k);
                Root[Slot.Rot].Blob(OnPlinth(side, 0.4f - k * 0.17f, 0.02f, 0.742f), new Vector3(0.07f, 0.045f, 0.012f), 0.7f, k + 9, 4, 8);
            }
            // Someone has left candles here; their flames reveal what waits inside.
            for (int k = 0; k < 4; k++)
            {
                Vector3 foot = OnPlinth(7, 0.1f + k * 0.24f, 0.34f, 0.655f - k % 2 * 0.03f);
                float tall = 0.065f + k * 37 % 4 * 0.026f;
                Vector3 tip = foot + new Vector3(0.004f, tall, 0.002f);
                Root[Slot.Wax].Tube(new[] { foot, foot + new Vector3(0.002f, tall * 0.6f, 0f), tip, tip + new Vector3(0f, -0.008f, 0f) }, new[] { 0.022f, 0.0175f, 0.0175f, 0.009f }, 8);
                AddFlame(Root, tip + Vector3.up * 0.006f, 0.092f, 0.018f);
                Vector3 out_ = Quarter(135f);
                Ornament.WaxRuns(Root[Slot.Wax], OnPlinth(7, 0.1f + k * 0.24f, 0.347f, 0.7f), new Vector3(0.7f, 0f, 0.7f), Vector3.down, out_, 2, 0.045f, 0.1f, k);
            }
            for (int i = 0; i < 3; i++)
            {
                Shape broken = shards[i][Slot.Stone];
                broken.Place(new Vector3(0f, 0.02f, 0f), new Vector3(rng.Signed() * 14f, 40f + i * 77f, 12f + rng.Signed() * 14f)).Blob(Vector3.zero, new Vector3(0.24f, 0.12f, 0.15f), 0.55f, i * 5 + 2, 8, 10);
                broken.Place(new Vector3(0.14f, 0f, 0.1f), new Vector3(20f, i * 50f, -24f)).Box(Vector3.zero, new Vector3(0.2f, 0.1f, 0.16f), 0.7f);
            }
        }

        /// <summary>One of the little hooded figures round the plinth. About one size tall, looking along its frame's z.</summary>
        static void LittleMourner(Shape stone, Frame at, float size, int seed)
        {
            float bow = 0.1f + seed * 7 % 5 * 0.035f, lean = (seed * 3 % 5 - 2) * 0.03f;
            Vector3 On(float x, float y, float z) => at.Point(new Vector3(x + lean * y, y, z + bow * y * y) * size);
            stone.Surface(14, 4, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, fold = 1f - 0.24f * (u * 14f % 2f < 0.5f ? 1f : 0f) * (1f - v * 0.6f);
                float r = Mathf.Lerp(0.235f, 0.15f, Mathf.Sqrt(v)) + 0.035f * Mathf.Sin(v * 3.1f);
                return On(Mathf.Sin(a) * r * 1.1f * fold, v * 0.8f, Mathf.Cos(a) * r * 0.85f * fold);
            }, On(0f, 0.4f, 0f));
            // The cowl has nothing in it but shadow.
            stone.Surface(8, 4, false, (u, v) =>
            {
                float a = Mathf.Lerp(0.55f, Mathf.PI * 2f - 0.55f, u), r = Mathf.Sin(Mathf.Lerp(0.05f, 2.2f, v));
                return On(Mathf.Sin(a) * r * 0.15f, 0.86f + Mathf.Cos(Mathf.Lerp(0.05f, 2.2f, v)) * 0.17f, Mathf.Cos(a) * r * 0.15f + 0.06f);
            }, On(0f, 0.86f, 0.05f));
            for (int s = -1; s <= 1; s += 2) stone.Tube(new[] { On(s * 0.17f, 0.66f, 0f), On(s * 0.18f, 0.42f, 0.12f), On(s * 0.03f, seed % 2 == 0 ? 0.74f : 0.52f, 0.2f) }, new[] { 0.055f * size, 0.06f * size, 0.032f * size }, 4);
        }

        // ---------------------------------------------------------------- robe

        const float SkirtTop = 1.5f, SkirtLow = 0.52f;
        static readonly Vector3[] SkirtKeys = { new Vector3(0.48f, 0.465f, -0.04f), new Vector3(0.405f, 0.385f, -0.03f), new Vector3(0.345f, 0.32f, -0.02f), new Vector3(0.29f, 0.265f, -0.01f), new Vector3(0.24f, 0.22f, 0f) };
        static readonly Vector3[] WaistKeys = { new Vector3(0.345f, 0.32f, -0.015f), new Vector3(0.295f, 0.265f, 0f), new Vector3(0.25f, 0.22f, 0f), new Vector3(0.215f, 0.19f, 0f) };

        /// <summary>A place on the outside of the skirt, looking out. Lean turns it like a clock hand.</summary>
        static Frame OnSkirt(float turn, float y, float lean, float sink = 0.02f)
        {
            Vector3 r = Section(SkirtKeys, (y - SkirtLow) / (SkirtTop - SkirtLow)), out_ = new Vector3(Mathf.Sin(turn), 0.12f, Mathf.Cos(turn)), side = new Vector3(Mathf.Cos(turn), 0f, -Mathf.Sin(turn));
            return Frame.Facing(new Vector3(Mathf.Sin(turn) * (r.x - sink), y, Mathf.Cos(turn) * (r.y - sink) + r.z), out_, Vector3.up + side * lean);
        }

        static bool InTear(Vector3 p, float turn, float y, float wide, float tall)
        {
            float a = Mathf.Atan2(p.x, p.z), off = Mathf.Repeat(a - turn + Mathf.PI, Mathf.PI * 2f) - Mathf.PI;
            return Mathf.Pow(off / wide, 2f) + Mathf.Pow((p.y - y) / tall, 2f) + (Noise.Value(p.x * 19f + 4f, p.y * 19f + 9f, p.z * 19f) - 0.5f) * 1.2f < 1f;
        }

        void BuildRobe()
        {
            const int rows = 12;
            const float foot = 0.38f;
            var pleats = new Pleats(22, 3);
            Vector3 Robe(float u, float v)
            {
                float row = v * rows, w = Mathf.Clamp01((row - 1f) / (rows - 1f)), y = Mathf.Lerp(SkirtLow, SkirtTop, (w - foot) / (1f - foot));
                Vector2 fold = pleats.At(u, y);
                float a = fold.x, x = Mathf.Sin(a), z = Mathf.Cos(a);
                // Here and there, and all along the back, the cloth pours over the edge of the plinth.
                float spill = Smooth(0.08f, 0.2f, Ragged(a, 6) + 0.02f + Mathf.Max(0f, -z) * 0.2f + 0.2f * Mathf.Exp(-Mathf.Pow((Mathf.Sin(a) - 0.15f) / 0.3f, 2f)) * Mathf.Max(0f, z));
                Vector3 r = Section(SkirtKeys, (y - SkirtLow) / (SkirtTop - SkirtLow));
                float far = Mathf.Lerp(0.6f, 0.775f, spill), low = Mathf.Lerp(PlinthTop + 0.002f, 0.17f + Ragged(a, 9) * 0.26f, spill), scale, deep = Mathf.Lerp(0.27f, 0.3f, w);
                if (w < foot)
                {
                    // Up the side of the plinth, over its edge, then in and up to the hips in one sweep.
                    float t = w / foot, up = Mathf.Clamp01((t - 0.4f) / 0.6f);
                    y = t < 0.4f ? Mathf.Lerp(low, PlinthTop + 0.012f, t * 2.5f) : Mathf.Lerp(PlinthTop + 0.012f, SkirtLow, Mathf.Pow(up, 1.7f));
                    y += (1f - fold.y) * 0.03f * (1f - up);
                    r.x = Mathf.Lerp(far, r.x, up); r.y = Mathf.Lerp(far, r.y, up); r.z = Mathf.Lerp(-0.03f, r.z, up);
                    deep = Mathf.Lerp(Mathf.Lerp(0.24f, 0.15f, spill), 0.27f, up);
                }
                scale = 1f - fold.y * deep;
                // The hem is turned under, so that it has a thickness and a shadow of its own.
                if (row < 0.5f) { scale -= 0.07f; y += 0.03f; }
                return new Vector3(x * r.x * scale, y, z * r.y * scale + r.z);
            }
            Skirt[Slot.Stone].Surface(pleats.Across, rows, true, Robe, new Vector3(0f, 0.7f, 0f), p => !InTear(p, 0.95f, 0.74f, 0.17f, 0.14f) && !InTear(p, 3.75f, 0.8f, 0.12f, 0.17f));

            // Where the stone has broken away there is a wet thigh, and the bone in it.
            foreach (Vector2 tear in new[] { new Vector2(0.95f, 0.74f), new Vector2(3.75f, 0.8f) })
            {
                Frame at = OnSkirt(tear.x, tear.y, 0.1f, 0.11f);
                Skirt[Slot.Flesh].Tube(Curve.Through(9, at.Point(new Vector3(0f, -0.24f, -0.06f)), at.Point(new Vector3(0.01f, 0f, 0f)), at.Point(new Vector3(-0.01f, 0.24f, -0.07f))), Curve.Taper(9, 0.075f, 0.085f), 12, 0.35f, 4);
                Skirt[Slot.OldBone].Tube(Curve.Through(7, at.Point(new Vector3(0.02f, -0.15f, 0.045f)), at.Point(new Vector3(0f, 0f, 0.075f)), at.Point(new Vector3(-0.02f, 0.15f, 0.04f))), new[] { 0.02f, 0.016f, 0.014f, 0.013f, 0.014f, 0.016f, 0.02f }, 7);
            }
            // People in the skirt. They can only be made out from close by.
            Shape cloth = Skirt[Slot.Stone];
            PressedFace(Skirt, OnSkirt(-0.76f, 0.79f, 0.25f, 0.0f), 1.05f, 1);
            PressedHand(cloth, OnSkirt(-1.15f, 0.9f, 0.2f, 0f), 1.05f, false, 1);
            PressedHand(cloth, OnSkirt(-0.36f, 0.66f, -0.3f, 0f), 1.05f, true, 2);
            PressedFace(Skirt, OnSkirt(2.75f, 0.86f, -0.3f, 0.03f), 1.05f, 2);
            PressedHand(cloth, OnSkirt(2.3f, 1.02f, 0.3f), 1.1f, true, 3);
            // One of them has got four fingers out under the hem.
            Ornament.Hand(Skirt[Slot.OldBone], Frame.Facing(new Vector3(-0.2f, 0.375f, 0.56f), new Vector3(-0.25f, -0.1f, 1f), Vector3.up), 0.17f, 0.42f, 8);

            // A shorter robe over it, with a torn hem that keeps the bend at the hips closed.
            var over = new Pleats(10, 8);
            Vector3 Over(float u, float v)
            {
                float w = Mathf.Clamp01((v * 7f - 1f) / 6f);
                Vector2 fold = over.At(u, w + 3f);
                float a = fold.x, y = Mathf.Lerp(-0.38f + Ragged(a, 21) * 0.34f, 0.72f, w);
                Vector3 r = Section(WaistKeys, w);
                float scale = 1.06f - fold.y * Mathf.Lerp(0.23f, 0.15f, w);
                if (v * 7f < 0.5f) { scale -= 0.12f; y += 0.03f; }
                return new Vector3(Mathf.Sin(a) * r.x * scale, y, Mathf.Cos(a) * r.y * scale + r.z);
            }
            Waist[Slot.Stone].Surface(over.Across, 7, true, Over, Vector3.zero);

            // Across the front a mantle is caught up at both hips and hangs in heavy loops.
            var loops = new Pleats(6, 12, 0f, 1f);
            Vector3 Loop(float u, float v)
            {
                Vector2 fold = loops.At(v, 0.5f, 0f);
                float across = u * 2f - 1f, a = across * 1.12f, e = fold.x, sag = Mathf.Lerp(0.05f, 0.3f, e) * (1f - Mathf.Pow(Mathf.Abs(across + 0.12f), 1.7f));
                float y = Mathf.Lerp(0.2f, -0.2f, e) - sag, lift = 0.055f * Mathf.Sqrt(Mathf.Max(0f, 1f - across * across)) + 0.012f;
                Vector3 r = Section(WaistKeys, (y + 0.38f) / 1.1f);
                float low = Mathf.Max(0f, -0.38f - y) * 0.36f;
                return new Vector3(Mathf.Sin(a) * (r.x + low + lift - fold.y * 0.05f), y, Mathf.Cos(a) * (r.y + low + lift - fold.y * 0.062f) + r.z);
            }
            Waist[Slot.Stone].Surface(15, loops.Across, false, Loop, new Vector3(0f, -0.1f, -0.4f));
            Lace(Waist[Slot.OldBone], (t, d) => Loop(t, 1f) + new Vector3(0f, -d, 0.006f), 13, 0.036f, 0.0026f);

            // One is under the girdle, just below the fire.
            Frame Belly(float a, float y, float lean) { Vector3 r = Section(WaistKeys, (y + 0.38f) / 1.1f) * 1.06f; return Frame.Facing(new Vector3(Mathf.Sin(a) * r.x, y, Mathf.Cos(a) * r.y), new Vector3(Mathf.Sin(a), 0.05f, Mathf.Cos(a)), new Vector3(lean, 1f, 0f)); }
            PressedFace(Waist, Belly(0.02f, 0.4f, -0.16f), 1f, 11);

            // What is under the stone at the waist. It only shows when the statue breaks.
            Waist[Slot.Flesh].Tube(Curve.Through(7, new Vector3(0f, 0.2f, 0f), new Vector3(0f, 0.5f, -0.02f), new Vector3(0f, 0.8f, 0f)), Curve.Taper(7, 0.15f, 0.13f), 10, 0.2f, 5);
            for (int i = 0; i < 6; i++) Waist[Slot.OldBone].Blob(new Vector3(0f, 0.3f + i * 0.075f, -0.13f), new Vector3(0.045f, 0.028f, 0.04f), 0.2f, i, 5, 7);
        }

        // ---------------------------------------------------------------- chest

        // From 0.5 below the waist joint to 1.2 above it.
        const float BodyLow = -0.42f, BodyHigh = 1.18f;
        static readonly Vector3[] BodyKeys =
        {
            new Vector3(0.275f, 0.25f, 0.01f), new Vector3(0.225f, 0.2f, 0.01f), new Vector3(0.22f, 0.205f, 0.01f), new Vector3(0.245f, 0.225f, 0f),
            new Vector3(0.262f, 0.225f, -0.015f), new Vector3(0.225f, 0.185f, -0.03f), new Vector3(0.1f, 0.1f, -0.02f)
        };

        static float Front(float x, float y)
        {
            Vector3 r = Section(BodyKeys, (y - BodyLow) / (BodyHigh - BodyLow));
            return r.z + r.y * Mathf.Sqrt(Mathf.Max(0.05f, 1f - x * x / (r.x * r.x)));
        }

        float CageFront(float x, float y) => Front(x, y + CageMiddle.y);

        static bool InWound(Vector3 p, float x = -0.185f) => p.z > 0f && Mathf.Pow((p.x - x) / 0.075f, 2f) + Mathf.Pow((p.y - 0.33f) / 0.2f, 2f) + (Noise.Value(p.x * 21f + 4f, p.y * 21f + 9f) - 0.5f) * 1.1f < 1f;

        /// <summary>How far round from the front the mantle opens.</summary>
        static float Opening(float v) => Mathf.Lerp(0.95f, 0.72f, v) + Mathf.Sin(v * 9f) * 0.04f;

        /// <summary>The mantle: over the shoulders and down the back. V runs from the hem to the neck.</summary>
        static Vector3 Mantle(float a, float v, float cut, float lift)
        {
            float y = Mathf.Lerp(-0.85f + Ragged(a, 41) * 0.55f, 1.19f, v);
            Vector3 r = Section(BodyKeys, (y - BodyLow) / (BodyHigh - BodyLow));
            float low = Mathf.Max(0f, BodyLow - y), out_ = 0.035f + 0.07f * (1f - v) + low * 0.16f + lift, shoulder = Mathf.Exp(-Mathf.Pow((y - 0.93f) / 0.2f, 2f));
            float hump = Mathf.Max(0f, -Mathf.Cos(a)) * Mathf.Exp(-Mathf.Pow((y - 0.9f) / 0.26f, 2f)) * 0.07f, scale = 1f - cut * Mathf.Lerp(0.34f, 0.17f, v);
            return new Vector3(Mathf.Sin(a) * (r.x + out_ + shoulder * 0.05f) * scale, y, Mathf.Cos(a) * (r.y + out_ + hump) * scale + r.z);
        }

        void BuildBody()
        {
            // The dress across the front, pulled tight over the ribs, with the arch cut through it.
            Body[Slot.Stone].Surface(36, 19, false, (u, v) =>
            {
                float a = Mathf.Lerp(-1.45f, 1.45f, u), y = Mathf.Lerp(BodyLow, BodyHigh, v);
                Vector3 r = Section(BodyKeys, v);
                float x = Mathf.Sin(a) * r.x, near = Mathf.Clamp01((Mathf.Abs(x) - 0.12f) / 0.08f), below = 1f - Smooth(-0.1f, 0.25f, y);
                float ribs = y > 0.2f && y < 0.85f ? Mathf.Sin((y + Mathf.Abs(x) * 0.7f) * 75f) * 0.008f * near : 0f;
                float scale = 1f - (1f - Fold(a, y + 5f, 21, 14, 0.7f)) * Mathf.Lerp(0.09f * near + 0.03f, 0.24f, below) + ribs / r.x;
                return new Vector3(x * scale, y + (1f - v) * Ragged(a, 31) * 0.3f, Mathf.Cos(a) * r.y * scale + r.z);
            }, Vector3.zero, p => !(p.z > 0f && GothicCraft.InArch(p.x, p.y - CageMiddle.y, ArchWide, ArchBottom, ArchSpring, ArchTop, 0.012f)) && !InWound(p));

            // One side of the ribs has lost its stone.
            Body[Slot.Flesh].Surface(14, 18, false, (u, v) =>
            {
                float x = Mathf.Lerp(-0.25f, -0.09f, u), y = Mathf.Lerp(0.08f, 0.58f, v);
                return new Vector3(x, y, Front(Mathf.Max(x, -0.215f), y) - 0.035f - Mathf.Max(0f, -x - 0.21f) * 1.5f + (Noise.Fbm(x * 17f + 5f, y * 17f + 5f, 3f, 3) - 0.5f) * 0.035f);
            }, new Vector3(0f, 0.3f, -1f));
            for (int k = 0; k < 5; k++)
            {
                float y = 0.17f + k * 0.082f;
                Vector3 Rib(float x, float drop) => new Vector3(x, y - drop, Front(Mathf.Max(x, -0.21f), y) - 0.02f - Mathf.Max(0f, -x - 0.2f));
                Body[Slot.OldBone].Tube(Curve.Through(7, Rib(-0.245f, -0.035f), Rib(-0.19f, 0f), Rib(-0.12f, 0.035f)), Curve.Taper(7, 0.014f, 0.01f), 7, 0.2f, k);
            }

            var pleats = new Pleats(13, 27);
            const int rows = 14;
            Vector3 Cloak(float u, float v)
            {
                float w = Mathf.Clamp01((v * rows - 1f) / (rows - 1f)), open = Opening(w), side = Mathf.Min(u, 1f - u);
                Vector2 fold = pleats.At(u, w * 2f);
                float a = Mathf.Lerp(open, Mathf.PI * 2f - open, Mathf.Clamp01(Mathf.Lerp(u, fold.x / (Mathf.PI * 2f), Smooth(0.03f, 0.1f, side))));
                Vector3 p = Mantle(a, w, fold.y * Smooth(0.035f, 0.09f, side), side < 0.004f ? -0.04f : 0f);
                if (v * rows < 0.5f) p = new Vector3(p.x * 0.88f, p.y + 0.035f, p.z * 0.88f);
                return p;
            }
            Body[Slot.Stone].Surface(pleats.Across, rows, false, Cloak, new Vector3(0f, 0.3f, 0f), p => !InWound(p, -0.225f) && !InTear(p, 2.45f, 0.42f, 0.17f, 0.12f));
            Piping(Body[Slot.Gilt], u => Cloak(u, 2.2f / rows), pleats.Across, 0.0038f);
            // Broken at the back as well: spine and wet flesh.
            Body[Slot.Flesh].Blob(new Vector3(0.12f, 0.42f, -0.15f), new Vector3(0.09f, 0.17f, 0.06f), 0.3f, 6, 9, 12);
            for (int k = 0; k < 4; k++) Body[Slot.OldBone].Tube(Curve.Through(6, new Vector3(0.05f, 0.35f + k * 0.055f, -0.225f), new Vector3(0.13f, 0.34f + k * 0.055f, -0.222f), new Vector3(0.21f, 0.31f + k * 0.055f, -0.15f)), Curve.Taper(6, 0.011f, 0.009f), 6, 0.2f, k);

            // The embroidered border: gilt letters on dark cloth, down both edges beside the arch.
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 On(float along, float in_, float lift)
                {
                    float v = Mathf.Lerp(0.36f, 0.93f, along), a = Opening(v) + Mathf.Lerp(0.02f, 0.2f, in_);
                    return Mantle(s > 0 ? a : Mathf.PI * 2f - a, v, 0f, 0.007f + lift);
                }
                Func<Vector3, bool> whole = p => !InWound(p, -0.225f);
                Body[Slot.Shroud].Surface(3, 18, false, (u, v) => On(v, u, 0f), new Vector3(0f, 0.3f, 0f), whole);
                foreach (float edge in new[] { 0f, 1f })
                    if (s > 0) Piping(Body[Slot.Gilt], t => On(t, edge, 0.002f), 20, 0.0045f);
                    else { Piping(Body[Slot.Gilt], t => On(t * 0.3f, edge, 0.002f), 8, 0.0045f); Piping(Body[Slot.Gilt], t => On(0.62f + t * 0.38f, edge, 0.002f), 8, 0.0045f); }
                Ornament.Skin band = (u, v, lift) => On(u, v, lift);
                if (s > 0) Ornament.Script(Body[Slot.Gilt], band, 20, 0.2f, 0.8f, 0.0034f, 4);
                else { Ornament.Script(Body[Slot.Gilt], band, 6, 0.2f, 0.8f, 0.0034f, 5, 0f, 0.29f); Ornament.Script(Body[Slot.Gilt], band, 7, 0.2f, 0.8f, 0.0034f, 6, 0.64f, 1f); }
            }

            // Two people are climbing up inside the back.
            Shape cloth = Body[Slot.Stone];
            Frame Back(float a, float v, float lean, float sink) { Vector3 p = Mantle(a, v, 0f, -sink), out_ = new Vector3(p.x, 0.02f, p.z); return Frame.Facing(p, out_, Vector3.up + Vector3.Cross(Vector3.up, out_).normalized * lean); }
            PressedFace(Body, Back(3.3f, 0.62f, -0.2f, 0.0f), 1.05f, 7);
            PressedHand(cloth, Back(3.95f, 0.7f, 0.25f, 0f), 1.15f, false, 7);
            PressedHand(cloth, Back(2.68f, 0.72f, -0.2f, 0f), 1.15f, true, 8);
            // And one has a hand on the breastbone.
            Frame Fore(float x, float y, float lean, float sink) => Frame.Facing(new Vector3(x, y, Front(x, y) - sink), new Vector3(x * 3f, 0f, 1f), new Vector3(lean, 1f, 0f));
            PressedHand(cloth, Fore(0.105f, 0.99f, 0.7f, 0.016f), 1.05f, false, 13);

            // Melted votive church candles dripped onto both shoulder ledges so flame motion reads clearly from 12 m.
            for (int s = -1; s <= 1; s += 2)
            {
                for (int c = 0; c < 2; c++)
                {
                    Vector3 foot = new Vector3(s * (0.215f + c * 0.052f), 0.96f - c * 0.045f, 0.055f - c * 0.065f);
                    float tall = 0.125f + (c == 0 ? 0.055f : 0f) + (s > 0 ? 0.02f : 0f);
                    Vector3 tip = foot + new Vector3(s * 0.008f, tall, 0.005f);
                    Body[Slot.Wax].Blob(foot, new Vector3(0.036f, 0.016f, 0.036f), 0.35f, c + (s > 0 ? 10 : 20), 4, 6);
                    Body[Slot.Wax].Tube(new[] { foot, Vector3.Lerp(foot, tip, 0.5f), tip }, new[] { 0.021f, 0.015f, 0.015f }, 6);
                    AddFlame(Body, tip + Vector3.up * 0.006f, 0.098f, 0.019f);
                }
                // Carved stone breather vents behind the shoulders.
                AddVent(Body, new Vector3(s * 0.19f, 0.96f, -0.20f), new Vector3(s * 0.35f, 1f, -0.55f), 0.38f);
            }

            BuildGirdle();
            BuildNeck();
        }

        void BuildGirdle()
        {
            // A knotted cord under the arch, with what it has collected hung from it.
            const float level = 0.075f;
            Vector3 On(float a, float y, float lift) { Vector3 r = Section(BodyKeys, (y - BodyLow) / (BodyHigh - BodyLow)); return new Vector3(Mathf.Sin(a) * (r.x + lift), y, Mathf.Cos(a) * (r.y + lift) + r.z); }
            for (int strand = 0; strand < 2; strand++)
                Piping(Body[Slot.Rope], t => { float a = Mathf.Lerp(-1.25f, 1.25f, t), twist = t * 42f + strand * Mathf.PI; return On(a, level + Mathf.Sin(twist) * 0.008f, 0.016f + Mathf.Cos(twist) * 0.008f); }, 42, 0.0085f);
            Body[Slot.Rope].Blob(On(0.42f, level, 0.03f), new Vector3(0.026f, 0.03f, 0.022f), 0.3f, 3, 6, 9);
            Ornament.Beads(Body, new[] { On(-0.75f, level, 0.03f), On(-0.5f, 0.0f, 0.05f), On(-0.1f, -0.02f, 0.06f), On(0.28f, level - 0.02f, 0.04f) }, 0.0115f, Slot.OldBone);
            Vector3[] tail = { On(0.42f, level, 0.04f), On(0.62f, -0.12f, 0.065f), On(0.6f, -0.33f, 0.07f) };
            Ornament.Beads(Body, tail, 0.0105f, Slot.OldBrass);
            Ornament.Skull(Body, Frame.Facing(tail[2] + new Vector3(0f, -0.045f, 0.01f), new Vector3(0.25f, -0.12f, 1f), Vector3.up), 0.085f, 0.5f, true, 2);
            // Keys on an iron ring. One is for something very large.
            Vector3 hook = On(-0.72f, level - 0.045f, 0.045f);
            var ring = new Vector3[13];
            for (int i = 0; i <= 12; i++) ring[i] = hook + new Vector3(Mathf.Sin(i * 0.5236f) * 0.03f, Mathf.Cos(i * 0.5236f) * 0.03f, 0f);
            Body[Slot.DarkMetal].Tube(ring, Curve.Taper(13, 0.0042f, 0.0042f), 5);
            for (int k = 0; k < 3; k++)
            {
                float size = k == 1 ? 1.5f : 1f, lean = (k - 1) * 0.3f;
                Shape iron = Body[k == 1 ? Slot.OldBrass : Slot.DarkMetal].Place(hook + new Vector3((k - 1) * 0.02f, -0.028f, 0.006f + k * 0.003f), new Vector3(8f, 0f, lean * 57f), size);
                var bow = new Vector3[9];
                for (int i = 0; i <= 8; i++) bow[i] = new Vector3(Mathf.Sin(i * 0.7854f) * 0.014f, -0.014f + Mathf.Cos(i * 0.7854f) * 0.014f, 0f);
                iron.Tube(bow, Curve.Taper(9, 0.0034f, 0.0034f), 5);
                iron.Tube(new[] { new Vector3(0f, -0.028f, 0f), new Vector3(0f, -0.034f, 0f), new Vector3(0f, -0.036f, 0f), new Vector3(0f, -0.105f, 0f) }, new[] { 0.0062f, 0.0062f, 0.0038f, 0.0036f }, 6);
                iron.Box(new Vector3(0.012f, -0.092f, 0f), new Vector3(0.02f, 0.009f, 0.005f));
                iron.Box(new Vector3(0.01f, -0.076f, 0f), new Vector3(0.015f, 0.007f, 0.005f));
            }
        }

        void BuildNeck()
        {
            // Throat: the veil at the back, cords and windpipe in front.
            var pleats = new Pleats(11, 52, 1.15f, Mathf.PI * 2f - 1.15f);
            neck[Slot.Stone].Surface(pleats.Across, 8, false, (u, v) =>
            {
                // The long end of the veil. It hangs from the neck, so that it lies on the back however far the head is bowed.
                Vector2 fold = pleats.At(u, v, 0f);
                float back = Mathf.Max(0f, -Mathf.Cos(fold.x)), y = Mathf.Lerp(0.3f, -0.12f - 0.42f * back + Ragged(fold.x, 53) * 0.12f, v), r = Mathf.Lerp(0.13f, 0.255f, Smooth(0f, 0.7f, v)) + back * 0.05f * v;
                r *= 1f - fold.y * Mathf.Lerp(0.05f, 0.22f, v);
                return new Vector3(Mathf.Sin(fold.x) * r * 1.02f, y, Mathf.Cos(fold.x) * r * 0.98f);
            }, Vector3.zero);
            neck[Slot.Flesh].Tube(Curve.Through(10, new Vector3(0f, -0.1f, 0f), new Vector3(0f, 0.08f, 0.01f), new Vector3(0f, 0.25f, 0.01f)), Curve.Taper(10, 0.064f, 0.058f), 10, 0.35f, 7);
            for (int k = 0; k < 7; k++)
            {
                float x = (k - 3) * 0.0165f, wide = Mathf.Abs(k - 3) / 3f;
                neck[Slot.Flesh].Tube(Curve.Through(7, new Vector3(x * 0.8f, -0.1f, 0.055f), new Vector3(x * 1.3f, 0.07f, 0.074f - wide * 0.03f), new Vector3(x * 1.8f, 0.24f, 0.05f - wide * 0.04f)), Curve.Taper(7, 0.009f, 0.007f), 5);
            }
            // The windpipe, ringed.
            for (int k = 0; k < 7; k++) neck[Slot.OldBone].Tube(Curve.Through(6, new Vector3(-0.02f, k * 0.026f - 0.02f, 0.066f), new Vector3(0f, k * 0.026f - 0.023f, 0.088f), new Vector3(0.02f, k * 0.026f - 0.02f, 0.066f)), Curve.Taper(6, 0.0055f, 0.0055f), 5);
        }

        void BuildCage()
        {
            Vector3 middle = CageMiddle;
            Vector3 On(float x, float y, float lift) => middle + new Vector3(x, y, CageFront(x, y) + lift);
            Body[Slot.Shroud].Surface(14, 10, false, (u, v) =>
            {
                float x = Mathf.Lerp(-1f, 1f, u) * 0.185f, top = ArchTop + 0.05f, y = Mathf.Lerp(ArchBottom - 0.04f, top, v);
                float bowl = Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(u * 2f - 1f, 4f))) * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(v * 2f - 1f, 6f)));
                return middle + new Vector3(x * (0.6f + 0.4f * bowl), y, Mathf.Lerp(CageFront(x * 0.6f, y) - 0.02f, -0.175f, bowl));
            }, middle + Vector3.back * 5f);
            GothicCraft.PointedArch(Body[Slot.Stone], middle, ArchWide * 1.16f, ArchBottom - 0.02f, ArchSpring, ArchTop + 0.055f, CageFront, 0.008f, V(0.028f, 0.024f), 28, 8);
            GothicCraft.PointedArch(Body[Slot.OldBone], middle, ArchWide * 1.07f, ArchBottom, ArchSpring, ArchTop + 0.024f, CageFront, 0.026f, V(0.0085f, 0.0085f), 28, 6);
            GothicCraft.PointedArch(Body[Slot.Gilt], middle, ArchWide, ArchBottom, ArchSpring, ArchTop, CageFront, 0.012f, V(0.012f, 0.011f), 28, 6);
            // Leaf hooks climb the arch to a bud.
            for (int s = -1; s <= 1; s += 2)
            {
                var edge = new Vector3[6];
                for (int i = 0; i < 6; i++) { Vector2 p = GothicCraft.ArchOutline(0.26f + i * 0.042f, ArchWide * 1.26f, ArchBottom, ArchSpring, ArchTop + 0.075f); edge[i] = On(p.x * -s, p.y, 0.012f); }
                Ornament.Crockets(Body[Slot.Stone], edge, new Vector3(s, 0.6f, 0.35f), 5, 0.036f);
                // A twisted shaft on each side with a worn capital.
                Vector3[] shaft = { On(s * 0.196f, ArchBottom + 0.005f, 0.012f), On(s * 0.196f, -0.08f, 0.014f), On(s * 0.196f, ArchSpring + 0.01f, 0.012f) };
                if (s > 0) // On the other side the stone has gone, and the shaft with it.
                {
                    Vector3[] path = Curve.Through(10, shaft);
                    Body[Slot.Stone].Tube(path, Curve.Taper(10, 0.011f, 0.011f), 7);
                    Ornament.Twist(Body[Slot.OldBone], Ornament.Limb(path, Curve.Radii(10, V(0.0115f, 0.0115f), V(0.0115f, 0.0115f)), Vector3.right), 2, 4f, 0.02f, 0.98f, 0.0042f);
                    Body[Slot.Stone].Blob(shaft[2], new Vector3(0.024f, 0.017f, 0.022f), 0.2f, 3, 6, 9);
                }
            }
            Body[Slot.OldBone].Blob(On(0f, ArchTop + 0.105f, 0.012f), new Vector3(0.017f, 0.03f, 0.017f), 0.15f, 2, 7, 9);
            Body[Slot.Stone].Sweep(new[] { On(-0.2f, ArchBottom - 0.02f, 0.01f), On(-0.1f, ArchBottom - 0.02f, 0.025f), On(0f, ArchBottom - 0.02f, 0.03f), On(0.1f, ArchBottom - 0.02f, 0.025f), On(0.2f, ArchBottom - 0.02f, 0.01f) },
                Curve.Radii(5, V(0.026f, 0.035f), V(0.03f, 0.04f), V(0.026f, 0.035f)), Vector3.up, 8);
            // Thin bars split left and right so they bend outward when the cage breaks.
            barsLeft = Add("Cage bars left", Body, On(-ArchWide, 0f, 0f));
            barsRight = Add("Cage bars right", Body, On(ArchWide, 0f, 0f));
            foreach (float x in new[] { -0.112f, -0.062f, 0.062f, 0.112f })
            {
                Part host = x < 0f ? barsLeft : barsRight;
                Vector3 pin = host.RestPosition;
                float top = GothicCraft.ArchTop(x, ArchWide, ArchSpring, ArchTop) - 0.01f, bend = Mathf.Abs(x) < 0.1f ? 0.022f : 0.006f;
                host[Slot.DarkMetal].Tube(Curve.Through(8, On(x, ArchBottom, 0f) - pin, On(x * 1.08f, -0.08f, bend) - pin, On(x * 1.05f, 0.1f, bend) - pin, On(x, top, 0f) - pin), Curve.Taper(8, 0.0085f, 0.0075f), 6);
            }
            foreach (float y in new[] { -0.13f, 0.17f })
                Body[Slot.DarkMetal].Tube(Curve.Through(7, On(-ArchWide * 0.96f, y, 0f), On(0f, y, 0.018f), On(ArchWide * 0.96f, y, 0f)), Curve.Taper(7, 0.007f, 0.007f), 5);
        }

        // ---------------------------------------------------------------- head

        /// <summary>A direction on the head, with turn 0 at the face and 180 at the back.</summary>
        static Vector3 FaceDirection(float turn, float polar) => new Vector3(Mathf.Sin(polar) * Mathf.Sin(turn), Mathf.Cos(polar), Mathf.Sin(polar) * Mathf.Cos(turn));

        static float Dent(float x, float y, float cx, float cy, float sx, float sy) => Mathf.Exp(-(Mathf.Pow((x - cx) / sx, 2f) + Mathf.Pow((y - cy) / sy, 2f)) * 0.5f);

        /// <summary>A calm young face with its eyes closed, under a veil so fine that only its creases show. In head space.</summary>
        static Vector3 VeiledFace(Vector3 direction, float sink = 0f)
        {
            Vector3 p = Face.Point(direction, 0.3f);
            float x = p.x, y = p.y, wide = Mathf.Abs(x), front = Smooth(0.1f, 0.6f, direction.z);
            // Full closed lids, with the lashes as a cut line that curves down.
            float bow = (wide - Face.EyeSpread) / 0.0145f, lash = 0.1075f + 0.0032f * bow * bow;
            p.z += front * (0.0085f * Dent(wide, y, Face.EyeSpread, 0.1125f, 0.0115f, 0.0068f) - 0.0045f * Mathf.Exp(-Mathf.Pow((y - lash) / 0.0013f, 2f)) * Smooth(1.25f, 0.8f, Mathf.Abs(bow)));
            // The lips have parted a little.
            p.z -= front * 0.006f * Dent(x, y, 0f, 0.0442f, 0.011f, 0.0019f);
            float calm = Dent(wide, y, 0f, 0.085f, 0.04f, 0.055f), crease = Mathf.Abs(Mathf.Sin(x * (1f + Mathf.Pow((y - 0.12f) * 5f, 2f)) * 150f + Noise.Value(x * 30f + 7f, y * 14f + 3f) * 4f));
            p += direction * (0.002f + 0.0042f * (1f - calm) * (crease - 0.5f) - sink);
            return FaceAt + p * FaceSize;
        }

        /// <summary>A point on the front of the veiled face, from how far across and up it is at human size.</summary>
        static Vector3 OnFace(float x, float y, float sink = 0f)
        {
            float nx = x / 0.0735f, ny = (y - 0.118f) / 0.118f;
            return VeiledFace(new Vector3(nx, ny, Mathf.Sqrt(Mathf.Max(0.02f, 1f - nx * nx - ny * ny))).normalized, sink);
        }

        /// <summary>Below the chin the cloth hangs free in long folds, torn off at the throat.</summary>
        static Vector3 Veil(float across, float t)
        {
            Vector3 chin = VeiledFace(FaceDirection(across * 1.6f, 2.5f));
            float fold = Mathf.Pow(Mathf.Abs(Mathf.Sin(across * 13f + Noise.Value(across * 3f + 5f, t * 2f) * 2f)), 0.6f), long_ = 0.25f + (Noise.Value(across * 5f + 11f, 2f) - 0.5f) * 0.17f;
            var loose = new Vector3(across * Mathf.Lerp(0.115f, 0.15f, t), chin.y - 0.01f - t * long_, Mathf.Lerp(0.105f, 0.075f, t) * Mathf.Sqrt(Mathf.Max(0f, 1f - across * across * 0.8f)) + 0.02f + fold * 0.036f);
            return Vector3.Lerp(chin, loose, Smooth(0f, 0.4f, t));
        }

        static bool InCheek(Vector3 p) => p.x > 0f && Mathf.Pow((p.x - 0.082f) / 0.03f, 2f) + Mathf.Pow((p.y - 0.05f) / 0.05f, 2f) + (Noise.Value(p.x * 45f, p.y * 45f) - 0.5f) * 0.9f < 1f;

        void BuildHead()
        {
            // The veil down the back of the head and over the shoulders.
            var pleats = new Pleats(13, 33, 1.5f, Mathf.PI * 2f - 1.5f);
            Vector3 Fall(float u, float v) { Vector2 fold = pleats.At(u, v * 2f, 0.7f * Smooth(0f, 0.1f, Mathf.Min(u, 1f - u))); return Hood(fold.x, v, fold.y); }
            Head[Slot.Stone].Surface(pleats.Across, 12, false, Fall, new Vector3(0f, 0.1f, 0f), p => !InTear(p, 4.3f, 0.21f, 0.33f, 0.075f));
            Lace(Head[Slot.OldBone], (t, d) => Hood(Mathf.Lerp(1.5f, Mathf.PI * 2f - 1.5f, t), 1f - d, 0f) * 1.01f, 14, 0.045f, 0.0026f);
            // A piece of the hood is gone over one ear. There is a second face looking out of the back.
            Head[Slot.Flesh].Blob(new Vector3(-0.05f, 0.21f, -0.07f), new Vector3(0.085f, 0.1f, 0.09f), 0.25f, 8, 9, 12);
            for (int k = 0; k < 5; k++) Head[Slot.OldBone].Blob(new Vector3(-0.128f + k * k * 0.0015f, 0.175f + k % 2 * 0.008f, -0.02f - k * 0.021f), new Vector3(0.012f, 0.017f, 0.0095f), 0.1f, k, 5, 6);
            PressedFace(Head, Frame.Facing(new Vector3(0.012f, 0.2f, -0.185f), new Vector3(0.05f, -0.05f, -1f), new Vector3(0.16f, 1f, 0f)), 1.2f, 5);
            // The hollow it opens on.
            Head[Slot.Flesh].Surface(16, 12, false, (u, v) =>
            {
                float a = Mathf.Lerp(-1.75f, 1.75f, u), polar = Mathf.Lerp(0.25f, 2.75f, v);
                Vector3 d = new Vector3(Mathf.Sin(polar) * Mathf.Sin(a), Mathf.Cos(polar), -Mathf.Sin(polar) * Mathf.Cos(a));
                float vein = Noise.Fbm(d.x * 5f + 9f, d.y * 5f + 9f, d.z * 5f, 3) - 0.5f;
                return new Vector3(0f, 0.17f, 0.0f) + Vector3.Scale(d, new Vector3(0.115f, 0.2f, 0.125f)) * (1f - vein * 0.2f);
            }, new Vector3(0f, 0.17f, 3f));
            // Fine iron wires holding the veiled mask inside the hood rim.
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 2; k++)
                    Head[Slot.DarkMetal].Tube(new[] { new Vector3(s * 0.135f, 0.24f - k * 0.09f, 0.08f), new Vector3(s * 0.095f, 0.21f - k * 0.08f, 0.12f) }, new[] { 0.0024f, 0.0024f }, 4);
            BuildInside();
        }

        static readonly Vector3 InnerMiddle = new Vector3(0f, 0.165f, -0.035f), InnerMouth = new Vector3(0.004f, -0.094f, 0f);
        /// <summary>Its eyes: across, up and how big. No two are level, and there is one too many. Then one more.</summary>
        static readonly Vector3[] InnerEyes = { new Vector3(-0.037f, 0.054f, 0.0155f), new Vector3(0.038f, 0.041f, 0.019f), new Vector3(0.01f, 0.112f, 0.0115f), new Vector3(-0.056f, 0.004f, 0.0085f) };

        /// <summary>The skin of the inner face: an ordinary face down to the nose, and below that pulled to three times its length. Measured from its middle.</summary>
        static Vector3 InnerSkin(float x, float y)
        {
            float faceY = y > -0.012f ? 0.066f + (y + 0.012f) / 1.2f : 0.066f + (y + 0.012f) / 2.73f, half = 0.0725f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((faceY - 0.118f) / 0.118f, 2f)));
            float z = Face.Front(Mathf.Clamp(x / 1.2f, -half, half), faceY, 1f).z * 1.05f - 0.014f;
            for (int e = 0; e < InnerEyes.Length; e++)
            {
                Vector3 eye = InnerEyes[e];
                // The two in the right places already have hollows. The others have only opened.
                z += 0.005f * Dent(x, y, eye.x, eye.y + eye.z * 1.2f, eye.z * 1.2f, eye.z * 0.4f) - (e < 2 ? 0.006f : 0.013f) * Mathf.Exp(-Mathf.Pow((Mathf.Pow(x - eye.x, 2f) + Mathf.Pow(y - eye.y, 2f)) / (eye.z * eye.z * 1.5f), 1.5f));
            }
            z -= 0.016f * Dent(Mathf.Abs(x), y, 0.066f, -0.075f, 0.014f, 0.045f);
            // Creases run into the corners of the mouth, as if it were being pulled off.
            float dx = x - InnerMouth.x, dy = y - InnerMouth.y, far = Mathf.Sqrt(dx * dx * 3f + dy * dy);
            z += (Mathf.Abs(Mathf.Sin(Mathf.Atan2(dy, dx * 1.7f) * 9f)) - 0.5f) * 0.006f * Smooth(0.17f, 0.09f, far);
            return new Vector3(x, y, z);
        }

        void BuildInside()
        {
            Shape skin = inside[Slot.EyeWhite], ball = skin, flesh = inside[Slot.Flesh], teeth = inside[Slot.Bone], dark = inside[Slot.Pupil];
            const float mouthWide = 0.04f, mouthTall = 0.072f;
            skin.Surface(22, 26, false, (u, v) =>
            {
                float y = Mathf.Lerp(-0.19f, 0.188f, v), low = y > -0.012f ? (y + 0.012f) / 1.2f - 0.052f : (y + 0.012f) / 2.73f - 0.052f, x = (u * 2f - 1f) * 0.0868f * Mathf.Sqrt(Mathf.Max(0f, 1f - low * low / 0.013925f));
                return InnerMiddle + InnerSkin(x, y);
            }, InnerMiddle + Vector3.back, p => Mathf.Pow((p.x - InnerMouth.x) / mouthWide, 2f) + Mathf.Pow((p.y - InnerMiddle.y - InnerMouth.y) / mouthTall, 2f) > 1f);
            Vector3 Lip(float a, float scale, float z) { float x = InnerMouth.x + Mathf.Sin(a) * mouthWide * scale, y = InnerMouth.y + Mathf.Cos(a) * mouthTall * scale; return InnerMiddle + new Vector3(x, y, InnerSkin(x, y).z + z); }
            var lip = new Vector3[29];
            for (int i = 0; i <= 28; i++) lip[i] = Lip(i % 28 * Mathf.PI / 14f, 1.03f, 0f);
            flesh.Tube(lip, Curve.Taper(29, 0.0065f, 0.0065f), 6, 0.3f, 2);
            // Teeth all the way round, and a second ring behind them. They are ordinary teeth.
            for (int ring = 0; ring < 2; ring++)
            {
                int count = ring == 0 ? 22 : 16;
                for (int k = 0; k < count; k++)
                {
                    float a = (k + rng.Signed() * 0.2f) / count * Mathf.PI * 2f, scale = 1f - ring * 0.16f, long_ = (0.0125f + rng.Next() * 0.009f) * (1f - ring * 0.15f);
                    if (ring == 0 && (k == 5 || k == 13)) continue;
                    Vector3 root = Lip(a, scale, -0.004f - ring * 0.024f), in_ = (Lip(a, scale * 0.7f, -0.008f - ring * 0.024f) - root).normalized;
                    teeth.Tube(new[] { root - in_ * 0.004f, root + in_ * (long_ * 0.55f), root + in_ * long_, root + in_ * (long_ * 1.12f) }, new[] { 0.0036f, 0.0052f, 0.0045f, 0.002f }, 5);
                }
            }
            // The throat behind.
            dark.Surface(14, 8, false, (u, v) => { Vector2 d = Disc(u, v); return InnerMiddle + new Vector3(InnerMouth.x + d.x * 0.055f, InnerMouth.y + d.y * 0.095f, 0.03f - 0.06f * (1f - d.sqrMagnitude)); }, InnerMiddle + Vector3.back * 3f);

            for (int e = 0; e < InnerEyes.Length; e++)
            {
                Vector3 eye = InnerEyes[e], at = InnerMiddle + InnerSkin(eye.x, eye.y) + new Vector3(0f, 0f, -0.001f);
                float r = eye.z;
                // Wide open and all turned to the same place: whoever is in front.
                var look = new Vector3(-eye.x * 0.35f, -0.16f - eye.y * 0.3f, 1f);
                look = look.normalized;
                dark.Blob(at + new Vector3(0f, 0f, -r * 0.35f), new Vector3(r * 1.22f, r * 1.12f, r * 0.7f), 0f, 0, 6, 10);
                ball.Blob(at, Vector3.one * (r * 0.9f), 0f, 0, 9, 12);
                dark.Blob(at + look * (r * 0.86f), new Vector3(r * 0.24f, r * 0.24f, r * 0.1f), 0f, 0, 5, 9);
                var rim = new Vector3[13];
                for (int i = 0; i <= 12; i++) { float a = i % 12 * 0.5236f; rim[i] = InnerMiddle + InnerSkin(eye.x + Mathf.Cos(a) * r * 1.16f, eye.y + Mathf.Sin(a) * r * 1.02f) + new Vector3(0f, 0f, 0.001f); }
                flesh.Tube(rim, Curve.Taper(13, r * 0.1f, r * 0.1f), 4);
                // It has been weeping too.
                dark.Tube(new[] { rim[9], rim[9] + new Vector3(0f, -r * 0.9f, 0.002f), InnerMiddle + InnerSkin(eye.x * 1.08f, eye.y - r * 3.4f) }, new[] { r * 0.16f, r * 0.2f, r * 0.05f }, 4);
            }
            // Veins, where the skin is stretched thinnest.
            for (int k = 0; k < 7; k++)
            {
                float x = (k % 2 == 0 ? 1f : -1f) * (0.05f + k * 0.0035f), y = 0.15f - k * 0.04f;
                var vein = new Vector3[7];
                for (int j = 0; j < 7; j++) vein[j] = InnerMiddle + InnerSkin(x * (1f - j * 0.075f) + rng.Signed() * 0.003f, y - j * 0.009f + rng.Signed() * 0.004f);
                flesh.Tube(vein, Curve.Taper(7, 0.0016f, 0.0005f), 3);
            }

            // Wet skin is gathered round it in creases, like a second veil.
            flesh.Surface(32, 5, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, x = Mathf.Sin(a), y = Mathf.Cos(a), drift = Noise.Value(x * 2f + 5f, y * 2f + 5f, 3f);
                float crease = Mathf.Abs(Mathf.Sin(a * 8.5f + drift * 5f + v * 0.8f)), pull = 1f + (drift - 0.5f) * 0.2f * (1f - v);
                return new Vector3(x * Mathf.Lerp(0.078f, 0.128f, v) * pull, 0.168f + y * Mathf.Lerp(0.172f, 0.215f, v) * pull, Mathf.Lerp(-0.03f, 0.018f, v) + Mathf.Sin(v * Mathf.PI) * 0.02f + crease * 0.022f * (0.35f + v));
            }, new Vector3(0f, 0.18f, -3f));
            // Its fingers, hooked over the edges of the split, and the strings that still hold the two halves. They are set for the open pose.
            for (int i = 0; i < 2; i++)
            {
                float s = Side(i);
                for (int k = 0; k < 5; k++)
                {
                    float y = 0.05f + k * 0.054f + (i == 0 ? 0.017f : 0f), big = 1.1f - Mathf.Abs(k - 2) * 0.08f;
                    Vector3 In(float x, float up, float z) => new Vector3(s * x, y + up, z);
                    inside[Slot.OldBone].Tube(Curve.Through(13, In(0.085f, -0.05f, -0.03f), In(0.11f, -0.015f, 0.055f), In(0.143f, 0.004f, 0.108f), In(0.182f, 0.004f, 0.1f), In(0.211f, -0.006f, 0.058f)),
                        System.Array.ConvertAll(new[] { 0.009f, 0.0075f, 0.007f, 0.0085f, 0.011f, 0.0078f, 0.0062f, 0.0088f, 0.0068f, 0.0055f, 0.0082f, 0.005f, 0.0015f }, r => r * big), 5);
                }
                for (int k = 0; k < 6; k++)
                {
                    float y = 0.03f + k * 0.052f, end = y + rng.Signed() * 0.05f;
                    flesh.Tube(Curve.Through(7, new Vector3(s * 0.1f, y, 0.02f), new Vector3(s * 0.135f, (y + end) * 0.5f - 0.018f, 0.055f), new Vector3(s * 0.172f, end, 0.085f)), new[] { 0.007f, 0.004f, 0.0025f, 0.0018f, 0.0022f, 0.004f, 0.007f }, 5);
                }
            }
            // Someone else is in there, holding on to the lower lip.
            Ornament.Hand(grasp[Slot.OldBone], Frame.Facing(new Vector3(0.002f, -0.028f, -0.03f), new Vector3(0.1f, 0.12f, 1f), new Vector3(0.1f, 1f, 0f)), 0.092f, 0.85f, 12);
        }

        /// <summary>The outer veil. Turn 0 is the face, v runs from the crown to the hem on the shoulders. In head space.</summary>
        static Vector3 Hood(float turn, float v, float cut)
        {
            float x = Mathf.Sin(turn), z = Mathf.Cos(turn), back = Mathf.Max(0f, -z), rx, y, rz;
            if (v < 0.42f)
            {
                float a = v / 0.42f * Mathf.PI * 0.5f;
                rx = 0.158f * Mathf.Pow(Mathf.Sin(a), 0.85f); rz = 0.205f * Mathf.Pow(Mathf.Sin(a), 0.85f); y = 0.17f + 0.255f * Mathf.Cos(a);
            }
            else
            {
                float t = (v - 0.42f) / 0.58f;
                rx = Mathf.Lerp(0.158f, 0.29f, t * t); rz = Mathf.Lerp(0.205f, 0.225f, t * t); y = 0.17f - t * (0.46f - 0.06f * back) + Ragged(turn, 51) * 0.1f * t;
            }
            float fold = cut * Mathf.Lerp(0.05f, 0.27f, Smooth(0.1f, 1f, v));
            return new Vector3(x * rx * (1f - fold), y, z * rz * (1f - fold) + 0.02f - 0.02f * v);
        }

        /// <summary>Half of the face and half of the hood over it. The two halves meet down the middle until something parts them.</summary>
        void BuildHalf(int i)
        {
            float s = Side(i);
            Part half = halves[i];
            Vector3 origin = maskMount.RestPosition + half.RestPosition;
            // The seam wanders like a crack, the same way on both halves.
            float Seam(float y) => (Noise.Value(y * 26f + 3f, 8f) - 0.5f) * 0.012f;
            half[Slot.Bone].Surface(18, 32, false, (u, v) =>
            {
                Vector3 p = v < 0.8f ? VeiledFace(FaceDirection(s * Mathf.Pow(u, 1.25f) * 1.6f, Mathf.Lerp(0.12f, 2.5f, v / 0.8f))) : Veil(s * Mathf.Pow(u, 1.25f), (v - 0.8f) / 0.2f);
                p.x += Seam(p.y) * Mathf.Pow(1f - u, 4f);
                return p - origin;
            }, new Vector3(0f, 0.16f, 0f) - origin, p => s < 0f || !InCheek(p + origin));
            // The lining is not stone.
            half[Slot.Flesh].Surface(8, 15, false, (u, v) => VeiledFace(FaceDirection(s * Mathf.Lerp(0.02f, 1.5f, u), Mathf.Lerp(0.2f, 2.35f, v)), 0.009f) - origin, new Vector3(0f, 0.16f, 0f) - origin);
            // Teeth down the split. They close behind the face.
            for (int k = 0; k < 13; k++)
            {
                float y = Mathf.Lerp(0.018f, 0.205f, k / 12f) + rng.Signed() * 0.002f;
                Vector3 root = OnFace(s * 0.006f, y, 0.021f) - origin, tip = new Vector3(-s * (0.02f + rng.Next() * 0.016f), rng.Signed() * 0.006f, -0.012f);
                half[Slot.OldBone].Tube(new[] { root - tip * 0.4f, root + tip * 0.35f, root + tip * 0.8f, root + tip }, new[] { 0.0062f, 0.0078f, 0.006f, 0.002f }, 5);
            }

            // Black tears, from under the lids to the jaw and into the cloth below.
            for (int k = 0; k < 3; k++)
            {
                float x = Face.EyeSpread - 0.0075f + k * 0.0052f + k * k * 0.0016f, end = k == 1 ? 0.019f : k == 0 ? 0.052f + i * 0.02f : 0.083f - i * 0.03f;
                var track = new Vector3[9];
                for (int j = 0; j < 9; j++) { float t = j / 8f; track[j] = OnFace(s * (x + 0.004f * t * (1f - k) + (Noise.Value(t * 4f, k * 3f + i * 7f) - 0.5f) * 0.004f * t), Mathf.Lerp(0.1072f, end, t), k == 1 ? -0.0002f : 0f) - origin; }
                half[Slot.Pupil].Tube(track, System.Array.ConvertAll(new[] { 0.0026f, 0.0036f, 0.0024f, 0.003f, 0.0019f, 0.0026f, 0.0017f, 0.0032f, 0.0008f }, w => w * (k == 1 ? 1.25f : 0.8f)), 5);
            }
            // One eye is not quite closed.
            if (i == 1) half[Slot.Pupil].Blob(OnFace(-Face.EyeSpread, 0.1068f) - origin + new Vector3(0f, 0f, -0.001f), new Vector3(0.0165f, 0.0042f, 0.0045f), 0f, 0, 6, 12);
            Crack(half[Slot.Rot], (x, y) => OnFace(s * x, y) - origin, i == 0 ? new Vector2(0.03f, 0.2f) : new Vector2(0.002f, 0.178f), i == 0 ? new Vector2(0.052f, 0.122f) : new Vector2(0.056f, 0.142f), 0.16f, 0.0021f, i);

            // The front of the hood: three long folds, a rolled edge and a border of carved lace.
            var pleats = new Pleats(3, 40 + i, 0f, 1f);
            Vector3 Front(float along, float v, float cut, float lift)
            {
                float peak = 0.94f * Smooth(0.12f, 0.43f, v), a = Mathf.Lerp(peak * Mathf.Lerp(1f, 0.82f, v), 1.62f, along);
                Vector3 p = Hood(s * a, v, cut);
                // Pulled forward so that it shades the eyes.
                p.z += (1f - along) * (1f - along) * 0.045f * Smooth(0.15f, 0.4f, v) * (1f - v * 0.6f);
                return p + new Vector3(p.x, 0f, p.z).normalized * lift - origin;
            }
            Part hoodHalf = hoodHalves[i];
            hoodHalf[Slot.Stone].Surface(pleats.Across, 14, false, (u, v) =>
            {
                Vector2 fold = pleats.At(u, v * 2f, 0f);
                Vector3 p = Front(fold.x, v, fold.y * Smooth(0.08f, 0.25f, u), 0f);
                if (u < 0.03f) p += new Vector3(s * 0.006f, 0f, -0.028f);
                return p;
            }, new Vector3(0f, 0.1f, 0f) - origin);
            Lace(hoodHalf[Slot.OldBone], (t, d) => Front(0.045f + d * 3f, Mathf.Lerp(0.16f, 0.985f, t), 0f, 0.0025f), 15, 0.08f, 0.0027f);
            if (i == 0)
            {
                // The cheek has broken out. There are teeth behind it.
                half[Slot.Flesh].Blob(new Vector3(0.05f, 0.055f, 0.075f) - origin, new Vector3(0.043f, 0.062f, 0.07f), 0.2f, 4, 8, 10);
                for (int row = 0; row < 2; row++)
                    for (int k = 0; k < 6; k++)
                        half[Slot.OldBone].Blob(new Vector3(0.091f - k * 0.005f, 0.04f + row * 0.023f + k * 0.001f, 0.048f + k * 0.0145f) - origin, new Vector3(0.0072f, 0.0118f, 0.0072f), 0.1f, k, 5, 6);
            }
        }

        // ---------------------------------------------------------------- arms

        void BuildArm(int i)
        {
            float s = Side(i);
            // Upper arm: a heavy sleeve, open at the elbow.
            var upper = new Pleats(7, 60 + i);
            Vector3 Upper(float u, float v)
            {
                float w = Mathf.Clamp01(v * 9f / 8f), t = Mathf.Lerp(-0.12f, 1.06f, w);
                Vector2 fold = upper.At(u, t * 1.5f);
                float a = fold.x + t * 0.8f * s, hang = Mathf.Max(0f, -Mathf.Cos(a)) * Smooth(0.45f, 1f, w), r = Mathf.Lerp(0.082f, 0.114f, w) + 0.018f * Mathf.Sin(w * 3.1f), scale = 1f - fold.y * 0.36f;
                if (v <= 0f) scale *= 0.2f;
                float y = -t * UpperLength + Ragged(a, 71 + i) * 0.06f * w;
                if (v > 0.96f) { scale *= 0.8f; y += 0.025f; }
                return new Vector3(Mathf.Sin(a) * r * scale, y, Mathf.Cos(a) * (r + hang * 0.08f) * scale);
            }
            Arms[i][Slot.Stone].Surface(upper.Across, 9, true, Upper, new Vector3(0f, -0.35f, 0f));
            foreach (float v in new[] { 7.8f / 9f }) Piping(Arms[i][Slot.Gilt], u => Upper(u % 1f, v), upper.Across, 0.0036f);
            // Fingers feel along the inside of the sleeve.
            PressedHand(Arms[i][Slot.Stone], Frame.Facing(new Vector3(s * 0.03f, -0.3f - i * 0.08f, 0.083f), new Vector3(s * 0.3f, 0f, 1f), new Vector3(s * 0.3f, i == 0 ? 1f : -1f, 0f)), 1.05f, i == 0, 20 + i);

            // Between the elbows: the first bare bones, with the sleeve's long end hanging from them.
            Limb(Middles[i], MiddleLength, 1.1f, 5 + i);
            var lower = new Pleats(7, 80 + i);
            Vector3 Lower(float u, float v)
            {
                float w = Mathf.Clamp01(v * 9f / 8f), t = Mathf.Lerp(-0.06f, 0.74f, w);
                Vector2 fold = lower.At(u, t * 2f);
                float a = fold.x, under = Mathf.Pow(Mathf.Max(0f, -Mathf.Cos(a)), 1.5f), r = Mathf.Lerp(0.082f, 0.094f, w), scale = 1f - fold.y * 0.34f, y = -t * MiddleLength + Ragged(a, 91 + i) * 0.09f * w;
                if (v > 0.96f) { scale *= 0.8f; y += 0.03f; }
                return new Vector3(Mathf.Sin(a) * r * scale * (1f - under * 0.4f * w), y, Mathf.Cos(a) * (r + under * Mathf.Lerp(0.03f, 0.2f, w)) * scale);
            }
            Middles[i][Slot.Stone].Surface(lower.Across, 9, true, Lower, new Vector3(0f, -0.3f, 0f));
            foreach (float v in new[] { 7.8f / 9f }) Piping(Middles[i][Slot.Gilt], u => Lower(u % 1f, v), lower.Across, 0.0036f);

            Limb(Forearms[i], ForearmLength, 1f, 15 + i);
            // The elbow that should not be there: a swollen joint, wired together by someone.
            Forearms[i][Slot.Flesh].Blob(Vector3.zero, new Vector3(0.05f, 0.064f, 0.05f), 0.3f, 3 + i, 9, 12);
            Shape bone = Forearms[i][Slot.OldBone], cord = Forearms[i][Slot.Flesh];
            bone.Blob(new Vector3(0f, 0.014f, -0.034f), new Vector3(0.034f, 0.042f, 0.034f), 0.25f, i, 8, 11);
            for (int k = -1; k <= 1; k += 2)
            {
                bone.Blob(new Vector3(k * 0.041f, -0.004f, 0.002f), new Vector3(0.02f, 0.027f, 0.027f), 0.25f, i + k + 4, 7, 9);
                cord.Tube(Curve.Through(8, new Vector3(k * 0.02f, 0.06f, 0.03f), new Vector3(k * 0.05f, -0.005f, 0.032f), new Vector3(k * 0.03f, -0.15f, 0.018f)), Curve.Taper(8, 0.013f, 0.007f), 6, 0.2f, k + 2);
            }
        }

        /// <summary>Two long bones with swollen ends, the cords that work them, wire bound round them and what is left of the stone skin.</summary>
        static void Limb(Part part, float length, float thick, int seed)
        {
            var rng = new Rng(1900 + seed);
            Shape bone = part[Slot.OldBone], cord = part[Slot.Flesh], wire = part[Slot.DarkMetal];
            for (int k = -1; k <= 1; k += 2)
            {
                float bowed = 0.027f * thick, close = 0.0165f * thick;
                bone.Tube(Curve.Through(8, new Vector3(k * close, -0.02f, 0f), new Vector3(k * bowed, -length * 0.4f, k * 0.008f), new Vector3(k * close * 0.9f, -length * 0.985f, 0f)),
                    System.Array.ConvertAll(new[] { 0.029f, 0.023f, 0.0165f, 0.0148f, 0.0142f, 0.0155f, 0.022f, 0.021f }, r => r * thick * (k > 0 ? 1f : 0.86f)), 7, 0.22f, seed * 3 + k, true);
            }
            for (int k = 0; k < 5; k++)
            {
                float a = k * 1.2566f + seed, b = a + 0.9f + rng.Signed() * 0.5f, r = 0.03f * thick;
                Vector3 Ring(float turn, float y, float far) => new Vector3(Mathf.Sin(turn) * far, -y * length, Mathf.Cos(turn) * far * 0.8f);
                cord.Tube(Curve.Through(7, Ring(a, 0.02f, r * 1.25f), Ring(a + 0.25f, 0.26f, r * 1.12f), Ring(b - 0.2f, 0.66f, r * 0.72f), Ring(b, 0.99f, r * 0.8f)),
                    System.Array.ConvertAll(new[] { 0.008f, 0.013f, 0.011f, 0.007f, 0.0046f, 0.0044f, 0.006f }, x => x * thick * rng.Range(0.85f, 1.1f)), 4);
            }
            // Bound with wire, and the ends left sticking out.
            foreach (float at in length == ForearmLength ? new[] { 0.3f, 0.79f } : new[] { 0.79f })
            {
                float wide = Mathf.Lerp(0.05f, 0.037f, at) * thick;
                var coil = new Vector3[21];
                for (int j = 0; j < 21; j++) { float a = j * 1.24f, out_ = j == 20 ? 1.9f : 1f; coil[j] = new Vector3(Mathf.Sin(a) * wide * 1.02f * out_, -at * length - (j * 0.0026f + Mathf.Sin(j * 1.9f) * 0.003f), Mathf.Cos(a) * wide * 0.8f * out_); }
                wire.Tube(coil, Curve.Taper(21, 0.0022f, 0.0022f), 3);
            }
            // Flakes of the carved arm still cling to the outside.
            part[Slot.Bone].Surface(12, 14, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, r = Mathf.Lerp(0.052f, 0.036f, v) * thick * (1f + 0.17f * Mathf.Exp(-Mathf.Pow((v - 0.24f) / 0.18f, 2f)) + 0.12f * Mathf.Exp(-Mathf.Pow((v - 1f) / 0.07f, 2f)));
                float y = -Mathf.Lerp(0.05f, 1f, v) * length;
                // Where it has flaked off, the sheet dives under the bones.
                r *= Mathf.Lerp(0.42f, 1f, Smooth(0.46f, 0.52f, Noise.Fbm(Mathf.Sin(a) * 0.8f + 9f, y * 7f + 30f, Mathf.Cos(a) * 0.8f + seed * 2.3f, 3)));
                return new Vector3(Mathf.Sin(a) * r * 1.06f, y, Mathf.Cos(a) * r * 0.86f);
            }, new Vector3(0f, -length * 0.5f, 0f));
        }

        /// <summary>The palm faces +Z and the fingers run down -Y.</summary>
        void BuildHand(int i)
        {
            float s = Side(i);
            Part hand = Hands[i];
            Shape bone = hand[Slot.OldBone];
            // The hands were carved as finely as the face.
            hand[Slot.Bone].Sweep(Curve.Through(9, new Vector3(0f, 0.02f, 0f), new Vector3(0f, -0.05f, 0f), new Vector3(0f, -0.12f, 0.002f), new Vector3(s * 0.004f, -0.165f, 0.004f), new Vector3(s * 0.004f, -0.183f, 0.006f)),
                Curve.Radii(9, V(0.034f, 0.03f), V(0.036f, 0.024f), V(0.056f, 0.021f), V(0.055f, 0.016f), V(0.03f, 0.005f)), Vector3.right, 14);
            // A lumpy wrist, and a cord to every finger over the back of the hand.
            for (int k = 0; k < 5; k++) bone.Blob(new Vector3((k - 2) * 0.0165f, -0.006f - k % 2 * 0.018f, k % 2 == 0 ? -0.014f : -0.02f), new Vector3(0.015f, 0.015f, 0.014f), 0.3f, k + i, 6, 8);
            bone.Blob(new Vector3(s * 0.034f, 0.006f, -0.006f), new Vector3(0.016f, 0.022f, 0.019f), 0.2f, 2, 6, 8);
            for (int k = 0; k < 4; k++)
            {
                float x = -s * (0.036f - k * 0.025f);
                hand[Slot.Bone].Tube(Curve.Through(7, new Vector3(x * 0.4f, -0.015f, -0.018f), new Vector3(x * 0.75f, -0.08f, -0.0215f), new Vector3(x, -0.165f, -0.0125f)), new[] { 0.001f, 0.004f, 0.005f, 0.005f, 0.0055f, 0.0075f, 0.005f }, 6);
            }
            // The palm is split, and sewn.
            hand[Slot.Flesh].Blob(new Vector3(0f, -0.1f, 0.0205f), new Vector3(0.009f, 0.045f, 0.006f), 0.4f, 3, 7, 8);
            for (int k = 0; k < 4; k++) hand[Slot.DarkMetal].Tube(new[] { new Vector3(-0.017f, -0.07f - k * 0.02f, 0.019f), new Vector3(0f, -0.073f - k * 0.02f, 0.0285f), new Vector3(0.017f, -0.068f - k * 0.02f, 0.019f) }, new[] { 0.0015f, 0.0015f, 0.0015f }, 4);
            for (int f = 0; f < 3; f++)
                for (int k = 0; k < (f == 2 ? 2 : 1); k++)
                {
                    float baseX = -s * (0.036f - f * 0.034f), baseY = -0.002f + f * f * 0.006f;
                    float x = baseX + k * s * 0.026f, less = 1f - k * 0.16f, long_ = FingerLength(f) * less, r = 0.0158f * less;
                    float fan = -s * (1f - f - k * 0.5f) * 0.012f;
                    Finger(fingers[i], new Vector3(x, baseY + 0.018f + k * 0.012f, 0f), new Vector3(x + fan, baseY - long_, 0f), r);
                    bool bare = f == (i == 0 ? 1 : 2) && k == 0;
                    Vector3 knuckle = new Vector3(x + fan, baseY - long_ + 0.140f, 0f), next = knuckle + new Vector3(fan * 0.6f, -long_ * 0.62f, long_ * 0.13f), end = next + new Vector3(fan * 0.4f, -long_ * 0.62f, long_ * 0.26f);
                    if (bare)
                    {
                        // One fingertip is worn down to the bone.
                        tips[i][Slot.OldBone].Tube(new[] { knuckle, Vector3.Lerp(knuckle, next, 0.25f), Vector3.Lerp(knuckle, next, 0.8f), next, Vector3.Lerp(next, end, 0.25f), Vector3.Lerp(next, end, 0.75f), end }, new[] { 0.0125f, 0.0065f, 0.0065f, 0.0105f, 0.0055f, 0.0045f, 0.0015f }, 6, 0f, 0, true);
                        tips[i][Slot.Flesh].Blob(knuckle, Vector3.one * 0.0145f, 0.25f, 2, 5, 7);
                    }
                    else { Finger(tips[i], knuckle, next, r * 0.92f); Finger(tips[i], next, end, r * 0.84f, true); }
                }
            Vector3 thumbRoot = new Vector3(-s * 0.04f, -0.05f, 0.012f), joint = thumbRoot + new Vector3(-s * 0.045f, -0.075f, 0.03f);
            Finger(hand, thumbRoot, joint, 0.02f);
            Finger(hand, joint, joint + new Vector3(-s * 0.018f, -0.085f, 0.022f), 0.0162f, true);
        }

        /// <summary>One length of a finger: a swollen joint at each end, wasted between them, and a long split nail on the last.</summary>
        static void Finger(Part part, Vector3 from, Vector3 to, float r, bool nail = false)
        {
            Vector3 past = (to - from).normalized * r * 0.45f;
            part[Slot.Bone].Tube(new[] { from - past, from, Vector3.Lerp(from, to, 0.16f), Vector3.Lerp(from, to, 0.34f), Vector3.Lerp(from, to, 0.66f), Vector3.Lerp(from, to, 0.86f), to, to + past }, nail
                ? new[] { r * 0.75f, r * 1.12f, r * 0.92f, r * 0.66f, r * 0.62f, r * 0.5f, r * 0.26f, r * 0.06f } : new[] { r * 0.75f, r * 1.12f, r * 0.92f, r * 0.66f, r * 0.62f, r * 0.84f, r * 1.08f, r * 0.7f }, 6, 0f, 0, true);
        }

        // ---------------------------------------------------------------- poses

        /// <summary>One composition. Arms are given for the +x side in body space and mirrored; Skew moves the other arm.</summary>
        struct Stage
        {
            public float At;
            public Vector3 Waist, Body, Neck, Head, Elbow, Wrist, Bend, Reach, Palm, Skew;
            /// <summary>Finger curl at the knuckle and beyond, and how far they fan out, in degrees.</summary>
            public Vector3 Fingers;

            public static Stage Blend(in Stage a, in Stage b, float t) => new Stage
            {
                Waist = Vector3.Lerp(a.Waist, b.Waist, t), Body = Vector3.Lerp(a.Body, b.Body, t), Neck = Vector3.Lerp(a.Neck, b.Neck, t),
                Head = Vector3.Lerp(a.Head, b.Head, t), Elbow = Vector3.Lerp(a.Elbow, b.Elbow, t), Wrist = Vector3.Lerp(a.Wrist, b.Wrist, t), Bend = Vector3.Lerp(a.Bend, b.Bend, t),
                Reach = Vector3.Lerp(a.Reach, b.Reach, t), Palm = Vector3.Lerp(a.Palm, b.Palm, t), Skew = Vector3.Lerp(a.Skew, b.Skew, t), Fingers = Vector3.Lerp(a.Fingers, b.Fingers, t)
            };
        }

        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);

        static readonly Stage[] Stages =
        {
            // Weeping. The wrists are set from the head, so that the hands stay on the face.
            new Stage { At = 0f, Waist = P(5f, 0f, 0f), Body = P(13f, 0f, 2f), Neck = P(22f, 0f, 0f), Head = P(20f, 0f, -4f), Elbow = P(0.12f, -1f, 0.22f), Bend = P(-0.9f, -0.35f, 0.75f),
                Reach = P(-0.12f, 1f, 0.25f), Palm = P(-0.1f, 0.25f, -1f), Fingers = P(12f, 10f, 3f) },
            // The hands have come away, and it looks into them.
            new Stage { At = 0.3f, Waist = P(4f, 0f, 0f), Body = P(11f, 0f, -2f), Neck = P(20f, 0f, 0f), Head = P(18f, 0f, 7f), Elbow = P(0.22f, -1f, 0.1f), Wrist = P(0.2f, 0.62f, 0.56f), Bend = P(0.6f, -1f, 0.2f),
                Reach = P(-0.12f, 0.75f, 0.5f), Palm = P(-0.35f, 0.5f, -0.75f), Skew = P(0f, 0.08f, -0.04f), Fingers = P(20f, 26f, 9f) },
            // Upright, the head laid over, the arms let down to their full length.
            new Stage { At = 0.6f, Waist = P(-2f, 0f, 2f), Body = P(1f, 0f, -5f), Neck = P(4f, 0f, 17f), Head = P(9f, 5f, 25f), Elbow = P(0.2f, -1f, 0f), Wrist = P(0.5f, -1.04f, 0.14f), Bend = P(0.4f, 0f, -1f),
                Reach = P(0.02f, -1f, 0.1f), Palm = P(-0.6f, 0.1f, 0.6f), Skew = P(0.02f, 0.02f, 0.1f), Fingers = P(8f, 12f, 6f) },
            // Leaning over the viewer with both arms open.
            new Stage { At = 1f, Waist = P(13f, 0f, 0f), Body = P(17f, 0f, 3f), Neck = P(6f, 0f, -3f), Head = P(4f, 0f, -8f), Elbow = P(0.8f, 0.5f, 0.2f), Wrist = P(0.8f, 1.02f, 1.02f), Bend = P(0.8f, 1f, -0.1f),
                Reach = P(-0.2f, -0.1f, 1f), Palm = P(-0.45f, -0.9f, -0.1f), Skew = P(0.08f, 0.24f, -0.1f), Fingers = P(6f, 24f, 15f) }
        };

        static Stage At(float reach)
        {
            int k = reach < 0.3f ? 0 : reach < 0.6f ? 1 : 2;
            return Stage.Blend(Stages[k], Stages[k + 1], Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((reach - Stages[k].At) / (Stages[k + 1].At - Stages[k].At))));
        }

        /// <summary>Points a limb's -Y along a direction with its +Z as near as it can to another, and returns its frame in body space.</summary>
        static Frame Aim(Part part, Frame parent, Vector3 along, Vector3 face)
        {
            Frame made = Frame.Matching(parent.Point(part.RestPosition), Vector3.down, Vector3.forward, along, face);
            part.Euler = parent.Local(made).Euler;
            return made;
        }

        /// <summary>Turns steadily from one frame to another about a single axis, so that nothing flips on the way.</summary>
        static Frame Swing(Frame from, Frame to, float t)
        {
            if (t <= 0f) return from;
            if (t >= 1f) return to;
            Vector3 twice = Vector3.Cross(from.X, to.X) + Vector3.Cross(from.Y, to.Y) + Vector3.Cross(from.Z, to.Z);
            float turn = Mathf.Atan2(twice.magnitude, Vector3.Dot(from.X, to.X) + Vector3.Dot(from.Y, to.Y) + Vector3.Dot(from.Z, to.Z) - 1f) * t;
            Vector3 axis = twice.normalized;
            Vector3 Turned(Vector3 v) => v * Mathf.Cos(turn) + Vector3.Cross(axis, v) * Mathf.Sin(turn) + axis * (Vector3.Dot(axis, v) * (1f - Mathf.Cos(turn)));
            return new Frame(Turned(from.X), Turned(from.Y), Turned(from.Z), from.Origin);
        }

        public void Apply(in Pose pose)
        {
            Sprite.Root.Hidden = pose.Empty;
            Sprite.Apply(new SpriteBody.Pose { Time = pose.SpriteTime, Fury = pose.Reach });
            // The arch is narrow, so it paces less than it does in the big cages.
            Sprite.Root.Position.x *= 0.5f;

            float lunge = Mathf.SmoothStep(0f, 1f, pose.Lunge), reach = Mathf.Lerp(Mathf.Clamp01(pose.Reach), 1f, lunge), t = pose.Time;
            float drop = Smooth(0.12f, 0.75f, pose.Broken), fold = Smooth(0.3f, 1f, pose.Broken), crack = Smooth(0f, 0.3f, pose.Broken), slack = Smooth(0.2f, 0.9f, pose.Broken);
            float rev = Smooth(0f, 1f, pose.Reverence) * (1f - fold) * (1f - lunge);
            Stage now = At(reach);
            // However far it leant, it falls the same way.
            Stage upright = Stages[2];
            now.Waist = Vector3.Lerp(now.Waist, upright.Waist, fold);
            now.Body = Vector3.Lerp(now.Body, upright.Body, fold);
            now.Neck = Vector3.Lerp(now.Neck, upright.Neck, fold);
            now.Head = Vector3.Lerp(now.Head, upright.Head, fold);
            // Small changes between one look and the next. Slow waves out of step.
            float a = Mathf.Sin(t * 0.61f), b = Mathf.Sin(t * 0.37f + 1.3f), c = Mathf.Sin(t * 0.83f + 2.1f), loose = Smooth(0f, 0.5f, reach);

            Skirt.Position = new Vector3(0f, -0.92f * drop, -0.1f * drop);
            Skirt.Euler = new Vector3(crack * 3f - 9f * drop, 0f, crack * 4f - drop * 2f);
            Waist.Euler = now.Waist + new Vector3(lunge * 12f + fold * 41f, 0f, 0f);
            Body.Euler = now.Body + new Vector3(lunge * 8f + fold * 44f, b * 4f * loose, a * 1.5f * loose + crack * 5f);
            neck.Euler = now.Neck + new Vector3(fold * 24f - lunge * 12f + rev * 8f, 0f, a * 5f * loose * (1f - rev));
            baseHeadEuler = Head.Euler = now.Head + new Vector3(b * 3f * loose + fold * 18f - lunge * 8f + rev * 14f, c * 7f * loose * (1f - rev), (b * 5f * loose - fold * 14f) * (1f - rev));
            Head.Position = Head.RestPosition + new Vector3(0f, 0.05f * Smooth(0.35f, 0.6f, reach), 0f);

            float open = Mathf.Max(Smooth(0.7f, 0.86f, reach) * (0.78f + 0.22f * lunge), fold * 0.4f) * (1f - rev);
            inside.Position = inside.RestPosition + new Vector3(0f, 0f, 0.035f * open);
            inside.Euler = new Vector3(0f, 0f, c * 6f);
            inside.Hidden = open < 0.3f;
            // The hand in its mouth holds the lip, and comes out when it lunges.
            grasp.Position = grasp.RestPosition + new Vector3(0f, 0.01f * lunge, 0.12f * lunge);
            grasp.Euler = new Vector3(-14f * lunge, a * 4f, 0f);
            for (int i = 0; i < 3; i++)
            {
                Vector3 out_ = Quarter(ShardTurn(i));
                shards[i].Position = shards[i].RestPosition + out_ * (0.34f * crack) + Vector3.up * (Mathf.Sin(crack * Mathf.PI) * 0.12f);
                shards[i].Euler = new Vector3(out_.z, 0f, -out_.x) * (34f * crack);
            }

            Frame body = Frame.Identity, neckAt = Frame.At(neck.Position, neck.Euler), head = neckAt.Then(Frame.At(Head.Position, Head.Euler));
            float onFace = 1f - Smooth(0f, 0.3f, reach);
            for (int i = 0; i < 2; i++)
            {
                float s = Side(i);
                Vector3 M(Vector3 v) => new Vector3(v.x * s, v.y, v.z);
                hoodHalves[i].Position = hoodHalves[i].RestPosition + new Vector3(s * 0.055f * open, 0f, 0f);
                hoodHalves[i].Euler = new Vector3(-open * 4f, s * 33f * open, -s * 10f * open);
                halves[i].Position = halves[i].RestPosition + new Vector3(s * 0.055f * open, 0f, 0f);
                halves[i].Euler = new Vector3(-open * 4f, s * 33f * open, -s * 10f * open);

                Vector3 wristAt = M(now.Wrist) + (i == 1 ? M(now.Skew) : Vector3.zero) + new Vector3(a * 0.02f, c * 0.03f, b * 0.03f) * loose;
                if (onFace > 0f) wristAt = Vector3.Lerp(M(Stages[1].Wrist) + (i == 1 ? M(Stages[1].Skew) : Vector3.zero), head.Point(new Vector3(s * 0.085f, -0.1f, 0.24f)), onFace);
                wristAt = Vector3.Lerp(wristAt, new Vector3(s * 0.2f, 0.5f + s * 0.06f, 1.3f), lunge * 0.9f);
                wristAt = Vector3.Lerp(wristAt, new Vector3(s * 0.42f, 0.72f + s * 0.1f, 0.88f), slack);
                if (rev > 0f) wristAt = Vector3.Lerp(wristAt, new Vector3(s * 0.36f, -0.05f, 0.24f), rev);
                Vector3 elbow = Vector3.Lerp(M(now.Elbow), new Vector3(s * 0.5f, -0.1f, 0.9f), slack).normalized, bend = M(now.Bend) + (i == 0 ? new Vector3(0f, 0f, 0.22f * onFace) : Vector3.zero);
                bend = Vector3.Lerp(bend, new Vector3(s, 0.2f, -0.2f), slack);
                if (rev > 0f)
                {
                    elbow = Vector3.Lerp(elbow, new Vector3(s * 0.34f, -0.82f, 0.22f), rev).normalized;
                    bend = Vector3.Lerp(bend, new Vector3(s * 0.6f, -0.2f, -0.6f), rev);
                }
                Vector3 hang = Vector3.Lerp(Vector3.up, Vector3.forward, Smooth(0.35f, 0.6f, reach) * (1f - Smooth(0.6f, 0.9f, reach)));

                Frame arm = Aim(Arms[i], body, elbow, hang + new Vector3(0f, 0f, 0.3f));
                Vector3 e1 = arm.Point(Middles[i].RestPosition), gap = wristAt - e1;
                float far = Mathf.Clamp(gap.magnitude, 0.12f, (MiddleLength + ForearmLength) * 0.997f);
                Vector3 to = gap.normalized, side = (bend - to * Vector3.Dot(bend, to)).normalized;
                float along = (far * far + MiddleLength * MiddleLength - ForearmLength * ForearmLength) / (2f * far);
                Vector3 e2 = e1 + to * along + side * Mathf.Sqrt(Mathf.Max(0f, MiddleLength * MiddleLength - along * along));
                Frame middle = Aim(Middles[i], arm, e2 - e1, hang);
                Frame forearm = Aim(Forearms[i], middle, e1 + to * far - e2, -side);
                Vector3 fingersTo = Vector3.Lerp(M(now.Reach), new Vector3(-s * 0.5f, 0.1f, 1f), lunge), palm = Vector3.Lerp(M(now.Palm), new Vector3(-s, -0.1f, -0.2f), lunge);
                if (onFace > 0f) { fingersTo = Vector3.Lerp(fingersTo, head.Direction(new Vector3(-s * 0.16f, 1f, -0.12f)), onFace); palm = Vector3.Lerp(palm, head.Direction(new Vector3(-s * 0.35f, 0f, -1f)), onFace); }
                if (rev > 0f) { fingersTo = Vector3.Lerp(fingersTo, new Vector3(s * 0.14f, -0.96f, 0.20f), rev); palm = Vector3.Lerp(palm, new Vector3(-s * 0.65f, 0f, 0.75f), rev); }
                Vector3 wrist = forearm.Point(Hands[i].RestPosition);
                Frame held = Frame.Matching(wrist, Vector3.down, Vector3.forward, fingersTo, palm), limp = Frame.Matching(wrist, Vector3.down, Vector3.forward, new Vector3(-s * 0.15f, 1f, 0.12f), new Vector3(0f, -0.1f, 1f));
                Hands[i].Euler = forearm.Local(Swing(held, limp, slack)).Euler;

                float stir = Mathf.Sin(t * 1.13f + i * 2.4f) * 8f * loose * (1f - rev);
                fingers[i].Euler = new Vector3(-((now.Fingers.x * (1f - rev)) + stir + lunge * 34f + slack * 20f + 4f * loose * (1f - rev)), 0f, 0f);
                tips[i].Euler = new Vector3(-((now.Fingers.y * (1f - rev)) + stir * 0.7f + lunge * 30f + slack * 24f), 0f, 0f);
            }
            ReapplyTells();
            ApplyCageOpen(EffectiveCageOpen(pose.Broken));
        }

        protected override void ApplyMaskTilt(float tiltDegrees, float clock)
        {
            bool crooked = Mathf.Abs(tiltDegrees) > 1f;
            bool rising = !crooked && currentTells.Flicker > 0.1f;
            float sway = crooked ? Mathf.Sin(clock * 3.2f) * 3.5f + Mathf.Sin(clock * 7.5f) * 1.6f : 0f;
            float tilt = crooked ? tiltDegrees * 2.55f + sway : 0f;
            float rad = tilt * Mathf.Deg2Rad;
            float skyLift = rising ? -16f : 0f;
            maskMount.Euler = new Vector3(skyLift + Mathf.Abs(tilt) * 0.26f, tilt * 0.36f, tilt);
            maskMount.Position = maskMount.RestPosition + new Vector3(Mathf.Sin(rad) * 0.068f, -Mathf.Abs(Mathf.Sin(rad)) * 0.052f, crooked ? 0.024f : 0f);
            Head.Euler = new Vector3(baseHeadEuler.x + (rising ? -18f : crooked ? 10f : 0f), baseHeadEuler.y, crooked ? tilt * 0.45f : 0f);
        }

        protected override void ApplySpriteTell(SoulTells tells, float clock)
        {
            if (Sprite.Root.Hidden) return;
            Sprite.Show(tells, clock, 0.55f);
        }

        protected override void ApplyCageOpen(float open)
        {
            if (barsLeft == null || barsRight == null) return;
            barsLeft.Euler = new Vector3(open * 12f, -open * 66f, open * 10f);
            barsRight.Euler = new Vector3(open * 12f, open * 66f, -open * 10f);
            barsLeft.Position = barsLeft.RestPosition + new Vector3(-open * 0.02f, 0f, open * 0.04f);
            barsRight.Position = barsRight.RestPosition + new Vector3(open * 0.02f, 0f, open * 0.04f);
        }
    }
}
