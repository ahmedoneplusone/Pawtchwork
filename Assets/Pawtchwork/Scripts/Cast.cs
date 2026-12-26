using UnityEngine;

namespace Pawtchwork
{
    public enum MouthStyle { Cat = 0, Smirk = 2, Frown = 3, Tiny = 4, Grin = 5, Slack = 6 }
    public enum Teeth { None = 0, Fangs = 1, Snaggle = 2, Buck = 3 }
    public enum FaceMark { None = 0, Moustache = 1, ChinSpot = 2 }

    public enum ToyKind { None, Teddy, NightLight, Cushion, Blanket, Book, Mouse, Doughnut, Sock, Bunny, Slipper, Fish, Rock, YarnBall, Scarf, BigFish }

    // the moves a cat can make while it has nothing better to do
    public enum Act
    {
        None,
        // signature moves (one per cat)
        TailChase, PupilPop, Groom, Huff, Startle, BowFix, Chatter, Yawn, Pounce, Knead, HeadSnap, LipLick, Stare, Stretch,
        // everyday moves
        EarFlick, HeadTilt, Peek, NodOff, Tremble, RollTry, TailLash, Sigh, ToeWiggle, Sniff, Bobble, SlowBlink, TailBite,
        Grin, Wonder, SideEye, TailThump, Jiggle, HideEyes, Uncross, ToyPlay,
        // reactions to what is next to the cat
        Nuzzle, Puff, BatYarn, Bask,
        // answers to the player: "no!" (head shake) when it will not go there, dizzy after too much spinning
        No, Dizzy,
        // one more funny idle move per cat (CatView.ExtraIdle says who does which)
        PawWave, BellyDrum, AirBike, Sneeze, EarWiggle, Blep, Hiccup, FlyWatch,
        BackScratch, SleepBubble, AirSwat, BellyRub, Stargaze, Boop, Wink,
        // Pudding tucks her nose into her scarf
        ScarfTuck,
        // put down on the quilt: a turn about on the spot, a few kneads, then the flop
        Settle
    }

    public enum ToyPower { None, Light, Yarn }

    // phones with little memory get a lighter game: small moves only, no twinkles
    public static class Perf
    {
        public static bool Lite => SystemInfo.systemMemorySize > 0 && SystemInfo.systemMemorySize < 3500;
    }

    public enum SleepStyle { Plain, TongueOut, Tight, PawChin, Frown, Twitchy, Straight, Mumble, BigBelly, DreamRun, PawNose, OneEye, Drool, HalfOpen, Sprawl }
    public enum CarryStyle { Plain, Thrilled, Rigid, Offended, Limp, Scream, HatTip, Chatter, Sag, Wriggle, Sparkle, Snap, Hopeful, Elsewhere, Drape }

    // One member of the cast. A name always goes with the same coat, so the coat index picks the character:
    // its face, the shape of its head and body, how it moves, sleeps and reacts, and its favourite toy.
    public sealed class Persona
    {
        public string name, line;

        // ---- face (numbers for the face rig in PawCatShade.hlsl)
        public float eyeGap = 0.158f, eyeY = 0.03f, eyeSize = 1f, eyeTall = 1f, eyeLeft = 1f;   // eyeLeft: left eye relative size
        public float pupil = 1f, slit = 0f, sparkle = 0f;
        public Vector2 restL, restR;                    // where the pupils rest (-1..1): crossed, wall-eyed...
        public float lid = 0f, lidTilt = 0f, lowerLid = 0f;
        public float brow = 0f, browSlope = 0f;
        public bool lashes, whites;                     // whites: draw the white of the eye even if the coat does not
        public MouthStyle mouth = MouthStyle.Cat;
        public Teeth teeth = Teeth.None;
        public float tongue = 0f;                       // how far the tongue hangs out at rest
        public float tongueSide = 0f;                   // and how far off to one side it hangs (a goofy blep)
        public bool dancer;                             // grooves all the time; asleep, he dances on in his dreams, slower
        public FaceMark mark = FaceMark.None;
        public float faceScale = 1f, blush = 1f;

        // ---- shape
        public float cheeks = 1f, earLen = 1f, earSpread = 1f, whiskers = 1f;
        public bool earBentL, tuft, chestSpot;
        public float chonk = 1f, fluff = 1f, tailFat = 1f;

