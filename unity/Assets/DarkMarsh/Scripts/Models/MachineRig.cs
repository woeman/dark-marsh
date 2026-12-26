using System;
using System.Collections.Generic;
using UnityEngine;

namespace DarkMarsh
{
    /// <summary>The metalwork every machine shares: bars, collars, riveted plates, chains, hanging weed, candles, vents and the cage.</summary>
    public abstract class MachineRig : Rig
    {
        /// <summary>One puff of steam ready for the scene to spawn from a vent mouth.</summary>
        public readonly struct SteamBreath
        {
            public readonly Part Host;
            public readonly Vector3 LocalPoint, LocalDirection;
            public readonly float Size;
            public SteamBreath(Part host, Vector3 localPoint, Vector3 localDirection, float size)
            {
                Host = host; LocalPoint = localPoint; LocalDirection = localDirection; Size = size;
            }
        }

        /// <summary>An active vent breath tracked for offline renders and diagnostics.</summary>
        public struct VentPuff
        {
            public Part Host;
            public Vector3 LocalPoint, LocalDirection;
            public float Age, Life, Size, Ragged, RiseBias;
        }

        struct FlameEntry
        {
            public Part Part;
            public float Height, Phase, Rate;
            public int Seed;
        }

        struct VentEntry
        {
            public Part Host;
            public Vector3 LocalPoint, LocalDirection;
            public float Size;
        }

        protected readonly Rng rng;
        readonly List<FlameEntry> flames = new List<FlameEntry>();
        readonly List<VentEntry> vents = new List<VentEntry>();
        readonly List<SteamBreath> pendingBreaths = new List<SteamBreath>();
        readonly List<VentPuff> activeVentPuffs = new List<VentPuff>();
        readonly Dictionary<Part, Vector3> partScales = new Dictionary<Part, Vector3>();

        protected bool hasTells, cageControlled;
        protected SoulTells currentTells;
        protected float tellClock, cageOpen;
        float ventTimer = 0.25f, coolTickTimer, raiseProgress = 1f;
        int ventCursor, ventStep, litCandles = -1;
        bool wasBroken, pendingCoolTick, raising;

        /// <summary>0 cold stone, 1 freshly heated stone right after a cage breaks (cools over ~36 s).</summary>
        public float StoneWarmth { get; private set; }

        protected MachineRig(int seed) => rng = new Rng(seed);

        /// <summary>Number of individual animated candle flames on this machine.</summary>
        public int FlameCount => flames.Count;

        /// <summary>Active vent puffs for offline visualization and tests.</summary>
        public IReadOnlyList<VentPuff> ActiveVentPuffs => activeVentPuffs;

        /// <summary>Returns the current non-uniform scale for a part (used by animated candle flames).</summary>
        public Vector3 ScaleOf(Part part) => partScales.TryGetValue(part, out Vector3 s) ? s : Vector3.one;

        /// <summary>Limits how many candles are lit (-1 lights all candles; 0..FlameCount lights them one by one in order).</summary>
        public void SetLitCandles(int count)
        {
            litCandles = count;
            UpdateFlames(hasTells ? currentTells.Flicker : 0.35f, tellClock);
        }

        /// <summary>Bends the cage bars outward (0 closed, 1 burst wide open).</summary>
        public void SetCageOpen(float open)
        {
            cageControlled = true;
            cageOpen = Mathf.Clamp01(open);
            ApplyCageOpen(cageOpen);
        }

