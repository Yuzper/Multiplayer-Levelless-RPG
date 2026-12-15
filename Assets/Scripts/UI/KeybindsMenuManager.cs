using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// THE KEYBINDS TAB OF THE SETTINGS MENU. THE ROWS ARE MADE FROM THE "Keybind" ENUM WHEN THE TAB IS OPENED FOR THE FIRST TIME,
// SO A NEW KEYBIND ONLY HAS TO BE ADDED TO THE ENUM AND TO Utility_Keybinds
public class KeybindsMenuManager : MonoBehaviour
{
    public static KeybindsMenuManager instance;

    [Header("Settings Menu")]
    [SerializeField] GameObject settingsMenu;
    [Tooltip("Hidden while the keybinds are shown")]
    [SerializeField] GameObject rowOfSettings;
    [SerializeField] TextMeshProUGUI titleText;
    [SerializeField] Button openKeybindsButton;
    [Tooltip("Every button and text in the keybinds tab is a copy of this button and its text, so they look like the rest of the menu")]
    [SerializeField] Button buttonTemplate;

    [Header("Rebinding")]
    [SerializeField] float secondsToPressAKey = 8;

    private const float rowHeight = 60;
    private const float nameColumnWidth = 0.4f; // PART OF THE ROW, THE SLOTS SHARE THE REST
    private const string defaultHint = "Select a key to change it. Block, Heavy Attack and Draw Rune can share a key: your weapons decide which one it does.";

    private GameObject keybindsMenu;
    private RectTransform viewport;
    private RectTransform content;
    private TextMeshProUGUI hintText;
    private GameObject pressAKeyWindow;
    private TextMeshProUGUI pressAKeyText;
    private Button[,] slotButtons; // [ROW, SLOT], EMPTY WHERE A KEYBIND DOES NOT HAVE THAT SLOT
    private GameObject lastSelected;

    private InputActionRebindingExtensions.RebindingOperation rebindingOperation;

    // TRUE FROM THE MOMENT WE ASK FOR A KEY UNTIL THAT KEY IS RELEASED, SO PRESSING IT NEVER ALSO USES THE MENU
    public bool IsRebinding { get; private set; }
    public bool IsOpen { get { return keybindsMenu != null && keybindsMenu.activeInHierarchy; } }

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

    private void OnDestroy()
    {
        Utility_Keybinds.OnKeybindsChanged -= RefreshKeyNames;
        rebindingOperation?.Dispose();
    }

    private void Update()
    {
        if (IsOpen && !IsRebinding)
        {
            ScrollToSelectedRow();
        }
    }

    //// OPENING AND CLOSING ////

    public void OpenKeybindsMenu()
    {
        if (keybindsMenu == null)
        {
            CreateKeybindsMenu();
            Utility_Keybinds.OnKeybindsChanged += RefreshKeyNames;
        }

        rowOfSettings.SetActive(false);
        keybindsMenu.SetActive(true);
        titleText.text = "Keybinds";
        hintText.text = defaultHint;

        // A CONTROLLER MAY HAVE BEEN CONNECTED SINCE LAST TIME, WHICH CHANGES WHAT ITS BUTTONS ARE CALLED
        RefreshKeyNames();

        // SELECT THE FIRST KEY, SO THE MENU ALSO WORKS WITH A CONTROLLER
        slotButtons[0, 0].Select();
    }

    public void CloseKeybindsMenu()
    {
        if (!IsOpen || IsRebinding) return;

        keybindsMenu.SetActive(false);
        rowOfSettings.SetActive(true);
        titleText.text = "Settings";
        openKeybindsButton.Select();
    }

    private void ResetToDefaultKeys()
    {
        Utility_Keybinds.ResetToDefaultKeys();
        hintText.text = "All keys are back to their defaults.";
    }

    //// REBINDING ////

