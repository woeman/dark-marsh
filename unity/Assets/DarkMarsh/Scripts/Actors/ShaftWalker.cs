using UnityEngine;

namespace DarkMarsh
{
    /// <summary>
    /// Moves the existing HunterModel on the Shaft rim, broken spiral stair, ledges and Root Bridge.
    /// Handles running, sneaking, jumping gaps up to 2.5 m, falling into the haze with fade-to-black respawn,
    /// wall-safe camera framing that pulls back and tips at edges, and the slow P self-playing tour.
    /// Runs without Unity so tools can test every jump, fall and tour beat offline.
    /// </summary>
    public sealed class ShaftWalker
    {
        public const float WalkSpeed = 2.75f, RunSpeed = 5.5f, SneakSpeed = 1.7f;
        public const float JumpSpeed = 5.15f, Gravity = 16.5f;
        public const float CoyoteTime = 0.16f, JumpBufferTime = 0.14f;
        public const float FallFadeDuration = 2.2f, FallDropThreshold = 11.5f;

        /// <summary>Inputs supplied each frame by Unity keyboard/gamepad or by the tour autopilot.</summary>
        public struct Input
        {
            public Vector2 Move;
            public bool Run, SneakToggle, JumpPressed, AimHeld, AimCancel, KnockPressed;
            public float CameraYawDelta, CameraPitchDelta;
        }

        public Vector3 Position;
        public float Yaw;
        public float CameraYaw, CameraPitch = 14f;
        public HunterModel.Pose Pose;

        public ShaftLedge LastLedge { get; private set; } = ShaftLedge.Rim;
        public bool Grounded { get; private set; } = true;
        public bool Sneaking { get; private set; }
        public bool Running { get; private set; }
        public bool Touring { get; private set; }
        public bool Falling { get; private set; }
        public float FadeAlpha { get; private set; }
        public float EdgeFactor { get; private set; }
        public float HeartbeatRateHz { get; private set; } = 1.15f;

        /// <summary>One-frame events for audio and story triggers.</summary>
        public bool Stepped, Jumped, Landed, FellIntoHaze, WokeOnLedge, TourKnock, TourShootBell;
        /// <summary>True when running on the Bell Ledge fast enough to shoulder the great bell.</summary>
        public bool Shouldering => Grounded && Running && HorizontalSpeed > 3.4f;
        public float HorizontalSpeed => Mathf.Sqrt(vel.x * vel.x + vel.z * vel.z);
        public Vector3 Velocity => vel;

        /// <summary>Camera transform computed each frame: never enters a wall, pulls back and tips near drops.</summary>
        public Vector3 CameraPosition { get; private set; }
        public float RenderedCameraYaw { get; private set; }
        public float RenderedCameraPitch { get; private set; }

        Vector3 vel;
        float coyote, jumpBuf, fallTimer, cameraPull, cameraTip, lookIdle, tourTime, tourPause;
        int tourIndex;
        bool tourKnocked, tourTolled;

        /// <summary>Waypoints for the slow self-playing P tour across all four ledges and jump gaps.</summary>
        readonly struct TourStop
        {
            public readonly Vector3 Target;
            public readonly float Pause, LookYaw, LookPitch;
            public readonly bool SprintJump, RingBell, KnockDoor;
            public TourStop(Vector3 target, float pause, float lookYaw, float lookPitch, bool sprintJump = false, bool ringBell = false, bool knockDoor = false)
            {
                Target = target; Pause = pause; LookYaw = lookYaw; LookPitch = lookPitch;
                SprintJump = sprintJump; RingBell = ringBell; KnockDoor = knockDoor;
            }
        }

