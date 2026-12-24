using System;
using UnityEngine;

namespace ManagerOnDuty
{
    public enum Hair { Bun, Long, Ponytail, Bob, Curly, Short, Spiky, Buzz, Bald, Karen }

    [Serializable]
    public class Look
    {
        public Hair hair;
        public Color hairColor, skin, shirt;
        public bool glasses, beard;

        public Look() { }
        public Look(Hair hair, string hairColor, string skin, string shirt = "#fff1d6", bool glasses = false, bool beard = false)
        { this.hair = hair; this.hairColor = Ui.Hex(hairColor); this.skin = Ui.Hex(skin); this.shirt = Ui.Hex(shirt); this.glasses = glasses; this.beard = beard; }
        public Look Copy() => (Look)MemberwiseClone();
    }

    [Serializable]
    public class CrewMember
    {
        [HideInInspector] public string id;
        public string name;
        public Look look;
    }

    /// <summary>The personal stuff. Select Assets/Resources/GameConfig in Unity and edit it in the Inspector.</summary>
    [CreateAssetMenu(menuName = "Manager on Duty/Game Config")]
    public class GameConfig : ScriptableObject
    {
        [Tooltip("Leave blank and she types it on the title screen.")]
        public string managerName = "";
        public string restaurantName = "Lucky's";
        public Look manager = new Look(Hair.Bun, "#4a2a1e", "#e8b48c", "#ffc22e");

        [Tooltip("Swap in real coworkers' names. 10 letters or fewer looks best.")]
        public CrewMember[] crew =
        {
            new CrewMember { id = "cashier1", name = "Kyle", look = new Look(Hair.Spiky, "#c9822f", "#f0c3a0") },
            new CrewMember { id = "cashier2", name = "Mia", look = new Look(Hair.Bob, "#b03a48", "#f3cba8") },
            new CrewMember { id = "cook1", name = "Dave", look = new Look(Hair.Bald, "#5a3322", "#c98f66", "#fffaf0", false, true) },
            new CrewMember { id = "cook2", name = "Gus", look = new Look(Hair.Curly, "#2b2024", "#a56c46", "#fffaf0", true) },
            new CrewMember { id = "prep1", name = "Tasha", look = new Look(Hair.Ponytail, "#221a24", "#8f5a3c", "#fffaf0") },
            new CrewMember { id = "server1", name = "Brayden", look = new Look(Hair.Short, "#6b4226", "#f3cba8") },
        };

        [TextArea(3, 8), Tooltip("Shown when she survives the whole week.")]
        public string endingNote = "Everyone got fed, nothing burned down, and most of the phones stayed in pockets. That was all you.";

        public CrewMember Find(string id)
        {
            foreach (var c in crew) if (c.id == id) return c;
            return new CrewMember { id = id, name = id, look = new Look(Hair.Short, "#4a2a1e", "#e8b48c") };
        }

        public static GameConfig Load()
        {
            var c = Resources.Load<GameConfig>("GameConfig");
            return c ? Instantiate(c) : CreateInstance<GameConfig>();
        }
    }
}
