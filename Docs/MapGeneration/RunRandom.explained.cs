// =====================================================================================================
//  RunRandom.explained.cs  —  EXPLAINED COPY (for reading only)
// =====================================================================================================
//  This is a copy of Assets/Scenes/Scripts/RunRandom.cs with a comment on every part.
//  The code is identical to the real file; only the comments were added.
//
//  It lives in Docs/ (outside Assets/) so Unity does NOT compile it. If it were inside Assets/,
//  Unity would see two classes called RunRandom and refuse to compile. Edit the real file, not this.
// =====================================================================================================
//
//  WHAT THIS FILE IS FOR
//  ---------------------
//  Computers can't make truly random numbers. A "random number generator" (System.Random) is a
//  formula: you give it a starting number, the SEED, and it produces a long list of numbers that
//  look random. The same seed ALWAYS produces the same list.
//
//      new System.Random(4821).Next(100)  ->  always the same number, on every PC, every launch.
//
//  Lazulite picks ONE seed when a new run starts (GameSession.runSeed). Everything random in the
//  run is calculated from it:
//      - the chapter map's shape and node types   (ChapterMap.cs)
//      - small position offsets of map nodes      (MapView.cs)
//      - which event an EVENT node turns out to be (ExploreController.cs)
//      - whether a "chance" choice succeeds        (ExploreController.cs)
//
//  So: same seed = same run. Quitting and reloading can't reroll a bad result, and a tester can
//  say "seed 4821 is broken" and anyone can replay exactly that run.
//
//  WHY NOT ONE GENERATOR FOR EVERYTHING?
//  If the whole run used one shared generator, the numbers would depend on ORDER: visiting node A
//  before node B would shift every later roll. Instead, each roll gets its OWN small generator made
//  from the seed plus "where am I" numbers (chapter, node id, choice index...). Node 5's event is
//  then the same no matter what happened before it.
// =====================================================================================================

// "static class" = a toolbox of functions; you never create a RunRandom object, you just call
// RunRandom.Hash(...), RunRandom.Create(...) and so on from anywhere.
public static class RunRandom
{
    // -------------------------------------------------------------------------------------------------
    //  SALTS
    // -------------------------------------------------------------------------------------------------
    //  A "salt" is an extra fixed number mixed in so that different KINDS of rolls never share numbers.
    //  Without salts, "pick the event in node 3" and "roll the chance in node 3" would be built from the
    //  same inputs and get the same random number, which would link them in weird ways.
    //  The actual values don't matter; they just have to be different from each other.
    //  "const" means the value is fixed when the game is compiled and can never change.

    public const int MapSalt = 11;        // the chapter map's shape and types (GameSession.EnsureMap)
    public const int LayoutSalt = 23;     // the small random offset of each node on screen (MapView)
    public const int EventPickSalt = 37;  // which encounter from encounters.json an EVENT node uses
    public const int ChanceSalt = 41;     // success/fail of a "chance" choice inside an event

    // -------------------------------------------------------------------------------------------------
    //  Create
    // -------------------------------------------------------------------------------------------------
    //  Makes a ready-to-use random number generator from any list of numbers.
    //  "params int[] parts" means you can pass as many numbers as you like:
    //      RunRandom.Create(runSeed, chapter, nodeId, RunRandom.EventPickSalt)
    //  The numbers are squashed into one seed by Hash (below), then handed to C#'s System.Random.
    //  "=>" is short for "return this".
    public static System.Random Create(params int[] parts) => new System.Random(Hash(parts));

    // -------------------------------------------------------------------------------------------------
    //  Hash
    // -------------------------------------------------------------------------------------------------
    //  Mixes several numbers into ONE number, so that:
    //    - the same inputs always give the same output (on every platform and every launch), and
    //    - changing any input even slightly gives a completely different output
    //      (seed 4821 and seed 4822 should give unrelated maps, not nearly identical ones).
    //
    //  This is a standard trick called FNV-1a hashing, plus a few extra "scramble" steps.
    //  You don't need to understand the maths to use it; treat it as a blender for numbers.
    //  (We can't use C#'s built-in string/GetHashCode here because those can change between launches.)
    public static int Hash(params int[] parts)
    {
        // "unchecked" tells C# that numbers are ALLOWED to overflow (wrap around past the maximum).
        // Hashing relies on that wrapping; without "unchecked" C# could throw an error instead.
        unchecked
        {
            // Starting value. 2166136261 is the official FNV-1a starting number ("offset basis").
            // "uint" = unsigned int: a whole number that can't be negative (0 to about 4.29 billion).
            uint h = 2166136261u;

            // Blend in each number, one at a time.
            foreach (int part in parts)
            {
                h ^= (uint)part;   // XOR: flips h's bits wherever the new number has a 1 bit
                h *= 16777619u;    // multiply by the official FNV "prime" to spread those changes out
                h ^= h >> 15;      // shift-and-XOR: pushes the high bits down into the low bits
                h *= 0x2C1B3C6Du;  // multiply by another odd constant to scramble again
                h ^= h >> 12;      // and one more shift-and-XOR
                // After these steps every input bit affects every output bit.
            }

            // "& 0x7FFFFFFF" clears the top (sign) bit so the result is never negative.
            // System.Random accepts negative seeds, but a positive number is easier to read in logs.
            return (int)(h & 0x7FFFFFFF);
        }
    }

    // -------------------------------------------------------------------------------------------------
    //  NewSeed
    // -------------------------------------------------------------------------------------------------
    //  Picks the seed for a brand-new run. GameSession calls this in Awake() when runSeed is still 0.
    //  "new System.Random()" WITHOUT a seed is seeded from the clock, so it's different every time.
    //  Next(1, 1000000000) returns a number from 1 to 999,999,999 (the upper limit is excluded).
    //  We avoid 0 because 0 means "no seed yet" in GameSession, and keep it to 9 digits so it's easy
    //  to read off the map screen and type back into MapView's "Test Seed" field.
    public static int NewSeed() => new System.Random().Next(1, 1000000000);
}