        static readonly TourStop[] TourRoute =
        {
            // Rim overlook gazing straight down into the violet chasm & 3-layer city.
            new TourStop(new Vector3(0f, 0.1f, -18.3f), 5.5f, 0f, 52f),
            // Step onto Flight 1, run and leap Gap 1 (-138..-145 deg).
            new TourStop(ShaftMap.Polar(-112f, ShaftMap.StairMid, -2.8f), 0.2f, -45f, 26f),
            new TourStop(ShaftMap.Polar(-135.5f, ShaftMap.StairMid, -5.8f), 0.1f, -50f, 22f),
            new TourStop(ShaftMap.Polar(-152f, ShaftMap.StairMid, -8.0f), 0.3f, -65f, 24f, sprintJump: true),
            // Bell Ledge: walk onto spur, shoulder/ring the Great Cracked Bell, watch frozen city lights.
            new TourStop(new Vector3(-14.2f, ShaftMap.BellY, -0.5f), 0.4f, 90f, 18f),
            new TourStop(new Vector3(-9.5f, ShaftMap.BellY, 0f), 12.5f, 90f, 44f, ringBell: true),
            // Flight 2 and Jump Gap 2 (-225..-233 deg).
            new TourStop(ShaftMap.Polar(-208f, ShaftMap.StairMid, -12.3f), 0.1f, 35f, 22f),
            new TourStop(ShaftMap.Polar(-222.5f, ShaftMap.StairMid, -14.6f), 0.1f, 45f, 22f),
            new TourStop(ShaftMap.Polar(-240f, ShaftMap.StairMid, -17.3f), 0.3f, 70f, 25f, sprintJump: true),
            // Root Bridge: walk out to the centre of the 34 m chasm and stand still 11 s to sync pulse.
            new TourStop(new Vector3(0f, ShaftMap.RootY, 14.8f), 0.4f, 180f, 24f),
            new TourStop(new Vector3(0f, ShaftMap.RootY + 0.85f, 0f), 11.5f, 165f, 56f),
            new TourStop(new Vector3(0f, ShaftMap.RootY, 14.8f), 0.2f, 100f, 20f),
            // Flight 3 and Jump Gap 3 (-315..-323.2 deg).
            new TourStop(ShaftMap.Polar(-300f, ShaftMap.StairMid, -23.0f), 0.1f, 140f, 22f),
            new TourStop(ShaftMap.Polar(-312.5f, ShaftMap.StairMid, -24.8f), 0.1f, 140f, 22f),
            new TourStop(ShaftMap.Polar(-330f, ShaftMap.StairMid, -27.4f), 0.3f, 160f, 24f, sprintJump: true),
            // Wax Chapel: walk inside, gaze at the 240 still candles, turn away to snuff one, gaze down.
            new TourStop(new Vector3(17.8f, ShaftMap.ChapelY, 0f), 4.5f, 90f, 12f),
            new TourStop(new Vector3(15.2f, ShaftMap.ChapelY, 0f), 3.8f, -90f, 34f),
            // Flight 4 and Jump Gap 4 (-401..-409.6 deg).
            new TourStop(ShaftMap.Polar(-386f, ShaftMap.StairMid, -32.6f), 0.1f, -140f, 22f),
            new TourStop(ShaftMap.Polar(-398.5f, ShaftMap.StairMid, -34.6f), 0.1f, -140f, 22f),
            new TourStop(ShaftMap.Polar(-416f, ShaftMap.StairMid, -37.2f), 0.3f, -120f, 24f, sprintJump: true),
            // Sealed Door: approach three storeys of closed hands, knock, then gaze straight down from the parapet.
            new TourStop(new Vector3(0f, ShaftMap.DoorY, -15.4f), 6.2f, 180f, -16f, knockDoor: true),
            new TourStop(new Vector3(0f, ShaftMap.DoorY, -11.7f), 9.0f, 0f, 58f)
        };

        public ShaftWalker()
        {
            Reset();
        }

        public void Reset()
        {
            Position = ShaftMap.Start;
            Position.y = ShaftMap.MarshHeight(Position.x, Position.z);
            Yaw = CameraYaw = 0f;
            CameraPitch = 14f;
            vel = Vector3.zero;
            LastLedge = ShaftLedge.Rim;
            Grounded = true;
            Sneaking = Running = Falling = false;
            FadeAlpha = cameraPull = cameraTip = fallTimer = coyote = jumpBuf = 0f;
            Pose = default;
            tourIndex = 0;
            tourPause = 0f;
            tourKnocked = tourTolled = false;
            UpdateCamera(0f);
        }

        /// <summary>Starts or stops the slow self-playing P tour.</summary>
        public void SetTouring(bool on)
        {
            Touring = on;
            tourTime = 0f;
            tourPause = 0f;
            tourKnocked = tourTolled = false;
            if (!on) return;
            // Pick the nearest forward tour stop so pressing P continues gracefully from wherever the hunter stands.
            int best = 0;
            float bestD = float.MaxValue;
            for (int i = 0; i < TourRoute.Length; i++)
            {
                float d = Vector3.Distance(Position, TourRoute[i].Target);
                if (d < bestD) { bestD = d; best = i; }
            }
            tourIndex = best;
        }

