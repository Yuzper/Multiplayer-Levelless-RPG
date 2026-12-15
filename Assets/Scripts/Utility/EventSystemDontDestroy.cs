using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class EventSystemDontDestroy : MonoBehaviour
{
    public static EventSystemDontDestroy instance;

    private void Awake()
    {
        DontDestroyOnLoad(gameObject);

        if (instance == null)
        {
            instance = this;
        }
        else
        {
            // WE RETURNED TO THE MAIN MENU. THE EVENT SYSTEM WE KEEP STILL HAS A BUTTON OF THE CLOSED ESCAPE MENU SELECTED, WHICH LEAVES A CONTROLLER STUCK,
            // SO SELECT THE FIRST BUTTON OF THIS SCENE INSTEAD
            instance.GetComponent<EventSystem>().SetSelectedGameObject(GetComponent<EventSystem>().firstSelectedGameObject);

            Destroy(gameObject);
        }
    }
}