    private void StartRebinding(Keybind keybind, KeybindSlot slot)
    {
        if (IsRebinding) return;

        bool isControllerSlot = slot == KeybindSlot.Controller;

        if (isControllerSlot && Gamepad.current == null)
        {
            hintText.text = "Connect a controller to choose a button for it.";
            return;
        }

        IsRebinding = true;

        // THE KEY WE ARE WAITING FOR SHOULD NOT ALSO MOVE THROUGH OR PRESS THE MENU. THE WINDOW COVERS THE BUTTONS, SO THE MOUSE CAN NOT CLICK THEM EITHER
        EventSystem.current.sendNavigationEvents = false;
        pressAKeyWindow.SetActive(true);

        if (isControllerSlot)
        {
            pressAKeyText.text = "Press a controller button for\n" + Utility_Keybinds.GetNameOfKeybind(keybind) + "\n\n<size=60%>Start: cancel     Select: remove the button</size>";
        }
        else
        {
            pressAKeyText.text = "Press a key or mouse button for\n" + Utility_Keybinds.GetNameOfKeybind(keybind) + "\n\n<size=60%>Escape: cancel     Delete: remove the key</size>";
        }

        rebindingOperation = new InputActionRebindingExtensions.RebindingOperation()
            .WithExpectedControlType("Button")
            .WithMatchingEventsBeingSuppressed(false) // LET THE KEY THROUGH, OTHERWISE WE CAN NOT SEE WHEN IT IS RELEASED
            .WithCancelingThrough("<Keyboard>/escape")
            .WithTimeout(secondsToPressAKey)
            .OnMatchWaitForAnother(0.1f) // A STICK CAN TOUCH ANOTHER DIRECTION FIRST, SO WAIT A MOMENT FOR THE BEST MATCH
            .WithControlsExcluding("<Keyboard>/anyKey")
            .WithControlsExcluding("<Pointer>/press")
            .WithControlsExcluding("<DualShockGamepad>/leftTriggerButton") // PLAYSTATION TRIGGERS ARE ALSO BUTTONS, BUT "leftTrigger" WORKS ON EVERY CONTROLLER
            .WithControlsExcluding("<DualShockGamepad>/rightTriggerButton")
            .OnApplyBinding((operation, path) => SetKey(keybind, slot, path))
            .OnComplete(operation => StopRebinding(keybind, slot, operation.selectedControl))
            .OnCancel(operation => StopRebinding(keybind, slot, Keyboard.current != null ? Keyboard.current.escapeKey : null));

        if (isControllerSlot)
        {
            rebindingOperation.WithControlsHavingToMatchPath("<Gamepad>");
        }
        else
        {
            rebindingOperation.WithControlsHavingToMatchPath("<Keyboard>").WithControlsHavingToMatchPath("<Mouse>");
        }

        rebindingOperation.Start();
    }

    private void SetKey(Keybind keybind, KeybindSlot slot, string path)
    {
        // START CANCELS ON A CONTROLLER, LIKE ESCAPE DOES ON THE KEYBOARD
        if (path == "<Gamepad>/start") return;

        string nameOfKeybind = Utility_Keybinds.GetNameOfKeybind(keybind);

        if (path == "<Keyboard>/delete" || path == "<Gamepad>/select")
        {
            Utility_Keybinds.SetKey(keybind, slot, "");
            hintText.text = nameOfKeybind + " no longer uses this slot.";
            return;
        }

        List<Keybind> keybindsThatLostTheirKey = Utility_Keybinds.SetKey(keybind, slot, path);

        hintText.text = nameOfKeybind + " is now " + Utility_Keybinds.GetNameOfKey(path) + ".";

        // TELL THE PLAYER IF THE KEY WAS TAKEN FROM SOMETHING ELSE, SO THEY CAN GIVE THAT A NEW ONE
        if (keybindsThatLostTheirKey.Count > 0)
        {
            hintText.text += " It was removed from " + string.Join(" and ", keybindsThatLostTheirKey.ConvertAll(Utility_Keybinds.GetNameOfKeybind)) + ".";
        }
    }

    private void StopRebinding(Keybind keybind, KeybindSlot slot, InputControl pressedControl)
    {
        StartCoroutine(StopRebindingWhenKeyIsReleased(slotButtons[(int)keybind, (int)slot], pressedControl));
    }