        /// <summary>
        /// Keeps a broken machine's cage open, warms its stone to 1 on break, cools it over ~36 seconds,
        /// and schedules irregular thermal stone-cooling ticks as it contracts. When a broken machine is raised
        /// back up by a Blank sprite, smoothly closes its cage bars and lights its candles one by one in order.
        /// </summary>
        public void TickCooling(float dt, bool broken)
        {
            float step = Mathf.Clamp(dt, 0f, 0.2f);
            if (!broken)
            {
                if (wasBroken)
                {
                    // Raised by a Blank sprite: close the bent bars and finish lighting candles one by one in order.
                    wasBroken = false;
                    raising = true;
                    raiseProgress = Mathf.Clamp01(1f - cageOpen) * 0.55f;
                    cageControlled = true;
                    if (litCandles < 0) SetLitCandles(0);
                }
                StoneWarmth = 0f;
                pendingCoolTick = false;
                if (raising)
                {
                    raiseProgress = Mathf.Clamp01(raiseProgress + step / 0.95f);
                    cageOpen = Mathf.Lerp(cageOpen, 0f, Mathf.Clamp01(step * 6.5f));
                    ApplyCageOpen(cageOpen);
                    int want = Mathf.Max(litCandles, Mathf.Clamp(Mathf.FloorToInt(raiseProgress * (flames.Count + 1)), 0, flames.Count));
                    SetLitCandles(want);
                    if (raiseProgress >= 1f)
                    {
                        raising = false;
                        cageControlled = false;
                        cageOpen = 0f;
                        ApplyCageOpen(0f);
                        SetLitCandles(-1);
                    }
                }
                return;
            }
            if (!wasBroken)
            {
                wasBroken = true;
                raising = false;
                cageControlled = false;
                cageOpen = 1f;
                ApplyCageOpen(1f);
                SetLitCandles(0);
                StoneWarmth = 1f;
                coolTickTimer = rng.Range(0.28f, 0.65f);
            }
            if (StoneWarmth <= 0f) return;
            StoneWarmth = Mathf.Max(0f, StoneWarmth - step / 36f);
            if (StoneWarmth <= 0.04f) return;
            coolTickTimer -= step;
            if (coolTickTimer <= 0f)
            {
                pendingCoolTick = true;
                // Ticks come briskly while hot and slow to sparse clicks as the stone cools.
                float baseGap = Mathf.Lerp(2.9f, 0.42f, StoneWarmth * StoneWarmth);
                coolTickTimer = baseGap * rng.Range(0.55f, 1.45f);
            }
        }

        /// <summary>Resets cage bar control and stone warmth for a fresh run.</summary>
        public void ResetCage()
        {
            cageControlled = false;
            cageOpen = 0f;
            wasBroken = false;
            raising = false;
            raiseProgress = 1f;
            StoneWarmth = 0f;
            pendingCoolTick = false;
            SetLitCandles(-1);
            ApplyCageOpen(0f);
        }

        /// <summary>Returns true once whenever the cooling stone contracts with an audible tick.</summary>
        public bool DrainCoolingTick()
        {
            if (!pendingCoolTick) return false;
            pendingCoolTick = false;
            return true;
        }

        protected float EffectiveCageOpen(float brokenAmount) =>
            cageControlled ? cageOpen : Mathf.Max(cageOpen, Mathf.Clamp01((brokenAmount - 0.04f) / 0.28f));

        /// <summary>Moves pending steam breaths out for the scene's puff pool to draw.</summary>
        public void DrainBreaths(List<SteamBreath> target)
        {
            if (pendingBreaths.Count == 0) return;
            target.AddRange(pendingBreaths);
            pendingBreaths.Clear();
        }

        /// <summary>
        /// Drives the clues on this machine from 12 m in the dark: individual candle flames, rhythmic or ragged steam breaths,
        /// crooked mask on wires, and matching caged sprite behaviour.
        /// </summary>
        public void Show(SoulTells tells, float dt)
        {
            float step = Mathf.Clamp(dt, 0f, 0.2f);
            tellClock += step;
            hasTells = true;
            currentTells = tells;
            UpdateFlames(tells.Flicker, tellClock);
            UpdateVents(tells, step);
            ApplyMaskTilt(tells.MaskTilt, tellClock);
            ApplySpriteTell(tells, tellClock);
        }

