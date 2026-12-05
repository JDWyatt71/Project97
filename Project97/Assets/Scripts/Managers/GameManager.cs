using Assets.Scripts.Components;
using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Services.Analytics;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Core.Environments;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.Text;
using UnityEngine.UI;
using UnityEngine.UnityConsent;

public class GameManager : MonoBehaviour
{
    public static GameManager I {private set; get;}
    public Inventory pInventory { private set; get; }
    private SaveSystem saveSystem = new SaveSystem();
    private UpgradeScreenUI upgradeScreenUI;
    [SerializeField] private List<CharacterSO> cCs;
    public List<CharacterSO> GetCCs()
    {
        return cCs;
    }
    [SerializeField] private HealthBarUI playerHealthBar;
    [SerializeField] private HealthBarUI computerHealthBar;
    [SerializeField] private EndScreenUI endScreenUI;
    private string currentRunId;
    private float runStartTime;
    private int currentLevel = 0;
    private const int maxLevel = 10;
    private int attackAttempt = 0;
    private int attackSuccess = 0;
    private int defendAttempt = 0;
    private int defendSuccess = 0;
    private int hpLeft;
    [SerializeField] private Image computerImage;

    public GameObject pCharacter {private set; get;}
    public Character pC { private set; get; }
    private TurnManager turnManager;
    public int round {private set; get;} = 1;
    public string CurrentRunId => currentRunId;
    public string CurrentSessionId { get; private set; }
    public float moveDelay = 2f;
    public Difficulty difficulty;
    [SerializeField] private Transform pEffectsCT;
    [SerializeField] private Transform cEffectsCT;


    void Awake()
    {
        I = this;
    }
    void Start()
    {
        if (UC.LoadGame()) 
        {
            LoadData();
            RouteToUpgradeScreen(true);
            return;
        }

        TelemetryConsentManager.ApplyConsent(TelemetryConsentManager.IsEnabled());

        currentRunId = Guid.NewGuid().ToString();
        CurrentSessionId = Guid.NewGuid().ToString();
        //CurrentRunId = currentRunId;
        runStartTime = Time.time;
        difficulty = UC.GetDifficulty();

        GameEvents.RaiseRunStarted(currentRunId, difficulty.ToString(), runStartTime, CurrentSessionId);
#if !UNITY_WEBGL || UNITY_EDITOR
        TelemetryLogger.Instance.SaveToJson();
#endif
        Debug.Log("RunStarted event sent;");

        pCharacter = SetupCharacter("Player", AssetsDatabase.I.pCSO, playerHealthBar);
        pC = pCharacter.GetComponent<Character>();
        pInventory = pCharacter.GetComponent<Inventory>();
        pInventory.SetupInventory(difficulty);
        turnManager = gameObject.AddComponent<TurnManager>();
        turnManager.Setup(pC);
        turnManager.RoundComplete += RoundComplete;
        GameEvents.FightEnded += OnFightEnded;
        upgradeScreenUI = GetComponent<UpgradeScreenUI>();
        upgradeScreenUI.UpgradeSelected += UpgradeSelected;

        upgradeScreenUI.DisplayInitialUpgrades();

    }

    private GameObject SetupCharacter(String name, CharacterSO characterSO, HealthBarUI healthBarUI)
    {
        GameObject character = Instantiate(AssetsDatabase.I.characterPf);
        character.name = name;
        character.GetComponent<Character>().Setup(characterSO, (name == "Player") ? pEffectsCT : cEffectsCT);
        healthBarUI.Setup(character.GetComponent<HealthSystem>());
        return character;
    }

    private void RoundComplete(bool playerWon)
    {
        if (!playerWon)
        {
            endScreenUI.DisplayEndScreen("Defeat", round, attackAttempt, attackSuccess, defendAttempt, defendSuccess, hpLeft, runStartTime);
        }
        if(round >= cCs.Count)
        {
            //All rounds complete show victory screen
            endScreenUI.DisplayEndScreen("Victory", round, attackAttempt, attackSuccess, defendAttempt, defendSuccess, hpLeft, runStartTime);
        }
        //Chosen difficulty setting has a savepoint after current round
        if (saveSystem.savePoints[difficulty].Contains(round))
        {
            StartCoroutine(Checkpoint());
        }

        RouteToUpgradeScreen(playerWon);
    }

    private IEnumerator Checkpoint()
    {
        Debug.Log("Save");
        CombatEvents.RaiseLogUpdate("Checkpoint Reached!");
        yield return new WaitForSeconds(1);
        saveSystem.Save(pC, pInventory.GetInventory(), currentLevel, round);
    }

