using System.Collections.Generic;
using UnityEngine;

namespace ManagerOnDuty
{
    /// <summary>Hands out copies of the Blender models, tinted as needed.</summary>
    public static class Models
    {
        static readonly Dictionary<string, Material> tints = new Dictionary<string, Material>();
        static readonly Dictionary<string, Dictionary<string, AnimationClip>> clips = new Dictionary<string, Dictionary<string, AnimationClip>>();
        static readonly Dictionary<string, GameObject> sets = new Dictionary<string, GameObject>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { tints.Clear(); clips.Clear(); sets.Clear(); }

        /// <summary>Floor plan point to world position. The floor is 16 x 12 metres, centred on the origin.</summary>
        public static Vector3 At(float x, float y, float height = 0) =>
            new Vector3((x - Floor.W / 2) / Floor.UnitsPerMetre, height, (Floor.H / 2 - y) / Floor.UnitsPerMetre);
        public static Vector3 At(Pt p, float height = 0) => At(p.x, p.y, height);
        public static Pt FromWorld(Vector3 w) => new Pt(w.x * Floor.UnitsPerMetre + Floor.W / 2, Floor.H / 2 - w.z * Floor.UnitsPerMetre);

        /// <summary>The model goes inside an empty parent, because imported models carry their own rotation.</summary>
        public static GameObject Spawn(string model, Transform parent)
        {
            var holder = new GameObject(model); holder.transform.SetParent(parent, false);
            var prefab = Resources.Load<GameObject>("Models/" + model);
            if (prefab) Object.Instantiate(prefab, holder.transform, false);
            else Debug.LogError($"Missing model Assets/Resources/Models/{model}.fbx");
            return holder;
        }

        /// <summary>One item from Food.fbx (a dish, a Ticket, the floor Ring) or from Forest.fbx. Its front faces the camera.</summary>
        public static GameObject Item(string name, Transform parent, float scale = 1, string set = "Food")
        {
            var holder = new GameObject(name); holder.transform.SetParent(parent, false);
            holder.transform.localRotation = Quaternion.Euler(0, 180, 0); holder.transform.localScale = Vector3.one * scale;
            if (!sets.TryGetValue(set, out var all) || !all) sets[set] = all = Resources.Load<GameObject>("Models/" + set);
            var part = all ? all.transform.Find(name) : null;
            if (part) Object.Instantiate(part.gameObject, holder.transform, false);
            return holder;
        }

        public static AnimationClip Clip(string name, string model = "Person")
        {
            if (!clips.TryGetValue(model, out var set))
            {
                clips[model] = set = new Dictionary<string, AnimationClip>();
                foreach (var c in Resources.LoadAll<AnimationClip>("Models/" + model))
                    if (!c.name.StartsWith("__")) set[c.name.Substring(c.name.LastIndexOf('|') + 1)] = c;      // "Rig|Walk" -> "Walk"
            }
            return set.TryGetValue(name, out var clip) ? clip : null;
        }

        /// <summary>Recolours something that glows.</summary>
        public static void Light(Renderer r, Color colour)
        {
            string key = "glow#" + ColorUtility.ToHtmlStringRGB(colour);
            if (!tints.TryGetValue(key, out var m) || !m)
            {
                tints[key] = m = new Material(r.sharedMaterial) { name = key, color = colour };
                m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", colour * 1.6f);
            }
            r.sharedMaterial = m;
        }

        /// <summary>Recolours the named materials on a character. Same colours share one material.</summary>
        public static void Tint(Renderer r, IReadOnlyDictionary<string, Color> colours)
        {
            var mats = r.sharedMaterials; bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                if (!mats[i]) continue;
                string part = mats[i].name.Split('#')[0];
                if (!colours.TryGetValue(part, out var colour)) continue;
                string key = part + "#" + ColorUtility.ToHtmlStringRGB(colour);
                if (!tints.TryGetValue(key, out var m) || !m) tints[key] = m = new Material(mats[i]) { name = key, color = colour };
                mats[i] = m; changed = true;
            }
            if (changed) r.sharedMaterials = mats;
        }
    }
}
