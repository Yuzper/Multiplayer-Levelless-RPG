using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

public class WorldSaveGameManager : MonoBehaviour
{
    public static WorldSaveGameManager instance;

    public PlayerManager player;

    [Header("SAVE/LOAD")]
    [SerializeField] bool saveGame;
    [SerializeField] bool loadGame;

    [Header("World Scene Index")]
    [SerializeField] int worldSceneIndex = 1;

    [Header("Save Data Writer")]
    private SaveFileDataWriter saveFileDataWriter;

    [Header("Current Character Data")]
    public CharacterSlot currentCharacterSlotBeingUsed;
    public CharacterSaveData currentCharacterData;
    private string saveFileName;

    [Header("Character Slots")]
    // ONE ENTRY PER SAVE SLOT, IN THE SAME ORDER AS THE "CharacterSlot" ENUM (ENTRY 0 IS SLOT 01). FILLED FROM THE SAVE FILES WHEN THE GAME STARTS
    public CharacterSaveData[] characterSlots = new CharacterSaveData[numberOfCharacterSlots];

    // "NO_SLOT" IS THE LAST VALUE OF THE ENUM, SO IT IS ALSO THE NUMBER OF REAL SLOTS
    private const int numberOfCharacterSlots = (int)CharacterSlot.NO_SLOT;
    

    private void Awake()
    {
        // THERE CAN ONLY BE ONE INSTANCE OF THIS SCRIPT AT ONE TIME, IF ANOTHER EXISTS, DESTROY IT
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        DontDestroyOnLoad(gameObject);
        LoadAllCharacterProfiles();
    }

    private void Update()
    {
        if (saveGame)
        {
            saveGame = false;
            SaveGame();
        }
        if (loadGame)
        {
            loadGame = false;
            LoadGame();
        }
    }

    public string DecideCharacterFileNameBasedOnCharacterSlotBeingUsed(CharacterSlot characterSlot)
    {
        // "NO_SLOT" IS NOT A REAL SLOT, SO IT HAS NO FILE
        if (!IsRealCharacterSlot(characterSlot))
            return "";

        // SLOT 01 IS SAVED AS "characterSlot_01", SLOT 10 AS "characterSlot_10"
        return "characterSlot_" + ((int)characterSlot + 1).ToString("00");
    }

    // THE SAVE DATA OF A SLOT, AS LOADED WHEN THE GAME STARTED (NULL FOR "NO_SLOT")
    public CharacterSaveData GetCharacterSlotData(CharacterSlot characterSlot)
    {
        if (!IsRealCharacterSlot(characterSlot))
            return null;

        return characterSlots[(int)characterSlot];
    }

    private bool IsRealCharacterSlot(CharacterSlot characterSlot)
    {
        return characterSlot >= CharacterSlot.CharacterSlot_01 && characterSlot < CharacterSlot.NO_SLOT;
    }

    public void AttemptToCreateNewGame()
    {
        saveFileDataWriter = new SaveFileDataWriter();
        saveFileDataWriter.saveDataDirectoryPath = Application.persistentDataPath;

        //  CHECK TO SEE IF WE CAN CREATE A NEW SAVE FILE (CHECK FOR OTHER EXISTING FILES FIRST)
        for (CharacterSlot characterSlot = CharacterSlot.CharacterSlot_01; characterSlot < CharacterSlot.NO_SLOT; characterSlot++)
        {
            saveFileDataWriter.saveFileName = DecideCharacterFileNameBasedOnCharacterSlotBeingUsed(characterSlot);

            if (!saveFileDataWriter.CheckToSeeIfFileExists())
            {
                // IF THIS PROFILE SLOT IS NOT TAKEN, MAKE A NEW ONE USING THIS SLOT.
                currentCharacterSlotBeingUsed = characterSlot;
                currentCharacterData = new CharacterSaveData();
                NewGame();
                return;
            }
        }

        // IF THERE ARE NOT FREE SLOTS, NOTIFY THE PLAYER
        TitleScreenManager.instance.DisplayNoFreeCharacterSlotsPopUp();
    }

