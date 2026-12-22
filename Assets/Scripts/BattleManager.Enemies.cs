using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

// The enemies of a fight: 1 to 3 separate units, each with its own HP, effects and turn.
// The first is the scene's enemy (bossUnit); the others are copies of it made when a fight needs them,
// so nothing has to be placed in the scene. The player's attacks hit the marked one (click or Tab).
public partial class BattleManager
{
    const int MaxEnemies = 3;

    // Where each enemy stands, for 1, 2 and 3 enemies, from the scene enemy's place. Everyone keeps their
    // full size, so they overlap: the ones further back (higher) are drawn behind.
    static readonly Vector2[][] Formations =
    {
        new[] { Vector2.zero },
        new[] { new Vector2(-1.6f, 0.45f), new Vector2(1.5f, -0.4f) },
        new[] { new Vector2(-2.65f, 0f), new Vector2(-0.3f, 0.95f), new Vector2(1.8f, -0.6f) },
    };

    readonly List<Unit> enemies = new();    // this fight's enemies, also the ones already down
    readonly List<Unit> enemySlots = new(); // bossUnit and its copies, reused on Restart
    readonly HashSet<Unit> bossEnemies = new();
    Unit markedEnemy;
    Vector3 enemyHome;
    EnemyHealthBars enemyBars;

    // The enemy the party's next attack hits.
    Unit Target
    {
        get
        {
            MarkStandingEnemy();
            return markedEnemy;
        }
    }

    // Deflect chances are lower against bosses.
    bool IsBossEnemy(Unit unit) => bossEnemies.Contains(unit);

    static bool IsStanding(Unit unit) => unit != null && !unit.isDowned;

    List<Unit> StandingEnemies() => enemies.FindAll(IsStanding);

    bool AllEnemiesDown() => enemies.Count > 0 && !enemies.Exists(IsStanding);

    static BossAnimator AnimatorOf(Unit unit)
    {
        // A real null when missing, so callers can use "?.".
        return unit != null && unit.TryGetComponent(out BossAnimator animator) ? animator : null;
    }

    // ---- Setting up ----

    // The battle played on its own: the scene's enemy (Experiment 819, a boss) as it is.
    void UseSceneEnemy()
    {
        ClearEnemies();
        if (bossUnit == null) return;
        enemies.Add(bossUnit);
        bossEnemies.Add(bossUnit);
        FinishEnemySetup();
    }

    // hpPercent: the enemies start with this much of their HP (some events weaken them first).
    void LoadEnemies(IReadOnlyList<EnemyDef> defs, int chapter, float hpPercent)
    {
        var known = new List<EnemyDef>();
        foreach (EnemyDef def in defs)
            if (def != null) known.Add(def);
        if (known.Count == 0) { UseSceneEnemy(); return; }
        if (known.Count > MaxEnemies)
        {
            Debug.LogWarning($"A fight lists {known.Count} enemies; only the first {MaxEnemies} fit.");
            known.RemoveRange(MaxEnemies, known.Count - MaxEnemies);
        }

        ClearEnemies();
        if (bossUnit == null) return;
        Vector2[] formation = Formations[known.Count - 1];
        for (int i = 0; i < known.Count; i++)
        {
            EnemyDef def = known[i];
            Unit unit = EnemySlot(i);
            BossAnimator animator = AnimatorOf(unit);
            ApplyEnemyArt(animator, def);
            if (animator != null) animator.ResetToIdle();
            PlaceEnemy(unit, formation[i], formation);

            unit.unitName = def.name; // after the art preset, which sets its own display name
            unit.maxHp = Mathf.Max(1, EnemyBalance.Scale(def.maxHp, GameData.EnemySettings, def, chapter));
            unit.currentHp = Mathf.Max(1, Mathf.RoundToInt(unit.maxHp * Mathf.Clamp(hpPercent, 0f, 100f) / 100f));
            unit.attack = EnemyBalance.Scale(def.attack, GameData.EnemySettings, def, chapter);
            unit.isDowned = false;
            enemies.Add(unit);
            if (def.isBoss) bossEnemies.Add(unit);
        }
        FinishEnemySetup();
    }

    void ClearEnemies()
    {
        enemies.Clear();
        bossEnemies.Clear();
        markedEnemy = null;
        for (int i = 1; i < enemySlots.Count; i++)
            if (enemySlots[i] != null) enemySlots[i].gameObject.SetActive(false);
    }

    Unit EnemySlot(int index)
    {
        if (enemySlots.Count == 0)
        {
            enemySlots.Add(bossUnit);
            enemyHome = bossUnit.transform.localPosition;
        }
        while (enemySlots.Count <= index)
        {
            Unit copy = Instantiate(bossUnit, bossUnit.transform.parent);
            copy.name = $"{bossUnit.name}_{enemySlots.Count + 1}";
            enemySlots.Add(copy);
        }
        enemySlots[index].gameObject.SetActive(true);
        return enemySlots[index];
    }

    // The enemy's sprite, size and animations: its BossAnimator preset in BattleScene.
    void ApplyEnemyArt(BossAnimator animator, EnemyDef def)
    {
        if (animator == null) return;
        if (!Enum.TryParse(def.bossType, out BossType type))
            Debug.LogWarning($"Enemy '{def.id}' has bossType '{def.bossType}', which isn't a BossType; it keeps the scene's art.");
        else if (!animator.ApplyBossPreset(type))
            Debug.LogWarning($"BattleScene has no {type} art preset yet: run Lazulite > Build Enemy Animations.");
    }

