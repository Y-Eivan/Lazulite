using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;

public enum BattleState { START, PLAYERTURN, ENEMYTURN, WON, LOST }

// Also see BattleManager.Run.cs (party, enemies and bag from the run), BattleManager.Enemies.cs (the
// 1-3 enemies of a fight and the marked one) and BattleManager.Effects.cs (item effects and effects
// that last a number of turns).
public partial class BattleManager : MonoBehaviour
{
    public BattleState state;

    [Header("Units")]
    public List<Unit> partyMembers;
    [Tooltip("The scene's enemy. Fights with 2 or 3 enemies add copies of it (BattleManager.Enemies.cs).")]
    public Unit bossUnit;

    [Header("UI & Animation Controllers")]
    public BattleUIController uiController;
    public BossAnimator bossAnimator;
    public BattleBackgroundController backgroundController;
    public BattleSFXController sfxController;
    public BattleComicVFX comicVfx;
    [Tooltip("Slash / impact / sparks / hit-stop. Added automatically at Start if empty.")]
    public BattleAttackVFX attackVfx;

    [Header("Critical Hit Settings")]
    [Range(0f, 1f)] public float playerCritChance = 0.28f;
    [Range(0f, 1f)] public float bossCritChance = 0.15f;
    public float critMultiplier = 1.5f;

    [Header("Enemy Turn")]
    [Tooltip("Seconds between one enemy's hit and the next enemy's attack.")]
    public float betweenEnemyAttacks = 0.45f;