        /// <summary>Adds one sculpted teardrop candle flame as its own animated child part at a wick tip.</summary>
        protected Part AddFlame(Part host, Vector3 tip, float height, float radius)
        {
            int idx = flames.Count;
            // Full, legible flame silhouettes readable at 12 m in the dark marsh.
            float h = height * 1.68f, r = radius * 1.52f;
            Part part = Add("Candle flame " + (idx + 1), host, tip);
            // Organic pointed teardrop profile, anchored at wick base (y = 0) so pitch/roll pivots naturally.
            part[Slot.Lantern].Lathe(10, false,
                V(r * 0.28f, 0f),
                V(r * 0.92f, h * 0.14f),
                V(r * 1.08f, h * 0.30f),
                V(r * 0.76f, h * 0.58f),
                V(r * 0.36f, h * 0.82f),
                V(r * 0.05f, h));
            flames.Add(new FlameEntry
            {
                Part = part,
                Height = h,
                Phase = idx * 2.39996f + rng.Range(0f, 6.28f),
                Rate = 3.2f + (idx % 5) * 0.73f + rng.Range(0f, 0.6f),
                Seed = idx * 17 + 5
            });
            partScales[part] = Vector3.one;
            return part;
        }

        /// <summary>Registers a steam vent mouth in host-local coordinates.</summary>
        protected void AddVent(Part host, Vector3 localPoint, Vector3 localDirection, float size)
        {
            vents.Add(new VentEntry { Host = host, LocalPoint = localPoint, LocalDirection = localDirection.normalized, Size = size });
        }

        protected virtual void ApplyMaskTilt(float tiltDegrees, float clock) { }
        protected virtual void ApplySpriteTell(SoulTells tells, float clock) { }
        protected virtual void ApplyCageOpen(float open) { }

        /// <summary>Re-applies stored tell overrides after a normal Apply(Pose) call so call order never matters.</summary>
        protected void ReapplyTells()
        {
            if (!hasTells) return;
            ApplyMaskTilt(currentTells.MaskTilt, tellClock);
            ApplySpriteTell(currentTells, tellClock);
        }

