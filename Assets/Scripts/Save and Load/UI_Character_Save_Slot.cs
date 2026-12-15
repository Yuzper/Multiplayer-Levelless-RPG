using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class UI_Character_Save_Slot : MonoBehaviour
{
    SaveFileDataWriter saveFileWriter;

    [Header("Game Slot")]
    public CharacterSlot characterSlot;

    [Header("Character Info")]
    public TextMeshProUGUI characterName;
    public TextMeshProUGUI timPlayed;

    private void OnEnable()
    {
        LoadSaveSlots();
    }

    private void LoadSaveSlots()
    {
        saveFileWriter = new SaveFileDataWriter();
        saveFileWriter.saveDataDirectoryPath = Application.persistentDataPath;

        // "NO_SLOT" IS NOT A REAL SLOT, SO THERE IS NOTHING TO SHOW
        if (characterSlot == CharacterSlot.NO_SLOT)
            return;

        saveFileWriter.saveFileName = WorldSaveGameManager.instance.DecideCharacterFileNameBasedOnCharacterSlotBeingUsed(characterSlot);

        // IF THE FILE EXISTS, GET INFORMATION FROM IT
        if (saveFileWriter.CheckToSeeIfFileExists())
        {
            // WE READ THE FILE EVERY TIME THE LIST OPENS, SO A SAVE MADE WHILE PLAYING IS SHOWN WITHOUT RESTARTING THE GAME
            CharacterSaveData characterData = saveFileWriter.LoadSaveFile();

            // A DAMAGED FILE STAYS IN THE LIST, SO IT CAN STILL BE DELETED
            characterName.text = characterData != null ? characterData.characterName : "Damaged Save";
        }
        // IF IT DOES NOT, DISABLE THIS GAMEOBJECT
        else
        {
            gameObject.SetActive(false);
        }
    }

    public void LoadGameFromCharacterSlot()
    {
        WorldSaveGameManager.instance.currentCharacterSlotBeingUsed = characterSlot;
        WorldSaveGameManager.instance.LoadGame();
    }

    public void SelectCurrentSlot()
    {
        TitleScreenManager.instance.SelectCharacterSlot(characterSlot);
    }


}
