using Assets.Scripts.Components;
using Newtonsoft.Json;
using NUnit.Framework.Internal;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using static UnityEngine.GraphicsBuffer;
[RequireComponent(typeof(HealthSystem))]
public class Character : MonoBehaviour
{
    public HealthSystem healthSystem {private set; get;}
    private int stunGauge;
    private int maxStunGauge;

    private List<AttackSO> aMoves; //Attack moves pool
    public List<AttackSO> GetAMoves()
    {
        return aMoves;
    }
    public void AddAMoves(params AttackSO[] attackSOs) //Automatically wraps single item to array
    {
        aMoves.AddRange(attackSOs);
    }
    private List<DefendSO> dMoves; //Defensive moves pool

    public List<DefendSO> GetDMoves()
    {
        return dMoves;
    }
    public void AddDMoves(params DefendSO[] defendSOs) 
    {
        dMoves.AddRange(defendSOs);
    }
    public List<MoveSO> GetAllMoves()
    {
        List<MoveSO> allMoves = new List<MoveSO>(aMoves);
        allMoves.AddRange(dMoves);
        return allMoves;
    }
    private int baseActionPoints;
    public int actionPoints {private set; get;}
    public void ChangeActionPoints(int amount)
    {
        baseActionPoints += amount;
        baseActionPoints = Mathf.Max(10, baseActionPoints); //Max AP is 10
    }
    private Inventory inventory;
    private int baseAttack;
    public int attack;
    public void ChangeAttack(int amount)
    {
        baseAttack += amount;
    }
    private float baseAccuracy;
    public float accuracy {private set; get;}
    public void ChangeAccuracy(float amount)
    {
        baseAccuracy += amount;
    }
    private float baseEvasion;
    public float evasion {private set; get;}
    public void ChangeEvasion(float amount)
    {
        baseEvasion += amount;
    }



    public int bonusAttack=0;
    public void ChangeBonusAttack(int amount)
    {
        bonusAttack += amount;
    }
    private float bonusAccuracy=0;
    public void ChangeBonusAccuracy(float amount)
    {
        bonusAccuracy += amount;
    }
    private float bonusEvasion=0;
    public void ChangeBonusEvasion(float amount)
    {
        bonusEvasion += amount;
    }
    public int bonusActionPoints = 0;
    public void ChangeBonusAP(int amount)
    {
        bonusActionPoints += amount;
    }



    public int GetAttack()
    {
        return attack;
    }
    public int GetBaseAttack()
    {
        return baseAttack;
    }
    public float GetBaseAccuracy()
    {
        return baseAccuracy;
    }
    public float GetBaseEvasion()
    {
        return baseEvasion;
    }
    public int GetBaseActionPoints()
    {
        return baseActionPoints;
    }
    public CharacterSO cSO {private set; get;}
    public int restAction {private set; get;}

