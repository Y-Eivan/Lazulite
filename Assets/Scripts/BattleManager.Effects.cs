using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Effects that last a number of turns (from items and run buffs) and what every item does.
//
// A "turn" is one round: one party member acts, then the enemy acts. Effects count down at the end
// of each round. When an effect protects against the enemy (shield, less damage taken) the round it
// was used in counts as its first turn, since the enemy still attacks that round. When it helps the
// user act (more damage, lifesteal) or stops them acting, it starts counting from the next round,
// because using the item already took this round's action.
public enum StatusType
{
    DamageUp,        // value: % more damage dealt (on the enemy too: War Potion)
    SkillDamageUp,   // value: % more special damage
    DamageTakenDown, // value: % less damage taken
    Invulnerable,    // takes no damage
    Immobile,        // can't act
    Charging,        // can't act; when it ends, the next attack deals value % more (Stone Sword)
    Recovering,      // can't act; when it ends, heals value % of max HP (Medkit)
    NextAttackBonus, // the next attack or special deals value % more
    NextAttackStun,  // the next attack stuns the target for value turns
    NextAttackBleed, // the next attack makes the target bleed value % of max HP for value2 turns
    Stunned,         // skips its turn
    Bleed,           // loses value % of max HP at the end of each round
    Lifesteal,       // heals value % of the damage it deals
    Deflect,         // value % chance (value2 % against bosses) to send the damage back
    Undead,          // goes down when it ends, unless the fight was won first (Necro Potion)
    Shield,          // absorbs value damage
}

public class StatusEffect
{
    public StatusType type;
    public int turnsLeft; // -1 = until used up or the fight ends
    public float value, value2;
}

public partial class BattleManager
{
    const int Forever = -1;
    readonly Dictionary<Unit, List<StatusEffect>> statuses = new();

    // ---- Status bookkeeping ----

    List<StatusEffect> StatusesOf(Unit unit)
    {
        if (!statuses.TryGetValue(unit, out var list))
        {
            list = new List<StatusEffect>();
            statuses[unit] = list;
        }
        return list;
    }

    void AddStatus(Unit unit, StatusType type, int turns, float value, float value2 = 0f, bool countsThisRound = true)
    {
        if (unit == null) return;
        int left = turns < 0 ? Forever : Mathf.Max(1, countsThisRound ? turns : turns + 1);
        StatusesOf(unit).Add(new StatusEffect { type = type, turnsLeft = left, value = value, value2 = value2 });
    }

    StatusEffect FindStatus(Unit unit, StatusType type)
    {
        if (unit == null || !statuses.TryGetValue(unit, out var list)) return null;
        foreach (StatusEffect status in list)
            if (status.type == type) return status;
        return null;
    }

    bool HasStatus(Unit unit, StatusType type) => FindStatus(unit, type) != null;

    float StatusTotal(Unit unit, StatusType type)
    {
        if (unit == null || !statuses.TryGetValue(unit, out var list)) return 0f;
        float total = 0f;
        foreach (StatusEffect status in list)
            if (status.type == type) total += status.value;
        return total;
    }

    void RemoveStatus(Unit unit, StatusType type)
    {
        if (unit != null && statuses.TryGetValue(unit, out var list))
            list.RemoveAll(status => status.type == type);
    }

    void ClearStatuses() => statuses.Clear();

    // Downed, charging, recovering or otherwise unable to move.
    bool CanAct(Unit unit) => unit != null && !unit.isDowned &&
        !HasStatus(unit, StatusType.Immobile) && !HasStatus(unit, StatusType.Charging) &&
        !HasStatus(unit, StatusType.Recovering);

    int FindFirstReadyMemberIndex()
    {
        if (partyMembers == null) return -1;
        for (int i = 0; i < partyMembers.Count; i++)
            if (CanAct(partyMembers[i])) return i;
        return -1;
    }

    Unit FirstDownedMember()
    {
        if (partyMembers == null) return null;
        foreach (Unit member in partyMembers)
            if (member != null && member.isDowned) return member;
        return null;
    }

    void Popup(Unit unit, ComicEffectType type, string text)
    {
        if (comicVfx != null && unit != null) comicVfx.ShowComicPopup(unit.transform, type, text);
    }

