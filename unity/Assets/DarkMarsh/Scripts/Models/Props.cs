using UnityEngine;

namespace DarkMarsh
{
    /// <summary>Set dressing: drowned trees, reeds, huts, bridges and the hunters' camp.</summary>
    public static class Props
    {
        public const int TreeKinds = 5;

        public static Rig Tree(int kind)
        {
            var rng = new Rng(200 + kind * 13);
            var rig = new Rig();
            Part tree = rig.Add("Drowned tree " + (kind + 1), null, Vector3.zero);
            float height = rng.Range(11f, 19f), lean = rng.Range(0.5f, 3f);
            var path = new Vector3[8];
            var radii = new float[8];
            for (int i = 0; i < 8; i++)
            {
                float t = i / 7f;
                path[i] = new Vector3(lean * t * t + Mathf.Sin(t * 5f + kind) * 0.35f, height * t, Mathf.Sin(t * 4f + kind * 2f) * 0.5f);
                radii[i] = Mathf.Lerp(0.62f, 0.07f, Mathf.Pow(t, 0.7f)) + Mathf.Max(0f, 0.3f - t) * 1.7f;
            }
            tree[Slot.Bark].Tube(path, radii, 14, 0.42f, kind, false, true, 0.3f);
            for (int i = 0; i < 9; i++)
            {
                float turn = i / 9f * 6.28f + rng.Signed() * 0.3f, reach = rng.Range(1.2f, 2.8f);
                var out_ = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn));
                tree[Slot.WetBark].Tube(new[] { out_ * 0.3f + Vector3.up * 2f, out_ * reach * 0.55f + Vector3.up * 1.15f, out_ * reach + Vector3.down * 0.7f }, new[] { 0.24f, 0.2f, 0.08f }, 7, 0.25f, i);
            }
            bool living = kind % 2 == 0;
            for (int i = 0; i < 11; i++)
            {
                float t = rng.Range(0.42f, 0.98f), turn = i * 2.4f, reach = Mathf.Lerp(5f, 1.4f, t) * rng.Range(0.7f, 1.2f);
                Vector3 from = path[Mathf.Min(7, (int)(t * 7f))];
                Vector3 to = from + new Vector3(Mathf.Cos(turn) * reach, rng.Range(0.2f, 1.8f), Mathf.Sin(turn) * reach);
                Vector3 middle = Vector3.Lerp(from, to, 0.5f) + Vector3.up * rng.Range(-0.3f, 0.6f);
                tree[Slot.Bark].Tube(new[] { from, middle, to }, new[] { 0.15f, 0.09f, 0.02f }, 6, 0.15f, i);
                Vector3 twig = middle + new Vector3(rng.Signed(), rng.Range(0.2f, 1f), rng.Signed()) * 1.3f;
                tree[Slot.Bark].Tube(new[] { middle, twig }, new[] { 0.06f, 0.01f }, 5);
                if (i % 2 == 0) tree[Slot.HangingMoss].Card(Vector3.Lerp(middle, to, 0.4f) + Vector3.down * 1.1f, new Vector3(Mathf.Cos(turn) * 0.45f, 0f, Mathf.Sin(turn) * 0.45f), Vector3.up * rng.Range(0.8f, 1.5f));
                if (!living) continue;
                for (int c = 0; c < 4; c++)
                {
                    float angle = rng.Range(0f, 6.28f), size = rng.Range(0.7f, 1.35f);
                    tree[Slot.Leaves].Card(to + new Vector3(rng.Signed(), rng.Signed() * 0.4f, rng.Signed()) * 0.9f,
                        new Vector3(Mathf.Cos(angle), 0.15f, Mathf.Sin(angle)) * size, new Vector3(-Mathf.Sin(angle) * 0.5f, 0.9f, Mathf.Cos(angle) * 0.5f) * size);
                }
            }
            return rig;
        }

        public static void ReedClump(Shape shape, MarshMap.Spot spot, Rng rng)
        {
            bool dead = spot.Kind == 1;
            int blades = dead ? 11 : 16;
            for (int i = 0; i < blades; i++)
            {
                float turn = rng.Range(0f, 6.28f), out_ = rng.Next() * 0.62f * spot.Size;
                Vector3 root = spot.Position + new Vector3(Mathf.Cos(turn) * out_, -0.15f, Mathf.Sin(turn) * out_);
                // Dead reeds are pale, bent and all lean away from the fog.
                Vector3 lean = dead
                    ? new Vector3(-spot.Position.x, 0f, -spot.Position.z).normalized * rng.Range(0.5f, 1.2f) + new Vector3(rng.Signed(), -rng.Next() * 0.4f, rng.Signed()) * 0.35f
                    : new Vector3(rng.Signed(), 0f, rng.Signed()) * 0.4f;
                shape.Blade(root, lean, rng.Range(1.1f, 2.4f) * spot.Size * (dead ? 0.8f : 1f), rng.Range(0.035f, 0.07f), rng.Range(0f, 3.14f));
            }
        }

        public static void Hut(Part part, Vector3 floor, Vector3 euler, float scale, bool broken)
        {
            Frame frame = Frame.At(floor, euler);
            Shape Placed(Slot slot, Vector3 local, Vector3 tilt = default) => part[slot].Place(frame.Point(local * scale), euler + tilt);

            Placed(Slot.Timber, new Vector3(0f, 0f, 0f)).Box(Vector3.zero, new Vector3(3.8f, 0.2f, 3.4f) * scale);
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                    Placed(Slot.Timber, new Vector3(x * 1.4f, 1.1f, z * 1.2f)).Box(Vector3.zero, new Vector3(0.18f, 2.2f, 0.18f) * scale);
            for (int i = 0; i < 9; i++)
            {
                float x = -1.3f + i * 0.325f;
                if (!broken || i % 3 != 1) Placed(Slot.Timber, new Vector3(x, 1f, -1.2f)).Box(Vector3.zero, new Vector3(0.29f, 1.9f, 0.06f) * scale);
                float z = -1.1f + i * 0.275f;
                if (!broken || i % 4 != 2) Placed(Slot.Timber, new Vector3(1.4f, 1f, z)).Box(Vector3.zero, new Vector3(0.06f, 1.9f, 0.25f) * scale);
                if (i < 7) Placed(Slot.Timber, new Vector3(-1.4f, 1f, z)).Box(Vector3.zero, new Vector3(0.06f, 1.9f, 0.25f) * scale);
            }
            Placed(Slot.Thatch, new Vector3(0f, 2.05f, 0f)).Lathe(12, false, new Vector2(2.65f, 0f) * scale, new Vector2(2.55f, 0.14f) * scale,
                new Vector2(1.7f, 0.85f) * scale, new Vector2(0.8f, 1.6f) * scale, new Vector2(0.15f, 2.2f) * scale);
            Placed(Slot.Bone, new Vector3(0f, 4.25f, 0f)).Blob(Vector3.zero, new Vector3(0.16f, 0.24f, 0.2f) * scale, 0.1f, 1, 6, 8);
            part[Slot.Timber].ResetPlace();
        }

        public static void RopeBridge(Part part, Vector3 from, Vector3 to, int planks, bool broken)
        {
            Vector3 along = to - from, side = Vector3.Cross(Vector3.up, along).normalized * 0.5f;
            Vector3 At(float t) => Vector3.Lerp(from, to, t) + Vector3.down * Mathf.Sin(t * Mathf.PI) * along.magnitude * 0.12f;
            float turn = Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg;
            for (int i = 0; i < planks; i++)
            {
                if (broken && i > planks * 0.45f && i < planks * 0.75f) continue;
                part[Slot.Timber].Place(At((i + 0.5f) / planks), new Vector3(0f, turn, (i * 37 % 11 - 5) * 1.6f)).Box(Vector3.zero, new Vector3(1.05f, 0.07f, along.magnitude / planks * 0.72f));
            }
            for (int s = -1; s <= 1; s += 2)
                for (int level = 0; level < 2; level++)
                {
                    var path = new Vector3[9];
                    var radii = new float[9];
                    for (int i = 0; i < 9; i++) { path[i] = At(i / 8f) + side * s + Vector3.up * level * 0.95f; radii[i] = 0.035f; }
                    part[Slot.Rope].Tube(path, radii, 5);
                }
        }

        /// <summary>The stilt camp the machines tear up. Origin at the water line.</summary>
        public static Rig Camp()
        {
            var rig = new Rig();
            Part camp = rig.Add("Stilt camp", null, Vector3.zero);
            const float deck = 1.7f;
            camp[Slot.Timber].Box(new Vector3(0f, deck - 0.12f, 0f), new Vector3(9f, 0.12f, 7f));
            for (int i = 0; i < 24; i++) camp[Slot.Timber].Box(new Vector3(-4.35f + i * 0.378f, deck, 0f), new Vector3(0.34f, 0.12f, 7f + (i % 3) * 0.25f));
            for (int x = -1; x <= 1; x++)
                for (int z = -1; z <= 1; z += 2)
                    camp[Slot.Timber].Tube(new[] { new Vector3(x * 4f, -3f, z * 3.1f), new Vector3(x * 4f + 0.05f, deck + 1.05f, z * 3.1f) }, new[] { 0.17f, 0.13f }, 8, 0.2f, x + 3);
            Hut(camp, new Vector3(1.6f, deck + 0.1f, 1f), new Vector3(0f, 180f, 0f), 1f, false);
            // A ramp down to the trail, wide enough to walk up.
            camp[Slot.Timber].Place(new Vector3(-2.4f, 0.72f, -5.6f), new Vector3(-24f, 0f, 0f)).Box(Vector3.zero, new Vector3(1.8f, 0.12f, 5.2f));
            for (int s = -1; s <= 1; s += 2)
                camp[Slot.Rope].Tube(new[] { new Vector3(-4f, deck + 0.95f, s * 3.1f), new Vector3(-2f, deck + 0.75f, s * 3.1f), new Vector3(0f, deck + 0.95f, s * 3.1f), new Vector3(2f, deck + 0.75f, s * 3.1f), new Vector3(4f, deck + 0.95f, s * 3.1f) }, new[] { 0.03f, 0.03f, 0.03f, 0.03f, 0.03f }, 5);
            for (int i = 0; i < 3; i++) camp[Slot.Leather].Blob(new Vector3(-3.4f + i * 0.6f, deck + 0.3f, 2.3f - i * 0.2f), new Vector3(0.35f, 0.3f, 0.3f), 0.2f, i, 7, 10);
            // A pole lantern marks the camp from across the water.
            camp[Slot.Timber].Tube(new[] { new Vector3(-4f, deck, -3.1f), new Vector3(-4f, deck + 2.7f, -3.1f), new Vector3(-3.5f, deck + 2.9f, -3.3f) }, new[] { 0.07f, 0.06f, 0.05f }, 7);
            camp[Slot.Lantern].Blob(LanternSpot, new Vector3(0.13f, 0.18f, 0.13f), 0f, 0, 8, 10);
            return rig;
        }

        public static readonly Vector3 LanternSpot = new Vector3(-3.5f, 4.3f, -3.3f);

        /// <summary>A flat-bottomed marsh boat. The expedition arrives in one, and wrecks mark the machines' path.</summary>
        public static Rig Boat(bool wrecked)
        {
            var rig = new Rig();
            Part boat = rig.Add(wrecked ? "Wrecked boat" : "Expedition boat", null, Vector3.zero);
            boat[Slot.Timber].Box(new Vector3(0f, 0.02f, 0f), new Vector3(1.1f, 0.07f, 3.4f));
            for (int s = -1; s <= 1; s += 2)
            {
                boat[Slot.Timber].Place(new Vector3(s * 0.64f, 0.27f, 0f), new Vector3(0f, 0f, -s * 18f)).Box(Vector3.zero, new Vector3(0.07f, 0.58f, wrecked && s > 0 ? 2f : 3.6f));
                boat[Slot.Timber].Place(new Vector3(0f, 0.36f, s * 2f), new Vector3(s * 48f, 0f, 0f)).Box(Vector3.zero, new Vector3(1.25f, 0.07f, 1.05f));
            }
            boat[Slot.Timber].Box(new Vector3(0f, 0.36f, -0.7f), new Vector3(1.25f, 0.06f, 0.3f));
            return rig;
        }

        /// <summary>A leaning pole with a lit lantern, set by the hunters who came before. Origin at the marsh floor.</summary>
        public static Rig LampPole(int seed)
        {
            var rng = new Rng(400 + seed * 7);
            var rig = new Rig();
            Part pole = rig.Add("Lantern pole", null, Vector3.zero);
            var top = new Vector3(0f, 2.3f, 0f);
            pole[Slot.Timber].Tube(new[] { new Vector3(rng.Signed() * 0.3f, -0.7f, rng.Signed() * 0.3f), top * 0.5f, top, top + new Vector3(0.32f, 0.12f, 0f) }, new[] { 0.06f, 0.055f, 0.045f, 0.03f }, 7, 0.2f, seed);
            pole[Slot.Rope].Tube(new[] { top + new Vector3(0.3f, 0.11f, 0f), top + LampHang + Vector3.up * 0.15f }, new[] { 0.012f, 0.012f }, 4);
            pole[Slot.DarkMetal].Place(top + LampHang).Lathe(8, false, new Vector2(0.09f, 0.11f), new Vector2(0.05f, 0.17f), new Vector2(0.01f, 0.19f));
            pole[Slot.DarkMetal].Place(top + LampHang).Lathe(8, false, new Vector2(0.08f, -0.13f), new Vector2(0.09f, -0.1f));
            pole[Slot.Lantern].Blob(top + LampHang, new Vector3(0.065f, 0.1f, 0.065f), 0f, 0, 7, 9);
            pole[Slot.Cloth].Card(top + new Vector3(-0.05f, -0.35f, 0.05f), new Vector3(0.05f, 0f, 0.02f), Vector3.up * 0.28f);
            return rig;
        }

        /// <summary>Where the lantern hangs, from the top of its pole.</summary>
        static readonly Vector3 LampHang = new Vector3(0.3f, -0.16f, 0f);
        public static readonly Vector3 LampSpot = new Vector3(0.3f, 2.14f, 0f);

        /// <summary>
        /// Where the crocodile hauled itself toward the fog: a trough between two ridges of pushed-up mud that stand just clear
        /// of the water, with the reeds beside it broken outward, and a broken spear. In world space.
        /// </summary>
        public static Rig DragMarks()
        {
            var rng = new Rng(77);
            var rig = new Rig();
            Part marks = rig.Add("Drag marks", null, Vector3.zero);
            for (int leg = 0; leg < 3; leg++)
            {
                Vector3 from = MarshMap.Trail[leg], to = MarshMap.Trail[leg + 1], way = (to - from).normalized, side = Vector3.Cross(Vector3.up, way);
                float length = (to - from).magnitude;
                Vector3 At(float along, float across, float lift)
                {
                    Vector3 p = from + way * along + side * (across + Mathf.Sin(along * 0.45f) * 0.35f);
                    p.y = Mathf.Max(MarshMap.Height(p.x, p.z), 0f) + lift;
                    return p;
                }
                for (int s = -1; s <= 1; s += 2)
                    for (float along = leg == 0 ? 5f : 0.5f; along < length - 2f; along += rng.Range(2.6f, 4.2f))
                    {
                        // Each ridge is broken into pieces, as mud is.
                        float run = rng.Range(1.8f, 3.4f), wide = rng.Range(0.16f, 0.26f);
                        var path = new Vector3[7];
                        var radii = new Vector2[7];
                        for (int i = 0; i < 7; i++)
                        {
                            float t = i / 6f, swell = Mathf.Sin(t * Mathf.PI);
                            path[i] = At(along + run * t, s * (0.72f + rng.Signed() * 0.05f), -0.05f);
                            radii[i] = new Vector2(wide * (0.35f + 0.65f * swell), 0.03f + 0.12f * swell);
                        }
                        marks[Slot.Mud].Sweep(path, radii, side, 8, 0.6f);
                        for (int i = 0; i < 7; i++)
                        {
                            Vector3 root = At(along + rng.Next() * run, s * rng.Range(0.95f, 1.5f), -0.15f);
                            marks[Slot.DeadReed].Blade(root, side * (s * rng.Range(0.5f, 1f)) + way * rng.Range(0.3f, 0.9f), rng.Range(0.35f, 0.8f), 0.055f, rng.Range(0f, 3.1f));
                        }
                    }
            }
            Vector3 spear = Vector3.Lerp(MarshMap.Trail[0], MarshMap.Trail[1], 0.55f);
            spear.y = Mathf.Max(0f, MarshMap.Height(spear.x, spear.z));
            marks[Slot.Timber].Tube(new[] { spear + new Vector3(1f, -0.3f, 0f), spear + new Vector3(1.25f, 1.05f, 0.2f) }, new[] { 0.03f, 0.026f }, 6);
            marks[Slot.Timber].Tube(new[] { spear + new Vector3(0.3f, 0.12f, 0.5f), spear + new Vector3(-0.7f, 0.1f, 1.1f) }, new[] { 0.026f, 0.024f }, 6);
            marks[Slot.DarkMetal].Leaf(spear + new Vector3(-0.7f, 0.1f, 1.1f), new Vector3(-1f, 0f, 0.6f), Vector3.up, 0.32f, 0.09f);
            return rig;
        }

        /// <summary>The marker the hunters left where the drag marks go into the fog.</summary>
        public static Rig Tracks()
        {
            var rig = new Rig();
            Part marker = rig.Add("Hunters' marker", null, Vector3.zero);
            marker[Slot.Timber].Tube(new[] { new Vector3(0f, -0.6f, 0f), new Vector3(0.15f, 1.7f, 0.1f) }, new[] { 0.045f, 0.035f }, 7);
            marker[Slot.Cloth].Card(new Vector3(0.42f, 1.42f, 0.1f), new Vector3(0.3f, -0.05f, 0f), new Vector3(0.03f, 0.16f, 0f));
            marker[Slot.Bone].Blob(new Vector3(0.13f, 1.75f, 0.1f), new Vector3(0.1f, 0.12f, 0.17f), 0.15f, 3, 7, 9);
            return rig;
        }
    }
}
