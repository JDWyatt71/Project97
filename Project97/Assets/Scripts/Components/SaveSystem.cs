using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Assets.Scripts.Components
{
    public class SaveSystem : MonoBehaviour
    {
        public Dictionary<Difficulty, ArrayList> savePoints = new Dictionary<Difficulty, ArrayList>() 
        {
            {Difficulty.Easy, new ArrayList() {3, 6, 9} },
            {Difficulty.Normal, new ArrayList() {1, 4, 8 } },
            {Difficulty.Hard, new ArrayList() { } }
        };
       
        public void Save(Character character, Dictionary<ItemSO, int> inventory, int level, int round)
        {
            SaveObject saveObject = new SaveObject(character, inventory, level, round);
            string json = JsonUtility.ToJson(saveObject);

            string persistentfolderPath = Path.Combine(Application.persistentDataPath, "Saves");
            if (!Directory.Exists(persistentfolderPath))
            {
                Directory.CreateDirectory(persistentfolderPath);
                Debug.Log($"Created folder for saves: {persistentfolderPath}");
            }
            string savePath = Path.Combine(persistentfolderPath, $"save.json");
            string exeSave = Path.Combine(Directory.GetParent(Application.dataPath).FullName, $"Saves/save.json");

            //Debug.Log(json);
            File.WriteAllText(savePath, json);
            File.WriteAllText(exeSave, json);
        }

        

        public SaveObject Load()
        {
            string json = File.ReadAllText(Path.Combine(Directory.GetParent(Application.dataPath).FullName, $"Saves/save.json"));
            SaveObject saveObject = JsonUtility.FromJson<SaveObject>(json);
            return saveObject;
        }

        public void Erase()
        {
            string persistentfolderPath = Path.Combine(Application.persistentDataPath, "Saves");
            if (!Directory.Exists(persistentfolderPath))
            {
                Directory.CreateDirectory(persistentfolderPath);
                Debug.Log($"Created folder for saves: {persistentfolderPath}");
            }
            string savePath = Path.Combine(persistentfolderPath, $"save.json");
            string exeSave = Path.Combine(Directory.GetParent(Application.dataPath).FullName, $"Saves/save.json");

            File.WriteAllText(savePath, "");
            File.WriteAllText(exeSave, "");
        }

        public bool SaveExists()
        {
            string persistentfolderPath = Path.Combine(Application.persistentDataPath, "Saves");
            if (!Directory.Exists(persistentfolderPath))
            {
                return false;
            }
            string savePath = Path.Combine(persistentfolderPath, $"save.json");
            string saveData = File.ReadAllText(savePath);
            return saveData.Trim() != "";
        }

        void Start()
        {

        }
    }

    public class SaveObject
    {
        public CharacterSave character;
        public List<string> inventoryItems;
        public List<int> inventoryQties;
        public int level;
        public int round;

        public SaveObject(Character character, Dictionary<ItemSO, int> inventory, int level, int round)
        {
            //Write paths of items in inventory to json
            this.character = new CharacterSave(character);
            this.inventoryItems = new List<string>(inventory.Keys.ToList<ItemSO>().Select(x => UC.CreateScriptableObjectPath(x)));
            this.inventoryQties = inventory.Values.ToList<int>();
            this.level = level;
            this.round = round;
        }
    }
    [Serializable]
    public class HealthSave
    {
        public int maxHealth;
        public int currentHealth;
        public HealthSave(HealthSystem healthSystem)
        {
            this.maxHealth = healthSystem.GetMaxHealth();
            this.currentHealth = healthSystem.GetHealth();
        }
    }
    [Serializable]
    public class CharacterSave
    {
        public HealthSave healthSave; 
        public int maxStunGauge;
        public List<string> aMoves;
        public List<string> dMoves;
        public int attack;
        public float accuracy;
        public float evasion;
        public int actionPoints;
        public List<Effect> effects;
        public CharacterSave(Character character)
        {
            this.healthSave = new HealthSave(character.healthSystem);
            this.maxStunGauge = character.GetStunGauge();
            this.attack = character.GetBaseAttack();
            this.accuracy = character.GetBaseAccuracy();
            this.evasion = character.GetBaseEvasion();
            this.actionPoints = character.GetBaseActionPoints();
            this.aMoves = new List<string>(character.GetAMoves().Select(x => UC.CreateScriptableObjectPath(x)));
            this.dMoves = new List<string>(character.GetDMoves().Select(x => UC.CreateScriptableObjectPath(x)));
        }
    }


}