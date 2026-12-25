using System.Collections.Generic;
using UnityEngine;

namespace DarkMarsh
{
    /// <summary>One loose arrow in the Shaft, tracked independently of the Hollow's marsh map.</summary>
    public sealed class ShaftArrow
    {
        public Vector3 Tip, Velocity, Direction;
        public bool Flying = true;
        public float Age, Force;
    }

    /// <summary>
    /// Everything that happens inside the Shaft, as pure logic with no scene dependency so tools can test it without Unity:
    /// the cracked bell stopping the city lights for 11 seconds, the Root Bridge syncing its pulse to the hunter's heartbeat
    /// after 10 still seconds, the Wax Chapel extinguishing a unique candle on each turn-away, the Sealed Door knocking back N+1,
    /// and the lone wall-climbing crawler that ignores the hunter unless shot.
    /// </summary>
    public sealed class ShaftStory
    {
        public const float BellCityPauseSeconds = 11.0f;
        public const float RootSyncSeconds = 10.0f;
        public const float RootBaseHz = 0.38f;
        public const float DrawTime = 0.82f, ArrowFullSpeed = 48f, ArrowGravity = 9.81f;

        // ---- Bell & City Lights ----
        /// <summary>Bell swing angle in degrees around the Z axle.</summary>
        public float BellAngle { get; private set; }
        public float BellAngularVel { get; private set; }
        /// <summary>Seconds remaining while every moving city light below stands completely still.</summary>
        public float CityPauseTimer { get; private set; }
        public bool CityLightsPaused => CityPauseTimer > 0f;
        /// <summary>Monotonic clock driving the 84 ordered city street lights; freezes while CityLightsPaused.</summary>
        public float StreetClock { get; private set; }
        public bool BellTolledThisFrame { get; private set; }
        float bellShoulderCooldown;

        // ---- Root Bridge Pulse ----
        public float RootStillTimer { get; private set; }
        /// <summary>0 at ancient base rate (0.38 Hz), 1 when locked to the hunter's heartbeat after 10 still seconds.</summary>
        public float RootSync => Mathf.Clamp01(RootStillTimer / RootSyncSeconds);
        public bool RootPulseSynced => RootStillTimer >= RootSyncSeconds - 0.01f;
        public float RootPulseRateHz { get; private set; } = RootBaseHz;
        public float RootPulsePhase { get; private set; }
        public float RootPulseGlow { get; private set; }
        public bool RootBeatThisFrame { get; private set; }
        public float HunterHeartPhase { get; private set; }

        // ---- Wax Chapel (240 still candles) ----
        public readonly bool[] CandleLit;
        public readonly Vector3[] CandlePositions;
        readonly int[] snuffOrder;
        int snuffCursor;
        bool sawChapel;
        /// <summary>Index of the candle snuffed this frame (-1 if none). Never the same index twice.</summary>
        public int CandleSnuffedIndex { get; private set; } = -1;
        public Vector3 CandleSnuffedPos { get; private set; }
        public int LitCandleCount => CandleLit.Length - snuffCursor;

        // ---- Sealed Door (knocks back N + 1) ----
        public int PendingPlayerKnocks { get; private set; }
        public int ReplyKnocksRemaining { get; private set; }
        public bool PlayerKnockedThisFrame { get; private set; }
        public bool DoorReplyKnockedThisFrame { get; private set; }
        public float DoorShake { get; private set; }
        float knockListenTimer, replyDelayTimer, replyCadenceTimer;

        // ---- Lone Wall-Climbing Crawler ----
        public Vector3 CrawlerPosition { get; private set; }
        public Vector3 CrawlerUp { get; private set; } = Vector3.up;
        public Vector3 CrawlerForward { get; private set; } = Vector3.forward;
        public Vector3 CrawlerLightDir { get; private set; } = Vector3.down;
        public AutomatonModel.Pose CrawlerPose;
        public bool CrawlerProvoked { get; private set; }
        public bool CrawlerBroken => CrawlerHealth <= 0f;
        public float CrawlerHealth { get; private set; } = 2f;
        public bool CrawlerChitteredThisFrame { get; private set; }
        float crawlerT = 0.14f, crawlerChaseTimer;

