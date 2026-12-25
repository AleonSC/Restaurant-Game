using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ManagerOnDuty
{
    /// <summary>The scene at the walk-in, seen through her eyes: light round the door, a look at everyone not noticing, and in she goes.</summary>
    public partial class Adventure
    {
        const float EyeHeight = 1.17f;

        bool steered, inside, act;                      // the scene is flying the camera; we're in her head; the player pressed something
        Vector3 eye, gaze; float gazeView, headYaw, headPitch, headSpeed, headRate, freedom, stride, near;
        Vector2 turned;                                 // how far the player has turned her head from where the scene points it
        Transform clipboard, hand; float clipboardUp, grab, swing;

        IEnumerator SeeTheLight()
        {
            phase = Phase.Scene; skip = act = false; hud.Cinema(true); hud.Marker = null; hud.Prompt(null);
            var fridge = diner.Fridge; var her = diner.Manager; var door = WalkIn.Door; diner.ManagerTaken = true; near = cam.nearClipPlane;
            Employee Nearest(Room r) => shift.crew.Where(e => e.room == r).OrderBy(e => Pt.Dist(e.pos, Floor.WalkIn)).First(); Employee cook = Nearest(Room.Kitchen), front = Nearest(Room.Front);
            var line = shift.guests.Where(g => g.state == GuestState.Queue).ToList(); if (line.Count == 0) line = shift.guests.Where(g => g.pos.y < 800).Take(1).ToList();
            Vector3 at = her.transform.position, spot = Models.At(Floor.WalkIn); eye = spot + Vector3.up * EyeHeight; float facing = Yaw(door - eye);

            // Down from the ceiling, over her shoulder, and in.
            her.Hold("Clipboard"); her.Play("Clipboard"); her.Feel(Mood.Flat); steered = true;
            Vector3 high = cam.transform.position, behind = eye + new Vector3(.62f, .5f, -1.7f); float view = cam.fieldOfView; var shoulder = Quaternion.LookRotation(door - Vector3.up * .1f - behind); var was = high + cam.transform.forward * 25;
            yield return Over(1.5f, t => { float k = Ease(t); her.Stand(Vector3.Lerp(at, spot, Mathf.Clamp01(t * 1.6f)), facing); camAt = Vector3.Lerp(high, behind, k); camTurn = Quaternion.LookRotation(Vector3.Lerp(was, door - Vector3.up * .1f, Ease(Mathf.Clamp01(t * 1.7f))) - camAt); camView = Mathf.Lerp(view, 48, k * k); });
            her.Play("Confused", true, .3f); hud.Caption(Her, Forest.Wonder); yield return Wait(1.3f);
            var straight = Quaternion.LookRotation(door - eye); cam.nearClipPlane = .04f;
            yield return Over(.75f, t => { float k = Ease(t); camAt = Vector3.Lerp(behind, eye, k); camTurn = Quaternion.Slerp(shoulder, straight, k); camView = Mathf.Lerp(48, 66, k); if (t > .5f) diner.HideManager(); });
            steered = false; inside = true; headYaw = facing; headPitch = Pitch(door - eye); turned = Vector2.zero; stride = grab = clipboardUp = 0; Look(door, 66); Hands();
            front.pos = new Pt(985, 462); front.path.Clear();        // while nobody's looking: the server has wandered over to the kitchen doorway
            yield return Wait(1.7f);

            // Somebody else must have noticed.
            hud.Caption(Her, Forest.Anyone); Look(Face(cook), 40); yield return Wait(1.7f);
            if (line.Count > 0) { Look(line.Aggregate(Vector3.zero, (sum, g) => sum + Face(g)) * (1f / line.Count), 28); yield return Wait(1.5f); }
            Look(Face(front), 42); yield return Wait(.8f); hud.Caption(front.name, Forest.NotReally); yield return Wait(1.5f);
            hud.Caption(null, ""); Look(door, 58, 3.4f); yield return Wait(1.2f);

            yield return Ask(Forest.OpenIt);
            Vector3 close = eye + (new Vector3(door.x, eye.y, door.z) - eye) * .3f + Vector3.left * .12f, from = eye; Look(door, 60);
            yield return Over(.9f, t => { eye = Vector3.Lerp(from, close, Ease(t)); stride = Mathf.Sin(t * Mathf.PI); grab = Ease(Mathf.Clamp01(t * 1.5f - .5f)); }, .42f);
            Sound("creak"); yield return Over(1.4f, t => { fridge.Open = Ease(t); grab = 1 - Ease(Mathf.Clamp01(t * 2.6f - 1.1f)); if (t > .4f) { eye = Vector3.Lerp(close, from, Ease((t - .4f) / .6f) * .55f); gazeView = 70; } });      // ...and a step back
            yield return Wait(.4f); hud.Caption(Her, Forest.Reveal); yield return Wait(1.8f);
            Look(Face(cook), 44, 4); yield return Wait(.6f); hud.Caption(Her, Forest.Shrug); yield return Wait(1.1f);
            hud.Caption(null, ""); Look(door, 70, 3.4f); yield return Wait(.8f);

            yield return Ask(Forest.GoIn);
            hud.Caption(Her, Forest.Break); from = eye; var through = new Vector3(door.x, EyeHeight - .06f, door.z + .22f); Look(door + Vector3.forward, 70); yield return Wait(.5f); Sound("portal");
            yield return Over(1.9f, t =>
            {
                float k = t * t * (1.6f - .6f * t); eye = Vector3.Lerp(from, through, k); stride = Mathf.Clamp01(t * 5); gazeView = 70 + 30 * k; clipboardUp = Mathf.Min(clipboardUp, 1 - t);
                hud.Flash(new Color(.88f, .78f, 1, Mathf.Clamp01(t * 3.2f - 2.2f)), 0);
            }, .46f);
            hud.Flash(new Color(.88f, .78f, 1, 1), 0); hud.Caption(null, ""); yield return null;
            LeaveHerHead(); onLeft?.Invoke(shift); EnterForest(); Fight(0, null); yield return Arrive();
        }

        Vector3 Face(Walker w) => diner.HeadOf(w) + Vector3.down * .6f;

        /// <summary>The same as Over, with a footstep every so often.</summary>
        IEnumerator Over(float seconds, System.Action<float> each, float step) { float next = .15f; return Over(seconds, t => { each(t); if (t * seconds >= next && t < 1) { next += step; Sound("step"); } }); }
        void Sound(string name) { if (!skip) sfx.Play(name); }

        /// <summary>Waits for the player, who can look around in the meantime.</summary>
        IEnumerator Ask(string what)
        {
            act = false; freedom = 60; hud.Prompt((Gamepad.current != null ? "A   " : "E   ") + what); while (!act && !skip) yield return null;
            freedom = 0; hud.Prompt(null); Sound("tap");
        }

        // ---- her head ----

        /// <summary>Degrees round from the walk-in's wall. Counted so that turning to the dining room and back always goes past the kitchen.</summary>
        static float Yaw(Vector3 way) { float a = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg; return a > 90 ? a - 360 : a; }
        static float Pitch(Vector3 way) => -Mathf.Atan2(way.y, Mathf.Sqrt(way.x * way.x + way.z * way.z)) * Mathf.Rad2Deg;

        void Look(Vector3 at, float view, float speed = 5) { gaze = at; gazeView = view; headSpeed = speed; headRate = 0; }

        void ReadHead(float dt)
        {
            var move = Vector2.zero; if (Mouse.current != null) move += Mouse.current.delta.ReadValue() * .11f; if (Gamepad.current != null) move += Gamepad.current.rightStick.ReadValue() * (110 * dt);
            if (freedom > 0) turned = new Vector2(Mathf.Clamp(turned.x + move.x, -freedom * 1.6f, freedom), Mathf.Clamp(turned.y + move.y, -freedom * .4f, freedom * .4f)); else turned *= Mathf.Exp(-6 * dt);
        }

        void SeeThroughHerEyes()
        {
            float dt = Time.unscaledDeltaTime, t = Time.time; headRate = Mathf.MoveTowards(headRate, headSpeed, headSpeed * 3 * dt); float k = 1 - Mathf.Exp(-headRate * dt), was = headYaw;
            headYaw = Mathf.Lerp(headYaw, Yaw(gaze - eye), k); headPitch = Mathf.Lerp(headPitch, Pitch(gaze - eye), k); camView = Mathf.Lerp(camView, gazeView, k);
            camAt = eye + Vector3.up * (Mathf.Sin(t * 1.7f) * .006f + Mathf.Abs(Mathf.Sin(t * 6.8f)) * .035f * stride);
            camTurn = Quaternion.Euler(headPitch - turned.y + Mathf.Sin(t * 1.1f) * .35f, headYaw + turned.x + Mathf.Sin(t * .8f) * .4f, Mathf.Sin(t * 6.8f) * .7f * stride);
            swing = Mathf.Lerp(swing, dt > 0 ? Mathf.Clamp((headYaw - was) / dt, -160, 160) : 0, 1 - Mathf.Exp(-8 * dt));
            clipboardUp = Mathf.MoveTowards(clipboardUp, phase == Phase.Scene && freedom >= 0 ? 1 : 0, dt * 1.6f);
            clipboard.position = camAt + camTurn * new Vector3(-.36f - swing * .0008f, -.36f - .4f * (1 - Ease(clipboardUp)) + Mathf.Sin(t * 1.7f) * .006f + Mathf.Sin(t * 13.6f) * .008f * stride, .74f); clipboard.rotation = camTurn * Quaternion.Euler(0, 192, 0);
            var shoulderAt = camAt + camTurn * new Vector3(.3f, -.5f, .02f); var palm = Vector3.Lerp(camAt + camTurn * new Vector3(.34f, -.62f, .4f), diner.Fridge.Handle, grab);
            hand.gameObject.SetActive(grab > .001f); hand.position = palm; hand.rotation = Quaternion.LookRotation(palm - shoulderAt) * Quaternion.Euler(0, 180, 0);
        }

        /// <summary>Her sleeves, her skin, her clipboard.</summary>
        void Hands()
        {
            if (!clipboard) { clipboard = Models.Item("HandClipboard", transform, .82f, "Forest").transform; hand = Models.Item("HandReach", transform, 1, "Forest").transform; }
            var skin = new System.Collections.Generic.Dictionary<string, Color> { ["Skin"] = config.manager.skin };
            foreach (var part in new[] { clipboard, hand }) { part.gameObject.SetActive(true); foreach (var r in part.GetComponentsInChildren<Renderer>(true)) Models.Tint(r, skin); }
        }

        void LeaveHerHead()
        {
            if (inside || steered) cam.nearClipPlane = near; inside = steered = false; freedom = 0;
            if (clipboard) { clipboard.gameObject.SetActive(false); hand.gameObject.SetActive(false); }
        }
    }
}
