using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public enum BattleState { START, PLAYERTURN, ENEMYTURN, WON, LOST }

public class BattleManager : MonoBehaviour
{
    public BattleState state;

    [Header("Units")]
    public List<Unit> partyMembers;
    public Unit bossUnit;

    [Header("UI Elements")]
    public Slider bossHpSlider;

    [Header("Inventory / Items Setup (From Database)")]
    public Item healthPotion = new Item
    {
        itemId = "ITEM_001",
        name = "Health Potion",
        type = ItemType.CONSUMABLE,
        price = 50,
        targetType = TargetType.SINGLE_ALLY,
        effectType = EffectType.HEAL_HP,
        effectValue = 25f, // Restores 25 HP
        description = "Memulihkan 25 HP untuk satu karakter aktif.",
        count = 3
    };

    public Item atkBooster = new Item
    {
        itemId = "ITEM_003",
        name = "Atk Booster",
        type = ItemType.CONSUMABLE,
        price = 75,
        targetType = TargetType.SINGLE_ALLY,
        effectType = EffectType.BUFF_ATK,
        effectValue = 1.2f, // Buffs attack by 20%
        description = "Meningkatkan Attack sebesar 20% selama 2 turn.",
        count = 2
    };

    private int activeMemberIndex = 0;

    void Start()
    {
        state = BattleState.START;
        StartCoroutine(SetupBattle());
    }

    IEnumerator SetupBattle()
    {
        if (bossHpSlider != null && bossUnit != null)
        {
            bossHpSlider.maxValue = bossUnit.maxHp;
            bossHpSlider.value = bossUnit.currentHp;
        }

        yield return new WaitForSeconds(1f);

        state = BattleState.PLAYERTURN;
        StartPlayerTurn();
    }

    void StartPlayerTurn()
    {
        if (partyMembers[activeMemberIndex].isDowned)
        {
            NextPartyMemberTurn();
            return;
        }

        // Highlight active member
        for (int i = 0; i < partyMembers.Count; i++)
        {
            var visuals = partyMembers[i].GetComponent<UnitVisuals>();
            if (visuals != null)
            {
                visuals.SetSelected(i == activeMemberIndex);
            }
        }

        Debug.Log($"Active Turn: {partyMembers[activeMemberIndex].unitName}");
    }

    // --- BUTTON HANDLERS ---

    public void OnAttackButton()
    {
        if (state != BattleState.PLAYERTURN) return;
        StartCoroutine(PlayerAttack());
    }

    public void OnSkillButton()
    {
        if (state != BattleState.PLAYERTURN) return;
        StartCoroutine(PlayerSkill());
    }

    public void OnHealButton()
    {
        if (state != BattleState.PLAYERTURN) return;
        StartCoroutine(PlayerHeal());
    }

    public void OnBuffButton()
    {
        if (state != BattleState.PLAYERTURN) return;
        StartCoroutine(PlayerBuff());
    }

    public void OnUseHealthPotion()
    {
        if (state != BattleState.PLAYERTURN) return;
        StartCoroutine(UseItemCoroutine(healthPotion));
    }

    public void OnUseAtkBooster()
    {
        if (state != BattleState.PLAYERTURN) return;
        StartCoroutine(UseItemCoroutine(atkBooster));
    }

    // --- ACTION COROUTINES ---

    IEnumerator PlayerAttack()
    {
        Debug.Log($"{partyMembers[activeMemberIndex].unitName} used Attack!");
        bool bossDefeated = bossUnit.TakeDamage(20);
        
        if (bossHpSlider != null)
            bossHpSlider.value = bossUnit.currentHp;

        yield return new WaitForSeconds(0.8f);
        CheckBattleOutcome(bossDefeated);
    }

    IEnumerator PlayerSkill()
    {
        Unit activeUnit = partyMembers[activeMemberIndex];
        int skillCost = 20;

        if (activeUnit.currentSp >= skillCost)
        {
            activeUnit.currentSp -= skillCost;
            activeUnit.GetComponent<UnitVisuals>()?.UpdateVisuals();

            Debug.Log($"{activeUnit.unitName} used SKILL for heavy damage!");
            bool bossDefeated = bossUnit.TakeDamage(45); // Heavy attack

            if (bossHpSlider != null)
                bossHpSlider.value = bossUnit.currentHp;

            yield return new WaitForSeconds(0.8f);
            CheckBattleOutcome(bossDefeated);
        }
        else
        {
            Debug.Log($"Not enough SP for {activeUnit.unitName} to use Skill!");
        }
    }