        void UpdateFlames(float flicker, float clock)
        {
            float f = Mathf.Clamp01(flicker);
            for (int i = 0; i < flames.Count; i++)
            {
                FlameEntry entry = flames[i];
                if (litCandles >= 0 && i >= litCandles)
                {
                    entry.Part.Hidden = true;
                    continue;
                }
                if (f <= 0.04f)
                {
                    // Blank (0 flicker): unnaturally tall, needle-thin, razor-vertical, dead-still — immediately feels wrong!
                    entry.Part.Hidden = false;
                    entry.Part.Position = entry.Part.RestPosition;
                    entry.Part.Euler = Vector3.zero;
                    partScales[entry.Part] = new Vector3(0.72f, 1.62f, 0.72f);
                    continue;
                }
                float t = clock * Mathf.Lerp(0.82f, 2.65f, f) * entry.Rate + entry.Phase;
                float n1 = Mathf.Sin(t) + 0.55f * Mathf.Sin(t * 2.31f + entry.Seed);
                float n2 = Mathf.Cos(t * 1.47f + entry.Seed * 0.7f) + 0.5f * Mathf.Sin(t * 3.17f);
                float gust = Noise.Value(clock * Mathf.Lerp(1.8f, 10.5f, f) + entry.Seed, entry.Seed * 1.3f) * 2f - 1f;
                float wild = Mathf.Clamp01((f - 0.38f) / 0.62f);

                if (wild <= 0.08f)
                {
                    // Rising: lush, warm, full teardrop flames swaying gently and peacefully upward together.
                    float swayX = Mathf.Sin(clock * 1.55f + entry.Phase * 0.35f) * 8f + n1 * 4f;
                    float swayZ = Mathf.Cos(clock * 1.32f + entry.Phase * 0.4f) * 9f + n2 * 4f;
                    float breathe = 1.24f + 0.14f * Mathf.Sin(clock * 2.1f + entry.Phase);
                    entry.Part.Hidden = false;
                    entry.Part.Position = entry.Part.RestPosition;
                    entry.Part.Euler = new Vector3(swayX, 0f, swayZ);
                    partScales[entry.Part] = new Vector3(1.22f, breathe, 1.22f);
                    continue;
                }

                // Spiteful: violent horizontal whipping (48..72 deg), wild height swings, roughly a third guttered or snuffed!
                float leanAmp = Mathf.Lerp(26f, 68f, wild);
                float pitch = (n1 * 0.6f + gust * 0.95f) * leanAmp;
                float roll = (n2 * 0.65f - gust * 0.85f + (i % 2 == 0 ? 0.45f : -0.45f)) * leanAmp;

                float dipWave = Mathf.Sin(t * 1.25f + entry.Seed * 0.6f) * 0.55f + gust * 0.75f;
                bool winkOut = wild > 0.65f && (dipWave < -0.58f || ((i + Mathf.FloorToInt(clock * 3.2f)) % 4 == 0 && dipWave < 0.05f));
                bool almostOut = !winkOut && dipWave < -0.18f;
                float stretchY = almostOut
                    ? Mathf.Lerp(0.22f, 0.48f, Mathf.Clamp01((dipWave + 0.65f) * 2.2f))
                    : 1.05f + wild * (0.45f * Mathf.Sin(t * 2.1f) + 0.65f * Mathf.Max(0f, gust));
                float wideXZ = almostOut ? 0.58f : Mathf.Lerp(0.95f, 0.58f, Mathf.Clamp01((stretchY - 0.9f) * 0.9f));
                float sink = almostOut ? -entry.Height * 0.28f : 0f;

                entry.Part.Hidden = winkOut;
                entry.Part.Position = entry.Part.RestPosition + new Vector3(0f, sink, 0f);
                entry.Part.Euler = new Vector3(pitch, 0f, roll);
                partScales[entry.Part] = new Vector3(wideXZ, Mathf.Clamp(stretchY, 0.20f, 1.95f), wideXZ);
            }
        }

        void UpdateVents(SoulTells tells, float dt)
        {
            for (int i = activeVentPuffs.Count - 1; i >= 0; i--)
            {
                VentPuff p = activeVentPuffs[i];
                p.Age += dt;
                if (p.Age >= p.Life) activeVentPuffs.RemoveAt(i);
                else activeVentPuffs[i] = p;
            }
            if (vents.Count == 0 || tells.VentRate <= 0.001f) return;

            float baseInterval = 1f / Mathf.Max(0.05f, tells.VentRate);
            float ragged = Mathf.Clamp01(tells.VentRagged);
            ventTimer -= dt;
            int guard = 0;
            while (ventTimer <= 0f && guard++ < 4)
            {
                ventStep++;
                if (ragged <= 0.05f)
                {
                    // Blank (steady clock): crisp, identical twin/symmetric metronome beads straight up from ALL vents in lockstep!
                    for (int i = 0; i < vents.Count; i++)
                    {
                        VentEntry v = vents[i];
                        Vector3 dir = new Vector3(v.LocalDirection.x * 0.22f, 1.15f, v.LocalDirection.z * 0.22f).normalized;
                        EmitVent(v, dir, 0.72f, 1.75f, 0f, 1.15f);
                    }
                    ventTimer += baseInterval;
                }
                else if (ragged < 0.6f)
                {
                    // Rising (slow sleeper): one single long, lazy, soft plume drifting slowly straight skyward like a sleeping sigh.
                    VentEntry v = vents[0];
                    Vector3 upDir = new Vector3(0.04f * Mathf.Sin(ventStep * 1.1f), 1.0f, -0.06f).normalized;
                    EmitVent(v, upDir, 1.18f, 3.6f, 0.25f, 1.45f);
                    EmitVent(v, upDir * 0.78f, 0.92f, 3.0f, 0.25f, 1.25f);
                    float jitter = (Noise.Value(ventStep * 2.3f, 7f) - 0.5f) * 0.35f * ragged;
                    ventTimer += baseInterval * (1f + jitter);
                }
                else
                {
                    // Spiteful (panicked animal): violent, jagged asymmetric side-blasts erupting wide past both shoulders!
                    int count = ventStep % 2 == 0 ? Mathf.Min(3, vents.Count) : Mathf.Min(2, vents.Count);
                    for (int c = 0; c < count; c++)
                    {
                        VentEntry v = vents[(ventCursor + c) % vents.Count];
                        float sideSign = (v.LocalPoint.x >= 0f ? 1f : -1f) * (c == 0 ? 1f : -1f);
                        float spray = (Noise.Value(ventStep * 4.1f + c, 17f) - 0.5f) * 0.9f;
                        Vector3 jet = new Vector3(sideSign * (1.25f + Mathf.Abs(spray) * 0.65f), 0.42f + spray * 0.45f, -0.35f + spray * 0.5f).normalized;
                        float strength = 1.25f + Noise.Value(ventStep * 3.7f + c, 11f) * 0.95f;
                        EmitVent(v, jet, strength, 1.45f, 1f, 0.28f);
                    }
                    ventCursor += 1 + ventStep % 2;
                    float rhythm = ventStep % 3 == 1 ? 0.32f : ventStep % 3 == 2 ? 0.58f : 1.55f;
                    ventTimer += Mathf.Max(0.14f, baseInterval * rhythm);
                }
            }
        }

