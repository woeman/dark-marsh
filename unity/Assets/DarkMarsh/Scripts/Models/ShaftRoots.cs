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
            // Radial annular marsh floor surrounding the 34 m sinkhole, dipping over the lip into the Shaft.
            const int rings = 22, slices = 72;
            marsh[Slot.Mud].Surface(slices, rings, true, (u, v) =>
            {
                float rad = u * Mathf.PI * 2f;
                float rim = ShaftMap.RimRadius(rad);
                // Exponential radial spacing: crisp detail near the lip, wider further out toward the mist.
                float r = v < 0.08f
                    ? Mathf.Lerp(rim - 0.55f, rim, v / 0.08f)
                    : Mathf.Lerp(rim, ShaftMap.MarshVisualOuter, Mathf.Pow((v - 0.08f) / 0.92f, 1.45f));
                float x = Mathf.Cos(rad) * r, z = Mathf.Sin(rad) * r;
                float y = v < 0.08f ? Mathf.Lerp(-2.6f, ShaftMap.MarshHeight(x, z), v / 0.08f) : ShaftMap.MarshHeight(x, z);
                return new Vector3(x, y, z);
            }, new Vector3(0f, -60f, 0f), null, 24f, 12f);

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

            // Reed clumps ringing the wet marsh rim.
            var reedRng = new Rng(5200);
            foreach (MarshMap.Spot spot in ShaftMap.MarshReeds())
                Props.ReedClump(marsh[spot.Kind == 1 ? Slot.DeadReed : Slot.Reed], spot, reedRng);
        }

        /// <summary>
        /// Builds house-thick gnarled living roots (1.4 m to 3.6 m radius) weaving in and out of the masonry walls
        /// from the marsh lip down 130 m toward the underground city, fused with stone ribs and trailing wet tendrils.
        /// </summary>
        public static void BuildWallRoots(Part roots)
        {
            var rng = new Rng(6100);
            // Eighteen colossal primary root trunks spiralling, plunging and braiding through the cathedral walls.
            for (int i = 0; i < 18; i++)
            {
                float startDeg = i * 20f + rng.Range(-6f, 6f);
                float startY = i < 10 ? rng.Range(1.2f, -14f) : rng.Range(-22f, -68f);
                float drop = rng.Range(38f, 88f);
                float twist = rng.Signed() * rng.Range(34f, 86f);
                // Thickest roots are literally as thick as houses (diameter 3.2 m to 6.8 m!).
                float baseR = i % 3 == 0 ? rng.Range(2.1f, 3.35f) : rng.Range(1.15f, 2.05f);
                int segs = 12;
                var path = new Vector3[segs];
                var radii = new float[segs];
                for (int k = 0; k < segs; k++)
                {
                    float t = k / (segs - 1f);
                    float y = startY - t * drop;
                    float deg = startDeg + twist * t + Mathf.Sin(t * 7.5f + i) * 7f;
                    // Weave IN and OUT of the masonry wall so you cannot tell whether root supports stone or stone supports root!
                    float weave = Mathf.Sin(t * Mathf.PI * rng.Range(2f, 3.2f) + i * 1.1f);
                    float lift = Mathf.Lerp(-1.1f, 1.85f, weave * 0.5f + 0.5f);
                    // Avoid blocking the Wax Chapel mouth, Sealed Door face, or Stair mid-walkway at upper heights.
                    if (y > -44f && y < 0f)
                    {
                        float chapelOff = Mathf.Abs(Mathf.DeltaAngle(deg, 0f));
                        float doorOff = Mathf.Abs(Mathf.DeltaAngle(deg, -90f));
                        if (chapelOff < 24f && y > ShaftMap.ChapelY - 2f && y < ShaftMap.ChapelY + 10f) lift = -1.6f;
                        if (doorOff < 22f && y > ShaftMap.DoorY - 2f && y < ShaftMap.DoorY + 12f) lift = -1.4f;
                        // Stay recessed near stair radius in the upper 42 m except where intentionally framing gaps.
                        if (lift > 0.35f) lift = Mathf.Min(lift, 0.55f);
                    }
                    path[k] = ShaftStone.WallPoint(deg, y, lift);
                    radii[k] = baseR * Mathf.Lerp(1.15f, 0.38f, t * 0.85f) * (1f + 0.16f * Mathf.Sin(t * 15f + i));
                }
                Slot bark = i % 3 == 0 ? Slot.WetBark : Slot.Bark;
                roots[bark].Tube(path, radii, 9, 0.36f, 600 + i * 7, true, true, 0.14f);

                // Fused stone rib collars & mossy burls gripping where the colossal root breaks through the masonry.
                for (int m = 2; m < segs - 2; m += 3)
                {
                    Vector3 at = path[m];
                    float rr = radii[m];
                    roots[Slot.Moss].Blob(at + Vector3.up * (rr * 0.55f), new Vector3(rr * 1.05f, rr * 0.45f, rr * 1.05f), 0.35f, i * 19 + m, 5, 8);
                    // Branching secondary wet root tendon plunging down into the abyss.
                    Vector3 tip = at + new Vector3(rng.Signed() * 3.5f, -rng.Range(10f, 24f), rng.Signed() * 3.5f);
                    Vector3 mid = Vector3.Lerp(at, tip, 0.48f) + new Vector3(-at.x, 0f, -at.z).normalized * rng.Range(0.6f, 2.2f);
                    roots[Slot.WetBark].Tube(Curve.Through(7, at, mid, tip), Curve.Taper(7, rr * 0.38f, 0.07f), 6, 0.24f, i * 29 + m);
                }
            }

            // Massive rim roots clawing out of the marsh mud and plunging over the sinkhole lip into the upper gothic arches.
            for (int i = 0; i < 14; i++)
            {
                float deg = i * (360f / 14f) + 12f;
                if (Mathf.Abs(Mathf.DeltaAngle(deg, -90f)) < 16f) continue;
                float rad = deg * Mathf.Deg2Rad;
                float rim = ShaftMap.RimRadius(rad);
                Vector3 p0 = new Vector3(Mathf.Cos(rad) * (rim + 8.5f), ShaftMap.MarshHeight(Mathf.Cos(rad) * (rim + 8.5f), Mathf.Sin(rad) * (rim + 8.5f)) - 0.3f, Mathf.Sin(rad) * (rim + 8.5f));
                Vector3 p1 = new Vector3(Mathf.Cos(rad) * (rim + 2.2f), 0.9f + rng.Range(0f, 1.1f), Mathf.Sin(rad) * (rim + 2.2f));
                Vector3 p2 = ShaftStone.WallPoint(deg + rng.Signed() * 4f, -3.5f, 0.85f);
                Vector3 p3 = ShaftStone.WallPoint(deg + rng.Signed() * 8f, -15f - rng.Range(0f, 12f), 0.35f);
                float r0 = rng.Range(0.65f, 1.35f);
                roots[Slot.WetBark].Tube(Curve.Through(11, p0, p1, p2, p3), Curve.Taper(11, r0, r0 * 0.22f), 8, 0.34f, 700 + i);
            }

            // Delicate hanging rootlet curtains & moss tendrils dripping off the underside of upper arches.
            for (int i = 0; i < 42; i++)
            {
                float deg = rng.Range(0f, 360f);
                float y = rng.Range(-2f, -72f);
                Vector3 top = ShaftStone.WallPoint(deg, y, rng.Range(0.9f, 2.2f));
                float len = rng.Range(4.5f, 14f);
                Vector3 bot = top + Vector3.down * len + new Vector3(rng.Signed() * 0.6f, 0f, rng.Signed() * 0.6f);
                roots[i % 3 == 0 ? Slot.Moss : Slot.WetBark].Tube(new[] { top, Vector3.Lerp(top, bot, 0.5f), bot }, new[] { rng.Range(0.10f, 0.22f), 0.08f, 0.02f }, 5, 0.18f, i);
            }
        }

        /// <summary>
        /// Builds the living cross-shaft Root Bridge of the Drowned King at Y = -20.5 m (North to South, 34 m span),
        /// plus a separate vein Part so its violet-pale living pulse can beat in sync with the hunter's heartbeat.
        /// </summary>
        public static void BuildRootBridge(Part bridge, Part pulseVeins)
        {
            const int segs = 28;
            var spine = new Vector3[segs];
            var radii = new Vector2[segs];
            for (int i = 0; i < segs; i++)
            {
                float t = i / (segs - 1f);
                Vector3 c = ShaftMap.RootBridgePoint(t);
                float hw = ShaftMap.RootBridgeHalfWidth(t);
                // Flattened walkable crown on top, deep knotted woody belly underneath.
                spine[i] = c + Vector3.down * (hw * 0.72f);
                radii[i] = new Vector2(hw * 1.18f, hw * 0.92f);
            }
            bridge[Slot.WetBark].Sweep(spine, radii, Vector3.right, 14, 0.22f, true, true);

            // Four heavy braided root strands twisting around the main bridge trunk so it feels unmistakably organic & muscular.
            var rng = new Rng(7700);
            for (int s = 0; s < 4; s++)
            {
                var strand = new Vector3[segs];
                var srad = new float[segs];
                float phase = s * Mathf.PI * 0.5f;
                for (int i = 0; i < segs; i++)
                {
                    float t = i / (segs - 1f);
                    Vector3 c = ShaftMap.RootBridgePoint(t);
                    float hw = ShaftMap.RootBridgeHalfWidth(t);
                    float a = phase + t * Mathf.PI * 3.2f;
                    // Keep braided strands tucked along the sides and underside so the top walkway stays cleanly traversable.
                    float xOff = Mathf.Cos(a) * (hw * 0.95f);
                    float yOff = -hw * 0.75f + Mathf.Sin(a) * (hw * 0.58f);
                    if (yOff > -0.18f) yOff = -0.18f;
                    strand[i] = c + new Vector3(xOff, yOff, 0f);
                    srad[i] = Mathf.Lerp(0.55f, 0.34f, Mathf.Sin(t * Mathf.PI)) * rng.Range(0.85f, 1.15f);
                }
                bridge[s % 2 == 0 ? Slot.Bark : Slot.WetBark].Tube(strand, srad, 7, 0.32f, 770 + s, true, true, 0.25f);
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
                    bridge[Slot.WetBark].Tube(Curve.Through(7, p0, p1, p2), Curve.Taper(7, 0.72f, 0.18f), 7, 0.3f, end * 11 + b);
                }
                // Cracked gothic stone blocks lifted and clenched inside the root wood.
                bridge[Slot.Stone].Place(anchor + new Vector3(1.5f, -1.1f, dir * 2.2f), new Vector3(18f, 24f, -14f))
                    .Box(Vector3.zero, new Vector3(1.1f, 0.85f, 1.3f), 0.86f);
                bridge[Slot.Stone].ResetPlace();
            }

            // Hanging wet rootlets & moss draping down beneath the bridge over the glowing abyss.
            for (int i = 0; i < 26; i++)
            {
                float t = rng.Range(0.08f, 0.92f);
                Vector3 c = ShaftMap.RootBridgePoint(t);
                float hw = ShaftMap.RootBridgeHalfWidth(t);
                Vector3 root = c + new Vector3(rng.Signed() * hw * 0.8f, -hw * 1.25f, 0f);
                float drop = rng.Range(3.2f, 11.5f);
                bridge[i % 3 == 0 ? Slot.Moss : Slot.WetBark].Tube(
                    new[] { root, root + new Vector3(rng.Signed() * 0.4f, -drop * 0.5f, rng.Signed() * 0.4f), root + new Vector3(rng.Signed() * 0.7f, -drop, rng.Signed() * 0.7f) },
                    new[] { rng.Range(0.08f, 0.19f), 0.06f, 0.015f }, 5, 0.15f, i);
            }

            // Glowing living sap veins embedded along both flanks of the Root Bridge (animated pulse in ShaftScene!).
            for (int side = -1; side <= 1; side += 2)
            {
                var vein = new Vector3[segs];
                var vrad = new float[segs];
                for (int i = 0; i < segs; i++)
                {
                    float t = i / (segs - 1f);
                    Vector3 c = ShaftMap.RootBridgePoint(t);
                    float hw = ShaftMap.RootBridgeHalfWidth(t);
                    vein[i] = c + new Vector3(side * (hw * 1.06f), -0.34f + Mathf.Sin(t * 18f + side) * 0.18f, 0f);
                    vrad[i] = 0.085f + 0.035f * Mathf.Sin(t * 25f);
                }
                pulseVeins[Slot.Sprite].Tube(vein, vrad, 5, 0f, 0, true, true);
            }
        }
    }
}
