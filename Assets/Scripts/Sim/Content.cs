using System.Collections.Generic;

namespace ManagerOnDuty
{
    public enum Role { Cashier, Cook, Prep, Server }
    public enum Room { Front, Kitchen }

    /// <summary>What the manager can do about a distracted employee.</summary>
    public enum Fix { CallOut, ShowHow, HearOut }

    /// <summary>What the manager can do about a customer who asked for the manager.</summary>
    public enum GuestFix { Comp, HoldTheLine, LetVent }

    public class Problem
    {
        public string id, icon, anim, review;
        public Fix fix;
        public Role[] roles;
        public bool pair;            // drags a coworker in too
        public string[] says;
    }

    public class Complaint { public GuestFix fix; public string says; }

    public class DayPlan
    {
        public string name, note;
        public string[] crew;
        public float length;         // seconds the doors are open
        public float guestGap;       // seconds between customers
        public float hold;           // seconds until an unsupervised employee loses focus
        public float[] rushes;       // points in the shift (0..1) when a crowd arrives
        public float complaints;     // chance that a customer wants the manager
    }

    public class Dish { public string id; public int price; }
    public class Perk { public string id, name, text; }

    /// <summary>All the writing and all the tuning numbers. Safe to edit freely.</summary>
    public static class Content
    {
        // Seconds of focused work per order at each step.
        public const float OrderTime = 3.6f, CookTime = 5f, PrepTime = 2.6f;
        public const int CompCost = 12;

        static readonly string[] Four = { "cashier1", "cook1", "prep1", "server1" };
        static readonly string[] Five = { "cashier1", "cashier2", "cook1", "prep1", "server1" };
        static readonly string[] Six = { "cashier1", "cashier2", "cook1", "cook2", "prep1", "server1" };

        public static readonly DayPlan[] Days =
        {
            new DayPlan { name = "Monday", crew = Four, length = 80, guestGap = 9f, hold = 19, rushes = new float[0], complaints = 0,
                note = "Four people, one job each. They will find a way not to do it." },
            new DayPlan { name = "Tuesday", crew = Four, length = 95, guestGap = 8f, hold = 17, rushes = new[] { .55f }, complaints = 0,
                note = "You now have The Look. It straightens up everyone in the room." },
            new DayPlan { name = "Wednesday", crew = Five, length = 105, guestGap = 7.2f, hold = 17, rushes = new[] { .5f }, complaints = .13f,
                note = "Second register is open. Someone will ask for the manager." },
            new DayPlan { name = "Thursday", crew = Six, length = 110, guestGap = 5.6f, hold = 15f, rushes = new[] { .35f, .75f }, complaints = .1f,
                note = "Two cooks now. They have a lot to talk about." },
            new DayPlan { name = "Friday", crew = Six, length = 115, guestGap = 5.1f, hold = 13.5f, rushes = new[] { .3f, .65f }, complaints = .11f,
                note = "Payday. Nobody is thinking about burgers." },
            new DayPlan { name = "Saturday", crew = Six, length = 125, guestGap = 4.9f, hold = 12.5f, rushes = new[] { .2f, .5f, .8f }, complaints = .12f,
                note = "Last one. Then you get a day off." },
        };

        public static readonly Dish[] Dishes =
        {
            new Dish { id = "Burger", price = 12 }, new Dish { id = "Fries", price = 6 }, new Dish { id = "Hotdog", price = 9 },
            new Dish { id = "Salad", price = 10 }, new Dish { id = "Shake", price = 7 },
        };

        static readonly Role[] Everyone = { Role.Cashier, Role.Cook, Role.Prep, Role.Server };