        /// <summary>Places the hunter directly on a named ledge (used by tests, respawn and debug tools).</summary>
        public void PlaceOnLedge(ShaftLedge ledge)
        {
            Position = ShaftMap.WakePoint(ledge, out float yaw);
            if (ShaftMap.TrySupport(Position + Vector3.up * 0.5f, out float y, out _)) Position.y = y;
            Yaw = CameraYaw = yaw;
            CameraPitch = 16f;
            LastLedge = ledge;
            vel = Vector3.zero;
            Grounded = true;
            Falling = false;
            FadeAlpha = 0f;
            fallTimer = 0f;
            UpdateCamera(0f);
        }

        /// <summary>Steps physics, jumping, fall respawn, camera and optional tour autopilot by dt seconds.</summary>
        public void Tick(float dt, float time, Input input)
        {
            Stepped = Jumped = Landed = FellIntoHaze = WokeOnLedge = TourKnock = TourShootBell = false;

            if (Touring)
                input = BuildTourInput(dt, input);

            // Camera rotation from IJKL, controller right stick, or optional mouse.
            bool manualLook = Mathf.Abs(input.CameraYawDelta) > 0.01f || Mathf.Abs(input.CameraPitchDelta) > 0.01f;
            lookIdle = manualLook ? 0f : lookIdle + dt;
            CameraYaw += input.CameraYawDelta;
            CameraPitch = Mathf.Clamp(CameraPitch + input.CameraPitchDelta, -52f, 76f);

            // Handle fall-into-haze fade to black and wake on the last visited ledge.
            if (Falling)
            {
                TickFallFade(dt, time);
                UpdateCamera(dt);
                return;
            }

            if (input.SneakToggle) Sneaking = !Sneaking;
            bool hasMove = input.Move.sqrMagnitude > 0.01f;
            if (input.Run && hasMove) Sneaking = false;
            Running = input.Run && !Sneaking && !input.AimHeld && hasMove;

            if (input.JumpPressed) jumpBuf = JumpBufferTime;
            else jumpBuf = Mathf.Max(0f, jumpBuf - dt);

            coyote = Grounded ? CoyoteTime : Mathf.Max(0f, coyote - dt);

            // Compute desired world-space horizontal velocity relative to CameraYaw.
            Vector3 fwd = new Vector3(Mathf.Sin(CameraYaw * Mathf.Deg2Rad), 0f, Mathf.Cos(CameraYaw * Mathf.Deg2Rad));
            Vector3 right = new Vector3(fwd.z, 0f, -fwd.x);
            Vector3 wish = Vector3.ClampMagnitude(fwd * input.Move.y + right * input.Move.x, 1f);
            float maxSpeed = (Running ? RunSpeed : Sneaking ? SneakSpeed : WalkSpeed) * (input.AimHeld ? 0.62f : 1f);
            Vector3 targetHoriz = wish * maxSpeed;

            // Responsive ground control, gentle air steering so 2.5 m jumps feel crisp and predictable.
            float accel = Grounded ? 22f : 7.5f;
            vel.x = Mathf.MoveTowards(vel.x, targetHoriz.x, accel * dt);
            vel.z = Mathf.MoveTowards(vel.z, targetHoriz.z, accel * dt);

            // Execute buffered/coyote jump cleanly.
            if (jumpBuf > 0f && coyote > 0f)
            {
                vel.y = JumpSpeed;
                Grounded = false;
                Sneaking = false;
                coyote = jumpBuf = 0f;
                Jumped = true;
            }

            if (!Grounded) vel.y -= Gravity * dt;

            // Integrate motion with wall containment.
            Vector3 next = Position + vel * dt;
            next = ShaftMap.KeepInsideWalls(next, 0.42f);

            // Resolve vertical floor support across rim, spiral stairs, ledges and Root Bridge.
            bool wasGrounded = Grounded;
            if (ShaftMap.TrySupport(next, out float floorY, out ShaftLedge ledge))
            {
                if (vel.y <= 0f && next.y <= floorY + (wasGrounded ? 0.58f : 0.16f))
                {
                    next.y = floorY;
                    if (!wasGrounded && vel.y < -2.2f) Landed = true;
                    vel.y = 0f;
                    Grounded = true;
                    // Record safe wake ledge whenever grounded on a proper ledge (not mid-stair).
                    UpdateLastLedge(next, ledge);
                }
                else Grounded = false;
            }
            else Grounded = false;

            Position = next;

            // Check if the hunter fell off into the deep violet haze.
            float safeY = ShaftMap.WakePoint(LastLedge, out _).y;
            if (!Grounded && (Position.y < safeY - FallDropThreshold || Position.y < ShaftMap.DoorY - 11f))
            {
                Falling = true;
                FellIntoHaze = true;
                fallTimer = 0f;
            }

            // Heartbeat rises gently while running or standing at dizzying edges, settles to ~69 BPM at rest.
            float targetHeart = Running ? 1.55f : EdgeFactor > 0.5f ? 1.24f : 1.15f;
            HeartbeatRateHz = Mathf.MoveTowards(HeartbeatRateHz, targetHeart, dt * 0.25f);

            // Face heading (or camera look while aiming).
            float speed = HorizontalSpeed;
            if (input.AimHeld) Yaw = Mathf.MoveTowardsAngle(Yaw, CameraYaw, 720f * dt);
            else if (speed > 0.18f) Yaw = Mathf.MoveTowardsAngle(Yaw, Mathf.Atan2(vel.x, vel.z) * Mathf.Rad2Deg, 560f * dt);

            // Drive existing HunterModel.Pose cleanly.
            float beatBefore = Mathf.Floor(Pose.Stride / Mathf.PI - 0.5f);
            Pose.Time = time;
            Pose.Speed = Grounded ? speed : Mathf.Min(speed, 1.4f);
            Pose.Stride += dt * (2.2f + speed * 1.75f) * Mathf.Clamp01(speed) * (Grounded ? 1f : 0.35f);
            Stepped = Grounded && speed > 0.25f && beatBefore != Mathf.Floor(Pose.Stride / Mathf.PI - 0.5f);
            Pose.Crouch = Mathf.MoveTowards(Pose.Crouch, Sneaking ? 1f : 0f, dt * 5f);
            Pose.Aim = Mathf.MoveTowards(Pose.Aim, input.AimHeld ? 1f : 0f, dt * 4.5f);
            Pose.Swim = 0f;
            Pose.Sprint = 0f;
            Pose.Dive = 0f;
            // Subtle airborne tuck while leaping across stair gaps.
            Pose.Stagger = Mathf.MoveTowards(Pose.Stagger, Grounded ? 0f : 0.28f, dt * 4f);

            UpdateCamera(dt);
        }