    [Header("Legacy UI Elements (keep for compatibility)")]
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
        effectValue = 25f,
        description = "Memulihkan 25 HP untuk satu karakter aktif.",
        count = 3
    };

    public Item spElixir = new Item
    {
        itemId = "ITEM_002",
        name = "SP Energy Cell",
        type = ItemType.CONSUMABLE,
        price = 60,
        targetType = TargetType.SINGLE_ALLY,
        effectType = EffectType.HEAL_SP,
        effectValue = 25f,
        description = "Memulihkan 25 SP untuk satu karakter aktif.",
        count = 2
    };

    public Item atkBooster = new Item
    {
        itemId = "ITEM_003",
        name = "Atk Booster",
        type = ItemType.CONSUMABLE,
        price = 75,
        targetType = TargetType.SINGLE_ALLY,
        effectType = EffectType.BUFF_ATK,
        effectValue = 1.2f,
        description = "Meningkatkan Attack sebesar 20% selama 2 turn.",
        count = 2
    };

    private int activeMemberIndex = 0;
    private bool actionInProgress = false;

    [Header("Item UI Reference")]
    public ItemUIController itemUIController;

    [Header("Scene / Stage Flow")]
    [Tooltip("Set this to your friend's Main Menu scene name once merged and added to Build Settings.")]
    public string menuSceneName = "MainMenu";
    [Tooltip("Optional scene to load on Next Stage. Leave empty to advance through the boss stages in this scene.")]
    public string nextStageSceneName = "";

    // Lazulite run flow: links this battle to the map/run (see Assets/Scenes/Scripts/BattleFlowController.cs).
    private BattleFlowController runFlow;

    private int initialHealthPotionCount;
    private int initialSpElixirCount;
    private int initialAtkBoosterCount;

    void Awake()
    {
        initialHealthPotionCount = healthPotion != null ? healthPotion.count : 3;
        initialSpElixirCount = spElixir != null ? spElixir.count : 2;
        initialAtkBoosterCount = atkBooster != null ? atkBooster.count : 2;
    }

    void Start()
    {
        runFlow = GetComponent<BattleFlowController>();
        if (runFlow == null) runFlow = gameObject.AddComponent<BattleFlowController>();

        if (bossAnimator == null && bossUnit != null)
            bossAnimator = bossUnit.GetComponent<BossAnimator>();
        if (backgroundController == null)
            backgroundController = FindFirstObjectByType<BattleBackgroundController>();
        if (sfxController == null)
            sfxController = GetComponent<BattleSFXController>() ?? FindFirstObjectByType<BattleSFXController>();
        if (comicVfx == null)
            comicVfx = GetComponent<BattleComicVFX>() ?? FindFirstObjectByType<BattleComicVFX>();
        if (attackVfx == null) attackVfx = GetComponent<BattleAttackVFX>();
        if (attackVfx == null) attackVfx = gameObject.AddComponent<BattleAttackVFX>();
        if (backgroundController != null && bossAnimator != null)
            backgroundController.ApplyForBoss(bossAnimator.activeBoss);

        LoadFromRun();

        state = BattleState.START;
        StartCoroutine(SetupBattle());
    }

    void Update()
    {
        if (state != BattleState.PLAYERTURN || actionInProgress || (uiController != null && uiController.IsPaused))
            return; // no 1/2/3 hero picking behind the pause screen

        HandleCharacterSelectionInput();
    }

    void HandleCharacterSelectionInput()
    {
        // Keyboard 1, 2, 3 selection
        if (Keyboard.current != null)
        {
            if (Keyboard.current.digit1Key.wasPressedThisFrame || Keyboard.current.numpad1Key.wasPressedThisFrame)
                SelectPartyMember(0);
            else if (Keyboard.current.digit2Key.wasPressedThisFrame || Keyboard.current.numpad2Key.wasPressedThisFrame)
                SelectPartyMember(1);
            else if (Keyboard.current.digit3Key.wasPressedThisFrame || Keyboard.current.numpad3Key.wasPressedThisFrame)
                SelectPartyMember(2);
            else if (Keyboard.current.tabKey.wasPressedThisFrame)
                SelectNextEnemy();
        }

        // Mouse click on character sprite in the scene
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            Camera cam = Camera.main;
            if (cam == null) return;

            Vector2 screenPos = Mouse.current.position.ReadValue();
            Vector3 worldPos3 = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -cam.transform.position.z));
            Vector2 worldPos2 = new Vector2(worldPos3.x, worldPos3.y);

            Unit clickedEnemy = EnemyAt(worldPos2);
            if (clickedEnemy != null)
            {
                SelectEnemy(clickedEnemy);
                return;
            }

            // 1. Try 2D colliders first
            Collider2D[] hits = Physics2D.OverlapPointAll(worldPos2);
            foreach (var hit in hits)
            {
                Unit clickedUnit = hit.GetComponent<Unit>() ?? hit.GetComponentInParent<Unit>();
                if (clickedUnit != null)
                {
                    int idx = partyMembers.IndexOf(clickedUnit);
                    if (idx >= 0)
                    {
                        SelectPartyMember(idx);
                        return;
                    }
                }
            }

            // 2. Fallback to SpriteRenderer bounds if character has no Collider2D
            for (int i = 0; i < partyMembers.Count; i++)
            {
                if (partyMembers[i] == null) continue;
                SpriteRenderer sr = partyMembers[i].GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    Bounds b = sr.bounds;
                    Vector3 checkPt = new Vector3(worldPos2.x, worldPos2.y, b.center.z);
                    if (b.Contains(checkPt))
                    {
                        SelectPartyMember(i);
                        return;
                    }
                }
            }
        }
    }

    /// <summary>
    /// Selects a specific party member (0, 1, 2) via keyboard 1/2/3, world click, or HUD card click.
    /// </summary>
    public void SelectPartyMember(int index)
    {
        if (state != BattleState.PLAYERTURN || actionInProgress) return;
        if (partyMembers == null || index < 0 || index >= partyMembers.Count) return;
        if (partyMembers[index] == null || partyMembers[index].isDowned)
        {
            Debug.Log($"Character slot {index + 1} cannot be selected (downed or missing).");
            return;
        }
        if (!CanAct(partyMembers[index]))
        {
            Debug.Log($"{partyMembers[index].unitName} can't act this turn.");
            Popup(partyMembers[index], ComicEffectType.BossHit, "CAN'T MOVE");
            return;
        }

        activeMemberIndex = index;
        RefreshSelectionVisuals();
        if (sfxController != null) sfxController.PlaySelectCharacter();
        Debug.Log($"Selected Character [{index + 1}]: {partyMembers[activeMemberIndex].unitName}");
    }

    void RefreshSelectionVisuals()
    {
        if (partyMembers == null) return;

        for (int i = 0; i < partyMembers.Count; i++)
        {
            if (partyMembers[i] == null) continue;
            var visuals = partyMembers[i].GetComponent<UnitVisuals>();
            if (visuals != null)
            {
                visuals.SetSelected(state == BattleState.PLAYERTURN && i == activeMemberIndex && !partyMembers[i].isDowned);
            }
        }
    }

    IEnumerator SetupBattle()
    {
        RefreshEnemyHud();

        if (partyMembers != null)
        {
            foreach (var member in partyMembers)
            {
                member?.GetComponent<UnitVisuals>()?.UpdateVisuals();
            }
        }

        yield return new WaitForSeconds(0.5f);

        state = BattleState.PLAYERTURN;
        StartPlayerTurn();
    }

    void StartPlayerTurn()
    {
        actionInProgress = false;

        // Find first alive party member if current selection is downed
        int firstAlive = FindFirstAliveMemberIndex();
        if (firstAlive < 0)
        {
            TriggerDefeat();
            return;
        }

        // Everyone left standing is charging, recovering or frozen: skip to the enemy's turn.
        int firstReady = FindFirstReadyMemberIndex();
        if (firstReady < 0)
        {
            StartCoroutine(SkipPlayerTurn());
            return;
        }

        if (activeMemberIndex < 0 || activeMemberIndex >= partyMembers.Count ||
            !CanAct(partyMembers[activeMemberIndex]))
        {
            activeMemberIndex = firstReady;
        }

        RefreshSelectionVisuals();
        MarkStandingEnemy();

        if (uiController != null)
            uiController.EnableMenu();

        Debug.Log($"Player Turn — Press 1/2/3 or click a character to select. Current: {partyMembers[activeMemberIndex].unitName}");
    }

    int FindFirstAliveMemberIndex()
    {
        if (partyMembers == null) return -1;
        for (int i = 0; i < partyMembers.Count; i++)
        {
            if (partyMembers[i] != null && !partyMembers[i].isDowned)
                return i;
        }
        return -1;
    }

    // --- BUTTON HANDLERS ---

    public void OnAttackButton()
    {
        if (state != BattleState.PLAYERTURN || actionInProgress) return;
        actionInProgress = true;
        if (uiController != null) uiController.DisableMenu();
        StartCoroutine(PlayerAttack());
    }

    public void OnSkillButton()
    {
        if (state != BattleState.PLAYERTURN || actionInProgress) return;
        actionInProgress = true;
        if (uiController != null) uiController.DisableMenu();
        StartCoroutine(PlayerSkill());
    }

    public void OnHealButton()
    {
        if (state != BattleState.PLAYERTURN || actionInProgress) return;
        actionInProgress = true;
        if (uiController != null) uiController.DisableMenu();
        StartCoroutine(PlayerHeal());
    }

    public void OnBuffButton()
    {
        if (state != BattleState.PLAYERTURN || actionInProgress) return;
        actionInProgress = true;
        if (uiController != null) uiController.DisableMenu();
        StartCoroutine(PlayerBuff());
    }

    public void OnUseHealthPotion()
    {
        if (state != BattleState.PLAYERTURN || actionInProgress) return;
        actionInProgress = true;
        if (uiController != null) uiController.DisableMenu();
        StartCoroutine(UseItemCoroutine(healthPotion));
    }

    public void OnUseAtkBooster()
    {
        if (state != BattleState.PLAYERTURN || actionInProgress) return;
        actionInProgress = true;
        if (uiController != null) uiController.DisableMenu();
        StartCoroutine(UseItemCoroutine(atkBooster));
    }

    public void OnItemMenuButton()
    {
        if (state != BattleState.PLAYERTURN || actionInProgress) return;

        if (itemUIController != null)
        {
            itemUIController.OpenItemMenu(BagItems);
        }
    }

    public void UseSelectedItem(Item item)
    {
        if (state != BattleState.PLAYERTURN || actionInProgress) return;
        actionInProgress = true;
        if (uiController != null) uiController.DisableMenu();
        StartCoroutine(UseItemCoroutine(item));
    }

    // --- ACTION COROUTINES ---

    IEnumerator PlayerAttack()
    {
        Unit activeUnit = partyMembers[activeMemberIndex];
        Unit target = Target;
        int baseDamage = Mathf.Max(1, activeUnit.attack); // no higher minimum: it would swallow Buff's +5
        bool isCrit = Random.value < playerCritChance;
        int damage = isCrit ? Mathf.RoundToInt(baseDamage * critMultiplier) : baseDamage;
        damage = ModifyOutgoingDamage(activeUnit, damage, special: false);
        Debug.Log($"{activeUnit.unitName} used Attack for {damage} damage{(isCrit ? " (CRITICAL!)" : "")}!");

        activeUnit.GetComponent<PartyCharacterAnimator>()?.PlayAttack();
        if (sfxController != null) sfxController.PlayAttack();
        yield return new WaitForSeconds(0.25f);

        bool targetDefeated = target.TakeDamage(damage);
        RefreshEnemyHud();
        ApplyOnHitEffects(activeUnit, target, damage, targetDefeated);
        if (attackVfx != null) attackVfx.PlayPlayerHit(target.transform, heavy: isCrit || targetDefeated);

        if (targetDefeated)
        {
            if (sfxController != null) sfxController.PlayCritical();
            if (comicVfx != null)
            {
                comicVfx.PlayHitReaction(target.transform, heavyImpact: true, isAllyHit: false);
                comicVfx.ShowComicPopup(target.transform, ComicEffectType.Finisher, $"-{damage}!");
            }
        }
        else if (isCrit)
        {
            if (sfxController != null) sfxController.PlayCritical();
            if (comicVfx != null)
            {
                comicVfx.PlayHitReaction(target.transform, heavyImpact: true, isAllyHit: false);
                comicVfx.ShowComicPopup(target.transform, ComicEffectType.CriticalHit, $"-{damage}!");
            }
        }
        else
        {
            if (sfxController != null) sfxController.PlayHurt();
            if (comicVfx != null)
            {
                comicVfx.PlayHitReaction(target.transform, heavyImpact: false, isAllyHit: false);
                comicVfx.ShowComicPopup(target.transform, ComicEffectType.NormalHit, $"-{damage}");
            }
        }

        if (targetDefeated) EnemyDowned(target);
        else AnimatorOf(target)?.PlayHurt();

        yield return new WaitForSeconds(0.65f);
        CheckBattleOutcome();
    }

    IEnumerator PlayerSkill()
    {
        Unit activeUnit = partyMembers[activeMemberIndex];
        Unit target = Target;
        int skillCost = 20;

        if (activeUnit.currentSp >= skillCost)
        {
            activeUnit.currentSp -= skillCost;
            activeUnit.GetComponent<UnitVisuals>()?.UpdateVisuals();
            activeUnit.GetComponent<PartyCharacterAnimator>()?.PlaySpecial();
            if (sfxController != null) sfxController.PlaySpecial();
            if (attackVfx != null) attackVfx.PlayCharge(activeUnit.transform, 0.3f);
            yield return new WaitForSeconds(0.3f);

            bool isCrit = Random.value < playerCritChance;
            int damage = isCrit ? Mathf.RoundToInt(45 * critMultiplier) : 45;
            damage = ModifyOutgoingDamage(activeUnit, damage, special: true);
            Debug.Log($"{activeUnit.unitName} used SPECIAL for {damage} damage{(isCrit ? " (CRITICAL!)" : "")}!");

            bool targetDefeated = target.TakeDamage(damage);
            RefreshEnemyHud();
            ApplyOnHitEffects(activeUnit, target, damage, targetDefeated);
            if (attackVfx != null) attackVfx.PlaySpecialHit(target.transform);

            if (targetDefeated)
            {
                if (sfxController != null) sfxController.PlayCritical();
                if (comicVfx != null)
                {
                    comicVfx.PlayHitReaction(target.transform, heavyImpact: true, isAllyHit: false);
                    comicVfx.ShowComicPopup(target.transform, ComicEffectType.Finisher, $"-{damage}!");
                }
            }
            else if (isCrit)
            {
                if (sfxController != null) sfxController.PlayCritical();
                if (comicVfx != null)
                {
                    comicVfx.PlayHitReaction(target.transform, heavyImpact: true, isAllyHit: false);
                    comicVfx.ShowComicPopup(target.transform, ComicEffectType.CriticalHit, $"-{damage}!", "CRITICAL SPECIAL!!");
                }
            }
            else
            {
                if (comicVfx != null)
                {
                    comicVfx.PlayHitReaction(target.transform, heavyImpact: true, isAllyHit: false);
                    comicVfx.ShowComicPopup(target.transform, ComicEffectType.SpecialHit, $"-{damage}!");
                }
            }

            if (targetDefeated) EnemyDowned(target);
            else AnimatorOf(target)?.PlayHurt();

            yield return new WaitForSeconds(0.65f);
            CheckBattleOutcome();
        }
        else
        {
            Debug.Log($"Not enough SP for {activeUnit.unitName} to use Special!");
            ShowNotEnoughSp(activeUnit, skillCost);
            actionInProgress = false;
            if (uiController != null) uiController.EnableMenu();
        }
    }

    // Without this a click on Special/Rest with too little SP looked like it did nothing.
    void ShowNotEnoughSp(Unit unit, int cost)
    {
        if (comicVfx != null)
            comicVfx.ShowComicPopup(unit.transform, ComicEffectType.NormalHit, $"NEED {cost} SP", "NOT ENOUGH SP!");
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
            if (sfxController != null) sfxController.PlayHeal();
            if (comicVfx != null)
                comicVfx.ShowComicPopup(activeUnit.transform, ComicEffectType.Heal, "+30 HP");

            Debug.Log($"{activeUnit.unitName} RESTED / HEALED for 30 HP!");

            yield return new WaitForSeconds(0.8f);
            EndPlayerTurn();
        }
        else
        {
            Debug.Log($"Not enough SP for {activeUnit.unitName} to Rest/Heal!");
            ShowNotEnoughSp(activeUnit, healCost);
            actionInProgress = false;
            if (uiController != null) uiController.EnableMenu();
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
            if (sfxController != null) sfxController.PlayBuff();
            if (comicVfx != null)
                comicVfx.ShowComicPopup(activeUnit.transform, ComicEffectType.Buff, "+5 ATK");

            Debug.Log($"{activeUnit.unitName} BUFFED! Attack increased +5.");

            yield return new WaitForSeconds(0.8f);
            EndPlayerTurn();
        }
        else
        {
            Debug.Log($"Not enough SP for {activeUnit.unitName} to Buff!");
            ShowNotEnoughSp(activeUnit, buffCost);
            actionInProgress = false;
            if (uiController != null) uiController.EnableMenu();
        }
    }

    IEnumerator UseItemCoroutine(Item item)
    {
        Unit activeUnit = partyMembers[activeMemberIndex];

        // Items from the bag (items.json) have their own effects.
        ItemDef bagItem = item != null && item.count > 0 ? GameData.Item(item.itemId) : null;
        if (bagItem != null)
        {
            yield return UseBagItem(item, bagItem);
            yield break;
        }

        if (item.count > 0)
        {
            item.count--;

            if (item.effectType == EffectType.HEAL_HP)
            {
                int healValue = Mathf.RoundToInt(item.effectValue);
                activeUnit.Heal(healValue);
                if (sfxController != null) sfxController.PlayHeal();
                if (comicVfx != null)
                    comicVfx.ShowComicPopup(activeUnit.transform, ComicEffectType.Heal, $"+{healValue} HP");
                Debug.Log($"{activeUnit.unitName} used {item.name}! Restored {healValue} HP. (Remaining: {item.count})");
            }
            else if (item.effectType == EffectType.HEAL_SP)
            {
                int spValue = Mathf.RoundToInt(item.effectValue);
                activeUnit.currentSp = Mathf.Min(activeUnit.maxSp, activeUnit.currentSp + spValue);
                if (sfxController != null) sfxController.PlayHeal();
                if (comicVfx != null)
                    comicVfx.ShowComicPopup(activeUnit.transform, ComicEffectType.SpRestore, $"+{spValue} SP");
                Debug.Log($"{activeUnit.unitName} used {item.name}! Restored {spValue} SP. (Remaining: {item.count})");
            }
            else if (item.effectType == EffectType.BUFF_ATK)
            {
                int addedAtk = Mathf.RoundToInt(activeUnit.attack * (item.effectValue - 1f));
                activeUnit.attack += addedAtk;
                if (sfxController != null) sfxController.PlayBuff();
                if (comicVfx != null)
                    comicVfx.ShowComicPopup(activeUnit.transform, ComicEffectType.Buff, $"+{addedAtk} ATK");
                Debug.Log($"{activeUnit.unitName} used {item.name}! Attack increased by +{addedAtk} ({item.effectValue}x). (Remaining: {item.count})");
            }

            activeUnit.GetComponent<UnitVisuals>()?.UpdateVisuals();

            yield return new WaitForSeconds(0.8f);
            EndPlayerTurn();
        }
        else
        {
            Debug.Log($"No {item.name}s left in inventory!");
            actionInProgress = false;
            if (uiController != null) uiController.EnableMenu();
        }
    }

    private void CheckBattleOutcome()
    {
        if (AllEnemiesDown())
        {
            state = BattleState.WON;
            actionInProgress = false;
            RefreshSelectionVisuals();
            if (uiController != null) uiController.DisableMenu();
            if (sfxController != null) sfxController.PlayVictory();
            Debug.Log("Victory!");
            StartCoroutine(ShowVictoryAfterDelay());
        }
        else
        {
            // Per turn only 1 character acts, then proceed directly to EnemyTurn
            EndPlayerTurn();
        }
    }

    void TriggerDefeat()
    {
        if (state == BattleState.LOST) return;
        state = BattleState.LOST;
        actionInProgress = false;
        RefreshSelectionVisuals();
        if (uiController != null) uiController.DisableMenu();
        if (sfxController != null) sfxController.PlayDefeat();
        Debug.Log("All party members are downed! Defeat!");
        StartCoroutine(ShowDefeatAfterDelay());
    }

    IEnumerator ShowVictoryAfterDelay()
    {
        // In a run there's no win screen (10 Dec): back to 1x speed, then straight into "FIGHT CLEARED:".
        if (runFlow != null)
        {
            if (uiController != null) uiController.ResetTimeScale(); // also sets the speed button back to 1X
            else Time.timeScale = 1f;
            OnNextStageButton();
            yield break;
        }

        yield return new WaitForSeconds(0.8f);
        if (uiController != null)
        {
            bool hasNextStage = HasNextStage();
            uiController.ShowWinScreen(FightName(), hasNextStage);
        }
    }

    IEnumerator ShowDefeatAfterDelay()
    {
        yield return new WaitForSeconds(0.6f);
        if (uiController != null)
        {
            uiController.ShowLoseScreen("ALL PARTY MEMBERS DOWNED");
        }
    }

    bool HasNextStage()
    {
        if (runFlow != null) return true; // in a run there is always a reward screen after a win

        if (!string.IsNullOrEmpty(nextStageSceneName) && Application.CanStreamedLevelBeLoaded(nextStageSceneName))
            return true;

        if (bossAnimator != null)
        {
            int nextIndex = (int)bossAnimator.activeBoss + 1;
            return nextIndex <= (int)BossAnimator.LastBoss; // regular enemies aren't stages
        }

        return false;
    }

    // --- WIN / LOSE BUTTON HANDLERS ---

    public void OnRestartButton()
    {
        StopAllCoroutines();
        Time.timeScale = 1f;
        ResetBattleUnitsAndItems();
        state = BattleState.START;
        StartCoroutine(SetupBattle());
    }

    public void OnNextStageButton()
    {
        Time.timeScale = 1f;

        // In a run, winning goes to the battle reward and then back to the map.
        if (runFlow != null)
        {
            // Tinted "FIGHT CLEARED:" screen, then the reward dialogue.
            TMPro.TMP_FontAsset font = uiController != null && uiController.winSubtitleText != null ? uiController.winSubtitleText.font : null;
            SaveRunParty(); // HP, SP and the bag carry on to the next stop
            runFlow.WinBattle(FightName(), font);
            return;
        }

        if (!string.IsNullOrEmpty(nextStageSceneName) && Application.CanStreamedLevelBeLoaded(nextStageSceneName))
        {
            SceneManager.LoadScene(nextStageSceneName);
            return;
        }

        StopAllCoroutines();
        if (bossAnimator != null)
        {
            int nextIndex = (int)bossAnimator.activeBoss + 1;
            if (nextIndex <= (int)BossAnimator.LastBoss)
            {
                BossType nextBoss = (BossType)nextIndex;
                bossAnimator.ApplyBossPreset(nextBoss);
                if (backgroundController != null)
                    backgroundController.ApplyForBoss(nextBoss);
                if (bossUnit != null)
                    bossUnit.maxHp += 40;
            }
        }

        ResetBattleUnitsAndItems();
        state = BattleState.START;
        StartCoroutine(SetupBattle());
    }

    public void OnBackToMenuButton()
    {
        // Ends the run (no Save/Continue yet) and returns to the main menu.
        Time.timeScale = 1f;
        if (runFlow != null) runFlow.AbandonRun();
        else SceneManager.LoadScene("MainMenuScene");
    }

    void ResetBattleUnitsAndItems()
    {
        actionInProgress = false;
        activeMemberIndex = 0;

        if (healthPotion != null) healthPotion.count = initialHealthPotionCount;
        if (spElixir != null) spElixir.count = initialSpElixirCount;
        if (atkBooster != null) atkBooster.count = initialAtkBoosterCount;

        if (partyMembers != null)
        {
            foreach (var member in partyMembers)
            {
                if (member == null) continue;
                member.currentHp = member.maxHp;
                member.currentSp = member.maxSp;
                member.isDowned = false;
                member.GetComponent<UnitVisuals>()?.UpdateVisuals();
            }
        }

        if (bossUnit != null)
        {
            bossUnit.currentHp = bossUnit.maxHp;
            bossUnit.isDowned = false;
        }

        if (bossAnimator != null)
            bossAnimator.ResetToIdle();

        // In a run, Restart goes back to how this fight started (the run's HP and bag), not full HP.
        LoadFromRun();

        RefreshEnemyHud();
    }

    void EndPlayerTurn()
    {
        state = BattleState.ENEMYTURN;
        RefreshSelectionVisuals();
        if (uiController != null) uiController.DisableMenu();
        StartCoroutine(EnemyTurn());
    }

    // Every enemy still standing attacks once, one after the other.
    IEnumerator EnemyTurn()
    {
        Debug.Log("Enemy Turn!");
        yield return new WaitForSeconds(0.6f);

        bool first = true;
        foreach (Unit enemy in enemies)
        {
            if (enemy == null || enemy.isDowned) continue;
            if (FindFirstAliveMemberIndex() < 0) break; // the party is already down
            if (!first) yield return new WaitForSeconds(betweenEnemyAttacks);
            first = false;
            yield return EnemyAttack(enemy);
        }

        // The last enemy can go down on its own turn: its attack was deflected.
        if (AllEnemiesDown())
        {
            CheckBattleOutcome();
            yield break;
        }
        yield return FinishEnemyTurn();
    }

    IEnumerator EnemyAttack(Unit attacker)
    {
        // Stunned (Medusa's Snake): this enemy loses its turn.
        if (HasStatus(attacker, StatusType.Stunned))
        {
            Debug.Log($"{attacker.unitName} is stunned and skips its turn.");
            Popup(attacker, ComicEffectType.Buff, "STUNNED");
            yield break;
        }

        AnimatorOf(attacker)?.PlayAttack();
        if (sfxController != null)
            sfxController.PlayBossAttack();

        yield return new WaitForSeconds(0.5f);

        // Attack the currently selected (or first alive) party member
        Unit target = (activeMemberIndex >= 0 && activeMemberIndex < partyMembers.Count &&
                       partyMembers[activeMemberIndex] != null && !partyMembers[activeMemberIndex].isDowned)
            ? partyMembers[activeMemberIndex]
            : null;

        if (target == null)
        {
            int idx = FindFirstAliveMemberIndex();
            if (idx >= 0) target = partyMembers[idx];
        }

        if (target != null)
        {
            int baseDamage = Mathf.Max(1, attacker.attack);
            bool isCrit = Random.value < bossCritChance;
            int damage = isCrit ? Mathf.RoundToInt(baseDamage * critMultiplier) : baseDamage;

            // Shields, less damage taken, Broken Shield and Eastern Blade (see BattleManager.Effects.cs).
            damage = ModifyIncomingDamage(attacker, target, damage, out IncomingHit hit);
            if (hit == IncomingHit.Blocked)
            {
                Debug.Log($"{target.unitName} blocked the attack!");
                Popup(target, ComicEffectType.Buff, "BLOCKED");
                yield break;
            }
            if (hit == IncomingHit.Deflected)
            {
                Debug.Log($"{target.unitName} deflected {damage} damage back!");
                Popup(target, ComicEffectType.Buff, "DEFLECT!");
                bool attackerDown = attacker.TakeDamage(damage);
                RefreshEnemyHud();
                if (attackVfx != null) attackVfx.PlayPlayerHit(attacker.transform, heavy: attackerDown);
                Popup(attacker, attackerDown ? ComicEffectType.Finisher : ComicEffectType.NormalHit, $"-{damage}");
                if (attackerDown) EnemyDowned(attacker);
                else AnimatorOf(attacker)?.PlayHurt();
                yield break;
            }

            bool memberDowned = target.TakeDamage(damage);
            if (attackVfx != null) attackVfx.PlayEnemyHit(target.transform, heavy: isCrit || memberDowned);
            Debug.Log($"{attacker.unitName} attacked {target.unitName} for {damage} damage{(isCrit ? " (CRITICAL!)" : "")}!");

            if (memberDowned)
            {
                if (sfxController != null) sfxController.PlayDowned();
                if (comicVfx != null)
                {
                    comicVfx.PlayHitReaction(target.transform, heavyImpact: true, isAllyHit: true);
                    comicVfx.ShowComicPopup(target.transform, ComicEffectType.Downed, $"-{damage}!");
                }
            }
            else if (isCrit)
            {
                if (sfxController != null) sfxController.PlayCritical();
                if (comicVfx != null)
                {
                    comicVfx.PlayHitReaction(target.transform, heavyImpact: true, isAllyHit: true);
                    comicVfx.ShowComicPopup(target.transform, ComicEffectType.CriticalHit, $"-{damage}!");
                }
                target.GetComponent<PartyCharacterAnimator>()?.PlayHurt();
            }
            else
            {
                if (sfxController != null) sfxController.PlayHurt();
                if (comicVfx != null)
                {
                    comicVfx.PlayHitReaction(target.transform, heavyImpact: false, isAllyHit: true);
                    comicVfx.ShowComicPopup(target.transform, ComicEffectType.BossHit, $"-{damage}");
                }
                target.GetComponent<PartyCharacterAnimator>()?.PlayHurt();
            }

            var visuals = target.GetComponent<UnitVisuals>();
            if (visuals != null)
                visuals.UpdateVisuals();

            if (memberDowned)
                Debug.Log($"{target.unitName} was downed!");
        }

    }

    // End of the round: effects count down (bleeding, charging, Medkit, Undead...), then the party's turn.
    IEnumerator FinishEnemyTurn()
    {
        if (FindFirstAliveMemberIndex() < 0)
        {
            TriggerDefeat();
            yield break;
        }

        yield return new WaitForSeconds(0.8f);
        yield return EndOfRound();
        if (state == BattleState.WON || state == BattleState.LOST) yield break;

        state = BattleState.PLAYERTURN;
        StartPlayerTurn();
    }
}
