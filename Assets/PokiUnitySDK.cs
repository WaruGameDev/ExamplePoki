// =======================================
// Poki SDK Wrapper for Unity WebGL
// Based on the official wrapper by Poki (2024), updated for the Poki SDK v2 API:
// setDebug/setLogging, measure(), captureError(), movePill(), showLeaderboard(),
// openExternalLink() and the account functions (login/getUser/getToken).
// The legacy calls (gameLoadingStart, customEvent, logError, isAdBlocked) are kept
// so existing projects keep compiling; the JS bridge feature-detects them.
// =======================================

using UnityEngine;
using System;
using System.Text;
using System.Runtime.InteropServices;

public class PokiException : System.Exception {
	public PokiException(string message) : base(message){}
}

// Result of PokiUnitySDK.getUser(). Serialized by JsonUtility from the SDK payload.
[Serializable]
public class PokiUser {
	public string username;
	public string avatarUrl;
	public bool optedIn;
}

// Sizes accepted by rewardedBreak() in the v2 API.
public enum PokiRewardedBreakSize {
	Small,
	Medium,
	Large
}

public class PokiUnitySDK : MonoBehaviour {
	[DllImport("__Internal")]
	private static extern void JS_PokiSDK_initPokiBridge(string instanceName);
	[DllImport("__Internal")]
	private static extern void JS_PokiSDK_setDebug(bool enabled);
	[DllImport("__Internal")]
	private static extern void JS_PokiSDK_setLogging(bool enabled);
	[DllImport("__Internal")]
	private static extern void JS_PokiSDK_gameLoadingStart();
	[DllImport("__Internal")]
	private static extern void JS_PokiSDK_gameLoadingFinished();
	[DllImport("__Internal")]
	private static extern void JS_PokiSDK_measure(string category, string what, string action);
	[DllImport("__Internal")]
	private static extern void JS_PokiSDK_customEvent(string noun, string verb, string data);
	[DllImport("__Internal")]
	private static extern void JS_PokiSDK_shareableURL(string data);
	[DllImport("__Internal")]
	private static extern string JS_PokiSDK_getURLParam(string name);
	[DllImport("__Internal")]
	private static extern void JS_PokiSDK_gameplayStart();
	[DllImport("__Internal")]
	private static extern void JS_PokiSDK_gameplayStop();
	[DllImport("__Internal")]
	private static extern void JS_PokiSDK_commercialBreak();
	[DllImport("__Internal")]
	private static extern void JS_PokiSDK_commercialBreakWithStart();
	[DllImport("__Internal")]
	private static extern void JS_PokiSDK_rewardedBreak();
	[DllImport("__Internal")]
	private static extern void JS_PokiSDK_rewardedBreakWithSize(string size);
	[DllImport("__Internal")]
	private static extern void JS_PokiSDK_displayAd(string indentifier, string size, string top, string left);
	[DllImport("__Internal")]
	private static extern void JS_PokiSDK_destroyAd(string indentifier);
	[DllImport("__Internal")]
	private static extern void JS_PokiSDK_preInit();
	[DllImport("__Internal")]
	private static extern void JS_PokiSDK_redirect(string destination);
	[DllImport("__Internal")]
	private static extern void JS_PokiSDK_openExternalLink(string url);
	[DllImport("__Internal")]
	private static extern string JS_PokiSDK_getLanguage();
	[DllImport("__Internal")]
	private static extern bool JS_PokiSDK_isAdBlocked();
	[DllImport("__Internal")]
	private static extern void JS_PokiSDK_captureError(string err);
	[DllImport("__Internal")]
	private static extern void JS_PokiSDK_movePill(float topPercent, float topPx);
	[DllImport("__Internal")]
	private static extern void JS_PokiSDK_showLeaderboard(int id);
	[DllImport("__Internal")]
	private static extern void JS_PokiSDK_login();
	[DllImport("__Internal")]
	private static extern void JS_PokiSDK_getUser();
	[DllImport("__Internal")]
	private static extern void JS_PokiSDK_getToken();

