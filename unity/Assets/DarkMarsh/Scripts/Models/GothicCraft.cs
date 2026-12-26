using System;
using UnityEngine;

namespace DarkMarsh
{
    /// <summary>
    /// Shared gothic cathedral and eldritch flesh-and-bone geometry helpers for the [MACHINE-GIANTS] and smaller machines:
    /// pointed arches, nave cages, organ pipes, leaded lancets, tallow candles, pleated shrouds, suckered tentacles and large eyes.
    /// </summary>
    public static class GothicCraft
    {
        static Vector2 V(float x, float y) => new Vector2(x, y);

        /// <summary>Point on a pointed gothic arch spanning [-halfW, +halfW] with vertical jambs up to springY and a pointed apex at apexY.</summary>
        public static Vector2 ArchOutline(float t, float halfW, float bottomY, float springY, float apexY)
        {
            // t in [0, 1]: 0..0.24 left jamb, 0.24..0.5 left arch to apex, 0.5..0.76 right arch down, 0.76..1 right jamb
            if (t <= 0.24f) return new Vector2(-halfW, Mathf.Lerp(bottomY, springY, t / 0.24f));
            if (t >= 0.76f) return new Vector2(halfW, Mathf.Lerp(springY, bottomY, (t - 0.76f) / 0.24f));
            float side = t < 0.5f ? -1f : 1f;
            float u = t < 0.5f ? (t - 0.24f) / 0.26f : (0.76f - t) / 0.26f; // 0 at spring, 1 at apex
            // Pointed gothic curve: steeper at base, crisp pointed tangents meeting at apex
            float x = side * halfW * Mathf.Pow(1f - u, 0.82f) * Mathf.Cos(u * Mathf.PI * 0.44f);
            float y = Mathf.Lerp(springY, apexY, Mathf.Sin(u * Mathf.PI * 0.5f));
            return new Vector2(x, y);
        }

        /// <summary>Y ceiling of a pointed gothic arch at horizontal coordinate x.</summary>
        public static float ArchTop(float x, float halfW, float springY, float apexY)
        {
            float ax = Mathf.Clamp01(Mathf.Abs(x) / Mathf.Max(0.001f, halfW));
            return springY + (apexY - springY) * Mathf.Pow(1f - ax, 0.68f);
        }

        /// <summary>True if (x, y) lies inside the pointed arch opening (with optional margin).</summary>
        public static bool InArch(float x, float y, float halfW, float bottomY, float springY, float apexY, float margin = 0f)
        {
            float w = halfW + margin;
            if (Mathf.Abs(x) > w || y < bottomY - margin) return false;
            return y <= ArchTop(x, w, springY, apexY + margin);
        }

        /// <summary>Sweeps a pointed gothic arch molding onto a surface whose forward depth is given by face(x, y).</summary>
        public static void PointedArch(Shape shape, Vector3 middle, float halfW, float bottomY, float springY, float apexY,
            Func<float, float, float> face, float lift, Vector2 section, int steps = 22, int sides = 6)
        {
            var path = new Vector3[steps + 1];
            var radii = new Vector2[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                Vector2 p = ArchOutline(i / (float)steps, halfW, bottomY, springY, apexY);
                path[i] = middle + new Vector3(p.x, p.y, face(p.x, p.y) + lift);
                radii[i] = section;
            }
            shape.Sweep(path, radii, Vector3.forward, sides, 0.8f);
        }