        // ---- Organ Pipes Breathing Wave ----
        /// <summary>Normalized 0..1 breath intensity for each of the 4 organ-pipe ranks down the wall.</summary>
        public readonly float[] PipeBreath = new float[4];

        // ---- Pale Many-Winged Flock Circling at 80 m Down ----
        public readonly Vector3[] WingedPositions = new Vector3[ShaftLife.WingedCount];
        public readonly Vector3[] WingedEulers = new Vector3[ShaftLife.WingedCount];
        public readonly float[] WingedFlaps = new float[ShaftLife.WingedCount];
        public float WingedScatterTimer { get; private set; }
        public bool WingedScattered => WingedScatterTimer > 0f;
        public bool WingedScatteredThisFrame { get; private set; }
        readonly float[] wingedAngles = new float[ShaftLife.WingedCount];
        readonly float[] wingedScatterSeed = new float[ShaftLife.WingedCount];

        // ---- Hidden Fifth Ledge Mooring Rope Slowly Being Wound In From Far Below ----
        /// <summary>Total metres of taut mooring rope pulled down into the haze since entering the Shaft.</summary>
        public float MooringRopePaidOut { get; private set; }
        /// <summary>Cumulative bronze pulley rotation in degrees matching the descending rope.</summary>
        public float MooringRollerDeg { get; private set; }
        public bool RopeWinchCreakedThisFrame { get; private set; }
        float winchPhase;

        // ---- Shaft Archery (Bell & Crawler) ----
        public readonly List<ShaftArrow> Arrows = new List<ShaftArrow>();
        public float BowDraw { get; private set; }
        public bool BowAiming { get; private set; }
        public bool BowLoosedThisFrame { get; private set; }
        public bool BowDrawBeganThisFrame { get; private set; }
        public bool ArrowHitStoneThisFrame { get; private set; }
        public Vector3 ArrowImpactPoint { get; private set; }
        public int Quiver { get; private set; } = HunterModel.QuiverSize;
        float bowReload, bowLinger;
        bool bowArmed, bowHolding;

        public float Time { get; private set; }

        public ShaftStory()
        {
            CandlePositions = ShaftMap.ChapelCandles();
            CandleLit = new bool[CandlePositions.Length];
            snuffOrder = new int[CandlePositions.Length];
            for (int i = 0; i < CandleLit.Length; i++)
            {
                CandleLit[i] = true;
                snuffOrder[i] = i;
            }
            // Deterministic Fisher-Yates shuffle so every turn-away snuffs an unpredictable, never-repeated candle.
            var rng = new Rng(1337);
            for (int i = snuffOrder.Length - 1; i > 0; i--)
            {
                int j = (int)(rng.Next() * (i + 1));
                if (j > i) j = i;
                int tmp = snuffOrder[i];
                snuffOrder[i] = snuffOrder[j];
                snuffOrder[j] = tmp;
            }
            for (int i = 0; i < ShaftLife.WingedCount; i++)
            {
                wingedAngles[i] = i / (float)ShaftLife.WingedCount * Mathf.PI * 2f;
                wingedScatterSeed[i] = rng.Range(0f, Mathf.PI * 2f);
            }
            UpdateCrawlerTransform(0f, Vector3.zero);
            TickWingedFlock(0f);
        }

