using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class WorldLoadingScreenManager : MonoBehaviour
{
    public static WorldLoadingScreenManager instance;

    public GameObject LoadingScreen;
    public Image LoadingBarFill;

    [Header("Random Background")]
    [SerializeField] Image backgroundImage;
    [Tooltip("Every time the loading screen is shown, it picks one of these. New pictures have to be added here too")]
    [SerializeField] Sprite[] backgroundSprites;

    public bool IsShowing { get { return LoadingScreen.activeSelf; } }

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

    // WAIT FOR THIS BEFORE STARTING A LOAD. THE GAME CAN FREEZE AS SOON AS A LOAD STARTS, SO IF WE SHOW THE LOADING SCREEN AFTER THAT,
    // THE PLAYER LOOKS AT A FROZEN MENU UNTIL THE LOAD IS ALMOST DONE
    public IEnumerator ShowBeforeLoading()
    {
        ChooseRandomBackground();
        LoadingBarFill.fillAmount = 0;
        LoadingScreen.SetActive(true);

        // GIVE UNITY TWO FRAMES TO REALLY DRAW IT
        yield return null;
        yield return null;
    }

    public void Hide()
    {
        LoadingScreen.SetActive(false);
    }

    // KEEPS THE LOADING SCREEN UP UNTIL A LOAD THAT SOMETHING ELSE STARTED IS DONE. IT DOES NOT LOAD A SCENE ITSELF,
    // BECAUSE THE NETWORK MANAGER MUST DO THAT (OTHERWISE THE WORLD IS LOADED TWICE)
    public void HideWhenLoaded(AsyncOperation operation)
    {
        StartCoroutine(FollowLoad(operation));
    }

    private IEnumerator FollowLoad(AsyncOperation operation)
    {
        while (!operation.isDone)
        {
            // UNITY STOPS AT 0.9 UNTIL THE SCENE IS SWITCHED ON
            LoadingBarFill.fillAmount = Mathf.Clamp01(operation.progress / 0.9f);

            yield return null;
        }

        Hide();
    }

    private void ChooseRandomBackground()
    {
        // WITHOUT ANY PICTURES WE KEEP THE ONE THAT IS ALREADY ON THE LOADING SCREEN
        if (backgroundSprites.Length == 0) return;

        backgroundImage.sprite = backgroundSprites[Random.Range(0, backgroundSprites.Length)];
    }

}
