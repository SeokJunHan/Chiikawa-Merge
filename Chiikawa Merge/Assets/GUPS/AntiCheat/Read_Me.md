> **The full documentation is on the website, with images and the latest changes: https://docs.guardingpearsoftware.com/manual/AntiCheat/Description.html**

> [!NOTE]
> **New: GuardingPearSoftware Dashboard**
>
> We’re excited to announce the **GuardingPearSoftware Dashboard**, a new platform where you can manage all your **GuardingPearSoftware assets and tools** in one place.
>
> **Coming later this year**, the dashboard will introduce **deeper integrations** with our tools and unlock **exclusive features** that would normally require running your own server instance.
>
> 👉 **Register here:**  
> https://dashboard.guardingpearsoftware.com/register
>
> **Currently supported tools**
> - AntiCheat Pro  
> - Obfuscator Pro  
>
> Support for **all other GuardingPearSoftware tools will be added soon.**
>
> **Benefits of using the dashboard:**
> - Get **earlier access to new versions**
> - Try **beta releases**
> - Download **older versions** when needed
>
> **Note for developers in China 🇨🇳**
>
> Starting **April**, the global store will close for your region and be replaced by a **China regional store**. Unfortunately, this means you may **lose access to assets previously purchased through the global store**.
>
> By using the **GuardingPearSoftware Dashboard**, you will **retain access to your assets** independently of the store changes.
>
> We are also working on **integration with the China Asset Store**, though this will take a bit more time.

# Anti-Cheat

Players cheat to get an unfair edge. They change scores, speed the game up, edit saves, or share a modded copy of your app. Anti-Cheat runs inside your game. It protects important values, watches for those cheats, and lets you react.

Anti-Cheat works in four steps:

1. **Protect** the values that matter, such as score, health, saves, and time.
2. **Watch** the game and the device for unusual changes (monitors).
3. **Detect** when a change looks like cheating (detectors).
4. **React** when you are sure enough, with your own code or a punisher.

This file is a short overview. Every topic links to the full page on the website.

## Quick start

**1. Import.** Import Anti-Cheat into your project. All files are under `Assets/GUPS/AntiCheat`.

**2. Nothing to add to your scene.** When the game starts, Anti-Cheat adds the Anti-Cheat Monitor for you. It is the one object that collects what the detectors find. It is created from the prefab `Assets/GUPS/AntiCheat/Resources/Prefabs/Anti-Cheat-Monitor`, which already holds the detectors. To use your own prefab, assign it to the **Anti-Cheat Monitor** field in the project settings.

**3. Project settings.** Open **Edit > Project Settings > GuardingPearSoftware > AntiCheat**. The **Global** tab applies on every platform. The **Desktop**, **Android**, and **iOS** tabs are for that platform only.

**4. Protect a value.** Replace a normal type with the protected one. The rest of your code stays the same.

```cs
using GUPS.AntiCheat.Protected;

// Before: private int coins = 0;
private ProtectedInt32 coins = 0;
```

**5. React.** Add a component to the same GameObject as the Anti-Cheat Monitor, in your own monitor prefab, and give it this method. It is called on every find.

```cs
using GUPS.AntiCheat.Detector;
using UnityEngine;

public class CheatReporter : MonoBehaviour
{
    private void OnCheatingDetected(ICheatingDetectionStatus status)
    {
        Debug.LogWarning($"Cheat detected: {status.CheatType}");
    }
}
```

