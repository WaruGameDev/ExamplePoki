using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// Example integration of the Poki SDK following the current Poki requirements:
/// - the SDK is initialized as early as possible and gameLoadingFinished() is
///   called once the game is really playable,
/// - gameplayStart() only fires on player input, gameplayStop() on every
///   interruption (ad, pause, focus loss),
/// - the same event never fires twice in a row,
/// - audio is muted and the game is paused while an ad is playing,
/// - there is no internal ad timer: Poki decides the ad frequency,
/// - runtime errors are forwarded to Poki with captureError().
/// </summary>
public class PokiManager : MonoBehaviour
{
    //singleton to accesss from other clasess
    public static PokiManager instance;
    // bool to prevent repeat gameplay events
    public bool gameplayOnGoing;
    // bool to prevent restart the sdk
    public bool pokiSDKIsReady;

    [Header("Buttons")] public CanvasGroup buttonPanel;
    [Header("Audio example")] public AudioMixerGroup audioMasterMixer;
    [Header("Info")]
    public int coins;

    public TextMeshProUGUI coinsText;

    [Header("Poki settings")]
    [Tooltip("Enables the extra SDK logging while developing. Keep it off for the build you send to Poki.")]
    [SerializeField] private bool sdkDebugMode = false;
    [Tooltip("Blocks the ad calls that Poki does not allow, for example an ad before the first gameplay session.")]
    [SerializeField] private bool enforceAdGuidelines = true;
    [Tooltip("Length hint for the rewarded ad (small / medium / large).")]
    [SerializeField] private PokiRewardedBreakSize rewardedBreakSize = PokiRewardedBreakSize.Medium;
    [Tooltip("Forwards Unity exceptions and errors to Poki with captureError().")]
    [SerializeField] private bool reportErrorsToPoki = true;