        /// <summary>Advances every Shaft system by dt seconds. Pure managed logic; works identically in Unity and headless tests.</summary>
        public void Tick(float dt, Vector3 hunterPos, float hunterSpeed, bool shouldering, Vector3 lookDir,
            float hunterHeartHz, bool aimHeld, bool aimCancel, bool knockPressed, Vector3 eyePos)
        {
            Time += dt;
            BellTolledThisFrame = RootBeatThisFrame = PlayerKnockedThisFrame = DoorReplyKnockedThisFrame = false;
            CrawlerChitteredThisFrame = BowLoosedThisFrame = BowDrawBeganThisFrame = ArrowHitStoneThisFrame = false;
            WingedScatteredThisFrame = RopeWinchCreakedThisFrame = false;
            CandleSnuffedIndex = -1;
            bellShoulderCooldown = Mathf.Max(0f, bellShoulderCooldown - dt);
            DoorShake = Mathf.MoveTowards(DoorShake, 0f, dt * 1.4f);

            TickBellAndCity(dt, hunterPos, shouldering);
            TickRootBridge(dt, hunterPos, hunterSpeed, hunterHeartHz);
            TickWaxChapel(hunterPos, lookDir);
            TickSealedDoor(dt, hunterPos, knockPressed);
            TickCrawler(dt, hunterPos);
            TickWingedFlock(dt);
            TickMooringRope(dt);
            TickPipes();
            TickArchery(dt, hunterPos, aimHeld, aimCancel, eyePos, lookDir);
        }

        /// <summary>Strikes the Great Cracked Bell, swinging it over the drop and halting all city lights below for 11 seconds.</summary>
        public void StrikeBell(float impulse = 1f)
        {
            BellAngularVel += Mathf.Clamp(impulse, 0.45f, 1.8f) * 58f;
            CityPauseTimer = BellCityPauseSeconds;
            WingedScatterTimer = 16f;
            BellTolledThisFrame = true;
            WingedScatteredThisFrame = true;
        }

        void TickBellAndCity(float dt, Vector3 hunterPos, bool shouldering)
        {
            // Running shoulder into the great bell at the end of the Bell Ledge spur tolls it.
            if (shouldering && bellShoulderCooldown <= 0f)
            {
                Vector3 d = hunterPos - new Vector3(ShaftMap.BellPos.x, ShaftMap.BellY, ShaftMap.BellPos.z);
                if (d.x * d.x + d.z * d.z < 2.6f * 2.6f && Mathf.Abs(hunterPos.y - ShaftMap.BellY) < 2.2f)
                {
                    StrikeBell(1.15f);
                    bellShoulderCooldown = 2.5f;
                }
            }

            // Heavy cathedral pendulum physics.
            const float stiffness = 3.2f, damping = 0.28f;
            BellAngularVel += (-stiffness * BellAngle - damping * BellAngularVel) * dt;
            BellAngle = Mathf.Clamp(BellAngle + BellAngularVel * dt, -38f, 38f);

            // City lights stop instantaneously for 11.0 seconds on a toll, then resume in exact order.
            if (CityPauseTimer > 0f)
                CityPauseTimer = Mathf.Max(0f, CityPauseTimer - dt);
            else
                StreetClock += dt;
        }

        void TickRootBridge(float dt, Vector3 hunterPos, float hunterSpeed, float hunterHeartHz)
        {
            HunterHeartPhase = (HunterHeartPhase + dt * hunterHeartHz) % 1f;
            bool stillOnRoot = ShaftMap.OnRootBridge(hunterPos) && hunterSpeed < 0.28f;
            if (stillOnRoot)
                RootStillTimer = Mathf.Min(RootSyncSeconds, RootStillTimer + dt);
            else
                RootStillTimer = Mathf.Max(0f, RootStillTimer - dt * 1.6f);

            float sync = RootSync;
            RootPulseRateHz = Mathf.Lerp(RootBaseHz, hunterHeartHz, sync * sync);
            float prev = RootPulsePhase;
            float next = prev + dt * RootPulseRateHz;
            // As sync approaches 1, gently phase-lock the root beat onto the hunter's own heartbeat!
            if (sync > 0.55f)
            {
                float diff = HunterHeartPhase - (next % 1f);
                if (diff > 0.5f) diff -= 1f;
                if (diff < -0.5f) diff += 1f;
                next += diff * Mathf.Clamp01(dt * 3.5f * ((sync - 0.55f) / 0.45f));
            }
            RootPulsePhase = ((next % 1f) + 1f) % 1f;
            if (prev > 0.8f && RootPulsePhase < 0.25f) RootBeatThisFrame = true;
            // Double-beat systolic/diastolic throb shape matching a real living pulse.
            float a = Mathf.Exp(-Mathf.Pow((RootPulsePhase - 0.08f) / 0.055f, 2f));
            float b = 0.65f * Mathf.Exp(-Mathf.Pow((RootPulsePhase - 0.26f) / 0.065f, 2f));
            RootPulseGlow = Mathf.Clamp01(a + b);
        }

