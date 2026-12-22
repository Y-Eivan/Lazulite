using System;

// How many enemies a map Fight node has, which ones, and how much stronger enemies get per chapter.
// The numbers are in enemies.json (mapFightEnemies, groupChances, scaling).
public static class EnemyBalance
{
    // Extra HP and attack in percent: 0 in chapter 1, then e.g. 10, 15, 20... It's the total for that chapter.
    public static float BonusPercent(EnemyFile file, int chapter)
    {
        if (chapter <= 1 || file?.scaling == null) return 0f;
        return file.scaling.afterFirstBoss + file.scaling.perChapter * (chapter - 2);
    }

    // An enemy's HP or attack in a chapter. A chapter boss has its own stats for its own chapter, so it
    // only gets the bonus when it returns in a later one.
    public static int Scale(int value, EnemyFile file, EnemyDef enemy, int chapter)
    {
        bool ownChapter = enemy != null && enemy.isBoss && enemy.chapter > 0 && enemy.chapter >= chapter;
        float bonus = ownChapter ? 0f : BonusPercent(file, chapter);
        return (int)Math.Round(value * (100.0 + bonus) / 100.0, MidpointRounding.AwayFromZero);
    }

    // 1 to 3. stage counts from 1; a chapter ends with a Rest and the boss, so its last fight stage is
    // two before stagesPerChapter.
    public static int GroupSize(EnemyFile file, int chapter, int stage, int stagesPerChapter, Random random)
    {
        GroupChance chance = ChanceFor(file, chapter);
        double roll = random.NextDouble();
        if (chance?.firstStage == null || chance.lastStage == null) return 1;

        int lastFightStage = Math.Max(2, stagesPerChapter - 2);
        double along = Math.Clamp((stage - 1) / (double)(lastFightStage - 1), 0.0, 1.0);
        int sizes = Math.Min(chance.firstStage.Length, chance.lastStage.Length);
        var weights = new double[sizes];
        double total = 0.0;
        for (int i = 0; i < sizes; i++)
        {
            weights[i] = Math.Max(0.0, chance.firstStage[i] + (chance.lastStage[i] - chance.firstStage[i]) * along);
            total += weights[i];
        }

        roll *= total;
        for (int i = 0; i < sizes; i++)
        {
            if (roll < weights[i]) return i + 1;
            roll -= weights[i];
        }
        return 1;
    }

    // The enemy ids of a map Fight node. Empty when enemies.json lists none.
    public static string[] PickGroup(EnemyFile file, int chapter, int stage, int stagesPerChapter, Random random)
    {
        string[] pool = file?.mapFightEnemies;
        if (pool == null || pool.Length == 0) return Array.Empty<string>();
        var group = new string[GroupSize(file, chapter, stage, stagesPerChapter, random)];
        for (int i = 0; i < group.Length; i++) group[i] = pool[random.Next(pool.Length)];
        return group;
    }

    // The entry for this chapter, or the closest earlier one.
    static GroupChance ChanceFor(EnemyFile file, int chapter)
    {
        GroupChance best = null;
        foreach (GroupChance chance in file?.groupChances ?? Array.Empty<GroupChance>())
            if (chance != null && chance.chapter <= Math.Max(1, chapter) && (best == null || chance.chapter > best.chapter))
                best = chance;
        return best;
    }
}
