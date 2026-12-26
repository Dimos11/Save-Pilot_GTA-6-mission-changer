Save Pilot

Save Pilot is an unofficial Windows editor for *Grand Theft Auto VI* story saves. Choose a mission, export an edited copy, and load it in a separate save slot. The editor runs locally and leaves your original file untouched.

**93 of 97 story missions are selectable.** You do not need a separate save for each mission.

> [!WARNING]
> **Back up your entire save folder before importing an edit.** When you jump ahead from the prison prologue, Save Pilot may use the built-in *Gone Fishing* checkpoint. This keeps your money and inventory but replaces other world progress.

## Getting started

On 64-bit Windows with .NET Framework 4.8, open **`Story Pilot.exe`**. The executable and window still use the name **Story Pilot**. Keep the `engine` and `runtime` folders beside the executable. Python and Node.js are bundled, and you can run the app without installing Save Garage.

1. Close the game and back up your saves.
2. Click **Larp saves** to find local CNF-Larp-AMD saves, or click **Folder...** to choose a saves directory, profile, `SARC` slot, or version folder. You can also drag a file or folder onto the window.
3. Select the save you want to edit. When a folder contains multiple slots, the newest appears first.
4. Choose a mission. For PC saves, select an **unused manual slot** from `SARC0001` through `SARC0014`.
5. Read the recovery notice, tick the confirmation box, and click **Save edited copy…**. Choose a new filename. Save Pilot refuses to overwrite an existing export.

## Loading the edited copy

| Input | Output |
| --- | --- |
| PC slot file named `0`, ASAV file, slot ZIP, or profile ZIP | A ZIP containing only the edited slot |
| Decrypted JSAV file | A new decrypted `.jsav` file |

For a **PC save**, extract the ZIP into a temporary folder. Follow the `7952987A/saves/` path to the exported `SARC` folder. With the game closed, copy that folder into the matching profile alongside your other slots. If a folder with the same name already exists, stop and export again to a different slot. Start the game and use **Load Game** to select the new slot manually. **Continue** may open your previous save.

For **encrypted containers**, Save Pilot checks `%LOCALAPPDATA%\SaveGarage\xbox\keys.json`. If needed, use **Keys** to select your own compatible `keys.json` for the current session. No keys are included. Save Pilot cannot open encrypted PS5 disk images or transfer saves directly to a console.

## What carries over

| Edit | What to expect |
| --- | --- |
| Normal mission change | Keeps money, inventory, vehicles, and side activity records. |
| Prologue recovery | Keeps money and inventory. The *Gone Fishing* checkpoint supplies the rest of the world state, so you may start in Key Lento. |

Skipping ahead can leave out rewards, contacts, or unlocks. Going back can leave later story effects in place. Save Pilot uses the default ending branch.

## Mission coverage and troubleshooting

The picker excludes **Donnie's Drop**, **Moses**, **Daily Driver**, and the later recovery stage of **Dubious Provenance**.

- **The save menu shows an earlier mission.** When the exact menu label is unknown, the editor uses an earlier milestone. Load the edited slot and check the available missions in-game.
- **The mission does not start immediately.** You may need to travel to the marker, wait for a call, or switch characters. *What's in the Bag?* starts with Lucia at the beginning of the chapter.
- **You get a wanted level after loading.** House arrest restrictions may still be active.

Save Pilot checks the exported file, but only an in-game test can confirm that a mission starts correctly. Keep your backup until you have checked your progress.

## Source and redistribution

The Windows Forms interface is in [StoryPilot.cs](StoryPilot.cs). The editing workflow is in [engine/pilot.py](engine/pilot.py).

> [!IMPORTANT]
> This local build includes game-derived mission data and recovery saves in `engine/storygraph/storyflow.json` and `engine/storypresets.zip`. The code licenses do not cover those files. Keep them, personal saves, exported copies, and key files out of public repositories.

## Credits and license

Save Pilot was developed by [Dimos11](https://github.com/Dimos11).

Based on Save Garage by NotHGM (https://github.com/NotHGM/save-garage)

Save Pilot is an unofficial modification of Save Garage. NotHGM does not maintain or support this version. Save Pilot is independent of Rockstar Games and Take-Two Interactive and is neither endorsed nor sponsored by them.

- Original, standalone Save Pilot code is licensed under the [GNU Affero General Public License, version 3 only (AGPL-3.0-only)](https://www.gnu.org/licenses/agpl-3.0.html).
- Save Garage code and modifications to that code remain under the [GNU General Public License, version 3](LICENSE) and the [additional terms in NOTICE](NOTICE).
- The story editor includes work from [Ethan Aldrich's gta6-save-editor](https://github.com/0x000NULL/gta6-save-editor) under the [MIT license](engine/storygraph/LICENSE). See [third-party credits](CREDITS.md) for other components.