        void TickWaxChapel(Vector3 hunterPos, Vector3 lookDir)
        {
            bool nearChapel = hunterPos.x > 11.8f && Mathf.Abs(hunterPos.y - ShaftMap.ChapelY) < 3.6f && Mathf.Abs(hunterPos.z) < 6.8f;
            if (!nearChapel)
            {
                sawChapel = false;
                return;
            }
            Vector3 toAltar = ShaftMap.ChapelCentre - hunterPos;
            toAltar.y = 0f;
            Vector3 flatLook = new Vector3(lookDir.x, 0f, lookDir.z);
            if (toAltar.sqrMagnitude < 0.01f || flatLook.sqrMagnitude < 0.01f) return;
            float dot = Vector3.Dot(flatLook.normalized, toAltar.normalized);

            if (dot > 0.35f)
                sawChapel = true;
            else if (sawChapel && dot < -0.15f && snuffCursor < snuffOrder.Length)
            {
                int idx = snuffOrder[snuffCursor++];
                CandleLit[idx] = false;
                CandleSnuffedIndex = idx;
                CandleSnuffedPos = CandlePositions[idx];
                sawChapel = false;
            }
        }

        /// <summary>Knocks once on the three-storey Sealed Door. Call multiple times in a row for a multi-knock sequence.</summary>
        public void KnockDoor()
        {
            if (ReplyKnocksRemaining > 0) return;
            PendingPlayerKnocks = Mathf.Min(PendingPlayerKnocks + 1, 9);
            knockListenTimer = 1.45f;
            PlayerKnockedThisFrame = true;
        }

        void TickSealedDoor(float dt, Vector3 hunterPos, bool knockPressed)
        {
            bool atDoor = Vector3.Distance(hunterPos, ShaftMap.DoorKnockSpot) < 4.5f;
            if (knockPressed && atDoor) KnockDoor();

            if (PendingPlayerKnocks > 0)
            {
                knockListenTimer -= dt;
                if (knockListenTimer <= 0f)
                {
                    // Pause in silence, then answer with the exact same number of knocks plus one.
                    ReplyKnocksRemaining = PendingPlayerKnocks + 1;
                    PendingPlayerKnocks = 0;
                    replyDelayTimer = 0.85f;
                    replyCadenceTimer = 0f;
                }
            }
            else if (ReplyKnocksRemaining > 0)
            {
                if (replyDelayTimer > 0f)
                {
                    replyDelayTimer -= dt;
                    return;
                }
                replyCadenceTimer -= dt;
                if (replyCadenceTimer <= 0f)
                {
                    ReplyKnocksRemaining--;
                    DoorReplyKnockedThisFrame = true;
                    DoorShake = 0.48f;
                    replyCadenceTimer = 0.64f;
                }
            }
        }

        /// <summary>Provokes or wounds the lone wall crawler when struck by an arrow.</summary>
        public void ShootCrawler(float force = 1f)
        {
            if (CrawlerBroken) return;
            CrawlerHealth = Mathf.Max(0f, CrawlerHealth - force);
            CrawlerPose.Flinch = 1f;
            if (!CrawlerProvoked)
            {
                CrawlerProvoked = true;
                CrawlerChitteredThisFrame = true;
            }
            crawlerChaseTimer = 12f;
            if (CrawlerBroken)
            {
                CrawlerPose.Empty = true;
                CrawlerProvoked = false;
            }
        }

        void TickCrawler(float dt, Vector3 hunterPos)
        {
            CrawlerPose.Time = Time;
            CrawlerPose.Flinch = Mathf.MoveTowards(CrawlerPose.Flinch, 0f, dt * 2.5f);
            if (CrawlerBroken)
            {
                CrawlerPose.Broken = Mathf.MoveTowards(CrawlerPose.Broken, 1f, dt / 0.9f);
                return;
            }
            UpdateCrawlerTransform(dt, hunterPos);
        }

