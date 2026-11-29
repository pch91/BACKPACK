# BACKPACK

Anti-infinite-inventory mod for **Stationeers** (BepInEx + StationeersLaunchPad).

In the base game you can put a backpack inside a backpack, a box inside a box, and so on, which gives you unlimited storage and removes any need for logistics. BACKPACK closes that loophole while keeping the game playable.

## What it does

- **No storage inside storage.** Rules by kind of item:
  - **Backpacks, jetpacks, belts and uniforms** never go inside other storage.
  - **Crates are chests**: a crate holds anything (boxes and packs with contents, backpacks, belts, uniforms), and lander, rover and crate-mount slots accept a full crate. A crate cannot be placed inside another crate.
  - **Cardboard boxes and large boxes** can go inside storage (backpacks, belts, uniforms, other boxes) only when **empty** (configurable). With contents you see *"Empty it first: ..."*.
  - **Packs** (the disposable start-kit boxes: food bags, water bags, mining/portables/residential packages, insulated canister package, emergency supplies box) can go inside backpacks, belts, uniforms, boxes and crates **even with contents**. Nothing in the game can manufacture them and each one vanishes when unpacked, so this cannot build infinite storage. Cardboard boxes and large cardboard boxes (which players can manufacture) keep the "empty only" rule. Evidence: [docs/audit/pack-producibility.md](docs/audit/pack-producibility.md).
  - **Suits, body armor, portable composter, portal** and other items with free slots can go inside storage unless they currently hold storage-like contents (for example a backpack inside a suit). Batteries, filters and canisters in their normal slots never count.
  - A backpack can still be put into a suit worn by the player (vanilla), but not into a suit that is itself stored inside something.
  - Insulated canister packages are always allowed.
- **Reserved belt slot.** Every backpack and jetpack reserves one slot for a belt. You always carry one belt on your body and one inside your pack. Belts can only go into that slot, not into the other pack slots. Mining backpacks (Ore-only slots) have no belt slot.
- **Spawn handling.** Starting gear with a belt is placed into the reserved slot.
- **Safe.** The mod keeps no save data. Removing it does not corrupt saves, but any storage already nested inside other storage stays where it is.

## Install

Requirements: Stationeers, BepInEx and **StationeersLaunchPad**.

1. Copy the `BACKPACK` folder (with `About\About.xml` and `BACKPACK.dll`) to `Documents\My Games\Stationeers\mods\`.
2. Start the game and enable BACKPACK in the StationeersLaunchPad window.

**Multiplayer:** install the same version on the host and on every client. The game does not enforce this.

## Configuration

Edit it in the LaunchPad config panel, or in `BepInEx\config\net.pch91.stationeers.backpack.cfg`.

| Option | Default | What it does |
|---|---|---|
| `Enable Mod` | true | Turns everything on or off. |
| `Enable Backpack System` | true | Turns the restrictions and the reserved belt slot on or off. |
| `Log Level` | INFO | ERROR, INFO or DEBUG. |
| `Audit Log` | false | Writes one line per storage-capable prefab (name, class, slot type, slot count, slot types) plus a summary to `BepInEx\LogOutput.log` when prefabs load. Read-only, no gameplay change. |
| `Belt Slot Position` | 0 | Which pack slot is reserved for the belt (1 = first). 0 = last slot. A number above the slot count falls back to the last slot. Only change it if you modify the starting gear or use mods that change it. |
| `Allow Empty Boxes And Crates` | true | Empty boxes and crates may be stored inside storage. |
| `Allow Packs` | true | Packs in the `Pack List` may go inside any storage, even with contents. |
| `Pack List` | the 9 start-kit packs | Comma-separated PrefabNames of disposable boxes that nothing can manufacture. Remove a name if a mod adds a recipe or trade for it. |
| `Allow List` | (empty) | Comma-separated PrefabNames always allowed inside storage, for compatibility. |
| `Audit Log` | false | Logs every storage-capable prefab on load. No gameplay effect. |

> Upgrading from 0.0.0.1: the config file name and option names changed, so old settings are ignored.

## Build

Requires the .NET SDK and a Stationeers install (references come from it).

```powershell
dotnet build BACKPACK.csproj -c Release                                  # builds dist\BACKPACK
dotnet build -c Release -p:ModsDir="C:\Users\you\Documents\My Games\Stationeers\mods"   # also installs it
dotnet build -c Release -p:GameDir="D:\SteamLibrary\steamapps\common\Stationeers"       # other game install
```

The build never writes to `BepInEx\plugins`: LaunchPad loads the mod from the mods folder, and a DLL in both places would load it twice.

## Structure

```
BACKPACK.cs              plugin entry point, config and logger
patch/BackpackPatch.cs   storage rules, reserved belt slot, spawn slot
patch/AuditLog.cs        read-only storage audit (Audit Log option)
patch/StaticAttributes.cs  shared settings
About/About.xml          metadata for StationeersLaunchPad
```

## Credits

Pch91, Thunder321. Built with [BepInEx](https://github.com/BepInEx/BepInEx), [Harmony](https://github.com/pardeike/Harmony) and [StationeersLaunchPad](https://github.com/StationeersLaunchPad/StationeersLaunchPad).
