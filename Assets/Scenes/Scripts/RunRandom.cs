// Seeded randomness for a run. One run seed (GameSession.runSeed) drives the chapter map, the event
// picked in each node and every chance roll, so the same seed always plays out the same way and
// reloading cannot reroll a result. Each use mixes the seed with its own numbers (chapter, node,
// choice...) so the results don't depend on the order things happened in.
public static class RunRandom
{
    // Salts that keep each kind of roll independent of the others.
    public const int MapSalt = 11;
    public const int LayoutSalt = 23;
    public const int EventPickSalt = 37;
    public const int ChanceSalt = 41;
    public const int RewardSalt = 53; // "X or Y" item rewards in events
    public const int LootItemSalt = 61; // the Loot node's random item
    public const int ShopSalt = 67;     // a Shop node's stock
    public const int MapFightSalt = 71; // which enemies a map Fight node has
    public const int MerchantSalt = 73; // whether a Shop node has the real Antley instead of a robot

    public static System.Random Create(params int[] parts) => new System.Random(Hash(parts));

    // Stable mix of the parts into one non-negative int (same answer on every platform and launch).
    public static int Hash(params int[] parts)
    {
        unchecked
        {
            uint h = 2166136261u;
            foreach (int part in parts)
            {
                h ^= (uint)part;
                h *= 16777619u;
                h ^= h >> 15;
                h *= 0x2C1B3C6Du;
                h ^= h >> 12;
            }
            return (int)(h & 0x7FFFFFFF);
        }
    }

    // A fresh seed for a new run, 1 to 999,999,999 so it is easy to read out and type back in.
    public static int NewSeed() => new System.Random().Next(1, 1000000000);
}
