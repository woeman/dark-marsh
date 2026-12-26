using System.Collections.Generic;
using UnityEngine;

namespace DarkMarsh
{
    /// <summary>Named stops on the descent down the Shaft.</summary>
    public enum ShaftLedge
    {
        Rim = 0,
        Bell = 1,
        RootBridge = 2,
        WaxChapel = 3,
        SealedDoor = 4,
        HiddenCamp = 5
    }

    /// <summary>
    /// Spatial layout and walkable collision for the Shaft: 25 m drowned marsh around a 34 m sinkhole,
    /// a 140 m carved drop, broken spiral stair with jump gaps, four ledges, and three subterranean city layers.
    /// </summary>
    public static class ShaftMap
    {
        public const float Radius = 17f;
        public const float MarshInner = 16.9f;
        public const float MarshWalkOuter = 42f;
        public const float MarshVisualOuter = 60f;
        public const float VisibleDepth = 140f;
        public const float AbyssBottom = -192f;
        public const float StairInner = 13.7f;
        public const float StairOuter = 16.95f;
        public const float StairMid = 15.25f;
        public const int Bays = 12;
        public const int Tiers = 8;

        public const float BellY = -10.5f;
        public const float RootY = -20.5f;
        public const float ChapelY = -30.5f;
        public const float DoorY = -40.5f;
        public const float CampY = -4.2f;
        public const float CampDeg = -120f;

        /// <summary>Depth bands for the three parallax layers of the city far below.</summary>
        public const float CityLayer1Y = -106f;
        public const float CityLayer2Y = -138f;
        public const float CityLayer3Y = -172f;

        /// <summary>Hunter spawn on a damp mossy bank 9.5 m south of the sinkhole lip.</summary>
        public static readonly Vector3 Start = new Vector3(0f, 0.45f, -26.5f);

        /// <summary>Centre of the great cracked bronze bell hanging out over the drop.</summary>
        public static readonly Vector3 BellPos = new Vector3(-7.6f, BellY + 2.35f, 0f);
        public const float BellHitRadius = 1.65f;

        /// <summary>Centre of the recessed Wax Chapel altar and candle floor.</summary>
        public static readonly Vector3 ChapelCentre = new Vector3(19.2f, ChapelY, 0f);

        /// <summary>Face of the three-storey Sealed Door of closed hands.</summary>
        public static readonly Vector3 SealedDoorPos = new Vector3(0f, DoorY + 4.8f, -17.35f);
        public static readonly Vector3 DoorKnockSpot = new Vector3(0f, DoorY, -16.1f);

        /// <summary>Hidden fifth ledge behind the Southwest falling water curtain (100-year-old hunter camp & mooring pulley).</summary>
        public static readonly Vector3 CampCentre = Polar(CampDeg, 19.1f, CampY);
        public static readonly Vector3 CampPulleyPos = Polar(CampDeg, 16.35f, CampY + 0.36f);

        /// <summary>One flight of the broken spiral stair, measured in degrees descending clockwise from South (-90).</summary>
        public readonly struct Flight
        {
            public readonly float StartDeg, EndDeg, StartY, EndY, GapStartDeg, GapEndDeg;
            public readonly ShaftLedge ToLedge;

            public Flight(float startDeg, float endDeg, float startY, float endY, float gapStartDeg, float gapEndDeg, ShaftLedge toLedge)
            {
                StartDeg = startDeg; EndDeg = endDeg; StartY = startY; EndY = endY;
                GapStartDeg = gapStartDeg; GapEndDeg = gapEndDeg; ToLedge = toLedge;
            }

            public bool InGap(float deg) => deg < GapStartDeg && deg > GapEndDeg;

            public float HeightAt(float deg)
            {
                float t = Mathf.Clamp01((StartDeg - deg) / (StartDeg - EndDeg));
                return Mathf.Lerp(StartY, EndY, t);
            }
        }

        /// <summary>Four broken spiral stair flights linking the rim and the four ledges. Every gap is 1.85 m to 2.28 m.</summary>
        public static readonly Flight[] Flights =
        {
            new Flight(-92f, -171f, -0.15f, BellY, -138f, -145.0f, ShaftLedge.Bell),
            new Flight(-197f, -261f, BellY, RootY, -225f, -233.0f, ShaftLedge.RootBridge),
            new Flight(-285f, -351f, RootY, ChapelY, -315f, -323.2f, ShaftLedge.WaxChapel),
            new Flight(-373f, -437f, ChapelY, DoorY, -401f, -409.6f, ShaftLedge.SealedDoor)
        };