    private IEnumerator StopRebindingWhenKeyIsReleased(Button slotButton, InputControl pressedControl)
    {
        // THE OPERATION IS STILL BUSY WHEN IT CALLS US, SO CLEAN IT UP A FRAME LATER
        yield return null;

        rebindingOperation?.Dispose();
        rebindingOperation = null;

        while (pressedControl != null && pressedControl.device.added && pressedControl.IsPressed())
        {
            yield return null;
        }

        // THE MENU SEES THE RELEASE IN THIS FRAME, SO WAIT ONE MORE
        yield return null;

        pressAKeyWindow.SetActive(false);
        IsRebinding = false;

        if (EventSystem.current != null)
        {
            EventSystem.current.sendNavigationEvents = true;
        }

        // CLICKING ON THE WINDOW DESELECTED OUR BUTTON
        slotButton.Select();
    }

    private void RefreshKeyNames()
    {
        foreach (Keybind keybind in Enum.GetValues(typeof(Keybind)))
        {
            foreach (KeybindSlot slot in Enum.GetValues(typeof(KeybindSlot)))
            {
                Button slotButton = slotButtons[(int)keybind, (int)slot];

                if (slotButton != null)
                {
                    slotButton.GetComponentInChildren<TextMeshProUGUI>(true).text = Utility_Keybinds.GetNameOfKey(keybind, slot);
                }
            }
        }
    }

    //// SCROLLING ////

    // A CONTROLLER CAN NOT SCROLL, SO KEEP THE SELECTED ROW IN VIEW
    private void ScrollToSelectedRow()
    {
        GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;

        if (selected == lastSelected) return;

        lastSelected = selected;

        if (selected == null || !selected.transform.IsChildOf(content)) return;

        // THE PARENT OF A SLOT BUTTON IS ITS ROW
        float topOfRow = -((RectTransform)selected.transform.parent).anchoredPosition.y;
        float scrolledDistance = Mathf.Clamp(content.anchoredPosition.y, topOfRow + rowHeight - viewport.rect.height, topOfRow);
        content.anchoredPosition = new Vector2(content.anchoredPosition.x, scrolledDistance);
    }

    //// CREATING THE MENU ////

    private void CreateKeybindsMenu()
    {
        int numberOfRows = Enum.GetValues(typeof(Keybind)).Length;
        int numberOfSlots = Enum.GetValues(typeof(KeybindSlot)).Length;
        slotButtons = new Button[numberOfRows, numberOfSlots];

        RectTransform menu = CreateRect("Keybinds Menu", settingsMenu.transform, Vector2.zero, Vector2.one, new Vector2(60, 20), new Vector2(-60, -200));
        keybindsMenu = menu.gameObject;

        // COLUMN NAMES
        RectTransform columnNames = CreateRect("Column Names", menu, new Vector2(0, 1), Vector2.one, new Vector2(0, -50), new Vector2(-30, 0));
        foreach (KeybindSlot slot in Enum.GetValues(typeof(KeybindSlot)))
        {
            TextMeshProUGUI columnName = CreateText(slot.ToString(), columnNames, 32, TextAlignmentOptions.Center);
            PlaceInColumn(columnName.rectTransform, slot);
        }

        // THE LIST OF KEYBINDS. IT IS TALLER THAN THE MENU, SO IT SCROLLS
        viewport = CreateRect("Viewport", menu, Vector2.zero, Vector2.one, new Vector2(0, 130), new Vector2(-30, -55));
        viewport.gameObject.AddComponent<RectMask2D>();
        viewport.gameObject.AddComponent<Image>().color = Color.clear; // INVISIBLE, BUT IT LETS THE SCROLL WHEEL WORK BETWEEN THE BUTTONS TOO

        content = CreateRect("Content", viewport, new Vector2(0, 1), Vector2.one, Vector2.zero, Vector2.zero);
        content.pivot = new Vector2(0.5f, 1);
        content.sizeDelta = new Vector2(0, numberOfRows * rowHeight);
        content.anchoredPosition = Vector2.zero;

        ScrollRect scrollRect = viewport.gameObject.AddComponent<ScrollRect>();
        scrollRect.viewport = viewport;
        scrollRect.content = content;
        scrollRect.horizontal = false;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.scrollSensitivity = rowHeight / 3; // THE INPUT SYSTEM COUNTS ONE NOTCH OF THE MOUSE WHEEL AS 6, SO THIS IS TWO ROWS PER NOTCH
        scrollRect.verticalScrollbar = CreateScrollbar(menu);

        foreach (Keybind keybind in Enum.GetValues(typeof(Keybind)))
        {
            CreateRow(keybind);
        }

        // HINT AND BUTTONS BELOW THE LIST
        hintText = CreateText(defaultHint, menu, 26, TextAlignmentOptions.Center);
        hintText.enableWordWrapping = true;
        SetRect(hintText.rectTransform, new Vector2(0.22f, 0), new Vector2(0.78f, 0), Vector2.zero, new Vector2(0, 110));

        Button backButton = CreateButton("Back", menu, 40, CloseKeybindsMenu);
        SetRect((RectTransform)backButton.transform, Vector2.zero, new Vector2(0.2f, 0), new Vector2(0, 20), new Vector2(0, 90));

        Button resetButton = CreateButton("Reset Keys", menu, 40, ResetToDefaultKeys);
        SetRect((RectTransform)resetButton.transform, new Vector2(0.8f, 0), new Vector2(1, 0), new Vector2(0, 20), new Vector2(0, 90));

        SetNavigation(backButton, resetButton);
        CreatePressAKeyWindow();
    }