        /// <summary>
        /// Recessed pointed gothic nave-arch cage: dark interior apse, stepped stone and gilt archivolts, widely spaced spear-bars
        /// leaving the centre window open so the trapped fire sprite reads clearly, plus a low chain and reliquary lock.
        /// </summary>
        public static void GothicCage(Part part, Part movingBars, Vector3 middle, float halfW, float bottomY, float springY, float apexY,
            Func<float, float, float> face, float scale, Rng rng)
        {
            Vector3 On(float x, float y, float lift) => middle + new Vector3(x, y, face(x, y) + lift);

            // Matte soot-black deep apse chamber behind the sprite, facing FORWARD (+Z) so the flame figure pops against pure darkness!
            part[Slot.Shroud].Surface(22, 12, false, (u, v) =>
            {
                float a = Mathf.Lerp(-Mathf.PI * 0.5f, Mathf.PI * 0.5f, u);
                float x = Mathf.Sin(a) * (halfW * 1.15f);
                float yTop = ArchTop(x, halfW * 1.15f, springY, apexY + 0.08f * scale);
                float y = Mathf.Lerp(bottomY - 0.08f * scale, yTop, v);
                float backDepth = Mathf.Cos(a) * (halfW * 1.45f) * Mathf.Sin(Mathf.Lerp(0.15f, 0.85f, v) * Mathf.PI);
                return middle + new Vector3(x, y, face(x, y) - 0.24f * scale - backDepth);
            }, middle + Vector3.back * (6f * scale), null, 2f, 2f);
            // Dark side jamb reveals lining the thickness of the stone arch so ZERO torso cutout triangles ever peek inside.
            part[Slot.Stone].Surface(28, 4, false, (u, v) =>
            {
                Vector2 p = ArchOutline(u, halfW * 1.00f, bottomY, springY, apexY);
                return middle + new Vector3(p.x, p.y, face(p.x, p.y) + Mathf.Lerp(-0.72f * scale, 0.10f * scale, v));
            }, middle + Vector3.forward * (face(0f, 0f) + 0.5f * scale), null, 3f, 0.6f);

            // Stepped cathedral archivolts: carved outer hood-mold with crockets, middle stone rib, recessed gilt tracery molding.
            PointedArch(part[Slot.Stone], middle, halfW * 1.24f, bottomY - 0.04f * scale, springY, apexY + 0.28f * scale, face, 0.16f * scale, V(0.15f, 0.17f) * scale, 28, 8);
            PointedArch(part[Slot.Stone], middle, halfW * 1.06f, bottomY, springY, apexY + 0.10f * scale, face, 0.08f * scale, V(0.11f, 0.12f) * scale, 26, 8);
            PointedArch(part[Slot.Gilt], middle, halfW * 1.14f, bottomY + 0.02f * scale, springY, apexY + 0.19f * scale, face, 0.22f * scale, V(0.055f, 0.055f) * scale, 26, 7);
            // Gothic stone crocket buds climbing both sides of the pointed outer archivolt!
            for (int k = 0; k < 5; k++)
                for (int s = -1; s <= 1; s += 2)
                {
                    float t = s < 0 ? Mathf.Lerp(0.28f, 0.47f, k / 4f) : Mathf.Lerp(0.72f, 0.53f, k / 4f);
                    Vector2 p = ArchOutline(t, halfW * 1.30f, bottomY, springY, apexY + 0.34f * scale);
                    Vector3 cPos = On(p.x, p.y, 0.18f * scale);
                    part[Slot.Stone].Tube(new[] { cPos, cPos + new Vector3(s * 0.11f, 0.13f, 0.05f) * scale, cPos + new Vector3(s * 0.16f, 0.21f, 0.02f) * scale },
                        new[] { 0.08f * scale, 0.055f * scale, 0.012f * scale }, 5);
                }

            // Keystone gable finial & iron reliquary cross at the pointed apex.
            Vector3 apex = On(0f, apexY + 0.20f * scale, 0.20f * scale);
            part[Slot.Stone].Box(apex, new Vector3(0.26f, 0.36f, 0.26f) * scale, 0.65f);
            part[Slot.Gilt].Tube(new[] { apex + Vector3.up * (0.12f * scale), apex + Vector3.up * (0.46f * scale) }, new[] { 0.048f * scale, 0.009f * scale }, 6);
            part[Slot.Gilt].Box(apex + Vector3.up * (0.30f * scale), new Vector3(0.24f, 0.048f, 0.048f) * scale);

            // Gothic trefoil cusps tucked gently at the very top arch spandrel (never blocking the sprite!).
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 cusp = On(s * halfW * 0.22f, apexY - 0.14f * scale, 0.12f * scale);
                part[Slot.Gilt].Tube(new[] { On(s * halfW * 0.42f, apexY - 0.36f * scale, 0.10f * scale), cusp, On(0f, apexY - 0.02f * scale, 0.10f * scale) },
                    new[] { 0.032f * scale, 0.042f * scale, 0.032f * scale }, 5);
            }

            // Heavy gothic stone sill ledge + gilt edging at bottom of doorway.
            var sill = new Vector3[9];
            for (int i = 0; i < 9; i++)
            {
                float x = Mathf.Lerp(-halfW * 1.24f, halfW * 1.24f, i / 8f);
                sill[i] = On(x, bottomY - 0.06f * scale, 0.14f * scale);
            }
            part[Slot.Stone].Sweep(sill, Curve.Radii(9, V(0.16f, 0.14f) * scale, V(0.20f, 0.16f) * scale, V(0.16f, 0.14f) * scale), Vector3.up, 8, 0.8f);
            // Slender jamb colonnettes framing left and right sides.
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 bot = On(s * halfW * 1.12f, bottomY, 0.15f * scale);
                Vector3 top = On(s * halfW * 1.12f, springY, 0.15f * scale);
                part[Slot.Gilt].Tube(new[] { bot, top }, new[] { 0.06f * scale, 0.055f * scale }, 8);
                part[Slot.Stone].Box(top + Vector3.up * (0.04f * scale), new Vector3(0.2f, 0.12f, 0.2f) * scale, 1.2f);
            }