	private static PokiUnitySDK _instance;
	public static PokiUnitySDK Instance {
		get {
			if (_instance == null) {
				_instance = (PokiUnitySDK) FindObjectOfType(typeof(PokiUnitySDK));

				if (FindObjectsOfType(typeof(PokiUnitySDK)).Length > 1) {
					Debug.LogError("[Singleton] Something went really wrong " +
						" - there should never be more than 1 singleton!" +
						" Reopening the scene might fix it.");
					return _instance;
				}

				if (_instance == null) {
					GameObject singleton = new GameObject();
					_instance = singleton.AddComponent<PokiUnitySDK>();
					singleton.name = "(singleton) "+ typeof(PokiUnitySDK).ToString();

					DontDestroyOnLoad(singleton);

					Debug.Log("[Singleton] An instance of " + typeof(PokiUnitySDK) +
						" is needed in the scene, so '" + singleton +
						"' was created with DontDestroyOnLoad.");
				} else {
					Debug.Log("[Singleton] Using instance already created: " +
						_instance.gameObject.name);
				}
			}

			return _instance;
		}
	}

	public PokiUnitySDK () {}

	private bool _initializing = false;
	private bool _ready = false;

	public bool adblocked = false;
	public bool isShowingAd { get; set;}
	// True once the SDK reported back (ready or adblock).
	public bool isReady { get { return _ready; } }

	public delegate void SDKInitializedDelegate();
 	public SDKInitializedDelegate sdkInitializedCallback = () => {};
	public delegate void CommercialBreakDelegate();
 	public CommercialBreakDelegate commercialBreakCallBack = () => {};
	// Fired when the ad actually starts playing: mute and pause here.
	public delegate void CommercialBreakStartedDelegate();
	public CommercialBreakStartedDelegate commercialBreakStartedCallBack = () => {};
	public delegate void RewardedBreakDelegate(bool withReward);
 	public RewardedBreakDelegate rewardedBreakCallBack = (withReward) => {};
	public delegate void RewardedBreakStartedDelegate();
	public RewardedBreakStartedDelegate rewardedBreakStartedCallBack = () => {};
	public delegate void shareableURLResolvedDelegate(string url);
 	public shareableURLResolvedDelegate shareableURLResolvedCallback = (url) => {};
	public delegate void shareableURLRejectedDelegate();
 	public shareableURLRejectedDelegate shareableURLRejectedCallback = () => {};
	public delegate void LoginCompletedDelegate();
	public LoginCompletedDelegate loginCompletedCallback = () => {};
	// user is null when nobody is logged in.
	public delegate void UserResolvedDelegate(PokiUser user);
	public UserResolvedDelegate userResolvedCallback = (user) => {};
	public delegate void TokenResolvedDelegate(string token);
	public TokenResolvedDelegate tokenResolvedCallback = (token) => {};
	// identifier of the display ad, isEmpty tells whether the slot was filled.
	public delegate void DisplayAdRenderedDelegate(string identifier, bool isEmpty);
	public DisplayAdRenderedDelegate displayAdRenderedCallback = (identifier, isEmpty) => {};
	public delegate void DisplayAdCanDestroyDelegate(string identifier);
	public DisplayAdCanDestroyDelegate displayAdCanDestroyCallback = (identifier) => {};

	public void init(){
		#if UNITY_EDITOR
		Debug.Log("PokiUnitySDK: Initializing");
		if (_initializing || _ready) {
			throw new PokiException ("PokiUnitySDK is already initializing");
		}
		_initializing = true;

		// after 500ms, call ready
		Invoke("ready", 0.5f);
		#else
		if (_initializing || _ready) {
			throw new PokiException ("PokiUnitySDK is already initializing");
		}
		_initializing = true;
		JS_PokiSDK_initPokiBridge(PokiUnitySDK.Instance.name);
		#endif
	}

