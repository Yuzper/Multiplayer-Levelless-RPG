using UnityEngine;

// THE CHOICES THE PLAYER MAKES IN THE SETTINGS MENU (KEYS ARE IN Utility_Keybinds). THEY ARE SAVED ON THIS PC (PlayerPrefs), NOT IN THE CHARACTER SAVE FILES.
// EVERY SETTING IS ON UNTIL THE PLAYER TURNS IT OFF
public static class Utility_Settings
{
    private const string cameraShakeKey = "Camera Shake";
    private const string controllerRumbleKey = "Controller Rumble";
    private const string tutorialKey = "Tutorial";

    public static bool IsCameraShakeOn
    {
        get { return IsOn(cameraShakeKey); }
        set { Save(cameraShakeKey, value); }
    }

    public static bool IsControllerRumbleOn
    {
        get { return IsOn(controllerRumbleKey); }
        set { Save(controllerRumbleKey, value); }
    }

    public static bool IsTutorialOn
    {
        get { return IsOn(tutorialKey); }
        set { Save(tutorialKey, value); }
    }

    // PlayerPrefs CAN NOT SAVE A BOOL, SO 1 MEANS ON AND 0 MEANS OFF
    private static bool IsOn(string key)
    {
        return PlayerPrefs.GetInt(key, 1) == 1;
    }

    private static void Save(string key, bool isOn)
    {
        PlayerPrefs.SetInt(key, isOn ? 1 : 0);
        PlayerPrefs.Save();
    }
}
