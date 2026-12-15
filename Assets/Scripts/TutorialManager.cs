using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TutorialManager : MonoBehaviour
{
    public static TutorialManager instance;

    [Header("Tutorials")]
    public GameObject movementTutorial;
    public GameObject lockOnTutorial;
    public GameObject fightingTutorial;
    public GameObject drawingTutorial;
    public GameObject spellTutorial;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            ShowOrHideTutorials();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    // FOLLOWS THE TUTORIAL SETTING. WHILE WE ARE HIDDEN, TurnTutorialOn STILL KEEPS TRACK OF WHICH HINT IS NEEDED,
    // SO THE RIGHT ONE IS SHOWN WHEN THE PLAYER TURNS THE TUTORIAL BACK ON
    public void ShowOrHideTutorials()
    {
        gameObject.SetActive(Utility_Settings.IsTutorialOn);
    }

    public void TurnTutorialOn(TutorialType tutorialType)
    {
        GameObject tutorialToShow = GetTutorialObject(tutorialType);

        // WHILE WE ARE LOCKED ON THIS IS CALLED EVERY FRAME, SO IF THE TUTORIAL IS ALREADY SHOWING WE LEAVE EVERYTHING AS IT IS
        if (tutorialToShow != null && tutorialToShow.activeSelf) return;

        TurnTutorialOff(movementTutorial);
        TurnTutorialOff(lockOnTutorial);
        TurnTutorialOff(fightingTutorial);
        TurnTutorialOff(drawingTutorial);
        TurnTutorialOff(spellTutorial);

        if (tutorialToShow != null)
        {
            tutorialToShow.SetActive(true);
        }
    }

    // THE HINT FOR EACH SITUATION. NOTE THE FIELD NAMES ARE THE WRONG WAY AROUND IN THE INSPECTOR: "lockOnTutorial" HOLDS THE FIGHT TUTORIAL
    // (ATTACKS AND HOW TO LOCK ON), SHOWN WHEN WE EQUIP A MELEE WEAPON, AND "fightingTutorial" HOLDS THE LOCK ON TUTORIAL, SHOWN WHILE WE ARE LOCKED ON
    private GameObject GetTutorialObject(TutorialType tutorialType)
    {
        switch (tutorialType)
        {
            case TutorialType.Movement:
                return movementTutorial;
            case TutorialType.Melee:
                return lockOnTutorial;
            case TutorialType.LockOn:
                return fightingTutorial;
            case TutorialType.Drawing:
                return drawingTutorial;
            case TutorialType.Spell:
                return spellTutorial;
            default:
                return null;
        }
    }


    public void TurnTutorialOff(GameObject tutorialObject)
    {
        tutorialObject.SetActive(false);
    }


}
