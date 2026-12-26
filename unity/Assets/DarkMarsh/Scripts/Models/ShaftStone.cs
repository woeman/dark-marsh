using System;
using System.Collections.Generic;
using UnityEngine;

namespace DarkMarsh
{
    /// <summary>
    /// Carved gothic stonework of the Shaft: 12-bay x 8-tier inside-out cathedral wall (no section repeating in sight),
    /// broken spiral stair with corbels, cantilevered Bell Ledge and Great Cracked Bell, vaulted Wax Chapel with 240 still
    /// candles, and the three-storey Sealed Door made of closed hands.
    /// </summary>
    public static class ShaftStone
    {
        static Vector2 V(float x, float y) => new Vector2(x, y);

        /// <summary>Point on the curved inner Shaft wall. Lift moves inward toward the Shaft centre.</summary>
        public static Vector3 WallPoint(float deg, float y, float lift = 0f)
        {
            float rad = deg * Mathf.Deg2Rad;
            float r = ShaftMap.WallRadius(y, rad) - lift;
            return new Vector3(Mathf.Cos(rad) * r, y, Mathf.Sin(rad) * r);
        }

        /// <summary>Inward normal pointing from wall at angle deg toward the Shaft centre.</summary>
        public static Vector3 Inward(float deg)
        {
            float rad = deg * Mathf.Deg2Rad;
            return new Vector3(-Mathf.Cos(rad), 0f, -Mathf.Sin(rad));
        }

        /// <summary>Horizontal tangent along the wall in increasing-angle direction.</summary>
        static Vector3 Along(float deg)
        {
            float rad = deg * Mathf.Deg2Rad;
            return new Vector3(-Mathf.Sin(rad), 0f, Mathf.Cos(rad));
        }

        /// <summary>Builds the continuous dark stone backing cylinder and carved 12-bay x 8-tier cathedral wall.</summary>
        public static void BuildShaftWall(Rig rig, Part wall, Part[] pipeRanks)
        {
            // Dark recessed stone masonry shell behind all arcades. Pointed arch cutout matches Wax Chapel exactly (zero sky leak!).
            wall[Slot.Stone].Surface(72, 36, true, (u, v) =>
            {
                float rad = u * Mathf.PI * 2f;
                float y = Mathf.Lerp(0.4f, -158f, v);
                float flute = Mathf.Sin(u * Mathf.PI * 2f * 36f) * 0.14f;
                float r = ShaftMap.WallRadius(y, rad) + 0.55f + flute;
                return new Vector3(Mathf.Cos(rad) * r, y, Mathf.Sin(rad) * r);
            }, Vector3.zero, p =>
            {
                if (p.x > 14.5f && GothicCraft.InArch(p.z, p.y - ShaftMap.ChapelY, 3.82f, -0.3f, 4.4f, 7.90f)) return false;
                if (p.z < -15.5f && GothicCraft.InArch(p.x, p.y - ShaftMap.DoorY, 2.72f, -0.3f, 6.2f, 10.55f)) return false;
                float campDegOff = Mathf.DeltaAngle(Mathf.Atan2(p.z, p.x) * Mathf.Rad2Deg, ShaftMap.CampDeg);
                if (Mathf.Abs(campDegOff) < 11.5f && GothicCraft.InArch(campDegOff * 0.295f, p.y - ShaftMap.CampY, 3.05f, -0.25f, 2.75f, 4.85f)) return false;
                return true;
            }, 18f, 24f);

            // Twelve monumental clustered rib-pier columns offset by +15 deg (15, 45, 75, ...) so bays centre cleanly on
            // East (0 deg, Wax Chapel), South (-90/270 deg, Sealed Door), West (180 deg, Bell Ledge) and North (90 deg, Root Bridge)!
            for (int b = 0; b < ShaftMap.Bays; b++)
            {
                float deg = b * (360f / ShaftMap.Bays) + 15f;
                BuildClusteredPier(wall, deg, b);
            }

            // Nine carved horizontal stringcourses & thoracic rib cornices dividing the 8 vertical tiers.
            float[] tierY = TierHeights();
            for (int t = 0; t < tierY.Length; t++)
                BuildCorniceRing(wall, tierY[t], t);

            // Populate all 12 x 8 = 96 bays (each spanning [b*30 - 15, b*30 + 15]) using six non-repeating gothic archetypes.
            int pipeSlot = 0;
            for (int tier = 0; tier < ShaftMap.Tiers; tier++)
            {
                float yTop = tierY[tier], yBot = tierY[tier + 1];
                for (int bay = 0; bay < ShaftMap.Bays; bay++)
                {
                    float degA = bay * 30f - 15f, degB = degA + 30f, midDeg = bay * 30f;
                    // Leave the Wax Chapel opening (East 0 deg), Sealed Door portal (South -90 deg), and hidden waterfall camp (-120 deg, Tier 0) clear.
                    if (IsChapelOpening(midDeg, yTop, yBot) || IsDoorOpening(midDeg, yTop, yBot) || IsCampOpening(midDeg, tier)) continue;

                    int style = ShaftMap.BayStyle(bay, tier);
                    var rng = new Rng(1400 + tier * 97 + bay * 31);
                    BuildBay(wall, pipeRanks, ref pipeSlot, degA, degB, yTop, yBot, style, tier, bay, rng);
                }
            }
        }

        /// <summary>Non-uniform vertical tier boundaries from rim (0 m) down to -142 m so tiers never look evenly tiled.</summary>
        public static float[] TierHeights() => new[] { 0.0f, -15.5f, -33.0f, -50.5f, -68.5f, -86.0f, -104.5f, -123.0f, -142.0f };

        static bool IsChapelOpening(float midDeg, float yTop, float yBot)
        {
            float off = Mathf.Abs(Mathf.DeltaAngle(midDeg, 0f));
            return off < 22f && yBot < ShaftMap.ChapelY + 8.5f && yTop > ShaftMap.ChapelY - 1f;
        }

        static bool IsDoorOpening(float midDeg, float yTop, float yBot)
        {
            float off = Mathf.Abs(Mathf.DeltaAngle(midDeg, -90f));
            return off < 18f && yBot < ShaftMap.DoorY + 10.5f && yTop > ShaftMap.DoorY - 1f;
        }

        static bool IsCampOpening(float midDeg, int tier) =>
            tier == 0 && Mathf.Abs(Mathf.DeltaAngle(midDeg, ShaftMap.CampDeg)) < 16f;

        /// <summary>Clustered gothic column pier descending the wall with bundled colonnettes, annulet rings and rib-knuckles.</summary>
        static void BuildClusteredPier(Part part, float deg, int index)
        {
            var rng = new Rng(2100 + index * 43);
            Vector3 inward = Inward(deg), side = Along(deg);
            const int steps = 22;
            var main = new Vector3[steps];
            var rads = new float[steps];
            for (int i = 0; i < steps; i++)
            {
                float t = i / (steps - 1f);
                float y = Mathf.Lerp(0.8f, -142f, t);
                // Slight organic thoracic sway so piers feel grown rather than extruded.
                float sway = Mathf.Sin(t * 9f + index * 1.4f) * 0.24f;
                float swell = 1f + 0.14f * Mathf.Sin(t * 25f + index);
                main[i] = WallPoint(deg, y, 0.55f) + side * sway;
                rads[i] = Mathf.Lerp(0.76f, 1.15f, t * 0.6f) * swell;
            }
            part[Slot.Stone].Tube(main, rads, 9, 0.14f, index + 5, true, false, 0.22f);

            // Flanking twin slender shafts (colonnettes) bundled onto the main pier, broken at varying depths.
            for (int s = -1; s <= 1; s += 2)
            {
                float breakT = rng.Range(0.55f, 0.96f);
                int count = 14;
                var shaft = new Vector3[count];
                var srad = new float[count];
                for (int i = 0; i < count; i++)
                {
                    float t = i / (count - 1f) * breakT;
                    float y = Mathf.Lerp(0.4f, -142f, t);
                    shaft[i] = WallPoint(deg, y, 0.92f) + side * (s * 0.62f);
                    srad[i] = 0.24f + 0.05f * Mathf.Sin(t * 36f);
                }
                part[s > 0 ? Slot.Stone : Slot.OldBone].Tube(shaft, srad, 6, 0.08f, index * 3 + s, true, true, 0.3f);
            }

            // Stepped stone capital & tarnished bronze ring collars at irregular intervals.
            float[] tierY = TierHeights();
            for (int k = 0; k < tierY.Length; k++)
            {
                Vector3 at = WallPoint(deg, tierY[k], 0.72f);
                float w = 1.65f + (k % 2) * 0.25f;
                part[Slot.Stone].Place(at, Frame.Facing(Vector3.zero, inward, Vector3.up).Euler)
                    .Lathe(8, false, V(w * 0.52f, -0.55f), V(w * 0.78f, -0.15f), V(w * 0.92f, 0.28f), V(w * 0.62f, 0.52f));
                part[Slot.OldBrass].Place(at + Vector3.down * 0.65f, Frame.Facing(Vector3.zero, inward, Vector3.up).Euler)
                    .Lathe(8, false, V(w * 0.58f, -0.16f), V(w * 0.68f, 0f), V(w * 0.58f, 0.16f));
                part[Slot.Stone].ResetPlace();
                part[Slot.OldBrass].ResetPlace();
            }
        }