        void UpdateCrawlerTransform(float dt, Vector3 hunterPos)
        {
            if (!CrawlerProvoked)
            {
                // Unbothered by the hunter: steadily climbs its set route across the curved shaft masonry.
                crawlerT = (crawlerT + dt * 0.0115f) % 1f;
                CrawlerPosition = ShaftMap.CrawlerRoutePoint(crawlerT, out Vector3 inward, out Vector3 tangent);
                CrawlerUp = inward;
                CrawlerForward = tangent;
                // Narrow roving orange eye grazes obliquely across the stone wall ahead as it works.
                float sweep = Mathf.Sin(Time * 0.9f) * 0.35f;
                Vector3 side = Vector3.Cross(inward, tangent).normalized;
                CrawlerLightDir = (tangent * 0.85f - inward * 0.42f + side * sweep).normalized;
                CrawlerPose.Anger = Mathf.MoveTowards(CrawlerPose.Anger, 0f, dt * 1.5f);
                CrawlerPose.StrideAmount = 0.85f;
                CrawlerPose.Stride += dt * 4.2f;
                CrawlerPose.Look = Mathf.Sin(Time * 0.9f) * 28f;
                return;
            }

            // Shot by the hunter: scrambles aggressively across the curved wall toward the shooter!
            Vector3 toHunter = hunterPos - CrawlerPosition;
            float dist = toHunter.magnitude;
            if (dist > 22f) crawlerChaseTimer -= dt;
            else crawlerChaseTimer = 12f;
            if (crawlerChaseTimer <= 0f) { CrawlerProvoked = false; return; }

            float hAngle = Mathf.Atan2(hunterPos.z, hunterPos.x);
            float cAngle = Mathf.Atan2(CrawlerPosition.z, CrawlerPosition.x);
            float dAngle = Mathf.DeltaAngle(cAngle * Mathf.Rad2Deg, hAngle * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            float newAngle = cAngle + Mathf.Clamp(dAngle, -0.22f * dt, 0.22f * dt);
            float newY = Mathf.MoveTowards(CrawlerPosition.y, Mathf.Clamp(hunterPos.y, -42f, -2f), 3.4f * dt);
            float r = ShaftMap.WallRadius(newY, newAngle) - 0.55f;
            Vector3 next = new Vector3(Mathf.Cos(newAngle) * r, newY, Mathf.Sin(newAngle) * r);
            Vector3 move = next - CrawlerPosition;
            CrawlerPosition = next;
            CrawlerUp = new Vector3(-Mathf.Cos(newAngle), 0f, -Mathf.Sin(newAngle)).normalized;
            if (move.sqrMagnitude > 1e-6f) CrawlerForward = move.normalized;
            CrawlerLightDir = dist > 0.01f ? toHunter / dist : CrawlerForward;
            CrawlerPose.Anger = Mathf.MoveTowards(CrawlerPose.Anger, 1f, dt * 2.5f);
            CrawlerPose.StrideAmount = 1f;
            CrawlerPose.Stride += dt * 9.5f;
            CrawlerPose.Look = 0f;
        }

        /// <summary>Updates the 11 pale six-winged creatures circling 80 m down; scatters them wildly when the bell tolls.</summary>
        void TickWingedFlock(float dt)
        {
            WingedScatterTimer = Mathf.Max(0f, WingedScatterTimer - dt);
            // Smooth panic envelope: bursts immediately on bell toll, then gradually reforms over 16 seconds.
            float panic = WingedScatterTimer > 0f ? Mathf.Clamp01(WingedScatterTimer / 11f) : 0f;
            float scatterBurst = panic * panic;

            for (int i = 0; i < ShaftLife.WingedCount; i++)
            {
                float seed = wingedScatterSeed[i];
                float baseSpeed = 0.24f + (i % 4) * 0.045f;
                float dirSign = i % 5 == 0 ? -1f : 1f;
                float speed = baseSpeed * (1f + scatterBurst * 2.6f);
                wingedAngles[i] += dt * speed * dirSign;

                float baseR = 5.4f + (i % 5) * 1.25f;
                float r = Mathf.Lerp(baseR, 14.4f + Mathf.Sin(seed * 3f + Time * 2.4f) * 1.1f, scatterBurst);
                float baseY = ShaftLife.WingedOrbitY + (i - ShaftLife.WingedCount * 0.5f) * 0.72f + Mathf.Sin(Time * 0.65f + seed) * 1.1f;
                float scatterY = Mathf.Sin(seed * 2.3f) * 13.5f * scatterBurst + Mathf.Cos(Time * 3.1f + i) * 2.4f * scatterBurst;
                float y = baseY + scatterY;
                float a = wingedAngles[i] + Mathf.Sin(Time * 2.2f + seed) * 0.45f * scatterBurst;

                Vector3 pos = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                Vector3 prev = WingedPositions[i];
                Vector3 tang = new Vector3(-Mathf.Sin(a) * dirSign, 0f, Mathf.Cos(a) * dirSign);
                if (dt > 1e-4f && (pos - prev).sqrMagnitude > 1e-6f) tang = (pos - prev).normalized;
                float yaw = Mathf.Atan2(tang.x, tang.z) * Mathf.Rad2Deg;
                float pitch = -Mathf.Asin(Mathf.Clamp(tang.y, -0.7f, 0.7f)) * Mathf.Rad2Deg;
                float bank = dirSign * (18f + scatterBurst * 36f) + Mathf.Sin(Time * 2.8f + seed) * 14f * scatterBurst;

                WingedPositions[i] = pos;
                WingedEulers[i] = new Vector3(pitch, yaw, bank);
                float flapHz = Mathf.Lerp(1.6f, 5.4f, scatterBurst);
                WingedFlaps[i] = Mathf.Sin(Time * flapHz * Mathf.PI * 2f + seed) * Mathf.Lerp(22f, 44f, scatterBurst);
            }
        }

        /// <summary>
        /// Slowly winds the fifth ledge's mooring rope down into the haze in heavy, patient winch tugs (~0.18 m/s).
        /// Halts for the same 11 seconds as the city lights when the Great Bell tolls!
        /// </summary>
        void TickMooringRope(float dt)
        {
            if (CityLightsPaused) return;
            float prev = winchPhase;
            winchPhase = (winchPhase + dt / 3.4f) % 1f;
            if (prev > 0.75f && winchPhase < 0.25f) RopeWinchCreakedThisFrame = true;
            // Heavy rhythmic tug-and-hold cadence as a distant capstan far below slowly reels the line in.
            float pull = 0.08f + 0.24f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(winchPhase * Mathf.PI)), 2f);
            float delta = pull * dt;
            MooringRopePaidOut += delta;
            MooringRollerDeg += delta / 0.16f * Mathf.Rad2Deg;
        }

