using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using Unity.Netcode;
using UnityEngine.UI;
using TMPro;

public class SettingsMenuManager : MonoBehaviour
{
    public static SettingsMenuManager instance;

    [Header("Menus")]
    [SerializeField] public GameObject settingsMenu;

    [Header("Buttons")]
    [SerializeField] Button BackToEscapeMenuButton;
    [SerializeField] Button Settings1;
    [SerializeField] Button Settings2;
    [SerializeField] Button Settings3;

    [Header("Texts of the On/Off Buttons")]
    [SerializeField] TextMeshProUGUI cameraShakeText;
    [SerializeField] TextMeshProUGUI controllerRumbleText;
    [SerializeField] TextMeshProUGUI tutorialText;

    private GameObject selectedBeforeOpening;
    private int frameWeClosedIn = -1;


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

    private void Start()
    {
        DontDestroyOnLoad(gameObject);
    }

    private void Update()
    {
        // ESCAPE (OR B ON A CONTROLLER) GOES ONE STEP BACK: FROM THE KEYBINDS TO THE SETTINGS, AND FROM THE SETTINGS TO THE MENU WE CAME FROM
        if (!settingsMenu.activeSelf || !WasCancelPressed()) return;

        if (KeybindsMenuManager.instance != null && KeybindsMenuManager.instance.IsOpen)
        {
            // DOES NOTHING WHILE A NEW KEY IS BEING CHOSEN, BECAUSE THEN THE BUTTON IS MEANT FOR THAT
            KeybindsMenuManager.instance.CloseKeybindsMenu();
        }
        else
        {
            CloseSettingsMenu();
        }
    }

    private bool WasCancelPressed()
    {
        InputSystemUIInputModule inputModule = EventSystem.current != null ? EventSystem.current.currentInputModule as InputSystemUIInputModule : null;

        return inputModule != null && inputModule.cancel != null && inputModule.cancel.action.WasPressedThisFrame();
    }

    // THE ESCAPE MENU BEHIND US LISTENS TO ESCAPE TOO, BUT SHOULD LEAVE IT TO US WHILE WE ARE OPEN (OR IF THIS ESCAPE IS THE ONE THAT JUST CLOSED US)
    public bool IsUsingEscape()
    {
        return settingsMenu.activeSelf || frameWeClosedIn == Time.frameCount;
    }

    public void OpenSettingsMenu()
    {
        // REMEMBER WHICH BUTTON OPENED US, SO WE CAN SELECT IT AGAIN WHEN WE CLOSE (A CONTROLLER NEEDS A SELECTED BUTTON)
        selectedBeforeOpening = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;

        // OPEN SETTINGS MENU
        settingsMenu.SetActive(true);
        SetMenusBehindUsInteractable(false);
        RefreshTexts();

        // SELECT THE BACK BUTTON FIRST
        BackToEscapeMenuButton.Select();
    }

    // CALLED BY THE CAMERA SHAKE BUTTON
    public void ToggleCameraShake()
    {
        Utility_Settings.IsCameraShakeOn = !Utility_Settings.IsCameraShakeOn;
        RefreshTexts();
    }

    // CALLED BY THE CONTROLLER RUMBLE BUTTON
    public void ToggleControllerRumble()
    {
        Utility_Settings.IsControllerRumbleOn = !Utility_Settings.IsControllerRumbleOn;
        RefreshTexts();
    }

    // CALLED BY THE TUTORIAL BUTTON
    public void ToggleTutorial()
    {
        Utility_Settings.IsTutorialOn = !Utility_Settings.IsTutorialOn;
        RefreshTexts();

        // THE HINTS MAY BE ON THE SCREEN BEHIND US RIGHT NOW
        if (TutorialManager.instance != null) TutorialManager.instance.ShowOrHideTutorials();
    }

    private void RefreshTexts()
    {
        cameraShakeText.text = "Camera Shake: " + (Utility_Settings.IsCameraShakeOn ? "On" : "Off");
        controllerRumbleText.text = "Controller Rumble: " + (Utility_Settings.IsControllerRumbleOn ? "On" : "Off");
        tutorialText.text = "Tutorial: " + (Utility_Settings.IsTutorialOn ? "On" : "Off");
    }

    public void CloseSettingsMenu()
    {
        // CLOSE SETTINGS MENU
        settingsMenu.SetActive(false);
        SetMenusBehindUsInteractable(true);
        frameWeClosedIn = Time.frameCount;

        if (selectedBeforeOpening != null && selectedBeforeOpening.activeInHierarchy)
        {
            EventSystem.current.SetSelectedGameObject(selectedBeforeOpening);
        }
    }

    // WE COVER THE MENU WE CAME FROM, BUT A CONTROLLER CAN SELECT ANY BUTTON THAT IS TURNED ON, EVEN IF IT IS HIDDEN.
    // SO THE BUTTONS OF THAT MENU (LIKE "Connect as Client" AND "Main Menu") ARE TURNED OFF WHILE WE ARE OPEN
    private void SetMenusBehindUsInteractable(bool isInteractable)
    {
        if (EscapeMenuManager.instance != null) SetInteractable(EscapeMenuManager.instance.gameObject, isInteractable);
        if (TitleScreenManager.instance != null) SetInteractable(TitleScreenManager.instance.gameObject, isInteractable);
    }

    private void SetInteractable(GameObject menuCanvas, bool isInteractable)
    {
        if (!menuCanvas.TryGetComponent(out CanvasGroup canvasGroup))
        {
            canvasGroup = menuCanvas.AddComponent<CanvasGroup>();
        }

        canvasGroup.interactable = isInteractable;
    }

}
