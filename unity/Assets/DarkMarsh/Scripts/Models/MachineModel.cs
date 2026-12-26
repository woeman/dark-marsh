using System;
using UnityEngine;

namespace DarkMarsh
{
    /// <summary>
    /// The largest of the [MACHINE-GIANTS]: a cathedral that something has learned to wear. Nine metres to the hunched
    /// shoulders and nearly eleven to the organ pipes, on legs like bundled piers, with a bare spine for a waist, arms that
    /// reach the ground and a neck with too many bones. Its face is a small weeping mask far back in a stone cowl.
    /// A fire sprite burns behind the pointed arch in its chest. Built at 1 : <see cref="Size"/>.
    /// </summary>
    public sealed class MachineModel : MachineRig
    {
        public const float BuriedDepth = 10.5f, Size = 1.28f;
        const float LegLength = 1.8f, AnkleHeight = 0.40f, HipHeight = 3.95f, UpperArm = 2.2f, Forearm = 2.15f, BellLength = 1.92f;
        /// <summary>How far the giant walks in one full turn of Stride, in model units, so that a planted foot does not slide.</summary>
        const float StepCycle = 2f * Mathf.PI / 0.9f / Size;

        public readonly Part Root, Hips, Waist, Chest, Head, Jaw;
        public readonly Part[] Neck = new Part[4];
        public readonly Part[] Thighs = new Part[2], Shins = new Part[2], Feet = new Part[2];
        public readonly Part HammerArm, HammerFore, HammerHead, ClawArm, ClawFore, Palm;
        /// <summary>The sprite's furnace heat coming up the throat. Goes dark when the throat is broken.</summary>
        public readonly Part Throat;
        public readonly Part[] Talons = new Part[5];
        public readonly SpriteBody Sprite;

        readonly Part[] fingertips = new Part[4];
        readonly Part maskMount, maskLeft, maskRight, cageBars, censer, coals, shroud, mantle;
        Part barsLeft, barsRight;
        Vector3 baseHeadEuler;
        /// <summary>The people inside: hands between the ribs on either side of the cage, a body behind the breach, and the one hung in the bell.</summary>
        readonly Part reachRight, reachLeft, lodger, clapper;

        /// <summary>The middle of the pointed-arch chest cage, in chest space.</summary>
        public static readonly Vector3 CageMiddle = new Vector3(0f, 0.94f, -0.10f);
        public const float CageRadius = 0.74f, SpriteSize = 1.34f;
        const float ArchHalfW = 0.62f, ArchBot = -0.74f, ArchSpring = 0.20f, ArchApex = 0.98f;

        /// <summary>Steam vents in chest space: the broken mouths of the organ pipes on its back.</summary>
        public static readonly Vector3[] Vents =
        {
            new Vector3(-0.62f, 3.02f, -1.62f),
            new Vector3(0.50f, 2.86f, -1.60f),
            new Vector3(-0.30f, 3.52f, -1.70f),
            new Vector3(0.14f, 3.34f, -1.72f),
            new Vector3(-0.02f, 2.62f, -2.02f)
        };

        /// <summary>Torso outline by height: (height, half width, half depth), and how far each level sits forward.</summary>
        static readonly Vector3[] Nave =
        {
            new Vector3(-0.10f, 0.40f, 0.36f),
            new Vector3(0.16f, 0.88f, 0.78f),
            new Vector3(0.90f, 1.10f, 0.96f),
            new Vector3(1.50f, 1.28f, 1.02f),
            new Vector3(1.98f, 1.16f, 0.98f),
            new Vector3(2.34f, 0.74f, 0.72f),
            new Vector3(2.52f, 0.12f, 0.14f)
        };
        static readonly float[] NaveLean = { 0f, 0.02f, 0f, -0.12f, -0.34f, -0.56f, -0.62f };

        static readonly Vector3 NeckBase = new Vector3(-0.04f, 1.92f, 0.34f), NeckJoint = new Vector3(0f, 1.02f, -0.50f);

        static Vector3 Shell(float angleDeg, float y, float lift = 0f)
        {
            int i = 0;
            while (i < Nave.Length - 2 && y > Nave[i + 1].x) i++;
            float t = Mathf.Clamp01((y - Nave[i].x) / (Nave[i + 1].x - Nave[i].x)), a = angleDeg * Mathf.Deg2Rad;
            float bend = Mathf.SmoothStep(0f, 1f, t);
            return new Vector3(Mathf.Sin(a) * (Mathf.Lerp(Nave[i].y, Nave[i + 1].y, bend) + lift), y,
                Mathf.Cos(a) * (Mathf.Lerp(Nave[i].z, Nave[i + 1].z, bend) + lift) + Mathf.Lerp(NaveLean[i], NaveLean[i + 1], bend));
        }

        /// <summary>Forward depth of the torso at (x, y) from <see cref="CageMiddle"/>.</summary>
        static float ShellFace(float x, float y)
        {
            float level = Mathf.Clamp(y + CageMiddle.y, 0.16f, 1.98f);
            Vector3 side = Shell(90f, level), front = Shell(0f, level);
            float across = Mathf.Clamp(x / side.x, -0.96f, 0.96f);
            return side.z + (front.z - side.z) * Mathf.Sqrt(1f - across * across) - CageMiddle.z;
        }

        public MachineModel() : base(77)
        {
            Root = Add("Machine giant", null, Vector3.zero);
            Hips = Add("Hips", Root, new Vector3(0f, HipHeight, -0.22f));
            shroud = Add("Hanging shroud", Hips, new Vector3(0f, 0.05f, 0f));
            BuildHips();
            Waist = Add("Bare spine", Hips, new Vector3(0f, 0.16f, -0.08f));
            BuildWaist();
            Chest = Add("Cathedral nave", Waist, new Vector3(0f, 0.68f, 0f));
            cageBars = Add("Cage bars", Chest, Vector3.zero);
            coals = Add("Furnace coals", Chest, Vector3.zero);
            mantle = Add("Mantle", Chest, new Vector3(0f, 2.05f, -0.30f));
            reachRight = Add("Hands right of the cage", Chest, CageMiddle + new Vector3(0.90f, 0f, ShellFace(0.90f, 0f)));
            reachLeft = Add("Hands left of the cage", Chest, CageMiddle + new Vector3(-0.90f, 0f, ShellFace(-0.90f, 0f)));
            lodger = Add("Lodger behind the breach", Chest, Shell(-104f, 1.40f, -0.20f));
            BuildNave();
            BuildCage();
            BuildCarvedWalls();
            BuildPrisoners();
            Sprite = new SpriteBody(this, Chest, CageMiddle + new Vector3(0f, -0.06f, 0.56f), SpriteSize);
            BuildBelfryAndOrgan();

            for (int i = 0; i < Neck.Length; i++) BuildNeck(i);
            Head = Add("Cowl", Chest, new Vector3(0f, 1.2f, 2.4f));
            maskMount = Add("Mask mount", Head, FaceAt + new Vector3(0f, 0.72f, 0.08f));
            maskLeft = Add("Mask left", maskMount, FaceAt + new Vector3(-0.31f, 0.62f, 0.10f) - maskMount.RestPosition);
            maskRight = Add("Mask right", maskMount, FaceAt + new Vector3(0.31f, 0.62f, 0.10f) - maskMount.RestPosition);
            Jaw = Add("Jaw", maskMount, FaceAt + new Vector3(0f, 0.36f, 0.02f) - maskMount.RestPosition);
            Throat = Add("Throat fire", Head, Vector3.zero);
            BuildCowl();
            BuildInside();
            BuildMask();

            for (int i = 0; i < 2; i++) BuildLeg(i);

            HammerArm = Add("Bell arm", Chest, new Vector3(1.36f, 1.76f, -0.14f));
            HammerFore = Add("Bell forearm", HammerArm, new Vector3(0f, -UpperArm, 0f));
            BuildArm(HammerArm, HammerFore, 1f);
            HammerHead = Add("Siege bell", HammerFore, new Vector3(0f, -Forearm, 0f));
            clapper = Add("Clapper", HammerHead, new Vector3(0f, -0.44f, 0f));
            BuildSiegeBell();
            BuildClapper();

            ClawArm = Add("Claw arm", Chest, new Vector3(-1.30f, 1.62f, -0.10f));
            ClawFore = Add("Claw forearm", ClawArm, new Vector3(0f, -UpperArm, 0f));
            BuildArm(ClawArm, ClawFore, -1f);
            censer = Add("Chained censer", ClawFore, new Vector3(-0.10f, -1.30f, 0.16f));
            BuildCenser();
            Palm = Add("Hand", ClawFore, new Vector3(0f, -Forearm, 0f));
            BuildHand();

            foreach (Part part in Parts)
                GothicCraft.ProjectPart(part, part == Head ? 0.90f : part == maskLeft || part == maskRight || part == Jaw ? 1.3f : 0.65f);
            Apply(new Pose { Rise = 1f });
        }

        // Shared pieces

        /// <summary>A bundled gothic pier: round shafts gathered about a core with deep hollows between them, and worn joints between the drums.</summary>
        static void Pier(Shape shape, Vector3 from, Vector3 to, float thick, float thin, int shafts, int seed, int down = 10)
        {
            Vector3 along = (to - from).normalized, east = Vector3.Cross(along, Mathf.Abs(along.z) > 0.9f ? Vector3.up : Vector3.forward).normalized, north = Vector3.Cross(east, along);
            shape.Surface(shafts * 4, Mathf.Max(5, (down * 3 + 2) / 4), true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, lobe = Mathf.Sqrt(Mathf.Abs(Mathf.Cos(a * shafts * 0.5f)));
                float worn = Noise.Fbm(Mathf.Cos(a) * 1.7f + seed, v * 6f, Mathf.Sin(a) * 1.7f + seed, 3) - 0.5f;
                float r = Mathf.Lerp(thick, thin, v) * (0.60f + 0.44f * lobe + worn * 0.20f);
                return Vector3.Lerp(from, to, v) + (east * Mathf.Cos(a) + north * Mathf.Sin(a)) * r;
            }, (from + to) * 0.5f, null, 3f, 2f);
        }

        /// <summary>A turned moulding between two lengths of a limb: a hollow with a roll on each side of it.</summary>
        static void Moulding(Shape shape, Vector3 at, Vector3 along, float radius, float height)
        {
            along = along.normalized * height * 0.5f;
            shape.Sweep(new[] { at - along, at - along * 0.65f, at, at + along * 0.65f, at + along },
                new[] { V(radius, radius) * 0.86f, V(radius, radius) * 1.12f, V(radius, radius) * 0.92f, V(radius, radius) * 1.12f, V(radius, radius) * 0.86f }, Vector3.right, 12, 0.6f, false, false);
        }

        /// <summary>
        /// A stretch of limb that is hollow: a ring of open arches with the dark behind them, and people looking out.
        /// Faces is how many bays are lived in, starting from the first; the first bay is at turn, in degrees.
        /// </summary>
        static void Gallery(Part part, Vector3 from, Vector3 to, float thick, float thin, int bays, int faces, float turn, int seed)
        {
            Vector3[] path = Curve.Through(5, from, to);
            Vector2[] radii = Curve.Radii(5, V(thick, thick), V(thin, thin));
            Ornament.Skin limb = Ornament.Limb(path, radii, Vector3.forward), skin = (u, v, lift) => limb(u + turn / 360f - 0.5f / bays, v, lift);
            part[Slot.Shroud].Tube(path, Curve.Taper(5, thick * 0.84f, thin * 0.84f), 10);
            // The path runs down the limb, so the feet of the arches are at the far end of it.
            Tracery(part[Slot.Stone], skin, bays, 0.96f, 0.06f, thick * 0.085f);
            for (int b = 0; b < bays; b++)
            {
                float u = (b + 0.5f) / bays;
                Vector3 pier = skin(b / (float)bays, 0.5f, 0f), outward = (skin(u, 0.5f, 1f) - skin(u, 0.5f, 0f)).normalized;
                part[Slot.Stone].Tube(new[] { skin(b / (float)bays, 0f, 0f), pier, skin(b / (float)bays, 1f, 0f) }, new[] { thick * 0.15f, thick * 0.12f, thick * 0.15f }, 6);
                if (b >= faces) continue;
                float wide = 2f * Mathf.PI * Mathf.Lerp(thick, thin, 0.5f) / bays * 0.36f / 0.0735f, tall = Mathf.Min((to - from).magnitude * 0.62f / 0.236f, wide * 1.6f);
                Vector3 up = (from - to).normalized;
                Frame look = Frame.Facing(skin(u, 0.60f, 0f) - outward * (0.082f * wide) - up * (tall * 0.105f), outward, up);
                Peering(part, look, new Vector3(wide, tall, wide), seed + b);
            }
        }

        /// <summary>A row of pointed arches with cusped heads laid on a skin, light enough to go round everything. V may run downward.</summary>
        static void Tracery(Shape shape, Ornament.Skin skin, int bays, float bottom, float top, float thick, float from = 0f, float to = 1f)
        {
            float width = (to - from) / bays;
            for (int b = 0; b < bays; b++)
            {
                float middle = from + (b + 0.5f) * width, half = width * 0.42f;
                void Rib(int steps, float size, int sides, Func<float, Vector2> at)
                {
                    var path = new Vector3[steps + 1];
                    for (int i = 0; i <= steps; i++) { Vector2 p = at(i / (float)steps); path[i] = skin(middle + p.x, Mathf.LerpUnclamped(bottom, top, p.y), size * 0.25f); }
                    shape.Tube(path, Curve.Taper(steps + 1, size, size), sides, 0f, 0, false, false);
                }
                Rib(8, thick, 4, t => GothicCraft.ArchOutline(t < 0.2f ? t * 1.2f : t > 0.8f ? 1f - (1f - t) * 1.2f : Mathf.Lerp(0.24f, 0.76f, (t - 0.2f) / 0.6f), half, 0f, 0.56f, 1f));
                for (int s = -1; s <= 1; s += 2)
                    Rib(4, thick * 0.6f, 4, t => V(s * half * Mathf.Lerp(0.95f, 0.10f, Mathf.Sin(t * Mathf.PI * 0.5f)), 0.50f + Mathf.Sin(t * Mathf.PI) * 0.12f + t * 0.10f));
                Rib(2, thick * 1.25f, 4, t => V((t - 0.5f) * width * 0.85f, 0f));
            }
        }

        /// <summary>Wax that has run over an edge and set: a lumpy lip with thin drips of every length under it.</summary>
        static void WaxLedge(Part part, Vector3 middle, Vector3 across, Vector3 outward, float width, float length, int runs, int seed)
        {
            Vector3 half = across * (width * 0.5f);
            float lump = width / runs;
            part[Slot.Wax].Tube(Curve.Through(9, middle - half - outward * 0.05f, middle - half * 0.4f + outward * lump * 0.2f, middle + half * 0.5f, middle + half - outward * 0.05f), new[] { lump * 0.2f, lump * 0.7f, lump * 0.9f, lump * 0.6f, lump * 0.85f, lump * 0.55f, lump * 0.9f, lump * 0.6f, lump * 0.2f }, 6, 0.3f, seed);
            Ornament.WaxRuns(part[Slot.Wax], middle, across, Vector3.down, outward, runs, width * 0.94f, length, seed);
        }

        /// <summary>A small face in the dark of an arch. Some scream and some only wait.</summary>
        static void Peering(Part part, Frame look, Vector3 stretch, int seed)
        {
            float open = seed % 3 == 0 ? 0.15f : seed % 3 == 1 ? 1f : 0.6f, tilt = (Noise.Value(seed * 2.3f, 4f) - 0.5f) * 34f;
            WeepingFace(part, Slot.OldBone, look.Origin, look.Then(Frame.At(Vector3.zero, new Vector3(-4f, 0f, tilt))).Euler, stretch, open, 12, 11);
        }

        /// <summary>A skull laid into masonry with its jaw gone. Cheap enough to use by the row.</summary>
        static void Ossuary(Part part, Frame frame, float size, int seed)
        {
            float lean = Noise.Value(seed * 3.7f, 0.5f) - 0.5f, long_ = 1f + (Noise.Value(seed * 1.9f, 7f) - 0.5f) * 0.3f;
            Vector3 At(float x, float y, float z) => frame.Point(new Vector3(x * (1f + lean * 0.14f), y * long_, z) * size);
            float Dent(float x, float y, float wide) => Mathf.Exp(-(x * x + y * y) / (wide * wide));
            part[Slot.OldBone].Surface(10, 8, true, (u, v) =>
            {
                Vector3 d = Face.Direction(u, v);
                float front = Mathf.Clamp01(d.z * 1.6f), side = Mathf.Abs(d.x), low = Mathf.Clamp01(-d.y);
                float push = front * (-0.40f * Dent(side - 0.40f, d.y + 0.16f, 0.25f) + 0.15f * Dent(side - 0.62f, d.y + 0.5f, 0.2f) + 0.12f * Dent(d.x * 0.35f, d.y - 0.14f, 0.13f) - 0.18f * Dent(d.x * 1.3f, d.y + 0.38f, 0.14f));
                return At(d.x * 0.36f * (1f - low * low * 0.4f) * (1f + push), 0.10f + d.y * 0.44f, d.z * (d.z < 0f ? 0.46f : 0.42f) * (1f + push));
            }, At(0f, 0.1f, 0f));
            for (int s = -1; s <= 1; s += 2) part[Slot.Pupil].Place(At(s * 0.135f, 0.03f, 0.255f), frame.Euler).Blob(Vector3.zero, new Vector3(0.110f, 0.100f, 0.065f) * size, 0f, 0, 3, 6);
            part[Slot.Pupil].Place(At(0f, -0.105f, 0.305f), frame.Euler).Blob(Vector3.zero, new Vector3(0.045f, 0.070f, 0.04f) * size, 0f, 0, 3, 5);
            part[Slot.Pupil].ResetPlace();
            for (int i = 0; i < 6; i++)
            {
                float a = (i - 2.5f) * 0.34f, x = Mathf.Sin(a) * 0.2f, z = 0.09f + Mathf.Cos(a) * 0.24f;
                if ((i + seed) % 5 == 3) continue;
                part[Slot.OldBone].Tube(new[] { At(x, -0.22f, z), At(x, -0.36f, z) }, new[] { 0.034f * size, 0.020f * size }, 3);
            }
        }

        /// <summary>A row of ossuary skulls round a limb or along a wall, looking out.</summary>
        static void OssuaryBand(Part part, Ornament.Skin skin, float v, int count, float size, Vector3 up, int seed, float from = 0f, float to = 1f)
        {
            for (int i = 0; i < count; i++)
            {
                float u = Mathf.Lerp(from, to, (i + 0.5f) / count), roll = (Noise.Value(seed * 5.3f + i * 1.7f, 2f) - 0.5f) * 0.55f;
                Vector3 outward = (skin(u, v, 1f) - skin(u, v, 0f)).normalized;
                Ossuary(part, Frame.Facing(skin(u, v, -size * 0.10f), outward - up * 0.12f, up + Vector3.Cross(up, outward) * roll), size * (0.92f + Noise.Value(i * 3.1f, seed) * 0.2f), seed * 17 + i);
            }
        }

        /// <summary>A leaf hook on an edge.</summary>
        static void Hook(Shape shape, Vector3 root, Vector3 outward, Vector3 along, float size)
        {
            shape.Tube(new[] { root - outward * (size * 0.15f), root + outward * (size * 0.65f) - along * (size * 0.1f), root + outward * size + along * (size * 0.35f), root + outward * (size * 0.65f) + along * (size * 0.65f) },
                new[] { size * 0.34f, size * 0.22f, size * 0.30f, size * 0.10f }, 4);
        }

        /// <summary>A slim four-sided pinnacle with hooks up its edges, a moulded foot and a gilt bud. A broken one stops short.</summary>
        static void Pinnacle(Part part, Vector3 foot, Vector3 up, Vector3 forward, float width, float height, int rows = 3, bool broken = false)
        {
            Frame frame = Frame.Facing(foot, forward, up);
            Vector3 At(float x, float y, float z) => frame.Point(new Vector3(x, y, z));
            Shape stone = part[Slot.Stone];
            float end = broken ? 0.52f : 1f;
            stone.Tube(new[] { At(0f, -height * 0.06f, 0f), At(0f, height * 0.20f, 0f) }, new[] { width * 0.62f, width * 0.62f }, 4);
            stone.Tube(new[] { At(0f, height * 0.19f, 0f), At(0f, height * 0.25f, 0f) }, new[] { width * 0.80f, width * 0.66f }, 4, 0f, 0, true);
            stone.Tube(new[] { At(0f, height * 0.22f, 0f), At(broken ? width * 0.1f : 0f, height * end, 0f) }, new[] { width * 0.54f, Mathf.Lerp(width * 0.54f, width * 0.05f, end) }, 4);
            for (int r = 0; r < rows; r++)
            {
                float t = Mathf.Lerp(0.32f, 0.84f, r / Mathf.Max(1f, rows - 1f));
                if (t > end - 0.06f) break;
                for (int s = 0; s < 4; s++)
                {
                    float a = s * Mathf.PI * 0.5f, away = Mathf.Lerp(width * 0.50f, width * 0.05f, (t - 0.22f) / 0.78f);
                    Vector3 outer = frame.X * Mathf.Cos(a) + frame.Z * Mathf.Sin(a);
                    Hook(stone, At(0f, height * t, 0f) + outer * away, outer, frame.Y, width * Mathf.Lerp(0.46f, 0.28f, t));
                }
            }
            if (!broken) part[Slot.Gilt].Blob(At(0f, height * 1.01f, 0f), new Vector3(0.17f, 0.24f, 0.17f) * width, 0f, 0, 4, 6);
        }