        // {0} is the employee's name. review is what a customer writes if this is what kept them waiting.
        public static readonly Problem[] Problems =
        {
            new Problem { id = "phone", fix = Fix.CallOut, roles = Everyone, icon = "phone", anim = "Phone",
                says = new[] { "Hold on, I'm about to beat my high score.", "My mom just went live. I have to support her.", "It's fine, I'm on airplane mode. Emotionally." },
                review = "{0} was on their phone the whole time." },
            new Problem { id = "chat", fix = Fix.CallOut, roles = new[] { Role.Cashier, Role.Cook, Role.Prep }, pair = true, icon = "chat", anim = "Chat",
                says = new[] { "So I said, that's not even MY raccoon.", "No, listen. LISTEN. So she shows up anyway.", "We're having a meeting. About last night's show." },
                review = "Two employees were mid-gossip. Good gossip, but still." },
            new Problem { id = "nap", fix = Fix.CallOut, roles = Everyone, icon = "sleep", anim = "Sleep",
                says = new[] { "I was blinking. Slowly.", "I'm not asleep. I'm on low power mode." },
                review = "{0} was asleep. Standing up." },
            new Problem { id = "snack", fix = Fix.CallOut, roles = new[] { Role.Cook, Role.Prep, Role.Server }, icon = "snack", anim = "Snack",
                says = new[] { "It's quality control. This is my ninth quality.", "These ones were already broken." },
                review = "Watched {0} eat fries I believe were mine." },
            new Problem { id = "dance", fix = Fix.CallOut, roles = Everyone, icon = "music", anim = "Dance",
                says = new[] { "One more take. The lighting is perfect.", "This trend ends tonight. I don't have time for burgers." },
                review = "{0} was filming a dance. Decent dance." },
            new Problem { id = "story", fix = Fix.CallOut, roles = new[] { Role.Cashier }, icon = "chat", anim = "Chat",
                says = new[] { "Anyway, that's episode one of my podcast.", "So THEN we moved to Ohio. I was six." },
                review = "{0} pitched me a podcast. I wanted fries." },

            new Problem { id = "register", fix = Fix.ShowHow, roles = new[] { Role.Cashier }, icon = "confused", anim = "Confused",
                says = new[] { "The screen says TOTAL. Total what?", "I've rung up 400 fries and it won't stop." },
                review = "Got charged for 400 fries. Took a while to undo." },
            new Problem { id = "coins", fix = Fix.ShowHow, roles = new[] { Role.Cashier }, icon = "confused", anim = "Confused",
                says = new[] { "They paid in nickels. I've lost count six times.", "How many quarters are in a dollar? Ballpark." },
                review = "{0} could not count my change. Neither could I, by the end." },
            new Problem { id = "recipe", fix = Fix.ShowHow, roles = new[] { Role.Cook }, icon = "confused", anim = "Confused",
                says = new[] { "Is medium rare the pink one or the other one?", "Which side of the grill is the hot side?" },
                review = "My order confused the cook. It was a burger." },
            new Problem { id = "build", fix = Fix.ShowHow, roles = new[] { Role.Prep }, icon = "confused", anim = "Confused",
                says = new[] { "Does the bun go on the inside?", "It says no onions. How many is no?" },
                review = "Asked for no onions. {0} needed a minute with that." },
            new Problem { id = "tables", fix = Fix.ShowHow, roles = new[] { Role.Server }, icon = "confused", anim = "Confused",
                says = new[] { "Which one's table three? They're all tables.", "I've been waiting for that plant to order." },
                review = "{0} tried to serve a plant before me." },

            new Problem { id = "breakup", fix = Fix.HearOut, roles = Everyone, icon = "sad", anim = "Sad",
                says = new[] { "My ex just ordered a number four. That was OUR number four.", "They unfollowed my dog." },
                review = "{0} was crying near the food." },
            new Problem { id = "loveyou", fix = Fix.HearOut, roles = new[] { Role.Cashier, Role.Server }, icon = "sad", anim = "Sad",
                says = new[] { "I said 'love you' instead of 'thank you'. I live in the walk-in now.", "They said 'enjoy your day' and I said 'you're welcome'." },
                review = "{0} told me 'love you' and then froze." },
            new Problem { id = "sentback", fix = Fix.HearOut, roles = new[] { Role.Cook, Role.Prep }, icon = "sad", anim = "Sad",
                says = new[] { "They sent it back. Twice. These are onion tears.", "I dropped a nugget and it made me think about my life." },
                review = "I think I made {0} cry. Food was late too." },
            new Problem { id = "lizard", fix = Fix.HearOut, roles = Everyone, icon = "sad", anim = "Sad",
                says = new[] { "Nobody said happy birthday to my lizard.", "I'm nineteen and I've already peaked." },
                review = "{0} needed a hug. I needed lunch." },
        };