            // Four widely spaced slender wrought-iron spear-bars: central window stays wide open for the sprite!
            float[] barXs = { -0.72f, -0.36f, 0.36f, 0.72f };
            for (int i = 0; i < barXs.Length; i++)
            {
                float x = barXs[i] * halfW;
                bool inner = i == 1 || i == 2;
                Part host = inner && movingBars != null ? movingBars : part;
                float topY = ArchTop(x, halfW * 0.99f, springY, apexY);
                float bow = (inner ? 0.24f : 0.08f) * scale;
                float lean = inner ? (i == 1 ? -0.08f : 0.08f) * halfW : 0f;
                Vector3[] barPath = Curve.Through(10,
                    On(x, bottomY - 0.02f * scale, 0.04f * scale),
                    On(x + lean, Mathf.Lerp(bottomY, topY, 0.35f), bow),
                    On(x + lean * 0.8f, Mathf.Lerp(bottomY, topY, 0.68f), bow * 0.85f),
                    On(x, topY + 0.02f * scale, 0.04f * scale));
                host[Slot.DarkMetal].Tube(barPath, Curve.Taper(10, 0.042f * scale, 0.042f * scale), 8);
                // Gothic spear-point collar near the top of each bar.
                Vector3 finial = barPath[7];
                host[Slot.Gilt].Blob(finial, new Vector3(0.055f, 0.09f, 0.055f) * scale, 0f, 0, 5, 6);
            }

            // One low transom bar & draped chain only across the LOWER third so the sprite's torso & face are never blocked.
            float lowY = Mathf.Lerp(bottomY, springY, 0.28f);
            Vector3[] lowBar = Curve.Through(9, On(-halfW * 1.02f, lowY, 0.05f * scale), On(-halfW * 0.35f, lowY, 0.22f * scale), On(halfW * 0.35f, lowY, 0.22f * scale), On(halfW * 1.02f, lowY, 0.05f * scale));
            part[Slot.DarkMetal].Sweep(lowBar, Curve.Radii(9, V(0.045f, 0.03f) * scale, V(0.045f, 0.03f) * scale), Vector3.up, 7, 0.8f);