        /// <summary>Carved ribbed stone cornice running around the Shaft between tiers, broken in places.</summary>
        static void BuildCorniceRing(Part part, float y, int tier)
        {
            var rng = new Rng(2600 + tier * 71);
            for (int b = 0; b < ShaftMap.Bays; b++)
            {
                float d0 = b * 30f - 15f, d1 = d0 + 30f, mid = b * 30f;
                if (IsChapelOpening(mid, y + 1f, y - 1f) || IsDoorOpening(mid, y + 1f, y - 1f)) continue;
                bool broken = rng.Next() < 0.22f;
                int segs = broken ? 5 : 9;
                float span = broken ? 0.58f : 1f;
                var path = new Vector3[segs];
                var radii = new Vector2[segs];
                for (int i = 0; i < segs; i++)
                {
                    float t = i / (segs - 1f) * span;
                    float deg = Mathf.Lerp(d0 + 1.5f, d1 - 1.5f, t);
                    path[i] = WallPoint(deg, y + Mathf.Sin(t * Mathf.PI) * 0.15f, 0.62f);
                    radii[i] = V(0.42f, 0.34f) * (broken && i == segs - 1 ? 0.45f : 1f);
                }
                part[Slot.Stone].Sweep(path, radii, Vector3.up, 7, 0.35f);
            }
        }

        /// <summary>Builds one curved architectural bay between degA..degB and yTop..yBot with rich carved pieces.</summary>
        static void BuildBay(Part part, Part[] pipeRanks, ref int pipeSlot, float degA, float degB, float yTop, float yBot,
            int style, int tier, int bay, Rng rng)
        {
            float midDeg = (degA + degB) * 0.5f;
            float spanDeg = degB - degA;
            float height = yTop - yBot;
            Vector3 inward = Inward(midDeg);

            // Helper placing a local point (u in [-1, 1] across bay, v in [0, 1] bottom to top, lift inward) on the curved wall.
            Vector3 OnBay(float u, float v, float lift)
            {
                float deg = midDeg + u * (spanDeg * 0.44f);
                float y = Mathf.Lerp(yBot + 0.5f, yTop - 0.5f, v);
                return WallPoint(deg, y, lift);
            }

            // Outer pointed gothic thoracic rib framing EVERY bay (vaults that are ribs, ribs that are vaults).
            BuildCurvedPointedArch(part[Slot.Stone], OnBay, 0.96f, 0.02f, 0.56f, 0.96f, 0.58f, 0.42f, 18, 7);
            // Secondary recessed bone-stone rib cradling the inner spandrel.
            BuildCurvedPointedArch(part[(bay + tier) % 3 == 0 ? Slot.OldBone : Slot.Stone], OnBay, 0.78f, 0.04f, 0.52f, 0.86f, 0.28f, 0.24f, 16, 6);

            // Asymmetric thoracic cross-ribs curving outward from the upper arch like giant stone ribs.
            if ((bay + tier) % 2 == 0)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3[] rib = Curve.Through(9,
                        OnBay(s * 0.95f, 0.14f, 0.45f),
                        OnBay(s * 0.55f, 0.52f, 1.35f + rng.Range(0f, 0.45f)),
                        OnBay(0f, 0.95f, 0.85f));
                    part[Slot.Stone].Tube(rib, Curve.Taper(9, 0.34f, 0.22f), 6, 0.1f, bay * 13 + tier);
                }
            }