        // ---- behaviour
        public Act signature = Act.None;
        public Act[] acts = { Act.EarFlick, Act.Sigh };
        public SleepStyle sleep = SleepStyle.Plain;
        public CarryStyle carry = CarryStyle.Plain;
        public bool wander;                             // each eye drifts on its own
        public bool asyncBlink;                         // blinks one eye, then the other
        public bool jumpy;                              // jumps when a neighbour does something sudden
        public float pace = 1f;                         // how often it does things (bigger = busier)
        public ToyKind toy = ToyKind.None;
        public float snore = 1f;                // pitch of this cat's own snore (lower = deeper)

        public HeadShape Head => new HeadShape { cheeks = cheeks, earLen = earLen, earSpread = earSpread, bentL = earBentL, tuft = tuft };
    }

    public static class Cast
    {
        static Cast() { CatModels.Fit(All); }

        public static readonly Persona[] All =
        {
            // 0 Mochi, marmalade tabby: the mascot. One brain cell, on loan.
            new Persona { name = "Mochi", line = "one brain cell, on loan",
                eyeGap = 0.188f, eyeY = 0.034f, eyeSize = 1.22f, sparkle = 1f, restL = new Vector2(-0.3f, 0.12f), restR = new Vector2(0.34f, -0.06f),
                tongue = 1f, tongueSide = 0.55f, blush = 1.25f, chonk = 1.05f, wander = true, pace = 1.15f,
                signature = Act.TailChase, acts = new[] { Act.Bobble, Act.Wonder, Act.EarFlick }, sleep = SleepStyle.TongueOut, carry = CarryStyle.Thrilled, snore = 1.08f,
                toy = ToyKind.Teddy },
            // 1 Biscuit, black: scared of the dark. Only his eyes show.
            new Persona { name = "Biscuit", line = "scared of the dark",
                eyeGap = 0.172f, eyeSize = 1.36f, pupil = 0.8f, slit = 0.5f, sparkle = 0.5f, earLen = 1.3f, earSpread = 1.08f, chestSpot = true, blush = 0.5f,
                signature = Act.PupilPop, acts = new[] { Act.SlowBlink, Act.HideEyes, Act.EarFlick }, sleep = SleepStyle.Tight, carry = CarryStyle.Rigid,
                jumpy = true, toy = ToyKind.NightLight },
            // 2 Pepper, calico: the prettiest, and knows it.
            new Persona { name = "Pepper", line = "the prettiest, and knows it",
                eyeSize = 1.06f, eyeTall = 0.94f, lid = 0.36f, lidTilt = 0.28f, lashes = true, mouth = MouthStyle.Smirk, cheeks = 1.04f, fluff = 1.12f,
                signature = Act.Groom, acts = new[] { Act.SideEye, Act.TailLash, Act.SlowBlink }, sleep = SleepStyle.PawChin, carry = CarryStyle.Offended,
                pace = 0.85f, toy = ToyKind.Cushion },
            // 3 Sesame, smoky grey: has never once been pleased.
            new Persona { name = "Sesame", line = "has never once been pleased",
                eyeSize = 0.96f, lid = 0.3f, lidTilt = 0.4f, lowerLid = 0.12f, brow = 1f, browSlope = 0.45f, mouth = MouthStyle.Frown, blush = 0.25f, earSpread = 1.12f,
                signature = Act.Huff, acts = new[] { Act.TailThump, Act.EarFlick, Act.SideEye }, sleep = SleepStyle.Frown, carry = CarryStyle.Limp, snore = 0.86f,
                pace = 0.75f, toy = ToyKind.None },
            // 4 Bean, silver tabby: startled by toast.
            new Persona { name = "Bean", line = "startled by toast",
                eyeSize = 1.2f, pupil = 0.58f, whites = true, lidTilt = -0.22f, brow = 0.85f, browSlope = -0.42f, earLen = 1.15f,
                signature = Act.Startle, acts = new[] { Act.Peek, Act.Tremble, Act.HideEyes }, sleep = SleepStyle.Twitchy, carry = CarryStyle.Scream, snore = 1.15f,
                jumpy = true, pace = 1.2f, toy = ToyKind.Blanket },
            // 5 Miso, tuxedo: a gentleman. Naps on a schedule.
            new Persona { name = "Miso", line = "a gentleman, naps on schedule",
                eyeSize = 0.92f, eyeTall = 0.82f, lid = 0.18f, mark = FaceMark.Moustache,
                signature = Act.BowFix, acts = new[] { Act.NodOff, Act.SlowBlink, Act.Sigh }, sleep = SleepStyle.Straight, carry = CarryStyle.HatTip,
                pace = 0.8f, toy = ToyKind.Book },
            // 6 Juniper, Siamese: cross-eyed, and has a lot to say.
            new Persona { name = "Juniper", line = "says it all with her face",
                eyeSize = 1.12f, restL = new Vector2(0.62f, -0.05f), restR = new Vector2(-0.62f, -0.05f), earLen = 1.28f, whiskers = 1.4f,
                signature = Act.Chatter, acts = new[] { Act.HeadTilt, Act.Uncross, Act.EarFlick }, sleep = SleepStyle.Mumble, carry = CarryStyle.Chatter,
                pace = 1.15f, toy = ToyKind.Mouse },
            // 7 Plum, blue-grey: round, and committed to it. A small face in the middle of a big head.
            new Persona { name = "Plum", line = "round, and committed to it",
                faceScale = 0.7f, cheeks = 1.12f, earLen = 0.72f, lid = 0.24f, chonk = 1.26f, tailFat = 1.2f, fluff = 1.12f, whiskers = 0.85f,
                signature = Act.Yawn, acts = new[] { Act.Jiggle, Act.RollTry, Act.Sigh }, sleep = SleepStyle.BigBelly, carry = CarryStyle.Sag, snore = 0.8f,
                pace = 0.7f, toy = ToyKind.Doughnut },
            // 8 Waffle, brown tabby: the dancer. Grooves all day, and all night in his sleep (slower).
            new Persona { name = "Waffle", line = "dances all day. and all night, in his sleep.",
                eyeSize = 1.06f, slit = 0.85f, brow = 0.6f, browSlope = 0.26f, earLen = 1.1f, dancer = true,
                signature = Act.Pounce, acts = new[] { Act.TailLash, Act.EarFlick, Act.Peek }, sleep = SleepStyle.Plain, carry = CarryStyle.Wriggle,
                pace = 1.25f, toy = ToyKind.Sock },
            // 9 Tofu, snow: the baby. Kneads everything.
            new Persona { name = "Tofu", line = "the baby. kneads everything",
                eyeGap = 0.172f, eyeY = 0.012f, eyeSize = 1.34f, pupil = 1.15f, sparkle = 1.6f, mouth = MouthStyle.Tiny, blush = 1.7f, earLen = 0.82f, tuft = true, chonk = 0.96f,
                signature = Act.Knead, acts = new[] { Act.Wonder, Act.ToeWiggle, Act.HeadTilt }, sleep = SleepStyle.PawNose, carry = CarryStyle.Sparkle, snore = 1.28f,
                toy = ToyKind.Bunny },
            // 10 Toffee, tortie: chaos in a fur coat.
            new Persona { name = "Toffee", line = "chaos in a fur coat",
                eyeSize = 1.16f, eyeLeft = 0.68f, whites = true, restL = new Vector2(0.1f, 0.2f), restR = new Vector2(-0.18f, -0.1f), brow = 0.5f, browSlope = 0.3f,
                mouth = MouthStyle.Grin, teeth = Teeth.Snaggle, earBentL = true,
                signature = Act.HeadSnap, acts = new[] { Act.TailBite, Act.Grin, Act.TailLash }, sleep = SleepStyle.OneEye, carry = CarryStyle.Snap,
                pace = 1.3f, toy = ToyKind.Slipper },
            // 11 Nutmeg, ginger and white: thinks about dinner. Only dinner.
            new Persona { name = "Nutmeg", line = "thinks only about dinner",
                eyeSize = 1.08f, cheeks = 1.09f, mark = FaceMark.ChinSpot, blush = 1.3f, chonk = 1.14f,
                signature = Act.LipLick, acts = new[] { Act.Sniff, Act.Jiggle, Act.Sigh }, sleep = SleepStyle.Drool, carry = CarryStyle.Hopeful,
                toy = ToyKind.Fish },
            // 12 Muffin, cinnamon spots: sees things. Possibly ghosts.
            new Persona { name = "Muffin", line = "sees things. maybe ghosts",
                eyeGap = 0.18f, eyeSize = 1.2f, pupil = 0.8f, whites = true, restL = new Vector2(-0.62f, 0.16f), restR = new Vector2(0.62f, -0.2f),
                mouth = MouthStyle.Slack, teeth = Teeth.Buck, wander = true, asyncBlink = true,
                signature = Act.Stare, acts = new[] { Act.Bobble, Act.SlowBlink, Act.HeadTilt }, sleep = SleepStyle.HalfOpen, carry = CarryStyle.Elsewhere,
                pace = 0.9f, toy = ToyKind.Rock },
            // 13 Noodle, grey with white socks: longer than expected.
            new Persona { name = "Noodle", line = "longer than expected",
                eyeTall = 0.78f, lid = 0.42f, whiskers = 1.45f, tailFat = 0.84f, chonk = 0.88f, earLen = 1.05f,
                signature = Act.Stretch, acts = new[] { Act.ToeWiggle, Act.Sigh, Act.SlowBlink }, sleep = SleepStyle.Sprawl, carry = CarryStyle.Drape, snore = 0.92f,
                pace = 0.75f, toy = ToyKind.None },
            // 14 Pudding, lilac cream: always a little bit chilly. Never takes her scarf off.
            new Persona { name = "Pudding", line = "always a little bit chilly",
                eyeGap = 0.17f, eyeSize = 1.16f, eyeTall = 1.04f, sparkle = 0.9f, lashes = true, restL = new Vector2(0.05f, -0.12f), restR = new Vector2(0.05f, -0.12f),
                blush = 1.6f, cheeks = 1.06f, fluff = 1.15f, earLen = 0.9f, whiskers = 0.9f,
                signature = Act.ScarfTuck, acts = new[] { Act.SlowBlink, Act.Tremble, Act.Sigh }, sleep = SleepStyle.PawChin, carry = CarryStyle.Drape, snore = 1.12f,
                pace = 0.9f, toy = ToyKind.None },
        };

