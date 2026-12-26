using System.Collections.Generic;
using UnityEngine;

namespace DarkMarsh
{
    /// <summary>
    /// Living wood fused with masonry in the Shaft: the 25 m top drowned marsh around the sinkhole,
    /// house-thick roots weaving through the cathedral walls until you cannot tell which holds up which,
    /// and the colossal pulsing Root Bridge crossing the 34 m abyss.
    /// </summary>
    public static class ShaftRoots
    {
        /// <summary>Builds the drowned top marsh ground ring (r = 16.5 m to 60 m) and cracked stone sinkhole coping.</summary>
        public static void BuildTopMarsh(Part marsh)
        {
            // Radial annular marsh floor surrounding the 34 m sinkhole, ending cleanly at the stone coping collar (no stretched clay skirt!).
            const int rings = 22, slices = 72;
            marsh[Slot.Mud].Surface(slices, rings, true, (u, v) =>
            {
                float rad = u * Mathf.PI * 2f;
                float rim = ShaftMap.RimRadius(rad);
                float r = v < 0.06f
                    ? Mathf.Lerp(rim - 0.18f, rim + 0.12f, v / 0.06f)
                    : Mathf.Lerp(rim + 0.12f, ShaftMap.MarshVisualOuter, Mathf.Pow((v - 0.06f) / 0.94f, 1.45f));
                float x = Mathf.Cos(rad) * r, z = Mathf.Sin(rad) * r;
                float y = v < 0.06f ? Mathf.Lerp(-0.42f, ShaftMap.MarshHeight(x, z), v / 0.06f) : ShaftMap.MarshHeight(x, z);
                return new Vector3(x, y, z);
            }, new Vector3(0f, -60f, 0f), null, 24f, 12f);

            // Carved dark stone rim-throat collar lining the upper 3.2 m below the lip so looking up shows gothic stonework, never bare clay!
            marsh[Slot.Stone].Surface(48, 4, true, (u, v) =>
            {
                float rad = u * Mathf.PI * 2f;
                float rim = ShaftMap.RimRadius(rad);
                float ledge = Mathf.Sin(u * Mathf.PI * 2f * 24f) * 0.14f;
                float r = rim - Mathf.Lerp(0.15f, -0.35f, v) + ledge;
                float y = Mathf.Lerp(-0.08f, -3.2f, v);
                return new Vector3(Mathf.Cos(rad) * r, y, Mathf.Sin(rad) * r);
            }, new Vector3(0f, -2f, 0f), null, 18f, 2f);

            // Broken carved gothic coping stones & weathered parapet stubs ringing the sinkhole lip.
            var rng = new Rng(5100);
            for (int i = 0; i < 36; i++)
            {
                float deg = i * 10f + rng.Signed() * 1.8f;
                // Keep the South stair entry throat clear for easy walking onto Flight 1.
                if (Mathf.Abs(Mathf.DeltaAngle(deg, -90f)) < 12f) continue;
                float rad = deg * Mathf.Deg2Rad;
                float rim = ShaftMap.RimRadius(rad);
                Vector3 at = new Vector3(Mathf.Cos(rad) * (rim + 0.35f), ShaftMap.MarshHeight(Mathf.Cos(rad) * rim, Mathf.Sin(rad) * rim), Mathf.Sin(rad) * (rim + 0.35f));
                Vector3 inward = ShaftStone.Inward(deg);
                Frame f = Frame.Facing(at, inward, Vector3.up);
                // Cracked tilted gothic curb slab.
                marsh[Slot.Stone].Place(at + Vector3.down * 0.06f, f.Euler + new Vector3(rng.Range(-10f, 16f), rng.Signed() * 8f, rng.Signed() * 12f))
                    .Box(Vector3.zero, new Vector3(rng.Range(1.8f, 2.7f), rng.Range(0.32f, 0.56f), rng.Range(0.95f, 1.45f)), 0.88f);
                marsh[Slot.Stone].ResetPlace();

                // Every fourth rim block rises into a ruined buttress stub or broken gothic pinnacle framing the sky.
                if (i % 4 == 1)
                {
                    float h = rng.Range(2.2f, 5.4f);
                    GothicCraft.ButtressPier(marsh, at + inward * -0.45f + Vector3.down * 0.4f, inward, Vector3.up, rng.Range(0.95f, 1.35f), 1.15f, h, rng.Next() < 0.55f);
                }
            }

            // Reed clumps ringing the wet marsh rim, plus ancient mossy flagstone approach slabs & broken marsh columns.
            var reedRng = new Rng(5200);
            foreach (MarshMap.Spot spot in ShaftMap.MarshReeds())
                Props.ReedClump(marsh[spot.Kind == 1 ? Slot.DeadReed : Slot.Reed], spot, reedRng);

            // Weathered gothic approach flagstones & sunken carved rim ruins leading the hunter from the marsh to the chasm edge.
            for (int i = 0; i < 9; i++)
            {
                float z = Mathf.Lerp(-26.8f, -18.2f, i / 8f);
                float x = Mathf.Sin(i * 1.3f) * 0.85f;
                float y = Mathf.Max(0.04f, ShaftMap.MarshHeight(x, z));
                marsh[Slot.Stone].Place(new Vector3(x, y - 0.06f, z), new Vector3(rng.Signed() * 3f, rng.Range(-12f, 12f), rng.Signed() * 3f))
                    .Box(Vector3.zero, new Vector3(rng.Range(1.4f, 2.3f), 0.18f, rng.Range(0.9f, 1.4f)), 0.92f);
            }
            marsh[Slot.Stone].ResetPlace();
            // Two leaning mossy gothic gate piers flanking the south approach, framing the hunter's first view into the Shaft.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 baseAt = new Vector3(side * 4.4f, ShaftMap.MarshHeight(side * 4.4f, -20.6f) - 0.25f, -20.6f);
                GothicCraft.ButtressPier(marsh, baseAt, new Vector3(-side * 0.35f, 0f, 1f).normalized, Vector3.up, 1.05f, 1.05f, side > 0 ? 4.4f : 3.2f, side > 0);
            }
        }