        void EmitVent(VentEntry v, Vector3 dir, float strength, float life, float ragged, float riseBias)
        {
            pendingBreaths.Add(new SteamBreath(v.Host, v.LocalPoint, dir * (0.95f + strength * 0.75f), v.Size * strength));
            if (activeVentPuffs.Count >= 26) activeVentPuffs.RemoveAt(0);
            activeVentPuffs.Add(new VentPuff
            {
                Host = v.Host,
                LocalPoint = v.LocalPoint,
                LocalDirection = dir,
                Age = 0f,
                Life = life,
                Size = v.Size * strength,
                Ragged = ragged,
                RiseBias = riseBias
            });
        }

        protected static Vector2 V(float x, float y) => new Vector2(x, y);

        protected static Vector3 Quarter(float turn) => new Vector3(Mathf.Cos(turn * Mathf.Deg2Rad), 0f, Mathf.Sin(turn * Mathf.Deg2Rad));

        /// <summary>A bar with rough, dented sides.</summary>
        protected static void Bar(Shape shape, Vector3 from, Vector3 to, Vector2 thick, Vector2 thin, Vector3 wide, int seed)
        {
            const int count = 11;
            var path = new Vector3[count];
            var radii = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (count - 1f), dent = 1f + (Noise.Value(i * 0.9f, seed * 3.1f + 40f) - 0.5f) * 0.16f;
                path[i] = Vector3.Lerp(from, to, t);
                radii[i] = Vector2.Lerp(thick, thin, t) * dent;
            }
            shape.Sweep(path, radii, wide, 14, 0.5f);
        }

        protected static void Collar(Shape shape, Vector3 at, Vector3 along, Vector2 size, float height, Vector3 wide)
        {
            along = along.normalized * height * 0.5f;
            shape.Sweep(new[] { at - along, at - along * 0.7f, at + along * 0.7f, at + along }, new[] { size * 0.9f, size, size, size * 0.9f }, wide, 18, 0.5f);
        }

