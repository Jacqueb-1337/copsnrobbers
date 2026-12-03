# Cops n Robbers Revival Project

Community effort to restore online / LAN multiplayer for the original *Cops n Robbers* Android game by reverse-engineering the protocol and injecting a custom mod loader.


## Download and play

1. Download the **Universal Android APK** from the [latest GitHub release](https://github.com/Jacqueb-1337/copsnrobbers/releases/latest).
2. Open the APK on your Android device, allow installs from your browser or file manager if prompted, and install it.
3. Open Cops N Robbers and choose **Multiplayer** to play on the revival network.

The APK includes what you need to play. You do not need to install Project V7 Patcher, download any DLLs, or copy files into a CNRMods folder. Extra mods are optional.

The APK includes the original ARMv7 game path for 32-bit Android and the Project V7 compatibility path for modern ARM64 devices. The new launcher was tested on a OnePlus 12R (ARM64).

If Android rejects an update over an older install, back up your local saves and settings before uninstalling anything. APKs signed with different keys cannot update each other in place.

---

## Repository layout

```
cnr-revived-web/          Node.js master + game server (TCP, Photon-like protocol)
APK_Build_Active/     Legacy APK build files and mod source
  target_modloader.apk   Legacy development build
  IPRedirectMod.cs       Baked-in mod: redirects Photon connections, loads other mods
  CNRSettingsMod.cs      Drop-in mod: in-game HUD editor + settings overlay
hooking/              IL patching scripts and reference material
Archive/              Old backups, earlier attempts, docs
```

---

## Legacy mod loader (for developers)

This section documents the older development APK. It is not required to play the current release.

### 1  APK patch (Assembly-CSharp.dll)

`target_modloader.apk` contains two patched game classes that act as the mod loader. No patching of `Extensions` or any other class is needed  only these two:

**`MainMenuDirector.Awake()`** calls `MainMenuDirector.LoadMods()` (static, also callable from elsewhere):

```csharp
public static void LoadMods()
{
    string dir = "/storage/emulated/0/CNRMods";
    Directory.CreateDirectory(dir);
    foreach (string path in Directory.GetFiles(dir, "*.dll"))
    {
        Type t = Assembly.Load(File.ReadAllBytes(path)).GetType("CNRMods.ModEntry");
        t?.GetMethod("Load", BindingFlags.Static | BindingFlags.Public)?.Invoke(null, null);
    }
}
```

This loads any DLL that exposes `CNRMods.ModEntry.Load()`  that's `CNRMod.dll`.

**`CNRMod.LoadExternalMods()`** is called from `CNRMods.ModEntry.Load()` and does a second pass over the folder, finding **the first `public static void Load()` in any type** in each remaining DLL:

```csharp
private static void LoadExternalMods()
{
    foreach (string path in Directory.GetFiles("/storage/emulated/0/CNRMods", "*.dll"))
    {
        if (Path.GetFileName(path).Equals("CNRMod.dll", StringComparison.OrdinalIgnoreCase)) continue;
        Assembly asm = Assembly.Load(File.ReadAllBytes(path));
        foreach (Type t in asm.GetTypes())
        {
            MethodInfo m = t.GetMethod("Load", BindingFlags.Public | BindingFlags.Static,
                                       null, Type.EmptyTypes, null);
            if (m != null) { m.Invoke(null, null); break; }
        }
    }
}
```

This means extra mods (`CNRSettingsMod`, `CNRRecordingMod`, etc.) don't need to follow the `CNRMods.ModEntry` naming convention  **any public static `Load()` method in any class will be found and called**.

This let developers update an individual mod without rebuilding the legacy APK.

### 2  /sdcard/CNRMods/ folder

Drop compiled mod DLLs here. The loader finds them automatically on the next game launch.

| File | Purpose |
|------|---------|
| `CNRMod.dll` | Required only for the legacy manual setup. Redirects Photon traffic to your custom server, reads `server.cfg`, and calls `LoadExternalMods()` to chain-load other mods. |
| `CNRSettingsMod.dll` | Optional. Adds an in-game settings overlay and HUD position/scale editor. |
| `CNRRecordingMod.dll` | Optional. Restores the in-game record button with real H.264 MP4 output via Android MediaCodec. |
| `server.cfg` | Plain-text config read by `CNRMod`. |

**server.cfg format:**

```
SERVER_IP=172.28.48.1
```

Set this to the IP address of the machine running the Node.js server.

### 3  Mod loading chain (summary)

```
Game starts  →  MainMenuDirector.Awake()
  └─ MainMenuDirector.LoadMods()
       └─ finds CNRMod.dll  →  CNRMods.ModEntry.Load()
            ├─ reads server.cfg, patches Photon connection target
            └─ LoadExternalMods()
                 ├─ finds CNRSettingsMod.dll  →  SettingsModEntry.Load()
                 ├─ finds CNRRecordingMod.dll →  RecordingModEntry.Load()
                 └─ finds any other *.dll     →  first public static Load()
```

---

## Server  Node.js

The server lives in `cnr-revived-web/`. No extra dependencies are required.

### Requirements

- Node.js ≥ 18
- Ports **5055** (master) and **5056** (game) open in your firewall

### Start

```powershell
cd cnr-revived-web
npm start
```

Or pass explicit IPs for multi-network setups (e.g. WSA + ZeroTier):

```powershell
node index.js 172.28.48.1 172.29.99.63
```

If no IPs are given, the server auto-detects all non-loopback IPv4 addresses on the machine.

The console will print the `SERVER_IP` value to use in `server.cfg`.

### Ports

| Port | Purpose |
|------|---------|
| 5055 | Master server  room listing, authentication |
| 5056 | Game server  in-room traffic |
| 1337 | Web console (browser status dashboard) |

---

## Building mods

Mods are plain C# class libraries targeting **.NET 3.5 / Unity 4 Mono**. The compiler used is the one shipped with .NET Framework 4 (`csc.exe /nostdlib`).

```powershell
# From the repo root:
.\build.ps1 mod           # CNRMod.dll
.\build.ps1 settings      # CNRSettingsMod.dll
.\build.ps1 recording     # CNRRecordingMod.dll
.\build.ps1 all           # all of the above
.\build.ps1 recording -NoDeploy   # build only, don't push to device
```

Source files live in `cnr-revived-web/mods/<ModName>/<ModName>.cs`. Reference DLLs are taken from the extracted APK at `APK_Build_Active/apk_source/assets/bin/Data/Managed/`.

### Writing a new mod

The only requirement is **a public static `Load()` method somewhere in your DLL**. Class name and namespace don't matter for the secondary loader. Convention used by existing mods:

```csharp
// MyMod.cs
using UnityEngine;

namespace MyModNamespace
{
    public static class MyModEntry
    {
        public static void Load()
        {
            var go = new GameObject("MyMod_Root");
            go.AddComponent<MyModBehaviour>();
            GameObject.DontDestroyOnLoad(go);
        }
    }

    public class MyModBehaviour : MonoBehaviour
    {
        private void Awake() { /* runs once */ }
        private void Update() { /* runs every frame */ }
        private void OnGUI() { /* IMGUI overlay */ }
    }
}
```

In the legacy developer build, place the compiled DLL in `/sdcard/CNRMods/`. The loader will pick it up on the next launch.

**Optionally register with CNRMod** so your version appears in the in-game mod manager:

```csharp
// In Load(), after the GameObject is created:
try
{
    foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
    {
        if (!asm.GetName().Name.Equals("CNRMod", StringComparison.OrdinalIgnoreCase)) continue;
        var t = asm.GetType("CNRMods.ModEntry");
        var m = t?.GetMethod("RegisterMod", BindingFlags.Public | BindingFlags.Static,
                              null, new[] { typeof(string), typeof(string) }, null);
        m?.Invoke(null, new object[] { "MyMod", "1.0.0" });
        break;
    }
}
catch { }
```

---

## Enemy health and damage

The decompiled game code splits enemy combat into two separate systems:

1. The older prefab family in [Assembly-CSharp.dll.decompiled.cs](APK_Build_Active/Assembly-CSharp-decompiled/Assembly-CSharp.dll.decompiled.cs) uses `enemyLogic` and `BulletEnemy`.
2. The single-mode enemy family in [Assembly-CSharp.dll.decompiled.cs](APK_Build_Active/Assembly-CSharp-decompiled/Assembly-CSharp.dll.decompiled.cs) uses `SingleEnemyLogic` and `WeaponScript`.

### Old prefab family

These prefabs are handled by `enemyLogic`:

- `Enemy1(Clone)`
- `Enemy2(Clone)`
- `Enemy3(Clone)`
- `Enemy4(Clone)`
- `Friend(Clone)`
- `Friend2(Clone)`

Their base health is `100`.

Damage is applied by `BulletEnemy`, which chooses a damage band from the shooting prefab name:

- `Enemy1(Clone)` -> `15` to `25`
- `Enemy2(Clone)` -> `10` to `20`
- `Enemy3(Clone)` -> `30` to `40`
- `Enemy4(Clone)` -> `51` to `99`
- `Friend(Clone)` -> `20` to `50`

`BulletEnemy` then calls `enemyLogic.ReceiveDamage(int)` in team mode, or `enemyLogic.decreaseBlood(int)` in the other hit path. Both methods subtract raw integer damage from the shared `blood` field and destroy the bot at zero HP.

### Single-mode enemy family

These prefabs are handled by `SingleEnemyLogic`:

- `knifeEnemy`
- `gunEnemy`
- `snipeEnemy`
- `grenadeEnemy`

Their base health is `130`, then `SingleEnemyLogic.Start()` scales it by difficulty and enemy tier:

- Difficulty 1: custom `182`, elite `208`, boss `234`
- Difficulty 2: custom `208`, elite `234`, boss `260`
- Difficulty 3: custom `234`, elite `260`, boss `286`

`DamageRate` also scales with difficulty, but the actual attack damage is not hard-coded in the enemy prefab itself. Instead, the enemy chooses a weapon ID on spawn and fires through `WeaponScript.FireInSingleMode()`, which assigns `Bullet.bulletDamage` based on the selected weapon and its upgrade level.

Spawn/loadout mapping:

- `knifeEnemy` -> `BallisticKnife` or `GingerbreadKnife`
- `gunEnemy` -> `Deagle`, `STW-25`, `M87T`, `MP5KA4`, `G36K`, `GLOCK21`, `MP5KA5`, `UZI`, `M249`, `CandyRifle`, `SantaGun`
- `sniperEnemy` -> `AWP` or `ChristmasSniper`
- `grenadeEnemy` -> `M67`, `MilkBomb`, or `GingerbreadBomb`

### Practical takeaway

- If you are tuning the old `Enemy1` to `Enemy4` bots, you are adjusting fixed HP plus projectile damage ranges.
- If you are tuning the single-mode enemies, you are tuning tier-scaled HP and weapon-specific bullet damage, not one universal damage value.
- `SingleEnemyLogic.DamageRate` is part of the enemy scaling, but the code path that actually sets outgoing bullet damage lives in `WeaponScript`.

---

## Progress

| Milestone | Status |
|-----------|--------|
| Class name deobfuscation | ✅ Done |
| Custom C# DLL injection | ✅ Done |
| Mod loader (generic, APK-level) | ✅ Done |
| IP redirect (Photon → custom server) | ✅ Done |
| Discovery / room listing (custom server) | ✅ Done |
| HUD editor + settings overlay | ✅ Done |
| Protocol (Photon forced into TCP mode  no UDP translation needed) | ✅ Done |
| Room loading / joining | ✅ Done |
| Full handshake + live matches | ✅ Done |
| Packaging, signing, public release | ✅ Done |
