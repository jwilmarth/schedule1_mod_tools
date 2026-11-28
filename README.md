# Schedule I Mod Tools

A MelonLoader mod for **Schedule I** that adds a **MOD** app to the in-game phone: a toolbox for testing mods
(which also works as a cheat menu).

## Tools

- **Teleport:** jump to any property you own, including laundering businesses. Lists every owned place with a
  Teleport button. You need to be on foot (get out of any vehicle first).

More tools will be added to the same app.

## Using it

Open the phone (Tab) and tap **MOD**. Esc or the Close button closes the window. There's deliberately no
keyboard shortcut.

## Requirements

- Schedule I (Steam, IL2CPP build) with [MelonLoader](https://github.com/LavaGang/MelonLoader) 0.7.x installed and
  the game started once (so `MelonLoader\Il2CppAssemblies` exists)
- .NET SDK 6 or later to build

## Building

If the game isn't at `D:\SteamLibrary\steamapps\common\Schedule I`, change `GameDir` in `ModTools/ModTools.csproj`.

```bash
dotnet build ModTools -c Release
```

The build copies `ModTools.dll` into the game's `Mods` folder. If the game is running, the old DLL is moved to
`ModsOld` and the new one loads on the next start.

## Notes for contributors

- **No Harmony hooks on the phone.** Hooks put .NET code inside the game's call; if the game errors internally
  inside a hooked function, it can't unwind through the .NET code and the game aborts. The app icon is added by
  polling for the home screen instead, and game scripts are stripped from the copied icon.
- **IMGUI is only partly present in this IL2CPP build.** Text fields, `GUI.DrawTexture`, scroll views and many
  convenience overloads are missing or fail at runtime. Stick to `GUI.Window`, `GUI.Box/Button/Label(Rect, ...)`,
  `GUILayout` calls that take an `Il2CppReferenceArray<GUILayoutOption>`, and `GUILayoutUtility.GetRect` with a style.
- `MelonLoader\Latest.log` gets `[trace]` lines for notable actions (window open/close, teleports).

## Project layout

- `ModTools/Mod.cs`: entry point, guarded per-frame steps
- `ModTools/PhoneIcon.cs`: the MOD phone app icon
- `ModTools/ToolsWindow.cs`: the tools window
- `ModTools/Teleport.cs`: owned property list and teleporting