        /// <summary>
        /// Builds house-thick gnarled living roots (1.4 m to 3.4 m radius) weaving in and out of the masonry walls
        /// from the marsh lip down 130 m toward the underground city, fused with stone ribs and trailing wet tendrils.
        /// Every root starts and ends buried deep inside masonry so no blunt cut cylinders float in open air.
        /// </summary>
        public static void BuildWallRoots(Part roots)
        {
            var rng = new Rng(6100);
            for (int i = 0; i < 16; i++)
            {
                float startDeg = i * 22.5f + rng.Range(-5f, 5f);
                float startY = i < 9 ? rng.Range(-2.5f, -15f) : rng.Range(-28f, -68f);
                float drop = rng.Range(42f, 84f);
                float twist = rng.Signed() * rng.Range(28f, 68f);
                float baseR = i % 3 == 0 ? rng.Range(1.85f, 2.85f) : rng.Range(1.05f, 1.85f);
                int segs = 22;
                var path = new Vector3[segs];
                var radii = new float[segs];
                for (int k = 0; k < segs; k++)
                {
                    float t = k / (segs - 1f);
                    float y = startY - t * drop;
                    float deg = startDeg + twist * t + Mathf.Sin(t * 7.5f + i) * 6f;
                    // Smoothly emerge from stone, weave in and out of arches, then plunge back into stone at both ends!
                    float endBury = Mathf.Sin(t * Mathf.PI);
                    float weave = Mathf.Sin(t * Mathf.PI * 2.5f + i * 1.1f) * 0.5f + 0.5f;
                    float lift = Mathf.Lerp(-2.6f, Mathf.Lerp(-0.7f, 1.55f, weave), Mathf.Pow(endBury, 0.55f));

                    // Keep the Wax Chapel, Sealed Door, Bell Ledge and Hidden Camp cleanly unobstructed!
                    float chapelOff = Mathf.Abs(Mathf.DeltaAngle(deg, 0f));
                    float doorOff = Mathf.Abs(Mathf.DeltaAngle(deg, -90f));
                    float bellOff = Mathf.Abs(Mathf.DeltaAngle(deg, 180f));
                    float campOff = Mathf.Abs(Mathf.DeltaAngle(deg, ShaftMap.CampDeg));
                    if (chapelOff < 28f && y > ShaftMap.ChapelY - 4f && y < ShaftMap.ChapelY + 12f) lift = -3.2f;
                    if (doorOff < 26f && y > ShaftMap.DoorY - 3f && y < ShaftMap.DoorY + 14f) lift = -3.0f;
                    if (bellOff < 24f && y > ShaftMap.BellY - 4f && y < ShaftMap.BellY + 9f) lift = -2.4f;
                    if (campOff < 18f && y > ShaftMap.CampY - 3f) lift = -3.4f;
                    if (y > -42f && lift > 0.35f) lift = Mathf.Min(lift, 0.45f);

                    path[k] = ShaftStone.WallPoint(deg, y, lift);
                    float swell = 1f + 0.14f * Mathf.Sin(t * 14f + i);
                    radii[k] = baseR * Mathf.Lerp(0.35f, 1f, Mathf.Pow(endBury, 0.35f)) * Mathf.Lerp(1.1f, 0.52f, t) * swell;
                }
                Slot bark = i % 3 == 0 ? Slot.WetBark : Slot.Bark;
                roots[bark].Tube(path, radii, 12, 0.28f, 600 + i * 7, true, true, 0.14f);

                // Branching secondary wet root tendons plunging cleanly out of the main trunk into the abyss.
                for (int m = 5; m < segs - 5; m += 6)
                {
                    Vector3 at = path[m];
                    float rr = radii[m];
                    if (at.x > 14f && Mathf.Abs(at.z) < 5f && at.y > ShaftMap.ChapelY - 2f && at.y < ShaftMap.ChapelY + 10f) continue;
                    Vector3 tip = at + new Vector3(rng.Signed() * 2.2f, -rng.Range(9f, 20f), rng.Signed() * 2.2f);
                    Vector3 mid = Vector3.Lerp(at, tip, 0.48f) + new Vector3(-at.x, 0f, -at.z).normalized * rng.Range(0.4f, 1.3f);
                    roots[Slot.WetBark].Tube(Curve.Through(9, at, mid, tip), Curve.Taper(9, rr * 0.34f, 0.05f), 7, 0.22f, i * 29 + m, true, true);
                }
            }

            // Massive rim roots clawing out of the marsh mud and plunging over the sinkhole lip into the upper gothic arches.
            for (int i = 0; i < 14; i++)
            {
                float deg = i * (360f / 14f) + 12f;
                if (Mathf.Abs(Mathf.DeltaAngle(deg, -90f)) < 18f) continue;
                float rad = deg * Mathf.Deg2Rad;
                float rim = ShaftMap.RimRadius(rad);
                Vector3 p0 = new Vector3(Mathf.Cos(rad) * (rim + 9.5f), ShaftMap.MarshHeight(Mathf.Cos(rad) * (rim + 9.5f), Mathf.Sin(rad) * (rim + 9.5f)) - 0.55f, Mathf.Sin(rad) * (rim + 9.5f));
                Vector3 p1 = new Vector3(Mathf.Cos(rad) * (rim + 2.4f), 0.75f + rng.Range(0f, 0.85f), Mathf.Sin(rad) * (rim + 2.4f));
                Vector3 p2 = ShaftStone.WallPoint(deg + rng.Signed() * 3f, -3.5f, 0.72f);
                Vector3 p3 = ShaftStone.WallPoint(deg + rng.Signed() * 6f, -15f - rng.Range(0f, 10f), -0.6f);
                float r0 = rng.Range(0.58f, 1.15f);
                roots[Slot.WetBark].Tube(Curve.Through(16, p0, p1, p2, p3), Curve.Taper(16, r0, r0 * 0.16f), 10, 0.30f, 700 + i, true, true);
            }

            // Delicate curved hanging rootlets hugging close to the upper arches (never stiff vertical sticks mid-air!).
            for (int i = 0; i < 28; i++)
            {
                float deg = rng.Range(0f, 360f);
                float y = rng.Range(-2f, -68f);
                if (Mathf.Abs(Mathf.DeltaAngle(deg, 0f)) < 26f && y > ShaftMap.ChapelY - 2f && y < ShaftMap.ChapelY + 12f) continue;
                Vector3 top = ShaftStone.WallPoint(deg, y, rng.Range(0.25f, 0.72f));
                float len = rng.Range(3.2f, 9.5f);
                Vector3 swayA = ShaftStone.Inward(deg) * rng.Range(-0.1f, 0.55f) + new Vector3(rng.Signed() * 0.65f, -len * 0.35f, rng.Signed() * 0.65f);
                Vector3 swayB = ShaftStone.Inward(deg) * rng.Range(0.1f, 0.85f) + new Vector3(rng.Signed() * 0.9f, -len * 0.72f, rng.Signed() * 0.9f);
                Vector3 bot = top + Vector3.down * len + new Vector3(rng.Signed() * 0.6f, 0f, rng.Signed() * 0.6f);
                roots[Slot.WetBark].Tube(Curve.Through(9, top, top + swayA, top + swayB, bot), Curve.Taper(9, rng.Range(0.08f, 0.14f), 0.012f), 5, 0.16f, i, true, true);
            }
        }