        /// <summary>Torn rope, roots and marsh weed hanging from the metal.</summary>
        protected void Rags(Part part, Vector3 at, float reach, int count, float length)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 from = at + new Vector3(rng.Signed() * reach, rng.Signed() * 0.08f, rng.Signed() * reach * 0.6f);
                float fall = length * rng.Range(0.45f, 1.15f);
                if (i % 3 == 0) part[Slot.Rot].Card(from + Vector3.down * fall * 0.5f, Quarter(rng.Next() * 180f) * rng.Range(0.12f, 0.22f), Vector3.up * fall * 0.5f);
                else part[i % 3 == 1 ? Slot.Rot : Slot.WetBark].Tube(Curve.Through(6, from, from + new Vector3(rng.Signed() * 0.07f, -fall * 0.5f, rng.Signed() * 0.07f), from + new Vector3(rng.Signed() * 0.1f, -fall, rng.Signed() * 0.1f)), Curve.Taper(6, rng.Range(0.018f, 0.038f), 0.004f), 5);
            }
        }

        /// <summary>Heavy bent plates laid over a limb like roof tiles, each with a raised edge and a pair of rivets.</summary>
        protected void Plates(Part part, Vector3 from, Vector3 to, float thick, float thin, int rows, float bolt = 0.055f)
        {
            Vector3 down = (to - from).normalized, spare = Mathf.Abs(down.y) > 0.9f ? Vector3.right : Vector3.up, east = Vector3.Cross(down, spare).normalized, north = Vector3.Cross(east, down);
            float length = (to - from).magnitude, tall = length / rows * 1.3f;
            for (int row = rows - 1; row >= 0; row--)
                for (int k = 0; k < 4; k++)
                {
                    float t = (row + 0.05f) / rows, radius = Mathf.Lerp(thick, thin, t) * rng.Range(0.98f, 1.05f), turn = (k * 90f + row * 45f + rng.Signed() * 5f) * Mathf.Deg2Rad;
                    Vector3 root = Vector3.Lerp(from, to, t);
                    Vector3 At(float a, float v, float lift) => root + (east * Mathf.Cos(turn + a) + north * Mathf.Sin(turn + a)) * (radius * (1f + v * 0.09f) + lift) + down * (tall * v);
                    part[Slot.OldBrass].Surface(9, 5, false, (u, v) =>
                    {
                        // Rolled edges give the plate visible thickness.
                        float edge = Mathf.Min(Mathf.Min(u, 1f - u) * 1.5f, Mathf.Min(v, 1f - v));
                        return At((u - 0.5f) * 1.72f, v, edge < 0.05f ? -radius * 0.09f : (Noise.Value(u * 3f + row * 5f, v * 3f + k * 7f) - 0.5f) * radius * 0.07f);
                    }, root + down * tall * 0.5f, null, radius * 1.4f, tall * 0.7f);
                    for (int s = -1; s <= 1; s += 2) part[Slot.DarkMetal].Blob(At(s * 0.62f, 0.8f, 0f), Vector3.one * bolt, 0f, 0, 5, 7);
                }
        }

        /// <summary>Linked iron rings along a path.</summary>
        protected static void Chain(Shape shape, Vector3[] keys, float link)
        {
            float length = 0f;
            for (int i = 1; i < keys.Length; i++) length += (keys[i] - keys[i - 1]).magnitude;
            int count = Mathf.Max(3, Mathf.RoundToInt(length / (link * 1.45f)));
            Vector3[] path = Curve.Through(count + 1, keys);
            for (int i = 0; i < count; i++)
            {
                Vector3 along = (path[i + 1] - path[i]).normalized, side = Vector3.Cross(along, Mathf.Abs(along.y) > 0.9f ? Vector3.forward : Vector3.up).normalized;
                if (i % 2 == 1) side = Vector3.Cross(along, side);
                var ring = new Vector3[9];
                for (int k = 0; k <= 8; k++)
                {
                    float a = k % 8 * (Mathf.PI * 2f / 8f);
                    ring[k] = (path[i] + path[i + 1]) * 0.5f + along * (Mathf.Cos(a) * link) + side * (Mathf.Sin(a) * link * 0.55f);
                }
                shape.Tube(ring, Curve.Taper(9, link * 0.2f, link * 0.2f), 5, 0f, 0, false, false);
            }
        }

        /// <summary>
        /// The round barred window the sprite is held behind. <paramref name="face"/> gives the surface depth at x, y from the
        /// middle. Some bars have been bent outward, but none has given way.
        /// </summary>
        protected void Cage(Part part, Vector3 middle, float radius, Func<float, float, float> face, int bars)
        {
            Vector3 On(float x, float y, float lift) => middle + new Vector3(x, y, face(x, y) + lift);
            var ring = new Vector3[41];
            for (int i = 0; i <= 40; i++) { float a = i % 40 * 9f * Mathf.Deg2Rad; ring[i] = On(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, radius * 0.03f); }
            part[Slot.DarkMetal].Tube(ring, Curve.Taper(41, radius * 0.135f, radius * 0.135f), 12, 0f, 0, false, false);
            for (int i = 0; i < 16; i++) part[Slot.OldBrass].Blob(ring[i * 5 / 2] + Vector3.forward * radius * 0.12f, Vector3.one * radius * 0.055f, 0f, 0, 6, 9);
            for (int i = 0; i < bars; i++)
            {
                float x = ((i + 0.5f) / bars * 2f - 1f) * radius * 0.94f, high = Mathf.Sqrt(Mathf.Max(0.02f, radius * radius - x * x)), push = radius * (0.12f + (i % 3 == 1 ? 0.2f : 0.05f)), lean = (i % 3 == 1 ? 0.09f : 0f) * radius * (i % 2 == 0 ? 1f : -1f);
                part[Slot.DarkMetal].Tube(Curve.Through(12, On(x, -high, 0f), On(x + lean, -high * 0.25f, push), On(x + lean, high * 0.3f, push * 1.1f), On(x, high, 0f)), Curve.Taper(12, radius * 0.062f, radius * 0.062f), 9);
            }
            foreach (float y in new[] { -0.42f, 0.45f })
            {
                float wide = Mathf.Sqrt(1f - y * y) * radius;
                part[Slot.DarkMetal].Sweep(Curve.Through(13, On(-wide, y * radius, 0f), On(-wide * 0.4f, y * radius, radius * 0.24f), On(wide * 0.4f, y * radius, radius * 0.24f), On(wide, y * radius, 0f)), Curve.Radii(13, V(0.06f, 0.03f) * radius, V(0.06f, 0.03f) * radius), Vector3.up, 8, 0.6f);
            }
            // Chained shut from the outside.
            for (int s = -1; s <= 1; s += 2)
                Chain(part[Slot.OldBrass], new[] { On(-s * radius * 1.12f, radius * 0.86f, radius * 0.1f), On(-s * radius * 0.62f, radius * 0.1f, radius * 0.32f), On(s * radius * 0.12f, -radius * 0.56f, radius * 0.34f), On(s * radius * 1.12f, -radius * 0.8f, radius * 0.1f) }, radius * 0.115f);
            Vector3 lock_ = On(0f, -radius * 0.6f, radius * 0.34f);
            part[Slot.DarkMetal].Box(lock_, new Vector3(0.36f, 0.32f, 0.15f) * radius, 0.94f);
            part[Slot.OldBrass].Tube(Curve.Through(9, lock_ + new Vector3(-0.1f, 0.14f, 0f) * radius, lock_ + new Vector3(-0.09f, 0.32f, 0f) * radius, lock_ + new Vector3(0.09f, 0.32f, 0f) * radius, lock_ + new Vector3(0.1f, 0.14f, 0f) * radius), Curve.Taper(9, 0.035f * radius, 0.035f * radius), 8);
            part[Slot.Pupil].Blob(lock_ + new Vector3(0f, 0f, 0.075f) * radius, new Vector3(0.03f, 0.055f, 0.012f) * radius, 0f, 0, 6, 8);
        }
    }
}