	// Extra logging from the SDK while developing. Call it before init().
	public void setDebug(bool enabled){
		#if UNITY_EDITOR
		Debug.Log("PokiUnitySDK: setDebug "+enabled);
		#else
		JS_PokiSDK_setDebug(enabled);
		#endif
	}

	public void setLogging(bool enabled){
		#if UNITY_EDITOR
		Debug.Log("PokiUnitySDK: setLogging "+enabled);
		#else
		JS_PokiSDK_setLogging(enabled);
		#endif
	}

	public bool isAdBlocked(){
		#if UNITY_EDITOR
		Debug.Log("PokiUnitySDK: isAdBlocked");
		return false;
		#else
		return JS_PokiSDK_isAdBlocked();
		#endif
	}

	public string getLanguage(){
		#if UNITY_EDITOR
		Debug.Log("PokiUnitySDK: getLanguage");
		return "";
		#else
		return JS_PokiSDK_getLanguage();
		#endif
	}

	// Legacy: the v2 SDK only needs gameLoadingFinished().
	public void gameLoadingStart(){
		#if UNITY_EDITOR
		Debug.Log("PokiUnitySDK: gameLoadingStart");
		#else
		JS_PokiSDK_gameLoadingStart();
		#endif
	}

	public void gameLoadingFinished (){
		#if UNITY_EDITOR
		Debug.Log("PokiUnitySDK: gameLoadingFinished");
		#else
		JS_PokiSDK_gameLoadingFinished();
		#endif
	}

	// Current way to send custom events, replaces customEvent().
	// category: level, round, tutorial, item, death, ... what: your own label.
	// action: start, complete, fail, visible, interact, ...
	public void measure (string category, string what, string action){
		#if UNITY_EDITOR
		Debug.Log("PokiUnitySDK: measure "+category+"/"+what+"/"+action);
		#else
		JS_PokiSDK_measure(category, what, action);
		#endif
	}

	// Legacy analytics call, kept for older integrations. Prefer measure().
	public void customEvent (string eventNoun, string eventVerb, ScriptableObject eventData){
		#if UNITY_EDITOR
		Debug.Log("PokiUnitySDK: customEvent");
		#else
		JS_PokiSDK_customEvent(eventNoun, eventVerb, JsonUtility.ToJson(eventData ,true));
		#endif
	}

	public void shareableURL (ScriptableObject urlParams){
		#if UNITY_EDITOR
		Debug.Log("PokiUnitySDK: shareableURL");
		shareableURLResolved("");
		#else
		JS_PokiSDK_shareableURL(JsonUtility.ToJson(urlParams, true));
		#endif
	}

	public string getURLParam (string name){
		#if UNITY_EDITOR
		Debug.Log("PokiUnitySDK: getURLParam "+name);
		return "";
		#else
		return JS_PokiSDK_getURLParam(name);
		#endif
	}

	// Must fire on the first player input, never on load.
	public void gameplayStart() {
		#if UNITY_EDITOR
		Debug.Log("PokiUnitySDK: gameplayStart");
		#else
		JS_PokiSDK_gameplayStart();
		#endif
	}

	// Must fire on every interruption: pause, menu, level end, cutscene, ad.
	public void gameplayStop() {
		#if UNITY_EDITOR
		Debug.Log("PokiUnitySDK: gameplayStop");
		#else
		JS_PokiSDK_gameplayStop();
		#endif
	}

	public void commercialBreak() {
		isShowingAd = true;
		#if UNITY_EDITOR
		Debug.Log("PokiUnitySDK: commercialBreak");
		commercialBreakStarted();
		commercialBreakCompleted();
		#else
		if(!_ready || adblocked){
			commercialBreakCompleted();
			return;
		}
		JS_PokiSDK_commercialBreak();
		#endif
	}