        void UpdateLastLedge(Vector3 pos, ShaftLedge supportLedge)
        {
            if (supportLedge == ShaftLedge.Rim && pos.y > -1.2f) { LastLedge = ShaftLedge.Rim; return; }
            if (Mathf.Abs(pos.y - ShaftMap.BellY) < 0.7f && pos.x < -10f) { LastLedge = ShaftLedge.Bell; return; }
            if (Mathf.Abs(pos.y - ShaftMap.RootY) < 1.1f && pos.z > 11f) { LastLedge = ShaftLedge.RootBridge; return; }
            if (Mathf.Abs(pos.y - ShaftMap.ChapelY) < 0.9f && pos.x > 13f) { LastLedge = ShaftLedge.WaxChapel; return; }
            if (Mathf.Abs(pos.y - ShaftMap.DoorY) < 0.7f && pos.z < -11f) { LastLedge = ShaftLedge.SealedDoor; return; }
        }

        void TickFallFade(float dt, float time)
        {
            fallTimer += dt;
            // Continue dropping smoothly while screen fades to black.
            vel.y = Mathf.Max(vel.y - Gravity * dt, -26f);
            Position += new Vector3(vel.x * 0.2f, vel.y, vel.z * 0.2f) * dt;
            Pose.Time = time;
            Pose.Stagger = 0.65f;
            float half = FallFadeDuration * 0.5f;
            if (fallTimer < half)
                FadeAlpha = Mathf.Clamp01(fallTimer / (half * 0.85f));
            else
            {
                if (FadeAlpha >= 0.99f && !WokeOnLedge && fallTimer - dt < half)
                {
                    Position = ShaftMap.WakePoint(LastLedge, out float wakeYaw);
                    if (ShaftMap.TrySupport(Position + Vector3.up * 0.5f, out float fy, out _)) Position.y = fy;
                    Yaw = CameraYaw = wakeYaw;
                    vel = Vector3.zero;
                    Grounded = true;
                    WokeOnLedge = true;
                }
                FadeAlpha = Mathf.Clamp01(1f - (fallTimer - half) / half);
                if (fallTimer >= FallFadeDuration)
                {
                    Falling = false;
                    FadeAlpha = 0f;
                }
            }
        }