        // the cast member who always wears a scarf
        public const int ScarfCoat = 14;

        public static Persona Of(int coat)
        {
            int n = All.Length;
            return All[((coat % n) + n) % n];
        }

        public static string ToyName(ToyKind k)
        {
            switch (k)
            {
                case ToyKind.Teddy: return "Teddy";
                case ToyKind.NightLight: return "Night-light";
                case ToyKind.Cushion: return "Heart";
                case ToyKind.Blanket: return "Cloud";
                case ToyKind.Book: return "Carrot";
                case ToyKind.Mouse: return "Mouse";
                case ToyKind.Doughnut: return "Doughnut";
                case ToyKind.Sock: return "Sock";
                case ToyKind.Bunny: return "Bunny";
                case ToyKind.Slipper: return "Whale";
                case ToyKind.Fish: return "Fish";
                case ToyKind.Rock: return "Star";
                case ToyKind.YarnBall: return "Yarn";
                case ToyKind.Scarf: return "Scarf";
                case ToyKind.BigFish: return "Fish";
                default: return "";
            }
        }
    }

    // One act on the board at a time: the scheduler all cats share, so the big moves take turns.
    public static class CatStage
    {
        static float _busyUntil;
        static Act _last;
        public static CatView Performer;        // who is doing a big move right now (others may glance over)
        public static float PerformerSince;
        public static bool Sudden;              // the current big move is a sudden one (jumpy cats flinch)

        public static bool Claim(CatView cat, Act a, float duration)
        {
            if (Time.time < _busyUntil || a == _last) return false;
            _busyUntil = Time.time + duration + Random.Range(0.8f, 2.2f) * (SaveData.Calm ? 2.5f : 1f);
            _last = a;
            Performer = cat;
            PerformerSince = Time.time;
            Sudden = a == Act.HeadSnap || a == Act.Pounce || a == Act.Huff || a == Act.Startle;
            return true;
        }

        public static void Reset() { _busyUntil = Time.time + 2.5f; _last = Act.None; Performer = null; }
    }
}