    void PlaceEnemy(Unit unit, Vector2 spot, Vector2[] formation)
    {
        unit.transform.localPosition = enemyHome + (Vector3)spot;

        if (!unit.TryGetComponent(out SpriteRenderer sprite)) return;
        sprite.color = Color.white; // after a Restart: it may have been fading out
        int inFront = 0;
        foreach (Vector2 other in formation)
            if (other.y > spot.y) inFront++;
        sprite.sortingOrder = inFront;
    }

    void FinishEnemySetup()
    {
        MarkStandingEnemy();
        if (enemyBars == null) enemyBars = EnemyHealthBars.Create(uiController, SelectionMarker());
        if (enemyBars != null) enemyBars.Show(enemies, IsBossEnemy);
        RefreshEnemyHud();
    }

    // The arrow over the selected hero, reused for the marked enemy.
    SpriteRenderer SelectionMarker()
    {
        foreach (Unit member in partyMembers ?? new List<Unit>())
            if (member != null && member.TryGetComponent(out UnitVisuals visuals) && visuals.SelectionMarker != null)
                return visuals.SelectionMarker;
        return null;
    }

    // ---- The marked enemy ----

    // Keeps the mark on a standing enemy: when the marked one went down, it moves to the next.
    void MarkStandingEnemy()
    {
        if (IsStanding(markedEnemy)) return;
        markedEnemy = enemies.Find(IsStanding) ?? markedEnemy;
        RefreshEnemyHud();
    }

    // Marks an enemy: clicked in the scene, or the next one with Tab.
    public void SelectEnemy(Unit enemy)
    {
        if (state != BattleState.PLAYERTURN || actionInProgress) return;
        if (!IsStanding(enemy) || !enemies.Contains(enemy) || enemy == markedEnemy) return;
        markedEnemy = enemy;
        if (sfxController != null) sfxController.PlaySelectCharacter();
        RefreshEnemyHud();
    }

    public void SelectNextEnemy()
    {
        List<Unit> standing = StandingEnemies();
        if (standing.Count > 1) SelectEnemy(standing[(standing.IndexOf(markedEnemy) + 1) % standing.Count]);
    }

    // The standing enemy at a point: the front one drawn there, or the closest if it's just beside them.
    Unit EnemyAt(Vector2 point)
    {
        Unit front = null, closest = null;
        int frontOrder = int.MinValue;
        float closestDistance = float.MaxValue;
        foreach (Unit enemy in StandingEnemies())
        {
            if (!EnemyHealthBars.TryGetVisibleRect(enemy, out Rect rect) || !rect.Contains(point)) continue;
            float distance = Vector2.Distance(rect.center, point);
            if (distance < closestDistance) { closest = enemy; closestDistance = distance; }

            int order = enemy.GetComponent<SpriteRenderer>().sortingOrder;
            if (order > frontOrder && EnemyHealthBars.IsOnDrawing(enemy, point)) { front = enemy; frontOrder = order; }
        }
        return front != null ? front : closest;
    }

    // ---- During the fight ----

    // The top bar shows the marked enemy, the small bars show everyone.
    void RefreshEnemyHud()
    {
        Unit shown = markedEnemy;
        if (shown != null)
        {
            if (uiController != null) uiController.UpdateBossHUD(shown.unitName, shown.currentHp, shown.maxHp);
            if (bossHpSlider != null)
            {
                bossHpSlider.maxValue = shown.maxHp;
                bossHpSlider.value = shown.currentHp;
            }
        }
        if (enemyBars != null) enemyBars.Refresh(IsStanding(shown) && StandingEnemies().Count > 1 ? shown : null);
    }

    // An enemy ran out of HP: its death animation. In a group it then fades away; alone it stays, as before.
    void EnemyDowned(Unit enemy)
    {
        statuses.Remove(enemy);
        AnimatorOf(enemy)?.PlayDie();
        RefreshEnemyHud();
        if (enemies.Count > 1) StartCoroutine(FadeAway(enemy));
    }

    System.Collections.IEnumerator FadeAway(Unit enemy)
    {
        yield return new WaitForSeconds(1.1f);
        if (!enemy.TryGetComponent(out SpriteRenderer sprite)) yield break;
        for (float t = 0f; t < 0.4f; t += Time.deltaTime)
        {
            sprite.color = new Color(1f, 1f, 1f, 1f - t / 0.4f);
            yield return null;
        }
        sprite.color = Color.clear;
    }

    // For the win screens, e.g. "2x Lazer Drone + Loader Bot".
    string FightName()
    {
        var counts = new Dictionary<string, int>();
        var order = new List<string>();
        foreach (Unit enemy in enemies)
        {
            if (!counts.ContainsKey(enemy.unitName)) { counts[enemy.unitName] = 0; order.Add(enemy.unitName); }
            counts[enemy.unitName]++;
        }

        var name = new StringBuilder();
        foreach (string enemyName in order)
        {
            if (name.Length > 0) name.Append(" + ");
            if (counts[enemyName] > 1) name.Append(counts[enemyName]).Append("x ");
            name.Append(enemyName);
        }
        return name.ToString();
    }
}