    IEnumerator PlayerHeal()
    {
        Unit activeUnit = partyMembers[activeMemberIndex];
        int healCost = 15;

        if (activeUnit.currentSp >= healCost)
        {
            activeUnit.currentSp -= healCost;
            activeUnit.Heal(30);
            activeUnit.GetComponent<UnitVisuals>()?.UpdateVisuals();

            Debug.Log($"{activeUnit.unitName} HEALED for 30 HP!");

            yield return new WaitForSeconds(0.8f);
            NextPartyMemberTurn();
        }
        else
        {
            Debug.Log($"Not enough SP for {activeUnit.unitName} to Heal!");
        }
    }

    IEnumerator PlayerBuff()
    {
        Unit activeUnit = partyMembers[activeMemberIndex];
        int buffCost = 10;

        if (activeUnit.currentSp >= buffCost)
        {
            activeUnit.currentSp -= buffCost;
            activeUnit.attack += 5;
            activeUnit.GetComponent<UnitVisuals>()?.UpdateVisuals();

            Debug.Log($"{activeUnit.unitName} BUFFED! Attack increased +5.");

            yield return new WaitForSeconds(0.8f);
            NextPartyMemberTurn();
        }
        else
        {
            Debug.Log($"Not enough SP for {activeUnit.unitName} to Buff!");
        }
    }

    IEnumerator UseItemCoroutine(Item item)
    {
        Unit activeUnit = partyMembers[activeMemberIndex];

        if (item.count > 0)
        {
            item.count--;

            if (item.effectType == EffectType.HEAL_HP)
            {
                int healValue = Mathf.RoundToInt(item.effectValue);
                activeUnit.Heal(healValue);
                Debug.Log($"{activeUnit.unitName} used {item.name}! Restored {healValue} HP. (Remaining: {item.count})");
            }
            else if (item.effectType == EffectType.BUFF_ATK)
            {
                int addedAtk = Mathf.RoundToInt(activeUnit.attack * (item.effectValue - 1f));
                activeUnit.attack += addedAtk;
                Debug.Log($"{activeUnit.unitName} used {item.name}! Attack increased by +{addedAtk} ({item.effectValue}x). (Remaining: {item.count})");
            }

            // Refresh UI
            activeUnit.GetComponent<UnitVisuals>()?.UpdateVisuals();

            yield return new WaitForSeconds(0.8f);
            NextPartyMemberTurn();
        }
        else
        {
            Debug.Log($"No {item.name}s left in inventory!");
        }
    }

    private void CheckBattleOutcome(bool bossDefeated)
    {
        if (bossDefeated)
        {
            state = BattleState.WON;
            Debug.Log("Victory!");
        }
        else
        {
            NextPartyMemberTurn();
        }
    }

    void NextPartyMemberTurn()
    {
        activeMemberIndex++;

        if (activeMemberIndex >= partyMembers.Count)
        {
            activeMemberIndex = 0;
            state = BattleState.ENEMYTURN;
            StartCoroutine(EnemyTurn());
        }
        else
        {
            StartPlayerTurn();
        }
    }

    IEnumerator EnemyTurn()
    {
        Debug.Log("Boss Turn!");
        yield return new WaitForSeconds(1.2f);

        foreach (var member in partyMembers)
        {
            if (!member.isDowned)
            {
                int bossDamage = 25;
                bool memberDowned = member.TakeDamage(bossDamage);
                
                Debug.Log($"Boss attacked {member.unitName} for {bossDamage} damage!");

                var visuals = member.GetComponent<UnitVisuals>();
                if (visuals != null)
                {
                    visuals.UpdateVisuals();
                }

                if (memberDowned)
                {
                    Debug.Log($"{member.unitName} was downed!");
                }

                break;
            }
        }

        yield return new WaitForSeconds(0.8f);
        state = BattleState.PLAYERTURN;
        StartPlayerTurn();
    }

    [Header("Item UI Reference")]
public ItemUIController itemUIController;

// Called by your main action menu "Item" button
public void OnItemMenuButton()
{
    if (state != BattleState.PLAYERTURN) return;

    List<Item> inventoryList = new List<Item> { healthPotion, atkBooster };
    if (itemUIController != null)
    {
        itemUIController.OpenItemMenu(inventoryList);
    }
}

// Called by ItemUIController when an item is selected & confirmed
public void UseSelectedItem(Item item)
{
    StartCoroutine(UseItemCoroutine(item));
}
}