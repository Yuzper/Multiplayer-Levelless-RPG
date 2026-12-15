using System;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;

// SHOWS THE KEY THE PLAYER HAS CHOSEN ON A KEY PICTURE (THE "Keybinds" PREFAB, USED IN THE TUTORIALS)
public class UI_Keybind_Label : MonoBehaviour
{
    [SerializeField] TextMeshProUGUI keyText;
    [Tooltip("The text on the key, with names from the Keybind enum where their key should be: \"{HeavyAttackModifier} + {LightAttack}\". Add a slot to prefer that one: \"{Block:Alternative}\". Leave empty to keep the text as it is")]
    [SerializeField] string textWithKeybinds = "";
    [Tooltip("Optional. The text to use instead while playing with a controller, if that does it in another way")]
    [SerializeField] string textForController = "";

    private void OnEnable()
    {
        Utility_Keybinds.OnKeybindsChanged += RefreshText;
        Utility_Keybinds.OnIsUsingControllerChanged += RefreshText;
        RefreshText();
    }

    private void OnDisable()
    {
        Utility_Keybinds.OnKeybindsChanged -= RefreshText;
        Utility_Keybinds.OnIsUsingControllerChanged -= RefreshText;
    }

    private void RefreshText()
    {
        if (string.IsNullOrEmpty(textWithKeybinds)) return;

        string textToShow = Utility_Keybinds.IsUsingController && !string.IsNullOrEmpty(textForController) ? textForController : textWithKeybinds;
        string text = Regex.Replace(textToShow, @"\{(\w+)(?::(\w+))?\}", match => GetShortNameOfKey(match.Groups[1].Value, match.Groups[2].Value));

        // THE KEY PICTURE IS SMALL, SO LONGER TEXTS GET SMALLER LETTERS AND ONE WORD PER LINE (A "+" STAYS BEHIND THE WORD BEFORE IT)
        keyText.fontSize = text.Length <= 2 ? 35 : text.Length <= 5 ? 15 : 12;
        keyText.text = Regex.Replace(text, @" (?!\+)", "\n");
    }

    private string GetShortNameOfKey(string keybindName, string preferredSlotName)
    {
        if (!Enum.TryParse(keybindName, out Keybind keybind))
        {
            Debug.LogError("THERE IS NO KEYBIND CALLED " + keybindName + " (ON THE KEY PICTURE " + name + ")");
            return "?";
        }

        // "Left Mouse" BECOMES "L-Mouse"
        return GetNameOfFirstKey(keybind, preferredSlotName).Replace("Left ", "L-").Replace("Right ", "R-").Replace("Middle ", "M-");
    }

    private string GetNameOfFirstKey(Keybind keybind, string preferredSlotName)
    {
        if (Utility_Keybinds.IsUsingController && Utility_Keybinds.GetPath(keybind, KeybindSlot.Controller) != "")
        {
            return Utility_Keybinds.GetNameOfKey(keybind, KeybindSlot.Controller);
        }

        if (Enum.TryParse(preferredSlotName, out KeybindSlot preferredSlot) && Utility_Keybinds.GetPath(keybind, preferredSlot) != "")
        {
            return Utility_Keybinds.GetNameOfKey(keybind, preferredSlot);
        }

        // OTHERWISE THE FIRST SLOT THAT HAS A KEY
        foreach (KeybindSlot slot in Enum.GetValues(typeof(KeybindSlot)))
        {
            if (Utility_Keybinds.GetPath(keybind, slot) != "") return Utility_Keybinds.GetNameOfKey(keybind, slot);
        }

        return "-";
    }
}