        /// <summary>
        /// Builds the living cross-shaft Root Bridge of the Drowned King at Y = -20.5 m (North to South, 34 m span),
        /// plus recessed organic sap veins so its violet-pale living pulse beats in sync with the hunter's heartbeat.
        /// </summary>
        public static void BuildRootBridge(Part bridge, Part pulseVeins)
        {
            const int segs = 40;
            var spine = new Vector3[segs];
            var radii = new Vector2[segs];
            for (int i = 0; i < segs; i++)
            {
                float t = i / (segs - 1f);
                Vector3 c = ShaftMap.RootBridgePoint(t);
                float hw = ShaftMap.RootBridgeHalfWidth(t);
                spine[i] = c + Vector3.down * (hw * 0.72f);
                radii[i] = new Vector2(hw * 1.15f, hw * 0.88f);
            }
            bridge[Slot.Bark].Sweep(spine, radii, Vector3.right, 16, 0.24f, true, true);

            // Six twisted gnarled bark-ridges braided smoothly along the main root span.
            var rng = new Rng(7700);
            for (int s = 0; s < 6; s++)
            {
                var strand = new Vector3[segs];
                var srad = new float[segs];
                float phase = s * (Mathf.PI * 2f / 6f);
                for (int i = 0; i < segs; i++)
                {
                    float t = i / (segs - 1f);
                    Vector3 c = ShaftMap.RootBridgePoint(t);
                    float hw = ShaftMap.RootBridgeHalfWidth(t);
                    float a = phase + t * Mathf.PI * 2.8f;
                    float xOff = Mathf.Cos(a) * (hw * 0.92f);
                    float yOff = -hw * 0.74f + Mathf.Sin(a) * (hw * 0.58f);
                    if (yOff > -0.22f) yOff = -0.22f;
                    strand[i] = c + new Vector3(xOff, yOff, 0f);
                    srad[i] = Mathf.Lerp(0.48f, 0.28f, Mathf.Sin(t * Mathf.PI)) * rng.Range(0.88f, 1.12f);
                }
                bridge[s % 2 == 0 ? Slot.Bark : Slot.WetBark].Tube(strand, srad, 8, 0.26f, 770 + s, true, true, 0.25f);
            }

            // Flared root buttresses gripping both the North and South walls + broken masonry chunks caught in the wood!
            for (int end = 0; end < 2; end++)
            {
                float t0 = end == 0 ? 0f : 1f;
                float dir = end == 0 ? -1f : 1f;
                Vector3 anchor = ShaftMap.RootBridgePoint(t0);
                for (int b = 0; b < 6; b++)
                {
                    float spread = (b - 2.5f) * 1.15f;
                    float dy = (b % 2 == 0 ? 1f : -1f) * rng.Range(1.8f, 4.8f);
                    Vector3 p0 = anchor + new Vector3(spread * 0.35f, -0.5f, dir * 2.8f);
                    Vector3 p1 = anchor + new Vector3(spread, dy * 0.55f, -dir * 0.4f);
                    Vector3 p2 = anchor + new Vector3(spread * 1.45f, dy, -dir * 1.4f);
                    bridge[Slot.WetBark].Tube(Curve.Through(9, p0, p1, p2), Curve.Taper(9, 0.68f, 0.16f), 8, 0.28f, end * 11 + b, true, true);
                }
                bridge[Slot.Stone].Place(anchor + new Vector3(1.5f, -1.1f, dir * 2.2f), new Vector3(18f, 24f, -14f))
                    .Box(Vector3.zero, new Vector3(1.1f, 0.85f, 1.3f), 0.86f);
                bridge[Slot.Stone].ResetPlace();
            }

            // Hanging wet rootlets draping beneath the bridge over the glowing abyss.
            for (int i = 0; i < 24; i++)
            {
                float t = rng.Range(0.08f, 0.92f);
                Vector3 c = ShaftMap.RootBridgePoint(t);
                float hw = ShaftMap.RootBridgeHalfWidth(t);
                Vector3 root = c + new Vector3(rng.Signed() * hw * 0.78f, -hw * 1.25f, 0f);
                float drop = rng.Range(3.2f, 11.0f);
                bridge[Slot.WetBark].Tube(
                    Curve.Through(7, root, root + new Vector3(rng.Signed() * 0.35f, -drop * 0.5f, rng.Signed() * 0.35f), root + new Vector3(rng.Signed() * 0.6f, -drop, rng.Signed() * 0.6f)),
                    Curve.Taper(7, rng.Range(0.07f, 0.16f), 0.015f), 5, 0.15f, i, true, true);
            }

            // Thin, organic, recessed living violet sap veins meandering inside the lower bark creases (never thick guardrails!).
            for (int side = -1; side <= 1; side += 2)
            {
                var vein = new Vector3[segs];
                var vrad = new float[segs];
                for (int i = 0; i < segs; i++)
                {
                    float t = i / (segs - 1f);
                    Vector3 c = ShaftMap.RootBridgePoint(t);
                    float hw = ShaftMap.RootBridgeHalfWidth(t);
                    float w = Mathf.Sin(t * 21f + side * 1.7f) * 0.24f;
                    vein[i] = c + new Vector3(side * (hw * 0.98f), -0.68f + w, 0f);
                    vrad[i] = 0.036f + 0.016f * Mathf.Sin(t * 31f);
                }
                pulseVeins[Slot.Sprite].Tube(vein, vrad, 5, 0f, 0, true, true);
            }
        }
    }
}
