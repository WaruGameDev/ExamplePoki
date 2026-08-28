# Unity Poki SDK Integration Example

This repository contains an example project using **Unity 2022.3.42f1** that demonstrates how to integrate the Poki SDK into a Unity game. The project includes a scene showcasing the events and functions of the Poki SDK, such as starting and stopping gameplay, handling ads, accounts and analytics. Additionally, the project includes example music that works seamlessly in the Poki inspector environment.

The wrapper and the bridge in this repository target the **Poki SDK v2** (`https://game-cdn.poki.com/scripts/v2/poki-sdk.js`) and follow the current Poki integration requirements.

## Features

- **Poki SDK v2 Integration**: `gameplayStart` / `gameplayStop`, `commercialBreak`, `rewardedBreak` (with size), `displayAd` / `destroyAd`, `measure`, `captureError`, `setDebug` / `setLogging`, `movePill`, `showLeaderboard`, `openExternalLink` and the account functions (`login`, `getUser`, `getToken`).
- **Requirement-compliant flow**: gameplay events never fire twice in a row, ads never overlap gameplay, audio is muted and the game is paused while an ad plays, and the game pauses when the browser tab loses focus.
- **Event Logging**: A log system that captures key events (e.g., SDK initialization, gameplay state changes) and displays them in a UI element using TextMeshPro; every message is mirrored to the browser console.
- **Audio Control**: Example of how to manage game audio based on SDK events, such as muting during ads or pauses.
- **Error reporting**: Unity exceptions and errors are forwarded to Poki with `captureError()`.
- **Gameplay Example**: A simple gameplay loop with a rotating object to test and showcase SDK integration.

## Project Structure

- **PokiUnitySDK.cs**: C# wrapper around the SDK. Based on the wrapper shipped by Poki, extended with the v2 API and with editor stubs so every call is testable inside the Unity Editor.
- **Plugins/PokiSDKBridge.jslib**: JavaScript bridge between Unity WebGL and `window.PokiSDK`. Every call is feature-detected, so a build keeps running when it is opened outside of Poki or with an older SDK script.
- **PokiManager.cs**: Manages the integration with the Poki SDK. It handles SDK initialization, loading events, commercial breaks, rewarded ads, gameplay start/stop, focus loss, analytics and error reporting.
- **LogManager.cs**: A simple log manager to display SDK events and game actions using a UI text element (TextMeshPro).
- **Dummy.cs**: A script for basic gameplay, rotating an object in the scene, which serves as an example for gameplay start/stop events.
- **WebGLTemplates/poki-template**: WebGL template with the `index.json` that Poki uses to generate the final HTML.

## How to Use

1. **Unity Version**: This project uses Unity 2022.3.42f1, so make sure you have this version installed.
2. **Poki SDK Setup**: Follow the Poki SDK integration instructions found on the official [Poki Unity SDK page](https://sdk.poki.com/unity.html). The SDK is already integrated in this example project.
3. **Run the Example**: Open the provided scene to explore the Poki SDK events. You can simulate gameplay start, gameplay stop, commercial breaks, and rewarded ads. In the Editor every SDK call is logged and the ad callbacks resolve immediately, so the flow can be tested without a browser.
4. **Inspector Integration**: This project is compatible with Poki's Inspector tool. Ensure that the project is running in the Poki Inspector environment to fully test its functionality.

## Poki SDK API in this project

| Function | What it is for |
| --- | --- |
| `init()` | Initializes the SDK. Call it as early as possible. |
| `setDebug(bool)` / `setLogging(bool)` | Extra SDK logging while developing. Call before `init()`. |
| `gameLoadingFinished()` | The game is loaded and playable. |
| `gameplayStart()` / `gameplayStop()` | Mark the start and the end of every gameplay session. |
| `commercialBreak()` / `commercialBreakWithStart()` | Interstitial ad; the second variant reports when the ad actually starts. |
| `rewardedBreak()` / `rewardedBreak(size)` | Rewarded ad, optionally hinting `Small`, `Medium` or `Large`. |
| `displayAd(id, size, top, left)` / `destroyAd(id)` | Banner / display ads, with `rendered` and `canDestroy` callbacks. |
| `measure(category, what, action)` | Custom analytics events (replaces the old `customEvent`). |
| `captureError(error)` | Reports an error to Poki (previously `logError`). |
| `movePill(topPercent, topPx)` | Moves the Poki pill so it does not overlap your UI on mobile. |
| `showLeaderboard(id)` | Opens the leaderboard overlay. |
| `login()` / `getUser()` / `getToken()` | Poki Accounts: login dialog, current player, player token. |
| `openExternalLink(url)` | The only supported way to open an external page. |
| `getLanguage()` / `getURLParam(name)` / `shareableURL(params)` | Player language and URL handling. |

The legacy calls `gameLoadingStart()`, `customEvent()`, `logError()` and `isAdBlocked()` are still available so older integrations keep compiling; the bridge only forwards them when the loaded SDK still exposes them.

## Requirements checklist covered by the example

- `gameplayStart()` fires on player input, never on load; `gameplayStop()` fires on every interruption (ad, pause, focus loss).
- The same gameplay event never fires twice in a row.
- Ads never overlap gameplay: the gameplay session is closed before the ad and reopened afterwards.
- Audio is muted and the game is paused while an ad is playing.
- No internal ad timers: Poki decides the ad frequency.
- No ads before the first gameplay session (can be toggled with `enforceAdGuidelines` on `PokiManager`).
- The game keeps working when ads are blocked or when the SDK script is missing.
- The game pauses and mutes when the browser tab loses focus, and waits for player input to resume gameplay.
- Runtime errors are reported to Poki with `captureError()`.

Other requirements are project specific and are not covered by this example: bundling every asset in the build (Poki blocks external requests), supporting desktop, mobile and tablet resolutions, and wrapping `localStorage` access in `try/catch` because incognito mode restricts it.

## Example Music

The project includes an example music track that is managed by the Unity `AudioMixer`. The audio is controlled based on SDK events (e.g., muted during ads or pauses).

## Useful links

- [Poki SDK documentation](https://sdk.poki.com/)
- [Unity integration](https://sdk.poki.com/unity.html)
- [Requirements](https://sdk.poki.com/new-requirements.html)
- [Game events](https://sdk.poki.com/game-events.html)

## License

This project is licensed under the MIT License. See the [LICENSE](LICENSE) file for details.
