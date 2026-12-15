using System;

// Run data that GameSession keeps and saves: the party's heroes, buffs that last a number of
// stages, and the fight an event has started.

// One hero in the party. Attack comes from characters.json; HP, SP and max HP change during a run.
[Serializable]
public class HeroState
{
    public string id;
    public int hp, maxHp, sp, maxSp;
}

// A bonus that lasts a number of stages (map stops), e.g. "Raven +30% ATK (2 stages)".
//   heroId: empty = the whole party
//   stat:   "atk" (% damage), "skill" (% special damage), "def" (% less damage taken),
//           or "gold" (amount is paid when the buff ends: "+40 Gold next stage")
[Serializable]
public class RunBuff
{
    public string heroId;
    public string stat;
    public float amount;
    public int stagesLeft;
    public bool armed; // false until the stop that gave it is finished, so that stop doesn't count

    // e.g. "Raven: +30% damage (2 stages)", shown in event results and the Party/Bag panel.
    public string Describe()
    {
        string who = string.IsNullOrEmpty(heroId) ? "Party" : GameData.HeroName(heroId);
        string stages = stagesLeft == 1 ? "1 stage" : stagesLeft + " stages";
        return stat switch
        {
            "atk" => $"{who}: +{amount:0}% damage ({stages})",
            "skill" => $"{who}: +{amount:0}% special damage ({stages})",
            "def" => $"{who}: -{amount:0}% damage taken ({stages})",
            "gold" => $"+{amount:0} Gold after the next stop",
            _ => $"{who}: {stat} {amount:0} ({stages})",
        };
    }
}

// A fight started by an event choice. The battle reads it; after a win the event shows its result.
[Serializable]
public class EventFight
{
    public string encounterId;
    public int choiceIndex;
    public string[] enemyIds;
    public float enemyHpPercent = 100f; // the enemies start with this much of their HP
    public string shieldHeroId;         // this hero starts the fight with a shield...
    public int shieldAmount;            // ...that absorbs this much damage
    public bool won;
}
