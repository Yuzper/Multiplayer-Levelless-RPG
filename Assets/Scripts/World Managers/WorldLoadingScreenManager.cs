using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class WorldLoadingScreenManager : MonoBehaviour
{
    public static WorldLoadingScreenManager instance;

    public GameObject LoadingScreen;
    public Image LoadingBarFill;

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
        DontDestroyOnLoad(gameObject);
    }

    // SHOWS THE LOADING SCREEN UNTIL A LOAD THAT SOMETHING ELSE STARTED IS DONE. IT DOES NOT LOAD A SCENE ITSELF,
    // BECAUSE THE NETWORK MANAGER MUST DO THAT (OTHERWISE THE WORLD IS LOADED TWICE)
    public void ShowWhileLoading(AsyncOperation operation)
    {
        StartCoroutine(FollowLoad(operation));
    }

    private IEnumerator FollowLoad(AsyncOperation operation)
    {
        LoadingScreen.SetActive(true);

        while (!operation.isDone)
        {
            // UNITY STOPS AT 0.9 UNTIL THE SCENE IS SWITCHED ON
            LoadingBarFill.fillAmount = Mathf.Clamp01(operation.progress / 0.9f);

            yield return null;
        }

        LoadingScreen.SetActive(false);
    }



}