	// Same as commercialBreak(), but commercialBreakStartedCallBack fires when the
	// ad really starts, which is the moment to mute and pause the game.
	public void commercialBreakWithStart() {
		isShowingAd = true;
		#if UNITY_EDITOR
		Debug.Log("PokiUnitySDK: commercialBreak (with start callback)");
		commercialBreakStarted();
		commercialBreakCompleted();
		#else
		if(!_ready || adblocked){
			commercialBreakCompleted();
			return;
		}
		JS_PokiSDK_commercialBreakWithStart();
		#endif
	}

	public void rewardedBreak(){
		isShowingAd = true;
		#if UNITY_EDITOR
		Debug.Log("PokiUnitySDK: rewardedBreak");
		rewardedBreakStarted();
		rewardedBreakCompleted("true");
		#else
		if(adblocked){
			rewardedBreakCompleted("false");
			return;
		}
		JS_PokiSDK_rewardedBreak();
		#endif
	}

	// v2 lets you hint how long the rewarded ad should be.
	public void rewardedBreak(PokiRewardedBreakSize size){
		isShowingAd = true;
		#if UNITY_EDITOR
		Debug.Log("PokiUnitySDK: rewardedBreak with size:"+size);
		rewardedBreakStarted();
		rewardedBreakCompleted("true");
		#else
		if(adblocked){
			rewardedBreakCompleted("false");
			return;
		}
		JS_PokiSDK_rewardedBreakWithSize(size.ToString().ToLowerInvariant());
		#endif
	}

	public void displayAd(string identifier, string size, string top, string left){
		#if UNITY_EDITOR
		Debug.Log("PokiUnitySDK: displayAd with identifier:"+identifier+", size:"+size+" top:"+top+" left:"+left);
		#else
		string[] availableSizes = {"970x250", "300x250", "728x90", "160x600", "320x50"};
		bool allowSize = Array.Exists(availableSizes, element => element == size);

		 if(identifier.Length<3){
			throw new PokiException ("PokiUnitySDK identifier must be at least 3 characters");
		 }
		 if(!allowSize){
			throw new PokiException ("PokiUnitySDK displayAd size:"+size+" is currently not supported");
		 }
		if((top.Contains("%") || top.Contains("px")) == false || (left.Contains("%") || left.Contains("px")) == false){
			throw new PokiException ("PokiUnitySDK displayAd unsupported top or left syntax, please use format '10px' or '10%'");
		}

		JS_PokiSDK_displayAd(identifier, size, top, left);
		#endif
	}

	public void destroyAd(string identifier){
		#if UNITY_EDITOR
		Debug.Log("PokiUnitySDK: destroyAd with identifier:"+identifier);
		#else
		JS_PokiSDK_destroyAd(identifier);
		#endif
	}

	// Current name for logError(): reports an error to Poki's dashboard.
	public void captureError(string error){
		#if UNITY_EDITOR
		Debug.Log("PokiUnitySDK: captureError "+error);
		#else
		JS_PokiSDK_captureError(error);
		#endif
	}

	// Legacy alias of captureError().
	public void logError(string error){
		captureError(error);
	}

	// Moves the Poki pill so it does not overlap your own UI on mobile.
	public void movePill(float topPercent, float topPx){
		#if UNITY_EDITOR
		Debug.Log("PokiUnitySDK: movePill topPercent:"+topPercent+" topPx:"+topPx);
		#else
		JS_PokiSDK_movePill(topPercent, topPx);
		#endif
	}

	// id < 0 opens the default leaderboard of the game.
	public void showLeaderboard(int id = -1){
		#if UNITY_EDITOR
		Debug.Log("PokiUnitySDK: showLeaderboard "+id);
		#else
		JS_PokiSDK_showLeaderboard(id);
		#endif
	}

	// Only supported way to send a player to an external page.
	public void openExternalLink(string url){
		#if UNITY_EDITOR
		Debug.Log("PokiUnitySDK: openExternalLink "+url);
		#else
		JS_PokiSDK_openExternalLink(url);
		#endif
	}