        /// <summary>
        /// Computes camera position & angles: pulls back and tips down near any drop edge,
        /// and strictly clips against shaft masonry so the camera never enters a wall.
        /// </summary>
        void UpdateCamera(float dt)
        {
            EdgeFactor = ShaftMap.EdgeDropFactor(Position);
            float ease = dt <= 0f ? 1f : 1f - Mathf.Exp(-dt * 3.2f);
            // Draw back +2.1 m and tip downward +18 deg when nearing a drop into the Shaft!
            cameraPull = Mathf.Lerp(cameraPull, EdgeFactor * 2.15f, ease);
            cameraTip = Mathf.Lerp(cameraTip, EdgeFactor * 18.5f, ease);

            float aimZoom = Mathf.SmoothStep(0f, 1f, Pose.Aim);
            float pitch = Mathf.Clamp(CameraPitch + cameraTip * (1f - aimZoom * 0.7f), -52f, 78f);
            float yaw = CameraYaw;
            float dist = Mathf.Lerp(4.8f + cameraPull, 2.25f, aimZoom);
            float lift = Mathf.Lerp(1.62f + EdgeFactor * 0.55f, 1.56f, aimZoom) - 0.34f * Pose.Crouch * (1f - aimZoom);
            float shoulder = Mathf.Lerp(0.45f, 0.58f, aimZoom);

            Vector3 focus = Position + Vector3.up * lift;
            Frame lookFrame = Frame.At(Vector3.zero, new Vector3(pitch, yaw, 0f));
            Vector3 desired = focus + lookFrame.Direction(new Vector3(shoulder, 0.18f, -dist));
            CameraPosition = ShaftMap.ClipCamera(focus, desired);
            RenderedCameraYaw = yaw;
            RenderedCameraPitch = pitch;
        }

        /// <summary>Slow, contemplative self-playing tour visiting every ledge, jumping every gap and triggering each wonder.</summary>
        Input BuildTourInput(float dt, Input user)
        {
            tourTime += dt;
            var cmd = new Input { CameraYawDelta = user.CameraYawDelta, CameraPitchDelta = user.CameraPitchDelta };
            if (tourIndex >= TourRoute.Length)
            {
                // Smoothly restart the slow tour from the rim.
                Reset();
                Touring = true;
                return cmd;
            }
            TourStop stop = TourRoute[tourIndex];
            Vector3 delta = stop.Target - Position;
            Vector3 flat = new Vector3(delta.x, 0f, delta.z);
            float flatDist = flat.magnitude;

            if (flatDist < 0.75f && Mathf.Abs(delta.y) < 1.6f)
            {
                // Pause and gaze at the view.
                if (stop.RingBell && !tourTolled) { TourShootBell = true; tourTolled = true; }
                if (stop.KnockDoor && !tourKnocked && tourPause > 1.2f) { TourKnock = true; tourKnocked = true; }
                tourPause += dt;
                if (lookIdle > 2.4f)
                {
                    float e = 1f - Mathf.Exp(-dt * 1.4f);
                    CameraYaw = Mathf.LerpAngle(CameraYaw, stop.LookYaw, e);
                    CameraPitch = Mathf.Lerp(CameraPitch, stop.LookPitch, e);
                }
                if (tourPause >= stop.Pause)
                {
                    tourIndex++;
                    tourPause = 0f;
                    tourKnocked = tourTolled = false;
                }
                return cmd;
            }

            // Steer toward the next waypoint along the stair or ledge.
            float wantYaw = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
            if (lookIdle > 2.4f)
            {
                float e = 1f - Mathf.Exp(-dt * 2.0f);
                CameraYaw = Mathf.LerpAngle(CameraYaw, wantYaw, e);
                CameraPitch = Mathf.Lerp(CameraPitch, stop.LookPitch, e);
            }
            // Convert world desired direction into CameraYaw-relative Move vector.
            float rel = (wantYaw - CameraYaw) * Mathf.Deg2Rad;
            float pace = stop.SprintJump ? 1f : 0.78f;
            cmd.Move = new Vector2(Mathf.Sin(rel), Mathf.Cos(rel)) * pace;
            cmd.Run = stop.SprintJump;

            // Detect upcoming broken stair gap and time Space jump cleanly!
            if (Grounded && stop.SprintJump)
            {
                Vector3 ahead = Position + flat.normalized * 0.95f;
                if (!ShaftMap.TrySupport(ahead, out _, out _))
                    cmd.JumpPressed = true;
            }
            return cmd;
        }
    }
}