    public void TryUseRestAction()
    {
        if(restAction > 0)
        {
            restAction -= 1;
            int healAmount = Mathf.CeilToInt(healthSystem.GetMaxHealth() * 0.03f); //Heal 3% of max health
            healthSystem.Heal(healAmount); 
            CombatUI.I.ShowNumberPopup(healAmount, this, true);
            Debug.Log("Rest Action");
        }
    }
    public void ResetRestActions()
    {
        restAction = 3;
    }
    public void Setup(CharacterSO characterSO, Transform effectsContainerTransform = default)
    {
        cSO = characterSO;

        healthSystem = GetComponent<HealthSystem>();
        healthSystem.Setup(characterSO.hitPoints);
        SetupMoves(characterSO.aMoves, characterSO.dMoves, characterSO.sameMovesAsPlayer);
        //inventory.SetupInventory(Difficulty difficulty);
        baseAttack = characterSO.attack;
        baseAccuracy = characterSO.accuracy;
        baseEvasion = characterSO.evasion;
        baseActionPoints = characterSO.actionPoints;
        stunGauge = characterSO.stunGauge;
        maxStunGauge = characterSO.stunGauge;
        //ResetBonusStats();

        ResetCurrentStats();
        ResetRestActions();

        gameObject.AddComponent<EffectsUI>().Setup(this, effectsContainerTransform);
    }
    public void LoadFromSave(CharacterSave characterSave, Transform effectsContainerTransform = default)
    {
        healthSystem = GetComponent<HealthSystem>();
        healthSystem.Setup(characterSave.healthSave);
        aMoves = new List<AttackSO>();
        dMoves = new List<DefendSO>();
        foreach (string path in characterSave.aMoves)
        {
            //Debug.Log(path);
            AttackSO aSO = (AttackSO) Resources.Load(path);
            AddAMoves(aSO);
        }
        foreach (string path in characterSave.dMoves)
        {
            DefendSO dSO = (DefendSO) Resources.Load(path);
            AddDMoves(dSO);
        }

        foreach (AttackSO attackSO in aMoves) { Debug.Log(attackSO.name); }
        SetupMoves(aMoves, dMoves, false);
        //inventory.SetupInventory(Difficulty difficulty);
        baseAttack = characterSave.attack;
        baseAccuracy = characterSave.accuracy;
        baseEvasion = characterSave.evasion;
        baseActionPoints = characterSave.actionPoints;
        stunGauge = characterSave.maxStunGauge;
        maxStunGauge = characterSave.maxStunGauge;
        //ResetBonusStats();

        ResetCurrentStats();
        ResetRestActions();

        gameObject.AddComponent<EffectsUI>().Setup(this, effectsContainerTransform);
    }

    private void ResetCurrentStats()
    {
        accuracy = baseAccuracy + bonusAccuracy;
        evasion = baseEvasion + bonusEvasion;
        actionPoints = baseActionPoints + bonusActionPoints;
        attack = baseAttack + bonusAttack;
    }

    public void ResetBonusStats()
    {
        bonusAccuracy = 0;
        bonusAttack = 0;
        bonusActionPoints = 0;
        bonusEvasion = 0;
    }
    private void TrySetActionPoints(int amount)
    {
        //Prone effect sets action points to 0 to skip turn, therefore if turn has been skipped do not update action points
        //from another effect.
        //this may cause issues when prone interacts with bind.
        if(actionPoints != 0) actionPoints = amount;  
    }
    private void SetupMoves(List<AttackSO> initialAMoves, List<DefendSO> initialDMoves, bool sameMovesAsPlayer)
    {
        if (sameMovesAsPlayer)
        {
            //Copy the player's current moves to this character
            aMoves = new List<AttackSO>(GameManager.I.pC.GetAMoves());
            dMoves = new List<DefendSO>(GameManager.I.pC.GetDMoves());        
        }
        else{
            //Copy the character's starting moves to this character
            aMoves = new List<AttackSO>(initialAMoves);
            dMoves = new List<DefendSO>(initialDMoves);
        }

    }
    #region Effects
    private Dictionary<Effect, EffectData> effects = new Dictionary<Effect, EffectData>();
    public event Action<Dictionary<Effect, EffectData>> OnEffectsChanged;
    public void RemoveAllEffects()
    {
        effects = new Dictionary<Effect, EffectData>();
        OnEffectsChanged?.Invoke(effects);
    }
    public void AddEffect(Effect effect, Scale height)
    {
        Debug.Log($"effect: {effect} {(int)effect}");
        effects[effect] = new EffectData(EffectDefaults.Durations[effect], AssetsDatabase.I.effectsSprites[(int)effect], height);
        OnEffectsChanged?.Invoke(effects);
    }
    public EffectData TryGetEffect(Effect effect)
    {
        return effects.TryGetValue(effect, out EffectData data) ? data : null;
    }
    /// <summary>
    /// At start of each turn, TurnManager calls for each Character
    /// </summary>
    public void HealEffects()
    {
        effects.Clear();
        OnEffectsChanged?.Invoke(effects);
    }
    public void DoEffects()
    {
        ResetCurrentStats();
        foreach (Effect effect in effects.Keys.ToList()) //Loops through a copy, so safe to modify dictionary in this loop
        {
            print(effect);
            DoEffect(effect);
            //print("evasion: " + evasion + " effect: " + effect);
            effects[effect].duration -= 1;
            if (effects[effect].duration == 0) //Doesn't remove -1 or below which signifies unlimited
            {
                RemoveEffect(effect);
                print("effect removed: "+effect);

            }
        }
    }

