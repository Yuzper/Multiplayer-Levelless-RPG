using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.InputSystem;

// THE KEYS THE PLAYER HAS CHOSEN IN THE KEYBINDS TAB OF THE SETTINGS MENU. THEY ARE SAVED ON THIS PC (PlayerPrefs), NOT IN THE CHARACTER SAVE FILES.
// THE DEFAULT KEYS ARE THE BINDINGS IN PlayerControls. EVERY KEYBIND HAS ONE BINDING PER SLOT THERE ("Key", "Alternative" AND "Controller" IN "groups"),
// AND A BINDING WITHOUT A PATH IS A SLOT WITHOUT A KEY
public static class Utility_Keybinds
{
    private const string playerPrefsKey = "Keybinds";

    public static event Action OnKeybindsChanged;
    public static event Action OnIsUsingControllerChanged;

    // TRUE IF THE LAST INPUT CAME FROM A CONTROLLER, SO HINTS CAN SHOW ITS BUTTONS INSTEAD OF KEYS (SET BY PlayerInputManager)
    public static bool IsUsingController { get; private set; }

    // OUR OWN COPY OF THE CONTROLS. IT IS NEVER ENABLED, IT ONLY REMEMBERS WHICH KEYS ARE CHOSEN, SO KEYS CAN ALSO BE CHANGED IN THE MAIN MENU
    private static PlayerControls chosenControls;

    // THE ACTIONS IN PlayerControls THAT BELONG TO EACH KEYBIND, WRITTEN AS "MAP/ACTION" OR "MAP/ACTION:PART" (FOR A PART OF A COMPOSITE, LIKE "up").
    // SOME KEYBINDS NEED MORE THAN ONE: AN ATTACK IS ALSO QUED, AND CHANGING THE LIGHT ATTACK ALSO CHANGES "HOLD CTRL + LIGHT ATTACK"
    private static readonly Dictionary<Keybind, string[]> actionsOfKeybind = new Dictionary<Keybind, string[]>
    {
        { Keybind.MoveForward, new[] { "Player Movement/Movement:up" } },
        { Keybind.MoveBack, new[] { "Player Movement/Movement:down" } },
        { Keybind.MoveLeft, new[] { "Player Movement/Movement:left" } },
        { Keybind.MoveRight, new[] { "Player Movement/Movement:right" } },
        { Keybind.LightAttack, new[] { "Player Actions/MainHandAttack", "Player Actions/Que MainHandAttack", "Player Actions/MainHandHeavyAttack:button", "Player Actions/Que MainHandHeavyAttack:button", "Player Actions/MainHandChargeAttack:button" } },
        { Keybind.HeavyAttack, new[] { "Player Actions/MainHandHeavyAttack", "Player Actions/Que MainHandHeavyAttack", "Player Actions/MainHandChargeAttack" } },
        { Keybind.HeavyAttackModifier, new[] { "Player Actions/MainHandHeavyAttack:modifier", "Player Actions/Que MainHandHeavyAttack:modifier", "Player Actions/MainHandChargeAttack:modifier" } },
        { Keybind.Block, new[] { "Player Actions/OffHandAction" } },
        { Keybind.Dodge, new[] { "Player Actions/Dodge" } },
        { Keybind.Sprint, new[] { "Player Actions/Sprint" } },
        { Keybind.Jump, new[] { "Player Actions/Jump" } },
        { Keybind.LockOn, new[] { "Player Actions/Lock On" } },
        { Keybind.LockOnLeft, new[] { "Player Actions/Seek Left Lock On Target" } },
        { Keybind.LockOnRight, new[] { "Player Actions/Seek Right Lock On Target" } },
        { Keybind.Interact, new[] { "Player Actions/Interact" } },
        { Keybind.SwitchOffHandWeapon, new[] { "Player Actions/ActionNumber1" } },
        { Keybind.SwitchMainHandWeapon, new[] { "Player Actions/ActionNumber2" } },
        { Keybind.DrawRune, new[] { "Player Spellcasting/SpellDraw" } },
        { Keybind.Dance, new[] { "Player Actions/Dance" } },
    };

    [Serializable]
    private class SavedKeybind
    {
        // NAMES INSTEAD OF NUMBERS, SO ADDING TO THE ENUMS LATER NEVER MIXES UP SAVED KEYS
        public string keybind;
        public string slot;
        public string path;
    }

    [Serializable]
    private class SavedKeybinds
    {
        public List<SavedKeybind> keybinds = new List<SavedKeybind>();
    }

