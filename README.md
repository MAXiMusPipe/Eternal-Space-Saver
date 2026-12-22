![Eternal Space Saver · 1.0 beta.6 · Windows x64 · Steam](docs/header.svg)

**English** · [Русский](README.ru.md)　|　[Prebuilt EXE](#exe) · [Presets](#modes) · [Restore](#restore) · [Build from Git](#build)

# Eternal Space Saver

[**⬇️ Download ZIP for Windows x64**](https://github.com/MAXiMusPipe/Eternal-Space-Saver/releases/download/v1.0.0-beta.6/EternalSpaceSaver-1.0-beta.6-win-x64.zip) · [Release notes](https://github.com/MAXiMusPipe/Eternal-Space-Saver/releases/tag/v1.0.0-beta.6)

Free up disk space while keeping the DOOM Eternal campaign and both expansions. Preview how much space you can save by reducing texture detail. You can also remove the startup logos independently.

*Developed by MAXiMusPipe with AI assistance from OpenAI Codex.*

**1.0 beta.6** supports Steam Build ID `25216728` on Windows x64. The app requires .NET Framework 4.8 or later. Other game builds and storefronts are currently unsupported.

> [!WARNING]
> **The app modifies game files without keeping backups.** You may see less detail or encounter texture streaming issues. Restoring the originals through Steam may download tens of GB and overwrite other mods.

![Eternal Space Saver showing estimated savings for the 1024 preset](docs/preview-en.png)

*The screenshot uses sample data.*

<a id="exe"></a>
## 🚀 Run the prebuilt EXE

1. Download [EternalSpaceSaver-1.0-beta.6-win-x64.zip](https://github.com/MAXiMusPipe/Eternal-Space-Saver/releases/download/v1.0.0-beta.6/EternalSpaceSaver-1.0-beta.6-win-x64.zip). The **Source code** archive is for [building the app yourself](#build).
2. Extract the ZIP into its own folder. Close DOOM Eternal and its launcher. Wait for Steam to finish any downloads for the game.
3. Run `EternalSpaceSaver.exe`. No installation, Python or .NET SDK is required. Use **RU / EN** to switch languages. The **GitHub** button opens this repository in your default browser.
4. Check the path at the top of the window. If detection fails, click **Find game** and select `DOOMEternalx64vk.exe` in the game folder.
5. Choose a [preset](#modes). The top of the window shows estimated savings. Check the bottom for the temporary free space required **on the drive containing the game**.
6. Click **Verify** and wait for the SHA-256 checks to pass. Click **Optimize** and confirm. Keep the game closed and avoid updates until processing finishes.
7. Check the menus and play a familiar level. Look at large illustrations, weapons and nearby surfaces to see how much detail has changed.

<a id="modes"></a>
## 🎛️ Choose a preset

| Goal | What to select |
| :--- | :--- |
| Keep more fine detail | Choose **2048 px** under **Texture compression**. |
| Save the most space | Leave **1024 px** selected. This is the default. |
| Skip the logos before the menu | Click **Remove** under **Startup video**. Story videos stay intact. |
| Remove only the startup video | Click the active texture preset again to deselect it, then click **Remove**. |

The limit applies to the longer edge of affected textures. The app removes levels of detail above that limit from the archives. Screen resolution and graphics settings stay the same. Click an option again to deselect it before processing. To go from **1024 back to 2048**, [restore the originals](#restore) first.

### 📊 Example savings

The test installation saved **30.21 GB** with the 1024 preset and the startup video removed.

| Stage | Game folder size |
| :--- | ---: |
| Original installation | 89.52 GB |
| After processing 25 archives at 1024 | 59.33 GB |
| After removing `Boot_Sequence.bk2` | **59.31 GB** |

These measurements come from a staged test before the EXE was released. The app verified all 25 resulting archives. A full EXE run on a clean installation and a playthrough of every level and expansion remain untested. Check the estimate in the app for your installation.

<a id="restore"></a>
## ↩️ Restore the original files

**Verify** runs a read-only SHA-256 check. With a texture preset selected, it checks the archives listed in the profile. It also checks the startup video if present. Deselecting the texture preset skips the archives.

**Restore via Steam** asks Steam to verify the entire game. Close the game and launcher, click the button and confirm. Wait for Steam to finish downloading, then reopen the app. You can also start the check in Steam under **Properties → Installed Files → Verify integrity of game files**.

<details>
<summary><strong>🧰 Troubleshooting</strong></summary>

- **Waiting for Steam.** Check Downloads in Steam. The estimate refreshes automatically when Steam finishes working on the game.
- **The estimate shows 0 Mb after processing.** The estimate shows additional savings. Select a preset, check how much the textures have already saved and click **Verify**.
- **Low disk space.** The app creates a temporary file for one archive at a time. Free up the amount shown at the bottom of the window on the game drive.
- **Processing stopped.** Completed changes stay on disk. Reopen the app, select the same preset and verify the files before continuing.
- **Build or SHA-256 mismatch.** Check the game folder and Build ID. A different build needs a matching profile. Other mods can affect verification. Keep the records in `%LOCALAPPDATA%\EternalSpaceSaver` so the app can recognize 2048 archives.
- **Missing textures or crashes.** Restore the originals via Steam. If you try again, start with 2048.

</details>

<a id="build"></a>
## 🛠️ Build from Git

You need Windows x64, Git, PowerShell 7, .NET SDK 8 or later and .NET Framework 4.8. Run the following commands in PowerShell to build the [release source](https://github.com/MAXiMusPipe/Eternal-Space-Saver/tree/v1.0.0-beta.6) at tag v1.0.0-beta.6. The main branch may contain newer changes.

```powershell
git -c core.autocrlf=false clone --branch v1.0.0-beta.6 https://github.com/MAXiMusPipe/Eternal-Space-Saver.git EternalSpaceSaver
Set-Location .\EternalSpaceSaver
pwsh -NoProfile -File .\build.ps1
```

The output is `dist\EternalSpaceSaver.exe`. Continue from [step 2](#exe), skipping extraction.

<details>
<summary><strong>🧪 Developer tests</strong></summary>

Build and run the tests against synthetic archives.

```powershell
pwsh -NoProfile -File .\build.ps1 -Tests
.\dist\Tests.exe
```

For an additional read-only check of the installed game, run `.\dist\Tests.exe --audit`.

</details>

[How processing works](docs/PROCESS.md) · [Source code](app/) · [Profile](app/profile.txt) · [Quick start EN / RU](docs/QuickStart.txt)

---

Unofficial project unaffiliated with id Software or Bethesda. No DOOM Eternal game archives are included. The startup video option follows [Big Boss’s Steam guide](https://steamcommunity.com/sharedfiles/filedetails/?id=3545220530).