Full setup: [How to start](https://docs.guardingpearsoftware.com/manual/AntiCheat/Setup.html) and [Getting started](https://docs.guardingpearsoftware.com/manual/AntiCheat/Guides/Getting_Started.html).

> [!NOTE]
> The Desktop, Android, and iOS checks skip the Unity Editor and development builds. Turn on **Verify development builds** on the tab of that platform to test them.

## What is in the folder

- **Demos:** Small scenes that show a cheat with and without protection. Each demo folder has its own ReadMe. The demos use URP and the Input System package.
- **Editor:** The project settings window and the build steps.
- **Plugins:** The Android and iOS libraries (Pro only).
- **Resources:** The monitor, detector, and punisher prefabs, and the settings asset.
- **Source:** The runtime source code.
- **Tests:** Unit tests.
- **Read_Me.md**, **Version_History.md**, **License.pdf:** This file, the list of changes, and the license.

| Demo | What you see | Free | Pro |
| ---- | ------------ | ---- | --- |
| Demo_Memory | A score you can try to edit in memory | + | + |
| Demo_DataChain | An ordered score that notices a rewritten entry | | + |
| Demo_GameTime | A clock you speed up with a speed hack | | + |
| Demo_DeviceTime | A calendar. Change the date in the operating system | | + |
| Demo_AutoClick | Two players, and an auto clicker on one gamepad | | + |
| Demo_Android | Store, signature, and cheat-app checks | | + |

## Protect

Replace a normal Unity type or call with the protected version. [Overview](https://docs.guardingpearsoftware.com/manual/AntiCheat/Protected.html)

| What | Type | Free | Pro |
| ---- | ---- | ---- | --- |
| Numbers, text, vectors | [Protected primitives](https://docs.guardingpearsoftware.com/manual/AntiCheat/Protected/Protected_Primitives.html), such as `ProtectedInt32` | + | + |
| Saved data | [ProtectedPlayerPrefs](https://docs.guardingpearsoftware.com/manual/AntiCheat/Protected/Protected_PlayerPrefs.html) | + | + |
| Lists, queues, stacks | [Protected collections](https://docs.guardingpearsoftware.com/manual/AntiCheat/Protected/Protected_Collection.html) | | + |
| Ordered data, with optional save to file or server | [DataChain and BlockChain](https://docs.guardingpearsoftware.com/manual/AntiCheat/Protected/Protected_DataChain.html) | | + |
| Game time | [ProtectedTime](https://docs.guardingpearsoftware.com/manual/AntiCheat/Protected/Protected_GameTime.html), replaces `Time.deltaTime` | | + |
| Date and time | [ProtectedTime.UtcNow](https://docs.guardingpearsoftware.com/manual/AntiCheat/Protected/Protected_DeviceTime.html), replaces `DateTime.UtcNow` | | + |
| Button presses | [ProtectedInput](https://docs.guardingpearsoftware.com/manual/AntiCheat/Protected/Protected_Input.html), needs the Input System package | | + |

> [!IMPORTANT]
> Set a **Value Encryption Key** in the project settings before you ship. Until then, protected PlayerPrefs values are not encrypted.

## Detect

A detector decides if something looks like cheating. The predefined monitor prefab already includes them. [Overview](https://docs.guardingpearsoftware.com/manual/AntiCheat/Detector.html)

| Platform | Detector | What it catches | Free | Pro |
| -------- | -------- | --------------- | ---- | --- |
| All | [Primitive](https://docs.guardingpearsoftware.com/manual/AntiCheat/Detector/Universal/Detector_Universal_MemoryTampering.html) | A protected value changed in memory | + | + |
| All | [Game time](https://docs.guardingpearsoftware.com/manual/AntiCheat/Detector/Universal/Detector_Universal_GameTime.html) | A sped up, slowed, or stopped game clock | | + |
| All | [Device time](https://docs.guardingpearsoftware.com/manual/AntiCheat/Detector/Universal/Detector_Universal_DeviceTime.html) | A device clock that was moved | | + |
| All | [Input](https://docs.guardingpearsoftware.com/manual/AntiCheat/Detector/Universal/Detector_Universal_Input.html) | A button pressed faster than a person can | | + |
| Android, iOS | [Mobile genuine](https://docs.guardingpearsoftware.com/manual/AntiCheat/Detector/Detector_Mobile_Genuine.html) | An app that is no longer yours | + | + |
| Android, iOS, desktop | [Install source](https://docs.guardingpearsoftware.com/manual/AntiCheat/Detector/Detector_InstallSource.html) | An install from a store you do not allow | | + |
| Android | [Package tampering](https://docs.guardingpearsoftware.com/manual/AntiCheat/Detector/Detector_Android_PackageTampering.html) | A changed app file, a wrong signature, or extra libraries | | + |
| Android | [Device cheating](https://docs.guardingpearsoftware.com/manual/AntiCheat/Detector/Detector_Android_Device_Check.html) | Known cheat apps on the phone | | + |
| iOS | [Jailbreak](https://docs.guardingpearsoftware.com/manual/AntiCheat/Detector/Detector_IOS_Jailbreak.html) | A jailbroken iPhone or iPad | | + |
| Desktop | [Mod loader](https://docs.guardingpearsoftware.com/manual/AntiCheat/Detector/Detector_Desktop_ModLoader.html) | Mod loaders such as BepInEx or MelonLoader | | + |
| Desktop | [Debugger](https://docs.guardingpearsoftware.com/manual/AntiCheat/Detector/Detector_Desktop_Debugger.html) | A debugger attached to the game | | + |
| Desktop | [Virtual environment](https://docs.guardingpearsoftware.com/manual/AntiCheat/Detector/Detector_Desktop_VirtualEnvironment.html) | The game running in a virtual machine | | + |
| Desktop | [Instance lock](https://docs.guardingpearsoftware.com/manual/AntiCheat/Detector/Detector_Desktop_InstanceLock.html) | A second copy of the game on the same computer | | + |

Monitors only watch and report. The detector prefabs already include the monitors they need. [Monitor overview](https://docs.guardingpearsoftware.com/manual/AntiCheat/Monitor.html)

## React

Every find raises one threat score on the Anti-Cheat Monitor. You can react in three ways. [Reacting to cheating](https://docs.guardingpearsoftware.com/manual/AntiCheat/Guides/Reacting_To_Cheating.html)

- **On the Anti-Cheat Monitor:** Use the **On Cheating Detected** event in the Inspector, or the `OnCheatingDetected` method from the quick start. One hook covers all detectors.
- **On one detector:** Use its **On Cheating Detection Event** in the Inspector, or ask it in code:

```cs
var detector = AntiCheatMonitor.Instance.GetDetector<PrimitiveCheatingDetector>();

if (detector != null && detector.PossibleCheatingDetected)
{
    // A protected value was changed at least once.
}
```

- **With a punisher:** It reacts on its own when the threat score reaches its limit. [Punisher overview](https://docs.guardingpearsoftware.com/manual/AntiCheat/Punisher.html)

| Punisher | What the player sees | Default limit | Free | Pro |
| -------- | -------------------- | ------------- | ---- | --- |
| Mirror camera | The view is flipped | 450 | | + |
| Reduce FPS | The game becomes slow | 550 | | + |
| Exit game | The game closes | 850 | + | + |

The predefined monitor prefab has no punisher. Copy it, add a punisher prefab from `Assets/GUPS/AntiCheat/Resources/Prefabs/Punishers` as a child, and assign your prefab in the project settings.

> [!NOTE]
> A punisher can be drastic. A false alarm should not kick an honest player. Often it is better to note that a player cheated and decide on a punishment later.

## Guides

Each guide starts from a cheat a player can do and shows the steps to stop it. [All guides](https://docs.guardingpearsoftware.com/manual/AntiCheat/Guides.html)

| No. | Guide | Free | Pro |
| --- | ----- | ---- | --- |
| 01 | [Getting started](https://docs.guardingpearsoftware.com/manual/AntiCheat/Guides/Getting_Started.html) | + | + |
| 02 | [Protecting memory against Cheat Engine](https://docs.guardingpearsoftware.com/manual/AntiCheat/Guides/Memory_Protection.html) | + | + |
| 03 | [Protecting saved data (PlayerPrefs)](https://docs.guardingpearsoftware.com/manual/AntiCheat/Guides/Protecting_PlayerPrefs.html) | + | + |
| 04 | [Protecting against speedhacks](https://docs.guardingpearsoftware.com/manual/AntiCheat/Guides/Protecting_Against_Speedhacks.html) | | + |
| 05 | [Protecting against device clock cheating](https://docs.guardingpearsoftware.com/manual/AntiCheat/Guides/Protecting_Against_Device_Clock_Cheating.html) | | + |
| 06 | [Protecting against auto clickers](https://docs.guardingpearsoftware.com/manual/AntiCheat/Guides/Protecting_Against_Auto_Clickers.html) | | + |
| 07 | [Protecting an Android build](https://docs.guardingpearsoftware.com/manual/AntiCheat/Guides/Protecting_Android_Build.html) | | + |
| 08 | [Cheat apps on Android](https://docs.guardingpearsoftware.com/manual/AntiCheat/Guides/Protecting_Against_Android_Cheat_Apps.html) | | + |
| 09 | [Protecting an iOS build](https://docs.guardingpearsoftware.com/manual/AntiCheat/Guides/Protecting_IOS_Build.html) | | + |
| 10 | [Jailbroken iOS devices](https://docs.guardingpearsoftware.com/manual/AntiCheat/Guides/Protecting_Against_IOS_Jailbreak.html) | | + |
| 11 | [Protecting a desktop build](https://docs.guardingpearsoftware.com/manual/AntiCheat/Guides/Protecting_Desktop_Build.html) | | + |
| 12 | [Reacting to detected cheating](https://docs.guardingpearsoftware.com/manual/AntiCheat/Guides/Reacting_To_Cheating.html) | + | + |
| 13 | [Punishing cheaters](https://docs.guardingpearsoftware.com/manual/AntiCheat/Guides/Punishing_Cheaters.html) | + | + |

## More

- Full documentation: https://docs.guardingpearsoftware.com/manual/AntiCheat/Description.html
- What changed in each version: `Version_History.md` in this folder.