        /// <summary>One flat landing along the inner shaft wall.</summary>
        public readonly struct LedgeZone
        {
            public readonly ShaftLedge Ledge;
            public readonly float MinDeg, MaxDeg, InnerR, OuterR, Y;
            public readonly Vector3 SafePos;
            public readonly float SafeYaw;

            public LedgeZone(ShaftLedge ledge, float minDeg, float maxDeg, float innerR, float outerR, float y, Vector3 safePos, float safeYaw)
            {
                Ledge = ledge; MinDeg = minDeg; MaxDeg = maxDeg; InnerR = innerR; OuterR = outerR; Y = y; SafePos = safePos; SafeYaw = safeYaw;
            }
        }

        public static readonly LedgeZone[] Ledges =
        {
            new LedgeZone(ShaftLedge.Bell, -197.5f, -170.5f, 11.4f, 17.0f, BellY, new Vector3(-14.6f, BellY, -0.4f), 90f),
            new LedgeZone(ShaftLedge.RootBridge, -285.5f, -260.5f, 12.6f, 17.0f, RootY, new Vector3(0f, RootY, 14.8f), 180f),
            new LedgeZone(ShaftLedge.WaxChapel, -373.5f, -350.5f, 12.8f, 17.2f, ChapelY, new Vector3(14.8f, ChapelY, 0.2f), 90f),
            new LedgeZone(ShaftLedge.SealedDoor, -467.5f, -436.5f, 11.2f, 17.3f, DoorY, new Vector3(0f, DoorY, -13.6f), 180f)
        };

        /// <summary>Converts polar angle in degrees and radius to a world XZ point.</summary>
        public static Vector3 Polar(float deg, float radius, float y)
        {
            float rad = deg * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(rad) * radius, y, Mathf.Sin(rad) * radius);
        }

        /// <summary>Unwrapped spiral angle in [-470, -80] closest to the height y, or plain polar angle in (-180, 180].</summary>
        public static float SpiralDeg(float x, float z, float y)
        {
            float baseDeg = Mathf.Atan2(z, x) * Mathf.Rad2Deg;
            // Choose the revolution matching the expected stair height.
            float best = baseDeg, bestErr = 999f;
            for (int k = -2; k <= 0; k++)
            {
                float cand = baseDeg + k * 360f;
                if (cand > -75f || cand < -485f) continue;
                float expectedY = Mathf.Lerp(0f, DoorY, Mathf.Clamp01((-90f - cand) / 360f));
                float err = Mathf.Abs(y - expectedY);
                if (err < bestErr) { bestErr = err; best = cand; }
            }
            return best;
        }

        /// <summary>Organic sinkhole rim radius at angle rad. Averages 17 m (34 m diameter).</summary>
        public static float RimRadius(float rad)
        {
            float n = Noise.Value(Mathf.Cos(rad) * 2.2f + 11f, Mathf.Sin(rad) * 2.2f + 11f, 3f) - 0.5f;
            // Flatten slightly at the South stair entry so steps meet the marsh cleanly.
            float south = Mathf.Exp(-Mathf.Pow(Mathf.DeltaAngle(rad * Mathf.Rad2Deg, -90f) / 16f, 2f));
            return Radius + n * 0.9f * (1f - south * 0.7f);
        }

