using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace ManagerOnDuty
{
    public enum Mood { Happy, Flat, Sad, Angry, Asleep }

    /// <summary>One person on screen. Shows and hides parts of Person.fbx (or Elf.fbx), and blends between its animations.</summary>
    public class Character : MonoBehaviour
    {
        static readonly string[] Faces = { "Eyes_Open", "Eyes_Closed", "Brows_Calm", "Brows_Angry", "Brows_Sad", "Mouth_Smile", "Mouth_Flat", "Mouth_Sad", "Mouth_Open", "Tears" };
        static readonly string[] AllProps = { "Prop_Phone", "Prop_Scroll", "Prop_Clipboard", "Prop_Tray", "Prop_Snack", "Prop_Spatula", "Prop_Club", "Prop_Tomato" };

        readonly Dictionary<string, Renderer> parts = new Dictionary<string, Renderer>();
        PlayableGraph graph; AnimationMixerPlayable mixer;
        int slot; float blend = 1, fade = .16f; string model, playing, prop; Mood? mood;
        readonly bool[] loops = { true, true };

        public static Character Create(Transform parent, string name, string model = "Person")
        {
            var c = Models.Spawn(model, parent).AddComponent<Character>();
            c.name = name; c.model = model; c.Build();
            return c;
        }

        void Build()
        {
            foreach (var r in GetComponentsInChildren<Renderer>(true)) { parts[r.name] = r; r.enabled = false; }
            Show("Body", true); Show("HeadMesh", true);
            var animator = GetComponentInChildren<Animator>();
            if (!animator) animator = (transform.childCount > 0 ? transform.GetChild(0).gameObject : gameObject).AddComponent<Animator>();
            animator.applyRootMotion = false; animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            graph = PlayableGraph.Create(name); graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            mixer = AnimationMixerPlayable.Create(graph, 2);
            AnimationPlayableOutput.Create(graph, "Pose", animator).SetSourcePlayable(mixer);
            graph.Play();
            Feel(Mood.Happy); Play("Idle");
        }

        void OnDestroy() { if (graph.IsValid()) graph.Destroy(); }

        public void Show(string part, bool on) { if (parts.TryGetValue(part, out var r)) r.enabled = on; }

        public void Dress(Look look, Color pants, params string[] outfit)
        {
            foreach (var p in parts) if (p.Key.StartsWith("Hair_") || p.Key.StartsWith("Hat_") || p.Key.StartsWith("Apron_")) p.Value.enabled = false;
            Show("Hair_" + look.hair, true); Show("Glasses", look.glasses); Show("Beard", look.beard); Show("Blush", true);
            foreach (var o in outfit) Show(o, true);
            var colours = new Dictionary<string, Color> { ["Skin"] = look.skin, ["Hair"] = look.hairColor, ["Top"] = look.shirt, ["Pants"] = pants };
            foreach (var r in parts.Values) Models.Tint(r, colours);
        }

        /// <summary>Her, on the other side of the walk-in: same hair colour, skin and glasses.</summary>
        public void DressAsElf(Look look)
        {
            foreach (var p in new[] { "Hair_Elf", "Circlet", "Cape", "Quiver", "Bow", "BowString", "Clipboard_Belt", "Blush" }) Show(p, true);
            Show("Glasses", look.glasses);
            var colours = new Dictionary<string, Color> { ["Skin"] = look.skin, ["Hair"] = look.hairColor };
            foreach (var r in parts.Values) Models.Tint(r, colours);
        }

        public void DressAsGoblin(Look look, params string[] extras)
        {
            Dress(look, Ui.Hex("#5c4a3a"), "Ears_Goblin", "Nose_Goblin", "Tusks", "Outfit_Goblin"); foreach (var e in extras) Show(e, true);
            var blush = new Dictionary<string, Color> { ["Blush"] = look.skin * .78f };
            foreach (var r in parts.Values) Models.Tint(r, blush);
        }

        public void Hold(string what)
        {
            if (prop == what) return;
            prop = what;
            foreach (var p in AllProps) Show(p, p == "Prop_" + what);
        }

        public void Feel(Mood m)
        {
            if (mood == m) return;
            mood = m;
            foreach (var f in Faces) Show(f, false);
            Show(m == Mood.Asleep || m == Mood.Sad ? "Eyes_Closed" : "Eyes_Open", true);
            Show(m == Mood.Angry ? "Brows_Angry" : m == Mood.Sad ? "Brows_Sad" : "Brows_Calm", true);
            Show(m == Mood.Happy ? "Mouth_Smile" : m == Mood.Angry ? "Mouth_Open" : m == Mood.Sad ? "Mouth_Sad" : "Mouth_Flat", true);
            Show("Tears", m == Mood.Sad);
        }

        /// <summary>Changes animation. loop = false plays it once and holds the last frame.</summary>
        public void Play(string anim, bool loop = true, float fade = .16f, float speed = 1)
        {
            if (playing == anim) return;
            var clip = Models.Clip(anim, model); if (!clip) return;
            playing = anim; int next = 1 - slot; this.fade = fade; loops[next] = loop;
            var old = mixer.GetInput(next);
            if (old.IsValid()) { mixer.DisconnectInput(next); old.Destroy(); }
            var play = AnimationClipPlayable.Create(graph, clip); play.SetSpeed(speed); graph.Connect(play, 0, mixer, next);
            slot = next; blend = mixer.GetInput(1 - slot).IsValid() ? 0 : 1;
            Weigh();
        }

        /// <summary>Holds an animation part-way through, such as a half-drawn bow.</summary>
        public void Scrub(string anim, float amount)
        {
            Play(anim, false, .1f, 0); if (playing != anim) return;
            var p = mixer.GetInput(slot); p.SetTime(((AnimationClipPlayable)p).GetAnimationClip().length * Mathf.Clamp(amount, 0, .99f));
        }

        void Weigh() { mixer.SetInputWeight(slot, blend); mixer.SetInputWeight(1 - slot, 1 - blend); }

        void Update()
        {
            if (blend < 1) { blend = Mathf.Min(1, blend + Time.deltaTime / fade); Weigh(); }
            for (int i = 0; i < 2; i++)        // loop by hand, so import settings don't matter
            {
                var p = mixer.GetInput(i); if (!p.IsValid()) continue;
                float length = ((AnimationClipPlayable)p).GetAnimationClip().length; double t = p.GetTime();
                if (length > 0 && t >= length) p.SetTime(loops[i] ? t % length : length - .001f);
            }
        }

        /// <summary>Stand anywhere, turning towards yaw (0 = away from the camera, 180 = facing it).</summary>
        public void Stand(Vector3 at, float yaw, bool snap = false)
        {
            transform.position = at; var turn = Quaternion.Euler(0, yaw, 0);
            transform.rotation = snap ? turn : Quaternion.Slerp(transform.rotation, turn, 1 - Mathf.Exp(-18 * Time.deltaTime));
        }

        /// <summary>Stand at a floor position, turning smoothly towards the way this person is going.</summary>
        public void Follow(Walker w, bool snap = false)
        {
            var to = Models.At(w.pos); var step = to - transform.position; transform.position = to;
            float yaw = w.facing == Facing.Down ? 180 : w.facing == Facing.Left ? 270 : w.facing == Facing.Right ? 90 : 0;
            if (w.moving && step.sqrMagnitude > 1e-6f) yaw = Mathf.Atan2(step.x, step.z) * Mathf.Rad2Deg;
            var turn = Quaternion.Euler(0, yaw, 0);
            transform.rotation = snap ? turn : Quaternion.Slerp(transform.rotation, turn, 1 - Mathf.Exp(-14 * Time.deltaTime));
        }
    }
}