    public static void SetIsUsingController(bool isUsingController)
    {
        if (IsUsingController == isUsingController) return;

        IsUsingController = isUsingController;
        OnIsUsingControllerChanged?.Invoke();
    }

    //// READING ////

    public static string GetNameOfKeybind(Keybind keybind)
    {
        switch (keybind)
        {
            case Keybind.MoveForward: return "Move Forward";
            case Keybind.MoveBack: return "Move Back";
            case Keybind.MoveLeft: return "Move Left";
            case Keybind.MoveRight: return "Move Right";
            case Keybind.LightAttack: return "Light Attack / Cast Spell";
            case Keybind.HeavyAttack: return "Heavy Attack";
            case Keybind.HeavyAttackModifier: return "Heavy Attack (hold + Light Attack)";
            case Keybind.Dodge: return "Dodge (tap)";
            case Keybind.Sprint: return "Sprint (hold)";
            case Keybind.LockOn: return "Lock On";
            case Keybind.LockOnLeft: return "Lock On: Left Target";
            case Keybind.LockOnRight: return "Lock On: Right Target";
            case Keybind.SwitchOffHandWeapon: return "Switch Left Weapon";
            case Keybind.SwitchMainHandWeapon: return "Switch Right Weapon";
            case Keybind.DrawRune: return "Draw Rune (hold)";
            default: return keybind.ToString();
        }
    }

    // RUNES ARE DRAWN WITH THE MOUSE, SO THAT KEYBIND HAS NO CONTROLLER SLOT
    public static bool HasSlot(Keybind keybind, KeybindSlot slot)
    {
        return keybind != Keybind.DrawRune || slot != KeybindSlot.Controller;
    }

    // THE CHOSEN KEY AS AN INPUT SYSTEM PATH ("<Keyboard>/space"), OR EMPTY IF THE SLOT HAS NO KEY
    public static string GetPath(Keybind keybind, KeybindSlot slot)
    {
        foreach ((InputAction action, int bindingIndex) in FindBindings(GetChosenControls(), keybind, slot))
        {
            // ALL BINDINGS OF A KEYBIND HAVE THE SAME KEY, SO THE FIRST ONE IS ENOUGH
            return action.bindings[bindingIndex].effectivePath ?? "";
        }

        return "";
    }

    public static string GetNameOfKey(Keybind keybind, KeybindSlot slot)
    {
        return GetNameOfKey(GetPath(keybind, slot));
    }

    // A SHORT NAME FOR A KEY THAT FITS ON A BUTTON, LIKE "Left Shift" OR "Right Mouse"
    public static string GetNameOfKey(string path)
    {
        if (string.IsNullOrEmpty(path)) return "-";

        switch (path)
        {
            case "<Mouse>/leftButton": return "Left Mouse";
            case "<Mouse>/rightButton": return "Right Mouse";
            case "<Mouse>/middleButton": return "Middle Mouse";
            case "<Mouse>/backButton": return "Mouse 4";
            case "<Mouse>/forwardButton": return "Mouse 5";
            case "<Keyboard>/ctrl": return "Ctrl";
        }

        // STICK AND D-PAD DIRECTIONS HAVE TWO PARTS ("<Gamepad>/leftStick/up"), AND ON ITS OWN THE LAST PART WOULD JUST BE CALLED "Up"
        bool isDirection = path.IndexOf('/') != path.LastIndexOf('/');
        InputControl control = isDirection ? null : InputSystem.FindControl(path);

        if (control != null && !string.IsNullOrEmpty(control.displayName))
        {
            // THE CONNECTED CONTROLLER KNOWS WHAT IS PRINTED ON ITS BUTTONS ("A" OR "Cross", "RB" OR "R1")
            if (control.device is Gamepad) return string.IsNullOrEmpty(control.shortDisplayName) ? control.displayName : control.shortDisplayName;

            if (control.displayName.Length == 1)
            {
                // LETTERS FOLLOW THE PLAYER'S KEYBOARD LAYOUT. SIGNS LIKE "," ARE HARD TO READ ON A BUTTON, SO THOSE ARE WRITTEN OUT ("Comma")
                return char.IsLetterOrDigit(control.displayName[0]) ? control.displayName.ToUpperInvariant() : GetWrittenOutName(control.name);
            }
        }

        return InputControlPath.ToHumanReadableString(path, InputControlPath.HumanReadableStringOptions.OmitDevice).Replace("/", " ");
    }