            // Low draped iron-and-brass chain + heavy gilt-bound reliquary padlock sitting at the lower sill.
            ChainLinks(part[Slot.OldBrass], new[]
            {
                On(-halfW * 1.18f, Mathf.Lerp(bottomY, springY, 0.52f), 0.16f * scale),
                On(-halfW * 0.55f, lowY - 0.06f * scale, 0.28f * scale),
                On(0f, lowY - 0.16f * scale, 0.30f * scale),
                On(halfW * 0.55f, lowY - 0.06f * scale, 0.28f * scale),
                On(halfW * 1.18f, Mathf.Lerp(bottomY, springY, 0.52f), 0.16f * scale),
            }, 0.095f * scale);
            Vector3 lockAt = On(0f, lowY - 0.18f * scale, 0.31f * scale);
            // Gothic shield-shaped iron & gilt reliquary padlock with dark keyhole.
            part[Slot.DarkMetal].Box(lockAt, new Vector3(0.28f, 0.24f, 0.13f) * scale, 0.85f);
            part[Slot.DarkMetal].Box(lockAt + Vector3.down * (0.14f * scale), new Vector3(0.24f, 0.10f, 0.12f) * scale, 0.25f);
            part[Slot.Gilt].Box(lockAt + Vector3.forward * (0.015f * scale), new Vector3(0.32f, 0.055f, 0.14f) * scale);
            part[Slot.Gilt].Box(lockAt + Vector3.forward * (0.015f * scale), new Vector3(0.055f, 0.28f, 0.14f) * scale);
            part[Slot.Gilt].Tube(Curve.Through(7, lockAt + new Vector3(-0.08f, 0.11f, 0f) * scale, lockAt + new Vector3(-0.07f, 0.26f, 0f) * scale, lockAt + new Vector3(0.07f, 0.26f, 0f) * scale, lockAt + new Vector3(0.08f, 0.11f, 0f) * scale), Curve.Taper(7, 0.028f * scale, 0.028f * scale), 6);
            part[Slot.Shroud].Blob(lockAt + Vector3.forward * (0.072f * scale), new Vector3(0.024f, 0.052f, 0.014f) * scale, 0f, 0, 5, 6);
        }

        /// <summary>Linked metal chain along a curve, lean on triangles.</summary>
        public static void ChainLinks(Shape shape, Vector3[] keys, float link)
        {
            float length = 0f;
            for (int i = 1; i < keys.Length; i++) length += (keys[i] - keys[i - 1]).magnitude;
            int count = Mathf.Max(3, Mathf.RoundToInt(length / (link * 1.55f)));
            Vector3[] path = Curve.Through(count + 1, keys);
            for (int i = 0; i < count; i++)
            {
                Vector3 along = (path[i + 1] - path[i]).normalized;
                Vector3 side = Vector3.Cross(along, Mathf.Abs(along.y) > 0.9f ? Vector3.forward : Vector3.up).normalized;
                if (i % 2 == 1) side = Vector3.Cross(along, side);
                var ring = new Vector3[7];
                for (int k = 0; k <= 6; k++)
                {
                    float a = k % 6 * (Mathf.PI * 2f / 6f);
                    ring[k] = (path[i] + path[i + 1]) * 0.5f + along * (Mathf.Cos(a) * link) + side * (Mathf.Sin(a) * link * 0.54f);
                }
                shape.Tube(ring, Curve.Taper(7, link * 0.2f, link * 0.2f), 4, 0f, 0, false, false);
            }
        }

        /// <summary>A cathedral steam organ pipe: tapering foot, gilt labium mouth, bronze barrel, iron bands and ragged steam mouth.</summary>
        public static void OrganPipe(Part part, Vector3 foot, Vector3 top, float radius, Vector3 mouthDir, Rng rng, bool splitTip = true)
        {
            Vector3 along = (top - foot).normalized;
            float len = (top - foot).magnitude;
            Vector3 knee = foot + along * (len * 0.18f);
            Vector3 back = (mouthDir - along * Vector3.Dot(mouthDir, along)).normalized;
            if (back.sqrMagnitude < 0.01f) back = Vector3.back;
            Vector3 side = Vector3.Cross(along, back).normalized;

            // Conical foot into tall cylindrical bronze organ pipe.
            part[Slot.OldBrass].Tube(new[] { foot, Vector3.Lerp(foot, knee, 0.5f), knee, Vector3.Lerp(knee, top, 0.5f), top },
                new[] { radius * 0.42f, radius * 0.72f, radius, radius * 0.98f, radius * 0.94f }, 12, 0f, 0, true, false);
            // Dark interior hollow at mouth & top.
            part[Slot.Pupil].Tube(new[] { top - along * (radius * 0.6f), top - along * 0.01f }, new[] { radius * 0.8f, radius * 0.82f }, 10, 0f, 0, true, false);
            // Gothic recessed gilt labium (organ pipe mouth) facing backward/outward so it reads unmistakably as an organ pipe.
            Vector3 mouthPos = knee + along * (len * 0.14f) + back * (radius * 0.88f);
            part[Slot.Gilt].Place(mouthPos, Frame.Facing(Vector3.zero, back, along).Euler).Box(Vector3.zero, new Vector3(radius * 1.25f, radius * 1.45f, radius * 0.34f), 0.7f);
            part[Slot.Pupil].Place(mouthPos + back * (radius * 0.14f) - along * (radius * 0.25f), Frame.Facing(Vector3.zero, back, along).Euler).Box(Vector3.zero, new Vector3(radius * 0.95f, radius * 0.42f, radius * 0.18f));
            part[Slot.Gilt].ResetPlace();
            part[Slot.Pupil].ResetPlace();

            // Riveted iron bands clamping the pipe.
            foreach (float f in new[] { 0.22f, 0.64f, 0.91f })
            {
                Vector3 at = foot + along * (len * f);
                Vector3 h = along * (radius * 0.22f);
                part[Slot.DarkMetal].Sweep(new[] { at - h, at - h * 0.6f, at + h * 0.6f, at + h },
                    new[] { V(radius, radius) * 1.04f, V(radius, radius) * 1.14f, V(radius, radius) * 1.14f, V(radius, radius) * 1.04f }, side, 12, 0.6f);
            }
            if (!splitTip) return;
            for (int i = 0; i < 5; i++)
            {
                float a = i * (Mathf.PI * 2f / 5f);
                Vector3 out_ = side * Mathf.Cos(a) + back * Mathf.Sin(a);
                part[Slot.OldBrass].Leaf(top + out_ * (radius * 0.92f), along + out_ * rng.Range(-0.12f, 0.22f), out_, rng.Range(0.12f, 0.28f) * (radius / 0.2f), radius * rng.Range(0.75f, 1.15f));
            }
        }

        /// <summary>A cluster of melted church candles with pooled wax and warm glowing flame wicks.</summary>
        public static void CandleCluster(Part part, Vector3 basePos, float scale, int count, Rng rng, Action<Vector3, float> onFlame = null)
        {
            part[Slot.Wax].Blob(basePos + Vector3.up * (0.04f * scale), new Vector3(0.32f, 0.11f, 0.28f) * scale, 0.35f, (int)(basePos.x * 13f + 7f), 6, 10);
            for (int i = 0; i < count; i++)
            {
                float a = i * 2.39996f + rng.Range(-0.2f, 0.2f);
                float dist = (i == 0 ? 0f : rng.Range(0.11f, 0.23f)) * scale;
                float r = rng.Range(0.055f, 0.088f) * scale;
                float h = rng.Range(0.28f, 0.62f) * scale * (i == 0 ? 1.2f : 1f);
                Vector3 root = basePos + new Vector3(Mathf.Cos(a) * dist, 0.02f * scale, Mathf.Sin(a) * dist);
                Vector3 tilt = new Vector3(rng.Signed() * 0.05f, 0f, rng.Signed() * 0.05f) * scale;
                Vector3 tip = root + Vector3.up * h + tilt;
                part[Slot.Wax].Tube(new[] { root, Vector3.Lerp(root, tip, 0.55f), tip }, new[] { r * 1.15f, r, r * 0.92f }, 7, 0.14f, i + 3);
                // Melted wax drip bead on the side.
                part[Slot.Wax].Blob(Vector3.Lerp(root, tip, 0.72f) + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (r * 0.92f), new Vector3(r * 0.45f, h * 0.22f, r * 0.45f), 0.15f, i + 9, 5, 6);
                // Flame teardrop or animated flame callback.
                if (i < 4)
                {
                    if (onFlame != null) onFlame(tip + Vector3.up * (0.015f * scale), scale * rng.Range(0.85f, 1.15f));
                    else part[Slot.Lantern].Blob(tip + Vector3.up * (0.085f * scale), new Vector3(0.036f, 0.088f, 0.036f) * scale, 0f, 0, 5, 6);
                }
            }
        }

        /// <summary>A pointed gothic leaded stained-glass lancet window set inside a carved stone frame.</summary>
        public static void LancetWindow(Part part, Vector3 center, Vector3 forward, Vector3 up, float halfW, float halfH, float frameThick)
        {
            Frame f = Frame.Facing(center, forward, up);
            Vector3 At(float x, float y, float z) => f.Point(new Vector3(x, y, z));
            float spring = halfH * 0.25f;

            // Glowing stained glass pane inside the pointed lancet.
            part[Slot.Glass].Surface(8, 8, false, (u, v) =>
            {
                float x = Mathf.Lerp(-halfW, halfW, u);
                float top = ArchTop(x, halfW, spring, halfH);
                float y = Mathf.Lerp(-halfH, top, v);
                return At(x, y, 0.01f);
            }, At(0f, 0f, -2f), null, 1.2f, 2f);

            // Stone pointed frame molding around the lancet.
            const int steps = 18;
            var path = new Vector3[steps + 1];
            var rad = new Vector2[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                Vector2 p = ArchOutline(i / (float)steps, halfW * 1.04f, -halfH, spring, halfH * 1.06f);
                path[i] = At(p.x, p.y, frameThick * 0.45f);
                rad[i] = V(frameThick, frameThick * 0.85f);
            }
            part[Slot.Stone].Sweep(path, rad, f.Z, 7, 0.8f);
            // Stone sill & central iron Y-tracery mullion.
            part[Slot.Stone].Place(At(0f, -halfH, frameThick * 0.4f), f.Euler).Box(Vector3.zero, new Vector3(halfW * 2.4f, frameThick * 1.5f, frameThick * 1.6f));
            part[Slot.Stone].ResetPlace();
            part[Slot.DarkMetal].Tube(new[] { At(0f, -halfH, frameThick * 0.22f), At(0f, spring, frameThick * 0.22f) }, new[] { frameThick * 0.32f, frameThick * 0.32f }, 6);
            for (int s = -1; s <= 1; s += 2)
                part[Slot.DarkMetal].Tube(new[] { At(0f, spring, frameThick * 0.22f), At(s * halfW * 0.65f, Mathf.Lerp(spring, halfH, 0.58f), frameThick * 0.22f) }, new[] { frameThick * 0.28f, frameThick * 0.24f }, 5);
        }

        /// <summary>Deeply pleated, two-sided gothic liturgical cloth panel with a torn ragged hem and optional gilt embroidered borders.</summary>
        public static void PleatedDrape(Part part, Vector3 topCenter, Vector3 across, Vector3 outward, float topW, float botW, float length,
            int folds, float foldDepth, float flareOut, int seed, bool giltBorders = true)
        {
            across = across.normalized;
            outward = (outward - across * Vector3.Dot(outward, across)).normalized;
            Vector3 down = Vector3.Cross(outward, across).normalized;
            if (down.y > 0f) down = -down;

            Vector3 Point(float u, float v)
            {
                float s = u * 2f - 1f;
                // Jagged torn bottom hem shaped directly into vertex reach (never a flat skirt edge!).
                float tear = 1f - Mathf.Pow(Noise.Value(u * 7.5f + seed * 3.1f, seed * 1.7f), 1.6f) * 0.26f;
                float sideNotch = Mathf.Abs(s) > 0.72f ? 0.92f : 1f;
                float reach = length * v * Mathf.Lerp(1f, tear * sideNotch, v * v);
                float width = Mathf.Lerp(topW, botW, v * 0.85f) * 0.5f;
                float pleat = Mathf.Sin(u * Mathf.PI * 2f * folds + seed) * foldDepth * (0.35f + 0.65f * v);
                float billow = flareOut * (v * v * 0.8f + v * 0.2f) + (Noise.Value(u * 4f + seed, v * 3f) - 0.5f) * foldDepth * 0.5f * v;
                return topCenter + across * (s * width) + down * reach + outward * (pleat + billow);
            }

            part[Slot.Shroud].Surface(folds * 4 + 2, 10, false, Point, topCenter + down * (length * 0.5f) - outward * 5f, null, 1.4f, 1.8f);

            if (!giltBorders) return;
            // Raised tarnished gilt brocade trim along left and right edges so folds catch light cleanly.
            foreach (float uEdge in new[] { 0.04f, 0.96f })
            {
                var trim = new Vector3[9];
                for (int i = 0; i <= 8; i++) trim[i] = Point(uEdge, i / 8f * 0.94f) + outward * 0.015f;
                part[Slot.Gilt].Tube(trim, Curve.Taper(9, foldDepth * 0.34f, foldDepth * 0.24f), 6);
            }
        }

        /// <summary>
        /// Thick, wet, muscular eldritch tentacle lined with distinct suction cups so it never reads as a root or claw.
        /// </summary>
        public static void Tentacle(Part part, Vector3[] path, float baseR, float tipR, Vector3 suckerSide, int sides = 10, int suckerCount = 9)
        {
            int n = path.Length;
            var radii = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)(n - 1);
                // Muscular swelling near root, sleek tapering whip tip
                float swell = 1f + 0.14f * Mathf.Sin(t * Mathf.PI * 2.2f) * (1f - t);
                radii[i] = Mathf.Lerp(baseR, tipR, Mathf.Pow(t, 0.85f)) * swell;
            }
            part[Slot.Flesh].Tube(path, radii, sides, 0.08f, (int)(path[0].x * 17f + 3f), true, true, 1.4f);

            // Distinct double-row staggered muscular suction cups along the front/underside.
            for (int k = 1; k <= suckerCount; k++)
            {
                float t = Mathf.Lerp(0.14f, 0.88f, (k - 1f) / Mathf.Max(1, suckerCount - 1));
                float idxF = t * (n - 1);
                int i0 = Mathf.Min(n - 2, Mathf.FloorToInt(idxF));
                float frac = idxF - i0;
                Vector3 pos = Vector3.Lerp(path[i0], path[i0 + 1], frac);
                Vector3 fwd = (path[i0 + 1] - path[i0]).normalized;
                Vector3 out_ = (suckerSide - fwd * Vector3.Dot(suckerSide, fwd)).normalized;
                if (out_.sqrMagnitude < 0.01f) out_ = Vector3.forward;
                Vector3 side = Vector3.Cross(fwd, out_).normalized;
                float r = Mathf.Lerp(radii[i0], radii[i0 + 1], frac);
                float stagger = (k % 2 == 0 ? 1f : -1f) * 0.34f;
                Vector3 cupDir = (out_ + side * stagger).normalized;
                Vector3 cupPos = pos + cupDir * (r * 0.88f);
                float cupR = r * 0.44f;
                // Fleshy raised rim + pale bone/cartilage inner sucker disc
                part[Slot.Flesh].Blob(cupPos, Vector3.one * cupR, 0f, 0, 5, 7);
                part[Slot.OldBone].Blob(cupPos + cupDir * (cupR * 0.55f), Vector3.one * (cupR * 0.62f), 0f, 0, 4, 6);
            }
        }

        /// <summary>One large, wet, staring eldritch eye with fleshy lids, glowing amber eyeball and dark vertical slit pupil.</summary>
        public static void EldritchEye(Part part, Vector3 pos, Vector3 forward, Vector3 up, float radius, float lidOpen = 0.72f)
        {
            Frame f = Frame.Facing(pos, forward, up);
            // Glowing fiery amber eyeball
            part[Slot.Eye].Blob(pos, Vector3.one * radius, 0f, 0, 10, 14);
            // Dark vertical slit pupil sitting proud on the front cornea
            part[Slot.Pupil].Place(f.Point(Vector3.forward * (radius * 0.92f)), f.Euler)
                .Blob(Vector3.zero, new Vector3(radius * 0.22f, radius * 0.68f, radius * 0.16f), 0f, 0, 6, 8);
            part[Slot.Pupil].ResetPlace();
            // Thick wet fleshy upper & lower eyelids embracing the eye so it never reads as a floating white dot
            for (int lid = -1; lid <= 1; lid += 2)
            {
                var lidPath = new Vector3[7];
                var lidRad = new float[7];
                for (int i = 0; i < 7; i++)
                {
                    float u = i / 6f * 2f - 1f;
                    float arc = Mathf.Cos(u * Mathf.PI * 0.5f);
                    float x = u * radius * 1.16f;
                    float y = lid * radius * (0.15f + lidOpen * 0.72f * arc);
                    float z = Mathf.Sqrt(Mathf.Max(0.05f, 1f - u * u * 0.72f)) * radius * 0.92f;
                    lidPath[i] = f.Point(new Vector3(x, y, z));
                    lidRad[i] = radius * Mathf.Lerp(0.14f, 0.28f, arc);
                }
                part[Slot.Flesh].Tube(lidPath, lidRad, 6);
            }
        }

        /// <summary>Sculpted pale funerary weeping saint mask relief inside a pointed gothic stone tabernacle canopy.</summary>
        public static void CarvedSaintRelief(Part part, Vector3 pos, Vector3 forward, Vector3 up, float size, bool halo = true)
        {
            Frame f = Frame.Facing(pos, forward, up);
            Vector3 At(float x, float y, float z) => f.Point(new Vector3(x, y, z) * size);
            float faceScale = size * 3.85f;

            // Recessed matte dark niche back
            part[Slot.Shroud].Place(At(0f, 0.02f, -0.02f), f.Euler).Blob(Vector3.zero, new Vector3(0.46f, 0.68f, 0.10f) * size, 0f, 0, 6, 8);
            part[Slot.Shroud].ResetPlace();
            // Genuine sculpted funerary saint face (from Face.Skin) in pale ossuary ivory-stone!
            Face.Skin(part[Slot.OldBone].Place(At(0f, -0.45f, -0.04f), f.Euler, faceScale), 0.14f, 0f, 28, 24, 3f, p => p.z > 0.01f);
            part[Slot.OldBone].ResetPlace();
            // Weeping dark tear tracks running from the closed saint eyelids down the pale sculpted cheeks.
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 e = Face.Front(s * Face.EyeSpread, Face.EyeHeight, 0.14f);
                Vector3 p0 = f.Point(new Vector3(0f, -0.45f, -0.04f) * size + e * faceScale + Vector3.forward * (0.02f * size));
                Vector3 p1 = p0 - f.Y * (0.17f * size) + f.X * (-s * 0.02f * size);
                Vector3 p2 = p0 - f.Y * (0.34f * size) - f.Z * (0.04f * size);
                part[Slot.DarkMetal].Tube(new[] { p0, p1, p2 }, new[] { 0.026f * size, 0.020f * size, 0.009f * size }, 5);
            }
            // Pointed gothic stone canopy hood, jambs & spire finial framing the carved saint.
            var arch = new Vector3[15];
            for (int i = 0; i <= 14; i++)
            {
                Vector2 p = ArchOutline(i / 14f, 0.48f, -0.56f, 0.18f, 0.80f);
                arch[i] = At(p.x, p.y, 0.22f);
            }
            part[Slot.Stone].Sweep(arch, Curve.Radii(15, V(0.10f, 0.12f) * size, V(0.10f, 0.12f) * size), f.Z, 6, 1f);
            part[Slot.Stone].Place(At(0f, 0.88f, 0.22f), f.Euler).Box(Vector3.zero, new Vector3(0.20f, 0.28f, 0.20f) * size, 0.12f);
            part[Slot.Stone].Place(At(0f, -0.58f, 0.18f), f.Euler).Box(Vector3.zero, new Vector3(1.06f, 0.14f, 0.34f) * size, 0.85f);
            part[Slot.Stone].ResetPlace();
            if (!halo) return;
            var nimbus = new Vector3[11];
            for (int i = 0; i <= 10; i++)
            {
                float a = Mathf.Lerp(-120f, 120f, i / 10f) * Mathf.Deg2Rad;
                nimbus[i] = At(Mathf.Sin(a) * 0.42f, 0.16f + Mathf.Cos(a) * 0.42f, 0.06f);
            }
            part[Slot.Gilt].Tube(nimbus, Curve.Taper(11, 0.044f * size, 0.044f * size), 6);
        }

        /// <summary>Stepped architectural gothic stone buttress pier with beveled plinths, stringcourses and crocketed pinnacle cap.</summary>
        public static void ButtressPier(Part part, Vector3 basePos, Vector3 forward, Vector3 up, float width, float depth, float height, bool pinnacle = true)
        {
            Frame f = Frame.Facing(basePos, forward, up);
            Vector3 At(float x, float y, float z) => f.Point(new Vector3(x, y, z));
            // Three stepped setbacks narrowing slightly upward like a real cathedral buttress
            for (int tier = 0; tier < 3; tier++)
            {
                float y0 = height * tier / 3f, y1 = height * (tier + 1) / 3f, h = y1 - y0;
                float shrink = 1f - tier * 0.16f;
                part[Slot.Stone].Place(At(0f, (y0 + y1) * 0.5f, depth * (0.5f - tier * 0.08f)), f.Euler)
                    .Box(Vector3.zero, new Vector3(width * shrink, h, depth * shrink), 0.94f);
                // Sloped stone weathering cap at each setback
                part[Slot.Stone].Place(At(0f, y1 + 0.04f, depth * (0.52f - tier * 0.08f)), f.Euler)
                    .Box(Vector3.zero, new Vector3(width * shrink * 1.14f, 0.11f, depth * shrink * 1.14f), 0.72f);
                // Gilt accent drip-band on the middle tier
                if (tier == 1)
                    part[Slot.Gilt].Place(At(0f, y1 - 0.03f, depth * (0.52f - tier * 0.08f)), f.Euler)
                        .Box(Vector3.zero, new Vector3(width * shrink * 1.16f, 0.045f, depth * shrink * 1.16f));
            }
            if (pinnacle)
            {
                float pW = width * 0.54f, pH = width * 1.15f;
                part[Slot.Stone].Place(At(0f, height + pH * 0.5f, depth * 0.34f), f.Euler)
                    .Box(Vector3.zero, new Vector3(pW, pH, pW), 0.08f);
                part[Slot.Gilt].Tube(new[] { At(0f, height + pH * 0.92f, depth * 0.34f), At(0f, height + pH * 1.36f, depth * 0.34f) }, new[] { pW * 0.14f, 0.008f }, 5);
            }
            part[Slot.Stone].ResetPlace();
            part[Slot.Gilt].ResetPlace();
        }

        /// <summary>Calls box UV projection once on each gothic surface shape that benefits from even grain.</summary>
        public static void ProjectPart(Part part, float stoneScale = 0.75f)
        {
            if (part.Shapes.TryGetValue(Slot.Stone, out Shape stone)) stone.Project(stoneScale);
            if (part.Shapes.TryGetValue(Slot.Gilt, out Shape gilt)) gilt.Project(stoneScale * 1.35f);
            if (part.Shapes.TryGetValue(Slot.Flesh, out Shape flesh)) flesh.Project(stoneScale * 1.15f);
            if (part.Shapes.TryGetValue(Slot.OldBone, out Shape bone)) bone.Project(stoneScale * 1.25f);
            if (part.Shapes.TryGetValue(Slot.Wax, out Shape wax)) wax.Project(stoneScale * 1.6f);
        }
    }
}