    // Temp code in NewGame to decide player stats
    // Temp code in NewGame to delete save files from saves list
    private void NewGame()
    {
        // SAVES THE NEWLY CREATED CHARACTERS STATS, AND ITEMS (WHEN CREATION SCREEN IS ADDED)

        // Temp code
        player.playerNetworkManager.constitution.Value = 25;
        player.playerNetworkManager.intelligence.Value = 25;
        player.playerNetworkManager.endurance.Value = 25;
        player.playerNetworkManager.fortitude.Value = 25;

        SaveGame();
        LoadWorldScene(worldSceneIndex);
        DeleteGame(currentCharacterSlotBeingUsed); // TEMP CODE TO HAVE CLEAN SAVE FILES LIST
    }

    public void LoadGame()
    {
        // LOAD A PREVIOUS FILE, WITH A FILE NAME DEPENDING ON WHICH SLOT WE ARE USING
        saveFileName = DecideCharacterFileNameBasedOnCharacterSlotBeingUsed(currentCharacterSlotBeingUsed);

        saveFileDataWriter = new SaveFileDataWriter();
        // GENERALLY WORKS ON MULTIPLE MACHINE TYPES (Application.persistentDataPath)
        saveFileDataWriter.saveDataDirectoryPath = Application.persistentDataPath;
        saveFileDataWriter.saveFileName = saveFileName;
        currentCharacterData = saveFileDataWriter.LoadSaveFile();

        LoadWorldScene(worldSceneIndex);
    }

    public void SaveGame()
    {
        // SAVE THE CURRENT FILE UNDER A FILE NAME DEPENDING ON WHICH SLOT WE ARE USING
        saveFileName = DecideCharacterFileNameBasedOnCharacterSlotBeingUsed(currentCharacterSlotBeingUsed);

        saveFileDataWriter = new SaveFileDataWriter();
        // GENERALLY WORKS ON MULTIPLE MACHINE TYPES (Application.persistentDataPath)
        saveFileDataWriter.saveDataDirectoryPath = Application.persistentDataPath;
        saveFileDataWriter.saveFileName = saveFileName;

        // PASS THE PLAYERS INFO, FROM GAME, TO THEIR SAVE FILE
        player.SaveGameDataToCurrentCharacterData(ref currentCharacterData);

        // WRITE THAT INFO ONTO A JSON FILE, SAVED TO THIS MACHINE
        saveFileDataWriter.CreateNewCharacteSaveFile(currentCharacterData);
    
    }

    public void DeleteGame(CharacterSlot characterSlot)
    {
        // CHOOSE FILE BASED ON NAME
        saveFileDataWriter = new SaveFileDataWriter();
        saveFileDataWriter.saveDataDirectoryPath = Application.persistentDataPath;
        saveFileDataWriter.saveFileName = DecideCharacterFileNameBasedOnCharacterSlotBeingUsed(characterSlot);

        saveFileDataWriter.DeleteSaveFile();
    }

    // LOAD ALL CHARACTER PROFILES ON DEVICE WHEN STARTING GAME
    private void LoadAllCharacterProfiles()
    {
        saveFileDataWriter = new SaveFileDataWriter();
        saveFileDataWriter.saveDataDirectoryPath = Application.persistentDataPath;

        characterSlots = new CharacterSaveData[numberOfCharacterSlots];

        for (CharacterSlot characterSlot = CharacterSlot.CharacterSlot_01; characterSlot < CharacterSlot.NO_SLOT; characterSlot++)
        {
            saveFileDataWriter.saveFileName = DecideCharacterFileNameBasedOnCharacterSlotBeingUsed(characterSlot);
            characterSlots[(int)characterSlot] = saveFileDataWriter.LoadSaveFile();
        }
    }

    public void LoadWorldScene(int buildIndex)
    {
        string worldScene = SceneUtility.GetScenePathByBuildIndex(buildIndex);

        // "OnLoad" IS CALLED INSIDE "LoadScene", AND GIVES US THE LOAD THAT THE LOADING SCREEN HAS TO FOLLOW
        NetworkSceneManager networkSceneManager = NetworkManager.Singleton.SceneManager;
        networkSceneManager.OnLoad += ShowLoadingScreen;
        networkSceneManager.LoadScene(worldScene, LoadSceneMode.Single);
        networkSceneManager.OnLoad -= ShowLoadingScreen;

        player.LoadGameDataFromCurrentCharacterData(ref currentCharacterData);
    }

    private void ShowLoadingScreen(ulong clientID, string sceneName, LoadSceneMode loadSceneMode, AsyncOperation operation)
    {
        WorldLoadingScreenManager.instance.ShowWhileLoading(operation);
    }

    public int GetWorldSceneIndex()
    {
        return worldSceneIndex;
    }

}