        /// <summary>A thin arm and hand from inside a wall. The frame's z is the way it reaches and its y is the back of the hand.</summary>
        static void Reaching(Part part, Frame frame, float size, float curl, int seed, float arm = 1.3f, Slot slot = Slot.OldBone)
        {
            Ornament.Hand(part[slot], frame, size, curl, seed);
            Vector3 elbow = frame.Point(new Vector3(0.05f, -0.10f, -arm) * size);
            part[slot].Tube(new[] { elbow, frame.Point(new Vector3(0.03f, 0f, -arm * 0.6f) * size), frame.Point(new Vector3(0f, 0f, -0.38f) * size) }, new[] { size * 0.12f, size * 0.10f, size * 0.075f }, 7, 0.2f, seed);
        }

        /// <summary>
        /// A face under wet cloth: the features are all there but softened, the mouth is drawn in, and the folds hang from the brow.
        /// The frame sits at the chin and looks along z.
        /// </summary>
        static void Veiled(Part part, Slot slot, Frame frame, float size, float fall, int seed)
        {
            const float half = 0.095f, top = 0.250f;
            float Depth(float x, float y)
            {
                float nx = x / 0.080f, ny = (y - 0.118f) / 0.128f, e = nx * nx + ny * ny, inside = Mathf.Max(0.02f, 1f - e);
                float z = Face.Point(new Vector3(nx, ny, Mathf.Sqrt(inside)).normalized, 1f).z * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1.25f - e) / 0.5f));
                float wide = Mathf.Abs(x);
                z -= 0.010f * Mathf.Exp(-(Mathf.Pow((wide - 0.0315f) / 0.012f, 2f) + Mathf.Pow((y - 0.110f) / 0.010f, 2f)));
                z -= 0.020f * Mathf.Exp(-(Mathf.Pow(x / 0.013f, 2f) + Mathf.Pow((y - 0.040f) / 0.014f, 2f)));
                return z;
            }
            float chest = fall / size;
            part[slot].Surface(16, 18, false, (u, v) =>
            {
                float s = u * 2f - 1f, y = Mathf.Lerp(top, -chest, Mathf.Pow(v, 0.9f)), under = Mathf.Clamp01(-y / Mathf.Max(0.01f, chest)), low = Mathf.Clamp01((0.10f - y) / 0.10f);
                float x = s * half * (1f + under * 0.25f - Mathf.Clamp01((y - 0.17f) / 0.08f) * 0.45f);
                float body = 0.050f * Mathf.Sqrt(Mathf.Max(0f, 1f - s * s)), z = Mathf.Max(Depth(x, Mathf.Max(y, 0.004f)) * Mathf.Clamp01(1f + y * 22f), body * Mathf.Clamp01(low + 0.2f));
                float fold = Mathf.Abs(Mathf.Sin(s * 7.5f + seed + y * 9f)) * 0.010f * (0.15f + low * 0.9f) * (0.3f + Mathf.Abs(s));
                float torn = v > 0.96f ? (Noise.Value(u * 11f, seed) - 0.5f) * 0.05f : 0f;
                return frame.Point(new Vector3(x, y + torn, z + fold + 0.002f) * size);
            }, frame.Point(new Vector3(0f, 0.05f, -1f) * size));
        }

        /// <summary>What stands in a niche.</summary>
        enum Tenant { Screamer, Veiled, Window }

        /// <summary>
        /// A tabernacle on a wall: sill, two shafts, a pointed head under a crocketed gable, and someone inside.
        /// At is the middle of the sill.
        /// </summary>
        static void Niche(Part part, Vector3 at, Vector3 outward, Vector3 up, float half, float height, Tenant tenant, int seed)
        {
            Frame f = Frame.Facing(at, outward, up);
            Vector3 At(float x, float y, float z) => f.Point(new Vector3(x, y, z));
            float spring = height * 0.60f, thick = half * 0.17f;
            Shape stone = part[Slot.Stone];
            part[tenant == Tenant.Window ? Slot.Glass : Slot.Shroud].Surface(6, 7, false, (u, v) =>
            {
                float x = Mathf.Lerp(-half, half, u);
                return At(x, Mathf.Lerp(0f, GothicCraft.ArchTop(x, half, spring, height), v), 0.012f);
            }, At(0f, height * 0.5f, -3f), null, 1f, 1.6f);
            for (int order = 0; order < 2; order++)
            {
                var arch = new Vector3[10];
                for (int i = 0; i < 10; i++) { Vector2 p = GothicCraft.ArchOutline(i / 9f, half * (1.04f + order * 0.24f), 0f, spring, height * (1.02f + order * 0.09f)); arch[i] = At(p.x, p.y, order == 0 ? half * 0.16f : half * 0.34f); }
                part[order == 0 && tenant != Tenant.Window ? Slot.Gilt : Slot.Stone].Tube(arch, Curve.Taper(10, thick * (0.55f + order * 0.6f), thick * (0.55f + order * 0.6f)), 4);
            }
            stone.Place(At(0f, -half * 0.12f, half * 0.24f), f.Euler).Box(Vector3.zero, new Vector3(half * 2.9f, half * 0.24f, half * 0.80f));
            stone.Place(At(0f, -half * 0.42f, half * 0.16f), f.Euler + new Vector3(0f, 0f, 180f)).Box(Vector3.zero, new Vector3(half * 2.2f, half * 0.40f, half * 0.56f), 0.35f);
            stone.ResetPlace();
            float peak = height + half * 1.25f;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 low = At(s * half * 1.50f, spring * 1.02f, half * 0.30f), high = At(0f, peak, half * 0.34f), away = (f.X * s + f.Y * 0.7f).normalized;
                stone.Tube(new[] { low, high }, new[] { thick * 0.85f, thick * 0.75f }, 5);
                for (int k = 0; k < 3; k++) Hook(stone, Vector3.Lerp(low, high, 0.2f + k * 0.27f), away, (high - low).normalized, half * 0.26f);
                part[Slot.Stone].Tube(new[] { At(s * half * 1.28f, 0f, half * 0.42f), At(s * half * 1.28f, spring, half * 0.42f) }, new[] { thick * 0.75f, thick * 0.65f }, 6);
                stone.Place(At(s * half * 1.28f, spring * 1.02f, half * 0.40f), f.Euler).Box(Vector3.zero, new Vector3(half * 0.36f, half * 0.18f, half * 0.40f), 1.2f);
                stone.ResetPlace();
            }
            part[Slot.Gilt].Blob(At(0f, peak + half * 0.10f, half * 0.34f), Vector3.one * (half * 0.13f), 0f, 0, 4, 6);
            if (tenant == Tenant.Screamer)
            {
                float size = half * 0.86f / 0.0735f;
                Vector3 chin = At(0f, height * 0.36f, -0.040f * size);
                WeepingFace(part, Slot.OldBone, chin, f.Then(Frame.At(Vector3.zero, new Vector3(-9f, 0f, (Noise.Value(seed, 9f) - 0.5f) * 26f))).Euler, new Vector3(1f, 1.22f, 1.05f) * size, 1f, 20, 18);
                // It holds on to its own sill.
                for (int s = -1; s <= 1; s += 2)
                    Reaching(part, Frame.Facing(At(s * half * 0.55f, height * 0.10f, half * 0.45f), f.Direction(new Vector3(-s * 0.15f, -0.45f, 0.9f)), f.Direction(new Vector3(s * 0.2f, 0.9f, 0.45f))), half * 0.95f, 0.75f, seed + s, 0.8f);
            }
            else if (tenant == Tenant.Veiled)
            {
                float size = half * 0.92f / 0.095f;
                Veiled(part, Slot.OldBone, Frame.Facing(At(0f, height * 0.42f, 0.01f), f.Direction(new Vector3(0f, -0.12f, 1f)), f.Direction(new Vector3((Noise.Value(seed, 5f) - 0.5f) * 0.4f, 1f, 0.12f))), size, height * 0.40f, seed);
            }
            else
            {
                // Someone is standing on the other side of the glass, with both hands on it.
                Shape dark = part[Slot.Pupil];
                float h = height * 0.50f;
                dark.Place(At(half * 0.06f, h, 0.018f), f.Euler).Blob(Vector3.zero, new Vector3(half * 0.24f, half * 0.36f, 0.012f), 0f, 0, 6, 8);
                dark.Place(At(0f, h - half * 1.05f, 0.016f), f.Euler).Blob(Vector3.zero, new Vector3(half * 0.46f, half * 0.80f, 0.010f), 0f, 0, 6, 8);
                dark.ResetPlace();
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 palm = At(s * half * 0.62f, h + half * (s > 0 ? 0.30f : 0.05f), 0.022f);
                    dark.Tube(new[] { At(s * half * 0.35f, h - half * 0.85f, 0.018f), palm }, new[] { half * 0.07f, half * 0.09f }, 5);
                    for (int k = 0; k < 4; k++) dark.Tube(new[] { palm, palm + f.Direction(new Vector3((k - 1.5f) * 0.12f, 0.36f, 0f)) * half }, new[] { half * 0.05f, half * 0.03f }, 4);
                }
                part[Slot.DarkMetal].Tube(new[] { At(0f, 0f, half * 0.10f), At(0f, height * 0.96f, half * 0.10f) }, new[] { thick * 0.30f, thick * 0.30f }, 5);
                for (int k = 1; k < 4; k++) part[Slot.DarkMetal].Tube(new[] { At(-half, spring * k * 0.31f, half * 0.10f), At(half, spring * k * 0.31f, half * 0.10f) }, new[] { thick * 0.24f, thick * 0.24f }, 4);
            }
        }

        /// <summary>Rubble that has come loose but is still held on.</summary>
        void Rubble(Part part, Vector3 at, float reach, float size, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Shape stone = part[Slot.Stone].Place(at + new Vector3(rng.Signed(), rng.Signed() * 0.6f, rng.Signed()) * reach, new Vector3(rng.Signed() * 40f, rng.Next() * 180f, rng.Signed() * 40f));
                stone.Box(Vector3.zero, new Vector3(rng.Range(0.6f, 1.2f), rng.Range(0.4f, 0.8f), rng.Range(0.6f, 1.1f)) * size, rng.Range(0.6f, 0.95f));
            }
            part[Slot.Stone].ResetPlace();
        }

        /// <summary>Strips of rotten shroud, each hanging its own length.</summary>
        void Tatters(Part part, Vector3 from, Vector3 to, Vector3 outward, float length, int count, float width)
        {
            for (int i = 0; i < count; i++)
            {
                float t = count == 1 ? 0.5f : i / (count - 1f), fall = length * rng.Range(0.45f, 1.1f), wide = width * rng.Range(0.6f, 1.2f), turn = rng.Signed() * 0.5f, phase = rng.Next() * 9f;
                Vector3 top = Vector3.Lerp(from, to, t), across = ((to - from).normalized + outward * turn).normalized;
                part[Slot.Shroud].Surface(3, 6, false, (u, v) =>
                {
                    float torn = 1f - Noise.Value(u * 5f + phase, i * 3.7f) * 0.45f * v, s = u * 2f - 1f;
                    float narrow = Mathf.Lerp(1f, 0.35f, v * v);
                    return top + across * (s * wide * 0.5f * narrow + Mathf.Sin(v * 5f + phase) * 0.05f * v) + Vector3.down * (fall * v * torn)
                        + outward * (Mathf.Cos(s * 2.6f + phase) * wide * 0.16f + Mathf.Sin(v * 4f + phase) * 0.06f * v);
                }, top - outward * 5f + Vector3.down * fall * 0.5f, null, 0.5f, 1.6f);
            }
        }

        // The weeping face, in metres at human size like Face

        const float FaceSize = 4.9f;
        static readonly Vector3 FaceAt = new Vector3(0f, 0.34f, 0.10f), FaceStretch = new Vector3(0.90f, 1.18f, 1f) * FaceSize;

        /// <summary>Under 1 inside the eye hole on that side. The holes droop outward, and one has broken wider than the other.</summary>
        static float EyeHole(float x, float y)
        {
            float wide = Mathf.Abs(x), out_ = wide - Face.EyeSpread, up = y - (x < 0f ? 0.1080f : 0.1155f) + out_ * (x < 0f ? 0.80f : 0.50f), big = x < 0f ? 1.24f : 0.92f;
            return Mathf.Pow(out_ / (0.0160f * big), 2f) + Mathf.Pow(up / ((up > 0f ? 0.0098f : 0.0125f) * big), 2f);
        }

        /// <summary>Under 1 inside the mouth, which is pulled down at both ends.</summary>
        static float MouthHole(float x, float y, float open) =>
            Mathf.Pow(x / (0.0170f - open * 0.002f), 2f) + Mathf.Pow((y - Face.MouthHeight + x * x * 26f - 0.002f + open * 0.008f) / (0.0042f + open * 0.0145f), 2f);

        /// <summary>A grieving face with nothing behind the holes.</summary>
        static Vector3 Weeping(Vector3 direction, float open, float lift)
        {
            Vector3 p = Face.Point(direction, 1f) + direction * lift;
            if (direction.z < 0.05f) return p;
            float x = p.x, y = p.y, wide = Mathf.Abs(x);
            float Bump(float cx, float cy, float sx, float sy) => Mathf.Exp(-(Mathf.Pow((wide - cx) / sx, 2f) + Mathf.Pow((y - cy) / sy, 2f)) * 0.5f);
            // Brows lifted in the middle, cheeks sunk, deep folds from the nose to the mouth.
            p.z += 0.0060f * Bump(0.013f, 0.141f, 0.007f, 0.006f) - 0.0040f * Bump(0.034f, 0.139f, 0.012f, 0.005f);
            p.z -= 0.0085f * Bump(0.037f, 0.068f, 0.011f, 0.017f) + 0.0032f * Bump(0.021f + (0.07f - y) * 0.25f, 0.058f, 0.0028f, 0.014f);
            float eye = 1f - Mathf.SmoothStep(0f, 1f, (EyeHole(x, y) - 0.72f) / 0.5f), mouth = 1f - Mathf.SmoothStep(0f, 1f, (MouthHole(x, y, open) - 0.72f) / 0.6f);
            p.z -= eye * 0.034f + mouth * (0.020f + open * 0.016f);
            return p;
        }

        /// <summary>The weeping face, or part of it. The holes are drawn in black so they stay empty in any light.</summary>
        static void WeepingFace(Part part, Slot skin, Vector3 at, Vector3 euler, Vector3 stretch, float open, int across, int down, Func<Vector3, bool> keep = null)
        {
            bool Black(Vector3 p) { float x = p.x / stretch.x, y = p.y / stretch.y; return p.z > 0f && (EyeHole(x, y) < 0.98f || MouthHole(x, y, open) < 0.98f); }
            Vector3 At(float u, float v)
            {
                if (v <= 0f || v >= 1f) u = 0.5f;
                return Vector3.Scale(Weeping(Face.Direction(Mathf.Lerp(0.10f, 0.90f, u), v), open, 0f), stretch);
            }
            Vector3 inside = Vector3.Scale(new Vector3(0f, 0.118f, 0f), stretch);
            part[skin].Place(at, euler).Surface(across, down, false, At, inside, p => p.z > -0.004f * stretch.z && !Black(p) && (keep == null || keep(p)));
            part[Slot.Pupil].Place(at, euler).Surface(across, down, false, At, inside, p => Black(p) && (keep == null || keep(p)));
            part[skin].ResetPlace();
            part[Slot.Pupil].ResetPlace();
        }

        void BuildHips()
        {
            // A cracked stone bridge from hip to hip, with the spine rising from its crown.
            Hips[Slot.Stone].Sweep(Curve.Through(13, new Vector3(-0.70f, -0.20f, 0f), new Vector3(-0.42f, 0.04f, 0f), new Vector3(0f, 0.16f, -0.04f), new Vector3(0.42f, 0.04f, 0f), new Vector3(0.70f, -0.20f, 0f)),
                Curve.Radii(13, V(0.26f, 0.30f), V(0.24f, 0.36f), V(0.30f, 0.38f), V(0.24f, 0.36f), V(0.26f, 0.30f)), Vector3.forward, 14, 0.6f);
            Hips[Slot.DarkMetal].Sweep(Curve.Through(11, new Vector3(-0.60f, -0.16f, 0.30f), new Vector3(0f, 0.12f, 0.36f), new Vector3(0.60f, -0.16f, 0.30f)), Curve.Radii(11, V(0.07f, 0.05f), V(0.09f, 0.05f), V(0.07f, 0.05f)), Vector3.up, 7, 0.8f);
            for (int s = -1; s <= 1; s += 2)
            {
                Hips[Slot.Stone].Blob(new Vector3(s * 0.62f, -0.10f, 0f), new Vector3(0.34f, 0.34f, 0.36f), 0.14f, 4 + s, 9, 14);
                // Pointed iliac wings, like the ends of a broken pew.
                Hips[Slot.Stone].Sweep(Curve.Through(8, new Vector3(s * 0.50f, 0.02f, 0.10f), new Vector3(s * 0.74f, 0.22f, 0.02f), new Vector3(s * 0.62f, s > 0 ? 0.42f : 0.30f, -0.10f)),
                    Curve.Radii(8, V(0.24f, 0.12f), V(0.22f, 0.09f), V(0.04f, 0.03f)), Vector3.forward, 9, 0.6f);
            }
            // An ossuary along the front of the bridge.
            Ornament.Skin bridge = (u, v, lift) =>
            {
                float x = Mathf.Lerp(-0.50f, 0.50f, u);
                return new Vector3(x, 0.10f - x * x * 0.75f + (v - 0.5f) * 0.2f, 0.33f - x * x * 0.10f + lift);
            };
            OssuaryBand(Hips, bridge, 0.40f, 6, 0.215f, Vector3.up, 12);
            for (int s = -1; s <= 1; s += 2)
            {
                Pinnacle(Hips, new Vector3(s * 0.66f, 0.18f, 0.08f), new Vector3(s * 0.35f, 1f, 0f), Vector3.forward, 0.11f, s > 0 ? 0.38f : 0.30f, 2, s < 0);
                WeepingFace(Hips, Slot.OldBone, new Vector3(s * 0.70f, -0.27f, 0.13f), new Vector3(-4f, s * 26f, s * 10f), new Vector3(1.25f, 1.6f, 1.6f), s > 0 ? 1f : 0.2f, 17, 15);
            }
            Ornament.Beads(Hips, new[] { new Vector3(-0.62f, -0.02f, 0.34f), new Vector3(-0.24f, -0.58f, 0.50f), new Vector3(0.12f, -0.66f, 0.50f), new Vector3(0.60f, -0.04f, 0.34f) }, 0.022f);
            GothicCraft.ChainLinks(Hips[Slot.DarkMetal], new[] { new Vector3(-0.72f, 0.20f, 0.20f), new Vector3(-0.30f, -0.34f, 0.46f), new Vector3(0.24f, -0.30f, 0.46f), new Vector3(0.70f, 0.26f, 0.18f) }, 0.075f);
            GothicCraft.ChainLinks(Hips[Slot.DarkMetal], new[] { new Vector3(0.44f, 0.04f, 0.34f), new Vector3(0.46f, -0.60f, 0.42f), new Vector3(0.44f, -1.30f, 0.40f) }, 0.065f);

            // The skirts of its shroud, long and torn, on their own part so they can lag behind the walk.
            GothicCraft.PleatedDrape(shroud, new Vector3(0.05f, 0.02f, -0.34f), Vector3.left, Vector3.back, 1.15f, 1.75f, 2.7f, 6, 0.11f, 0.34f, 37, giltBorders: false);
            GothicCraft.PleatedDrape(shroud, new Vector3(-0.72f, 0.02f, -0.04f), Vector3.back, Vector3.left, 0.62f, 0.95f, 2.0f, 4, 0.08f, 0.18f, 23, giltBorders: false);
            Tatters(shroud, new Vector3(-0.46f, 0.0f, 0.34f), new Vector3(0.40f, 0.02f, 0.36f), Vector3.forward, 2.3f, 6, 0.30f);
            Tatters(shroud, new Vector3(0.80f, 0.04f, 0.18f), new Vector3(0.80f, 0.04f, -0.30f), Vector3.right, 1.5f, 3, 0.28f);
            Rags(shroud, new Vector3(0f, -0.10f, 0.20f), 0.55f, 9, 1.5f);
        }

        void BuildWaist()
        {
            // Too narrow for what it carries: a few stone vertebrae, and wet cords holding them together.
            for (int i = 0; i < 4; i++)
            {
                float y = 0.02f + i * 0.20f, size = 1f + (i == 1 ? -0.08f : i * 0.05f);
                Vertebra(Waist, new Vector3(i % 2 * 0.03f, y, -0.02f), new Vector3(0f, i * 7f - 8f, i % 2 * 5f - 2f), 0.20f * size, 0.13f);
            }
            for (int i = 0; i < 7; i++)
            {
                float a = i * 0.898f + 0.3f;
                Vector3 out_ = new Vector3(Mathf.Cos(a) * 0.24f, 0f, Mathf.Sin(a) * 0.20f);
                Waist[Slot.Flesh].Tube(Curve.Through(9, out_ * 1.5f + Vector3.down * 0.14f, out_ * 0.86f + Vector3.up * 0.28f, out_ * 1.6f + Vector3.up * 0.80f), Curve.Taper(9, 0.055f + i % 3 * 0.018f, 0.05f), 7, 0.3f, i);
            }
        }

        /// <summary>One bone of the spine, standing on Y with its long thorn pointing back.</summary>
        static void Vertebra(Part part, Vector3 at, Vector3 euler, float radius, float height)
        {
            Shape bone = part[Slot.OldBone].Place(at, euler);
            bone.Sweep(new[] { Vector3.down * height * 0.5f, Vector3.down * height * 0.32f, Vector3.zero, Vector3.up * height * 0.32f, Vector3.up * height * 0.5f },
                new[] { V(radius * 0.8f, radius * 0.72f), V(radius, radius * 0.9f), V(radius * 0.76f, radius * 0.7f), V(radius, radius * 0.9f), V(radius * 0.8f, radius * 0.72f) }, Vector3.right, 12, 2f);
            bone.Sweep(new[] { new Vector3(0f, 0f, -radius * 0.6f), new Vector3(0f, -height * 0.25f, -radius * 1.7f), new Vector3(0f, -height * 0.9f, -radius * 2.5f) },
                new[] { V(radius * 0.26f, height * 0.42f), V(radius * 0.18f, height * 0.36f), V(radius * 0.05f, height * 0.12f) }, Vector3.right, 7, 2f);
            for (int s = -1; s <= 1; s += 2)
                bone.Sweep(new[] { new Vector3(s * radius * 0.6f, 0f, -radius * 0.3f), new Vector3(s * radius * 1.3f, height * 0.15f, -radius * 0.6f), new Vector3(s * radius * 1.75f, -height * 0.1f, -radius * 0.95f) },
                    new[] { V(radius * 0.30f, height * 0.34f), V(radius * 0.20f, height * 0.26f), V(radius * 0.08f, height * 0.14f) }, Vector3.forward, 6, 2f);
            bone.ResetPlace();
        }

        void BuildNave()
        {
            bool Doorway(Vector3 p, float margin) => p.z > 0f && GothicCraft.InArch(p.x, p.y - CageMiddle.y, ArchHalfW, ArchBot, ArchSpring, ArchApex, margin);
            // A piece of the left side has fallen away. Whatever wears the building shows through it.
            bool Breach(Vector3 p)
            {
                float turn = Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg, dy = p.y - 1.46f, wide = (turn + 104f) / 34f;
                return wide * wide + dy * dy / 0.24f < 0.78f + (Noise.Value(turn * 0.13f + 40f, p.y * 5f) - 0.5f) * 1.1f;
            }
            Vector3 middle = new Vector3(0f, 1.2f, -0.2f);
            Chest[Slot.Flesh].Surface(22, 12, true, (u, v) => Shell(u * 360f, Mathf.Lerp(-0.08f, 2.46f, v), -0.13f + (Noise.Fbm(u * 24f, v * 9f, 3f, 3) - 0.5f) * 0.10f), middle, p => !Doorway(p, 0.10f), 4f, 2f);
            Chest[Slot.Stone].Surface(50, 26, true, (u, v) =>
            {
                float a = u * 360f, y = Mathf.Lerp(-0.10f, 2.51f, v), c = Mathf.Cos(a * Mathf.Deg2Rad), s = Mathf.Sin(a * Mathf.Deg2Rad);
                // Ribs that are half vault and half ribcage: they slope down toward the front.
                float rib = Mathf.Pow(Mathf.Abs(Mathf.Sin((y + c * 0.16f) * Mathf.PI * 2.6f)), 5f) * 0.075f * Mathf.Clamp01(Mathf.Abs(s) * 1.6f);
                float worn = (Noise.Fbm(s * 2.2f + 4f, y * 1.6f, c * 2.2f + 7f, 4) - 0.5f) * 0.15f;
                return Shell(a, y, 0.02f + rib + worn);
            }, middle, p => !Doorway(p, 0.07f) && !Breach(p), 4f, 2f);

            // Ribs across the breach.
            for (int r = 0; r < 4; r++)
            {
                float y = 1.08f + r * 0.21f;
                var path = new Vector3[8];
                for (int k = 0; k < 8; k++) path[k] = Shell(-Mathf.Lerp(62f, r == 1 ? 104f : 146f, k / 7f), y + k * 0.024f, 0.03f + Mathf.Sin(k / 7f * Mathf.PI) * 0.05f);
                Chest[Slot.OldBone].Tube(path, Curve.Taper(8, 0.050f, r == 1 ? 0.012f : 0.042f), 7);
            }
            Rubble(Chest, Shell(-104f, 0.92f, 0.02f), 0.14f, 0.13f, 6);

            // Below the last course the ribs carry on without the wall, and rags hang between them.
            for (int k = 0; k < 11; k++)
            {
                float turn = 48f + k * 26.4f, fall = 0.34f + (k * 7 % 5) * 0.09f;
                if (k == 5) continue;
                Vector3 top = Shell(turn, 0.34f, 0.03f), out_ = new Vector3(Mathf.Sin(turn * Mathf.Deg2Rad), 0f, Mathf.Cos(turn * Mathf.Deg2Rad));
                Chest[k % 3 == 0 ? Slot.Stone : Slot.OldBone].Tube(Curve.Through(8, top, top + new Vector3(out_.x * 0.05f, -fall * 0.6f, out_.z * 0.05f), top + new Vector3(-out_.x * 0.16f, -fall * 1.25f, -out_.z * 0.16f)), Curve.Taper(8, 0.066f, 0.012f), 7);
                Vector3 along = Vector3.Cross(Vector3.up, out_) * 0.16f;
                Tatters(Chest, top + Vector3.down * 0.10f - along, top + Vector3.down * 0.10f + along, out_, 0.75f, 1, 0.30f);
            }

            coals[Slot.Furnace].Blob(CageMiddle + new Vector3(0f, ArchBot + 0.03f, 0.48f), new Vector3(0.50f, 0.09f, 0.32f), 0.4f, 3, 7, 14);

            // Flying buttresses: bare stone ribs standing off its back, one of them snapped.
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 3; k++)
                {
                    float turn = s * (112f + k * 23f);
                    bool snapped = s < 0 && k == 1;
                    Vector3 low = Shell(turn, 0.30f, 0.04f), high = Shell(turn, 1.98f, 0.0f), away = new Vector3(Mathf.Sin(turn * Mathf.Deg2Rad), 0f, Mathf.Cos(turn * Mathf.Deg2Rad));
                    Vector3 knee = Shell(turn, 1.08f, 0.40f + k * 0.05f), peak = Shell(turn, 1.72f, 0.30f + k * 0.05f);
                    Vector3[] arc = Curve.Through(12, low, Vector3.Lerp(low, knee, 0.55f) + away * 0.14f, knee, peak, high);
                    if (snapped) Array.Resize(ref arc, 7);
                    Chest[Slot.Stone].Sweep(arc, Curve.Radii(arc.Length, V(0.075f, 0.13f), V(0.060f, 0.10f), V(0.070f, 0.12f)), Vector3.Cross(Vector3.up, away), 7, 0.7f);
                    if (!snapped)
                        Chest[Slot.Stone].Sweep(new[] { peak + Vector3.down * 0.08f, peak + away * 0.05f + Vector3.up * 0.24f, peak + away * 0.09f + Vector3.up * (0.46f + k * 0.08f) }, new[] { V(0.075f, 0.075f), V(0.060f, 0.060f), V(0.006f, 0.006f) }, away, 5, 0.7f);
                }

            // The spine shows between them, up the whole back and over the hunch to the neck.
            for (int i = 0; i < 9; i++)
            {
                float y = 0.10f + i * 0.265f;
                Vector3 at = Shell(180f, y, 0.02f), next = Shell(180f, y + 0.1f, 0.02f);
                float lean = Mathf.Atan2(next.z - at.z, next.y - at.y) * Mathf.Rad2Deg;
                Vertebra(Chest, at, new Vector3(lean, rng.Signed() * 4f, rng.Signed() * 5f), 0.17f + Mathf.Sin(i * 0.35f) * 0.05f, 0.19f);
            }

            // A face in the stone of the back, turned the wrong way.
            WeepingFace(Chest, Slot.OldBone, Shell(152f, 1.34f, -0.12f), new Vector3(6f, 152f, -30f), new Vector3(1.6f, 2.1f, 1.9f), 0.8f, 19, 17);

            // A ragged mantle over the high shoulders, longer on the left. It has its own part so that it hangs down when the body bends.
            Vector3 pin = mantle.RestPosition;
            GothicCraft.PleatedDrape(mantle, new Vector3(-0.86f, 2.16f, -0.62f) - pin, new Vector3(0.2f, 0f, 1f), new Vector3(-1f, 0.1f, -0.1f), 1.15f, 1.5f, 2.35f, 5, 0.09f, 0.26f, 51, giltBorders: false);
            GothicCraft.PleatedDrape(mantle, new Vector3(0.86f, 2.18f, -0.86f) - pin, new Vector3(-0.4f, 0f, 1f), new Vector3(1f, 0.1f, -0.4f), 0.80f, 0.95f, 1.35f, 4, 0.08f, 0.20f, 58, giltBorders: false);
            Tatters(mantle, new Vector3(-0.62f, 2.04f, 0.42f) - pin, new Vector3(-0.98f, 1.96f, 0.10f) - pin, new Vector3(-0.3f, 0f, 0.9f), 1.3f, 3, 0.30f);
            Tatters(mantle, new Vector3(0.46f, 2.02f, 0.46f) - pin, new Vector3(0.94f, 1.98f, 0.20f) - pin, new Vector3(0.3f, 0f, 0.9f), 0.8f, 3, 0.24f);
            GothicCraft.ChainLinks(mantle[Slot.DarkMetal], new[] { new Vector3(-0.90f, 2.02f, 0.30f) - pin, new Vector3(-0.98f, 1.10f, 0.86f) - pin, new Vector3(-0.72f, 0.28f, 0.92f) - pin }, 0.110f);
            GothicCraft.ChainLinks(mantle[Slot.DarkMetal], new[] { new Vector3(1.04f, 1.96f, -0.90f) - pin, new Vector3(1.12f, 0.90f, -1.10f) - pin, new Vector3(1.04f, -0.55f, -1.00f) - pin }, 0.105f);
            Rags(Chest, new Vector3(0f, 0.10f, -0.50f), 0.6f, 9, 1.1f);

            // The root of the neck, and a broken collar where a head of stone used to sit.
            Chest[Slot.Flesh].Sweep(Curve.Through(7, new Vector3(0f, 1.62f, -0.10f), new Vector3(-0.02f, 1.86f, 0.16f), NeckBase + new Vector3(0f, 0.08f, 0.12f)), Curve.Radii(7, V(0.52f, 0.40f), V(0.38f, 0.32f), V(0.22f, 0.20f)), Vector3.right, 14, 1.1f);
            for (int i = 0; i < 9; i++)
            {
                float a = Mathf.Lerp(-118f, 118f, i / 8f) * Mathf.Deg2Rad, tall = i == 2 || i == 6 ? 0.14f : rng.Range(0.26f, 0.46f);
                Vector3 out_ = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)), at = new Vector3(0f, 1.90f, 0.10f) + new Vector3(out_.x * 0.60f, -Mathf.Clamp01(out_.z) * 0.10f, out_.z * 0.52f);
                Chest[Slot.Stone].Place(at + out_ * 0.05f, new Vector3(out_.z * 24f, a * Mathf.Rad2Deg * 0.2f, -out_.x * 24f)).Box(Vector3.zero, new Vector3(0.22f, tall, 0.18f), 0.55f);
            }
            Chest[Slot.Stone].ResetPlace();
        }

        void BuildCage()
        {
            Vector3 On(float x, float y, float lift) => CageMiddle + new Vector3(x, y, ShellFace(x, y) + lift);
            // A black apse behind the sprite, so that the flame stands out against nothing.
            Chest[Slot.Shroud].Surface(20, 12, false, (u, v) =>
            {
                float x = Mathf.Sin((u - 0.5f) * Mathf.PI) * ArchHalfW * 1.12f, y = Mathf.Lerp(ArchBot - 0.06f, GothicCraft.ArchTop(x, ArchHalfW * 1.12f, ArchSpring, ArchApex + 0.06f), v);
                return On(x, y, -0.10f - Mathf.Cos((u - 0.5f) * Mathf.PI) * Mathf.Sin(Mathf.Lerp(0.18f, 0.82f, v) * Mathf.PI) * 1.0f);
            }, CageMiddle + Vector3.back * 5f, null, 2f, 2f);
            Chest[Slot.Stone].Surface(28, 3, false, (u, v) =>
            {
                Vector2 p = GothicCraft.ArchOutline(u, ArchHalfW, ArchBot, ArchSpring, ArchApex);
                return On(p.x, p.y, Mathf.Lerp(-0.50f, 0.10f, v));
            }, CageMiddle + Vector3.forward * 0.6f, null, 3f, 0.6f);
            // Three orders of stone, each set further out, like the west door of a church.
            GothicCraft.PointedArch(Chest[Slot.Stone], CageMiddle, ArchHalfW * 1.05f, ArchBot, ArchSpring, ArchApex + 0.05f, ShellFace, 0.10f, V(0.075f, 0.085f), 26, 8);
            GothicCraft.PointedArch(Chest[Slot.Gilt], CageMiddle, ArchHalfW * 1.17f, ArchBot, ArchSpring, ArchApex + 0.14f, ShellFace, 0.13f, V(0.030f, 0.035f), 26, 6);
            GothicCraft.PointedArch(Chest[Slot.Stone], CageMiddle, ArchHalfW * 1.30f, ArchBot - 0.04f, ArchSpring, ArchApex + 0.26f, ShellFace, 0.10f, V(0.095f, 0.11f), 28, 8);
            Chest[Slot.Stone].Sweep(Curve.Through(9, On(-ArchHalfW * 1.34f, ArchBot - 0.05f, 0.06f), On(0f, ArchBot - 0.05f, 0.12f), On(ArchHalfW * 1.34f, ArchBot - 0.05f, 0.06f)), Curve.Radii(9, V(0.12f, 0.12f), V(0.13f, 0.14f), V(0.12f, 0.12f)), Vector3.up, 8, 0.8f);
            // Rib ends close over the door like fingers.
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 4; k++)
                {
                    float y = -0.50f + k * 0.30f, reach = k == 2 && s > 0 ? 0.95f : 0.64f - k * 0.02f;
                    Chest[Slot.OldBone].Tube(Curve.Through(8, On(s * 0.98f, y + 0.12f, 0.06f), On(s * 0.80f, y + 0.02f, 0.22f), On(s * reach, y - 0.05f, 0.17f)), Curve.Taper(8, 0.052f, 0.014f), 7);
                }

            // Thin iron, bent outward from the inside. Split left/right so the cage bursts open cleanly.
            barsLeft = Add("Cage bars left", cageBars, On(-ArchHalfW, 0f, 0.03f));
            barsRight = Add("Cage bars right", cageBars, On(ArchHalfW, 0f, 0.03f));
            float[] bars = { -0.74f, -0.40f, 0.40f, 0.74f };
            for (int i = 0; i < bars.Length; i++)
            {
                Part host = i < 2 ? barsLeft : barsRight;
                Vector3 pin = host.RestPosition;
                float x = bars[i] * ArchHalfW, top = GothicCraft.ArchTop(x, ArchHalfW, ArchSpring, ArchApex), bow = i == 2 ? 0.30f : i == 1 ? 0.17f : 0.07f, lean = i == 2 ? 0.09f : i == 1 ? -0.04f : 0f;
                host[Slot.DarkMetal].Tube(Curve.Through(11, On(x, ArchBot, 0.03f) - pin, On(x + lean, Mathf.Lerp(ArchBot, top, 0.36f), bow) - pin, On(x + lean, Mathf.Lerp(ArchBot, top, 0.66f), bow * 0.8f) - pin, On(x, top, 0.03f) - pin), Curve.Taper(11, 0.030f, 0.027f), 7);
            }
            Chest[Slot.DarkMetal].Sweep(Curve.Through(9, On(-ArchHalfW, -0.42f, 0.04f), On(0f, -0.44f, 0.15f), On(ArchHalfW, -0.42f, 0.04f)), Curve.Radii(9, V(0.036f, 0.022f), V(0.036f, 0.022f)), Vector3.up, 6, 0.8f);
            GothicCraft.ChainLinks(Chest[Slot.OldBrass], new[] { On(-0.80f, 0.02f, 0.12f), On(-0.36f, -0.42f, 0.20f), On(0.04f, -0.54f, 0.22f), On(0.42f, -0.40f, 0.20f), On(0.80f, 0.10f, 0.12f) }, 0.066f);
            Chest[Slot.DarkMetal].Box(On(0.04f, -0.62f, 0.23f), new Vector3(0.20f, 0.22f, 0.10f), 0.9f);
        }

        /// <summary>The carving on the outside of the nave: niches with people in them, buttresses, galleries, an ossuary and a line of script.</summary>
        void BuildCarvedWalls()
        {
            Vector3 Out(float turn, float y) => (Shell(turn, y, 1f) - Shell(turn, y, 0f)).normalized;
            void Wall(float turn, float y, float half, float height, Tenant tenant, int seed)
            {
                Vector3 low = Shell(turn, y, 0.10f), up = (Shell(turn, y + height, 0.12f) - low).normalized, out_ = Out(turn, y);
                Niche(Chest, low, out_ - up * Vector3.Dot(out_, up), up, half, height, tenant, seed);
            }
            // Two tabernacles on each side of the cage door.
            Wall(60f, 0.36f, 0.155f, 0.46f, Tenant.Window, 1);
            Wall(57f, 1.08f, 0.175f, 0.50f, Tenant.Screamer, 2);
            Wall(-60f, 0.36f, 0.170f, 0.54f, Tenant.Veiled, 3);
            Wall(-57f, 1.16f, 0.150f, 0.42f, Tenant.Window, 4);
            // Lancets round the back, between the flying ribs.
            Wall(123f, 0.46f, 0.140f, 0.80f, Tenant.Window, 5);
            Wall(147f, 0.52f, 0.120f, 0.66f, Tenant.Window, 6);
            Wall(-124f, 0.36f, 0.130f, 0.44f, Tenant.Veiled, 7);
            Wall(-147f, 0.46f, 0.140f, 0.80f, Tenant.Window, 8);
            for (int s = -1; s <= 1; s += 2)
            {
                GothicCraft.ButtressPier(Chest, Shell(s * 80f, 0.20f, -0.02f), Out(s * 80f, 0.3f), Vector3.up, 0.20f, 0.26f, 1.05f, false);
                Pinnacle(Chest, Shell(s * 80f, 1.24f, 0.12f), Vector3.up, Out(s * 80f, 1.2f), 0.13f, 0.42f);
            }

            // A blind gallery where the shoulders were too plain, with skulls in its arches.
            Ornament.Skin nave = (u, v, lift) => Shell(u * 360f, Mathf.Lerp(1.62f, 2.02f, v), 0.03f + lift);
            foreach (float start in new[] { 24f, -78f })
            {
                float from = start / 360f, to = (start + 54f) / 360f;
                Tracery(Chest[Slot.Stone], nave, 4, 0.04f, 0.98f, 0.024f, from, to);
                OssuaryBand(Chest, nave, 0.36f, 4, 0.20f, Vector3.up, start > 0f ? 3 : 8, from, to);
                // Vault ribs run on from the gallery to the root of the neck.
                for (int k = 0; k <= 4; k++)
                {
                    float turn = start + k * 13.5f;
                    Chest[Slot.Stone].Tube(new[] { Shell(turn, 2.00f, 0.06f), Shell(turn, 2.14f, 0.07f), Shell(turn, 2.28f, 0.07f), Shell(turn, 2.40f, 0.06f), Shell(turn, 2.50f, 0.04f) }, Curve.Taper(5, 0.038f, 0.026f), 6);
                    for (int j = 0; j < 3; j++) Hook(Chest[Slot.Stone], Shell(turn, 2.08f + j * 0.12f, 0.09f), (Shell(turn, 2.1f, 1f) - Shell(turn, 2.1f, 0f)).normalized + Vector3.up * 0.4f, Vector3.up, 0.075f);
                }
            }
            // A keystone closes the crown, where the hood of the old building used to spring from.
            Chest[Slot.Stone].Blob(new Vector3(0f, 2.47f, -0.62f), new Vector3(0.24f, 0.13f, 0.24f), 0.14f, 21, 7, 10);
            Pinnacle(Chest, new Vector3(0f, 2.56f, -0.63f), new Vector3(0.12f, 1f, -0.1f), Vector3.forward, 0.16f, 0.50f, 3, true);
            // Script round the lowest course, and skulls bearing up the sill of the cage.
            Ornament.Skin course = (u, v, lift) => Shell(u * 360f, Mathf.Lerp(0.16f, 0.30f, v), 0.075f + lift);
            Ornament.Script(Chest[Slot.Gilt], course, 16, 0f, 1f, 0.012f, 4, 0.255f, 0.44f);
            Ornament.Script(Chest[Slot.Gilt], course, 16, 0f, 1f, 0.012f, 9, 0.56f, 0.745f);
            for (int i = 0; i < 6; i++)
            {
                float x = (i - 2.5f) * 0.235f;
                Vector3 at = CageMiddle + new Vector3(x, ArchBot - 0.22f - Mathf.Abs(x) * 0.05f, ShellFace(x, ArchBot) + 0.02f);
                Ossuary(Chest, Frame.Facing(at, new Vector3(x * 0.7f, -0.10f, 1f), new Vector3((i * 7 % 5 - 2) * 0.12f, 1f, 0f)), 0.235f, 40 + i);
            }

            // Hooks climb the outer arch to a finial over the door.
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 6; k++)
                {
                    float t = 0.5f + s * Mathf.Lerp(0.035f, 0.225f, k / 5f);
                    Vector2 p = GothicCraft.ArchOutline(t, ArchHalfW * 1.42f, ArchBot, ArchSpring, ArchApex + 0.34f), q = GothicCraft.ArchOutline(t - s * 0.02f, ArchHalfW * 1.42f, ArchBot, ArchSpring, ArchApex + 0.34f);
                    var along = new Vector3(q.x - p.x, q.y - p.y, 0f).normalized;
                    Hook(Chest[Slot.Stone], CageMiddle + new Vector3(p.x, p.y, ShellFace(p.x, p.y) + 0.12f), new Vector3(s * Mathf.Abs(along.y), Mathf.Abs(along.x), 0.35f).normalized, along, 0.095f);
                }
            // Little cusps under the crown of the arch, high enough to clear the sprite.
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 On(float x, float y) => CageMiddle + new Vector3(x, y, ShellFace(x, y) + 0.08f);
                Chest[Slot.Gilt].Tube(Curve.Through(8, On(s * 0.49f, 0.50f), On(s * 0.30f, 0.60f), On(s * 0.20f, 0.72f), On(s * 0.13f, 0.90f)), Curve.Taper(8, 0.022f, 0.016f), 5);
            }
            // Slim shafts beside the door with carved caps, and wax that has run off the sill.
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 On(float y, float lift) => CageMiddle + new Vector3(s * ArchHalfW * 1.17f, y, ShellFace(s * ArchHalfW * 1.17f, y) + lift);
                Ornament.Skin shaft = Ornament.Limb(new[] { On(ArchBot, 0.19f), On(-0.27f, 0.19f), On(ArchSpring, 0.19f) }, new[] { V(0.042f, 0.042f), V(0.040f, 0.040f), V(0.042f, 0.042f) }, Vector3.right);
                Chest[Slot.Stone].Tube(new[] { On(ArchBot, 0.19f), On(-0.27f, 0.19f), On(ArchSpring, 0.19f) }, new[] { 0.042f, 0.040f, 0.042f }, 8);
                Ornament.Twist(Chest[Slot.Gilt], shaft, 2, 2.5f, 0.04f, 0.96f, 0.011f);
                Moulding(Chest[Slot.Stone], On(ArchSpring + 0.02f, 0.19f), Vector3.up, 0.064f, 0.10f);
                Moulding(Chest[Slot.Stone], On(ArchBot + 0.03f, 0.19f), Vector3.up, 0.064f, 0.10f);
            }
            Vector3 sill = CageMiddle + new Vector3(0f, ArchBot - 0.02f, ShellFace(0f, ArchBot) + 0.22f);
            GothicCraft.CandleCluster(Chest, sill + new Vector3(0.62f, 0.06f, -0.12f), 0.34f, 4, new Rng(12), (tip, s) => AddFlame(Chest, tip, 0.32f * s, 0.068f * s));
            WaxLedge(Chest, sill + new Vector3(0.58f, 0.03f, -0.10f), new Vector3(1f, 0f, -0.45f).normalized, Vector3.forward, 0.26f, 0.36f, 6, 4);
            // Votive beads left by people who thought it would help.
            Vector3 Hang(float turn, float y, float lift) => Shell(turn, y, lift);
            Ornament.Beads(Chest, new[] { Hang(-52f, 0.32f, 0.16f), Hang(-30f, -0.02f, 0.26f), Hang(4f, -0.16f, 0.24f), Hang(34f, 0.02f, 0.26f), Hang(54f, 0.30f, 0.16f) }, 0.024f);
        }

        /// <summary>The people in the building. Each group has its own part, so it can move against the stone.</summary>
        void BuildPrisoners()
        {
            for (int s = -1; s <= 1; s += 2)
            {
                Part part = s > 0 ? reachRight : reachLeft;
                Vector3 pin = part.RestPosition;
                Vector3 On(float x, float y, float lift) => CageMiddle + new Vector3(x, y, ShellFace(x, y) + lift) - pin;
                // Out between the rib ends, clear of the opening, feeling for the bars and the chain.
                Reaching(part, Frame.Facing(On(s * 0.93f, 0.42f, 0.16f), new Vector3(-s * 0.42f, 0.14f, 1f), new Vector3(s * 0.5f, 1f, 0f)), 0.30f, 0.45f, 11 + s);
                Reaching(part, Frame.Facing(On(s * 0.95f, -0.08f, 0.15f), new Vector3(s * 0.10f, -0.42f, 1f), new Vector3(s * 0.9f, 0.6f, 0.2f)), 0.34f, s > 0 ? 0.20f : 0.62f, 21 + s);
                Reaching(part, Frame.Facing(On(s * 0.90f, -0.46f, 0.14f), new Vector3(-s * 0.25f, 0.30f, 1f), new Vector3(-s * 0.4f, 1f, 0f)), 0.27f, 0.85f, 31 + s);
            }
            // The one whose side has come open. It wears the wall, and it breathes.
            Vector3 way = (Shell(-104f, 1.40f, 1f) - Shell(-104f, 1.40f, 0f)).normalized;
            Frame look = Frame.Facing(Vector3.zero, way, Vector3.up);
            lodger[Slot.Flesh].Surface(18, 12, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, r = v, fold = Noise.Fbm(Mathf.Cos(a) * r * 3f + 6f, Mathf.Sin(a) * r * 3f + 2f, 5f, 3) - 0.5f;
                return look.Point(new Vector3(Mathf.Cos(a) * r * 0.60f, Mathf.Sin(a) * r * 0.46f, 0.16f * Mathf.Sqrt(Mathf.Max(0f, 1f - r * r)) + fold * 0.10f));
            }, look.Point(new Vector3(0f, 0f, -3f)), null, 3f, 2f);
            Frame cheek = look.Then(Frame.At(new Vector3(0.10f, -0.20f, 0.02f), new Vector3(-6f, 20f, 24f)));
            WeepingFace(lodger, Slot.Flesh, cheek.Origin, cheek.Euler, new Vector3(1.7f, 2.0f, 2.0f), 1f, 20, 18);
            Reaching(lodger, Frame.Facing(look.Point(new Vector3(-0.24f, 0.04f, 0.18f)), look.Direction(new Vector3(-0.2f, 0.55f, 0.7f)), look.Direction(new Vector3(0f, -0.6f, 0.6f))), 0.30f, 0.9f, 51, 0.6f);
        }

        /// <summary>
        /// The clapper is a body in waxed cloth, hung by the ankles with its arms let down past its head. Its part turns about the ankles.
        /// </summary>
        void BuildClapper()
        {
            GothicCraft.ChainLinks(clapper[Slot.DarkMetal], new[] { new Vector3(0f, 0.05f, 0f), new Vector3(0f, -0.07f, 0f), new Vector3(0f, -0.18f, 0f) }, 0.045f);
            Vector3[] body = Curve.Through(15, new Vector3(0f, -0.10f, 0.02f), new Vector3(0.01f, -0.32f, 0.05f), new Vector3(0f, -0.52f, 0.01f), new Vector3(-0.01f, -0.74f, 0.04f), new Vector3(0f, -0.92f, 0.03f), new Vector3(0f, -1.02f, 0.02f));
            Vector2[] girth = Curve.Radii(15, V(0.055f, 0.050f), V(0.095f, 0.080f), V(0.130f, 0.090f), V(0.115f, 0.085f), V(0.175f, 0.095f), V(0.060f, 0.055f));
            clapper[Slot.Wax].Sweep(body, girth, Vector3.right, 14, 1f);
            Ornament.Skin skin = Ornament.Limb(body, girth, Vector3.right);
            Ornament.Twist(clapper[Slot.Rope], skin, 2, 5f, 0.04f, 0.90f, 0.012f);
            Ornament.Twist(clapper[Slot.DarkMetal], skin, 1, -3f, 0.10f, 0.86f, 0.018f);
            Ornament.Skull(clapper, Frame.Facing(new Vector3(0.01f, -1.16f, 0.05f), new Vector3(0.25f, -0.25f, 1f), new Vector3(0.12f, -1f, 0f)), 0.27f, 1f, true, 6);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 shoulder = new Vector3(s * 0.15f, -0.90f, 0.03f), elbow = new Vector3(s * 0.20f, -1.10f, 0.12f), wrist = new Vector3(s * 0.13f, -1.24f, 0.15f);
                clapper[Slot.OldBone].Tube(Curve.Through(8, shoulder, elbow, wrist), new[] { 0.036f, 0.030f, 0.026f, 0.034f, 0.032f, 0.026f, 0.022f, 0.022f }, 7);
                Ornament.Hand(clapper[Slot.OldBone], Frame.Facing(wrist, new Vector3(-s * 0.25f, -1f, 0.1f), new Vector3(s * 0.3f, 0f, 1f)), 0.20f, 0.35f, 61 + s);
            }
        }

        void BuildBelfryAndOrgan()
        {
            // The case the pipes stand in, grown into the hunch.
            Chest[Slot.Stone].Sweep(Curve.Through(9, new Vector3(-0.92f, 1.56f, -1.20f), new Vector3(-0.05f, 1.72f, -1.48f), new Vector3(0.80f, 1.60f, -1.20f)), Curve.Radii(9, V(0.24f, 0.24f), V(0.34f, 0.32f), V(0.24f, 0.24f)), Vector3.up, 12, 0.6f);
            // The case is a choir stall: a row of arches with singers in them, under the pipes.
            Vector3[] stall = Curve.Through(9, new Vector3(-0.92f, 1.56f, -1.20f), new Vector3(-0.05f, 1.72f, -1.48f), new Vector3(0.80f, 1.60f, -1.20f));
            Ornament.Skin box = Ornament.Limb(stall, Curve.Radii(9, V(0.24f, 0.24f), V(0.34f, 0.32f), V(0.24f, 0.24f)), Vector3.up), front = (u, v, lift) => box(Mathf.Lerp(0.60f, 0.93f, v), u, lift);
            Tracery(Chest[Slot.Stone], front, 7, 0.02f, 0.98f, 0.022f);
            for (int b = 0; b < 7; b++)
            {
                if (b == 4) continue;
                float u = (b + 0.5f) / 7f;
                Vector3 outward = (front(u, 0.45f, 1f) - front(u, 0.45f, 0f)).normalized;
                Peering(Chest, Frame.Facing(front(u, 0.45f, 0f) - outward * 0.085f - Vector3.up * 0.13f, outward + Vector3.up * 0.1f, Vector3.up), new Vector3(1.10f, 1.30f, 1.30f), b * 3 + 1);
            }
            for (int s = -1; s <= 1; s += 2) Pinnacle(Chest, new Vector3(s * 1.00f - 0.06f, 1.62f, -1.16f), new Vector3(s * 0.22f, 1f, -0.18f), Vector3.back, 0.17f, s > 0 ? 0.70f : 0.95f, 4);
            Pinnacle(Chest, new Vector3(0.22f, 1.90f, -1.76f), new Vector3(0.03f, 1f, -0.14f), Vector3.back, 0.10f, 0.42f);
            Pinnacle(Chest, new Vector3(-0.28f, 1.90f, -1.80f), new Vector3(-0.05f, 1f, -0.14f), Vector3.back, 0.10f, 0.48f);
            var pipes = new (Vector3 foot, Vector3 top, float r)[]
            {
                (new Vector3(-0.54f, 1.62f, -1.40f), Vents[0], 0.135f),
                (new Vector3(0.44f, 1.62f, -1.40f), Vents[1], 0.135f),
                (new Vector3(-0.24f, 1.66f, -1.46f), Vents[2], 0.155f),
                (new Vector3(0.12f, 1.66f, -1.46f), Vents[3], 0.155f),
                (new Vector3(-0.04f, 1.56f, -1.72f), Vents[4], 0.140f),
                (new Vector3(-0.80f, 1.52f, -1.30f), new Vector3(-0.98f, 2.72f, -1.56f), 0.110f),
                (new Vector3(-0.38f, 1.54f, -1.66f), new Vector3(-0.46f, 2.86f, -1.96f), 0.110f),
                (new Vector3(0.32f, 1.54f, -1.64f), new Vector3(0.44f, 2.40f, -1.90f), 0.110f),
                (new Vector3(0.68f, 1.56f, -1.30f), new Vector3(0.92f, 2.30f, -1.62f), 0.105f)
            };
            foreach (var p in pipes) GothicCraft.OrganPipe(Chest, p.foot, p.top, p.r, new Vector3(p.top.x * 0.25f, 0f, -1f), rng);
            foreach (Vector3 vent in Vents) AddVent(Chest, vent, new Vector3(vent.x * 0.4f, 1.6f, -0.7f), 0.95f);
            foreach (int k in new[] { 0, 1, 2, 3, 4 })
            {
                Vector3 axis = pipes[k].top - pipes[k].foot;
                Moulding(Chest[Slot.Gilt], pipes[k].foot + axis * 0.80f, axis, pipes[k].r * 1.04f, 0.07f);
            }
            Chest[Slot.DarkMetal].Sweep(Curve.Through(7, new Vector3(-0.98f, 2.10f, -1.52f), new Vector3(-0.05f, 2.22f, -1.92f), new Vector3(0.88f, 2.02f, -1.50f)), Curve.Radii(7, V(0.05f, 0.035f), V(0.05f, 0.035f)), Vector3.up, 7, 0.8f);

            // What is left of the belfry, leaning over the right shoulder. The left one is a stump.
            Vector3 foot = new Vector3(0.80f, 2.02f, -0.62f);
            var tilt = new Vector3(-13f, 12f, -11f);
            Frame tower = Frame.At(foot, tilt);
            void Block(Vector3 at, Vector3 size, float taper) => Chest[Slot.Stone].Place(tower.Point(at), tilt).Box(Vector3.zero, size, taper);
            Block(new Vector3(0f, -0.05f, 0f), new Vector3(0.74f, 0.62f, 0.74f), 0.90f);
            Block(new Vector3(0f, 0.30f, 0f), new Vector3(0.78f, 0.09f, 0.78f), 0.92f);
            float[] posts = { 0.98f, 0.92f, 0.98f, 0.50f };
            for (int k = 0; k < 4; k++)
            {
                float x = (k & 1) == 0 ? -0.27f : 0.27f, z = (k & 2) == 0 ? 0.27f : -0.27f;
                Block(new Vector3(x, 0.30f + posts[k] * 0.5f, z), new Vector3(0.15f, posts[k], 0.15f), 0.86f);
                if (k < 3) Pinnacle(Chest, tower.Point(new Vector3(x, 0.30f + posts[k], z)), tower.Y, tower.Z, 0.15f, 0.56f - k * 0.08f, 3);
                // Corner buttresses down the base.
                Block(new Vector3(x * 1.42f, 0.02f, z * 1.42f), new Vector3(0.13f, 0.56f, 0.13f), 0.7f);
            }
            for (int side = 0; side < 3; side++)
            {
                float turn = side * 90f - 90f;
                var arch = new Vector3[13];
                for (int i = 0; i < 13; i++)
                {
                    Vector2 p = GothicCraft.ArchOutline(Mathf.Lerp(0.16f, 0.84f, i / 12f), 0.22f, 0.30f, 0.82f, 1.20f);
                    arch[i] = tower.Point(Frame.At(Vector3.zero, new Vector3(0f, turn, 0f)).Point(new Vector3(p.x, p.y, 0.27f)));
                }
                Chest[Slot.Stone].Sweep(arch, Curve.Radii(13, V(0.055f, 0.055f), V(0.055f, 0.055f)), Vector3.up, 6, 1f);
            }
            Block(new Vector3(-0.06f, 1.30f, 0.10f), new Vector3(0.66f, 0.10f, 0.50f), 0.85f);
            Chest[Slot.Stone].ResetPlace();
            Pinnacle(Chest, tower.Point(new Vector3(-0.10f, 1.34f, 0.12f)), tower.Direction(new Vector3(-0.16f, 1f, 0.04f)), tower.Z, 0.30f, 0.92f, 5);
            // A blind arcade round the base, and the ringer, who never left.
            for (int side = 0; side < 3; side++)
            {
                Frame wall = tower.Then(Frame.At(Vector3.zero, new Vector3(0f, side * 90f - 90f, 0f)));
                Tracery(Chest[Slot.Stone], (u, v, lift) => wall.Point(new Vector3(Mathf.Lerp(-0.27f, 0.27f, u), Mathf.Lerp(-0.30f, 0.24f, v), Mathf.Lerp(0.368f, 0.338f, v) + lift)), 3, 0.05f, 0.95f, 0.018f);
            }
            Frame ringer = tower.Then(Frame.At(new Vector3(0.05f, 0.42f, -0.10f), new Vector3(0f, 24f, 0f)));
            Veiled(Chest, Slot.OldBone, ringer.Then(Frame.At(new Vector3(0f, 0.16f, 0f), new Vector3(10f, 0f, 9f))), 1.35f, 0.32f, 9);
            Chest[Slot.Stone].ResetPlace();
            // A small bell still hangs in it.
            Chest[Slot.OldBrass].Place(tower.Point(new Vector3(0f, 0.68f, 0f)), new Vector3(-22f, 0f, 4f)).Lathe(12, false, V(0.17f, -0.02f), V(0.13f, 0.08f), V(0.10f, 0.24f), V(0.05f, 0.32f), V(0.02f, 0.40f));
            Chest[Slot.OldBrass].ResetPlace();
            Rubble(Chest, tower.Point(new Vector3(0.18f, 0.36f, -0.24f)), 0.12f, 0.13f, 5);
            GothicCraft.LancetWindow(Chest, tower.Point(new Vector3(0.40f, -0.02f, 0f)), tower.X, tower.Y, 0.11f, 0.24f, 0.035f);

            Vector3 stump = new Vector3(-0.74f, 2.06f, -0.66f);
            Chest[Slot.Stone].Place(stump, new Vector3(-10f, -14f, 13f)).Box(Vector3.zero, new Vector3(0.62f, 0.50f, 0.62f), 0.90f);
            for (int k = 0; k < 5; k++)
                Chest[Slot.Stone].Place(stump + new Vector3(rng.Signed() * 0.22f - 0.04f, 0.28f, rng.Signed() * 0.22f), new Vector3(rng.Signed() * 14f - 8f, rng.Next() * 90f, rng.Signed() * 14f + 12f)).Box(Vector3.zero, new Vector3(0.20f, rng.Range(0.20f, 0.58f), 0.18f), 0.6f);
            Chest[Slot.Stone].ResetPlace();
            GothicCraft.CandleCluster(Chest, stump + new Vector3(-0.12f, 0.26f, 0.22f), 0.62f, 6, rng, (tip, s) => AddFlame(Chest, tip, 0.32f * s, 0.068f * s));
            GothicCraft.CandleCluster(Chest, stump + new Vector3(0.24f, 0.22f, 0.30f), 0.48f, 4, rng, (tip, s) => AddFlame(Chest, tip, 0.32f * s, 0.068f * s));
            WaxLedge(Chest, stump + new Vector3(-0.02f, 0.25f, 0.29f), Vector3.right, Vector3.forward, 0.58f, 0.44f, 15, 5);
            GothicCraft.ChainLinks(Chest[Slot.DarkMetal], new[] { tower.Point(new Vector3(-0.30f, 1.10f, 0.26f)), new Vector3(0.02f, 2.44f, -0.52f), stump + new Vector3(0.20f, 0.20f, 0f) }, 0.070f);
        }

        /// <summary>A quarter of the neck, running along Z. The cords are longer than the bones so that it can stretch.</summary>
        void BuildNeck(int i)
        {
            Part part = Neck[i] = Add("Neck " + (i + 1), Chest, NeckBase + new Vector3(0f, 0.1f, 0.4f * i));
            float size = 1f - i * 0.05f;
            for (int k = 0; k < 2; k++) Vertebra(part, new Vector3((k - 0.5f) * 0.03f, 0f, 0.14f + k * 0.29f), new Vector3(90f, rng.Signed() * 5f, 0f), 0.185f * size, 0.20f);
            for (int c = 0; c < 5; c++)
            {
                float a = (c * 72f - 90f) * Mathf.Deg2Rad;
                Vector3 out_ = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * (0.150f * size);
                part[Slot.Flesh].Tube(Curve.Through(7, out_ * 1.1f + Vector3.back * 0.14f, out_ * 0.72f + Vector3.forward * 0.28f, out_ * 1.1f + Vector3.forward * 0.78f), Curve.Taper(7, 0.070f, 0.064f), 7, 0.25f, c + i * 7);
            }
            if (i == 1) Tatters(part, new Vector3(0.06f, -0.10f, 0.05f), new Vector3(-0.06f, -0.12f, 0.50f), Vector3.right, 0.95f, 3, 0.20f);
            if (i == 2) GothicCraft.ChainLinks(part[Slot.DarkMetal], new[] { new Vector3(-0.17f, 0.06f, 0.1f), new Vector3(-0.10f, -0.62f, 0.3f), new Vector3(0.16f, 0.04f, 0.42f) }, 0.055f);
            Rags(part, new Vector3(0f, -0.10f, 0.25f), 0.14f, 3, 0.8f);
        }

        /// <summary>A point on the front of the mask, in head space.</summary>
        static Vector3 OnMask(float x, float y, float lift)
        {
            float nx = x / 0.0735f, ny = (y - 0.118f) / 0.118f;
            var direction = new Vector3(nx, ny, Mathf.Sqrt(Mathf.Max(0.03f, 1f - nx * nx - ny * ny))).normalized;
            return FaceAt + Vector3.Scale(Weeping(direction, 0f, lift), FaceStretch);
        }

        /// <summary>How far the front edge of the cowl is broken back at this place on its arch, -1 at its left foot to 1 at its right.</summary>
        static float EdgeLoss(float s) => 0.34f * Mathf.Exp(-Mathf.Pow((s + 0.36f) / 0.15f, 2f)) + 0.12f * Mathf.Exp(-Mathf.Pow((s - 0.62f) / 0.08f, 2f)) + (Noise.Fbm(s * 7f + 9f, 3f, 5f, 3) - 0.5f) * 0.14f;

        static Vector3 CowlPoint(float u, float v, float lift)
        {
            float s = u * 2f - 1f, abs = Mathf.Abs(s), angle = s * Mathf.PI * 0.68f, open = Mathf.Lerp(0.36f, 1f, Mathf.Pow(v, 0.55f));
            float peak = Mathf.Pow(1f - abs, 1.7f) * Mathf.Lerp(0.02f, 0.36f, v), rib = Mathf.Pow(Mathf.Abs(Mathf.Sin(v * Mathf.PI * 4.5f)), 6f) * 0.045f;
            open *= 1f - 0.14f * Mathf.SmoothStep(0f, 1f, (v - 0.66f) / 0.34f);
            float r = open + (lift + (lift >= 0f ? rib : 0f)) / 0.7f;
            return new Vector3(Mathf.Sin(angle) * 0.66f * r, 0.98f + Mathf.Cos(angle) * 0.80f * r + peak - (1f - v) * 0.04f, Mathf.Lerp(-0.66f, Mathf.Lerp(1.12f, 0.46f, Mathf.Pow(abs, 1.5f)) - EdgeLoss(s), v));
        }

        void BuildCowl()
        {
            Vector3 middle = new Vector3(0f, 0.95f, 0.2f);
            Head[Slot.Stone].Surface(32, 14, false, (u, v) => CowlPoint(u, v, 0.03f + (Noise.Fbm(u * 9f, v * 6f, 2f, 3) - 0.5f) * 0.07f), middle, null, 2.2f, 1.4f);
            // The inside is lined in black cloth, so the face sits in the dark.
            Head[Slot.Shroud].Surface(20, 8, false, (u, v) => CowlPoint(u, v * 0.985f, -0.05f), new Vector3(0f, 6f, 0.2f), null, 2f, 2f);
            var rim = new Vector3[21];
            for (int i = 0; i < 21; i++) rim[i] = CowlPoint(i / 20f, 1f, 0f);
            Head[Slot.Stone].Sweep(rim, Curve.Radii(21, V(0.055f, 0.06f), V(0.070f, 0.085f), V(0.055f, 0.06f)), Vector3.forward, 6, 0.8f);
            for (int i = 0; i < 21; i++) rim[i] = CowlPoint(i / 20f, 0.84f, 0.06f);
            Head[Slot.Stone].Sweep(rim, Curve.Radii(21, V(0.045f, 0.04f), V(0.05f, 0.05f), V(0.045f, 0.04f)), Vector3.forward, 6, 0.8f);
            // Outside: a blind arcade all the way over, each arch pointing at whoever it is facing.
            Tracery(Head[Slot.Stone], (u, v, lift) => CowlPoint(u, v, 0.055f + lift), 9, 0.34f, 0.79f, 0.022f, 0.09f, 0.91f);
            Ornament.Band(Head[Slot.Gilt], (u, v, lift) => CowlPoint(u, v, 0.045f + lift), 0.905f, 0.017f, 0, null, 0.02f, 0.98f);
            Ornament.Script(Head[Slot.Gilt], (u, v, lift) => CowlPoint(u, v, 0.055f + lift), 40, 0.925f, 0.965f, 0.009f, 31, 0.05f, 0.95f);
            // Inside: vault ribs that are also the roof of a mouth, down to the teeth round its edge.
            for (int k = 0; k < 11; k++)
            {
                float u = Mathf.Lerp(0.10f, 0.90f, k / 10f);
                var rib = new Vector3[8];
                for (int i = 0; i < 8; i++) rib[i] = CowlPoint(u + Mathf.Sin(i * 0.9f + k) * 0.006f, Mathf.Lerp(0.22f, 0.96f, i / 7f), -0.062f);
                Head[Slot.OldBone].Sweep(rib, Curve.Radii(8, V(0.020f, 0.016f), V(0.034f, 0.026f), V(0.022f, 0.020f)), Vector3.up, 6, 1f);
            }
            foreach (float v in new[] { 0.52f, 0.74f })
            {
                var hoop = new Vector3[25];
                for (int i = 0; i < 25; i++) { float a = i / 24f * 10f; hoop[i] = CowlPoint(Mathf.Lerp(0.10f, 0.90f, i / 24f), v + Mathf.Abs(Mathf.Sin(a * Mathf.PI)) * 0.05f, -0.062f); }
                Head[Slot.OldBone].Tube(hoop, Curve.Taper(25, 0.022f, 0.022f), 5);
            }
            Vector3 heart = new Vector3(0f, 0.98f, 0f);
            for (int k = 0; k < 34; k++)
            {
                float u = Mathf.Lerp(0.09f, 0.91f, k / 33f), size = 0.05f + Noise.Value(k * 1.7f, 3f) * 0.085f;
                if (k % 9 == 5) continue;
                Vector3 root = CowlPoint(u, 0.975f, -0.035f), inward = new Vector3(heart.x - root.x, heart.y - root.y, 0f).normalized, crook = new Vector3(-inward.y, inward.x, 0f) * ((Noise.Value(k * 2.9f, 8f) - 0.5f) * 0.7f);
                Head[Slot.OldBone].Tube(new[] { root - inward * 0.02f, root + (inward + crook * 0.3f) * (size * 0.5f), root + (inward + crook + Vector3.back * 0.35f) * size }, new[] { 0.024f, 0.019f, 0.007f }, 6);
            }
            // Leaf hooks along the rim, thinning out where it is broken.
            for (int k = 0; k < 26; k++)
            {
                float u = Mathf.Lerp(0.06f, 0.94f, k / 25f), side = u < 0.5f ? 1f : -1f;
                if (EdgeLoss(u * 2f - 1f) > 0.20f) continue;
                Vector3 root = CowlPoint(u, 0.985f, 0.045f), along = (CowlPoint(u + side * 0.02f, 0.985f, 0.045f) - root).normalized;
                Vector3 outward = Vector3.Cross(along, Vector3.forward).normalized;
                if (Vector3.Dot(outward, root - heart) < 0f) outward = -outward;
                Hook(Head[Slot.Stone], root, (outward + Vector3.forward * 0.25f).normalized, along, 0.13f);
            }
            // A roof ridge of broken pinnacles.
            for (int k = 0; k < 5; k++)
            {
                Vector3 at = CowlPoint(0.5f, 0.26f + k * 0.17f, 0.02f);
                float tall = k == 1 || k == 4 ? 0.12f : 0.34f - k * 0.03f;
                Pinnacle(Head, at, new Vector3(rng.Signed() * 0.15f, 1f, -0.30f - k * 0.05f), Vector3.forward, 0.15f, Mathf.Max(0.30f, tall * 1.35f), 3, tall < 0.2f);
            }
            Head[Slot.Stone].ResetPlace();
            WeepingFace(Head, Slot.Stone, CowlPoint(0.80f, 0.56f, -0.09f), new Vector3(-6f, 82f, -18f), new Vector3(1.4f, 1.8f, 1.7f), 1f, 16, 14);
            WeepingFace(Head, Slot.Stone, CowlPoint(0.22f, 0.48f, -0.09f), new Vector3(-8f, -78f, 24f), new Vector3(1.5f, 1.9f, 1.8f), 0.6f, 16, 14);

            // Shroud hanging out of the cowl on both sides and trailing far below the chin, with a torn veil over one eye.
            Tatters(Head, new Vector3(-0.60f, 0.70f, -0.20f), new Vector3(-0.60f, 0.66f, 0.40f), Vector3.left, 1.35f, 5, 0.34f);
            Tatters(Head, new Vector3(0.60f, 0.70f, -0.20f), new Vector3(0.60f, 0.66f, 0.36f), Vector3.right, 0.95f, 4, 0.32f);
            Tatters(Head, new Vector3(-0.52f, 1.42f, 0.62f), new Vector3(-0.22f, 1.80f, 0.98f), Vector3.forward, 1.25f, 3, 0.20f);
            Tatters(Head, new Vector3(0.30f, 1.74f, 0.96f), new Vector3(0.56f, 1.34f, 0.60f), Vector3.forward, 0.62f, 3, 0.15f);
            GothicCraft.ChainLinks(Head[Slot.DarkMetal], new[] { new Vector3(0.60f, 0.72f, 0.34f), new Vector3(0.54f, 0.20f, 0.36f), new Vector3(0.55f, -0.32f, 0.32f) }, 0.050f);

            // The throat is bare: a harp of cords from the jaw to the neck, with the heat coming up between them.
            for (int k = 0; k < 9; k++)
            {
                float x = (k - 4) * 0.040f, slack = 0.05f * Mathf.Sin(k * 2.3f);
                Head[Slot.Flesh].Tube(Curve.Through(12, new Vector3(x * 1.1f, 0.44f, 0.36f - x * x * 4f), new Vector3(x * 1.25f, 0.20f + slack, 0.24f - x * x * 3f), new Vector3(x, 0.26f + slack, -0.04f), new Vector3(x * 0.7f, 0.82f, -0.44f)), Curve.Taper(12, 0.019f + k % 3 * 0.005f, 0.034f), 6, 0.2f, k);
            }
            // Under the chin the skin has split into a second mouth, wet to the edge, with the fire in the bottom of it.
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3[] lip = Curve.Through(12, new Vector3(s * 0.24f, 0.52f, 0.30f), new Vector3(s * 0.23f, 0.30f, 0.36f), new Vector3(s * 0.15f, 0.08f, 0.33f), new Vector3(s * 0.02f, -0.06f, 0.24f));
                Head[Slot.Flesh].Sweep(lip, Curve.Radii(12, V(0.040f, 0.050f), V(0.058f, 0.066f), V(0.050f, 0.060f), V(0.026f, 0.030f)), Vector3.right, 9, 1f);
                Head[Slot.Flesh].Surface(10, 12, false, (u, v) =>
                {
                    Vector3 edge = Curve.At(lip, v), back = new Vector3(edge.x * 0.45f, edge.y + 0.05f, 0.06f);
                    float swell = Mathf.Sin(u * Mathf.PI), wrinkle = Mathf.Abs(Mathf.Sin(v * 17f + u * 3f)) * 0.016f;
                    return Vector3.Lerp(edge, back, u) + new Vector3(s * (0.085f * swell + wrinkle), -0.05f * swell, 0f);
                }, new Vector3(0f, 0.28f, 0.20f), null, 1f, 1f);
                for (int t = 0; t < 8; t++)
                {
                    Vector3 root = Curve.At(lip, 0.14f + t * 0.095f);
                    float size = 0.045f + Noise.Value(t * 2.3f, s * 3f + 5f) * 0.05f;
                    Head[Slot.OldBone].Tube(new[] { root + new Vector3(-s * 0.02f, 0f, 0.015f), root + new Vector3(-s * (0.03f + size * 0.6f), -0.004f, 0.030f), root + new Vector3(-s * (0.03f + size), -0.016f, 0.012f) }, new[] { 0.015f, 0.011f, 0.003f }, 5);
                }
            }
            // Spit that never falls.
            for (int k = 0; k < 4; k++)
            {
                Vector3 from = new Vector3((k - 1.5f) * 0.05f, -0.04f + Mathf.Abs(k - 1.5f) * 0.03f, 0.26f);
                float fall = 0.18f + k * 7 % 4 * 0.10f;
                Head[Slot.Flesh].Tube(new[] { from, from + Vector3.down * fall * 0.6f, from + Vector3.down * fall * 0.92f, from + Vector3.down * fall }, new[] { 0.012f, 0.004f, 0.010f, 0.002f }, 5);
            }
            Throat[Slot.Furnace].Blob(new Vector3(0f, 0.20f, 0.17f), new Vector3(0.13f, 0.20f, 0.07f), 0.35f, 9, 8, 12);
            for (int k = 0; k < 3; k++)
                Throat[Slot.Furnace].Tube(Curve.Through(9, new Vector3((k - 1) * 0.07f, 0.48f, 0.27f), new Vector3((k - 1) * 0.08f, 0.29f, 0.17f), new Vector3((k - 1) * 0.05f, 0.42f, -0.10f)), new[] { 0.004f, 0.022f, 0.034f, 0.030f, 0.036f, 0.028f, 0.026f, 0.016f, 0.004f }, 7, 0.4f, k);
            Throat[Slot.Furnace].Blob(new Vector3(0f, 0.90f, 0.00f), new Vector3(0.20f, 0.40f, 0.09f), 0.35f, 6, 9, 14);
        }

        /// <summary>What the mask is for: it hides a choir of smaller faces, all with their mouths open.</summary>
        void BuildInside()
        {
            Head[Slot.Flesh].Surface(26, 8, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, r = Mathf.Lerp(0.02f, 1f, v), fold = (Noise.Fbm(Mathf.Cos(a) * 2f + 4f, r * 5f, Mathf.Sin(a) * 2f + 4f, 3) - 0.5f) * 0.16f;
                return new Vector3(Mathf.Cos(a) * r * 0.33f, 1.02f + Mathf.Sin(a) * r * 0.62f, -0.12f + r * r * 0.16f + fold * 0.6f);
            }, new Vector3(0f, 1f, 5f), null, 3f, 2f);
            var choir = new (Vector3 at, Vector3 turn, float size, float open)[]
            {
                (new Vector3(-0.03f, 0.74f, 0.17f), new Vector3(-4f, 3f, 7f), 2.1f, 1f),
                (new Vector3(-0.155f, 0.96f, 0.10f), new Vector3(-8f, -16f, 16f), 1.8f, 1f),
                (new Vector3(0.150f, 0.92f, 0.10f), new Vector3(-6f, 14f, -12f), 1.9f, 0.9f),
                (new Vector3(-0.02f, 1.17f, 0.12f), new Vector3(-14f, -4f, -5f), 1.8f, 1f),
                (new Vector3(-0.115f, 0.60f, 0.09f), new Vector3(6f, -14f, 24f), 1.3f, 1f),
                (new Vector3(0.115f, 0.58f, 0.09f), new Vector3(6f, 14f, -22f), 1.3f, 1f),
                (new Vector3(-0.11f, 1.54f, 0.08f), new Vector3(-10f, -10f, 160f), 1.2f, 0.7f)
            };
            foreach (var one in choir) WeepingFace(Head, Slot.OldBone, one.at, one.turn, new Vector3(0.92f, 1.12f, 1.05f) * one.size, one.open, 14, 12);
            for (int i = 0; i < 9; i++)
            {
                float a = i * 0.698f + 0.2f;
                Head[Slot.Flesh].Tube(Curve.Through(7, new Vector3(Mathf.Cos(a) * 0.29f, 1.02f + Mathf.Sin(a) * 0.55f, 0.06f), new Vector3(Mathf.Cos(a + 0.2f) * 0.21f, 1.0f + Mathf.Sin(a + 0.2f) * 0.42f, 0.15f), new Vector3(Mathf.Cos(a + 0.5f) * 0.10f, 0.98f + Mathf.Sin(a + 0.5f) * 0.26f, 0.12f)), Curve.Taper(7, 0.034f, 0.014f), 6, 0.2f, i);
            }
        }

        void BuildMask()
        {
            Vector3 s = FaceStretch;
            Vector3 InHead(Part part) => maskMount.RestPosition + part.RestPosition;
            float Seam(float y) => 0.0040f * Mathf.Sin(y * 70f) + (Noise.Value(y * 160f, 3f) - 0.5f) * 0.0050f;
            float Lip(float x) => Face.MouthHeight - x * x * 26f + 0.002f;
            // A shard has dropped out of the brow.
            bool Gone(float x, float y)
            {
                float dx = (x - 0.029f) / 0.0165f, dy = (y - 0.168f) / 0.0195f, a = Mathf.Atan2(dy, dx);
                return dx * dx + dy * dy < 0.72f + 0.42f * Mathf.Abs(Mathf.Sin(a * 2.5f + 0.6f));
            }
            for (int k = 0; k < 3; k++)
            {
                Part part = k == 0 ? maskLeft : k == 1 ? maskRight : Jaw;
                Vector3 at = FaceAt - InHead(part);
                int which = k;
                bool Keep(Vector3 p)
                {
                    float x = p.x / s.x, y = p.y / s.y;
                    if (p.z < 0.004f * s.z || y < 0.004f || Gone(x, y)) return false;
                    bool low = y < Lip(x);
                    return which == 2 ? low : !low && x < Seam(y) == (which == 0);
                }
                WeepingFace(part, Slot.OldBone, at, Vector3.zero, s, 0f, 48, 42, Keep);
                // What is left of the glaze, paler and smoother than the bone. Where it has flaked it dips under, so its edge is clean.
                float Glaze(Vector3 d) { Vector3 p = Weeping(d, 0f, 0f); return Noise.Fbm(p.x * 40f + 9f, p.y * 40f + 4f, 2f, 3) - (p.x < 0f ? 0.36f : 0.43f) - Mathf.Abs(p.y - 0.13f) * 0.6f - 0.5f * Mathf.Clamp01(2.3f - EyeHole(p.x, p.y)) - 0.5f * Mathf.Clamp01(2.0f - MouthHole(p.x, p.y, 0f)); }
                part[Slot.Bone].Place(at).Surface(40, 34, false, (u, v) =>
                {
                    Vector3 d = Face.Direction(Mathf.Lerp(0.10f, 0.90f, v <= 0f || v >= 1f ? 0.5f : u), v);
                    return Vector3.Scale(Weeping(d, 0f, Mathf.Clamp(Glaze(d) * 0.05f, -0.0030f, 0.0013f)), s);
                }, new Vector3(0f, 0.118f * s.y, 0f), p =>
                {
                    float x = p.x / s.x, y = p.y / s.y;
                    return Keep(p) && EyeHole(x, y) > 1.30f && MouthHole(x, y, 0f) > 1.35f && Noise.Fbm(x * 40f + 9f, y * 40f + 4f, 2f, 3) - (x < 0f ? 0.36f : 0.43f) - Mathf.Abs(y - 0.13f) * 0.6f > -0.05f;
                });
                part[Slot.Bone].ResetPlace();
                part[Slot.Shroud].Place(at).Surface(20, 18, false, (u, v) => Vector3.Scale(Weeping(Face.Direction(Mathf.Lerp(0.12f, 0.88f, u), Mathf.Clamp(v, 0.01f, 0.99f)), 0f, -0.0065f), s), new Vector3(0f, 0.118f * s.y, 4f), Keep);
                part[Slot.Shroud].ResetPlace();
            }

            void Line(Part part, Slot slot, float thick, float thin, float lift, params Vector2[] way)
            {
                var keys = new Vector3[way.Length];
                for (int i = 0; i < way.Length; i++) keys[i] = OnMask(way[i].x, way[i].y, lift) - InHead(part);
                int count = way.Length * 4;
                part[slot].Tube(Curve.Through(count, keys), Curve.Taper(count, thick, thin), 5);
            }
            Line(maskLeft, Slot.Pupil, 0.010f, 0.003f, -0.0008f, V(-0.036f, 0.121f), V(-0.031f, 0.143f), V(-0.041f, 0.160f), V(-0.030f, 0.184f), V(-0.035f, 0.205f));
            Line(maskLeft, Slot.Pupil, 0.006f, 0.002f, -0.0006f, V(-0.041f, 0.160f), V(-0.052f, 0.166f), V(-0.058f, 0.158f));
            Line(maskLeft, Slot.Pupil, 0.007f, 0.002f, -0.0006f, V(-0.046f, 0.098f), V(-0.050f, 0.082f), V(-0.041f, 0.070f), V(-0.045f, 0.056f));
            Line(maskRight, Slot.Pupil, 0.010f, 0.003f, -0.0008f, V(0.030f, 0.152f), V(0.022f, 0.138f), V(0.027f, 0.122f));
            Line(maskRight, Slot.Pupil, 0.008f, 0.002f, -0.0006f, V(0.044f, 0.170f), V(0.054f, 0.150f), V(0.052f, 0.128f), V(0.061f, 0.112f));
            Line(maskRight, Slot.Pupil, 0.006f, 0.002f, -0.0006f, V(0.010f, 0.078f), V(0.022f, 0.074f), V(0.028f, 0.060f));
            Line(Jaw, Slot.Pupil, 0.008f, 0.003f, -0.0006f, V(0.006f, 0.036f), V(0.013f, 0.026f), V(0.008f, 0.012f));

            // Black tears that have run for a very long time, over the cheeks, past the mouth and off the chin.
            for (int side = -1; side <= 1; side += 2)
            {
                Part door = side < 0 ? maskLeft : maskRight;
                Line(door, Slot.Pupil, 0.013f, 0.009f, 0.0010f, V(side * 0.0290f, 0.099f), V(side * 0.0300f, 0.092f), V(side * 0.0272f, 0.078f), V(side * 0.0285f, 0.062f), V(side * 0.0262f, 0.046f), V(side * 0.0270f, 0.034f));
                for (int k = 0; k < 2; k++)
                {
                    float x = side * (0.0255f + k * 0.0095f), sway = (Noise.Value(k * 3.1f, side + 6f) - 0.5f) * 0.009f, end = 0.050f + Noise.Value(k * 5.3f, side + 2f) * 0.030f;
                    Line(door, Slot.Pupil, 0.0060f, 0.0022f, 0.0010f, V(x, 0.097f), V(x + sway, 0.088f), V(x - sway * 0.5f, 0.078f), V(x + sway, end - 0.012f));
                }
                if (side < 0) Line(door, Slot.Pupil, 0.010f, 0.003f, 0.0009f, V(-0.0225f, 0.100f), V(-0.0215f, 0.094f), V(-0.0235f, 0.080f), V(-0.0225f, 0.071f));
                Line(door, Slot.Pupil, 0.009f, 0.003f, 0.0009f, V(side * 0.0400f, 0.097f), V(side * 0.0425f, 0.090f), V(side * 0.0405f, 0.076f), V(side * 0.0430f, side < 0 ? 0.050f : 0.066f));
                Line(Jaw, Slot.Pupil, 0.010f, 0.009f, 0.0008f, V(side * 0.0268f, 0.026f), V(side * 0.0255f, 0.017f), V(side * 0.022f, 0.008f));
                Vector3 chin = OnMask(side * 0.022f, 0.008f, 0f) - InHead(Jaw);
                float fall = side < 0 ? 0.62f : 0.34f;
                Jaw[Slot.Pupil].Tube(Curve.Through(7, chin, chin + new Vector3(0.01f, -fall * 0.5f, 0.01f), chin + new Vector3(-0.01f, -fall, 0f)), new[] { 0.011f, 0.007f, 0.005f, 0.004f, 0.005f, 0.009f, 0.003f }, 5);
                // Teeth down the inside of each half, a crowded outer row and needles behind: the whole face is a mouth.
                for (int row = 0; row < 2; row++)
                    for (int t = 0; t < 19; t++)
                    {
                        float y = 0.054f + t * 0.0078f, crook = rng.Signed(), size = row == 0 ? rng.Range(0.040f, 0.068f) : rng.Range(0.060f, 0.105f);
                        if (row == 0 && (t + side * 3 + 20) % 11 == 4) continue;
                        Vector3 root = FaceAt + Vector3.Scale(new Vector3(side * (0.010f + row * 0.004f), y, 0.068f - row * 0.013f - Mathf.Pow((y - 0.10f) / 0.13f, 2f) * 0.034f), s) - InHead(door);
                        Vector2 thick = row == 0 ? V(0.0135f, 0.0200f) : V(0.0090f, 0.0100f);
                        door[Slot.OldBone].Sweep(new[] { root + new Vector3(side * 0.04f, 0f, 0f), root, root + new Vector3(-side * size * 0.6f, crook * 0.006f, -0.006f), root + new Vector3(-side * size, crook * 0.016f, -0.020f) }, new[] { thick, thick * 1.1f, thick * (row == 0 ? 0.95f : 0.65f), thick * (row == 0 ? 0.45f : 0.12f) }, Vector3.forward, 5, 3f);
                    }
                door[Slot.Flesh].Tube(Curve.Through(9, FaceAt + Vector3.Scale(new Vector3(side * 0.020f, 0.056f, 0.058f), s) - InHead(door), FaceAt + Vector3.Scale(new Vector3(side * 0.021f, 0.12f, 0.066f), s) - InHead(door), FaceAt + Vector3.Scale(new Vector3(side * 0.018f, 0.196f, 0.042f), s) - InHead(door)), Curve.Taper(9, 0.036f, 0.026f), 7, 0.3f, side + 4);
                // Iron wires hanging the mask inside the cowl.
                Head[Slot.DarkMetal].Tube(new[] { new Vector3(side * 0.38f, 1.56f, 0.30f), new Vector3(side * 0.30f, 1.32f, 0.24f), new Vector3(side * 0.24f, 1.14f, 0.26f) }, new[] { 0.010f, 0.010f, 0.010f }, 4);
            }
            // The proper mouth has far too many teeth for its size.
            for (int row = 0; row < 2; row++)
                for (int t = 0; t < 13; t++)
                {
                    float x = (t - 6 + rng.Signed() * 0.25f) * 0.0041f, size = rng.Range(0.036f, 0.078f), fat = rng.Range(0.75f, 1.2f);
                    if (t == 4 + row * 5) continue;
                    Part part = row == 0 ? Jaw : x < 0f ? maskLeft : maskRight;
                    Vector3 root = FaceAt + Vector3.Scale(new Vector3(x, row == 0 ? 0.031f : 0.0545f - x * x * 20f, 0.079f - x * x * 24f - row * 0.004f), s) - InHead(part), way = row == 0 ? Vector3.up : Vector3.down;
                    part[Slot.OldBone].Sweep(new[] { root, root + way * size * 0.55f, root + way * size + new Vector3(rng.Signed() * 0.007f, 0f, -0.008f) }, new[] { V(0.0105f, 0.009f) * fat, V(0.0112f, 0.008f) * fat, V(0.0050f, 0.003f) * fat }, Vector3.right, 5, 3f);
                }
            Crazing(Seam, Lip, Gone);
            // Fingers over the lower lid of the bigger hole. Someone small is behind it, holding on.
            for (int k = 0; k < 4; k++)
            {
                float x = -0.0415f + k * 0.0058f, dip = 0.0965f - k * 0.0014f - (k == 3 ? 0.001f : 0f);
                Vector3 edge = OnMask(x, dip - 0.004f, 0.0050f) - InHead(maskLeft), over = OnMask(x + 0.0004f, dip - 0.013f - k % 2 * 0.002f, 0.0042f) - InHead(maskLeft), end = OnMask(x + 0.0006f, dip - 0.024f - (k == 1 || k == 2 ? 0.006f : 0f), 0.0016f) - InHead(maskLeft);
                maskLeft[Slot.OldBone].Tube(Curve.Through(9, edge + new Vector3(0.01f, 0.05f, -0.10f), edge + new Vector3(0f, 0.012f, 0.004f), over, end), new[] { 0.012f, 0.012f, 0.013f, 0.0150f, 0.0112f, 0.0108f, 0.0130f, 0.0095f, 0.004f }, 7);
            }
            // One living eye, wide open, behind the missing shard.
            Vector3 eye = FaceAt + Vector3.Scale(new Vector3(0.027f, 0.1665f, 0.052f), s), look = new Vector3(0.10f, -0.16f, 1f).normalized;
            Head[Slot.Flesh].Blob(eye + new Vector3(-0.01f, -0.03f, -0.075f), new Vector3(0.092f, 0.095f, 0.100f), 0.2f, 3, 7, 10);
            Head[Slot.EyeWhite].Blob(eye, Vector3.one * 0.066f, 0f, 0, 12, 18);
            Head[Slot.Iris].Place(eye + look * 0.0575f, Frame.Facing(Vector3.zero, look, Vector3.up).Euler).Blob(Vector3.zero, new Vector3(0.031f, 0.031f, 0.012f), 0f, 0, 6, 14);
            Head[Slot.Pupil].Place(eye + look * 0.0665f, Frame.Facing(Vector3.zero, look, Vector3.up).Euler).Blob(Vector3.zero, new Vector3(0.021f, 0.021f, 0.005f), 0f, 0, 5, 12);
            for (int lid = -1; lid <= 1; lid += 2)
                Head[Slot.Flesh].Tube(Curve.Through(8, eye + new Vector3(-0.074f, 0.004f, 0.012f), eye + new Vector3(0f, lid * 0.050f, 0.056f), eye + new Vector3(0.074f, -0.006f, 0.012f)), new[] { 0.014f, 0.020f, 0.024f, 0.026f, 0.026f, 0.024f, 0.020f, 0.014f }, 7);
            Head[Slot.Iris].ResetPlace();
            Head[Slot.Pupil].ResetPlace();
        }

        /// <summary>A net of hairline cracks in the glaze, finer than the breaks and left out where the mask is.</summary>
        void Crazing(Func<float, float> seam, Func<float, float> lip, Func<float, float, bool> gone)
        {
            const float step = 0.0155f;
            Vector2 Knot(int i, int j) => V((i + (j & 1) * 0.5f) * step + (Noise.Value(i * 3.7f + 50f, j * 2.9f) - 0.5f) * step * 0.9f, 0.012f + j * step * 0.86f + (Noise.Value(i * 2.3f + 90f, j * 4.1f) - 0.5f) * step * 0.9f);
            Part Side(Vector2 p) => p.y < lip(p.x) ? Jaw : p.x < seam(p.y) ? maskLeft : maskRight;
            bool Bare(Vector2 p) => Mathf.Pow(p.x / 0.066f, 2f) + Mathf.Pow((p.y - 0.118f) / 0.106f, 2f) > 1f || EyeHole(p.x, p.y) < 1.6f || MouthHole(p.x, p.y, 0f) < 1.7f || gone(p.x, p.y);
            for (int j = 0; j < 16; j++)
                for (int i = -5; i <= 5; i++)
                    for (int way = 0; way < 3; way++)
                    {
                        Vector2 a = Knot(i, j), b = way == 0 ? Knot(i + 1, j) : Knot(i + (j & 1) - (way == 1 ? 0 : 1), j + 1), middle = (a + b) * 0.5f + V(b.y - a.y, a.x - b.x) * ((Noise.Value(i * 5.1f + 30f, j * 3.3f + way) - 0.5f) * 0.4f);
                        if (Noise.Value(i * 7.7f + 60f, j * 6.1f + way * 2.7f) < 0.36f || Bare(a) || Bare(b) || Bare(middle)) continue;
                        Part part = Side(middle);
                        if (Side(a) != part || Side(b) != part) continue;
                        Vector3 On(Vector2 p) => OnMask(p.x, p.y, 0.0013f) - (maskMount.RestPosition + part.RestPosition);
                        part[Slot.Pupil].Tube(new[] { On(a), On(middle), On(b) }, new[] { 0.0016f, 0.0024f, 0.0014f }, 3);
                    }
        }

        void BuildLeg(int i)
        {
            float s = i == 0 ? 1f : -1f;
            Part thigh = Thighs[i] = Add(i == 0 ? "Right thigh" : "Left thigh", Hips, new Vector3(s * 0.62f, -0.10f, 0f));
            Pier(thigh[Slot.Stone], new Vector3(0f, 0.06f, 0f), new Vector3(0f, -0.56f, 0f), 0.275f, 0.245f, 7, 11 + i * 5, 8);
            Gallery(thigh, new Vector3(0f, -0.60f, 0f), new Vector3(0f, -1.12f, 0f), 0.235f, 0.215f, 6, 6, 0f, 3 + i * 7);
            Pier(thigh[Slot.Stone], new Vector3(0f, -1.14f, 0f), new Vector3(0f, -LegLength + 0.12f, 0f), 0.220f, 0.180f, 7, 14 + i * 5, 7);
            foreach (float y in new[] { -0.58f, -1.14f }) Moulding(thigh[Slot.Stone], new Vector3(0f, y, 0f), Vector3.up, 0.245f, 0.10f);
            Moulding(thigh[Slot.OldBrass], new Vector3(0f, -0.10f, 0f), Vector3.up, 0.275f, 0.07f);
            for (int k = 0; k < 2; k++)
                thigh[Slot.Flesh].Tube(Curve.Through(9, new Vector3(-s * 0.16f + k * s * 0.30f, 0f, -0.18f), new Vector3(-s * 0.10f + k * s * 0.18f, -0.9f, -0.27f), new Vector3(-s * 0.06f + k * s * 0.10f, -LegLength - 0.06f, -0.18f)), Curve.Taper(9, 0.075f, 0.045f), 7, 0.3f, k + i * 3);

            Part shin = Shins[i] = Add(i == 0 ? "Right shin" : "Left shin", thigh, new Vector3(0f, -LegLength, 0f));
            // The knee is a capital, worn round, with a face where the leaves were.
            shin[Slot.Stone].Blob(Vector3.zero, new Vector3(0.25f, 0.24f, 0.25f), 0.12f, 6 + i, 8, 14);
            shin[Slot.Stone].Sweep(new[] { new Vector3(0f, 0.30f, 0.17f), new Vector3(0f, 0.10f, 0.27f), new Vector3(0f, -0.26f, 0.19f) }, new[] { V(0.05f, 0.04f), V(0.21f, 0.10f), V(0.08f, 0.06f) }, Vector3.right, 9, 0.7f);
            WeepingFace(shin, Slot.Stone, new Vector3(0f, -0.13f, 0.16f), new Vector3(-8f, s * 6f, i == 0 ? 8f : -174f), new Vector3(1.5f, 1.7f, 2.0f), 1f, 18, 16);
            // Barley-sugar shafts below the knee, then a ring of skulls where it thickens again.
            Pier(shin[Slot.Stone], new Vector3(0f, -0.10f, 0f), new Vector3(0f, -1.16f, 0f), 0.165f, 0.170f, 6, 31 + i * 5, 10);
            Vector3[] shaft = Curve.Through(6, new Vector3(0f, -0.30f, 0f), new Vector3(0f, -1.08f, 0f));
            Ornament.Skin skin = Ornament.Limb(shaft, Curve.Radii(6, V(0.150f, 0.150f), V(0.158f, 0.158f)), Vector3.right);
            Ornament.Twist(shin[Slot.Stone], skin, 4, s * 0.8f, 0f, 1f, 0.026f);
            Moulding(shin[Slot.Stone], new Vector3(0f, -1.13f, 0f), Vector3.up, 0.195f, 0.09f);
            shin[Slot.Stone].Tube(new[] { new Vector3(0f, -1.14f, 0f), new Vector3(0f, -1.46f, 0f) }, new[] { 0.150f, 0.165f }, 12);
            Ornament.Skin drum = Ornament.Limb(new[] { new Vector3(0f, -1.16f, 0f), new Vector3(0f, -1.30f, 0f), new Vector3(0f, -1.44f, 0f) }, new[] { V(0.160f, 0.160f), V(0.165f, 0.165f), V(0.170f, 0.170f) }, Vector3.forward);
            OssuaryBand(shin, drum, 0.46f, 6, 0.215f, Vector3.up, 21 + i, 0f, 1f);
            Pier(shin[Slot.Stone], new Vector3(0f, -1.46f, 0f), new Vector3(0f, -LegLength - 0.04f, 0f), 0.205f, 0.225f, 8, 33 + i * 5, 5);
            shin[Slot.OldBone].Tube(Curve.Through(10, new Vector3(s * 0.10f, -0.10f, -0.16f), new Vector3(s * 0.20f, -0.85f, -0.20f), new Vector3(s * 0.12f, -LegLength + 0.05f, -0.14f)), Curve.Taper(10, 0.062f, 0.050f), 8);
            Moulding(shin[Slot.OldBrass], new Vector3(0f, -1.47f, 0f), Vector3.up, 0.215f, 0.08f);
            Tatters(shin, new Vector3(-0.18f, -0.10f, -0.16f), new Vector3(0.18f, -0.10f, -0.18f), Vector3.back, 0.9f, 3, 0.20f);
            if (i == 1) GothicCraft.ChainLinks(shin[Slot.DarkMetal], new[] { new Vector3(0.24f, -1.10f, 0f), new Vector3(0f, -1.18f, 0.27f), new Vector3(-0.26f, -1.10f, 0f), new Vector3(-0.30f, -1.60f, -0.18f) }, 0.055f);

            Part foot = Feet[i] = Add(i == 0 ? "Right foot" : "Left foot", shin, new Vector3(0f, -LegLength, 0f));
            foot[Slot.Stone].Box(new Vector3(0f, -0.26f, -0.02f), new Vector3(0.62f, 0.28f, 0.66f), 0.82f);
            foot[Slot.Stone].Box(new Vector3(0f, -0.08f, -0.02f), new Vector3(0.48f, 0.12f, 0.50f), 0.88f);
            Moulding(foot[Slot.Stone], new Vector3(0f, 0.01f, 0f), Vector3.up, 0.225f, 0.09f);
            for (int k = 0; k < 4; k++)
            {
                // Someone was built into the plinth on every side.
                float side = k * 90f * Mathf.Deg2Rad + 0.785f;
                var out_ = new Vector3(Mathf.Sin(side), 0f, Mathf.Cos(side));
                Ossuary(foot, Frame.Facing(new Vector3(0f, -0.20f, -0.02f) + out_ * 0.335f, out_ + Vector3.up * 0.25f, Vector3.up), 0.22f, 71 + k + i * 4);
            }
            for (int t = 0; t < 4; t++)
            {
                float turn = (t < 3 ? (t - 1) * 24f : 180f) * Mathf.Deg2Rad, reach = t == 3 ? 0.55f : t == 1 ? 1.08f : 0.94f;
                var way = new Vector3(Mathf.Sin(turn), 0f, Mathf.Cos(turn));
                foot[Slot.Stone].Sweep(Curve.Through(10, new Vector3(0f, -0.16f, 0f) + way * 0.20f, new Vector3(0f, -0.10f, 0f) + way * reach * 0.52f, new Vector3(0f, -0.29f, 0f) + way * reach * 0.82f, new Vector3(0f, -0.375f, 0f) + way * reach),
                    Curve.Radii(10, V(0.13f, 0.14f), V(0.115f, 0.115f), V(0.095f, 0.09f), V(0.02f, 0.02f)), Vector3.Cross(Vector3.up, way), 9, 0.7f);
                // A bone nail over each stone toe, and a swollen knuckle behind it.
                foot[Slot.Stone].Blob(new Vector3(0f, -0.13f, 0f) + way * reach * 0.52f, new Vector3(0.135f, 0.115f, 0.135f), 0.16f, t + i * 5, 6, 9);
                foot[Slot.OldBone].Sweep(Curve.Through(6, new Vector3(0f, -0.235f, 0f) + way * reach * 0.74f, new Vector3(0f, -0.275f, 0f) + way * reach * 0.94f, new Vector3(0f, -0.385f, 0f) + way * reach * 1.09f),
                    Curve.Radii(6, V(0.062f, 0.024f), V(0.052f, 0.030f), V(0.006f, 0.006f)), Vector3.Cross(Vector3.up, way), 7, 1f);
            }
        }

        void BuildArm(Part upper, Part fore, float s)
        {
            // Shoulders: small broken vaults, high and narrow, with pinnacles.
            upper[Slot.Stone].Blob(new Vector3(s * 0.02f, 0.04f, 0f), new Vector3(0.34f, 0.34f, 0.38f), 0.18f, 15 + (int)s, 10, 16);
            for (int k = -1; k <= 1; k++)
                upper[Slot.Stone].Sweep(Curve.Through(9, new Vector3(-s * 0.10f, 0.36f, k * 0.15f), new Vector3(s * 0.26f, 0.30f, k * 0.22f), new Vector3(s * 0.40f, -0.06f, k * 0.27f), new Vector3(s * 0.34f, -0.46f, k * 0.24f)), Curve.Radii(9, V(0.055f, 0.06f), V(0.065f, 0.07f), V(0.02f, 0.02f)), Vector3.forward, 7, 0.8f);
            for (int k = 0; k < 3; k++)
                Pinnacle(upper, new Vector3(s * (0.10f + k * 0.13f), 0.32f - k * 0.08f, 0.10f - k * 0.13f), new Vector3(s * (0.20f + k * 0.20f), 1f, 0.05f), Vector3.forward, 0.14f, 0.52f - k * 0.07f, 3, s > 0f && k == 1);
            // A canopy with a face under it, looking down at whoever the arm is meant for.
            WeepingFace(upper, Slot.OldBone, new Vector3(s * 0.06f, -0.26f, 0.13f), new Vector3(6f, s * 14f, s * 12f), new Vector3(1.75f, 2.1f, 2.2f), s > 0f ? 1f : 0.35f, 19, 17);
            for (int k = 0; k < 5; k++)
            {
                float a = (k - 2f) * 0.62f;
                Hook(upper[Slot.Stone], new Vector3(s * 0.04f + Mathf.Sin(a) * 0.30f, 0.05f + Mathf.Cos(a) * 0.28f, 0.24f), new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0.7f).normalized, new Vector3(-Mathf.Cos(a), Mathf.Sin(a), 0f), 0.12f);
            }

            Pier(upper[Slot.Stone], new Vector3(0f, -0.10f, 0f), new Vector3(0f, -0.86f, 0f), 0.195f, 0.172f, 6, 51 + (int)s, 8);
            Gallery(upper, new Vector3(0f, -0.90f, 0f), new Vector3(0f, -1.38f, 0f), 0.175f, 0.160f, 5, 5, 0f, 40 + (int)s * 9);
            Pier(upper[Slot.Stone], new Vector3(0f, -1.40f, 0f), new Vector3(0f, -UpperArm + 0.10f, 0f), 0.158f, 0.135f, 6, 54 + (int)s, 7);
            foreach (float y in new[] { -0.88f, -1.40f }) Moulding(upper[Slot.OldBrass], new Vector3(0f, y, 0f), Vector3.up, 0.182f, 0.08f);
            upper[Slot.Flesh].Tube(Curve.Through(9, new Vector3(-s * 0.16f, -0.12f, 0.12f), new Vector3(-s * 0.18f, -1.1f, 0.15f), new Vector3(-s * 0.06f, -UpperArm - 0.05f, 0.12f)), Curve.Taper(9, 0.08f, 0.05f), 7, 0.3f, 71 + (int)s);
            Tatters(upper, new Vector3(s * 0.22f, -0.20f, 0.24f), new Vector3(s * 0.24f, -0.24f, -0.26f), new Vector3(s, 0f, 0f), 1.4f, 4, 0.30f);
            Tatters(upper, new Vector3(-0.02f, -1.30f, -0.14f), new Vector3(0.02f, -UpperArm + 0.1f, -0.13f), Vector3.right, 0.9f, 3, 0.26f);

            // Two thin bones with nothing between them but a cord.
            fore[Slot.Stone].Blob(Vector3.zero, new Vector3(0.20f, 0.19f, 0.21f), 0.14f, 25 + (int)s, 8, 13);
            fore[Slot.OldBone].Sweep(new[] { new Vector3(0f, -0.10f, -0.08f), new Vector3(0f, 0.08f, -0.22f), new Vector3(0f, 0.22f, -0.32f) }, new[] { V(0.12f, 0.12f), V(0.08f, 0.09f), V(0.012f, 0.012f) }, Vector3.right, 8, 1f);
            // Skulls look out of the elbow, front and side.
            for (int k = 0; k < 3; k++)
            {
                float a = (k - 0.5f) * 1.25f * s;
                var out_ = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                Ossuary(fore, Frame.Facing(out_ * 0.12f + Vector3.up * 0.02f, out_, new Vector3(k * 0.2f - 0.2f, 1f, 0f)), 0.27f, 90 + k + (int)s * 3);
            }
            // The long bone has been written on and bound with cord.
            Vector3[] long_ = Curve.Through(11, new Vector3(-s * 0.08f, -0.06f, -0.03f), new Vector3(-s * 0.20f, -1.0f, -0.04f), new Vector3(-s * 0.08f, -Forearm + 0.05f, 0f));
            Ornament.Skin ulna = Ornament.Limb(long_, Curve.Radii(11, V(0.085f, 0.075f), V(0.052f, 0.050f), V(0.080f, 0.070f)), Vector3.forward);
            Ornament.Twist(fore[Slot.Rope], ulna, 1, 6f, 0.52f, 0.66f, 0.012f);
            Ornament.Twist(fore[Slot.Rope], ulna, 1, -5f, 0.18f, 0.28f, 0.012f);
            Ornament.Skin radius = Ornament.Limb(new[] { new Vector3(s * 0.07f, -0.06f, 0f), new Vector3(s * 0.055f, -1.05f, 0f), new Vector3(s * 0.04f, -Forearm + 0.04f, 0f) }, new[] { V(0.108f, 0.108f), V(0.110f, 0.110f), V(0.114f, 0.114f) }, Vector3.right);
            Ornament.Twist(fore[Slot.Stone], radius, 3, s * 1.1f, 0.12f, 0.50f, 0.022f);
            Ornament.Script(fore[Slot.Gilt], radius, 13, 0.64f, 0.585f, 0.010f, 14 + (int)s);
            foreach (float v in new[] { 0.11f, 0.52f, 0.56f, 0.67f }) Moulding(fore[Slot.OldBrass], (radius(0f, v, 0f) + radius(0.5f, v, 0f)) * 0.5f, Vector3.up, 0.118f, 0.05f);
            OssuaryBand(fore, radius, 0.80f, 4, 0.180f, Vector3.up, 27 + (int)s);
            Pier(fore[Slot.Stone], new Vector3(s * 0.07f, -0.06f, 0f), new Vector3(s * 0.04f, -Forearm + 0.04f, 0f), 0.118f, 0.125f, 5, 81 + (int)s, 12);
            fore[Slot.OldBone].Sweep(Curve.Through(11, new Vector3(-s * 0.08f, -0.06f, -0.03f), new Vector3(-s * 0.20f, -1.0f, -0.04f), new Vector3(-s * 0.08f, -Forearm + 0.05f, 0f)), Curve.Radii(11, V(0.085f, 0.075f), V(0.052f, 0.050f), V(0.080f, 0.070f)), Vector3.forward, 9, 1f);
            fore[Slot.Flesh].Tube(Curve.Through(9, new Vector3(-s * 0.02f, -0.1f, 0.10f), new Vector3(-s * 0.07f, -1.0f, 0.02f), new Vector3(0f, -Forearm, 0.08f)), Curve.Taper(9, 0.048f, 0.038f), 6, 0.3f, 91 + (int)s);
            Collar(fore[Slot.OldBrass], new Vector3(0f, -Forearm + 0.10f, 0f), Vector3.up, V(0.20f, 0.18f), 0.16f, Vector3.right);
            if (s < 0f) Ornament.Beads(fore, new[] { new Vector3(-0.20f, -1.86f, 0.02f), new Vector3(-0.06f, -2.02f, 0.21f), new Vector3(0.14f, -1.98f, 0.16f), new Vector3(0.21f, -1.84f, 0f), new Vector3(0.08f, -1.96f, -0.19f), new Vector3(-0.20f, -1.86f, 0.02f) }, 0.022f);
            Tatters(fore, new Vector3(0f, -0.12f, -0.12f), new Vector3(0f, -1.30f, -0.10f), Vector3.right, 1.0f, 4, 0.30f);
            if (s > 0f)
                GothicCraft.ChainLinks(fore[Slot.DarkMetal], new[] { new Vector3(0.20f, -1.02f, 0f), new Vector3(0f, -1.16f, 0.20f), new Vector3(-0.27f, -1.30f, 0f), new Vector3(0f, -1.42f, -0.20f), new Vector3(0.24f, -1.50f, 0f), new Vector3(0.26f, -1.86f, 0.03f) }, 0.070f);
        }

        void BuildSiegeBell()
        {
            HammerHead[Slot.Stone].Box(new Vector3(0f, -0.12f, 0f), new Vector3(0.66f, 0.22f, 0.34f), 0.86f);
            for (int s = -1; s <= 1; s += 2)
                HammerHead[Slot.DarkMetal].Tube(Curve.Through(8, new Vector3(s * 0.27f, -0.04f, 0.10f), new Vector3(s * 0.31f, -0.28f, 0f), new Vector3(s * 0.12f, -0.44f, 0f)), Curve.Taper(8, 0.050f, 0.060f), 7);

            static float Radius(float v) => v < 0.16f ? Mathf.Lerp(0.20f, 0.46f, Mathf.Sin(v / 0.16f * Mathf.PI * 0.5f)) : v < 0.70f ? Mathf.Lerp(0.46f, 0.60f, (v - 0.16f) / 0.54f) : Mathf.Lerp(0.60f, 0.86f, Mathf.Pow((v - 0.70f) / 0.30f, 1.5f));
            // Cracked from the lip most of the way to the crown.
            static bool Whole(Vector3 p)
            {
                if (p.z < 0f || p.y > -0.82f) return true;
                float u = (-0.82f - p.y) / 1.1f, line = 0.20f + Mathf.Sin(u * 11f) * 0.06f + (Noise.Value(u * 18f, 7f) - 0.5f) * 0.08f;
                return Mathf.Abs(p.x - line) > Mathf.Lerp(0.020f, 0.170f, u);
            }
            Vector3 middle = new Vector3(0f, -1.1f, 0f);
            HammerHead[Slot.OldBrass].Surface(42, 16, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, bite = Mathf.Max(0f, Noise.Value(Mathf.Cos(a) * 2.4f + 9f, Mathf.Sin(a) * 2.4f + 3f) - 0.62f) * 0.7f * Mathf.Clamp01((v - 0.8f) * 5f);
                float r = Radius(v) + (Noise.Fbm(Mathf.Cos(a) * 2f + 5f, v * 4f, Mathf.Sin(a) * 2f + 5f, 3) - 0.5f) * 0.05f + (Mathf.Abs(v - 0.24f) < 0.03f || Mathf.Abs(v - 0.80f) < 0.03f ? 0.025f : 0f);
                return new Vector3(Mathf.Sin(a) * r, Mathf.Lerp(-0.36f, -BellLength, v) + bite, Mathf.Cos(a) * r);
            }, middle, Whole, 4f, 2f);
            HammerHead[Slot.DarkMetal].Surface(24, 8, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, r = Radius(v) - 0.07f;
                return new Vector3(Mathf.Sin(a) * r, Mathf.Lerp(-0.42f, -BellLength + 0.02f, v), Mathf.Cos(a) * r);
            }, new Vector3(0f, -1.1f, 40f), Whole, 3f, 1.5f);
            Ornament.Skin bell = (u, v, lift) =>
            {
                float a = u * Mathf.PI * 2f, r = Radius(v) + 0.012f + lift;
                return new Vector3(Mathf.Sin(a) * r, Mathf.Lerp(-0.36f, -BellLength, v), Mathf.Cos(a) * r);
            };
            // Mourners cast into the bronze all the way round, each under an arch. Two of the faces are not bronze.
            const float first = -12f / 360f - 0.1f;
            Tracery(HammerHead[Slot.OldBrass], bell, 5, 0.79f, 0.20f, 0.028f, first, first + 1f);
            for (int k = 0; k < 5; k++)
            {
                float u = first + (k + 0.5f) * 0.2f, lean = (k * 3 % 5 - 2) * 0.006f;
                HammerHead[Slot.OldBrass].Surface(8, 11, false, (across, t) =>
                {
                    float s = across * 2f - 1f, wide = t < 0.30f ? 0.034f * Mathf.Sqrt(Mathf.Clamp01(t / 0.16f)) : Mathf.Lerp(0.034f, 0.062f, Mathf.SmoothStep(0f, 1f, (t - 0.30f) / 0.14f)) + (t - 0.30f) * 0.018f;
                    float hood = Mathf.Exp(-Mathf.Pow((t - 0.19f) / 0.09f, 2f)) * (1f - s * s * 0.9f), fold = Mathf.Abs(Mathf.Sin(s * 6.5f + k)) * 0.028f * Mathf.Clamp01((t - 0.34f) * 4f);
                    return bell(u + s * wide + lean * t, Mathf.Lerp(0.25f, 0.775f, t), Mathf.Sqrt(Mathf.Max(0f, 1f - s * s)) * 0.105f - hood * 0.055f + fold - 0.012f);
                }, middle, null, 1f, 1f);
                Vector3 head = bell(u, 0.415f, -0.135f), outward = (bell(u, 0.4f, 1f) - bell(u, 0.4f, 0f)).normalized;
                Frame look = Frame.Facing(head, outward - Vector3.up * 0.10f, Vector3.up + Vector3.Cross(Vector3.up, outward) * lean * 20f);
                WeepingFace(HammerHead, k % 3 == 1 ? Slot.OldBone : Slot.OldBrass, look.Origin, look.Euler, new Vector3(1.75f, 2.15f, 2.1f), k % 2 == 0 ? 1f : 0.5f, 18, 16);
                var hem = new Vector3[11];
                for (int i = 0; i < 11; i++) { float a = Mathf.Lerp(-2.45f, 2.45f, i / 10f); hem[i] = look.Point(new Vector3(Mathf.Sin(a) * 0.150f, 0.27f + Mathf.Cos(a) * 0.285f, 0.135f - Mathf.Max(0f, Mathf.Cos(a)) * 0.05f)); }
                HammerHead[Slot.OldBrass].Tube(hem, Curve.Taper(11, 0.034f, 0.034f), 5);
                // Hands pressed to their ears against the noise.
                if (k == 1 || k == 0 || k == 4)
                    for (int s = -1; s <= 1; s += 2)
                        Ornament.Hand(HammerHead[k == 1 || k == 4 ? Slot.OldBone : Slot.OldBrass], Frame.Facing(look.Point(new Vector3(s * 0.125f, 0.03f, 0.165f)), look.Direction(new Vector3(-s * 0.10f, 1f, 0.05f)), look.Direction(new Vector3(s * 0.8f, 0f, 0.6f))), 0.23f, 0.25f, k * 2 + s);
            }
            // Two lines of script, broken by the crack.
            Ornament.Script(HammerHead[Slot.Gilt], bell, 34, 0.905f, 0.835f, 0.012f, 21, 0.115f, 1.01f);
            Ornament.Script(HammerHead[Slot.Gilt], bell, 30, 0.185f, 0.120f, 0.010f, 22);
            Ornament.Band(HammerHead[Slot.OldBrass], bell, 0.925f, 0.020f, 0, null, 0.115f, 1.01f);
            // The yoke is a coffin lid with a skull at each end.
            for (int s = -1; s <= 1; s += 2) Ossuary(HammerHead, Frame.Facing(new Vector3(s * 0.33f, -0.10f, 0.04f), new Vector3(s, -0.1f, 0.35f), Vector3.up), 0.27f, 110 + s);
            Tracery(HammerHead[Slot.Stone], (u, v, lift) => new Vector3(Mathf.Lerp(-0.29f, 0.29f, u), Mathf.Lerp(-0.22f, -0.03f, v), 0.165f + lift), 5, 0.02f, 0.96f, 0.014f);
            Tatters(HammerHead, new Vector3(-0.30f, -0.22f, 0.18f), new Vector3(0.30f, -0.22f, 0.18f), Vector3.forward, 0.45f, 4, 0.18f);
            GothicCraft.ChainLinks(HammerHead[Slot.DarkMetal], new[] { new Vector3(-0.30f, -0.20f, -0.12f), new Vector3(-0.68f, -0.90f, -0.26f), new Vector3(-0.80f, -1.62f, -0.34f) }, 0.060f);
        }

        void BuildCenser()
        {
            GothicCraft.ChainLinks(censer[Slot.DarkMetal], new[] { Vector3.zero, new Vector3(-0.01f, -0.40f, 0f), new Vector3(0f, -0.80f, 0f) }, 0.045f);
            censer[Slot.OldBrass].Lathe(9, true, V(0.02f, -1.22f), V(0.10f, -1.14f), V(0.17f, -1.02f), V(0.17f, -0.96f));
            censer[Slot.OldBrass].Lathe(9, true, V(0.16f, -0.90f), V(0.10f, -0.80f), V(0.03f, -0.70f));
            censer[Slot.Furnace].Blob(new Vector3(0f, -0.94f, 0f), new Vector3(0.13f, 0.07f, 0.13f), 0.3f, 9, 6, 10);
        }

        void BuildHand()
        {
            // Fingers hang along -Y, the palm faces +Z and the thumb is on -X.
            Palm[Slot.OldBone].Sweep(Curve.Through(7, new Vector3(0f, 0.04f, 0f), new Vector3(0f, -0.26f, -0.03f), new Vector3(0f, -0.52f, 0f)), Curve.Radii(7, V(0.14f, 0.12f), V(0.24f, 0.10f), V(0.29f, 0.085f)), Vector3.right, 12, 1f);
            for (int k = 0; k < 4; k++)
                Palm[Slot.Flesh].Tube(new[] { new Vector3((k - 1.5f) * 0.04f, 0.06f, -0.12f), new Vector3((k - 1.5f) * 0.11f, -0.26f, -0.14f), new Vector3((k - 1.5f) * 0.165f, -0.54f, -0.08f) }, new[] { 0.032f, 0.030f, 0.024f }, 6);
            // A cord of votives across the palm, a ring that no longer fits, and a face that has come up through the back of the hand.
            Ornament.Beads(Palm, new[] { new Vector3(-0.24f, -0.34f, -0.06f), new Vector3(-0.14f, -0.42f, 0.12f), new Vector3(0.12f, -0.44f, 0.12f), new Vector3(0.27f, -0.38f, -0.04f), new Vector3(0.10f, -0.36f, -0.13f), new Vector3(-0.24f, -0.34f, -0.06f) }, 0.020f);
            WeepingFace(Palm, Slot.OldBone, new Vector3(0.01f, -0.40f, -0.012f), new Vector3(4f, 180f, 8f), new Vector3(1.35f, 1.35f, 1.5f), 1f, 19, 17);
            for (int f = 0; f < 5; f++)
            {
                bool thumb = f == 4;
                float size = thumb ? 0.92f : f == 0 ? 0.92f : f == 3 ? 0.84f : 1.06f, first = 0.66f * size, second = 0.72f * size;
                Part talon = Talons[f] = Add(thumb ? "Thumb" : "Finger " + (f + 1), Palm, thumb ? new Vector3(-0.17f, -0.16f, 0.03f) : new Vector3((f - 1.5f) * 0.165f, -0.52f, 0f));
                Bone(talon, Vector3.zero, new Vector3(0f, -first, 0f), 0.075f * size, 0.060f * size);
                if (f == 2) Moulding(talon[Slot.Gilt], new Vector3(0f, -first * 0.42f, 0f), Vector3.up, 0.070f * size, 0.07f);
                talon[Slot.Flesh].Tube(Curve.Through(5, new Vector3(0f, 0.02f, 0.055f), new Vector3(0f, -first * 0.5f, 0.050f), new Vector3(0f, -first, 0.050f)), Curve.Taper(5, 0.022f, 0.016f), 5);
                Part tip = talon;
                Vector3 joint = new Vector3(0f, -first, 0f);
                if (!thumb) { tip = fingertips[f] = Add("Fingertip " + (f + 1), talon, joint); joint = Vector3.zero; }
                Bone(tip, joint, joint + new Vector3(0f, -second * 0.55f, 0.02f), 0.062f * size, 0.048f * size);
                tip[Slot.Stone].Sweep(Curve.Through(7, joint + new Vector3(0f, -second * 0.50f, 0.02f), joint + new Vector3(0f, -second * 0.80f, 0.05f), joint + new Vector3(0f, -second * 1.05f, 0.13f)), Curve.Radii(7, V(0.054f, 0.050f), V(0.042f, 0.036f), V(0.005f, 0.005f)), Vector3.right, 7, 1f);
            }
        }

        static void Bone(Part part, Vector3 from, Vector3 to, float thick, float thin)
        {
            part[Slot.OldBone].Sweep(Curve.Through(8, from, to), Curve.Radii(8, V(thick, thick) * 1.25f, V(thick, thick) * 0.72f, V(thin, thin) * 0.8f, V(thin, thin) * 1.35f), Vector3.right, 9, 1f);
        }

        public struct Pose
        {
            /// <summary>0 under the marsh floor, 1 standing on it.</summary>
            public float Rise;
            public float Stride, StrideAmount, Time;
            /// <summary>0 at rest, 1 raised, 2 driven down.</summary>
            public float Hammer;
            /// <summary>0 whole, 1 collapsed.</summary>
            public float Broken;
            /// <summary>0 running, 1 vents choked with mud.</summary>
            public float Choked;
            /// <summary>Degrees the mask turns to keep facing the hunter.</summary>
            public float Look;
            /// <summary>0 for its usual calm/searching state, 1 for the split-mask scream.</summary>
            public float Scream;
            /// <summary>1 when an arrow bites, fading to 0.</summary>
            public float Flinch;
            /// <summary>The cage is cracked, and the sprite is fighting harder to get out.</summary>
            public bool CageCracked;
            public bool ThroatOut;
            /// <summary>The machine is dead and the sprite has gone.</summary>
            public bool Empty;
            /// <summary>0 while it searches (mask closed), 1 when it is hunting (mask parted).</summary>
            public float Anger;
            /// <summary>1 when it has lost the hunter and has bent down to put its face to the reeds.</summary>
            public float Peer;
        }

        static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

        /// <summary>Holds still, snaps to a new angle, overshoots a little and corrects. From -1 to 1.</summary>
        static float Tick(float time, float seed, float every)
        {
            float Pick(float n) { float h = Mathf.Repeat(Mathf.Sin(Mathf.Repeat(n, 997f) * 12.9898f + seed * 78.233f) * 4375.85f, 1f) * 2f - 1f; return h * Mathf.Abs(h); }
            float cell = Mathf.Floor(time / every), into = time - cell * every, snap = Smooth(into / 0.15f);
            return Mathf.Lerp(Pick(cell - 1f), Pick(cell) * (1f + 0.45f * Mathf.Exp(-into * 5f)), snap);
        }

        /// <summary>A frame whose Y axis is exact and whose Z is as near as it can be to the one asked for.</summary>
        static Frame Upright(Vector3 origin, Vector3 y, Vector3 z)
        {
            y = y.normalized;
            Vector3 x = Vector3.Cross(y, z).normalized;
            return new Frame(x, y, Vector3.Cross(x, y), origin);
        }

        /// <summary>Bends a two-part limb so that its end reaches a point, and returns the end's place. The joint goes toward <paramref name="pole"/>.</summary>
        static Frame Reach(Part upper, Part lower, Frame body, float a, float b, Vector3 goal, Vector3 pole, float front)
        {
            Vector3 from = body.Point(upper.Position), way = goal - from;
            float length = Mathf.Clamp(way.magnitude, 0.4f, (a + b) * 0.999f);
            way = way.normalized;
            Vector3 aside = (pole - way * Vector3.Dot(pole, way)).normalized;
            float cos = Mathf.Clamp((a * a + length * length - b * b) / (2f * a * length), -1f, 1f);
            Vector3 joint = from + way * (a * cos) + aside * (a * Mathf.Sqrt(1f - cos * cos)), end = from + way * length;
            Frame first = Upright(from, from - joint, aside * front), second = Upright(joint, joint - end, aside * front);
            upper.Euler = body.Local(first).Euler;
            lower.Euler = first.Local(second).Euler;
            return new Frame(second.X, second.Y, second.Z, end);
        }

        static void Set(Part part, Frame parent, Frame frame) { Frame local = parent.Local(frame); part.Position = local.Origin; part.Euler = local.Euler; }

        /// <summary>A foot's path through one stride: planted and sliding back under the body, then lifted slowly forward.</summary>
        static Vector3 Step(float phase, out float pitch)
        {
            const float planted = 0.55f, reach = StepCycle * planted * 0.5f;
            float c = Mathf.Repeat(phase / (2f * Mathf.PI), 1f);
            pitch = 0f;
            if (c < planted) return new Vector3(0f, 0f, reach - 2f * reach * c / planted);
            float t = (c - planted) / (1f - planted), high = Mathf.Sin(t * Mathf.PI);
            pitch = high * 24f * (1f - t * 1.4f);
            return new Vector3(0f, high * high * 0.62f, Mathf.Lerp(-reach, reach, Smooth(t)));
        }

        public void Apply(in Pose pose)
        {
            float time = pose.Time, broken = Smooth(pose.Broken), alive = 1f - broken, rise = Smooth(pose.Rise), haul = Mathf.Sin(Mathf.Clamp01(pose.Rise) * Mathf.PI) * alive;
            float up = Smooth(pose.Hammer), down = Mathf.Clamp01(pose.Hammer - 1f), gait = pose.StrideAmount * alive, scream = Smooth(pose.Scream) * alive, flinch = pose.Flinch * alive;
            down *= down;
            float lift = up * (1f - down);
            // It bends in order: the hand goes down first, then the body, and the neck comes out last.
            float peer = pose.Peer * alive, plant = Smooth(peer * 1.55f), bow = Smooth(peer * 1.15f), stretch = Smooth((peer - 0.22f) / 0.78f);
            float ground = BuriedDepth * (1f - rise), breath = Mathf.Sin(time * 0.8f) * alive, shudder = Mathf.Sin(time * 33f) * (pose.Choked * 0.5f + scream * 1.1f + lift * 0.35f) * alive;

            Throat.Hidden = pose.ThroatOut || pose.Broken >= 1f;
            Sprite.Root.Hidden = coals.Hidden = pose.Empty;
            Sprite.Apply(new SpriteBody.Pose { Time = time, Fury = Mathf.Clamp01(Mathf.Max(pose.Anger, pose.Scream) * 0.7f + (pose.CageCracked ? 0.65f : 0f) + pose.Flinch) });
            float rattle = pose.CageCracked && !pose.Empty ? Mathf.Sin(time * 27f) * 0.018f : 0f;
            cageBars.Position = new Vector3(0f, 0f, (pose.CageCracked ? 0.10f : 0f) + rattle);
            cageBars.Euler = new Vector3(pose.CageCracked ? -4f + rattle * 90f : 0f, 0f, 0f);

            // The body. The weight goes over the planted foot, and the chest follows the hips late.
            float sway = Mathf.Sin(pose.Stride) * gait, late = Mathf.Sin(pose.Stride - 0.7f) * gait, drop = Mathf.Cos(pose.Stride * 2f) * gait;
            float shift = Mathf.Sin(time * 0.31f) * (1f - gait) * alive;
            Root.Position = new Vector3(0f, -ground, 0f);
            Hips.Position = Hips.RestPosition + new Vector3(sway * 0.17f + shift * 0.07f + broken * 0.10f + bow * 0.12f,
                breath * 0.02f - gait * 0.27f - drop * 0.07f - haul * 0.35f - down * 0.55f - bow * 1.02f - broken * 1.92f + scream * 0.04f - pose.Choked * 0.10f,
                -bow * 0.72f + down * 0.42f - lift * 0.15f - broken * 0.10f - scream * 0.12f);
            Hips.Euler = new Vector3(4f + haul * 8f + bow * 18f + down * 10f + broken * 12f - lift * 6f, sway * 7f - lift * 9f + down * 7f, -sway * 3f + shift * 1.5f + broken * 8f + bow * 3f);
            Waist.Euler = new Vector3(7f + breath * 0.8f + haul * 14f + bow * 22f + down * 13f + broken * 16f - lift * 9f - scream * 10f - flinch * 6f + pose.Choked * 5f, -late * 6f - lift * 10f + down * 5f, late * 3f - 3f + broken * 7f);
            Chest.Euler = new Vector3(10f + breath * 1.6f + haul * 10f + bow * 27f + down * 14f + broken * 16f - lift * 12f - scream * 16f - flinch * 9f + pose.Choked * 9f, -late * 5f - lift * 8f + down * 6f + flinch * 7f, late * 2f + 2f + shudder * 0.3f + broken * 6f);
            Frame hips = Frame.At(Hips.Position, Hips.Euler), waist = hips.Then(Frame.At(Waist.Position, Waist.Euler)), chest = waist.Then(Frame.At(Chest.Position, Chest.Euler));
            float tip = Hips.Euler.x + Waist.Euler.x + Chest.Euler.x - 21f;
            mantle.Euler = new Vector3(-tip * 0.62f + Mathf.Sin(time * 0.6f) * 1.2f - gait * 2f, 0f, -late * 3f);
            shroud.Euler = new Vector3(-Hips.Euler.x * 0.9f + Mathf.Sin(time * 0.7f) * 1.5f - gait * 5f, Mathf.Sin(pose.Stride - 1.2f) * 6f * gait, -Hips.Euler.z + Mathf.Sin(time * 0.53f) * 1.5f);

            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? 1f : -1f;
                Vector3 step = Step(pose.Stride + i * Mathf.PI, out float pitch);
                Vector3 ankle = Vector3.Lerp(new Vector3(i == 0 ? 0.74f : -0.68f, 0f, i == 0 ? 0.20f : -0.12f), new Vector3(s * 0.52f, step.y, step.z - 0.05f), gait);
                ankle += new Vector3(s * bow * 0.22f, AnkleHeight, (i == 0 ? -0.10f : 0.20f) * bow + down * (i == 0 ? 0.35f : -0.45f));
                ankle = Vector3.Lerp(ankle, new Vector3(s * 0.80f, AnkleHeight + 0.38f, i == 0 ? -1.25f : -1.05f), broken);
                Frame end = Reach(Thighs[i], Shins[i], hips, LegLength, LegLength, ankle, new Vector3(s * (0.18f + broken * 0.55f + bow * 0.25f), 0.05f, 1f), 1f);
                Feet[i].Euler = end.Local(Frame.At(end.Origin, new Vector3(pitch * gait + broken * 28f, s * (11f + bow * 8f), 0f))).Euler;
            }

            // The head hangs off the chest, then reaches for its own place near the ground. It always gets there after the body.
            float tick = Tick(time, 1f, 2.3f) * alive, nod = Tick(time + 0.8f, 5f, 3.1f) * alive, look = pose.Look * alive, turn = look * Mathf.Deg2Rad;
            Vector3 hang = chest.Point(new Vector3(-0.42f, 1.02f, 2.66f));
            hang += new Vector3(Mathf.Sin(turn) * 0.95f - Mathf.Sin(pose.Stride - 1.3f) * 0.20f * gait, -0.05f * nod + Mathf.Cos(pose.Stride * 2f - 1.2f) * 0.10f * gait + Mathf.Sin(time * 0.8f - 0.9f) * 0.05f * alive, (Mathf.Cos(turn) - 1f) * 0.9f);
            hang += new Vector3(flinch * 0.45f, scream * 0.35f + lift * 0.25f + flinch * 0.20f + haul * 0.4f - pose.Choked * 0.30f + down * 0.95f, -flinch * 0.35f - lift * 0.25f + down * 0.45f);
            var hangTurn = new Vector3(13f + nod * 4f + breath * 1.2f - scream * 34f - flinch * 16f + pose.Choked * 9f - lift * 4f - haul * 18f, look + tick * 5f + flinch * 18f + shudder * 0.8f, 7f + tick * 13f + shudder - flinch * 20f + Mathf.Sin(pose.Stride - 1.3f) * 4f * gait);
            float creep = Mathf.Sin(time * 0.47f);
            Vector3 low = new Vector3(-0.08f, 0.62f + creep * 0.09f, 1.15f) + new Vector3(Mathf.Sin(turn), 0f, Mathf.Cos(turn)) * (1.72f + Mathf.Sin(time * 0.29f + 1f) * 0.13f);
            var lowTurn = new Vector3(5f + creep * 3f + nod * 5f, look + tick * 3f, -11f + tick * 17f + Mathf.Sin(time * 0.23f) * 5f);
            Vector3 place = Vector3.Lerp(hang, low, stretch) + Vector3.up * (Mathf.Sin(stretch * Mathf.PI) * 0.25f), angles = Vector3.Lerp(hangTurn, lowTurn, stretch);
            place = Vector3.Lerp(place, new Vector3(0.35f, 0.72f, 2.35f), broken);
            angles = Vector3.Lerp(angles, new Vector3(34f, 24f, 52f), broken);
            Frame head = Frame.At(place, angles);
            Set(Head, chest, head);
            baseHeadEuler = Head.Euler;

            // The neck is laid along a curve from the chest to the back of the cowl, so it bends and stretches to fit.
            Vector3 start = chest.Point(NeckBase), finish = head.Point(NeckJoint);
            float span = (finish - start).magnitude;
            Vector3 leave = chest.Direction(new Vector3(0f, 0.62f, 0.78f)) * span * 1.25f, arrive = head.Direction(new Vector3(0f, -0.10f, 1f)) * span * 1.05f;
            Vector3 Along(float t) => start * ((1f + 2f * t) * (1f - t) * (1f - t)) + leave * (t * (1f - t) * (1f - t)) + finish * (t * t * (3f - 2f * t)) + arrive * (t * t * (t - 1f));
            for (int i = 0; i < Neck.Length; i++)
            {
                Vector3 from = Along(i / 4f), to = Along((i + 1) / 4f);
                Set(Neck[i], chest, Frame.Facing(from, to - from, Vector3.Lerp(chest.Y - chest.Z * 0.6f, head.Y, (i + 0.5f) / 4f)));
            }

            // Closed, the mask is only sad. Hunting parts it; the scream throws it open. One half always moves first.
            float threat = Mathf.Clamp01(pose.Anger * 0.46f + scream + lift * 0.35f + haul * 0.25f + pose.Flinch * 0.5f + peer * (0.17f + 0.05f * creep));
            float flutter = threat * Mathf.Max(0f, Tick(time * 1.7f, 9f, 1.1f)) * 9f * alive;
            float leftOpen = Smooth(threat * 1.12f) * 62f + flutter + broken * 38f, rightOpen = Smooth(threat * 1.12f - 0.05f) * 54f + broken * 12f;
            maskLeft.Position = maskLeft.RestPosition + new Vector3(-leftOpen * 0.0012f, 0f, leftOpen * 0.0010f);
            maskRight.Position = maskRight.RestPosition + new Vector3(rightOpen * 0.0012f, -rightOpen * 0.0006f, rightOpen * 0.0010f);
            maskLeft.Euler = new Vector3(0f, -leftOpen, -leftOpen * 0.10f);
            maskRight.Euler = new Vector3(0f, rightOpen, rightOpen * 0.16f);
            float gape = Smooth(threat) * 40f + pose.Choked * 9f + peer * (5f + Tick(time * 1.3f, 3f, 0.9f) * 4f) + broken * 26f;
            Jaw.Position = Jaw.RestPosition + new Vector3(0f, -gape * 0.0032f, 0f);
            Jaw.Euler = new Vector3(gape, Tick(time, 13f, 1.9f) * 3f * alive, broken * 16f + scream * 4f + shudder * 0.4f);

            // The people inside keep their own time. They reach further when it hunts, and let go when it dies.
            float want = Mathf.Clamp01(pose.Anger * 0.6f + pose.Scream + (pose.CageCracked ? 0.5f : 0f)) * alive;
            for (int k = 0; k < 2; k++)
            {
                Part hands = k == 0 ? reachRight : reachLeft;
                float side = k == 0 ? 1f : -1f;
                hands.Position = hands.RestPosition + new Vector3(0f, Tick(time, 31f + k, 1.7f + k * 0.6f) * 0.018f * alive - broken * 0.04f, -0.05f + want * 0.08f + Mathf.Sin(time * 0.9f + k * 2f) * 0.012f * alive - broken * 0.05f);
                hands.Euler = new Vector3(Tick(time, 41f + k, 1.3f + k * 0.5f) * 5f * alive + broken * 10f, side * -3f * want, Tick(time, 51f + k, 2.1f) * 4f * alive);
            }
            lodger.Position = lodger.RestPosition + (Shell(-104f, 1.40f, 0.03f) - Shell(-104f, 1.40f, 0f)) * (0.6f * breath + want + 0.4f * Mathf.Sin(time * 2.3f) * alive);
            lodger.Euler = new Vector3(Mathf.Sin(time * 0.57f) * 3f * alive, Tick(time, 61f, 2.7f) * 6f * alive, Mathf.Sin(time * 0.41f) * 4f * alive);
            // The one in the bell leans on the crack to look out.
            clapper.Euler = new Vector3(-17f + Mathf.Sin(time * 1.15f) * 2f * alive + Mathf.Sin(pose.Stride - 2.2f) * 4f * gait, 0f, 10f + Mathf.Sin(time * 0.93f + 1f) * 2f * alive);

            // The bell arm: dragged, swung overhead, then brought down on the spot the story hurts.
            Vector3 strike = new Vector3(Mathf.Sin(Story.HammerAngle * Mathf.Deg2Rad), 0f, Mathf.Cos(Story.HammerAngle * Mathf.Deg2Rad)) * (Story.HammerReach / Size);
            Vector3 bellRest = new Vector3(1.78f + Hips.Position.x * 0.5f, BellLength + 0.17f + breath * 0.03f + Mathf.Abs(sway) * 0.10f, 0.72f - late * 0.75f);
            bellRest = Vector3.Lerp(bellRest, new Vector3(2.05f, BellLength + 0.02f, 0.55f), bow);
            bellRest = Vector3.Lerp(bellRest, new Vector3(2.45f, 3.4f, 1.15f), scream);
            bellRest = Vector3.Lerp(bellRest, new Vector3(2.1f, ground + BellLength + 0.2f, 1.6f), Smooth(haul * 1.6f)) + Vector3.forward * (2.4f * Mathf.Sin(Mathf.PI * Smooth(haul * 1.6f)));
            bellRest = Vector3.Lerp(bellRest, new Vector3(2.15f, 1.12f, 1.55f), broken) + Vector3.up * (0.9f * Mathf.Sin(broken * Mathf.PI));
            Vector3 bellUp = new Vector3(Mathf.Cos(time * 1.3f) * 0.03f * alive + scream * 0.25f, 1f, Mathf.Sin(time * 1.05f) * 0.035f * alive + Mathf.Sin(pose.Stride - 1.9f) * 0.16f * gait);
            bellUp = Vector3.Lerp(bellUp, new Vector3(-0.55f, 0.12f, -0.75f), broken);
            Vector3 raised = new Vector3(1.75f, 8.7f, -0.55f), raisedUp = new Vector3(-0.22f, -0.42f, 0.86f), strikeUp = new Vector3(-0.05f, 0.99f, -0.14f).normalized;
            Vector3 wrist = Vector3.Lerp(bellRest, raised, up) + new Vector3(0.5f, 0f, 2.1f) * Mathf.Sin(up * Mathf.PI), bellY = Vector3.Lerp(bellUp.normalized, raisedUp, up);
            wrist = Vector3.Lerp(wrist, strike + strikeUp * (BellLength - 0.03f), down) + new Vector3(0f, 1.2f, 1.3f) * Mathf.Sin(down * Mathf.PI);
            bellY = Vector3.Lerp(bellY, strikeUp, down);
            HammerArm.Position = HammerArm.RestPosition + new Vector3(0f, lift * 0.22f - late * 0.05f, down * 0.25f);
            Frame bellArm = Reach(HammerArm, HammerFore, chest, UpperArm, Forearm, wrist, new Vector3(0.75f, 0.10f + lift * 0.4f, -0.70f), -1f);
            HammerHead.Euler = bellArm.Local(Upright(bellArm.Origin, bellY, new Vector3(0.25f, 0.1f, 1f))).Euler;

            // The hand: hangs, pulls it out of the ground, or is set down in the reeds to take its weight.
            Vector3 handRest = new Vector3(-1.72f + Hips.Position.x * 0.5f, 2.02f + breath * 0.05f + shift * 0.05f, 0.95f + late * 0.95f);
            handRest = Vector3.Lerp(handRest, new Vector3(-2.75f, 4.5f, 2.0f), scream);
            handRest = Vector3.Lerp(handRest, new Vector3(-1.95f, 3.3f, 1.7f), lift);
            Vector3 handDown = new Vector3(-1.72f, 1.10f, 1.95f);
            float grip = Smooth(pose.Rise * 6f) * (1f - Smooth((pose.Rise - 0.72f) / 0.28f)) * alive;
            Vector3 hand = Vector3.Lerp(handRest, handDown, plant) + new Vector3(-0.35f, 0.75f, 0.35f) * Mathf.Sin(plant * Mathf.PI);
            hand = Vector3.Lerp(hand, new Vector3(-1.75f, ground + 0.80f, 1.9f), grip);
            hand = Vector3.Lerp(hand, new Vector3(-1.75f, 0.34f, 1.9f), broken);
            float flat = Mathf.Max(plant, grip) * alive;
            Vector3 palmY = Vector3.Lerp(new Vector3(0.05f, 1f, -0.12f - scream * 1.2f - lift * 0.5f), new Vector3(0.18f, 0.42f, -0.90f), flat), palmZ = Vector3.Lerp(new Vector3(1f, 0f, -0.35f + scream * 1.2f), new Vector3(0.05f, -0.90f, -0.42f), flat);
            palmY = Vector3.Lerp(palmY, new Vector3(0.10f, 0.12f, -1f), broken);
            palmZ = Vector3.Lerp(palmZ, new Vector3(0.1f, 1f, 0.1f), broken);
            ClawArm.Position = ClawArm.RestPosition + new Vector3(0f, late * 0.05f + scream * 0.12f + bow * 0.10f, bow * 0.15f);
            Frame clawArm = Reach(ClawArm, ClawFore, chest, UpperArm, Forearm, hand, new Vector3(-0.80f, 0.25f + bow * 0.75f + grip * 0.4f, -0.55f), -1f);
            Palm.Euler = clawArm.Local(Upright(clawArm.Origin, palmY, palmZ)).Euler;
            Frame fore = clawArm;
            censer.Euler = fore.Local(Upright(fore.Origin, new Vector3(Mathf.Sin(time * 1.7f) * 0.10f * alive, 1f, Mathf.Sin(time * 1.3f) * 0.08f * alive + Mathf.Sin(pose.Stride - 1.5f) * 0.25f * gait), new Vector3(0f, 0f, 1f))).Euler;

            // The fingers are never still. Each keeps its own time, and now and then one taps.
            for (int f = 0; f < 5; f++)
            {
                float own = Mathf.Sin(time * (1.1f + f * 0.23f) + f * 1.9f) * 7f + Mathf.Sin(time * (2.7f - f * 0.31f) + f) * 4f, tap = Mathf.Max(0f, Tick(time + f * 0.37f, 20f + f, 0.8f + f * 0.17f)) * 16f;
                own = (own + tap) * alive;
                float spread = (f - 1.5f) * (3f + flat * 9f + scream * 9f + broken * 6f);
                if (f == 4) { Talons[f].Euler = new Vector3(-24f - own * 0.6f + flat * 6f, 0f, -38f - flat * 14f - scream * 16f); continue; }
                float curl = Mathf.Lerp(-16f + scream * 22f, 22f, flat) - broken * 26f, bend = Mathf.Lerp(-26f + scream * 6f, -58f, flat) - broken * 34f;
                Talons[f].Euler = new Vector3(curl - own * (1f - flat * 0.55f), 0f, spread);
                fingertips[f].Euler = new Vector3(bend - own * 0.8f * (1f - flat * 0.3f), 0f, 0f);
            }
            ReapplyTells();
            ApplyCageOpen(EffectiveCageOpen(pose.Broken));
        }

        protected override void ApplyMaskTilt(float tiltDegrees, float clock)
        {
            bool crooked = Mathf.Abs(tiltDegrees) > 1f;
            bool rising = !crooked && currentTells.Flicker > 0.1f;
            float sway = crooked ? Mathf.Sin(clock * 2.8f) * 3.8f + Mathf.Sin(clock * 6.4f) * 1.6f : 0f;
            float tilt = crooked ? tiltDegrees * 3.10f + sway : 0f;
            float rad = tilt * Mathf.Deg2Rad;
            float skyLift = rising ? -20f : 0f;
            maskMount.Euler = new Vector3(skyLift + Mathf.Abs(tilt) * 0.24f, tilt * 0.36f, tilt);
            maskMount.Position = maskMount.RestPosition + new Vector3(Mathf.Sin(rad) * 0.24f, -Mathf.Abs(Mathf.Sin(rad)) * 0.16f, crooked ? 0.10f : 0f);
            Head.Euler = new Vector3(baseHeadEuler.x + (rising ? -18f : crooked ? 10f : 0f), baseHeadEuler.y, crooked ? baseHeadEuler.z + tilt * 0.48f : 0f);
        }

        protected override void ApplySpriteTell(SoulTells tells, float clock)
        {
            if (Sprite.Root.Hidden) return;
            Sprite.Show(tells, clock, 1f);
        }

        protected override void ApplyCageOpen(float open)
        {
            if (barsLeft == null || barsRight == null) return;
            barsLeft.Euler = new Vector3(open * 16f, -open * 72f, open * 14f);
            barsRight.Euler = new Vector3(open * 16f, open * 72f, -open * 14f);
            barsLeft.Position = barsLeft.RestPosition + new Vector3(-open * 0.08f, 0f, open * 0.12f);
            barsRight.Position = barsRight.RestPosition + new Vector3(open * 0.08f, 0f, open * 0.12f);
        }
    }
}