    private void CreateRow(Keybind keybind)
    {
        int rowNumber = (int)keybind;
        RectTransform row = CreateRect(keybind.ToString(), content, new Vector2(0, 1), Vector2.one, Vector2.zero, Vector2.zero);
        row.pivot = new Vector2(0.5f, 1);
        row.sizeDelta = new Vector2(0, rowHeight);
        row.anchoredPosition = new Vector2(0, -rowNumber * rowHeight);

        TextMeshProUGUI nameText = CreateText(Utility_Keybinds.GetNameOfKeybind(keybind), row, 30, TextAlignmentOptions.Left);
        SetRect(nameText.rectTransform, Vector2.zero, new Vector2(nameColumnWidth, 1), new Vector2(20, 0), Vector2.zero);

        foreach (KeybindSlot slot in Enum.GetValues(typeof(KeybindSlot)))
        {
            if (!Utility_Keybinds.HasSlot(keybind, slot)) continue;

            Button slotButton = CreateButton("Key", row, 28, () => StartRebinding(keybind, slot));
            PlaceInColumn((RectTransform)slotButton.transform, slot);

            // THE TEMPLATE IS INVISIBLE UNTIL IT IS SELECTED, BUT AN EMPTY SLOT SHOULD STILL LOOK LIKE SOMETHING WE CAN SELECT
            ColorBlock colors = slotButton.colors;
            colors.normalColor = new Color(0.5f, 0.5f, 0.5f, 1);
            colors.highlightedColor = new Color(0.75f, 0.75f, 0.75f, 1);
            colors.selectedColor = Color.white;
            slotButton.colors = colors;

            slotButtons[rowNumber, (int)slot] = slotButton;
        }
    }