    // Everyone alive can't move (charging, Medkit...): the party skips its action this round.
    IEnumerator SkipPlayerTurn()
    {
        actionInProgress = true;
        if (uiController != null) uiController.DisableMenu();
        Debug.Log("No party member can act this turn.");
        yield return new WaitForSeconds(0.6f);
        EndPlayerTurn();
    }

    // ---- Damage ----

    // Damage a party member deals, after damage buffs. A "next attack" bonus is used up here.
    int ModifyOutgoingDamage(Unit attacker, int damage, bool special)
    {
        float percent = StatusTotal(attacker, StatusType.DamageUp);
        if (special) percent += StatusTotal(attacker, StatusType.SkillDamageUp);
        float bonus = StatusTotal(attacker, StatusType.NextAttackBonus);
        if (bonus > 0f)
        {
            percent += bonus;
            RemoveStatus(attacker, StatusType.NextAttackBonus);
        }
        return Mathf.Max(0, Mathf.RoundToInt(damage * (1f + percent / 100f)));
    }

    // After a party member hits the enemy: stun, bleed and lifesteal.
    void ApplyOnHitEffects(Unit attacker, Unit target, int damage, bool targetDefeated)
    {
        StatusEffect stun = FindStatus(attacker, StatusType.NextAttackStun);
        if (stun != null)
        {
            RemoveStatus(attacker, StatusType.NextAttackStun);
            if (!targetDefeated)
            {
                AddStatus(target, StatusType.Stunned, Mathf.Max(1, Mathf.RoundToInt(stun.value)), 0f);
                Debug.Log($"{target.unitName} is stunned!");
            }
        }

        StatusEffect bleed = FindStatus(attacker, StatusType.NextAttackBleed);
        if (bleed != null)
        {
            RemoveStatus(attacker, StatusType.NextAttackBleed);
            if (!targetDefeated)
            {
                AddStatus(target, StatusType.Bleed, Mathf.Max(1, Mathf.RoundToInt(bleed.value2)), bleed.value);
                Debug.Log($"{target.unitName} is bleeding!");
            }
        }

        float lifesteal = StatusTotal(attacker, StatusType.Lifesteal);
        if (lifesteal > 0f && damage > 0 && !attacker.isDowned)
        {
            int heal = Mathf.Max(1, Mathf.RoundToInt(damage * lifesteal / 100f));
            attacker.Heal(heal);
            attacker.GetComponent<UnitVisuals>()?.UpdateVisuals();
            Popup(attacker, ComicEffectType.Heal, $"+{heal} HP");
        }
    }

    enum IncomingHit { Hit, Blocked, Deflected }

    // Damage the enemy is about to deal to a party member, after its buffs and the target's
    // protection. Deflected: the returned damage goes back to the enemy instead.
    int ModifyIncomingDamage(Unit target, int damage, out IncomingHit hit)
    {
        hit = IncomingHit.Hit;
        if (HasStatus(target, StatusType.Invulnerable))
        {
            hit = IncomingHit.Blocked;
            return 0;
        }

        float up = StatusTotal(bossUnit, StatusType.DamageUp);
        float down = Mathf.Clamp(StatusTotal(target, StatusType.DamageTakenDown), 0f, 90f);
        damage = Mathf.Max(0, Mathf.RoundToInt(damage * (1f + up / 100f) * (1f - down / 100f)));

        StatusEffect deflect = FindStatus(target, StatusType.Deflect);
        if (deflect != null)
        {
            float chance = enemyIsBoss ? deflect.value2 : deflect.value;
            if (Random.value * 100f < chance)
            {
                hit = IncomingHit.Deflected;
                return damage;
            }
        }

        StatusEffect shield = FindStatus(target, StatusType.Shield);
        if (shield != null && damage > 0)
        {
            int absorbed = Mathf.Min(damage, Mathf.RoundToInt(shield.value));
            shield.value -= absorbed;
            damage -= absorbed;
            if (shield.value <= 0f) RemoveStatus(target, StatusType.Shield);
            if (damage <= 0) hit = IncomingHit.Blocked;
        }
        return damage;
    }

    // ---- End of round: bleeding, then every effect counts down ----

