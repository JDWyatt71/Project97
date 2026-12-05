using System.Collections.Generic;
using UnityEngine;
using System;
using System.Linq;
using Unity.VisualScripting;
public static class UC //Utils Class
{
    private static Difficulty difficulty;
    private static bool load;
    public static bool LoadGame()
    {
        return load;
    }
    public static void SetLoadStatus(bool loadStatus)
    {
        load = loadStatus;
    }
    public static Difficulty GetDifficulty()
    {
        return difficulty;
    }
    public static void SetDifficulty(Difficulty newDifficulty)
    {
        difficulty = newDifficulty;
    }
    public static bool RandomEvent(float moveAccuracy)
    {
        return UnityEngine.Random.value < moveAccuracy;
    }
    public static bool RandomEventPercentage(float moveAccuracy)
    {
        return RandomEvent(moveAccuracy / 100f);
    }
    public static MoveSO GetRandomDefendSO(List<DefendChance> defendChances, List<DefendSO> defendSOs)
    {
        if (defendChances.Count == 0) //If no chances are defined in the scriptable object, then an even chance of each defending move is used for random selection.
        {
            return defendSOs[UnityEngine.Random.Range(0,defendSOs.Count)];
        }

        Dictionary<DefendSO, float> dict = defendChances.ToDictionary(x => x.defendSO, x => x.probability);

        return (MoveSO)GetWeightedRandomItem(dict);
    }
    public static T GetWeightedRandomItem<T>(Dictionary<T, float> dict)
    {
        float totalWeight = 0f;
        foreach (float w in dict.Values) totalWeight += w;
        
        float rand = UnityEngine.Random.Range(0f, totalWeight);
        float cumulative = 0f;

        foreach(KeyValuePair<T, float> kvp in dict)
        {
            cumulative += kvp.Value;
            if(rand <= cumulative) return kvp.Key;
        }
        Debug.Log($"Weighted random failed! Total Probability: {cumulative}, Rand Value: {rand}");
        return dict.Keys.Last();
    }

    public static string CreateScriptableObjectPath(ScriptableObject SO)
    {
        if (SO is AttackSO)
        {
            return $"SOs/AttackSO/{SO.name}";
        }
        if (SO is DefendSO)
        {
            return $"SOs/DefendSO/{SO.name}";
        }
        if (SO is ItemSO)
        {
            return $"SOs/ItemSO/{SO.name}";
        }
        if (SO is UpgradesSO)
        {
            return $"SOs/UpgradesSO/{SO.name}";
        }
        return "";
    }
}