        /// <summary>
        /// Inner carved wall radius at height y and angle rad. Expands into the Wax Chapel apse on the East,
        /// into the Sealed Door portal on the South, and bells out below -90 m over the subterranean city cavern.
        /// </summary>
        public static float WallRadius(float y, float rad)
        {
            float deg = rad * Mathf.Rad2Deg;
            float baseR = Radius + (Noise.Value(Mathf.Cos(rad) * 2.4f + 7f, y * 0.045f, Mathf.Sin(rad) * 2.4f + 7f) - 0.5f) * 1.15f;
            // Bell out gently into the vast cathedral cavern below -88 m so the city spreads wide underneath.
            if (y < -88f)
            {
                float deep = Mathf.Clamp01((-88f - y) / 70f);
                baseR += deep * deep * 44f;
            }
            // Wax Chapel vaulted apse carved into the East wall (deg ~ 0, y in [-31, -21.5]).
            float eastOff = Mathf.Abs(Mathf.DeltaAngle(deg, 0f));
            if (eastOff < 18f && y > ChapelY - 1.2f && y < ChapelY + 9.2f)
            {
                float hNorm = Mathf.Clamp01((y - ChapelY) / 8.5f);
                float archHalf = Mathf.Lerp(15f, 3f, hNorm * hNorm);
                float inArc = Mathf.SmoothStep(1f, 0f, Mathf.Clamp01((eastOff - archHalf * 0.55f) / (archHalf * 0.55f)));
                baseR += inArc * 6.4f;
            }
            // Sealed Door deep recessed portal on the South wall (deg ~ -90, y in [-41, -29]).
            float southOff = Mathf.Abs(Mathf.DeltaAngle(deg, -90f));
            if (southOff < 13f && y > DoorY - 1f && y < DoorY + 11.2f)
            {
                float inPortal = Mathf.SmoothStep(1f, 0f, Mathf.Clamp01((southOff - 7f) / 5.5f));
                baseR += inPortal * 1.1f;
            }
            // Hidden Fifth Ledge alcove behind the Southwest falling water curtain (deg ~ -120, y in [-4.8, +0.9]).
            float campOff = Mathf.Abs(Mathf.DeltaAngle(deg, CampDeg));
            if (campOff < 12f && y > CampY - 0.8f && y < CampY + 5.1f)
            {
                float hNorm = Mathf.Clamp01((y - CampY) / 4.8f);
                float archHalf = Mathf.Lerp(10.5f, 2.5f, hNorm * hNorm);
                float inCamp = Mathf.SmoothStep(1f, 0f, Mathf.Clamp01((campOff - archHalf * 0.55f) / (archHalf * 0.55f)));
                baseR += inCamp * 5.0f;
            }
            return baseR;
        }

