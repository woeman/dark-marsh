using System;
using UnityEngine;

namespace DarkMarsh
{
    /// <summary>
    /// Master procedural assembly for the Shaft: coordinates carved stonework, living roots, water curtain,
    /// swinging Great Bell, 240 Wax Chapel flames, and the three-layer living gothic city far below.
    /// </summary>
    public sealed class ShaftModel : Rig
    {
        public readonly Part Root, TopMarsh, Wall, Stairs, WaxChapel, SealedDoor, WallRoots, RootBridge, RootVeins;
        public readonly Part GreatBell, WaterLip;
        public readonly Part CityLayer1, CityLayer2, CityLayer3;
        public readonly Part[] PipeRanks = new Part[4];
        public readonly Part[] FallingDrops;
        public readonly Part[] Rain;
        public readonly ShaftLife.WingedThing[] WingedFlock;
        public readonly ShaftLife.MooringRig MooringRope;
        public readonly Part[] ChapelFlames;
        public readonly Part[] CityLights;

        static Vector2 V(float x, float y) => new Vector2(x, y);

        public ShaftModel()
        {
            Root = Add("The Shaft", null, Vector3.zero);
            TopMarsh = Add("ShaftMarsh", Root, Vector3.zero);
            Wall = Add("ShaftWall", Root, Vector3.zero);
            for (int i = 0; i < PipeRanks.Length; i++)
                PipeRanks[i] = Add("ShaftPipes " + i, Root, Vector3.zero);
            Stairs = Add("ShaftStairs", Root, Vector3.zero);
            WaxChapel = Add("ChapelStone", Root, Vector3.zero);
            SealedDoor = Add("ShaftDoor", Root, Vector3.zero);
            WallRoots = Add("ShaftRoots", Root, Vector3.zero);
            RootBridge = Add("ShaftRootBridge", Root, Vector3.zero);
            RootVeins = Add("RootPulseVeins", Root, Vector3.zero);
            GreatBell = Add("ShaftGreatBell", Root, new Vector3(ShaftMap.BellPos.x, ShaftMap.BellPos.y + 1.85f, ShaftMap.BellPos.z));
            WaterLip = Add("ShaftWaterLip", Root, Vector3.zero);

            CityLayer1 = Add("CityLayer1", Root, Vector3.zero);
            CityLayer2 = Add("CityLayer2", Root, Vector3.zero);
            CityLayer3 = Add("CityLayer3", Root, Vector3.zero);

            ShaftRoots.BuildTopMarsh(TopMarsh);
            ShaftStone.BuildShaftWall(this, Wall, PipeRanks);
            ShaftStone.BuildStairAndLedges(Stairs, WaxChapel, SealedDoor);
            ShaftStone.BuildGreatBell(GreatBell);
            ShaftRoots.BuildWallRoots(WallRoots);
            ShaftRoots.BuildRootBridge(RootBridge, RootVeins);
            ShaftLife.BuildWaterLip(WaterLip);

            BuildCityLayer1(CityLayer1);
            BuildCityLayer2(CityLayer2);
            BuildCityLayer3(CityLayer3);

            FallingDrops = ShaftLife.BuildFallingDrops(this, Root);
            Rain = ShaftLife.BuildRain(this, Root);
            WingedFlock = ShaftLife.BuildWingedFlock(this, Root);
            MooringRope = ShaftLife.BuildMooringRope(this, Root);
            ChapelFlames = ShaftLife.BuildChapelFlames(this, WaxChapel);
            CityLights = ShaftLife.BuildCityLights(this, CityLayer2);

            // Box-project stone, gilt, wax and bone across carved architectural pieces so grain stays crisp.
            foreach (Part part in new[] { Wall, Stairs, WaxChapel, SealedDoor, GreatBell, CityLayer1, CityLayer2, CityLayer3 })
                GothicCraft.ProjectPart(part, 0.32f);
            ShaftLife.PoseFallingDrops(FallingDrops, 0f);
            ShaftLife.PoseRain(Rain, 0f);
            ShaftLife.PoseCityLights(CityLights, 0f);
        }

        // ---- THE THREE-LAYER UNDERGROUND CITY (THE CENTREPIECE VIEW) ----

        /// <summary>
        /// Layer 1 (Y = -92 m to -118 m): three monumental arched gothic sky-viaducts crossing the widened chasm
        /// off-centre so the central well stays open for deep parallax, crowned with needle spires and violet conduits.
        /// </summary>
        static void BuildCityLayer1(Part part)
        {
            float baseY = ShaftMap.CityLayer1Y;
            var rng = new Rng(9100);
            float[] angles = { 18f, 134f, 252f };
            float[] offsets = { 9.5f, -9.5f, 10.2f };

            for (int b = 0; b < 3; b++)
            {
                float rad = angles[b] * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad));
                Vector3 perp = new Vector3(-dir.z, 0f, dir.x);
                Vector3 centre = perp * offsets[b] + Vector3.up * baseY;
                Frame f = Frame.Facing(centre, dir, Vector3.up);
                Vector3 At(float x, float y, float z) => f.Point(new Vector3(x, y, z));