    private void RemoveEffect(Effect effect)
    {
        effects.Remove(effect);
        OnEffectsChanged?.Invoke(effects);
    }

    private void DoEffect(Effect effect)
    {
        switch (effect)
        {
            case Effect.AdrenalineRush:
                TrySetActionPoints(actionPoints+2);
                break;

            case Effect.Enraged:
                accuracy -= 0.2f * baseAccuracy;
                attack += Mathf.CeilToInt(0.1f * baseAttack);
                break;

            case Effect.Blindness:
                accuracy -= 0.1f * baseAccuracy;
                evasion -= 0.1f * baseEvasion;
                break;

            case Effect.Slow:
                evasion -= 0.15f * baseEvasion;
                break;

            case Effect.Bind:
                break;

            case Effect.Wind:
                TrySetActionPoints(Mathf.CeilToInt(baseActionPoints / 3));
                break;

            case Effect.Prone:
                //TrySetActionPoints(0);
                break;

            case Effect.BrokenBones:
                //Does nothing at start of turn
                break;

            case Effect.Bleed: //need a log print for bleed damage too
                healthSystem.TakeDamage(5);
                Debug.Log("5 damage taken to bleed effect");

                break;


            case Effect.Stun:
                TrySetActionPoints(1);
                evasion -= 0.7f * baseEvasion;
                //this will probably cause issues
                break;

            default:
                Debug.LogError($"{effect} not defined");
                break;
        }
    }
    public List<(string, int)> DoBind(float binderAttack)
    {
        List<(string, int)> bindlog = new List<(string, int)>();
        float bindDPercentage=0.03f;
        Debug.Log("bind case");
        for (int i = 0; i < 4; i++)
        {
            if (healthSystem.GetHealth() <= 0) break;
            if (i >= 2)
            {
                float escapeChance = 1-(((evasion - binderAttack) / 100f) + 0.5f);
                Debug.Log(UC.RandomEvent(escapeChance)+" " +escapeChance);
                if (UC.RandomEvent(((evasion - binderAttack) / 100f) + 0.5f))
                {
                    //CombatEvents.RaiseLogUpdate($"{this.name} breaks out of grapple!");
                    bindlog.Add(($"{this.name} breaks out of grapple!", -1));
                    break;
                }
            }
            int bindDamage = Mathf.CeilToInt(bindDPercentage * healthSystem.GetMaxHealth());
            Debug.Log("bindDamage: " + bindDamage);
            bindDPercentage += 0.03f;
            if (healthSystem.GetHealth() <= 0) break;
            bindlog.Add(($"{this.name} is grappled", bindDamage));
        }
        return bindlog;
    }
    #region Stun
    public int GetStunGauge()
    {
        return maxStunGauge;
    }
    public void AddStun(int amount)
    {
        stunGauge -= amount;
    }

    public void ResetStun()
    {
        stunGauge = maxStunGauge;
    }

    public void HealStun()
    {
        stunGauge = Math.Min(stunGauge+=5, maxStunGauge);
    }

    public bool CheckStun()
    {
        if (stunGauge <= 0)
        {
            AddEffect(Effect.Stun, Scale.None);
            ResetStun();
            return true;
        }
        return false;
    }

    public void ChangeStunGauge(int amount)
    {
        maxStunGauge += amount;
        ResetStun();
    }
    #endregion

    #endregion
}