    IEnumerator EndOfRound()
    {
        bool showed = false;

        foreach (Unit unit in new List<Unit>(statuses.Keys))
        {
            if (unit == null || unit.isDowned) continue;
            float bleedPercent = StatusTotal(unit, StatusType.Bleed);
            if (bleedPercent <= 0f) continue;

            int damage = Mathf.Max(1, Mathf.RoundToInt(unit.maxHp * bleedPercent / 100f));
            bool downed = unit.TakeDamage(damage);
            Popup(unit, ComicEffectType.BossHit, $"-{damage} BLEED");
            showed = true;
            if (unit == bossUnit)
            {
                UpdateBossHP();
                if (downed)
                {
                    if (bossAnimator != null) bossAnimator.PlayDie();
                    CheckBattleOutcome(true);
                    yield break;
                }
            }
            else unit.GetComponent<UnitVisuals>()?.UpdateVisuals();
        }

        var expired = new List<(Unit unit, StatusEffect status)>();
        foreach (var entry in statuses)
        {
            foreach (StatusEffect status in entry.Value)
            {
                if (status.turnsLeft <= 0) continue;
                status.turnsLeft--;
                if (status.turnsLeft == 0) expired.Add((entry.Key, status));
            }
            entry.Value.RemoveAll(status => status.turnsLeft == 0);
        }

        foreach (var (unit, status) in expired)
        {
            if (unit == null) continue;
            switch (status.type)
            {
                case StatusType.Charging:
                    if (unit.isDowned) break;
                    AddStatus(unit, StatusType.NextAttackBonus, Forever, status.value);
                    Popup(unit, ComicEffectType.Buff, "CHARGED!");
                    showed = true;
                    break;
                case StatusType.Recovering:
                    if (unit.isDowned) break;
                    int heal = Mathf.Max(1, Mathf.RoundToInt(unit.maxHp * status.value / 100f));
                    unit.Heal(heal);
                    Popup(unit, ComicEffectType.Heal, $"+{heal} HP");
                    if (sfxController != null) sfxController.PlayHeal();
                    showed = true;
                    break;
                case StatusType.Undead:
                    if (unit.isDowned) break;
                    unit.currentHp = 0;
                    unit.isDowned = true;
                    statuses.Remove(unit);
                    Popup(unit, ComicEffectType.Downed, "UNDEAD");
                    if (sfxController != null) sfxController.PlayDowned();
                    showed = true;
                    break;
            }
            unit.GetComponent<UnitVisuals>()?.UpdateVisuals();
        }

        if (showed) yield return new WaitForSeconds(0.6f);
    }

    // ---- Items ----

    // Uses an item from the bag (items.json). The item takes the active character's action.
    IEnumerator UseBagItem(Item item, ItemDef def)
    {
        Unit user = partyMembers[activeMemberIndex];
        Unit target = user;
        if (def.forDowned)
        {
            target = FirstDownedMember();
            if (target == null)
            {
                Debug.Log($"{def.name} can only be used on a downed ally.");
                Popup(user, ComicEffectType.Buff, "NO ONE DOWNED");
                actionInProgress = false;
                if (uiController != null) uiController.EnableMenu();
                yield break;
            }
        }

        item.count--;
        Debug.Log($"{user.unitName} used {def.name} (remaining: {item.count}).");
        ApplyItem(def, user, target);

        user.GetComponent<UnitVisuals>()?.UpdateVisuals();
        if (target != user) target.GetComponent<UnitVisuals>()?.UpdateVisuals();
        UpdateBossHP();

        yield return new WaitForSeconds(0.8f);
        EndPlayerTurn();
    }