                // Roadway deck swept as a ribbed stone causeway (76 m long, 4.4 m wide).
                var deckPath = new Vector3[13];
                var deckRad = new Vector2[13];
                for (int i = 0; i < 13; i++)
                {
                    float z = Mathf.Lerp(-38f, 38f, i / 12f);
                    deckPath[i] = At(0f, 1.3f + Mathf.Cos(z / 38f * Mathf.PI * 0.5f) * 0.8f, z);
                    deckRad[i] = V(2.4f, 0.65f);
                }
                part[Slot.Stone].Sweep(deckPath, deckRad, f.X, 8, 0.2f);

                // Carved gothic deck cross-ribs & bronze curb rails so the sky-viaduct reads intricately from straight above!
                for (int r = -12; r <= 12; r++)
                {
                    float zr = r * 3.0f;
                    part[Slot.Stone].Tube(new[] { At(-2.35f, 1.95f, zr), At(0f, 2.05f, zr), At(2.35f, 1.95f, zr) }, new[] { 0.22f, 0.26f, 0.22f }, 5);
                }
                for (int s = -1; s <= 1; s += 2)
                {
                    var vein = new Vector3[13];
                    for (int i = 0; i < 13; i++) vein[i] = deckPath[i] + f.X * (s * 1.98f) + Vector3.down * 0.45f;
                    part[Slot.Sprite].Tube(vein, Curve.Taper(13, 0.14f, 0.14f), 5);
                }