    private void RouteToUpgradeScreen(bool playerWon)
    {
        round++;
        pC.ResetRestActions();
        pC.RemoveAllEffects();
        pC.ResetStun();
        if (playerWon) upgradeScreenUI.DisplayItems(pInventory.GetInventory());
    }
    private void UpgradeSelected()
    {
        //Once upgrade selected at end of a fight, start the next round
        CharacterSO cSO = cCs[round-1];
        Debug.Log(cSO.name);

        GameObject cCharacter = SetupCharacter(cSO.name, cSO, computerHealthBar);
        computerImage.sprite = cSO.sprite;

        if (round != 1) {
            //Passive upgrades between every round apart from start
            pC.ChangeAccuracy(2); pC.ChangeAttack(2); pC.ChangeEvasion(2); pC.ChangeStunGauge(2);
            HealthSystem pHS = pCharacter.GetComponent<HealthSystem>();
            pHS.IncreaseMaxHealth(5);

            //Passive healing inbetween rounds
            float healAmount = pHS.GetHealth() / 10;
            pHS.Heal(Mathf.RoundToInt(healAmount));
        }
     
        bool checkpoint = saveSystem.savePoints[difficulty].Contains(round);
        turnManager.StartFight(cCharacter.GetComponent<Character>(), checkpoint);
    }

    public void PlayerAddItem(ItemSO item, int amount = 1)
    {
        pInventory.AddItem(item, amount);
    }

    private void OnFightEnded(FightResult fightResult)
    {
        currentLevel++;

        fightResult.level = currentLevel;

        attackAttempt += fightResult.AttackAttempts;
        attackSuccess += fightResult.AttackSuccess;
        defendAttempt += fightResult.DefendAttempts;
        defendSuccess += fightResult.DefendSuccess;
        hpLeft = fightResult.HpLeft;

        bool runSucessful = currentLevel >= maxLevel;
        string deathCause = fightResult.HpLeft <= 0 ? "death" : "";

        if (runSucessful || fightResult.HpLeft <= 0)
        {
            RunResult runResult = new RunResult()
            {
                RunId = currentRunId,
                Successful = runSucessful,
                Difficulty = UC.GetDifficulty().ToString(), // can be changed when difficulty selection is done
                RunStartTime = runStartTime,
                RunEndTime = Time.time,
                LevelFinish = currentLevel,
                AttackAttempts = attackAttempt,
                AttackSuccess = attackSuccess,
                DefendAttempts = defendAttempt,
                DefendSuccess = defendSuccess,
                DeathCause = deathCause,
                HpLeft = fightResult.HpLeft,
                sessionID = CurrentSessionId
            };

            GameEvents.RaiseRunEnded(runResult);
        }
    }

    public void LoadData()
    {
        SaveObject loadedSave = saveSystem.Load();

        pCharacter = Instantiate(AssetsDatabase.I.characterPf);
        pCharacter.name = name;
        pC = pCharacter.GetComponent<Character>();
        pC.LoadFromSave(loadedSave.character);
        foreach (MoveSO move in pC.GetAllMoves()) { Debug.Log(move.name); }
        
        playerHealthBar.Setup(pCharacter.GetComponent<HealthSystem>());

        currentLevel = loadedSave.level;
        round = loadedSave.round;
        Debug.Log($"Loaded Save: round={round}");

        pInventory = pCharacter.GetComponent<Inventory>();
        pInventory.LoadFromSave(loadedSave);
        foreach (ItemSO item in pInventory.GetInventory().Keys) { Debug.Log(item); }
        //Debug.Log(pC.ToString());

        turnManager = gameObject.AddComponent<TurnManager>();
        turnManager.Setup(pC);
        turnManager.RoundComplete += RoundComplete;
        GameEvents.FightEnded += OnFightEnded;

        upgradeScreenUI = GetComponent<UpgradeScreenUI>();
        upgradeScreenUI.UpgradeSelected += UpgradeSelected;
    }

    private void OnApplicationQuit()
    {
        GameEvents.RaiseGameQuit(CurrentSessionId);
    }
    public void ReturnHome()
    {
        SceneManager.LoadScene(0);
    }
    public void TMAttemptStartTurn()
    {
        turnManager.AttemptStartTurn();
    }
    [SerializeField] private GameObject instructionsScreenObj;
    public void ShowInstructions()
    {
        instructionsScreenObj.SetActive(true);
    }
    public void HideInstructions()
    {
        instructionsScreenObj.SetActive(false);
    }
}
