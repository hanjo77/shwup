# Unity editor version

The project uses **Unity 6000.3.29f1 (Unity 6.3 LTS)**. Every machine that opens the project must use
exactly this version, otherwise Unity rewrites `ProjectSettings/ProjectVersion.txt` and the package lock
file, and the two machines keep "upgrading" each other.

## Why this version

- **Security:** Unity editor versions before 6000.0.58f2 (and the 6.3 betas before 6000.3.0b4) are affected
  by CVE-2025-59489 (untrusted search path, Android/Windows/macOS/Linux players).
  See <https://unity.com/security/sept-2025-01>. 6000.0.49f1 was affected.
- **Support:** Unity 6.0 LTS reached end of support in October 2026. Unity 6.3 LTS is supported until
  December 2027, so it receives security and platform fixes (Android API levels, Xcode) for the Quest
  and mobile releases.
- Unity 6.6 is a newer "Update" release without LTS; only consider it for a feature 6.3 does not have.

When updating later, stay on the newest **6000.3.x** patch: change the version here, in the README and in
`ProjectSettings/ProjectVersion.txt` (Unity does that on open), and install it on both machines.

## Installing on both machines (Unity Hub)

Do this on the Mac **and** on the Windows PC.

1. Open **Unity Hub → Installs → Install Editor**. If 6000.3.29f1 is not listed under "Official releases",
   open <https://unity.com/releases/editor/whats-new/6000.3.29f1> and click **Install** (opens the Hub).
2. Select these modules:

   | Module | Windows PC (Quest) | Mac (iOS + Android) |
   | --- | --- | --- |
   | Android Build Support + OpenJDK + Android SDK & NDK Tools | ✅ | ✅ |
   | iOS Build Support | – | ✅ (needs Xcode from the App Store) |
   | Microsoft Visual Studio / Rider (optional IDE) | optional | optional |

   To add a module to an already installed editor: **Installs → ⚙ (gear) → Add modules**.
3. Open the project from the Hub with 6000.3.29f1. Confirm the "change editor version" dialog.
4. Wait for the import. Unity updates the built-in packages (URP, uGUI, Test Framework, ...) in
   `Packages/manifest.json` and `Packages/packages-lock.json` to the versions that belong to 6.3.
   **Commit those changes from the first machine**, then pull them on the second machine before opening it.
5. Check: no compile errors in the Console, **Project Settings → XR Plug-in Management → OpenXR** shows
   no red validation issues (use "Fix All" for the Android tab), and the EditMode tests pass
   (**Window → General → Test Runner**).

Uninstall 6000.0.49f1 afterwards (Hub → Installs → ⚙ → Uninstall) so the project is not opened with it by
accident.

## Package notes

- `com.unity.xr.openxr` is set to **1.16.1** (1.16.0 fixed a compile error with Unity 6000.3). Newer
  1.17+ releases change defaults (predicted time, foveated rendering method) and can be taken later on
  purpose.
- AR Foundation / ARKit / ARCore (flat mobile head steering): use the 6.3.x package line that the Package
  Manager offers for Unity 6.3, not 6.0.x.