                // Seven soaring pointed-arch viaduct spans & tall gothic needle spires rising above the piers.
                for (int span = -3; span <= 3; span++)
                {
                    float zPier = span * 10.2f;
                    // Pier shaft plunging down into Layer 2 below.
                    Vector3 top = At(0f, 1.2f, zPier);
                    Vector3 foot = At(0f, -26f, zPier);
                    part[Slot.Stone].Tube(new[] { top, Vector3.Lerp(top, foot, 0.5f), foot }, new[] { 1.35f, 1.55f, 2.25f }, 7, 0.1f, b * 19 + span);

                    // Pointed gothic viaduct arch rib between adjacent piers.
                    if (span < 3)
                    {
                        float zNext = (span + 1) * 10.2f, zMid = (zPier + zNext) * 0.5f;
                        for (int side = -1; side <= 1; side += 2)
                        {
                            var arch = new Vector3[11];
                            for (int k = 0; k <= 10; k++)
                            {
                                float t = k / 10f;
                                float zz = Mathf.Lerp(zPier + 0.8f, zNext - 0.8f, t);
                                float rise = Mathf.Sin(t * Mathf.PI);
                                arch[k] = At(side * 1.85f, -7.2f + rise * 7.8f + (1f - Mathf.Abs(t - 0.5f) * 2f) * 1.1f, zz);
                            }
                            part[Slot.Stone].Tube(arch, Curve.Taper(11, 0.48f, 0.48f), 6);
                        }
                        // Pointed parapet tracery & overhanging stone bartizan brackets along the viaduct deck.
                        for (int side = -1; side <= 1; side += 2)
                            part[Slot.OldBrass].Tube(new[] { At(side * 2.1f, 2.35f, zPier), At(side * 2.1f, 2.35f, zNext) }, new[] { 0.14f, 0.14f }, 5);
                        if (Mathf.Abs(span) <= 1)
                            for (int side = -1; side <= 1; side += 2)
                                part[Slot.Stone].Tube(Curve.Through(5, At(side * 2.2f, 1.8f, zMid), At(side * 3.8f, 0.8f, zMid), At(side * 2.4f, -3.5f, zMid)), Curve.Taper(5, 0.34f, 0.42f), 5);
                    }

                    // Towering gothic needle spires & lantern belfries rising from alternating piers (piercing upward into the Shaft haze!).
                    if (Mathf.Abs(span) <= 2 && (span + b) % 2 == 0)
                    {
                        float spireH = rng.Range(18f, 30f);
                        Vector3 spireBase = At((span % 2 == 0 ? 1f : -1f) * 2.15f, 1.6f, zPier);
                        BuildCathedralSpire(part, spireBase, f.Z, 1.95f, spireH, true, rng);
                    }
                    // Smaller gothic parapet pinnacles between spires so the sky-viaduct silhouette reads intricately from 100 m up!
                    else if (Mathf.Abs(span) <= 3)
                    {
                        for (int side = -1; side <= 1; side += 2)
                            Ornament.Spire(part[Slot.Stone], part[Slot.Glass], At(side * 2.2f, 2.0f, zPier), Vector3.up, f.Z, 0.52f, 4.6f);
                    }
                }
            }
        }

        /// <summary>
        /// Layer 2 (Y = -124 m to -152 m): the grand subterranean gothic city — concentric ring avenues,
        /// 6 radiating streets, 54 steep-pitched cathedral roofs, rose gables, belfries, spires, and anchoring King roots.
        /// </summary>
        static void BuildCityLayer2(Part part)
        {
            float baseY = ShaftMap.CityLayer2Y;
            var rng = new Rng(9200);

            // Concentric street terraces & fine bioluminescent street curb veins (delicate luminous seams, never thick neon tracks!).
            float[] streetRadii = { 12.2f, 25.5f, 40.5f };
            for (int rIdx = 0; rIdx < streetRadii.Length; rIdx++)
            {
                float r = streetRadii[rIdx];
                part[Slot.Stone].Surface(48, 2, true, (u, v) =>
                {
                    float a = u * Mathf.PI * 2f;
                    float rr = r + (v - 0.5f) * 3.8f;
                    return new Vector3(Mathf.Cos(a) * rr, baseY, Mathf.Sin(a) * rr);
                }, new Vector3(0f, baseY - 20f, 0f), null, 18f, 1.5f);
                for (int edge = -1; edge <= 1; edge += 2)
                {
                    var curb = new Vector3[49];
                    for (int i = 0; i <= 48; i++)
                    {
                        float a = i % 48 / 48f * Mathf.PI * 2f;
                        curb[i] = new Vector3(Mathf.Cos(a) * (r + edge * 1.95f), baseY + 0.20f, Mathf.Sin(a) * (r + edge * 1.95f));
                    }
                    part[Slot.Sprite].Tube(curb, Curve.Taper(49, 0.09f, 0.09f), 4, 0f, 0, false, false);
                }
            }

            // Six radiating grand avenues connecting inner ring (r = 9 m) out to the cavern skirt (r = 52 m).
            for (int spoke = 0; spoke < 6; spoke++)
            {
                float a = (spoke * 60f + 30f) * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 side = new Vector3(-dir.z, 0f, dir.x);
                for (int edge = -1; edge <= 1; edge += 2)
                    part[Slot.Sprite].Tube(new[] { dir * 9.5f + side * (edge * 1.6f) + Vector3.up * (baseY + 0.22f), dir * 50f + side * (edge * 1.6f) + Vector3.up * (baseY + 0.22f) }, new[] { 0.085f, 0.085f }, 4);
                part[Slot.Stone].Sweep(new[] { dir * 9f + Vector3.up * (baseY - 0.1f), dir * 52f + Vector3.up * (baseY - 0.1f) }, new[] { V(1.75f, 0.35f), V(1.75f, 0.35f) }, side, 6, 0.2f);
            }

            // Inner Cloister Gallery surrounding the central abyssal well (r = 8.8 m) with 12 delicate pointed spires & arched bridges!
            var oculusRing = new Vector3[37];
            for (int i = 0; i <= 36; i++)
            {
                float a = i % 36 / 36f * Mathf.PI * 2f;
                oculusRing[i] = new Vector3(Mathf.Cos(a) * 8.8f, baseY + 0.65f, Mathf.Sin(a) * 8.8f);
            }
            part[Slot.Stone].Tube(oculusRing, Curve.Taper(37, 0.65f, 0.65f), 7, 0f, 0, false, false);
            part[Slot.OldBrass].Tube(oculusRing, Curve.Taper(37, 0.22f, 0.22f), 5, 0f, 0, false, false);
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f * Mathf.Deg2Rad;
                Vector3 p = new Vector3(Mathf.Cos(a) * 8.9f, baseY + 0.9f, Mathf.Sin(a) * 8.9f);
                Ornament.Spire(part[Slot.Stone], part[Slot.OldBrass], p, Vector3.up, new Vector3(-Mathf.Cos(a), 0f, -Mathf.Sin(a)), 0.55f, 6.2f + (i % 3) * 1.8f);
            }

            // RING A (r = 17.5 m): 12 grand carved cathedral naves facing inward around the central ring avenue!
            for (int i = 0; i < 12; i++)
            {
                float deg = i * 30f + 5f;
                // Keep clear of the 6 radiating avenues (30, 90, 150, 210, 270, 330).
                if (Mathf.Abs(Mathf.Repeat(deg - 30f + 30f, 60f) - 30f) < 9f) deg += 11f;
                float rad = deg * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Cos(rad) * 18.2f, baseY, Mathf.Sin(rad) * 18.2f);
                Vector3 inward = new Vector3(-Mathf.Cos(rad), 0f, -Mathf.Sin(rad));
                BuildCathedralBlock(part, pos, inward, rng.Range(4.8f, 6.4f), rng.Range(7.5f, 10.5f), rng.Range(11f, 18f), i % 2 == 0, rng);
            }

            // RING B (r = 32.5 m): 18 soaring pitched basilicas, rose transepts & belfry towers!
            for (int i = 0; i < 18; i++)
            {
                float deg = i * 20f + 10f;
                if (Mathf.Abs(Mathf.Repeat(deg - 30f + 30f, 60f) - 30f) < 7f) continue;
                float rad = deg * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Cos(rad) * 32.8f, baseY + rng.Range(-1.2f, 2.2f), Mathf.Sin(rad) * 32.8f);
                Vector3 inward = new Vector3(-Mathf.Cos(rad), 0f, -Mathf.Sin(rad));
                BuildCathedralBlock(part, pos, inward, rng.Range(5.5f, 7.8f), rng.Range(9f, 13f), rng.Range(14f, 24f), i % 3 != 1, rng);
            }

            // RING C (r = 46.5 m): 24 tall outer perimeter cathedral gables and spire clusters dissolving into the cavern wall.
            for (int i = 0; i < 24; i++)
            {
                float deg = i * 15f + 7.5f;
                float rad = deg * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Cos(rad) * 47.5f, baseY + rng.Range(-2f, 4f), Mathf.Sin(rad) * 47.5f);
                Vector3 inward = new Vector3(-Mathf.Cos(rad), 0f, -Mathf.Sin(rad));
                BuildCathedralBlock(part, pos, inward, rng.Range(6.2f, 8.8f), rng.Range(10f, 14f), rng.Range(16f, 28f), i % 2 == 1, rng);
            }

            // Colossal roots of the Drowned King plunging down from the Shaft wall right through the roofs of Layer 2!
            for (int r = 0; r < 6; r++)
            {
                float deg = r * 60f + 12f;
                float rad = deg * Mathf.Deg2Rad;
                Vector3 top = new Vector3(Mathf.Cos(rad) * 20f, -86f, Mathf.Sin(rad) * 20f);
                Vector3 mid = new Vector3(Mathf.Cos(rad + 0.14f) * 27f, -114f, Mathf.Sin(rad + 0.14f) * 27f);
                Vector3 foot = new Vector3(Mathf.Cos(rad + 0.24f) * 34f, baseY - 4f, Mathf.Sin(rad + 0.24f) * 34f);
                part[Slot.WetBark].Tube(Curve.Through(9, top, mid, foot), Curve.Taper(9, 2.2f, 3.6f), 8, 0.34f, 950 + r);
            }
        }

        /// <summary>
        /// Builds one richly carved subterranean gothic cathedral block: steep pitched roof with cresting ridge,
        /// flying buttress ribs, glowing cold-white lancet rows, and optional tall needle spire fleche.
        /// </summary>
        static void BuildCathedralBlock(Part part, Vector3 basePos, Vector3 forward, float width, float length, float height, bool hasSpire, Rng rng)
        {
            Frame f = Frame.Facing(basePos, forward, Vector3.up);
            Vector3 At(float x, float y, float z) => f.Point(new Vector3(x, y, z));
            float hw = width * 0.5f, hl = length * 0.5f;
            float eaveY = height * 0.54f;

            // Steep gothic nave walls + high pitched A-frame roof swept as a 5-point gothic profile (never a cube!).
            // Profile around cross-section: bottom-left, eave-left, steep-ridge, eave-right, bottom-right.
            Vector2[] profile = { V(-hw, 0f), V(-hw * 0.96f, eaveY), V(0f, height), V(hw * 0.96f, eaveY), V(hw, 0f) };
            // Extrude front-to-back as stone walls (lower) and tarnished bronze/slate steep roof (upper).
            part[Slot.Stone].Surface(4, 3, false, (u, v) =>
            {
                int idx = Mathf.RoundToInt(u * 4f);
                Vector2 p = profile[idx];
                float z = Mathf.Lerp(-hl, hl, v);
                return At(p.x, idx == 2 ? eaveY : p.y, z);
            }, At(0f, eaveY * 0.4f, 0f), null, 3f, 2f);

            // Steep pitched gothic weathered-patina bronze & slate roof slabs overhanging the eaves!
            for (int side = -1; side <= 1; side += 2)
            {
                part[rng.Next() < 0.58f ? Slot.OldBrass : Slot.Stone].Surface(2, 3, false, (u, v) =>
                {
                    float z = Mathf.Lerp(-hl * 1.04f, hl * 1.04f, v);
                    float x = Mathf.Lerp(0f, side * hw * 1.08f, u);
                    float y = Mathf.Lerp(height, eaveY - 0.35f, Mathf.Pow(u, 0.85f));
                    return At(x, y, z);
                }, At(0f, eaveY * 0.5f, 0f), null, 2f, 3f);
            }
            // Front & back pointed triangular gothic gable facades + raised gilt-bronze gable bargeboard ribs.
            for (int end = -1; end <= 1; end += 2)
            {
                float z = end * hl;
                part[Slot.Stone].Surface(4, 3, false, (u, v) =>
                {
                    float x = Mathf.Lerp(-hw, hw, u);
                    float top = Mathf.Lerp(height, eaveY, Mathf.Abs(u * 2f - 1f));
                    return At(x, Mathf.Lerp(0f, top, v), z);
                }, At(0f, eaveY * 0.5f, -z * 2f), null, 2f, 2f);
            }
            part[Slot.OldBrass].Tube(new[] { At(-hw * 1.06f, eaveY - 0.15f, hl * 1.04f), At(0f, height + 0.18f, hl * 1.04f), At(hw * 1.06f, eaveY - 0.15f, hl * 1.04f) }, new[] { 0.22f, 0.26f, 0.22f }, 4);
            // Gilt roof ridge cresting running along the top spine.
            part[Slot.OldBrass].Tube(new[] { At(0f, height + 0.15f, -hl * 1.05f), At(0f, height + 0.15f, hl * 1.05f) }, new[] { 0.24f, 0.24f }, 5);

            // Three pairs of curved flying buttresses bracing both sides of the nave!
            for (int k = -1; k <= 1; k++)
            {
                float z = k * (hl * 0.62f);
                for (int side = -1; side <= 1; side += 2)
                {
                    part[Slot.Stone].Tube(Curve.Through(5,
                        At(side * hw * 0.9f, eaveY * 0.92f, z),
                        At(side * hw * 1.32f, eaveY * 0.65f, z),
                        At(side * hw * 1.48f, 0f, z)), Curve.Taper(5, 0.26f, 0.42f), 4);
                }
            }

            // Backlit cold-white stained glass lancet rows, upper clerestory dormers & front gable tracery!
            for (int side = -1; side <= 1; side += 2)
            {
                for (int k = -1; k <= 1; k++)
                    part[Slot.Glass].Card(At(side * (hw * 0.99f), eaveY * 0.56f, k * (hl * 0.54f)), f.Z * (hl * 0.16f), Vector3.up * (eaveY * 0.30f));
                // Glowing upper clerestory skylight strips set into the pitched roof slope so roofs shine cleanly from straight above!
                for (int k = -1; k <= 1; k += 2)
                    part[Slot.Glass].Card(At(side * (hw * 0.54f), Mathf.Lerp(height, eaveY, 0.48f) + 0.14f, k * (hl * 0.42f)), f.Z * (hl * 0.16f), Vector3.up * 0.42f);
            }
            // Glowing rose window & twin lower lancets on the front gable facing the Shaft centre!
            part[Slot.Glass].Blob(At(0f, eaveY * 0.86f, hl + 0.10f), new Vector3(hw * 0.38f, hw * 0.38f, 0.15f), 0f, 0, 5, 8);
            for (int side = -1; side <= 1; side += 2)
                part[Slot.Glass].Card(At(side * (hw * 0.36f), eaveY * 0.38f, hl + 0.10f), f.X * (hw * 0.13f), Vector3.up * (eaveY * 0.26f));

            // Needle cathedral spire / fleche piercing upward from the ridge!
            if (hasSpire)
                BuildCathedralSpire(part, At(0f, height - 0.8f, hl * 0.35f), forward, width * 0.36f, rng.Range(9f, 18f), false, rng);
        }

        /// <summary>Builds a slender crocketed gothic needle spire with a glowing belfry lantern chamber.</summary>
        static void BuildCathedralSpire(Part part, Vector3 basePos, Vector3 forward, float baseWidth, float height, bool lantern, Rng rng)
        {
            Frame f = Frame.Facing(basePos, forward, Vector3.up);
            Vector3 At(float x, float y, float z) => f.Point(new Vector3(x, y, z));
            // Tapered octagonal stone belfry shaft into a sharp needle spire.
            part[Slot.Stone].Tube(
                new[] { At(0f, 0f, 0f), At(0f, height * 0.32f, 0f), At(0f, height * 0.36f, 0f), At(0f, height * 0.96f, 0f), At(0f, height, 0f) },
                new[] { baseWidth * 0.65f, baseWidth * 0.56f, baseWidth * 0.44f, baseWidth * 0.06f, 0.02f }, 6, 0.05f, 3, true, true);
            // Four corner pinnacles around the belfry shoulder.
            for (int c = 0; c < 4; c++)
            {
                float a = (c + 0.5f) * Mathf.PI * 0.5f;
                Vector3 off = (f.X * Mathf.Cos(a) + f.Z * Mathf.Sin(a)) * (baseWidth * 0.58f);
                part[Slot.Stone].Tube(new[] { basePos + off, basePos + off + Vector3.up * (height * 0.44f) }, new[] { baseWidth * 0.16f, 0.04f }, 4);
            }
            // Glowing cold-white lantern band inside the spire belfry so spires read crisply from 120 m up!
            if (lantern)
                part[Slot.Glass].Blob(At(0f, height * 0.25f, 0f), new Vector3(baseWidth * 0.58f, height * 0.09f, baseWidth * 0.58f), 0f, 0, 5, 7);
            part[Slot.Gilt].Tube(new[] { At(0f, height * 0.94f, 0f), At(0f, height * 1.12f, 0f) }, new[] { baseWidth * 0.08f, 0.015f }, 4);
        }

        /// <summary>
        /// Layer 3 (Y = -158 m to -188 m): the deep subterranean foundry basin — concentric bioluminescent violet
        /// canal rings, radiating glowing aqueducts, dark catenary vault ribs, and monumental ribbed domes.
        /// </summary>
        static void BuildCityLayer3(Part part)
        {
            float baseY = ShaftMap.CityLayer3Y;
            // Deep dark abyssal floor disc far beneath everything so zero sky ever shows under the city.
            part[Slot.Shroud].Surface(36, 6, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f;
                float r = Mathf.Lerp(0.1f, 84f, v);
                return new Vector3(Mathf.Cos(a) * r, baseY - 12f, Mathf.Sin(a) * r);
            }, new Vector3(0f, baseY - 50f, 0f), null, 8f, 8f);

            // Three fine concentric bioluminescent violet canal rings + stone viaduct embankments (broken from bullseye look!).
            float[] canalRadii = { 18.2f, 34.5f, 52.0f };
            for (int c = 0; c < canalRadii.Length; c++)
            {
                float r = canalRadii[c];
                float w = 0.85f;
                part[Slot.Sprite].Surface(48, 2, true, (u, v) =>
                {
                    float a = u * Mathf.PI * 2f;
                    float rr = r + (v - 0.5f) * w;
                    return new Vector3(Mathf.Cos(a) * rr, baseY + 0.45f, Mathf.Sin(a) * rr);
                }, new Vector3(0f, baseY - 20f, 0f), null, 12f, 1f);

                for (int edge = -1; edge <= 1; edge += 2)
                {
                    var wall = new Vector3[49];
                    for (int i = 0; i <= 48; i++)
                    {
                        float a = i % 48 / 48f * Mathf.PI * 2f;
                        wall[i] = new Vector3(Mathf.Cos(a) * (r + edge * (w * 0.65f + 0.5f)), baseY + 1.4f, Mathf.Sin(a) * (r + edge * (w * 0.65f + 0.5f)));
                    }
                    part[Slot.Stone].Tube(wall, Curve.Taper(49, 0.72f, 0.72f), 5, 0f, 0, false, false);
                }
            }

            // Eight radial bioluminescent aqueduct channels feeding the deep cathedral core.
            for (int s = 0; s < 8; s++)
            {
                float a = s * (Mathf.PI * 0.25f);
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 side = new Vector3(-dir.z, 0f, dir.x);
                part[Slot.Sprite].Sweep(new[] { dir * 8.5f + Vector3.up * (baseY + 0.50f), dir * 56f + Vector3.up * (baseY + 0.50f) },
                    new[] { V(0.38f, 0.16f), V(0.38f, 0.16f) }, side, 4, 0.2f);
                part[Slot.Stone].Tube(Curve.Through(9,
                    dir * 9.5f + Vector3.up * (baseY + 1f),
                    dir * 24f + Vector3.up * (baseY + 12f),
                    dir * 42f + Vector3.up * (baseY + 15f),
                    dir * 58f + Vector3.up * (baseY + 2f)), Curve.Taper(9, 1.0f, 1.7f), 6);
            }

            // Monumental dark gothic cruciform basilica & soaring central needle spire rising 36 m out of the abyssal well!
            // Silhouetted dramatically against the glowing violet plaza below — replaces the bullseye dome with unmistakable architecture!
            var rng = new Rng(9300);
            BuildCathedralBlock(part, new Vector3(0f, baseY - 2f, 0f), Vector3.forward, 6.5f, 15.5f, 14f, false, rng);
            BuildCathedralBlock(part, new Vector3(0f, baseY - 2f, 0f), Vector3.right, 6.5f, 15.5f, 14f, false, rng);
            BuildCathedralSpire(part, new Vector3(0f, baseY + 10.5f, 0f), Vector3.forward, 3.2f, 28f, true, rng);
            // Four flanking dark needle belfry towers around the central nave crossing.
            for (int k = 0; k < 4; k++)
            {
                float a = (k * 90f + 45f) * Mathf.Deg2Rad;
                Vector3 tPos = new Vector3(Mathf.Cos(a) * 6.8f, baseY - 1f, Mathf.Sin(a) * 6.8f);
                BuildCathedralSpire(part, tPos, new Vector3(-Mathf.Cos(a), 0f, -Mathf.Sin(a)), 1.65f, 20f, true, rng);
            }

            // Sixteen outer deep-basin cathedral roofs & spires rising through the thickest violet mist.
            for (int i = 0; i < 16; i++)
            {
                float a = (i * 22.5f + 11.25f) * Mathf.Deg2Rad;
                float r = i % 2 == 0 ? 26.5f : 43.5f;
                Vector3 at = new Vector3(Mathf.Cos(a) * r, baseY, Mathf.Sin(a) * r);
                BuildCathedralSpire(part, at, new Vector3(-Mathf.Cos(a), 0f, -Mathf.Sin(a)), rng.Range(2.4f, 3.8f), rng.Range(18f, 28f), true, rng);
            }
        }

        // ---- PART 7.4: SMALLER FLOODED SHAFT MOUTH FOR THE HOLLOW (MODEL ONLY) ----

        /// <summary>
        /// Builds a standalone smaller (~6.8 m across) flooded shaft mouth model ready to be placed inside the Hollow later:
        /// cracked mossy gothic coping stones, three ruined buttress piers, an inside-out ribbed stone throat descending 14 m
        /// beneath the marsh surface, clutching wet roots, snapped iron chains, a translucent rim water collar and a faint
        /// violet bioluminescent gleam far below. Model only; touches nothing in the Hollow.
        /// </summary>
        public static Rig FloodedMouth()
        {
            var rig = new Rig();
            Part mouth = rig.Add("FloodedShaftMouth", null, Vector3.zero);
            Part water = rig.Add("FloodedShaftWater", mouth, Vector3.zero);
            var rng = new Rng(9704);
            const float radius = 3.4f, depth = 14.5f;

            // 1. Sunken dark carved gothic throat cylinder descending 14.5 m below the Hollow water line (y = 0).
            mouth[Slot.Stone].Surface(32, 10, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f;
                float y = Mathf.Lerp(0.15f, -depth, v);
                float ripple = Mathf.Sin(a * 8f) * 0.14f + (Noise.Value(Mathf.Cos(a) * 2f + 4f, y * 0.25f, Mathf.Sin(a) * 2f + 4f) - 0.5f) * 0.28f;
                float r = radius + ripple + v * v * 0.85f;
                return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
            }, Vector3.zero, null, 8f, 5f);

            // Dark abyssal cap & faint sunken violet bioluminescent ring at the bottom of the flooded well.
            mouth[Slot.Shroud].Surface(20, 3, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f;
                float r = Mathf.Lerp(0.1f, radius + 1.1f, v);
                return new Vector3(Mathf.Cos(a) * r, -depth + 0.15f, Mathf.Sin(a) * r);
            }, new Vector3(0f, -depth - 10f, 0f), null, 3f, 3f);
            mouth[Slot.Sprite].Surface(24, 2, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f;
                float r = Mathf.Lerp(1.65f, 2.35f, v);
                return new Vector3(Mathf.Cos(a) * r, -depth + 0.35f, Mathf.Sin(a) * r);
            }, new Vector3(0f, -depth - 5f, 0f), null, 6f, 1f);

            // 2. Eight carved gothic inside-out wall ribs & blind pointed arches ringing the flooded throat!
            for (int b = 0; b < 8; b++)
            {
                float deg = b * 45f;
                float rad = deg * Mathf.Deg2Rad;
                Vector3 inward = new Vector3(-Mathf.Cos(rad), 0f, -Mathf.Sin(rad));
                Vector3 pierTop = new Vector3(Mathf.Cos(rad) * (radius - 0.12f), 0.35f, Mathf.Sin(rad) * (radius - 0.12f));
                Vector3 pierBot = new Vector3(Mathf.Cos(rad) * (radius + 0.45f), -depth + 0.4f, Mathf.Sin(rad) * (radius + 0.45f));
                mouth[Slot.Stone].Tube(new[] { pierTop, Vector3.Lerp(pierTop, pierBot, 0.5f), pierBot }, new[] { 0.24f, 0.28f, 0.36f }, 6, 0.08f, b + 3, true, true);

                // Pointed blind gothic arch spanning between adjacent piers just beneath the water line.
                float midRad = (deg + 22.5f) * Mathf.Deg2Rad;
                var arch = new Vector3[13];
                for (int i = 0; i <= 12; i++)
                {
                    Vector2 p = GothicCraft.ArchOutline(i / 12f, 1.15f, -5.8f, -2.6f, -0.45f);
                    float a = midRad + p.x / radius;
                    arch[i] = new Vector3(Mathf.Cos(a) * (radius - 0.16f), p.y, Mathf.Sin(a) * (radius - 0.16f));
                }
                mouth[b % 2 == 0 ? Slot.Stone : Slot.OldBone].Tube(arch, Curve.Taper(13, 0.16f, 0.16f), 5);

                // Cracked tilted gothic coping slabs ringing the marsh surface lip.
                for (int s = 0; s < 2; s++)
                {
                    float cRad = (deg + s * 22.5f + rng.Signed() * 3f) * Mathf.Deg2Rad;
                    Vector3 at = new Vector3(Mathf.Cos(cRad) * (radius + 0.48f), rng.Range(-0.14f, 0.26f), Mathf.Sin(cRad) * (radius + 0.48f));
                    Frame cf = Frame.Facing(at, new Vector3(-Mathf.Cos(cRad), 0f, -Mathf.Sin(cRad)), Vector3.up);
                    mouth[Slot.Stone].Place(at, cf.Euler + new Vector3(rng.Range(-14f, 18f), rng.Signed() * 10f, rng.Signed() * 12f))
                        .Box(Vector3.zero, new Vector3(rng.Range(1.05f, 1.45f), rng.Range(0.24f, 0.42f), rng.Range(0.68f, 0.96f)), 0.88f);
                    mouth[Slot.Stone].ResetPlace();
                }

                // Three ruined mossy gothic buttress stubs rising asymmetrically above the Hollow water line.
                if (b == 1 || b == 4 || b == 6)
                {
                    Vector3 bAt = new Vector3(Mathf.Cos(rad) * (radius + 0.65f), -0.35f, Mathf.Sin(rad) * (radius + 0.65f));
                    GothicCraft.ButtressPier(mouth, bAt, inward, Vector3.up, 0.68f, 0.72f, rng.Range(2.1f, 3.6f), b == 4);
                }
            }

            // 3. Six gnarled wet marsh roots clutching over the stone lip and plunging down into the flooded throat.
            for (int r = 0; r < 6; r++)
            {
                float a = (r * 60f + rng.Range(-12f, 12f)) * Mathf.Deg2Rad;
                Vector3 p0 = new Vector3(Mathf.Cos(a) * (radius + 3.2f), -0.32f, Mathf.Sin(a) * (radius + 3.2f));
                Vector3 p1 = new Vector3(Mathf.Cos(a) * (radius + 0.75f), 0.45f + rng.Range(0f, 0.35f), Mathf.Sin(a) * (radius + 0.75f));
                Vector3 p2 = new Vector3(Mathf.Cos(a + 0.12f) * (radius - 0.18f), -2.4f, Mathf.Sin(a + 0.12f) * (radius - 0.18f));
                Vector3 p3 = new Vector3(Mathf.Cos(a + 0.28f) * (radius + 0.15f), -rng.Range(7.5f, 12.5f), Mathf.Sin(a + 0.28f) * (radius + 0.15f));
                mouth[Slot.WetBark].Tube(Curve.Through(12, p0, p1, p2, p3), Curve.Taper(12, rng.Range(0.26f, 0.44f), 0.05f), 7, 0.28f, 970 + r, true, true);
            }

            // 4. Snapped wrought-iron grating bars & a heavy rusted chain dangling down into the flooded black water.
            for (int g = 0; g < 4; g++)
            {
                float a = (20f + g * 18f) * Mathf.Deg2Rad;
                Vector3 root = new Vector3(Mathf.Cos(a) * (radius + 0.25f), 0.08f, Mathf.Sin(a) * (radius + 0.25f));
                Vector3 tip = new Vector3(Mathf.Cos(a) * (radius - rng.Range(0.85f, 1.55f)), -rng.Range(0.18f, 0.72f), Mathf.Sin(a) * (radius - rng.Range(0.85f, 1.55f)));
                mouth[Slot.DarkMetal].Tube(new[] { root, Vector3.Lerp(root, tip, 0.5f) + Vector3.up * 0.08f, tip }, new[] { 0.055f, 0.048f, 0.028f }, 5);
            }
            GothicCraft.ChainLinks(mouth[Slot.DarkMetal], new[]
            {
                new Vector3(-radius - 0.35f, 0.25f, 0.2f),
                new Vector3(-radius + 0.25f, -0.35f, 0.15f),
                new Vector3(-radius + 0.55f, -4.8f, 0.05f),
                new Vector3(-radius + 0.65f, -9.2f, -0.05f)
            }, 0.22f);

            // 5. Thin translucent water-spill collar curling over the flooded mouth lip.
            water[Slot.Glass].Surface(32, 4, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f;
                float r = Mathf.Lerp(radius + 0.15f, radius - 0.52f, Mathf.Pow(v, 0.7f));
                float y = -0.02f - v * v * 1.45f;
                return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
            }, Vector3.zero, null, 10f, 1f);

            GothicCraft.ProjectPart(mouth, 0.42f);
            return rig;
        }
    }
}
