# Pomodoro Garden

A focus timer for Android. Every finished session plants something in one of your gardens.

![Focus, garden, plants and history screens](docs/screens.png)

## Download

**[Download the latest Android test build](https://github.com/Anubhav-Ghosh1/Pomodoro/releases/download/test-build/PomodoroGarden.apk)** (Android 8.0 or newer, 64-bit)

Open it on your phone and allow installs from your browser if Android asks.

## Publish a new build (fast)

Build in Unity with **Pomodoro Garden > Build test APK**, then run in Git Bash:

```
bash tools/publish-apk.sh
```

This uploads the finished APK to the `apk` branch, and GitHub copies it to the download link. Unity does not run on GitHub, and pushing code to `main` never starts a build.

## Build on GitHub (slow, off by default)

Go to **Actions > Android APK > Run workflow** and tick **Build with Unity on GitHub**. It downloads a Unity image of about 8 GB first, so expect it to be much slower than building locally. Left unticked, the workflow only republishes the APK that was last uploaded.

It needs these repository secrets (**Settings > Secrets and variables > Actions**): `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD`. See the [GameCI activation guide](https://game.ci/docs/github/activation).

## Ads

The LevelPlay app key and the rewarded, interstitial and banner ad unit ids are in `PomodoroGarden/Assets/Resources/AdConfig.asset`. In Unity: **Pomodoro Garden > Edit ad ids**.

## Project

Unity 6000.6.0f1. Open the `PomodoroGarden` folder.

- `Assets/Scripts/Core`: timer, growth, garden and history rules, covered by `Assets/Tests`
- `Assets/Scripts/App`: screens, artwork and ads

The Inter font is licensed under the SIL Open Font License.