    // "leftBracket" BECOMES "Left Bracket"
    private static string GetWrittenOutName(string controlName)
    {
        string withSpaces = Regex.Replace(controlName, "([a-z])([A-Z])", "$1 $2");
        return char.ToUpperInvariant(withSpaces[0]) + withSpaces.Substring(1);
    }

    // TRUE IF THIS BUTTON IS ONE OF THE KEYS OF THE KEYBIND
    public static bool IsKeyOf(Keybind keybind, InputControl control)
    {
        if (control == null) return false;

        foreach (KeybindSlot slot in Enum.GetValues(typeof(KeybindSlot)))
        {
            string path = GetPath(keybind, slot);

            if (path != "" && InputControlPath.Matches(path, control)) return true;
        }

        return false;
    }

    // TRUE WHILE ANY KEY OF THE KEYBIND IS HELD DOWN
    public static bool IsHeld(Keybind keybind)
    {
        foreach (KeybindSlot slot in Enum.GetValues(typeof(KeybindSlot)))
        {
            string path = GetPath(keybind, slot);

            if (path == "") continue;

            using (InputControlList<InputControl> controls = InputSystem.FindControls(path))
            {
                foreach (InputControl control in controls)
                {
                    if (control.IsPressed()) return true;
                }
            }
        }

        return false;
    }

    //// CHANGING ////

    // GIVES A SLOT A NEW KEY (OR NO KEY, IF THE PATH IS EMPTY) AND SAVES IT. IF OTHER KEYBINDS USED THE KEY THEY LOSE IT, AND WE RETURN WHICH ONES
    public static List<Keybind> SetKey(Keybind keybind, KeybindSlot slot, string path)
    {
        List<Keybind> keybindsThatLostTheirKey = new List<Keybind>();

        foreach (Keybind otherKeybind in actionsOfKeybind.Keys)
        {
            if (CanShareKey(keybind, otherKeybind)) continue;

            foreach (KeybindSlot otherSlot in Enum.GetValues(typeof(KeybindSlot)))
            {
                if (otherKeybind == keybind && otherSlot == slot) continue;
                if (!IsSameKey(path, GetPath(otherKeybind, otherSlot))) continue;

                SetPath(GetChosenControls(), otherKeybind, otherSlot, "");

                // MOVING A KEY BETWEEN THE SLOTS OF ONE KEYBIND IS NOT A LOSS
                if (otherKeybind != keybind) keybindsThatLostTheirKey.Add(otherKeybind);
            }
        }

        SetPath(GetChosenControls(), keybind, slot, path);
        Save();
        OnKeybindsChanged?.Invoke();

        return keybindsThatLostTheirKey;
    }

    public static void ResetToDefaultKeys()
    {
        GetChosenControls().RemoveAllBindingOverrides();
        PlayerPrefs.DeleteKey(playerPrefsKey);
        PlayerPrefs.Save();
        OnKeybindsChanged?.Invoke();
    }

    // GIVES THE CONTROLS WE PLAY WITH THE CHOSEN KEYS
    public static void ApplyTo(PlayerControls playerControls)
    {
        foreach (Keybind keybind in actionsOfKeybind.Keys)
        {
            foreach (KeybindSlot slot in Enum.GetValues(typeof(KeybindSlot)))
            {
                SetPath(playerControls, keybind, slot, GetPath(keybind, slot));
            }
        }
    }

    // THESE ARE MEANT TO BE ON THE SAME KEY (AND ARE BY DEFAULT): DODGE IS A TAP WHERE SPRINT IS A HOLD,
    // AND FOR THE OTHERS OUR WEAPONS DECIDE WHAT THE KEY DOES (SEE "DoesSharedKeyBlock" IN PlayerInputManager)
    private static bool CanShareKey(Keybind a, Keybind b)
    {
        if (a == b) return false;

        return (IsTapOrHold(a) && IsTapOrHold(b)) || (IsDecidedByWeapons(a) && IsDecidedByWeapons(b));
    }

    private static bool IsTapOrHold(Keybind keybind)
    {
        return keybind == Keybind.Dodge || keybind == Keybind.Sprint;
    }

    private static bool IsDecidedByWeapons(Keybind keybind)
    {
        return keybind == Keybind.Block || keybind == Keybind.HeavyAttack || keybind == Keybind.DrawRune;
    }

    private static bool IsSameKey(string path, string otherPath)
    {
        if (string.IsNullOrEmpty(path) || string.IsNullOrEmpty(otherPath)) return false;

        return ArePathsEqual(path, otherPath) || IsEitherSideOf(path, otherPath) || IsEitherSideOf(otherPath, path);
    }