    private void CreatePressAKeyWindow()
    {
        RectTransform window = CreateRect("Press A Key Window", settingsMenu.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        window.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.95f);

        pressAKeyText = CreateText("Press A Key", window, 50, TextAlignmentOptions.Center);
        SetRect(pressAKeyText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        pressAKeyWindow = window.gameObject;
        pressAKeyWindow.SetActive(false);
    }

    private Scrollbar CreateScrollbar(Transform parent)
    {
        RectTransform background = CreateRect("Scrollbar", parent, new Vector2(1, 0), Vector2.one, new Vector2(-15, 130), new Vector2(0, -55));
        background.gameObject.AddComponent<Image>().color = new Color(0.1f, 0.1f, 0.1f, 1);

        RectTransform handle = CreateRect("Handle", background, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Image handleImage = handle.gameObject.AddComponent<Image>();
        handleImage.color = new Color(0.4f, 0.4f, 0.4f, 1);

        Scrollbar scrollbar = background.gameObject.AddComponent<Scrollbar>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.handleRect = handle;
        scrollbar.targetGraphic = handleImage;
        scrollbar.navigation = new Navigation { mode = Navigation.Mode.None };
        return scrollbar;
    }

    // WE DECIDE WHERE A CONTROLLER MOVES TO OURSELVES, BECAUSE AUTOMATIC NAVIGATION CAN ALSO JUMP TO BUTTONS OF THE MENUS BEHIND US
    private void SetNavigation(Button backButton, Button resetButton)
    {
        int lastRow = slotButtons.GetLength(0) - 1;
        int lastSlot = slotButtons.GetLength(1) - 1;

        for (int row = 0; row <= lastRow; row++)
        {
            for (int slot = 0; slot <= lastSlot; slot++)
            {
                if (slotButtons[row, slot] == null) continue;

                Button buttonBelow = FindSlotButton(row + 1, slot, 1);

                if (buttonBelow == null)
                {
                    buttonBelow = slot == lastSlot ? resetButton : backButton;
                }

                SetNavigationOfButton(slotButtons[row, slot],
                    FindSlotButton(row - 1, slot, -1),
                    buttonBelow,
                    slot > 0 ? slotButtons[row, slot - 1] : null,
                    slot < lastSlot ? slotButtons[row, slot + 1] : null);
            }
        }

        SetNavigationOfButton(backButton, FindSlotButton(lastRow, 0, -1), null, null, resetButton);
        SetNavigationOfButton(resetButton, FindSlotButton(lastRow, lastSlot, -1), null, backButton, null);
    }

    private void SetNavigationOfButton(Button button, Button up, Button down, Button left, Button right)
    {
        button.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = up, selectOnDown = down, selectOnLeft = left, selectOnRight = right };
    }

    // THE NEXT BUTTON ABOVE (-1) OR BELOW (1) IN THE SAME COLUMN, SKIPPING ROWS WITHOUT ONE
    private Button FindSlotButton(int row, int slot, int direction)
    {
        while (row >= 0 && row < slotButtons.GetLength(0))
        {
            if (slotButtons[row, slot] != null) return slotButtons[row, slot];

            row += direction;
        }

        return null;
    }

    private void PlaceInColumn(RectTransform rect, KeybindSlot slot)
    {
        float columnWidth = (1 - nameColumnWidth) / slotButtons.GetLength(1);
        float left = nameColumnWidth + (int)slot * columnWidth;
        SetRect(rect, new Vector2(left, 0), new Vector2(left + columnWidth, 1), new Vector2(5, 4), new Vector2(-5, -4));
    }

    private Button CreateButton(string text, Transform parent, float fontSize, UnityAction onClick)
    {
        Button button = Instantiate(buttonTemplate, parent);
        button.name = text;

        // WE ALSO COPIED WHAT THE TEMPLATE DOES WHEN IT IS CLICKED, SO START WITH AN EMPTY LIST
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(onClick);

        TextMeshProUGUI buttonText = button.GetComponentInChildren<TextMeshProUGUI>(true);
        buttonText.text = text;
        buttonText.fontSize = fontSize;
        return button;
    }

    private TextMeshProUGUI CreateText(string text, Transform parent, float fontSize, TextAlignmentOptions alignment)
    {
        TextMeshProUGUI newText = Instantiate(buttonTemplate.GetComponentInChildren<TextMeshProUGUI>(true), parent);
        newText.name = "Text (TMP)";
        newText.text = text;
        newText.fontSize = fontSize;
        newText.alignment = alignment;
        newText.raycastTarget = false;
        return newText;
    }

    private RectTransform CreateRect(string objectName, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        GameObject newObject = new GameObject(objectName, typeof(RectTransform));
        newObject.layer = settingsMenu.layer;
        newObject.transform.SetParent(parent, false);

        RectTransform rect = (RectTransform)newObject.transform;
        SetRect(rect, anchorMin, anchorMax, offsetMin, offsetMax);
        return rect;
    }

    private void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }
}
