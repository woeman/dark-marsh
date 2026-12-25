using UnityEngine;
using UnityEngine.InputSystem;

namespace DarkMarsh
{
    /// <summary>Pausing, and watching the game play itself with almost nothing written on the screen.</summary>
    public sealed partial class Hollow
    {
        const float HintTime = 6f, EndTime = 10f, FadeTime = 2f;

        Autopilot pilot;
        bool paused, watching, lowerBow;
        int viewings;
        float hint, ending, veil;

        void SetPaused(bool on)
        {
            paused = on;
            Time.timeScale = on ? 0f : 1f;
            AudioListener.pause = on;
            LockCursor(!on);
            // A bow drawn before the pause is not let go by it.
            lowerBow = true;
        }

        // Both outlive the scene, so they are put back when it goes.
        void OnDisable()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        /// <summary>Starts watching from wherever the hunter is, or hands the hunter back as they stand.</summary>
        void SetWatching(bool on)
        {
            watching = on;
            hint = on ? HintTime : 0f;
            ending = veil = 0f;
            // Whoever takes over starts with the bow down.
            lowerBow = true;
            if (on) NewPilot();
        }

        /// <summary>It hunts the machines the first time, slips past them unseen the next, and so on.</summary>
        void NewPilot() => pilot = new Autopilot(story, machineBody, smallBodies, mournerBody, viewings++ % 2 == 0);

        /// <summary>Keys that work while paused or watching. True while the game stands still.</summary>
        bool Menu()
        {
            Keyboard keys = Keyboard.current;
            Gamepad pad = Gamepad.current;
            Mouse mouse = Mouse.current;
            bool pause = keys != null && keys.escapeKey.wasPressedThisFrame || pad != null && pad.startButton.wasPressedThisFrame;
            bool watch = keys != null && keys.pKey.wasPressedThisFrame || pad != null && pad.selectButton.wasPressedThisFrame;
            if (pause) SetPaused(!paused);
            if (watch)
            {
                if (paused) SetPaused(false);
                SetWatching(!watching);
            }
            if (!paused)
            {
                if (watching && TakesOver(keys, pad, mouse))
                {
                    SetWatching(false);
                    // The click that takes over is not also a shot.
                    mouseReady = false;
                }
                return false;
            }
            if (keys != null && keys.rKey.wasPressedThisFrame) { SetPaused(false); restartHeld = float.NegativeInfinity; Restart(); }
            else if (mouse != null && mouse.leftButton.wasPressedThisFrame) { SetPaused(false); mouseReady = false; }
            // The key that ended the pause has done its work, so this frame does nothing else.
            return true;
        }

        /// <summary>Moving or shooting takes the hunter back. Looking round does not.</summary>
        static bool TakesOver(Keyboard keys, Gamepad pad, Mouse mouse)
        {
            if (keys != null && (keys.wKey.wasPressedThisFrame || keys.aKey.wasPressedThisFrame || keys.sKey.wasPressedThisFrame || keys.dKey.wasPressedThisFrame || keys.upArrowKey.wasPressedThisFrame || keys.downArrowKey.wasPressedThisFrame
                || keys.leftArrowKey.wasPressedThisFrame || keys.rightArrowKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame || keys.cKey.wasPressedThisFrame)) return true;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame) return true;
            return pad != null && (pad.leftStick.ReadValue().sqrMagnitude > 0.1f || pad.rightTrigger.isPressed || pad.rightStickButton.wasPressedThisFrame);
        }

        /// <summary>Lets the autopilot press the buttons.</summary>
        void Steer(float dt, bool looking, out Vector3 wish, out bool run)
        {
            pilot.Tick(dt, motion, archery, view.transform.position, looking, ref yaw, ref pitch);
            wish = pilot.Wish;
            run = pilot.Run;
            sneaking = pilot.Sneak;
            // It turns to the King by itself, so the camera has nothing to add.
            lookIdle = 0f;
            if (blackout <= 0f && pilot.Dive != motion.Diving) motion.ToggleDive();
        }

        /// <summary>After the ending it holds the view for a while, fades out and plays again the other way.</summary>
        void TickWatching(float dt)
        {
            hint = Mathf.Max(0f, hint - dt);
            if (story.Finished) ending += dt;
            veil = Mathf.MoveTowards(veil, ending > EndTime ? 1f : 0f, dt / FadeTime);
            if (veil < 1f) return;
            ending = 0f;
            Restart();
        }

        void DrawVeil(float alpha)
        {
            GUI.color = new Color(0f, 0f, 0f, Mathf.Clamp01(alpha));
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        void DrawLine(string text, float y, int size, float alpha)
        {
            float unit = Screen.height / 1080f;
            style.fontSize = Mathf.RoundToInt(size * unit);
            style.normal.textColor = new Color(0.92f, 0.9f, 0.84f, alpha);
            GUI.Label(new Rect(0f, y * unit, Screen.width, 90f * unit), text, style);
        }

        /// <summary>One line that says how to take over, and then only the marsh.</summary>
        void DrawWatching()
        {
            if (blackout > 0f) DrawVeil(2.6f - Mathf.Abs(blackout - 1.2f) * 2f);
            if (veil > 0f) DrawVeil(veil);
            if (hint > 0f) DrawLine("Move to take over", 960f, 24, Mathf.Clamp01(hint) * 0.7f);
        }

        void DrawPause()
        {
            DrawVeil(0.6f);
            DrawLine("Paused", 400f, 54, 1f);
            DrawLine("Esc   carry on", 510f, 28, 0.85f);
            DrawLine(watching ? "P   play it yourself" : "P   watch it play itself", 560f, 28, 0.85f);
            DrawLine("R   start again", 610f, 28, 0.85f);
        }
    }
}