        /// <summary>Top drowned marsh floor height outside the sinkhole. Water surface sits at y = 0.</summary>
        public static float MarshHeight(float x, float z)
        {
            float r = Mathf.Sqrt(x * x + z * z);
            float rad = Mathf.Atan2(z, x);
            float rim = RimRadius(rad);
            float fromLip = r - rim;
            float broad = Noise.Fbm(x * 0.045f + 22f, z * 0.045f + 22f, 5f);
            float fine = Noise.Fbm(x * 0.24f + 9f, z * 0.24f + 9f, 13f, 3) - 0.5f;
            // Shallow drowned marsh: mostly -0.35 m to +0.55 m, with winding standing water pools reflecting the first grey light.
            float marsh = Mathf.Lerp(-0.38f, 0.72f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.26f, 0.80f, broad))) + fine * 0.24f;
            // Carve shallow reflective marsh pools flanking the south flagstone causeway so water gleams around the hunter.
            float poolL = Mathf.Exp(-((x + 4.8f) * (x + 4.8f) + (z + 21.5f) * (z + 21.5f)) / 24f);
            float poolR = Mathf.Exp(-((x - 5.2f) * (x - 5.2f) + (z + 22.8f) * (z + 22.8f)) / 28f);
            marsh -= (poolL + poolR) * 0.42f;
            // Damp mossy causeway bank around the hunter spawn and south approach.
            float startDist = Mathf.Sqrt((x - Start.x) * (x - Start.x) + (z - Start.z) * (z - Start.z));
            marsh = Mathf.Lerp(0.28f + fine * 0.12f, marsh, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.5f, 8.5f, startDist)));
            // Gentle stone-and-mud dip right at the lip so thin water runs over the entire ring.
            float southApproach = Mathf.Exp(-Mathf.Pow(Mathf.DeltaAngle(rad * Mathf.Rad2Deg, -90f) / 14f, 2f));
            float lipHeight = Mathf.Lerp(-0.13f, 0.06f, southApproach);
            float nearLip = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 5.2f, fromLip));
            float h = Mathf.Lerp(lipHeight, marsh, nearLip);
            // Gentle outer bog swell beyond walkable 25 m so the flooded marsh fades flat into mist.
            if (r > MarshWalkOuter) h += Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(MarshWalkOuter, MarshVisualOuter, r)) * 0.85f;
            return h;
        }

        /// <summary>Centreline point of the colossal living Root Bridge spanning North (+Z) to South (-Z) across the Shaft.</summary>
        public static Vector3 RootBridgePoint(float t)
        {
            // t = 0 at North ledge (+16.8), t = 1 at South wall anchor (-16.8).
            float z = Mathf.Lerp(16.8f, -16.8f, t);
            float arch = Mathf.Sin(t * Mathf.PI);
            float x = Mathf.Sin(t * Mathf.PI * 2.1f) * 1.15f * arch;
            float y = Mathf.Lerp(RootY, RootY - 0.75f, t) + arch * 0.85f;
            return new Vector3(x, y, z);
        }

        /// <summary>Walkable half-width of the Root Bridge at parameter t in [0, 1].</summary>
        public static float RootBridgeHalfWidth(float t) => Mathf.Lerp(1.65f, 1.12f, Mathf.Sin(t * Mathf.PI));

        /// <summary>True if position stands on the cantilevered Bell Ledge spur reaching out under the great bell.</summary>
        static bool OnBellSpur(float x, float z, float y) =>
            x < -8.6f && x > -15.5f && Mathf.Abs(z) < Mathf.Lerp(1.65f, 2.85f, Mathf.Clamp01((-8.6f - x) / 6f)) && Mathf.Abs(y - BellY) < 2.2f;

        /// <summary>True if position stands inside the recessed East Wax Chapel apse.</summary>
        public static bool InWaxChapel(Vector3 p) =>
            p.x > 14.5f && p.x < 22.4f && Mathf.Abs(p.z) < 4.1f && p.y > ChapelY - 1.5f && p.y < ChapelY + 8.5f;

        /// <summary>True if position stands on the Root Bridge span over the abyss.</summary>
        public static bool OnRootBridge(Vector3 p)
        {
            if (p.z > 16.8f || p.z < -16.8f || Mathf.Abs(p.y - RootY) > 2.6f) return false;
            float t = Mathf.InverseLerp(16.8f, -16.8f, p.z);
            Vector3 c = RootBridgePoint(t);
            return Mathf.Abs(p.x - c.x) <= RootBridgeHalfWidth(t) + 0.15f && Mathf.Abs(p.y - c.y) < 2.2f;
        }

        /// <summary>
        /// Checks whether there is solid walkable ground under position (within a step tolerance).
        /// Returns true and the exact floor height and current ledge id if supported; false over the abyss.
        /// </summary>
        public static bool TrySupport(Vector3 pos, out float floorY, out ShaftLedge ledge)
        {
            float bestY = -999f;
            ShaftLedge bestLedge = ShaftLedge.Rim;
            float r = Mathf.Sqrt(pos.x * pos.x + pos.z * pos.z);
            float rad = Mathf.Atan2(pos.z, pos.x);
            bool found = false;
            void Consider(float y, ShaftLedge id)
            {
                if (y > pos.y + 1.15f) return;
                if (!found || y > bestY) { bestY = y; bestLedge = id; found = true; }
            }

            // 1. Top drowned marsh rim (25 m around sinkhole).
            float rim = RimRadius(rad);
            if (r >= rim - 0.35f && pos.y > -2.4f)
            {
                float mh = MarshHeight(pos.x, pos.z);
                Consider(Mathf.Max(mh, -0.35f), ShaftLedge.Rim);
            }

            // 2. Entry throat connecting the South marsh lip smoothly to Flight 1.
            float deg0 = rad * Mathf.Rad2Deg;
            if (pos.y > -3.5f && r >= StairInner && r <= rim + 1.4f && Mathf.Abs(Mathf.DeltaAngle(deg0, -90f)) < 11f)
                Consider(Mathf.Lerp(0.05f, -0.35f, Mathf.Clamp01((rim - r) / 3.2f)), ShaftLedge.Rim);

            // 3. Four flat landings along the shaft wall.
            float sDeg = SpiralDeg(pos.x, pos.z, pos.y);
            foreach (LedgeZone zone in Ledges)
            {
                if (Mathf.Abs(pos.y - zone.Y) > 3.2f) continue;
                if (sDeg >= zone.MinDeg && sDeg <= zone.MaxDeg && r >= zone.InnerR && r <= zone.OuterR)
                    Consider(zone.Y, zone.Ledge);
            }

            // 4. Bell Ledge cantilevered spur beneath the great bell.
            if (OnBellSpur(pos.x, pos.z, pos.y)) Consider(BellY, ShaftLedge.Bell);

            // 5. Wax Chapel recessed stone floor & altar steps.
            if (pos.x >= 16.2f && pos.x <= 22.3f && Mathf.Abs(pos.z) <= 3.7f && Mathf.Abs(pos.y - ChapelY) < 2.8f)
            {
                float step = pos.x > 20.6f ? 0.36f : pos.x > 19.4f ? 0.18f : 0f;
                Consider(ChapelY + step, ShaftLedge.WaxChapel);
            }

            // 5b. Hidden Fifth Ledge damp grotto behind the Southwest falling water (accessible off Flight 1 at -120 deg).
            if (Mathf.Abs(Mathf.DeltaAngle(deg0, CampDeg)) < 10.5f && r >= 15.4f && r <= 21.4f && Mathf.Abs(pos.y - CampY) < 2.4f)
                Consider(CampY, ShaftLedge.HiddenCamp);

            // 6. Cross-shaft living Root Bridge.
            if (pos.z <= 16.9f && pos.z >= -16.9f && Mathf.Abs(pos.y - RootY) < 3.2f)
            {
                float t = Mathf.InverseLerp(16.8f, -16.8f, pos.z);
                Vector3 c = RootBridgePoint(t);
                float across = Mathf.Abs(pos.x - c.x);
                float hw = RootBridgeHalfWidth(t);
                if (across <= hw)
                {
                    // Gentle rounded crown on top of the root.
                    float crown = (1f - (across / hw) * (across / hw)) * 0.22f;
                    Consider(c.y + crown, ShaftLedge.RootBridge);
                }
            }

            // 7. Broken spiral stair flights with explicit jump gaps.
            foreach (Flight flight in Flights)
            {
                if (r < StairInner || r > StairOuter) continue;
                if (sDeg > flight.StartDeg + 1.2f || sDeg < flight.EndDeg - 1.2f) continue;
                if (flight.InGap(sDeg)) continue;
                float sy = flight.HeightAt(sDeg);
                if (Mathf.Abs(pos.y - sy) > 3.4f) continue;
                Consider(sy, flight.ToLedge);
            }

            floorY = bestY;
            ledge = bestLedge;
            return found;
        }

        /// <summary>Keeps the hunter inside the outer marsh boundary, outside solid shaft masonry and out of the bell body.</summary>
        public static Vector3 KeepInsideWalls(Vector3 pos, float bodyRadius = 0.42f)
        {
            float r = Mathf.Sqrt(pos.x * pos.x + pos.z * pos.z);
            float rad = Mathf.Atan2(pos.z, pos.x);
            if (pos.y > -1.2f)
            {
                // Clamp outer 25 m marsh perimeter softly.
                if (r > MarshWalkOuter)
                {
                    float s = MarshWalkOuter / r;
                    pos.x *= s; pos.z *= s;
                }
                return pos;
            }
            // Inside the Shaft: never clip through the outer carved stone wall.
            float wallR = WallRadius(pos.y, rad) - bodyRadius;
            // Inside the Wax Chapel, keep inside side walls too.
            if (pos.x > 16.8f && Mathf.Abs(pos.y - ChapelY) < 7.5f)
            {
                pos.z = Mathf.Clamp(pos.z, -3.55f + bodyRadius, 3.55f - bodyRadius);
                pos.x = Mathf.Min(pos.x, 22.15f - bodyRadius);
                return pos;
            }
            // Sealed Door solid stone barrier on the South landing.
            if (Mathf.Abs(pos.y - DoorY) < 9f && pos.z < -16.85f + bodyRadius && Mathf.Abs(pos.x) < 4.5f)
                pos.z = -16.85f + bodyRadius;
            if (r > wallR && r > 0.01f)
            {
                float s = wallR / r;
                pos.x *= s; pos.z *= s;
            }
            return pos;
        }

        /// <summary>Prevents the camera from ever penetrating the shaft wall, marsh floor or chapel rock.</summary>
        public static Vector3 ClipCamera(Vector3 focus, Vector3 desired)
        {
            const float margin = 0.58f;
            Vector3 p = desired;
            // March from focus to desired in small steps so the camera stops right in front of solid stone.
            const int steps = 14;
            for (int i = 1; i <= steps; i++)
            {
                float t = i / (float)steps;
                Vector3 sample = Vector3.Lerp(focus, desired, t);
                if (IsInsideSolid(sample, margin))
                {
                    p = Vector3.Lerp(focus, desired, Mathf.Max(0.18f, (i - 1) / (float)steps));
                    break;
                }
            }
            // Keep above top marsh floor when near the surface.
            float r = Mathf.Sqrt(p.x * p.x + p.z * p.z);
            if (p.y > -2.5f && r > RimRadius(Mathf.Atan2(p.z, p.x)) - 0.5f)
                p.y = Mathf.Max(p.y, Mathf.Max(0.35f, MarshHeight(p.x, p.z) + 0.45f));
            return p;
        }

        /// <summary>True if a point with given clearance lies inside shaft stone masonry.</summary>
        public static bool IsInsideSolid(Vector3 p, float margin)
        {
            if (p.y > -0.4f) return false;
            // Wax Chapel cavity is open air.
            if (p.x > 15.5f && p.x < 22.3f - margin && Mathf.Abs(p.z) < 3.85f - margin && p.y > ChapelY + margin * 0.5f && p.y < ChapelY + 7.6f - margin)
                return false;
            float r = Mathf.Sqrt(p.x * p.x + p.z * p.z);
            float wall = WallRadius(p.y, Mathf.Atan2(p.z, p.x)) - margin;
            return r > wall;
        }

        /// <summary>
        /// Returns 0 when safely inland and 1 when right at a drop into the Shaft abyss.
        /// Used to draw the camera back and tip downward to reveal the vertical drop and city below.
        /// </summary>
        public static float EdgeDropFactor(Vector3 pos)
        {
            float r = Mathf.Sqrt(pos.x * pos.x + pos.z * pos.z);
            float rad = Mathf.Atan2(pos.z, pos.x);
            if (pos.y > -1.5f)
            {
                float fromLip = r - RimRadius(rad);
                return 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((fromLip - 0.4f) / 4.4f));
            }
            if (OnRootBridge(pos) && Mathf.Abs(pos.z) < 13.5f)
            {
                // Standing out over the 120 m abyss on the living root bridge!
                float span = Mathf.Clamp01(1f - Mathf.Abs(pos.z) / 14.5f);
                return Mathf.Lerp(0.45f, 1f, span);
            }
            if (InWaxChapel(pos) && pos.x > 16.5f) return 0f;
            // On stairs or ledges: closer to the inner drop edge raises EdgeDropFactor toward 1.
            float innerEdge = Mathf.Abs(pos.y - BellY) < 2f && pos.x < -8f ? 9.5f
                : Mathf.Abs(pos.y - DoorY) < 2f && pos.z < -10f ? 11.4f
                : StairInner;
            float fromDrop = r - innerEdge;
            return 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((fromDrop - 0.3f) / 2.4f));
        }

        /// <summary>Safe wake position on the last visited ledge after falling into the haze.</summary>
        public static Vector3 WakePoint(ShaftLedge ledge, out float yaw)
        {
            if (ledge == ShaftLedge.Rim) { yaw = 0f; return Start; }
            if (ledge == ShaftLedge.HiddenCamp) { yaw = 30f; return CampCentre; }
            foreach (LedgeZone z in Ledges)
                if (z.Ledge == ledge) { yaw = z.SafeYaw; return z.SafePos; }
            yaw = 0f;
            return Start;
        }

        /// <summary>Deterministic architectural archetype for a (bay, tier) cell so no wall section repeats within sight.</summary>
        public static int BayStyle(int bay, int tier)
        {
            // Uses a non-repeating prime permutation across 12 bays x 8 tiers -> 6 distinct architectural archetypes.
            int h = ((bay * 5 + tier * 7 + (bay * tier) * 3 + 11) % 6 + 6) % 6;
            return h;
        }

        /// <summary>Set wall-climbing route for the lone Shaft crawler (seen primarily by its sweeping orange light).</summary>
        public static Vector3 CrawlerRoutePoint(float t, out Vector3 wallNormal, out Vector3 tangent)
        {
            // Loops cleanly inside the open West-Northwest cathedral bay (-210 deg, strictly between piers at -195 & -225).
            float a = (t - Mathf.Floor(t)) * Mathf.PI * 2f;
            float deg = -210f + Mathf.Sin(a) * 9.5f;
            float y = -24.5f + Mathf.Cos(a) * 5.8f;
            float rad = deg * Mathf.Deg2Rad;
            float r = WallRadius(y, rad) - 0.55f;
            wallNormal = new Vector3(-Mathf.Cos(rad), 0f, -Mathf.Sin(rad)).normalized;
            float a2 = a + 0.015f;
            float deg2 = -210f + Mathf.Sin(a2) * 9.5f;
            float y2 = -24.5f + Mathf.Cos(a2) * 5.8f;
            float rad2 = deg2 * Mathf.Deg2Rad;
            float r2 = WallRadius(y2, rad2) - 0.55f;
            Vector3 p0 = new Vector3(Mathf.Cos(rad) * r, y, Mathf.Sin(rad) * r);
            Vector3 p1 = new Vector3(Mathf.Cos(rad2) * r2, y2, Mathf.Sin(rad2) * r2);
            tangent = (p1 - p0).normalized;
            return p0;
        }

        /// <summary>Deterministic tree spots on the 25 m top drowned marsh around the sinkhole.</summary>
        public static List<MarshMap.Spot> MarshTrees()
        {
            var rng = new Rng(517);
            var spots = new List<MarshMap.Spot>();
            for (int i = 0; i < 420 && spots.Count < 42; i++)
            {
                float rad = rng.Range(0f, Mathf.PI * 2f);
                float r = rng.Range(21.5f, 44f);
                float x = Mathf.Cos(rad) * r, z = Mathf.Sin(rad) * r;
                // Keep the south approach to the rim open for clear framing.
                if (Mathf.Abs(x) < 5.5f && z < -16f && z > -33f) continue;
                bool crowded = false;
                foreach (MarshMap.Spot s in spots) crowded |= (s.Position.x - x) * (s.Position.x - x) + (s.Position.z - z) * (s.Position.z - z) < 28f;
                if (crowded) continue;
                spots.Add(new MarshMap.Spot
                {
                    Position = new Vector3(x, MarshHeight(x, z) - 0.35f, z),
                    Turn = rng.Range(0f, 360f),
                    Size = rng.Range(0.8f, 1.35f),
                    Kind = i % Props.TreeKinds
                });
            }
            return spots;
        }

        /// <summary>Deterministic reed clumps ringing the drowned marsh rim.</summary>
        public static List<MarshMap.Spot> MarshReeds()
        {
            var rng = new Rng(619);
            var spots = new List<MarshMap.Spot>();
            for (int i = 0; i < 1600 && spots.Count < 240; i++)
            {
                float rad = rng.Range(0f, Mathf.PI * 2f);
                float r = rng.Range(18.2f, 41f);
                float x = Mathf.Cos(rad) * r, z = Mathf.Sin(rad) * r;
                if (Mathf.Abs(x) < 3.4f && z < -17f && z > -29f) continue;
                float h = MarshHeight(x, z);
                if (h < -0.45f || h > 0.45f) continue;
                spots.Add(new MarshMap.Spot
                {
                    Position = new Vector3(x, h, z),
                    Turn = rng.Range(0f, 360f),
                    Size = rng.Range(0.75f, 1.25f),
                    Kind = r < 22f ? 1 : 0
                });
            }
            return spots;
        }

        /// <summary>Deterministic positions of the 240 still candles inside the Wax Chapel.</summary>
        public static Vector3[] ChapelCandles()
        {
            var rng = new Rng(808);
            var list = new List<Vector3>(240);
            // 1. Stepped altar tiers along the back eastern wall (96 candles in thick wax banks).
            for (int tier = 0; tier < 3; tier++)
            {
                int count = 32;
                float x = 20.0f + tier * 0.72f;
                float baseY = ChapelY + 0.25f + tier * 0.42f;
                for (int i = 0; i < count; i++)
                {
                    float z = Mathf.Lerp(-2.95f, 2.95f, (i + 0.5f) / count) + rng.Signed() * 0.08f;
                    float h = rng.Range(0.24f, 0.72f);
                    list.Add(new Vector3(x + rng.Signed() * 0.14f, baseY + h, z));
                }
            }
            // 2. Side nave floor banks & stone rib plinths (96 candles).
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 48; i++)
                {
                    float x = rng.Range(16.2f, 21.4f);
                    float z = side * rng.Range(2.25f, 3.55f);
                    float plinth = z * side > 3.1f ? 0.55f : 0f;
                    float h = rng.Range(0.22f, 0.78f);
                    list.Add(new Vector3(x, ChapelY + plinth + h, z));
                }
            // 3. Tall iron candelabra & entrance clusters framing the chapel arch (48 candles).
            for (int i = 0; i < 48; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                float x = rng.Range(14.8f, 19.6f);
                float z = side * rng.Range(1.25f, 2.4f);
                float h = rng.Range(0.35f, 1.35f);
                list.Add(new Vector3(x, ChapelY + h, z));
            }
            return list.ToArray();
        }
    }
}