	// Poki Accounts: opens the login dialog, loginCompletedCallback fires when done.
	public void login(){
		#if UNITY_EDITOR
		Debug.Log("PokiUnitySDK: login");
		loginCompleted();
		#else
		JS_PokiSDK_login();
		#endif
	}

	// Asks for the logged in player, answered on userResolvedCallback.
	public void getUser(){
		#if UNITY_EDITOR
		Debug.Log("PokiUnitySDK: getUser");
		userResolved("");
		#else
		JS_PokiSDK_getUser();
		#endif
	}

	// Asks for the player token (to validate the player on your backend),
	// answered on tokenResolvedCallback.
	public void getToken(){
		#if UNITY_EDITOR
		Debug.Log("PokiUnitySDK: getToken");
		tokenResolved("");
		#else
		JS_PokiSDK_getToken();
		#endif
	}

	public void ready(){
		_initializing = false;
		_ready = true;
		sdkInitializedCallback();
	}

	public void adblock(){
		adblocked = true;
		_initializing = false;
		_ready = true;
		sdkInitializedCallback();
	}

	public void commercialBreakStarted(){
		#if UNITY_EDITOR
		Debug.Log("PokiUnitySDK: commercialBreak started");
		#endif
		commercialBreakStartedCallBack();
	}

	public void commercialBreakCompleted(){
		isShowingAd = false;
		#if UNITY_EDITOR
		Debug.Log("PokiUnitySDK: commercialBreak completed");
		#endif
		commercialBreakCallBack();
	}

	public void rewardedBreakStarted(){
		#if UNITY_EDITOR
		Debug.Log("PokiUnitySDK: rewardedBreak started");
		#endif
		rewardedBreakStartedCallBack();
	}

	public void rewardedBreakCompleted(string withReward){
		isShowingAd = false;
		#if UNITY_EDITOR
		Debug.Log("PokiUnitySDK: rewardedBreak completed, received reward:"+withReward);
		#endif
		rewardedBreakCallBack((withReward == "true"));
	}

	public void shareableURLResolved(string url){
		#if UNITY_EDITOR
		Debug.Log("PokiUnitySDK: shareableURL resolved, received url:"+url);
		#endif
		shareableURLResolvedCallback(url);
	}

	public void shareableURLRejected(){
		#if UNITY_EDITOR
		Debug.Log("PokiUnitySDK: shareableURL rejected");
		#endif
		shareableURLRejectedCallback();
	}

	public void loginCompleted(){
		#if UNITY_EDITOR
		Debug.Log("PokiUnitySDK: login completed");
		#endif
		loginCompletedCallback();
	}

	// json is empty when there is no logged in player.
	public void userResolved(string json){
		#if UNITY_EDITOR
		Debug.Log("PokiUnitySDK: user resolved:"+json);
		#endif
		PokiUser user = null;
		if (!string.IsNullOrEmpty(json)) {
			try {
				user = JsonUtility.FromJson<PokiUser>(json);
			} catch (Exception e) {
				Debug.LogWarning("PokiUnitySDK: could not parse user payload: "+e.Message);
			}
		}
		userResolvedCallback(user);
	}

	public void tokenResolved(string token){
		#if UNITY_EDITOR
		Debug.Log("PokiUnitySDK: token resolved");
		#endif
		tokenResolvedCallback(token);
	}

	// payload format: "identifier|true" / "identifier|false" (isEmpty).
	public void displayAdRendered(string payload){
		string identifier = payload;
		bool isEmpty = false;
		int separator = payload.IndexOf('|');
		if (separator >= 0) {
			identifier = payload.Substring(0, separator);
			isEmpty = payload.Substring(separator + 1) == "true";
		}
		displayAdRenderedCallback(identifier, isEmpty);
	}

	public void displayAdCanDestroy(string identifier){
		displayAdCanDestroyCallback(identifier);
	}
}