        public static readonly string[] FixNames = { "Call it out", "Show them how", "Hear them out" };
        public static readonly string[] GuestFixNames = { "Comp it (-$12)", "Hold the line", "Let them vent" };

        /// <summary>What an employee says back, given what they needed and what the manager tried.</summary>
        public static string[] Reply(Fix needed, Fix tried)
        {
            if (needed == tried)
                return needed == Fix.CallOut ? new[] { "Phone's away. I'm working.", "Yep. Sorry. On it.", "Fair." }
                     : needed == Fix.ShowHow ? new[] { "Ohhh. THAT button.", "That makes so much sense.", "Why did nobody tell me?" }
                     : new[] { "Thanks. I'm okay.", "I needed that.", "You're the best." };
            if (needed == Fix.CallOut) return new[] { tried == Fix.ShowHow ? "Cool. Anyway." : "So I can keep doing this?" };
            if (needed == Fix.ShowHow) return new[] { tried == Fix.CallOut ? "Saying it louder didn't help." : "Thanks. But still, how?" };
            return new[] { tried == Fix.CallOut ? "Wow. Okay." : "I know HOW. I'm just sad." };
        }

        public static readonly string[] CheckIns = { "All good, boss.", "Working!", "I was just about to.", "Hi. Yes. Working." };

        public static readonly Complaint[] Complaints =
        {
            new Complaint { fix = GuestFix.Comp, says = "There is a whole hair in this. A WHOLE one." },
            new Complaint { fix = GuestFix.Comp, says = "I ordered this last Tuesday and it was cold." },
            new Complaint { fix = GuestFix.Comp, says = "I was charged for 400 fries." },
            new Complaint { fix = GuestFix.HoldTheLine, says = "This coupon is from another restaurant. Honor it." },
            new Complaint { fix = GuestFix.HoldTheLine, says = "I want the lunch price. I know it's dinner." },
            new Complaint { fix = GuestFix.HoldTheLine, says = "I will be needing the entire menu for free." },
            new Complaint { fix = GuestFix.LetVent, says = "I've been coming here since before you were born." },
            new Complaint { fix = GuestFix.LetVent, says = "Do you know what kind of day I have had?" },
            new Complaint { fix = GuestFix.LetVent, says = "In my day, a manager wore a tie." },
        };
        public static readonly string[] GuestHappy = { "Finally. Someone competent.", "Well. Thank you.", "Fine. I'll have a burger." };
        public static readonly string[] GuestAngry = { "That is NOT what I asked.", "I'm typing the review right now." };

        static readonly string[][] ReviewText =
        {
            new[] { "Left hungry. Bought gas station sushi.", "I have grown a beard in here.", "Zero stars was not an option." },
            new[] { "I aged.", "Waited so long I made friends.", "My parking meter ran out. So did I." },
            new[] { "Fine. It was fine.", "Food good. Vibes uncertain.", "Lunch became a late lunch." },
            new[] { "Solid. Tiny wait. Great fries.", "Good food, good people, one weird dance.", "I'd come back. I might bring my mom." },
            new[] { "Fast, hot, and nobody cried.", "Whoever runs this place deserves a raise.", "Food came before I finished sitting.", "The manager has a look. It works.", "Would marry this burger." },
        };
        public static string[] Reviews(int stars) => ReviewText[stars - 1];

        public static readonly Perk[] Perks =
        {
            new Perk { id = "shoes", name = "Non-slip shoes", text = "You walk 18% faster." },
            new Perk { id = "basket", name = "Phone basket", text = "The kitchen stays focused 25% longer." },
            new Perk { id = "signs", name = "Laminated signs", text = "The front stays focused 25% longer." },
            new Perk { id = "cams", name = "Security cameras", text = "The room you leave slips 15% slower." },
            new Perk { id = "mints", name = "Free mints", text = "Customers wait 18% longer." },
            new Perk { id = "brew", name = "Cold brew machine", text = "Everyone works 12% faster." },
            new Perk { id = "book", name = "Leadership book", text = "Good talks last 50% longer." },
            new Perk { id = "glare", name = "Practiced glare", text = "The Look recharges 30% faster." },
        };
    }
}
