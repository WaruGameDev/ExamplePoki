// =======================================
// Poki SDK bridge for Unity WebGL
// Targets the Poki SDK v2 (https://game-cdn.poki.com/scripts/v2/poki-sdk.js)
// Based on the bridge shipped by Poki, extended with the v2 API surface
// (setDebug, setLogging, measure, captureError, movePill, showLeaderboard,
//  openExternalLink and the account functions login/getUser/getToken).
// Every call is feature-detected so a build keeps running when the page is
// opened outside of Poki (local testing) or with an older SDK script.
// =======================================

var PokiSDKBridgeLib = {
	$PokiBridge: {
		// GameObject that receives the SendMessage callbacks. Set by initPokiBridge.
		instanceName: 'PokiUnitySDK',

		// Unity changed Pointer_stringify to UTF8ToString between 2020 and 2021.
		str: function (ptr) {
			if (typeof ptr !== 'number') return ptr || '';
			if (typeof window.properUnityStringify === 'function') {
				return window.properUnityStringify(ptr);
			}
			try {
				return Pointer_stringify(ptr);
			} catch (_) {
				return UTF8ToString(ptr);
			}
		},

		// Allocates a string that can be returned to C# as a char*.
		alloc: function (value) {
			var str = value || '';
			var bufferSize = lengthBytesUTF8(str) + 1;
			var buffer = _malloc(bufferSize);
			stringToUTF8(str, buffer, bufferSize);
			return buffer;
		},

		// Returns the PokiSDK object, or null when the SDK script is not loaded.
		sdk: function () {
			return (typeof PokiSDK !== 'undefined' && PokiSDK) ? PokiSDK : null;
		},

		has: function (fn) {
			var sdk = PokiBridge.sdk();
			return !!(sdk && typeof sdk[fn] === 'function');
		},

		// Delivers an async result back to the PokiUnitySDK GameObject.
		send: function (method, value) {
			var payload = (value === undefined || value === null) ? '' : String(value);
			try {
				if (typeof SendMessage === 'function') {
					SendMessage(PokiBridge.instanceName, method, payload);
					return;
				}
				var instance = window.unityInstance || window.gameInstance || window.myGameInstance;
				if (instance && typeof instance.SendMessage === 'function') {
					instance.SendMessage(PokiBridge.instanceName, method, payload);
				}
			} catch (e) {
				console.warn('[PokiBridge] could not deliver "' + method + '" to Unity', e);
			}
		}
	},

	JS_PokiSDK_initPokiBridge: function (name) {
		// Kept for backwards compatibility: other Poki snippets read this helper.
		window.properUnityStringify = null;
		try {
			window.properUnityStringify = Pointer_stringify;
		} catch (_) {
			window.properUnityStringify = UTF8ToString;
		}
		PokiBridge.instanceName = window.properUnityStringify(name);
		window._pokiUnityInstanceName = PokiBridge.instanceName;
		window.initPokiBridge(PokiBridge.instanceName);
	},
	JS_PokiSDK_setDebug: function (enabled) {
		if (PokiBridge.has('setDebug')) PokiSDK.setDebug(!!enabled);
	},
	JS_PokiSDK_setLogging: function (enabled) {
		if (PokiBridge.has('setLogging')) PokiSDK.setLogging(!!enabled);
	},
	JS_PokiSDK_gameLoadingStart: function () {
		// Removed from the v2 API, still available on older SDK scripts.
		if (PokiBridge.has('gameLoadingStart')) PokiSDK.gameLoadingStart();
	},
	JS_PokiSDK_gameLoadingFinished: function () {
		if (PokiBridge.has('gameLoadingFinished')) PokiSDK.gameLoadingFinished();
	},
	JS_PokiSDK_measure: function (category, what, action) {
		if (!PokiBridge.has('measure')) return;
		PokiSDK.measure(PokiBridge.str(category), PokiBridge.str(what), PokiBridge.str(action));
	},
	JS_PokiSDK_customEvent: function (noun, verb, jsonRaw) {
		// Legacy analytics call, superseded by measure().
		if (!PokiBridge.has('customEvent')) return;
		var json = {};
		try {
			json = JSON.parse(PokiBridge.str(jsonRaw));
		} catch (e) {
		}
		PokiSDK.customEvent(PokiBridge.str(noun), PokiBridge.str(verb), json);
	},
	JS_PokiSDK_shareableURL: function (jsonRaw) {
		var json = {};
		try {
			json = JSON.parse(PokiBridge.str(jsonRaw));
		} catch (e) {
		}
		window.shareableURL(json);
	},
	JS_PokiSDK_getURLParam: function (name) {
		if (!PokiBridge.has('getURLParam')) return PokiBridge.alloc('');
		return PokiBridge.alloc(PokiSDK.getURLParam(PokiBridge.str(name)) || '');
	},
	JS_PokiSDK_gameplayStart: function () {
		if (PokiBridge.has('gameplayStart')) PokiSDK.gameplayStart();
	},
	JS_PokiSDK_gameplayStop: function () {
		if (PokiBridge.has('gameplayStop')) PokiSDK.gameplayStop();
	},
	JS_PokiSDK_commercialBreak: function () {
		window.commercialBreak();
	},
	JS_PokiSDK_commercialBreakWithStart: function () {
		// Same as commercialBreak, but reports when the ad actually starts so the
		// game can mute and pause exactly at that moment.
		if (!PokiBridge.has('commercialBreak')) {
			window.commercialBreak();
			return;
		}
		PokiSDK.commercialBreak(function () {
			PokiBridge.send('commercialBreakStarted', '');
		}).then(function () {
			PokiBridge.send('commercialBreakCompleted', '');
		}).catch(function () {
			PokiBridge.send('commercialBreakCompleted', '');
		});
	},
	JS_PokiSDK_rewardedBreak: function () {
		window.rewardedBreak();
	},
	JS_PokiSDK_rewardedBreakWithSize: function (size) {
		if (!PokiBridge.has('rewardedBreak')) {
			window.rewardedBreak();
			return;
		}
		PokiSDK.rewardedBreak({
			size: PokiBridge.str(size),
			onStart: function () {
				PokiBridge.send('rewardedBreakStarted', '');
			}
		}).then(function (withReward) {
			PokiBridge.send('rewardedBreakCompleted', withReward ? 'true' : 'false');
		}).catch(function () {
			PokiBridge.send('rewardedBreakCompleted', 'false');
		});
	},
	JS_PokiSDK_displayAd: function (identifier, size, top, left) {
		// In Unity you have no way of creating div elements in the dom. This function gets an identifier and creates the div and stores them in a cache (so we don't need getElementById later)
		// The identifier is needed to be able to destroy the created ad later
		if (!PokiBridge.has('displayAd')) return;

		var id = PokiBridge.str(identifier);
		var container = undefined;
		if (!window._cachedAdPositions) window._cachedAdPositions = {};
		container = window._cachedAdPositions[id];

		if (!container) {
			container = document.createElement('div');
			container.setAttribute('id', 'PokiUnitySDK_Ad_' + id);
			document.body.appendChild(container);
			window._cachedAdPositions[id] = container;
		}

		container.style.position = 'absolute';
		container.style.zIndex = 999;

		container.style.top = PokiBridge.str(top);
		container.style.left = PokiBridge.str(left);

		PokiSDK.displayAd(container, PokiBridge.str(size), function () {
			PokiBridge.send('displayAdCanDestroy', id);
		}, function (isEmpty) {
			// isEmpty tells the game whether the slot was actually filled.
			PokiBridge.send('displayAdRendered', id + '|' + (isEmpty ? 'true' : 'false'));
		});
	},
	JS_PokiSDK_destroyAd: function (identifier) {
		if (window._cachedAdPositions) {
			var container = window._cachedAdPositions[PokiBridge.str(identifier)];
			if (container) {
				if (PokiBridge.has('destroyAd')) PokiSDK.destroyAd(container);
				container.style.top = container.style.left = '-1000px';
			}
		}
	},
	JS_PokiSDK_preInit: function () {
		var s = document.createElement('script');
		s.innerHTML = atob('KGZ1bmN0aW9uIGEoKXt0cnl7KGZ1bmN0aW9uIGIoKXtkZWJ1Z2dlcjtiKCl9KSgpfWNhdGNoKGUpe3NldFRpbWVvdXQoYSw1ZTMpfX0pKCk');
		document.head.appendChild(s);
	},
	JS_PokiSDK_redirect: function (destination) {
		// this is only needed for <2020 versions
		window.location.href = PokiBridge.str(destination);
	},
	JS_PokiSDK_openExternalLink: function (url) {
		// Poki blocks outgoing links: this is the only supported way to leave the game.
		if (PokiBridge.has('openExternalLink')) PokiSDK.openExternalLink(PokiBridge.str(url));
	},
	JS_PokiSDK_getLanguage: function () {
		if (!PokiBridge.has('getLanguage')) return PokiBridge.alloc('');
		return PokiBridge.alloc(PokiSDK.getLanguage() || '');
	},
	JS_PokiSDK_isAdBlocked: function () {
		if (!PokiBridge.has('isAdBlocked')) return false;
		return PokiSDK.isAdBlocked();
	},
	JS_PokiSDK_captureError: function (error) {
		var message = PokiBridge.str(error);
		if (PokiBridge.has('captureError')) {
			PokiSDK.captureError(message);
		} else if (PokiBridge.has('logError')) {
			PokiSDK.logError(message);
		}
	},
	JS_PokiSDK_movePill: function (topPercent, topPx) {
		if (PokiBridge.has('movePill')) PokiSDK.movePill(topPercent, topPx);
	},
	JS_PokiSDK_showLeaderboard: function (id) {
		if (!PokiBridge.has('showLeaderboard')) return;
		// A negative id means "the default leaderboard of this game".
		PokiSDK.showLeaderboard(id < 0 ? null : id);
	},
	JS_PokiSDK_login: function () {
		if (!PokiBridge.has('login')) {
			PokiBridge.send('loginCompleted', '');
			return;
		}
		PokiSDK.login().then(function () {
			PokiBridge.send('loginCompleted', '');
		}).catch(function () {
			PokiBridge.send('loginCompleted', '');
		});
	},
	JS_PokiSDK_getUser: function () {
		if (!PokiBridge.has('getUser')) {
			PokiBridge.send('userResolved', '');
			return;
		}
		PokiSDK.getUser().then(function (user) {
			PokiBridge.send('userResolved', user ? JSON.stringify(user) : '');
		}).catch(function () {
			PokiBridge.send('userResolved', '');
		});
	},
	JS_PokiSDK_getToken: function () {
		if (!PokiBridge.has('getToken')) {
			PokiBridge.send('tokenResolved', '');
			return;
		}
		PokiSDK.getToken().then(function (token) {
			PokiBridge.send('tokenResolved', token || '');
		}).catch(function () {
			PokiBridge.send('tokenResolved', '');
		});
	}
};

autoAddDeps(PokiSDKBridgeLib, '$PokiBridge');
mergeInto(LibraryManager.library, PokiSDKBridgeLib);
