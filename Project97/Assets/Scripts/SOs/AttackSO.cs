using System;
using UnityEngine;

[CreateAssetMenu(menuName = "ScriptableObjects/Attack")]
[Serializable]
public class AttackSO : MoveSO
{
   public Scale damage;
   public Accuracy accuracy;
   public bool ignoresGuard = false;
   public bool catchesDodge = false;
   public bool unblockable = false;
   public bool onlyUsableOnProne = false;
   public int stun;
   public Scale catchesDodgeChance;
   
}