        /// <summary>Organ pipes breathe slowly in turn down the four vertical tiers of the Shaft wall.</summary>
        void TickPipes()
        {
            const float cycle = 16.0f;
            for (int i = 0; i < PipeBreath.Length; i++)
            {
                float phase = ((Time / cycle) - i * 0.24f) % 1f;
                if (phase < 0f) phase += 1f;
                // Smooth swell over 32% of the cycle, then quiet while the next lower tier breathes.
                float s = phase < 0.34f ? Mathf.Sin(phase / 0.34f * Mathf.PI) : 0f;
                PipeBreath[i] = s * s;
            }
        }

        /// <summary>Fires a test/player arrow directly along aimDir from origin (usable in tests and Unity).</summary>
        public void LooseArrow(Vector3 origin, Vector3 aimDir, float draw = 1f)
        {
            if (Quiver <= 0) return;
            Quiver--;
            BowLoosedThisFrame = true;
            Vector3 dir = aimDir.normalized;
            Arrows.Add(new ShaftArrow
            {
                Tip = origin + dir * 0.65f,
                Direction = dir,
                Velocity = dir * Mathf.Lerp(14f, ArrowFullSpeed, Mathf.Clamp01(draw)),
                Force = draw >= 0.95f ? 1f : 0.5f * draw
            });
            if (Arrows.Count > 24) Arrows.RemoveAt(0);
        }

