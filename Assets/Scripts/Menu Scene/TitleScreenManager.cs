using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class TitleScreenManager : MonoBehaviour
{
    public static TitleScreenManager instance;

    [Header("Menus")]
    [SerializeField] GameObject titleScreenMainMenu;
    [SerializeField] GameObject titleScreenLoadMenu;

    [Header("Buttons")]
    [SerializeField] Button pressStartButton;
    [SerializeField] Button loadMenuReturnButton;
    [SerializeField] Button mainMenuNewGameButton;
    [SerializeField] Button mainMenuLoadGameButton;
    [SerializeField] Button mainMenuSettingsButton;
    [SerializeField] Button mainMenuExitGameButton;
    [SerializeField] Button deleteCharacterPopUpConfirmButton;

    [Header("Pop Ups")]
    [SerializeField] GameObject noCharacterSlotsPopUp;
    [SerializeField] Button noCharacterSlotsOkayButton;
    [SerializeField] GameObject deleteCharacterSlotPopUp;

    [Header("Save Slots")]
    public CharacterSlot currentSelectedSlot = CharacterSlot.NO_SLOT;


    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Update()
    {
        // THE BUTTON SAYS "PRESS START", SO THE START BUTTON OF A CONTROLLER PRESSES IT TOO (NOT ONLY A, LIKE IN THE OTHER MENUS)
        if (pressStartButton.gameObject.activeInHierarchy && Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame)
        {
            pressStartButton.onClick.Invoke();
        }
    }

    public void StartNetworkAsHost()
    {
        // LET PLAYERS ON OTHER PCS JOIN, NOT JUST ONES ON THIS PC
        Utility_NetworkConnection.SetHostToAcceptPlayersFromOtherPCs();
        NetworkManager.Singleton.StartHost();
    }

    public void StartNewGame()
    {
        WorldSaveGameManager.instance.AttemptToCreateNewGame();
    }

    // THE BUTTON CALLS US INSTEAD OF THE SETTINGS MENU ITSELF. THE SETTINGS MENU OF THE FIRST TIME WE WERE HERE IS KEPT AND THE ONE OF THIS SCENE IS DESTROYED,
    // SO AFTER RETURNING FROM A GAME THE BUTTON WOULD CALL ONE THAT IS GONE
    public void OpenSettingsMenu()
    {
        SettingsMenuManager.instance.OpenSettingsMenu();
    }

    public void OpenLoadGameMenu()
    {
        // CLOSE MAIN MENU (THIS USED TO DISABLE THE LOAD MENU INSTEAD, SO THE MAIN MENU STAYED VISIBLE BEHIND IT)
        titleScreenMainMenu.SetActive(false);

        // OPEN LOAD MENU
        titleScreenLoadMenu.SetActive(true);

        // SELECT THE RETURN BUTTON FIRST
        loadMenuReturnButton.Select();
    }

    public void CloseLoadGameMenu()
    {
        // CLOSE MAIN MENU
        titleScreenLoadMenu.SetActive(false);

        // OPEN LOAD MENU
        titleScreenMainMenu.SetActive(true);

        // SELECT THE RETURN BUTTON FIRST
        mainMenuLoadGameButton.Select();
    }

    public void DisplayNoFreeCharacterSlotsPopUp()
    {
        noCharacterSlotsPopUp.SetActive(true);
        noCharacterSlotsOkayButton.Select();
    }

    public void CloseNoFreeCharacterSlotsPopUp()
    {
        noCharacterSlotsPopUp.SetActive(false);
        mainMenuNewGameButton.Select();
    }

    // CHARACTER SLOTS
    public void SelectCharacterSlot(CharacterSlot characterSlot)
    {
        currentSelectedSlot = characterSlot;
    }
    
    public void SelectNoSlot()
    {
        currentSelectedSlot = CharacterSlot.NO_SLOT;
    }

    public void AttemptToDeleteCharacterSlot()
    {
        if (currentSelectedSlot != CharacterSlot.NO_SLOT)
        {
            deleteCharacterSlotPopUp.SetActive(true);
            deleteCharacterPopUpConfirmButton.Select();
        }
    }

    public void DeleteCharacterSlot()
    {
        deleteCharacterSlotPopUp.SetActive(false);
        WorldSaveGameManager.instance.DeleteGame(currentSelectedSlot);

        // WE DISABLE AND THEN ENABLE THE LOAD MENU, TO REFRESH THE SLOTS (The deleted slots will now become inactive)
        titleScreenLoadMenu.SetActive(false);
        titleScreenLoadMenu.SetActive(true);

        loadMenuReturnButton.Select();
    }

    public void CloseDeleteCharacterPopUp()
    {
        deleteCharacterSlotPopUp.SetActive(false);
        loadMenuReturnButton.Select();
    }

    public void ExitGameFunction()
    {
        #if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
        #else
                Application.Quit();
        #endif
    }
}
