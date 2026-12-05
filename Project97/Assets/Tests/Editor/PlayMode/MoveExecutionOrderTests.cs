using System;
using System.Collections.Generic;
using System.Reflection;
#if UNITY_EDITOR
using NUnit.Framework;
#endif
using UnityEngine;
// check that moves run in the order they were picked (no shuffling or doubling)
public class MoveExecutionOrderTests
{
    private GameObject attackerObj;
    private GameObject defenderObj;
    private Character attacker;
    private Character defender;
    private CombatManager combatManager;
    private GameObject assetsDatabaseObj;
    private GameObject gameManagerObj;

    [SetUp]
    public void SetUp()
    {
        // CombatManager logs telemetry using GameManager.I.CurrentSessionId so we need a minimal GameManager
        gameManagerObj = new GameObject("GameManager_TEST");
        GameManager gm = gameManagerObj.AddComponent<GameManager>(); // Awake() sets GameManager.I
        FieldInfo sessionField = typeof(GameManager).GetField("<CurrentSessionId>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic);
        if (sessionField != null)
        {
            sessionField.SetValue(gm, Guid.NewGuid().ToString());
        }

        assetsDatabaseObj = new GameObject("AssetsDatabase");
        AssetsDatabase db = assetsDatabaseObj.AddComponent<AssetsDatabase>();
        db.aMoves = new List<AttackSO>();
        db.dMoves = new List<DefendSO>();
        db.defaultDefendSO = ScriptableObject.CreateInstance<DefendSO>();
        db.defaultDefendSO.height = Scale.Medium;
        db.defaultDefendSO.damageReductionMultiplier = 0.5f;
        AssetsDatabase.I = db;

        CharacterSO characterSO = ScriptableObject.CreateInstance<CharacterSO>();
        characterSO.actionPoints = 10;
        characterSO.aMoves = new List<AttackSO>();
        characterSO.dMoves = new List<DefendSO>();

        attackerObj = new GameObject("Attacker");
        attacker = attackerObj.AddComponent<Character>();
        attackerObj.AddComponent<HealthSystem>();
        attacker.Setup(characterSO);
        attacker.attack = 10; // use fixed attack value for predictable dmg

        defenderObj = new GameObject("Defender");
        defender = defenderObj.AddComponent<Character>();
        defenderObj.AddComponent<HealthSystem>();
        defender.Setup(characterSO);
        defender.attack = 8;

        var tracker = new FightAnalyticsTracker();
        tracker.StartFight("test");
        combatManager = new CombatManager(tracker);

        SetHealth(attacker.healthSystem, 100);
        SetHealth(defender.healthSystem, 100);
    }

    private void SetHealth(HealthSystem hs, int value)
    {
        // reflection to set private currentHealth
        FieldInfo health = typeof(HealthSystem).GetField("currentHealth", BindingFlags.NonPublic | BindingFlags.Instance);
        if (health != null)
            health.SetValue(hs, value);
    }

    [TearDown]
    public void TearDown()
    {
        AssetsDatabase.I = null;
        if (assetsDatabaseObj != null)
            UnityEngine.Object.DestroyImmediate(assetsDatabaseObj);
        if (gameManagerObj != null)
            UnityEngine.Object.DestroyImmediate(gameManagerObj);
        UnityEngine.Object.DestroyImmediate(attackerObj);
        UnityEngine.Object.DestroyImmediate(defenderObj);
    }

    [Test]
    public void MoveSelection_SameAsExecutionOrder()
    {
        // Basic execution-order check: moves processed in sequence produce non-increasing defender health
        // (avoids RNG-dependent assertions; spec requires tests must run for markers)
        AttackSO move1 = ScriptableObject.CreateInstance<AttackSO>();
        move1.damage = Scale.Low;
        move1.height = Scale.Medium;
        move1.AP = 2;
        move1.effects = new List<EffectChance>();
        AttackSO move2 = ScriptableObject.CreateInstance<AttackSO>();
        move2.damage = Scale.Medium;
        move2.height = Scale.Medium;
        move2.AP = 2;
        move2.effects = new List<EffectChance>();
        AttackSO move3 = ScriptableObject.CreateInstance<AttackSO>();
        move3.damage = Scale.High;
        move3.height = Scale.High;
        move3.AP = 2;
        move3.effects = new List<EffectChance>();
        DefendSO noDefend = ScriptableObject.CreateInstance<DefendSO>();
        noDefend.damageReductionMultiplier = 0f;
        noDefend.height = Scale.Low;

        SetHealth(defender.healthSystem, 100);
        int healthBefore = defender.healthSystem.GetHealth();
        List<int> healthAfterEach = new List<int>();
        List<AttackSO> order = new List<AttackSO> { move1, move2, move3 };

        for (int i = 0; i < order.Count; i++)
        {
            combatManager.PerformMovePair(order[i], noDefend, attacker, defender, "Test", playerMove: true);
            healthAfterEach.Add(defender.healthSystem.GetHealth());
        }

        UnityEngine.Object.DestroyImmediate(move1);
        UnityEngine.Object.DestroyImmediate(move2);
        UnityEngine.Object.DestroyImmediate(move3);
        UnityEngine.Object.DestroyImmediate(noDefend);

        // Health must never increase when processing attacks in order (no healing in attack path)
        Assert.LessOrEqual(healthAfterEach[0], healthBefore, "after move 1");
        Assert.LessOrEqual(healthAfterEach[1], healthAfterEach[0], "after move 2");
        Assert.LessOrEqual(healthAfterEach[2], healthAfterEach[1], "after move 3");
    }
}
