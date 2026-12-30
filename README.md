# Apex Loader

Mod menus for games you play alone, in one app. Free, made by Apex Studios.

### [Download Apex Loader for Windows](https://github.com/vexfropvexing-svg/apex-loader/releases/latest/download/Apex-Loader-Setup.exe)

Open the file, accept the license, pick a game and click **Inject**. If the game is not open, it opens with the mods in. If it is open, Apex Loader restarts it for you.

## Games

- Megabonk
- Poppy Playtime, chapters 1 to 5
- Undertale
- How to Fish
- Teardown (new, not tested in the finished game yet)
- Garry's Mod, single player only (new, not tested in the finished game yet)
- Valheim, your own world only (new, **not tested**)
- Choo-Choo Charles (new, **not tested**)
- Parcel Delivery Simulator (new, **not tested**)
- Prison Escape Simulator: Dig Out, with over 100 mods and 300 things to spawn

**Not tested** means just that: these three menus were written without having the games, and nobody has started them in the real game yet. They may do nothing, or only work in part. Back up your saves before you try one, and use **Feedback** to tell us what happens.

### Coming next

- Geometry Dash (it needs other tools than the rest, so there is no menu for it yet)

The games themselves are not included. You need to have them installed.

## Good to know

- Updates show up in the app as a blue leaf. One click puts them in.
- **Settings** has the game folders and other options, and you can read the license again at any time.
- **Play without mods** switches every mod off again.
- Use the mods alone. Do not take them into other people's games or onto leaderboards.
- Windows may warn you the first time, because the app is not signed with a paid certificate.

## Source code

The code of the app and of all the mod menus is in [Source](Source):

- **Apex Loader**: the app, the installer and the updater (C#)
- **Megabonk** and **How to Fish**: BepInEx mods (C#)
- **Poppy Playtime**, **Teardown** and **Garry's Mod**: Lua
- **Unity Games**: one menu for Valheim, Parcel Delivery Simulator and Prison Escape Simulator, which has much more of its own (C#)
- **Choo-Choo Charles**: the script that makes its menu out of the Poppy Playtime one
- **Undertale**: GameMaker code and the script that puts it into the game

It is here so you can see what the app does and learn from it. It is not open source: the [license](License.txt) still counts, so please do not sell it or publish it under another name. Game files, the mod loaders made by other people and the finished art pack are not part of the source.

## Feedback

Found a bug, or want another game? Click **Feedback** in the app, or [write it here](https://github.com/vexfropvexing-svg/apex-loader/issues/new/choose).

## License

Copyright (c) 2026 Apex Studios. Free to use and share unchanged, not for sale. See [License.txt](License.txt). Parts made by other people keep their own licenses, they are listed there.