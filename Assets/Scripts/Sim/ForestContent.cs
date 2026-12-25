namespace ManagerOnDuty
{
    public enum FoeKind { Regular, Critic, Complainer, Chief }
    public enum Blow { Club, Throw, Charge, Slam, Volley }

    /// <summary>How an attack plays out: warning, hit, then a pause where the goblin is open.</summary>
    public class BlowPlan { public float wind, strike, rest, hurt, reach; }

    public class FoePlan { public float hp, speed, size; public int gold; public string[] says; }

    public class Wave { public string name, hint; public FoeKind[] foes; public float gap; public int crowd; }

    /// <summary>All the writing and tuning numbers for the forest. Safe to edit freely.</summary>
    public static class Forest
    {
        /// <summary>Light starts leaking out of the walk-in on this day (0 = Monday), this far through the shift (0..1).</summary>
        public const int PortalDay = 1; public const float PortalAt = .32f;

        // The elf
        public const float Health = 100, Speed = 255, DrawnSpeed = .5f, GuardSpeed = .4f;
        public const float DrawTime = .7f, NockTime = .22f, WeakestDraw = .3f;                          // from Archery Duel
        public const float ArrowSpeed = 980, ArrowLeast = 12, ArrowMost = 40, DizzyBonus = 1.5f;
        public const float BlinkFar = 185, BlinkTime = .16f, BlinkWait = 2.2f;                           // from Wizard Duel
        public const float GuardTime = 1.1f, GuardWait = 3.4f, GuardPerfect = .37f, GuardBend = 72;      // also Wizard Duel: raised just in time, it sends things back
        public const float LookTime = 3, LookWait = 18, TreatHeals = 25;
        public const float ThrowSpeed = 330;

        public static BlowPlan Of(Blow b) => Blows[(int)b];
        static readonly BlowPlan[] Blows =
        {
            new BlowPlan { wind = .6f, strike = .22f, rest = .9f, hurt = 12, reach = 82 },     // Club
            new BlowPlan { wind = .7f, strike = .2f, rest = 1.4f, hurt = 10, reach = 360 },     // Throw
            new BlowPlan { wind = .85f, strike = .7f, rest = 1.1f, hurt = 20, reach = 420 },   // Charge
            new BlowPlan { wind = 1f, strike = .3f, rest = 1.3f, hurt = 24, reach = 145 },     // Slam
            new BlowPlan { wind = .8f, strike = .3f, rest = 1.2f, hurt = 10, reach = 460 },     // Volley
        };

        public static FoePlan Of(FoeKind k) => Foes[(int)k];
        static readonly FoePlan[] Foes =
        {
            new FoePlan { hp = 40, speed = 150, size = .95f, gold = 4, says = new[] { "Is this the line?", "We've been waiting since the Bronze Age.", "Do you validate parking?", "I had a reservation." } },
            new FoePlan { hp = 30, speed = 120, size = .85f, gold = 5, says = new[] { "One star!", "The ambience is TREES.", "I have a blog.", "Presentation: poor." } },
            new FoePlan { hp = 95, speed = 115, size = 1.05f, gold = 9, says = new[] { "MANAGER!", "I know who OWNS this forest.", "I want your name AND your tree." } },
            new FoePlan { hp = 1120, speed = 110, size = 1.7f, gold = 60, says = new[] { "I'm Gary. Regional Goblin.", "Let's circle back to HITTING YOU.", "This is a performance review." } },
        };

        const FoeKind R = FoeKind.Regular, C = FoeKind.Critic, M = FoeKind.Complainer;
        public static readonly Wave[] Waves =
        {
            new Wave { name = "Walk-ins", hint = "Hold to draw the bow. Let go to shoot.", foes = new[] { R, R, R, R, R }, gap = 1.5f, crowd = 3 },
            new Wave { name = "Food critics", hint = "Raise the clipboard just in time to send tomatoes back.", foes = new[] { C, R, R, C, R, C, R, R }, gap = 1.1f, crowd = 4 },
            new Wave { name = "They want the manager", hint = "When one charges, raise the clipboard or blink aside.", foes = new[] { M, R, C, R, M, R, C, M, R }, gap = 1.1f, crowd = 5 },
            new Wave { name = "Upper management", hint = "He has complaints. You know how to handle complaints.", foes = new[] { FoeKind.Chief, R, R, C, R, M, R, C }, gap = 4, crowd = 3 },
        };

        public const string ChiefName = "Gary", ChiefRole = "regional goblin";
        public static readonly Complaint[] Complaints =
        {
            new Complaint { fix = GuestFix.Comp, says = "There is an arrow in my hat. This was my GOOD hat." },
            new Complaint { fix = GuestFix.Comp, says = "My soup had an eyeball in it. I ordered it without." },
            new Complaint { fix = GuestFix.HoldTheLine, says = "This coupon is for one free castle. It expired in 1402." },
            new Complaint { fix = GuestFix.HoldTheLine, says = "I want the goblin discount. It is one hundred percent." },
            new Complaint { fix = GuestFix.LetVent, says = "Nobody ever asks the goblin how the GOBLIN is doing." },
            new Complaint { fix = GuestFix.LetVent, says = "Do you know how hard it is to find a cave with parking?" },
        };
        public static readonly string[] ChiefHappy = { "Oh. That's... very reasonable.", "I feel heard. I'm dizzy.", "Nobody's ever been this professional." };
        public static readonly string[] ChiefAngry = { "I'll be speaking to the FOREST about this.", "WRONG. Boys!", "That is not how we do it in Cave Four." };

        /// <summary>What goblins write after losing.</summary>
        public static readonly Review[] Reviews =
        {
            new Review { stars = 5, text = "Slain by a woman with a clipboard. Five stars." },
            new Review { stars = 5, text = "Arrow arrived fast and still warm." },
            new Review { stars = 1, text = "Asked for the manager. GOT the manager." },
            new Review { stars = 4, text = "Would be defeated here again." },
            new Review { stars = 2, text = "No parking. Also I was shot." },
            new Review { stars = 5, text = "She looked at me. I've quit goblining." },
            new Review { stars = 3, text = "Decent forest. Aggressive staff." },
            new Review { stars = 1, text = "They were out of fries. It's a forest." },
            new Review { stars = 5, text = "Best customer service I've been hit with." },
            new Review { stars = 4, text = "Lovely ears on the manager. Bad for my hat." },
            new Review { stars = 2, text = "Threw a tomato. Got it back. No receipt." },
            new Review { stars = 5, text = "I came for a fight and left with a goal plan." },
            new Review { stars = 3, text = "Fell over. Floor was clean though." },
        };
        public static readonly Review ChiefReview = new Review { stars = 5, text = "Finally, someone competent. Promoted." };

        /// <summary>The same perks as the diner, in the words of someone who has seen a goblin. They work in both places.</summary>
        public static readonly Perk[] Gear =
        {
            new Perk { id = "shoes", name = "Sure-Footed Boots", text = "18% faster. Still non-slip." },
            new Perk { id = "basket", name = "Phone-proof Mail", text = "Hits hurt less. Kitchen focuses 25% longer." },
            new Perk { id = "signs", name = "Laminated Shield", text = "Block for longer. Front focuses 25% longer." },
            new Perk { id = "cams", name = "All-Seeing Orb", text = "Blink sooner. Other room slips 15% slower." },
            new Perk { id = "mints", name = "Elven Mints", text = "18% more health. Guests wait 18% longer." },
            new Perk { id = "brew", name = "Potion of Cold Brew", text = "Everyone's hands move 12% faster." },
            new Perk { id = "book", name = "Tome of Leadership", text = "Dizzy spells and good talks last 50% longer." },
            new Perk { id = "glare", name = "Gaze of the Ancients", text = "The Look recharges 30% faster." },
        };

        // The way in and out
        public const string Glow = "Something's glowing in the walk-in", Wonder = "Is the walk-in supposed to do that?", Anyone = "Is anybody else seeing this?", NotReally = "Mm-hm.";
        public const string OpenIt = "Open it", Reveal = "That is not up to code.", Shrug = "Nobody? Okay.", GoIn = "Walk in anyway", Break = "I'm taking my ten.";
        public const string Landed = "This is not the walk-in.", Changed = "This had better be a paid break.";
        public const string AfterNote = "You're back. Nobody has mentioned the ears.";
        public static readonly string[] Fainted = { "The goblins are already typing.", "Gary is filling in an incident report.", "Even elves get a break." };
    }
}