    private static bool ArePathsEqual(string path, string otherPath)
    {
        return string.Equals(path, otherPath, StringComparison.OrdinalIgnoreCase);
    }

    // "<Keyboard>/ctrl" MEANS EITHER CTRL KEY, SO IT IS THE SAME KEY AS BOTH "leftCtrl" AND "rightCtrl"
    private static bool IsEitherSideOf(string path, string otherPath)
    {
        foreach (string key in new[] { "ctrl", "shift", "alt" })
        {
            if (ArePathsEqual(path, "<Keyboard>/" + key))
                return ArePathsEqual(otherPath, "<Keyboard>/left" + key) || ArePathsEqual(otherPath, "<Keyboard>/right" + key);
        }

        return false;
    }

    //// SAVING AND LOADING ////

    private static PlayerControls GetChosenControls()
    {
        if (chosenControls == null)
        {
            chosenControls = new PlayerControls();
            Load();
        }

        return chosenControls;
    }

    // ONLY KEYS THAT DIFFER FROM THE DEFAULTS ARE SAVED
    private static void Save()
    {
        SavedKeybinds savedKeybinds = new SavedKeybinds();

        foreach (Keybind keybind in actionsOfKeybind.Keys)
        {
            foreach (KeybindSlot slot in Enum.GetValues(typeof(KeybindSlot)))
            {
                foreach ((InputAction action, int bindingIndex) in FindBindings(chosenControls, keybind, slot))
                {
                    if (action.bindings[bindingIndex].overridePath != null)
                    {
                        savedKeybinds.keybinds.Add(new SavedKeybind { keybind = keybind.ToString(), slot = slot.ToString(), path = action.bindings[bindingIndex].overridePath });
                    }

                    break;
                }
            }
        }

        PlayerPrefs.SetString(playerPrefsKey, JsonUtility.ToJson(savedKeybinds));
        PlayerPrefs.Save();
    }

    private static void Load()
    {
        string json = PlayerPrefs.GetString(playerPrefsKey, "");

        if (json == "") return;

        try
        {
            foreach (SavedKeybind savedKeybind in JsonUtility.FromJson<SavedKeybinds>(json).keybinds)
            {
                // SKIP KEYBINDS THAT NO LONGER EXIST
                if (Enum.TryParse(savedKeybind.keybind, out Keybind keybind) && Enum.TryParse(savedKeybind.slot, out KeybindSlot slot) && actionsOfKeybind.ContainsKey(keybind))
                {
                    SetPath(chosenControls, keybind, slot, savedKeybind.path);
                }
            }
        }
        catch (ArgumentException exception)
        {
            // JsonUtility THROWS THIS IF THE TEXT IS NOT VALID. THE PLAYER THEN SIMPLY HAS THE DEFAULT KEYS
            Debug.LogWarning("COULD NOT READ THE SAVED KEYBINDS, USING THE DEFAULT KEYS: " + exception.Message);
        }
    }

    private static void SetPath(PlayerControls playerControls, Keybind keybind, KeybindSlot slot, string path)
    {
        foreach ((InputAction action, int bindingIndex) in FindBindings(playerControls, keybind, slot))
        {
            InputBinding binding = action.bindings[bindingIndex];

            if (binding.effectivePath == path) continue;

            if (binding.path == path)
            {
                action.RemoveBindingOverride(bindingIndex);
            }
            else
            {
                action.ApplyBindingOverride(bindingIndex, path);
            }
        }
    }

    private static List<(InputAction action, int bindingIndex)> FindBindings(PlayerControls playerControls, Keybind keybind, KeybindSlot slot)
    {
        List<(InputAction action, int bindingIndex)> foundBindings = new List<(InputAction action, int bindingIndex)>();

        foreach (string actionAndPart in actionsOfKeybind[keybind])
        {
            string[] split = actionAndPart.Split(':');
            string part = split.Length > 1 ? split[1] : "";
            InputAction action = playerControls.asset.FindAction(split[0], true);

            for (int i = 0; i < action.bindings.Count; i++)
            {
                InputBinding binding = action.bindings[i];

                // THE INPUT ACTIONS WINDOW SOMETIMES WRITES GROUPS WITH AN EXTRA ";"
                if (binding.isComposite || binding.groups == null || binding.groups.Trim(';') != slot.ToString()) continue;

                if ((binding.isPartOfComposite ? binding.name : "") == part)
                {
                    foundBindings.Add((action, i));
                }
            }
        }

        return foundBindings;
    }
}