        void TickArchery(float dt, Vector3 hunterPos, bool aimHeld, bool aimCancel, Vector3 eyePos, Vector3 lookDir)
        {
            bowReload = Mathf.Max(0f, bowReload - dt);
            bowLinger = Mathf.Max(0f, bowLinger - dt);
            Vector3 chest = hunterPos + Vector3.up * 1.52f;

            if (!aimHeld)
            {
                if (bowArmed && BowDraw >= 0.25f)
                {
                    LooseArrow(chest, lookDir, BowDraw);
                    bowReload = 0.4f;
                    bowLinger = 0.85f;
                }
                bowArmed = false;
                BowDraw = 0f;
            }
            else if (aimCancel)
            {
                bowArmed = false;
                BowDraw = 0f;
                bowLinger = 0f;
            }
            else if (!bowHolding && Quiver > 0)
            {
                bowArmed = true;
            }
            bowHolding = aimHeld;
            BowAiming = bowArmed || bowLinger > 0f;
            if (bowArmed && bowReload <= 0f)
            {
                BowDrawBeganThisFrame = BowDraw == 0f;
                BowDraw = Mathf.Min(1f, BowDraw + dt / DrawTime);
            }

            // Advance flying arrows and check hits on Great Bell, Wall Crawler, Sealed Door and Shaft masonry.
            for (int i = Arrows.Count - 1; i >= 0; i--)
            {
                ShaftArrow a = Arrows[i];
                a.Age += dt;
                if (a.Flying)
                {
                    Vector3 move = a.Velocity * dt + Vector3.down * (0.5f * ArrowGravity * dt * dt);
                    a.Velocity += Vector3.down * (ArrowGravity * dt);
                    if (a.Velocity.sqrMagnitude > 0.5f) a.Direction = a.Velocity.normalized;
                    int steps = Mathf.Max(1, Mathf.CeilToInt(move.magnitude / 0.2f));
                    for (int s = 0; s < steps; s++)
                    {
                        a.Tip += move / steps;
                        // 1. Hit Great Cracked Bell!
                        if (Vector3.Distance(a.Tip, ShaftMap.BellPos) < ShaftMap.BellHitRadius)
                        {
                            StrikeBell(0.75f + 0.55f * a.Force);
                            a.Flying = false;
                            ArrowImpactPoint = a.Tip;
                            break;
                        }
                        // 2. Hit the Wall Crawler!
                        if (!CrawlerBroken && Vector3.Distance(a.Tip, CrawlerPosition) < 1.15f)
                        {
                            ShootCrawler(Mathf.Max(0.6f, a.Force));
                            a.Flying = false;
                            ArrowImpactPoint = a.Tip;
                            break;
                        }
                        // 3. Hit Sealed Door face -> counts as a knock!
                        if (Mathf.Abs(a.Tip.y - ShaftMap.SealedDoorPos.y) < 5.5f && Mathf.Abs(a.Tip.x) < 3.0f && a.Tip.z <= -17.0f)
                        {
                            KnockDoor();
                            a.Flying = false;
                            ArrowHitStoneThisFrame = true;
                            ArrowImpactPoint = a.Tip;
                            break;
                        }
                        // 4. Hit Shaft stone wall or floor.
                        if (ShaftMap.IsInsideSolid(a.Tip, 0.05f) || (ShaftMap.TrySupport(a.Tip, out float fy, out _) && a.Tip.y <= fy))
                        {
                            a.Flying = false;
                            ArrowHitStoneThisFrame = true;
                            ArrowImpactPoint = a.Tip;
                            break;
                        }
                    }
                }
                // Pick up stuck arrows when walking near them so the hunter never runs dry.
                if (!a.Flying && Vector3.Distance(a.Tip, hunterPos + Vector3.up) < 2.2f && Quiver < HunterModel.QuiverSize)
                {
                    Quiver++;
                    Arrows.RemoveAt(i);
                }
                else if (a.Age > 14f && a.Flying)
                    Arrows.RemoveAt(i);
            }
        }
    }
}