    // The first gameplay session has to happen before any commercial break.
    private bool hasPlayedOnce;
    // Remembers whether gameplay was running when the ad started.
    private bool resumeGameplayAfterAd;
    // Set when the game was paused because the browser tab lost focus.
    private bool pausedByFocusLoss;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }else if (instance != null)
        {
            Destroy(gameObject);
            return;
        }

        if (reportErrorsToPoki)
        {
            Application.logMessageReceived += ForwardErrorToPoki;
        }
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            Application.logMessageReceived -= ForwardErrorToPoki;
        }
    }

    private void Start()
    {
        if (!pokiSDKIsReady)
        {
            // delegate to start the events
            PokiUnitySDK.Instance.sdkInitializedCallback += SetPokiEvents;
            Log("Starting...");
            //prevent touch the button mean the sdk is not ready
            buttonPanel.interactable = false;
            // extra SDK logging while developing, has to be set before init()
            PokiUnitySDK.Instance.setDebug(sdkDebugMode);
            // tells Poki that the game started loading
            PokiUnitySDK.Instance.gameLoadingStart();
            //start the sdk
            PokiUnitySDK.Instance.init();
            //to maintain the manager through the scenes
            DontDestroyOnLoad(gameObject);
            pokiSDKIsReady = true;
        }

        UpdateCoinsText();
    }

    private void SetMuteAudio(bool mute)
    {
        if (audioMasterMixer == null)
        {
            return;
        }

        if (mute)
        {
            audioMasterMixer.audioMixer.SetFloat("MasterVolume", -9000f);
        }
        else
        {
            audioMasterMixer.audioMixer.SetFloat("MasterVolume", 0);
        }
    }

    public void SetPause(bool pause)
    {
        if (pause)
        {
            Time.timeScale = 0;
        }
        else
        {
            Time.timeScale = 1;
        }
    }

    public void SetPokiEvents()
    {
        Log("Poki sdk is ready");

        if (PokiUnitySDK.Instance.adblocked)
        {
            // The game still has to be playable with an ad blocker on.
            Log("Ads are blocked, the game keeps running without them");
        }

        // The game is loaded and playable: this is the moment Poki wants to know about.
        PokiUnitySDK.Instance.gameLoadingFinished();

        string language = PokiUnitySDK.Instance.getLanguage();
        if (!string.IsNullOrEmpty(language))
        {
            Log("Player language: " + language);
        }

        buttonPanel.interactable = true;
    }


    public void GameplayStart()
    {
        // gameplayStart() has to fire on player input, never on load,
        // and it can never follow another gameplayStart().
        if (!gameplayOnGoing)
        {
            PokiUnitySDK.Instance.gameplayStart();
            // custom event example, replaces the old customEvent()
            PokiUnitySDK.Instance.measure("round", "demo", "start");
            Log("Gameplay start!!! :D");
            gameplayOnGoing = true;
            hasPlayedOnce = true;
        }

    }
    public void GameplayStop()
    {
        // gameplayStop() has to fire on every interruption (pause, menu, ad,
        // level end) and it can never follow another gameplayStop().
        if (gameplayOnGoing)
        {
            PokiUnitySDK.Instance.gameplayStop();
            PokiUnitySDK.Instance.measure("round", "demo", "complete");
            Log("Gameplay stop!!! :c");
            gameplayOnGoing = false;
        }

    }

    public void CommercialBreak()
    {
        if (!CanShowAd("commercial break"))
        {
            return;
        }

        Log("Commercial break intent");
        // An ad may never overlap gameplay: close the gameplay session first.
        resumeGameplayAfterAd = gameplayOnGoing;
        GameplayStop();

        PokiUnitySDK.Instance.commercialBreakStartedCallBack = StartAdBreak;
        PokiUnitySDK.Instance.commercialBreakCallBack = CompleteCommercialBreak;
        // Mute and pause happen in StartAdBreak, when the ad really starts.
        PokiUnitySDK.Instance.commercialBreakWithStart();
    }

    private void StartAdBreak()
    {
        Log("Ad started, muting and pausing the game");
        SetMuteAudio(true);
        SetPause(true);
    }

    private void CompleteCommercialBreak()
    {
        Log("back from commercial break");
        SetMuteAudio(false);
        SetPause(false);

        if (resumeGameplayAfterAd)
        {
            resumeGameplayAfterAd = false;
            // The player goes straight back into the game, so gameplay starts again.
            GameplayStart();
        }
    }

    public void RewardedAd()
    {
        if (!CanShowAd("rewarded break"))
        {
            return;
        }

        Log("Reward break intent");
        resumeGameplayAfterAd = gameplayOnGoing;
        GameplayStop();

        PokiUnitySDK.Instance.rewardedBreakStartedCallBack = StartAdBreak;
        PokiUnitySDK.Instance.rewardedBreakCallBack = CompleteRewardedAd;
        PokiUnitySDK.Instance.rewardedBreak(rewardedBreakSize);
    }

    private void CompleteRewardedAd(bool reward)
    {
        SetMuteAudio(false);
        SetPause(false);
        if (reward)
        {
            Log("back from reward break, with reward yay!");
            coins += 100;
            UpdateCoinsText();
            PokiUnitySDK.Instance.measure("economy", "coins", "complete");
        }
        else
        {
            Log("back from reward break ;c");
        }

        if (resumeGameplayAfterAd)
        {
            resumeGameplayAfterAd = false;
            GameplayStart();
        }
    }

    // Optional demo hook: opens the Poki login dialog (Poki Accounts).
    public void Login()
    {
        PokiUnitySDK.Instance.loginCompletedCallback = OnLoginCompleted;
        PokiUnitySDK.Instance.login();
    }

    private void OnLoginCompleted()
    {
        PokiUnitySDK.Instance.userResolvedCallback = OnUserResolved;
        PokiUnitySDK.Instance.getUser();
    }

    private void OnUserResolved(PokiUser user)
    {
        Log(user == null ? "No player logged in" : "Logged in as " + user.username);
    }

    // Optional demo hook: opens the leaderboard overlay of this game.
    public void ShowLeaderboard()
    {
        PokiUnitySDK.Instance.showLeaderboard();
    }

    // Poki asks for games that pause and mute themselves when the tab loses focus.
    private void OnApplicationFocus(bool hasFocus)
    {
        HandleFocusChange(hasFocus);
    }

    private void OnApplicationPause(bool isPaused)
    {
        HandleFocusChange(!isPaused);
    }

    private void HandleFocusChange(bool hasFocus)
    {
        if (!pokiSDKIsReady)
        {
            return;
        }

        // While an ad plays the ad flow already owns the mute and the pause.
        if (PokiUnitySDK.Instance.isShowingAd)
        {
            return;
        }

        if (!hasFocus)
        {
            GameplayStop();
            SetMuteAudio(true);
            SetPause(true);
            pausedByFocusLoss = true;
        }
        else if (pausedByFocusLoss)
        {
            pausedByFocusLoss = false;
            SetMuteAudio(false);
            SetPause(false);
            // Gameplay is not restarted here: gameplayStart() waits for player input.
            Log("Back from focus loss, press Gameplay Start to continue");
        }
    }

    private bool CanShowAd(string adName)
    {
        if (!PokiUnitySDK.Instance.isReady)
        {
            Log("The SDK is not ready yet, " + adName + " skipped");
            return false;
        }

        if (PokiUnitySDK.Instance.isShowingAd)
        {
            Log("An ad is already playing, " + adName + " skipped");
            return false;
        }

        if (enforceAdGuidelines && !hasPlayedOnce)
        {
            // Poki does not allow ads before the player has played at least once.
            Log("Poki does not allow ads before the first gameplay: press Gameplay Start first");
            return false;
        }

        return true;
    }

    private void UpdateCoinsText()
    {
        if (coinsText != null)
        {
            coinsText.text = "x" + coins;
        }
    }

    private void ForwardErrorToPoki(string condition, string stackTrace, LogType type)
    {
        if (type != LogType.Exception && type != LogType.Error)
        {
            return;
        }

        // Nothing to report before init() or while the scene is being torn down.
        if (!pokiSDKIsReady)
        {
            return;
        }

        // No Debug.Log in here: it would feed the handler back into itself.
        PokiUnitySDK.Instance.captureError(condition + "\n" + stackTrace);
    }

    private void Log(string message)
    {
        if (LogManager.instance != null)
        {
            LogManager.instance.AddLogMessage(message);
        }
        else
        {
            Debug.Log(message);
        }
    }
}