    void ApplyItem(ItemDef def, Unit user, Unit target)
    {
        int turns = Mathf.Max(1, def.turns);
        switch (def.id)
        {
            case "vampire_syringe":
                AddStatus(user, StatusType.Lifesteal, turns, def.amount, countsThisRound: false);
                Buffed(user, "LIFESTEAL");
                break;

            case "broken_shield":
                AddStatus(user, StatusType.Invulnerable, turns, 0f);
                Buffed(user, "INVINCIBLE");
                break;

            case "adrenaline_shot":
            case "potent_painkillers":
                AddStatus(user, StatusType.DamageTakenDown, turns, def.amount);
                Buffed(user, $"-{def.amount:0}% DMG TAKEN");
                break;

            case "stone_sword":
                AddStatus(user, StatusType.Charging, turns, def.amount, countsThisRound: false);
                Buffed(user, "CHARGING");
                break;

            case "medusas_snake":
                AddStatus(user, StatusType.NextAttackStun, Forever, turns);
                Buffed(user, "NEXT HIT STUNS");
                break;

            case "eastern_blade":
                AddStatus(user, StatusType.Deflect, turns, def.chance, def.bossChance > 0f ? def.bossChance : def.chance);
                Buffed(user, "DEFLECT");
                break;

            case "necro_potion":
                Revive(target, target.maxHp);
                AddStatus(target, StatusType.Undead, turns, 0f, countsThisRound: false);
                Popup(target, ComicEffectType.Heal, "UNDEAD");
                break;

            case "bandages":
                HealUnit(target, Mathf.RoundToInt(target.maxHp * def.amount / 100f));
                break;

            case "medkit":
                AddStatus(user, StatusType.Recovering, turns, def.amount, countsThisRound: false);
                Buffed(user, "RECOVERING");
                break;

            case "bloody_knife":
                AddStatus(user, StatusType.NextAttackBleed, Forever, def.amount, turns);
                Buffed(user, "NEXT HIT BLEEDS");
                break;

            case "fallen_halo":
                Revive(target, Mathf.RoundToInt(target.maxHp * def.amount / 100f));
                Popup(target, ComicEffectType.Heal, "REVIVED");
                break;

            case "devils_lottery":
                DevilsLottery(user);
                break;

            case "rage_potion":
                AddStatus(user, StatusType.DamageUp, turns, def.amount, countsThisRound: false);
                int cost = Mathf.Min(user.currentHp - 1, Mathf.RoundToInt(user.currentHp * 0.2f));
                if (cost > 0) user.currentHp -= cost;
                Buffed(user, $"+{def.amount:0}% DMG  -{cost} HP");
                break;

            case "war_potion":
                AddStatus(user, StatusType.DamageUp, turns, def.amount, countsThisRound: false);
                AddStatus(bossUnit, StatusType.DamageUp, turns, def.enemyAmount, countsThisRound: false);
                Buffed(user, $"+{def.amount:0}% DMG");
                Popup(bossUnit, ComicEffectType.Buff, $"ENEMY +{def.enemyAmount:0}% DMG");
                break;

            case "protein_powder":
                int gain = Mathf.RoundToInt(def.amount);
                user.maxHp += gain;
                HealUnit(user, gain);
                break;

            default:
                Debug.LogWarning($"Item '{def.id}' has no battle effect yet.");
                break;
        }
    }

    void DevilsLottery(Unit user)
    {
        float roll = Random.value * 100f;
        if (roll < 25f)
        {
            user.currentHp = 0;
            user.isDowned = true;
            statuses.Remove(user);
            Popup(user, ComicEffectType.Downed, "BAD LUCK");
            if (sfxController != null) sfxController.PlayDowned();
        }
        else if (roll < 45f)
        {
            AddStatus(user, StatusType.DamageUp, 3, 100f, countsThisRound: false);
            Buffed(user, "+100% DMG");
        }
        else if (roll < 70f)
        {
            AddStatus(user, StatusType.Immobile, 5, 0f, countsThisRound: false);
            Popup(user, ComicEffectType.BossHit, "FROZEN");
        }
        else if (roll < 95f)
        {
            Popup(user, ComicEffectType.Buff, "NOTHING...");
        }
        else if (bossUnit != null)
        {
            bossUnit.currentHp = Mathf.Max(1, Mathf.Min(bossUnit.currentHp, Mathf.RoundToInt(bossUnit.maxHp * 0.3f)));
            Popup(bossUnit, ComicEffectType.CriticalHit, "JACKPOT!");
            if (sfxController != null) sfxController.PlayCritical();
        }
    }

    void Revive(Unit unit, int hp)
    {
        statuses.Remove(unit);
        unit.currentHp = Mathf.Clamp(hp, 1, unit.maxHp);
        unit.isDowned = false;
        if (sfxController != null) sfxController.PlayHeal();
    }

    void HealUnit(Unit unit, int amount)
    {
        amount = Mathf.Max(1, amount);
        unit.Heal(amount);
        Popup(unit, ComicEffectType.Heal, $"+{amount} HP");
        if (sfxController != null) sfxController.PlayHeal();
    }

    void Buffed(Unit unit, string text)
    {
        Popup(unit, ComicEffectType.Buff, text);
        if (sfxController != null) sfxController.PlayBuff();
    }
}