            switch (style)
            {
                case 0: // Tiered Blind Arcade + Trefoil Rose Tracery
                    BuildBlindArcadeBay(part, OnBay, rng);
                    break;
                case 1: // Breathing Organ-Pipe Rank (tarnished bronze & gilt)
                    Part pipeHost = pipeRanks != null && pipeRanks.Length > 0 ? pipeRanks[pipeSlot++ % pipeRanks.Length] : part;
                    BuildOrganPipeBay(pipeHost, part, OnBay, midDeg, height, rng);
                    break;
                case 2: // Backlit Cold-White Stained Glass Twin Lancets + Rose Oculus
                    BuildStainedGlassBay(part, OnBay, midDeg, yBot, yTop, rng);
                    break;
                case 3: // Ossuary Rib Vault + Carved Saint Relief Niche
                    BuildOssuaryRibBay(part, OnBay, midDeg, tier, rng);
                    break;
                case 4: // Broken Collapsed Arch + Hanging Iron Chains & Iron Staples
                    BuildBrokenChainBay(part, OnBay, height, rng);
                    break;
                default: // Rib-Caged Belfry Gallery + Lancet Slit + Hanging Brass Censer
                    BuildBelfryGalleryBay(part, OnBay, midDeg, rng);
                    break;
            }
        }

        /// <summary>Sweeps a pointed gothic arch curved smoothly onto the Shaft cylinder.</summary>
        static void BuildCurvedPointedArch(Shape shape, Func<float, float, float, Vector3> onBay, float halfU,
            float botV, float springV, float apexV, float lift, float thick, int steps, int sides)
        {
            var path = new Vector3[steps + 1];
            var rads = new float[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                Vector2 p = GothicCraft.ArchOutline(i / (float)steps, halfU, botV, springV, apexV);
                path[i] = onBay(p.x, p.y, lift);
                rads[i] = thick * (i == steps / 2 ? 1.18f : 1f);
            }
            shape.Tube(path, rads, sides, 0.06f, steps, true, true, 0.35f);
        }

        static void BuildBlindArcadeBay(Part part, Func<float, float, float, Vector3> onBay, Rng rng)
        {
            // Three recessed sub-lancet blind arches with slender colonnettes and a gothic rose wheel above.
            int sub = rng.Next() < 0.5f ? 3 : 2;
            for (int k = 0; k < sub; k++)
            {
                float u0 = Mathf.Lerp(-0.68f, 0.68f, k / (float)sub);
                float u1 = Mathf.Lerp(-0.68f, 0.68f, (k + 1f) / sub);
                float um = (u0 + u1) * 0.5f, hw = (u1 - u0) * 0.44f;
                BuildCurvedPointedArch(part[Slot.Stone], (u, v, l) => onBay(um + u, v, l), hw, 0.06f, 0.42f, 0.66f, 0.24f, 0.16f, 12, 5);
                // Delicate gilt inner cusp rib.
                BuildCurvedPointedArch(part[Slot.OldBrass], (u, v, l) => onBay(um + u, v, l), hw * 0.72f, 0.10f, 0.40f, 0.58f, 0.16f, 0.065f, 10, 4);
            }
            // Carved stone rose oculus wheel in the upper spandrel.
            BuildRoseWheel(part, onBay, 0f, 0.74f, 0.24f, 0.10f, 0.34f, false);
        }

        static void BuildOrganPipeBay(Part pipeHost, Part stoneHost, Func<float, float, float, Vector3> onBay, float midDeg, float height, Rng rng)
        {
            // Stone sound-chest sill at the foot of the pipes.
            Vector3[] sill = { onBay(-0.74f, 0.14f, 0.55f), onBay(0f, 0.14f, 0.75f), onBay(0.74f, 0.14f, 0.55f) };
            stoneHost[Slot.Stone].Sweep(Curve.Through(7, sill), Curve.Radii(7, V(0.55f, 0.45f), V(0.70f, 0.52f), V(0.55f, 0.45f)), Vector3.up, 7, 0.4f);

            int pipes = rng.Next() < 0.45f ? 5 : 7;
            Vector3 mouthDir = Inward(midDeg);
            for (int i = 0; i < pipes; i++)
            {
                float frac = pipes == 1 ? 0f : i / (pipes - 1f) * 2f - 1f;
                float u = frac * 0.62f;
                // Tallest pipes either in the centre (cathedral gable) or at the flanks (inverted V).
                float vTop = (pipes == 5 ? Mathf.Lerp(0.84f, 0.54f, Mathf.Abs(frac)) : Mathf.Lerp(0.58f, 0.86f, Mathf.Abs(frac))) + rng.Signed() * 0.04f;
                Vector3 foot = onBay(u, 0.16f, 0.48f);
                Vector3 top = onBay(u, vTop, 0.52f);
                float r = Mathf.Lerp(0.28f, 0.44f, 1f - Mathf.Abs(frac) * 0.45f);
                GothicCraft.OrganPipe(pipeHost, foot, top, r, mouthDir, rng, i % 2 == 0);
            }
            // Heavy iron retaining transom bar clamping the pipe rank across the bay.
            Vector3[] bar = { onBay(-0.78f, 0.48f, 0.88f), onBay(0f, 0.48f, 0.98f), onBay(0.78f, 0.48f, 0.88f) };
            stoneHost[Slot.DarkMetal].Tube(Curve.Through(7, bar), Curve.Taper(7, 0.11f, 0.11f), 6);
        }

        static void BuildStainedGlassBay(Part part, Func<float, float, float, Vector3> onBay, float midDeg, float yBot, float yTop, Rng rng)
        {
            // Two tall pointed cold-white stained glass lancets recessed behind curved stone mullions + backlit rose above.
            Vector3 inward = Inward(midDeg);
            float h = yTop - yBot;
            bool twin = rng.Next() < 0.7f;
            if (twin)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 centre = onBay(s * 0.34f, 0.42f, -0.10f);
                    GothicCraft.LancetWindow(part, centre, inward, Vector3.up, 1.38f, h * 0.31f, 0.24f);
                }
                // Central vertical mullion pier between the lancets.
                part[Slot.Stone].Tube(new[] { onBay(0f, 0.08f, 0.35f), onBay(0f, 0.72f, 0.35f) }, new[] { 0.28f, 0.24f }, 7);
                BuildRoseWheel(part, onBay, 0f, 0.78f, 0.22f, 0.09f, 0.28f, true);
            }
            else
            {
                Vector3 centre = onBay(0f, 0.46f, -0.08f);
                GothicCraft.LancetWindow(part, centre, inward, Vector3.up, 2.15f, h * 0.36f, 0.30f);
            }
        }

        static void BuildRoseWheel(Part part, Func<float, float, float, Vector3> onBay, float uC, float vC, float radU, float radV, float lift, bool glazed)
        {
            const int segs = 16;
            var ring = new Vector3[segs + 1];
            for (int i = 0; i <= segs; i++)
            {
                float a = i % segs / (float)segs * Mathf.PI * 2f;
                ring[i] = onBay(uC + Mathf.Cos(a) * radU, vC + Mathf.Sin(a) * radV, lift);
            }
            part[Slot.Stone].Tube(ring, Curve.Taper(segs + 1, 0.16f, 0.16f), 6, 0f, 0, false, false);
            Vector3 hub = onBay(uC, vC, lift - 0.05f);
            for (int k = 0; k < 6; k++)
            {
                float a = k / 6f * Mathf.PI * 2f;
                part[Slot.DarkMetal].Tube(new[] { hub, onBay(uC + Mathf.Cos(a) * radU, vC + Mathf.Sin(a) * radV, lift - 0.04f) }, new[] { 0.07f, 0.06f }, 4);
            }
            if (!glazed) return;
            part[Slot.Glass].Surface(12, 4, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f;
                float r = Mathf.Lerp(0.05f, 0.96f, v);
                return onBay(uC + Mathf.Cos(a) * radU * r, vC + Mathf.Sin(a) * radV * r, lift - 0.18f);
            }, Vector3.zero, null, 1.4f, 1.4f);
        }

        static void BuildOssuaryRibBay(Part part, Func<float, float, float, Vector3> onBay, float midDeg, int tier, Rng rng)
        {
            // Anatomical thoracic ribcage vaulted across the niche — ribs that are vaults, vaults that are ribs.
            for (int r = 0; r < 5; r++)
            {
                float v0 = Mathf.Lerp(0.14f, 0.68f, r / 4f);
                float bow = Mathf.Lerp(0.75f, 1.35f, Mathf.Sin((r + 0.5f) / 5f * Mathf.PI));
                Vector3[] rib = Curve.Through(11,
                    onBay(-0.82f, v0, 0.25f),
                    onBay(-0.42f, v0 + 0.09f, bow),
                    onBay(0f, v0 + 0.15f, bow * 1.12f),
                    onBay(0.42f, v0 + 0.09f, bow),
                    onBay(0.82f, v0, 0.25f));
                part[r % 2 == 0 ? Slot.OldBone : Slot.Stone].Tube(rib, Curve.Taper(11, 0.22f, 0.18f), 6, 0.12f, r + tier * 7);
            }
            // Central vertical spinal column of bone vertebrae behind the arched ribs.
            var spine = new Vector3[7];
            for (int i = 0; i < 7; i++)
            {
                float v = Mathf.Lerp(0.10f, 0.82f, i / 6f);
                spine[i] = onBay(0f, v, 0.12f);
                part[Slot.OldBone].Blob(spine[i] + Inward(midDeg) * 0.22f, new Vector3(0.32f, 0.24f, 0.34f), 0.18f, i + tier * 11, 5, 7);
            }
            part[Slot.OldBone].Tube(spine, Curve.Taper(7, 0.24f, 0.20f), 6);
            // Sculpted weeping saint mask relief tucked into the upper niche on upper tiers where the player can read it.
            if (tier < 4)
            {
                Vector3 niche = onBay(0f, 0.52f, 0.16f);
                GothicCraft.CarvedSaintRelief(part, niche, Inward(midDeg), Vector3.up, 1.35f, rng.Next() < 0.6f);
            }
        }

        static void BuildBrokenChainBay(Part part, Func<float, float, float, Vector3> onBay, float height, Rng rng)
        {
            // Shattered inner arch stubs jutting over a dark wound in the masonry, bridged by iron staples and hanging chains.
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3[] stub = Curve.Through(7,
                    onBay(s * 0.82f, 0.08f, 0.45f),
                    onBay(s * 0.66f, 0.44f, 0.72f),
                    onBay(s * 0.32f, 0.70f + rng.Signed() * 0.06f, 0.92f));
                part[Slot.Stone].Tube(stub, new[] { 0.34f, 0.32f, 0.30f, 0.28f, 0.24f, 0.16f, 0.08f }, 6, 0.22f, s + 9);
            }
            // Heavy forged iron staples stitching a vertical crack in the stone behind.
            for (int k = 0; k < 5; k++)
            {
                float v = Mathf.Lerp(0.18f, 0.76f, k / 4f);
                float uOff = Mathf.Sin(k * 1.6f) * 0.08f;
                Vector3 a = onBay(uOff - 0.18f, v, -0.05f), b = onBay(uOff - 0.18f, v, 0.42f);
                Vector3 c = onBay(uOff + 0.18f, v, 0.42f), d = onBay(uOff + 0.18f, v, -0.05f);
                part[Slot.DarkMetal].Tube(new[] { a, b, c, d }, Curve.Taper(4, 0.09f, 0.09f), 5);
            }
            // Two heavy catenary & vertical hanging chains dangling across and down the bay.
            GothicCraft.ChainLinks(part[Slot.DarkMetal], new[]
            {
                onBay(-0.76f, 0.86f, 0.95f),
                onBay(-0.22f, 0.44f, 1.35f),
                onBay(0.32f, 0.56f, 1.15f),
                onBay(0.76f, 0.84f, 0.95f)
            }, 0.42f);
            float hangU = rng.Range(-0.42f, 0.42f);
            Vector3 top = onBay(hangU, 0.88f, 1.25f);
            GothicCraft.ChainLinks(part[Slot.OldBrass], new[]
            {
                top,
                top + Vector3.down * (height * 0.48f),
                top + Vector3.down * (height * rng.Range(0.75f, 1.05f))
            }, 0.36f);
        }

        static void BuildBelfryGalleryBay(Part part, Func<float, float, float, Vector3> onBay, float midDeg, Rng rng)
        {
            // Tall narrow gothic gallery with pointed stone louvers, crocketed gable hood and a hanging tarnished bronze censer.
            Vector3 inward = Inward(midDeg);
            BuildCurvedPointedArch(part[Slot.Stone], onBay, 0.54f, 0.08f, 0.58f, 0.88f, 0.48f, 0.28f, 14, 6);
            // Slanted stone belfry louvers inside the opening.
            for (int l = 0; l < 5; l++)
            {
                float v = Mathf.Lerp(0.18f, 0.56f, l / 4f);
                Vector3 a = onBay(-0.42f, v, 0.18f), b = onBay(0.42f, v, 0.18f);
                part[Slot.Stone].Sweep(new[] { a, (a + b) * 0.5f + inward * 0.16f, b },
                    new[] { V(0.14f, 0.24f), V(0.16f, 0.26f), V(0.14f, 0.24f) }, Vector3.up, 5, 0.5f);
            }
            // Narrow glowing cold-white lancet slit gleaming above the louvers.
            Vector3 slitAt = onBay(0f, 0.72f, 0.04f);
            GothicCraft.LancetWindow(part, slitAt, inward, Vector3.up, 0.75f, 1.85f, 0.18f);
            // Hanging bronze reliquary censer on a chain from the arch apex.
            Vector3 apex = onBay(0f, 0.86f, 1.15f);
            Vector3 censer = apex + Vector3.down * rng.Range(3.5f, 6.2f);
            GothicCraft.ChainLinks(part[Slot.DarkMetal], new[] { apex, Vector3.Lerp(apex, censer, 0.5f), censer }, 0.28f);
            part[Slot.OldBrass].Place(censer).Lathe(10, false, V(0.05f, -0.75f), V(0.46f, -0.35f), V(0.56f, 0.05f), V(0.32f, 0.55f), V(0.08f, 0.85f));
            part[Slot.Gilt].Place(censer).Lathe(10, false, V(0.58f, -0.05f), V(0.62f, 0.06f), V(0.58f, 0.16f));
            part[Slot.OldBrass].ResetPlace();
            part[Slot.Gilt].ResetPlace();
        }

        /// <summary>Builds the broken cantilevered spiral stair flights, stone corbels, ruined balustrades and all four ledges.</summary>
        public static void BuildStairAndLedges(Part stairPart, Part chapelPart, Part doorPart)
        {
            var rng = new Rng(3100);
            // 1. Entry stone coping throat at South (-90 deg, y = 0).
            for (int i = 0; i < 6; i++)
            {
                float t = i / 5f;
                float r = Mathf.Lerp(17.4f, 14.3f, t);
                Vector3 c = ShaftMap.Polar(-90f + Mathf.Sin(t * 2f) * 1.5f, r, Mathf.Lerp(0.02f, -0.25f, t));
                stairPart[Slot.Stone].Place(c, new Vector3(rng.Signed() * 2f, 0f, rng.Signed() * 2f))
                    .Box(Vector3.down * 0.22f, new Vector3(3.4f, 0.44f, 0.78f), 0.94f);
            }
            stairPart[Slot.Stone].ResetPlace();

            // 2. Four broken spiral stair flights with individual weathered slabs, gothic corbel ribs underneath and jagged gap breaks.
            for (int f = 0; f < ShaftMap.Flights.Length; f++)
            {
                ShaftMap.Flight fl = ShaftMap.Flights[f];
                int steps = Mathf.RoundToInt(Mathf.Abs(fl.StartDeg - fl.EndDeg) * 0.52f);
                for (int i = 0; i <= steps; i++)
                {
                    float deg = Mathf.Lerp(fl.StartDeg, fl.EndDeg, i / (float)steps);
                    if (fl.InGap(deg)) continue;
                    float y = fl.HeightAt(deg);
                    // Taper/fracture treads right at the edges of each jump gap.
                    float distGap = Mathf.Min(Mathf.Abs(deg - fl.GapStartDeg), Mathf.Abs(deg - fl.GapEndDeg));
                    float intact = Mathf.SmoothStep(0.55f, 1f, Mathf.Clamp01(distGap / 4.5f));
                    Vector3 pos = ShaftMap.Polar(deg, ShaftMap.StairMid + (1f - intact) * 0.35f, y - 0.18f);
                    Vector3 inward = Inward(deg);
                    Frame frame = Frame.Facing(pos, inward, Vector3.up);
                    float w = 3.15f * intact, thick = 0.38f + rng.Range(-0.04f, 0.06f);
                    stairPart[Slot.Stone].Place(pos, frame.Euler + new Vector3(rng.Signed() * 1.4f, 0f, rng.Signed() * 1.8f))
                        .Box(Vector3.zero, new Vector3(1.18f, thick, w), 0.88f);
                    stairPart[Slot.Stone].ResetPlace();

                    // Carved gothic cantilever corbel rib bracing every third tread back into the shaft wall (both ends capped cleanly).
                    if (i % 3 == 0 && intact > 0.8f)
                    {
                        Vector3 outer = ShaftMap.Polar(deg, ShaftMap.StairInner + 0.32f, y - 0.34f);
                        Vector3 wallFoot = ShaftMap.Polar(deg, ShaftMap.StairOuter + 0.45f, y - 3.6f);
                        Vector3 mid = ShaftMap.Polar(deg, ShaftMap.StairMid + 0.5f, y - 1.35f);
                        stairPart[Slot.Stone].Tube(Curve.Through(7, outer, mid, wallFoot), Curve.Taper(7, 0.24f, 0.38f), 7, 0.08f, i, true, true);
                    }
                    // Broken carved stone & iron balustrade posts on select treads (never obstructing the jump gaps).
                    if (i % 5 == 2 && distGap > 6f && rng.Next() < 0.7f)
                    {
                        Vector3 post = ShaftMap.Polar(deg, ShaftMap.StairInner + 0.22f, y);
                        float h = rng.Range(0.45f, 1.05f);
                        stairPart[Slot.Stone].Tube(new[] { post, post + Vector3.up * (h * 0.7f), post + Vector3.up * h }, new[] { 0.14f, 0.11f, 0.06f }, 6);
                        if (h > 0.85f)
                            stairPart[Slot.DarkMetal].Tube(new[] { post + Vector3.up * h, post + Vector3.up * (h + 0.24f) }, new[] { 0.04f, 0.01f }, 5);
                    }
                }
                // Shattered stone beam stubs and bent rusted iron tie-rods projecting out of both edges of each jump gap!
                foreach (float edgeDeg in new[] { fl.GapStartDeg, fl.GapEndDeg })
                {
                    float dirSign = edgeDeg == fl.GapStartDeg ? -1f : 1f;
                    float ey = fl.HeightAt(edgeDeg);
                    Vector3 tang = Along(edgeDeg) * dirSign;
                    for (int k = 0; k < 3; k++)
                    {
                        float rr = Mathf.Lerp(ShaftMap.StairInner + 0.45f, ShaftMap.StairOuter - 0.65f, k / 2f);
                        Vector3 p0 = ShaftMap.Polar(edgeDeg, rr, ey - 0.18f - k * 0.06f);
                        Vector3 p1 = p0 + tang * rng.Range(0.42f, 0.78f) + Vector3.down * rng.Range(0.08f, 0.28f);
                        stairPart[Slot.DarkMetal].Tube(new[] { p0, Vector3.Lerp(p0, p1, 0.55f) + Vector3.up * 0.05f, p1 }, new[] { 0.036f, 0.030f, 0.016f }, 5);
                    }
                    Vector3 slab = ShaftMap.Polar(edgeDeg + dirSign * 0.65f, ShaftMap.StairMid, ey - 0.48f);
                    Frame sf = Frame.Facing(slab, Inward(edgeDeg), Vector3.up);
                    stairPart[Slot.Stone].Place(slab, sf.Euler + new Vector3(dirSign * 26f, rng.Signed() * 14f, 18f))
                        .Box(Vector3.zero, new Vector3(0.95f, 0.28f, 1.35f), 0.78f);
                    stairPart[Slot.Stone].ResetPlace();
                }
            }

            // 3. Four flat carved stone ledges with vaulted under-corbels.
            foreach (ShaftMap.LedgeZone zone in ShaftMap.Ledges)
                BuildLedgePlatform(stairPart, zone, rng);

            // 4. Bell Ledge cantilevered belfry spur + gallows gantry overhanging the abyss.
            BuildBellSpurAndGantry(stairPart);

            // 5. Recessed East Wax Chapel vaulted apse, altar, cold-white glass & 240 wax candles.
            BuildWaxChapel(chapelPart);

            // 6. South three-storey Sealed Door made of closed sculpted hands.
            BuildSealedDoor(doorPart);

            // 7. Hidden Fifth Ledge behind the falling Southwest water: damp gothic grotto & 100-year-old hunter camp.
            BuildHiddenCamp(stairPart);
        }

        /// <summary>
        /// Builds the hidden fifth ledge recessed behind the Southwest falling water curtain (-120 deg, Y = -4.2 m):
        /// vaulted wet stone grotto, collapsed century-old hunter lean-to, cold ash fire-ring, bleached recurve bow,
        /// rotted crates, bolted iron mooring cleat and grooved bronze roller frame.
        /// </summary>
        static void BuildHiddenCamp(Part part)
        {
            float y = ShaftMap.CampY;
            Vector3 inward = Inward(ShaftMap.CampDeg);
            Vector3 outward = -inward;
            Vector3 mouth = ShaftMap.Polar(ShaftMap.CampDeg, 16.4f, y);
            Frame f = Frame.Facing(mouth, outward, Vector3.up);
            Vector3 At(float x, float dy, float depth) => f.Point(new Vector3(x, dy, depth));

            // Pointed gothic grotto vault recessed 5.2 m into the shaft masonry behind the waterfall.
            part[Slot.Stone].Surface(16, 8, false, (u, v) =>
            {
                float depth = Mathf.Lerp(-0.4f, 5.2f, v);
                Vector2 arch = GothicCraft.ArchOutline(u, 3.05f, 0f, 2.75f, 4.85f);
                return At(arch.x, arch.y, depth);
            }, At(0f, 2.2f, 2.4f), null, 3f, 3f);

            // Back stone alcove wall closing the grotto cleanly.
            part[Slot.Stone].Surface(10, 8, false, (u, v) =>
            {
                float x = Mathf.Lerp(-3.1f, 3.1f, u);
                float top = GothicCraft.ArchTop(x, 3.1f, 2.75f, 4.9f);
                return At(x, Mathf.Lerp(-0.2f, top, v), 5.15f);
            }, At(0f, 2f, -4f), null, 2f, 2f);

            // Flat damp stone ledge floor extending slightly out to meet Flight 1 steps, plus vaulted stone keel below.
            part[Slot.Stone].Surface(8, 6, false, (u, v) =>
            {
                float x = Mathf.Lerp(-3.1f, 3.1f, u);
                float depth = Mathf.Lerp(-1.1f, 5.2f, v);
                return At(x, 0f, depth);
            }, At(0f, -4f, 2f), null, 2f, 3f);
            part[Slot.Stone].Surface(8, 5, false, (u, v) =>
            {
                float x = Mathf.Lerp(-3.0f, 3.0f, u);
                float depth = Mathf.Lerp(-1.1f, 0.9f, v);
                float drop = Mathf.Lerp(-0.35f, -5.8f, v * v);
                return At(x, drop, depth);
            }, At(0f, 4f, 0f), null, 2f, 2f);

            // Carved entry arch rib framing the grotto mouth behind the water curtain.
            var entryArch = new Vector3[17];
            for (int i = 0; i <= 16; i++)
            {
                Vector2 p = GothicCraft.ArchOutline(i / 16f, 3.02f, 0f, 2.75f, 4.85f);
                entryArch[i] = At(p.x, p.y, -0.15f);
            }
            part[Slot.Stone].Tube(entryArch, Curve.Taper(17, 0.28f, 0.28f), 6);

            // 100-YEAR-OLD ABANDONED HUNTER'S CAMP (slumped timber lean-to, tattered oilcloth, cold fire-ring, bleached bow & gear).
            // 1. Collapsed mossy timber ridgepole & three leaning ribs draped with a slumped tattered hunter tarp.
            Vector3 pBackL = At(-2.35f, 1.85f, 4.65f), pBackR = At(0.65f, 1.55f, 4.75f);
            Vector3 pFrontL = At(-2.25f, 0.04f, 2.45f), pFrontR = At(0.45f, 0.04f, 2.70f);
            part[Slot.Timber].Tube(new[] { pBackL, Vector3.Lerp(pBackL, pBackR, 0.5f) + Vector3.down * 0.14f, pBackR }, new[] { 0.065f, 0.058f, 0.06f }, 5);
            part[Slot.Timber].Tube(new[] { pBackL, pFrontL }, new[] { 0.055f, 0.048f }, 5);
            part[Slot.Timber].Tube(new[] { pBackR, pFrontR }, new[] { 0.055f, 0.048f }, 5);
            part[Slot.Cloak].Surface(8, 6, false, (u, v) =>
            {
                Vector3 top = Vector3.Lerp(pBackL, pBackR, u);
                Vector3 bot = Vector3.Lerp(pFrontL, pFrontR, u);
                float sag = Mathf.Sin(u * Mathf.PI) * Mathf.Sin(v * Mathf.PI) * 0.24f;
                float ripple = Mathf.Sin(u * 14f + v * 7f) * 0.03f;
                return Vector3.Lerp(top, bot, v) + Vector3.down * (sag + ripple);
            }, At(-0.9f, -3f, 3.6f), null, 2f, 2f);

            // 2. Cold stone fire-ring filled with century-dead ash & bleached charred sticks (no fire).
            var rng = new Rng(7301);
            Vector3 hearth = At(1.25f, 0.04f, 3.25f);
            for (int k = 0; k < 9; k++)
            {
                float a = k / 9f * Mathf.PI * 2f;
                part[Slot.Stone].Blob(hearth + f.Direction(new Vector3(Mathf.Cos(a) * 0.52f, 0.06f, Mathf.Sin(a) * 0.52f)),
                    new Vector3(0.16f, 0.10f, 0.14f), 0.28f, k + 1, 4, 5);
            }
            part[Slot.Pupil].Blob(hearth + Vector3.up * 0.02f, new Vector3(0.38f, 0.04f, 0.38f), 0.2f, 4, 4, 6);
            part[Slot.Rot].Tube(new[] { hearth + f.Direction(new Vector3(-0.24f, 0.05f, -0.14f)), hearth + f.Direction(new Vector3(0.28f, 0.09f, 0.16f)) }, new[] { 0.045f, 0.035f }, 5);

            // 3. Rotted supply crate, weathered leather pack & leaning century-old bleached hunter recurve bow + arrows.
            part[Slot.Timber].Place(At(-1.65f, 0.28f, 3.95f), f.Euler + new Vector3(4f, 18f, -6f)).Box(Vector3.zero, new Vector3(0.72f, 0.52f, 0.54f), 0.88f);
            part[Slot.Timber].ResetPlace();
            part[Slot.Leather].Blob(At(-0.55f, 0.22f, 4.15f), new Vector3(0.32f, 0.24f, 0.22f), 0.24f, 9, 5, 6);
            // Leaning ancient recurve bow against the right stone wall.
            part[Slot.OldBone].Tube(Curve.Through(9,
                At(2.58f, 0.04f, 3.75f), At(2.68f, 0.48f, 3.88f), At(2.62f, 0.85f, 3.96f), At(2.70f, 1.24f, 4.02f), At(2.52f, 1.56f, 4.08f)),
                new[] { 0.018f, 0.022f, 0.025f, 0.028f, 0.032f, 0.028f, 0.025f, 0.022f, 0.018f }, 5);
            for (int a = 0; a < 3; a++)
                part[Slot.OldBone].Tube(new[] { At(2.25f + a * 0.14f, 0.03f, 3.62f + rng.Signed() * 0.12f), At(2.42f + a * 0.10f, 0.05f, 4.35f) }, new[] { 0.012f, 0.012f }, 4);

            // 4. Heavy iron mooring cleat bolted into the ledge floor, slack coiled rope, and bronze pulley bracket at the lip!
            Vector3 cleat = At(0.15f, 0.08f, 1.85f);
            part[Slot.DarkMetal].Box(cleat, new Vector3(0.36f, 0.16f, 0.52f), 0.86f);
            part[Slot.DarkMetal].Tube(new[] { cleat + f.Direction(new Vector3(0f, 0.20f, -0.44f)), cleat + f.Direction(new Vector3(0f, 0.22f, 0.44f)) }, new[] { 0.065f, 0.065f }, 6, 0f, 0, true, true);
            // Coiled remaining hemp mooring rope resting around the cleat, slowly paying out over the edge!
            var coil = new Vector3[21];
            for (int i = 0; i <= 20; i++)
            {
                float t = i / 20f;
                float ang = t * Mathf.PI * 5.2f;
                float cr = Mathf.Lerp(0.24f, 0.58f, t);
                coil[i] = cleat + f.Direction(new Vector3(Mathf.Cos(ang) * cr, 0.04f + (1f - t) * 0.18f, Mathf.Sin(ang) * cr));
            }
            part[Slot.Rope].Tube(coil, Curve.Taper(21, 0.045f, 0.042f), 6);
            // Taut leader line from cleat to the bronze edge pulley + iron cheek brackets straddling the roller!
            Vector3 pulley = ShaftMap.CampPulleyPos;
            part[Slot.Rope].Tube(new[] { cleat + Vector3.up * 0.22f, Vector3.Lerp(cleat + Vector3.up * 0.22f, pulley + Vector3.up * 0.12f, 0.5f), pulley + Vector3.up * 0.12f }, new[] { 0.046f, 0.046f, 0.046f }, 6);
            for (int side = -1; side <= 1; side += 2)
                part[Slot.DarkMetal].Tube(new[]
                {
                    pulley + f.X * (side * 0.24f) + Vector3.down * 0.36f,
                    pulley + f.X * (side * 0.24f) + Vector3.up * 0.18f
                }, new[] { 0.055f, 0.048f }, 5);
        }

        static void BuildLedgePlatform(Part part, ShaftMap.LedgeZone zone, Rng rng)
        {
            const int arcSegs = 12;
            // Curved stone deck surface with sculpted cornice lip and ribbed underside vaults.
            part[Slot.Stone].Surface(arcSegs, 3, false, (u, v) =>
            {
                float deg = Mathf.Lerp(zone.MinDeg, zone.MaxDeg, u);
                float r = Mathf.Lerp(zone.InnerR, zone.OuterR + 0.35f, v);
                float edgeDrop = v < 0.1f ? -0.06f : 0f;
                return ShaftMap.Polar(deg, r, zone.Y + edgeDrop);
            }, ShaftMap.Polar((zone.MinDeg + zone.MaxDeg) * 0.5f, (zone.InnerR + zone.OuterR) * 0.5f, zone.Y - 8f), null, 4f, 2f);

            // Underside vaulted stone belly tapering smoothly back into the Shaft wall.
            part[Slot.Stone].Surface(arcSegs, 4, false, (u, v) =>
            {
                float deg = Mathf.Lerp(zone.MinDeg, zone.MaxDeg, u);
                float r = Mathf.Lerp(zone.InnerR, zone.OuterR + 0.5f, Mathf.Pow(v, 0.72f));
                float y = zone.Y - Mathf.Lerp(0.32f, 5.2f, v * v);
                return ShaftMap.Polar(deg, r, y);
            }, ShaftMap.Polar((zone.MinDeg + zone.MaxDeg) * 0.5f, (zone.InnerR + zone.OuterR) * 0.5f, zone.Y + 6f), null, 4f, 2.5f);

            // Moulded drop-edge coping rib + 4 under-corbel stone ribs.
            var lip = new Vector3[arcSegs + 1];
            for (int i = 0; i <= arcSegs; i++)
            {
                float deg = Mathf.Lerp(zone.MinDeg, zone.MaxDeg, i / (float)arcSegs);
                lip[i] = ShaftMap.Polar(deg, zone.InnerR, zone.Y - 0.12f);
            }
            part[Slot.Stone].Tube(lip, Curve.Taper(arcSegs + 1, 0.24f, 0.24f), 7);
            for (int k = 0; k < 4; k++)
            {
                float deg = Mathf.Lerp(zone.MinDeg + 3f, zone.MaxDeg - 3f, k / 3f);
                part[Slot.Stone].Tube(Curve.Through(7,
                    ShaftMap.Polar(deg, zone.InnerR + 0.25f, zone.Y - 0.28f),
                    ShaftMap.Polar(deg, Mathf.Lerp(zone.InnerR, zone.OuterR, 0.55f), zone.Y - 2.1f),
                    ShaftMap.Polar(deg, zone.OuterR + 0.45f, zone.Y - 5.4f)), Curve.Taper(7, 0.28f, 0.44f), 7, 0.08f, k, true, true);
            }
            // Flanking low stone bollards with hanging chains on the Seal Door and Bell ledges.
            if (zone.Ledge == ShaftLedge.SealedDoor || zone.Ledge == ShaftLedge.Bell)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    float deg = Mathf.Lerp(zone.MinDeg, zone.MaxDeg, s < 0 ? 0.14f : 0.86f);
                    Vector3 baseAt = ShaftMap.Polar(deg, zone.InnerR + 0.45f, zone.Y);
                    Ornament.Spire(part[Slot.Stone], part[Slot.OldBrass], baseAt, Vector3.up, Inward(deg), 0.46f, 2.65f);
                }
            }
        }

        static void BuildBellSpurAndGantry(Part part)
        {
            float y = ShaftMap.BellY;
            // Cantilevered pointed gothic spur deck reaching from West wall (-15.5) out to (-8.7) over the drop.
            part[Slot.Stone].Surface(6, 8, false, (u, v) =>
            {
                float x = Mathf.Lerp(-15.5f, -8.7f, v);
                float hw = Mathf.Lerp(2.85f, 1.55f, v);
                float z = (u * 2f - 1f) * hw;
                return new Vector3(x, y, z);
            }, new Vector3(-12f, y - 6f, 0f), null, 2f, 3f);
            // Tapered stone rib keel underneath the spur anchoring back to the wall.
            part[Slot.Stone].Surface(6, 8, false, (u, v) =>
            {
                float x = Mathf.Lerp(-17.2f, -8.7f, v);
                float hw = Mathf.Lerp(2.9f, 0.25f, v);
                float z = (u * 2f - 1f) * hw;
                float keel = Mathf.Lerp(-6.2f, -0.35f, Mathf.Pow(v, 0.65f));
                return new Vector3(x, y + keel, z);
            }, new Vector3(-12f, y + 6f, 0f), null, 2f, 3f);

            // Colossal arched gothic iron-and-stone belfry gantry rising above the spur and holding the Great Bell over the abyss.
            Vector3 pivot = new Vector3(ShaftMap.BellPos.x, ShaftMap.BellPos.y + 1.85f, 0f);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 foot = new Vector3(-15.2f, y, s * 2.35f);
                Vector3 knee = new Vector3(-12.6f, y + 4.4f, s * 1.95f);
                Vector3 archTop = new Vector3(-9.4f, y + 5.7f, s * 1.35f);
                Vector3 tip = pivot + new Vector3(0.4f, 0.25f, s * 1.15f);
                part[Slot.Stone].Tube(Curve.Through(11, foot, knee, archTop), Curve.Taper(11, 0.46f, 0.34f), 7, 0.08f, s + 2);
                part[Slot.DarkMetal].Tube(Curve.Through(9, knee, archTop, tip), Curve.Taper(9, 0.26f, 0.18f), 7);
                // Diagonal tension chains from high on the shaft wall bracing the overhanging jib.
                GothicCraft.ChainLinks(part[Slot.DarkMetal], new[]
                {
                    new Vector3(-16.8f, y + 9.4f, s * 2.8f),
                    new Vector3(-12.4f, y + 6.9f, s * 1.9f),
                    tip
                }, 0.30f);
            }
            // Crossbeam axle carrying the bell yoke.
            part[Slot.DarkMetal].Tube(new[] { pivot + Vector3.back * 1.65f, pivot + Vector3.forward * 1.65f }, new[] { 0.22f, 0.22f }, 8, 0f, 0, true, true);
        }

        /// <summary>Builds the Great Cracked Bell on its own swinging Part (origin at axle pivot above the bell).</summary>
        public static void BuildGreatBell(Part bellPart)
        {
            // Pivot is at (0, 0, 0); bell hangs downward along -Y from -0.6 to -3.6 m.
            Vector2[] profile =
            {
                V(0.18f, -0.58f), V(0.56f, -0.78f), V(0.76f, -1.02f), V(0.84f, -1.65f),
                V(0.96f, -2.28f), V(1.18f, -2.85f), V(1.44f, -3.28f), V(1.54f, -3.48f),
                V(1.38f, -3.52f), V(1.12f, -3.12f), V(0.74f, -2.20f), V(0.54f, -1.10f)
            };
            bellPart[Slot.OldBrass].Lathe(28, false, profile);

            // Heavy wrought-iron headstock yoke & crown canons gripping the top of the bell.
            bellPart[Slot.DarkMetal].Box(new Vector3(0f, -0.18f, 0f), new Vector3(0.68f, 0.58f, 2.25f), 0.82f);
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f + 0.4f;
                Vector3 c = new Vector3(Mathf.Cos(a) * 0.42f, -0.78f, Mathf.Sin(a) * 0.42f);
                bellPart[Slot.OldBrass].Tube(new[] { c, new Vector3(c.x * 0.55f, -0.35f, c.z * 0.55f), new Vector3(0f, -0.22f, 0f) }, new[] { 0.14f, 0.13f, 0.14f }, 6);
            }

            // Raised gothic blind arcade and unreadable script wrapped around the bell's waist.
            Ornament.Skin bellSkin = (u, v, lift) =>
            {
                float a = u * Mathf.PI * 2f;
                float y = Mathf.Lerp(-3.36f, -0.96f, v);
                float r = Mathf.Lerp(1.46f, 0.74f, Mathf.Pow(v, 0.65f)) + lift;
                return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
            };
            Ornament.Arcade(bellPart[Slot.Gilt], bellSkin, 8, 0.18f, 0.62f, 0.042f, 0f, 1f, true);
            Ornament.Band(bellPart[Slot.Gilt], bellSkin, 0.72f, 0.048f, 18, bellPart[Slot.Gilt]);
            Ornament.Band(bellPart[Slot.OldBrass], bellSkin, 0.11f, 0.06f, 24, bellPart[Slot.DarkMetal]);
            Ornament.Script(bellPart[Slot.Gilt], bellSkin, 26, 0.75f, 0.88f, 0.024f, 44);

            // Deep jagged crack splitting the rim upward on the West-Southwest (Bell Ledge-facing) side, stitched with iron staples!
            var crack = new Vector3[11];
            for (int i = 0; i < 11; i++)
            {
                float t = i / 10f;
                float u = 0.55f + Mathf.Sin(t * 13f) * 0.016f + t * 0.028f;
                float v = Mathf.Lerp(0.01f, 0.64f, t);
                crack[i] = bellSkin(u, v, 0.028f);
            }
            bellPart[Slot.Pupil].Tube(crack, new[] { 0.095f, 0.082f, 0.070f, 0.060f, 0.052f, 0.044f, 0.036f, 0.028f, 0.020f, 0.014f, 0.008f }, 6);
            Ornament.Staples(bellPart[Slot.DarkMetal], bellSkin, t => V(0.55f + t * 0.025f, Mathf.Lerp(0.07f, 0.54f, t)), 6, 0.036f, 0.036f);

            // Heavy bone-and-iron clapper hanging down from inside the bell crown.
            bellPart[Slot.DarkMetal].Tube(new[] { new Vector3(0f, -1.0f, 0f), new Vector3(0f, -3.35f, 0f) }, new[] { 0.08f, 0.11f }, 7);
            bellPart[Slot.OldBone].Blob(new Vector3(0f, -3.55f, 0f), new Vector3(0.28f, 0.34f, 0.28f), 0.15f, 17, 7, 10);
        }

        /// <summary>Builds the East Wax Chapel apse, pointed rib vault, triple stained-glass apse, melted wax banks and 240 candle bodies.</summary>
        static void BuildWaxChapel(Part part)
        {
            float y = ShaftMap.ChapelY;
            // Pointed gothic barrel/ribbed vault carving deep into the East wall (x = 15.6..22.7, z = -3.85..+3.85).
            part[Slot.Stone].Surface(24, 10, false, (u, v) =>
            {
                float x = Mathf.Lerp(15.6f, 22.7f, v);
                Vector2 arch = GothicCraft.ArchOutline(u, 3.85f, 0f, 4.4f, 7.95f);
                return new Vector3(x, y + arch.y, arch.x);
            }, new Vector3(19.5f, y + 3.0f, 0f), null, 5f, 4f);

            // Curved stone spandrel collar following the shaft cylinder around the pointed arch opening (zero sky gaps or jutting corners!).
            part[Slot.Stone].Surface(16, 8, false, (u, v) =>
            {
                float z = Mathf.Lerp(-4.8f, 4.8f, u);
                float archY = Mathf.Abs(z) < 3.82f ? GothicCraft.ArchTop(z, 3.82f, 4.4f, 7.92f) : 0f;
                float cx = Mathf.Sqrt(Mathf.Max(1f, 17.35f * 17.35f - z * z));
                return new Vector3(cx, y + Mathf.Lerp(archY, 9.6f, v), z);
            }, new Vector3(8f, y + 5f, 0f), null, 3f, 2f);

            // Recessed eastern apse back wall closing the chapel at x = 22.65.
            part[Slot.Stone].Surface(12, 10, false, (u, v) =>
            {
                float z = Mathf.Lerp(-3.9f, 3.9f, u);
                float top = GothicCraft.ArchTop(z, 3.9f, 4.4f, 8.0f);
                return new Vector3(22.65f, y + Mathf.Lerp(-0.2f, top, v), z);
            }, new Vector3(14f, y + 3f, 0f), null, 3f, 3f);

            // Raised chapel threshold floor starting cleanly at x = 16.45 (+0.035 m above balcony deck -> zero coplanar Z-fighting!).
            part[Slot.Stone].Box(new Vector3(19.6f, y - 0.215f, 0f), new Vector3(6.3f, 0.5f, 7.7f));
            var waxRng = new Rng(377);
            for (int tier = 0; tier < 3; tier++)
            {
                float x = 20.0f + tier * 0.72f;
                float h = 0.28f + tier * 0.42f;
                part[Slot.Stone].Box(new Vector3(x, y + h * 0.5f, 0f), new Vector3(0.76f, h, 6.4f - tier * 0.2f));
                // Pooled wax edge lip along the riser crest feeding flush melted tallow drips down the stone face.
                part[Slot.Wax].Tube(new[] { new Vector3(x - 0.36f, y + h + 0.01f, -3.05f), new Vector3(x - 0.36f, y + h + 0.015f, 0f), new Vector3(x - 0.36f, y + h + 0.01f, 3.05f) }, new[] { 0.032f, 0.044f, 0.032f }, 5, 0.18f, tier + 7);
                for (int d = 0; d < 26; d++)
                {
                    float z = Mathf.Lerp(-2.95f, 2.95f, (d + 0.5f) / 26f) + waxRng.Signed() * 0.06f;
                    float drop = h * waxRng.Range(0.28f, 0.86f);
                    float r = waxRng.Range(0.020f, 0.040f);
                    Vector3 top = new Vector3(x - 0.365f, y + h, z);
                    part[Slot.Wax].Tube(new[] { top, top + Vector3.down * (drop * 0.55f), top + Vector3.down * drop }, new[] { r * 1.25f, r * 0.72f, r * 1.0f }, 5, 0f, 0, true, true);
                }
            }

            // Four transverse pointed gothic stone ribs across the chapel vault + carved framing entry arch.
            for (int k = 0; k < 4; k++)
            {
                float x = Mathf.Lerp(16.4f, 22.1f, k / 3f);
                var rib = new Vector3[19];
                for (int i = 0; i <= 18; i++)
                {
                    Vector2 p = GothicCraft.ArchOutline(i / 18f, 3.72f, 0f, 4.4f, 7.82f);
                    rib[i] = new Vector3(x, y + p.y, p.x);
                }
                part[Slot.Stone].Tube(rib, Curve.Taper(19, 0.24f, 0.24f), 6);
            }

            // Cold-white stained glass triple lancet behind the wax altar, facing West (-X) into the chapel.
            for (int s = -1; s <= 1; s++)
            {
                float halfH = s == 0 ? 2.65f : 2.10f;
                float z = s * 1.48f;
                GothicCraft.LancetWindow(part, new Vector3(22.48f, y + 4.35f, z), Vector3.left, Vector3.up, 0.54f, halfH, 0.14f);
            }

            // Pooled wax drifts along both side plinths.
            for (int side = -1; side <= 1; side += 2)
            {
                part[Slot.Stone].Box(new Vector3(19.2f, y + 0.26f, side * 3.35f), new Vector3(5.8f, 0.52f, 0.85f));
                for (int b = 0; b < 5; b++)
                    part[Slot.Wax].Blob(new Vector3(16.6f + b * 1.15f, y + 0.45f, side * 3.1f), new Vector3(0.75f, 0.24f, 0.55f), 0.35f, b + side * 9, 5, 8);
            }

            // Build all 240 individual wax candle bodies matching ShaftMap.ChapelCandles() (flames live on separate toggleable Parts in ShaftLife!).
            Vector3[] tips = ShaftMap.ChapelCandles();
            var rng = new Rng(909);
            for (int i = 0; i < tips.Length; i++)
            {
                Vector3 tip = tips[i];
                float floorY = tip.x > 19.6f ? y + (tip.x > 21.1f ? 1.12f : tip.x > 20.35f ? 0.70f : 0.28f)
                    : Mathf.Abs(tip.z) > 3.1f ? y + 0.52f : y;
                Vector3 root = new Vector3(tip.x, floorY, tip.z);
                float r = rng.Range(0.038f, 0.072f);
                // Tall candles near entrance stand on thin wrought-iron pricket stems.
                if (tip.y - floorY > 0.88f)
                {
                    float stemTop = tip.y - rng.Range(0.32f, 0.48f);
                    part[Slot.DarkMetal].Tube(new[] { root, new Vector3(root.x, stemTop, root.z) }, new[] { 0.032f, 0.018f }, 5);
                    part[Slot.OldBrass].Blob(new Vector3(root.x, stemTop, root.z), new Vector3(0.11f, 0.035f, 0.11f), 0f, 0, 4, 6);
                    root.y = stemTop;
                }
                Vector3 mid = Vector3.Lerp(root, tip, 0.52f) + new Vector3(rng.Signed() * 0.015f, 0f, rng.Signed() * 0.015f);
                part[Slot.Wax].Tube(new[] { root, mid, tip }, new[] { r * 1.35f, r, r * 0.88f }, 6, 0.14f, i + 11, false, true);
                if (i % 4 == 0)
                    part[Slot.Wax].Blob(root + Vector3.up * 0.03f, new Vector3(r * 2.4f, 0.055f, r * 2.4f), 0.3f, i, 4, 6);
            }
        }

        /// <summary>
        /// Builds the three-storey-high (~10.5 m tall) Sealed Door made entirely of closed sculpted hands pressed shut
        /// across a monumental pointed gothic portal on the South landing.
        /// </summary>
        static void BuildSealedDoor(Part part)
        {
            float y = ShaftMap.DoorY;
            float zDoor = -17.35f;
            const float halfW = 2.75f, springY = 6.2f, apexY = 10.6f;

            // Stepped monumental gothic stone & gilt archivolt portal rising three storeys tall.
            for (int ring = 0; ring < 3; ring++)
            {
                float grow = 1f + ring * 0.15f;
                float zOff = zDoor + 0.18f + ring * 0.36f;
                var arch = new Vector3[25];
                for (int i = 0; i <= 24; i++)
                {
                    Vector2 p = GothicCraft.ArchOutline(i / 24f, halfW * grow, -0.1f, springY, apexY + ring * 0.72f);
                    arch[i] = new Vector3(p.x, y + p.y, zOff);
                }
                part[ring == 1 ? Slot.OldBrass : Slot.Stone].Tube(arch, Curve.Taper(25, ring == 1 ? 0.18f : 0.38f, ring == 1 ? 0.18f : 0.38f), 7, 0.06f, ring + 1);
            }

            // Gothic crockets climbing the outer gable arch to a tall spire finial.
            for (int s = -1; s <= 1; s += 2)
            {
                var gable = new Vector3[6];
                for (int k = 0; k < 6; k++)
                {
                    float t = s < 0 ? Mathf.Lerp(0.26f, 0.49f, k / 5f) : Mathf.Lerp(0.74f, 0.51f, k / 5f);
                    Vector2 p = GothicCraft.ArchOutline(t, halfW * 1.42f, 0f, springY, apexY + 1.85f);
                    gable[k] = new Vector3(p.x, y + p.y, zDoor + 0.92f);
                }
                Ornament.Crockets(part[Slot.Stone], gable, new Vector3(s * 0.85f, 0.35f, 0.4f).normalized, 6, 0.42f);
                // Massive ossuary jamb buttress piers flanking the portal.
                GothicCraft.ButtressPier(part, new Vector3(s * 3.75f, y, zDoor + 0.45f), Vector3.forward, Vector3.up, 1.35f, 1.45f, 9.2f, true);
            }
            Ornament.Spire(part[Slot.Stone], part[Slot.Gilt], new Vector3(0f, y + apexY + 1.55f, zDoor + 0.88f), Vector3.up, Vector3.forward, 0.65f, 3.2f);

            // Recessed dark stone & bronze door leaves forming the sealed plane behind the hands.
            part[Slot.Stone].Surface(16, 18, false, (u, v) =>
            {
                float x = Mathf.Lerp(-halfW, halfW, u);
                float top = GothicCraft.ArchTop(x, halfW, springY, apexY);
                float seam = Mathf.Abs(x) < 0.08f ? -0.14f : 0f;
                return new Vector3(x, y + Mathf.Lerp(0f, top, v), zDoor + seam);
            }, new Vector3(0f, y + 4f, zDoor - 8f), null, 3f, 5f);

            // Heavy vertical iron seam strap and bolted crossbars riveted straight across both leaves (cannot be opened).
            part[Slot.DarkMetal].Box(new Vector3(0f, y + apexY * 0.48f, zDoor + 0.08f), new Vector3(0.24f, apexY * 0.94f, 0.18f));
            foreach (float barY in new[] { 1.4f, 3.8f, 6.2f })
                part[Slot.DarkMetal].Box(new Vector3(0f, y + barY, zDoor + 0.10f), new Vector3(halfW * 1.94f, 0.24f, 0.16f));

            // DENSE BAS-RELIEF OF 94 CLENCHED SCULPTED FISTS covering all three storeys of the unopenable door edge to edge!
            // 1. Eleven monumental pairs of clenched fists reaching RIGHT OVER the central iron seam so knuckles lock tight across it!
            var rng = new Rng(4242);
            for (int row = 0; row < 11; row++)
            {
                float hy = y + 0.56f + row * 0.90f;
                float size = Mathf.Lerp(1.52f, 0.94f, row / 10f);
                for (int side = -1; side <= 1; side += 2)
                {
                    // Wrists sink cleanly into the stone leaves so the blunt knuckle walls meet tightly right across the central seam!
                    Vector3 wrist = new Vector3(side * (0.56f + rng.Signed() * 0.05f), hy + (side > 0 ? 0.14f : -0.10f), zDoor + 0.18f);
                    Vector3 reach = new Vector3(-side * 0.98f, rng.Signed() * 0.14f, 0.08f).normalized;
                    Frame hf = Frame.Facing(wrist, reach, Vector3.forward);
                    // Carved stone & tarnished bronze predominate so the door feels hewn from ancient tomb masonry (rare weathered bone accents).
                    Slot mat = row % 3 == 1 ? Slot.OldBrass : (row % 5 == 0 && side > 0) ? Slot.OldBone : Slot.Stone;
                    ClosedHandRelief(part[mat], hf, size, side, row * 19 + side + 10);
                }
            }

            // 2. Seventy-two densely packed clenched fists emerging across both stone leaves from sill to pointed gothic apex!
            for (int row = 0; row < 13; row++)
            {
                float hy = y + 0.44f + row * 0.77f;
                int cols = row < 7 ? 7 : row < 10 ? 5 : 3;
                for (int c = 0; c < cols; c++)
                {
                    float u = cols == 1 ? 0f : (c + 0.5f) / cols * 2f - 1f;
                    float x = u * (halfW * 0.88f) + rng.Signed() * 0.09f;
                    if (Mathf.Abs(x) < 0.54f && row < 11) continue;
                    float maxY = GothicCraft.ArchTop(x, halfW * 0.94f, springY, apexY - 0.20f);
                    if (hy > y + maxY - 0.28f) continue;
                    float size = rng.Range(0.84f, 1.16f);
                    float s = x < 0f ? -1f : 1f;
                    Vector3 dir = new Vector3(-s * rng.Range(0.62f, 0.98f), rng.Range(-0.28f, 0.46f), 0.10f).normalized;
                    Frame hf = Frame.Facing(new Vector3(x, hy, zDoor + 0.12f + rng.Range(0f, 0.08f)), dir, Vector3.forward);
                    Slot mat = (row + c) % 3 == 0 ? Slot.OldBrass : (row * 3 + c) % 7 == 0 ? Slot.OldBone : Slot.Stone;
                    ClosedHandRelief(part[mat], hf, size, s, 200 + row * 17 + c);
                }
            }
            // Heavy iron padlock chains lashed diagonally across the lower portal buttresses + carved stone threshold step.
            part[Slot.Stone].Box(new Vector3(0f, y + 0.14f, zDoor + 0.65f), new Vector3(7.6f, 0.28f, 1.35f), 0.92f);
            for (int side = -1; side <= 1; side += 2)
            {
                GothicCraft.ChainLinks(part[Slot.DarkMetal], new[]
                {
                    new Vector3(side * 3.1f, y + 3.6f, zDoor + 0.85f),
                    new Vector3(side * 1.4f, y + 2.4f, zDoor + 0.58f),
                    new Vector3(0f, y + 2.15f, zDoor + 0.52f)
                }, 0.24f);
                part[Slot.Stone].Place(new Vector3(side * 3.35f, y + 0.58f, zDoor + 1.55f)).Lathe(8, false, V(0.54f, -0.58f), V(0.46f, 0.28f), V(0.58f, 0.45f), V(0.42f, 0.58f));
            }
            part[Slot.Stone].ResetPlace();
        }

        /// <summary>
        /// One unmistakable sculpted CLENCHED FIST in bas-relief: slender wrist emerging directly out of the door stone,
        /// compact cupped palm, four bold knuckle domes with tightly curled fingers pressed back into the palm (zero straight
        /// protruding toes), and a thick thumb folded diagonally right across the front of the curled fingers.
        /// </summary>
        static void ClosedHandRelief(Shape shape, Frame frame, float size, float side, int seed)
        {
            var rng = new Rng(4900 + seed);
            float rollRad = (rng.Signed() * 14f) * Mathf.Deg2Rad;
            float cr = Mathf.Cos(rollRad), sr = Mathf.Sin(rollRad);
            Vector3 At(float x, float y, float z)
            {
                float rx = x * cr - y * sr;
                float ry = x * sr + y * cr;
                return frame.Point(new Vector3(rx, ry, z) * size);
            }

            // 1. Slender carved wrist & forearm sinking cleanly back into the stone door leaf (-Y sinks into stone).
            shape.Sweep(
                new[] { At(0f, -0.12f, -0.44f), At(0f, -0.02f, -0.18f), At(0f, 0.03f, -0.01f), At(0f, 0.055f, 0.14f), At(0f, 0.06f, 0.26f) },
                new[] { V(0.105f, 0.075f) * size, V(0.088f, 0.068f) * size, V(0.082f, 0.064f) * size, V(0.148f, 0.082f) * size, V(0.168f, 0.086f) * size },
                frame.X, 8);
            // Two taut carpal tendons along the emerging wrist so the transition from stone to wrist reads organically.
            for (int t = -1; t <= 1; t += 2)
                shape.Tube(new[] { At(t * 0.028f, -0.05f, -0.32f), At(t * 0.024f, 0.062f, -0.04f), At(t * 0.034f, 0.085f, 0.08f) },
                    new[] { 0.018f * size, 0.017f * size, 0.014f * size }, 5);

            // 2. Fleshy thenar thumb-base mound cupping the inner heel of the fist.
            shape.Blob(At(-0.105f * side, 0.095f, 0.10f), new Vector3(0.078f, 0.068f, 0.098f) * size, 0.08f, seed, 6, 8);

            // 3. Four prominent MCP knuckle domes + tightly curled fingers folded 180 deg back into the palm (BLUNT fist wall!).
            float[] fx = { -0.126f, -0.042f, 0.042f, 0.126f };
            float[] fTop = { 0.315f, 0.335f, 0.325f, 0.292f };
            float[] fRad = { 0.043f, 0.044f, 0.042f, 0.038f };
            for (int f = 0; f < 4; f++)
            {
                float x = fx[f] * side;
                float top = fTop[f];
                float r = fRad[f] * size;
                // Distinct round MCP knuckle dome protruding along the blunt distal edge of the fist!
                shape.Blob(At(x, 0.072f, top + 0.018f), new Vector3(r * 1.12f, r * 1.05f, r * 1.10f), 0.06f, seed + f, 6, 8);
                // Tightly folded finger: rises from knuckle dome into a proud curled phalanx roll (y=+0.155), bends sharply back into the palm crease!
                Vector3 k0 = At(x, 0.055f, top);
                Vector3 k1 = At(x, 0.146f, top - 0.018f);
                Vector3 k2 = At(x, 0.158f, top - 0.118f);
                Vector3 k3 = At(x, 0.082f, top - 0.178f);
                shape.Tube(new[] { k0, k1, k2, k3 }, new[] { r * 1.02f, r * 1.04f, r * 0.98f, r * 0.82f }, 6, 0f, 0, true, true);
            }

            // 4. Bold unmistakable THUMB clamped diagonally right ACROSS the front face of the clenched fingers (y=+0.205 proud!).
            Vector3 th0 = At(-0.145f * side, 0.068f, 0.055f);
            Vector3 th1 = At(-0.188f * side, 0.142f, 0.175f);
            Vector3 th2 = At(-0.048f * side, 0.204f, 0.212f);
            Vector3 th3 = At( 0.088f * side, 0.188f, 0.205f);
            Vector3 th4 = At( 0.122f * side, 0.154f, 0.186f);
            shape.Tube(new[] { th0, th1, th2, th3, th4 },
                new[] { 0.054f * size, 0.052f * size, 0.048f * size, 0.044f * size, 0.036f * size }, 7, 0f, 0, true, true);
            // Pronounced thumb-knuckle joint catching grazing light as the thumb wraps over the index finger.
            shape.Blob(th1, new Vector3(0.054f, 0.052f, 0.054f) * size, 0.05f, seed + 41, 6, 8);
        }
    }
}
