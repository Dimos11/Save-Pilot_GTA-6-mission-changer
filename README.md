# Save Pilot
This repository was made with the assistance of ChatGPT Codex (Model GPT-6.3 Astra Medium effort)

**SOME MISSIONS CURRENTLY DON'T WORK (https://github.com/Dimos11/Save-Pilot_GTA-6-mission-changer/edit/main/README.md#mission-coverage-and-troubleshooting**

**Map fog isn't cleared by changing the missions**

**[Download the Windows x64 ZIP](https://github.com/Dimos11/Save-Pilot_GTA-6-mission-changer/releases/download/v1.0.0-beta.1/Story-Pilot-v1.0.0-beta.1-win-x64.zip)** · [Release notes and checksum](https://github.com/Dimos11/Save-Pilot_GTA-6-mission-changer/releases/tag/v1.0.0-beta.1)

Extract the complete ZIP before launching. The file paths below refer to that extracted folder.

[How Save Pilot works](HOW-IT-WORKS.md) | [Windows source](source/StoryPilot.cs) | [Editing engine](engine/) | [Build instructions](source/BUILD.md) | [Credits](CREDITS.md)

The repository contains the application source. The runtime and the two mission data files are supplied in the Windows ZIP. GitHub’s automatic source archives for this tag contain only the README and license. The Windows ZIP includes the source, build instructions and `HOW-IT-WORKS.md`.

Save Pilot is an unofficial Windows editor for *Grand Theft Auto VI* story saves. Choose a mission, export an edited copy, and load it in a separate save slot. The editor runs locally and leaves your original file untouched.

**93 of 97 story missions are selectable.** You do not need a separate save for each mission.

> [!WARNING]
> **Back up your entire save folder before importing an edit.** When you jump ahead from the prison prologue, Save Pilot may use the built-in *Gone Fishing* checkpoint. This keeps your money and inventory but replaces other world progress.

## Getting started

On 64-bit Windows with .NET Framework 4.8, open **`Story Pilot.exe`**. Keep the `engine` and `runtime` folders beside the executable. Python and Node.js are bundled. No separate installation is needed.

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

For **encrypted containers**, Save Pilot checks for a local key file. If prompted, use **Keys** to select your own compatible `keys.json` for the current session. No keys are included. Save Pilot cannot open encrypted PS5 disk images or transfer saves directly to a console.

## What carries over

| Edit | What to expect |
| --- | --- |
| Normal mission change | Keeps money, inventory, vehicles, and side activity records. |
| Prologue recovery | Keeps money and inventory. The *Gone Fishing* checkpoint supplies the rest of the world state, so you may start in Key Lento. |

Skipping ahead can leave out rewards, contacts, or unlocks. Going back can leave later story effects in place. Save Pilot uses the default ending branch.

## Mission coverage and troubleshooting

The picker excludes **Donnie's Drop**, **Moses**, **Daily Driver**, **Gone Fishing**, **Just a Scratch**, **Lab Fees**, **Unwanted Attention**, **Donnie's Drop**, **Day Release**, **Tourist Trap**, **Just Moved In**, **Moses**, **Daily Driver**, **Mami Knows Best**, **Safe Word**, **Dubious Provenance**, **Lawyer Up**, **Delivery Method**, **Doggie Bag**, **Operation Savage Glory** and the later recovery stage of **Dubious Provenance**.

- **The save menu shows an earlier mission.** When the exact menu label is unknown, the editor uses an earlier milestone. Load the edited slot and check the available missions in-game.
- **The mission does not start immediately.** You may need to travel to the marker, wait for a call, or switch characters. *What's in the Bag?* starts with Lucia at the beginning of the chapter.
- **You get a wanted level after loading.** House arrest restrictions may still be active.

Save Pilot checks the exported file, but only an in-game test can confirm that a mission starts correctly. Keep your backup until you have checked your progress.

## Source and redistribution

The Windows Forms source (`StoryPilot.cs`) and build icon are included in `source/`. Include the corresponding source when distributing the program. The editing workflow is in engine/pilot.py.

> [!IMPORTANT]
> Keep personal saves, exported copies, and key files private. See [Mission data and recovery checkpoints](#mission-data-and-recovery-checkpoints) for the origin and licensing of the two bundled data files.

## Authors and code credits

[**Dimos11**](https://github.com/Dimos11) leads Save Pilot and tested mission switching in-game. The project adds a Windows interface and a workflow for selecting a mission, checking the result, and writing a new save. The implementation was developed with OpenAI Codex.

### Save Pilot files

| File | Contribution |
| --- | --- |
| `StoryPilot.cs` | Windows interface, file and folder selection, slot picker, and export controls. The source is included in `source/`. |
| pilot.py (`engine/pilot.py`) | Opens the selected save, runs the edit, verifies the result, and writes the new file. |
| missiongraph.py (`engine/missiongraph.py`) | Connects the story planner to the save engine, checks the active mission, and updates the load menu. |
| storytransfer.py (`engine/storytransfer.py`) | Handles checkpoint recovery and carries inventory and account records into the recovered save. |
| missionorder.py (`engine/missionorder.py`) | Contains experimental mission ordering helpers. |
| runner.js (`engine/storygraph/runner.js`) and targets.json (`engine/storygraph/targets.json`) | Connect the local planner to Save Pilot and map mission IDs to story nodes. |

### Story planner and data

[Ethan Aldrich](https://github.com/0x000NULL) wrote the original [gta6-save-editor story planner](https://github.com/0x000NULL/gta6-save-editor/blob/main/storyskip.js). Save Pilot’s storyskip.js (`engine/storygraph/storyskip.js`) adapts that code to preserve non-story records during rewinds. See the MIT license (`engine/storygraph/LICENSE`) and source notes (`engine/storygraph/ORIGIN.txt`).

### Mission data and recovery checkpoints

#### `engine/storygraph/storyflow.json` · Story graph

Save Pilot uses the `STORYFLOW` dataset from the [live ViceHook save editor](https://vicehook.com/save-editor/editor.html), built from [Ethan Aldrich’s open-source gta6-save-editor](https://github.com/0x000NULL/gta6-save-editor). The graph describes mission progression for GTA VI on Xbox Series, build 1.0.2.1. Save Pilot uses it to determine which story events lead to the selected mission.

The upstream project publishes its editor code under the MIT license. Its [README](https://github.com/0x000NULL/gta6-save-editor#readme) explains that the game-derived JSON and binary inputs are omitted from the source repository. We have not verified a separate redistribution license for the graph.

#### `engine/storypresets.zip` · Recovery archive

[**Dimos11**](https://github.com/Dimos11) supplied the unedited saves used to build this archive for Save Pilot. The project’s build script selected 13 checkpoints from those saves, cleared the inventory and financial ledger sections, and packaged the resulting records with an index. All 13 checkpoints were verified against the supplied saves.

Save Pilot uses the *Gone Fishing* checkpoint to recover from the prison prologue. It copies the player’s inventory and financial records into that checkpoint before applying the selected mission. Other world progress comes from the checkpoint.

The archive was assembled specifically for Save Pilot from gameplay saves. It still contains game-generated world data. The project’s code license makes no claim over third-party content in either data file.

### Save Garage engine

Based on Save Garage by NotHGM (https://github.com/NotHGM/save-garage)

Save Pilot is an unofficial modified version of Save Garage. NotHGM does not develop, review, or support Save Pilot.

The 24 Python files below match the Windows release of Save Garage 1.69.1 byte for byte. Its Missions tab reports progress. Save Pilot adds mission switching and uses the existing engine to read, rebuild, and package saves.

| Files under `engine/` | Credit and contribution |
| --- | --- |
| `missions.py`, `storyfixes.py`, `tasks.py`, `checklist.py` | [NotHGM](https://github.com/NotHGM) — mission catalog, story state, task records, and completion checks. |
| `featurelib.py`, `encsave.py`, `savekeys.py` | NotHGM — shared save-section helpers, encrypted image utilities, and section and field names. Save Pilot does not expose PS5 image editing. |
| `money.py` | [CoreyLyu76](https://github.com/CoreyLyu76/gta6-save-editor) and NotHGM — money editing and save padding. |
| `platforms.py` | NotHGM — profile and slot handling. ZIP validation and slot replacement include work adapted from [spk-c’s ViceHex](https://github.com/spk-c/ViceHex). Slot files follow [Noamb15’s gta6-ps5-to-victory](https://github.com/Noamb15/gta6-ps5-to-victory). |
| `xboxsave.py` | NotHGM — save container support, including ASAV code ported from Noamb15’s MIT-licensed project. The file header (`engine/xboxsave.py`) includes the original notice. |
| `savedit.py` | NotHGM — save editing helpers, including integration work credited to [expcodes](https://github.com/expcodes/save-garage). |
| `completiondata.py` | NotHGM — stunt data, with classification data from [jeanropke’s GTAVIMap](https://jeanropke.github.io/GTAVIMap/). |
| `moseslist.py`, `safehouse.py`, `socialposts.py`, `wymancars.py` | NotHGM — supporting modules for world and side activity records. |
| `gamelabels.py`, `gamenames.py`, `hashnames.py`, `itemnames.py`, `statnames.py`, `weapontypes.py` | NotHGM — lookup tables and helpers for game labels, names, and identifiers. |
| `meanings.py`, `textlabels.py` | Generated tables distributed with Save Garage. Their headers identify the generation scripts but do not name an individual author. |

The original Save Garage credits (`CREDITS.md`) list additional contributors and research sources across the upstream project.

### Bundled software

The Windows build includes Python (`runtime/LICENSE.txt`) and Node.js (`runtime/NODE-LICENSE.txt`). The Python cryptography (`runtime/Lib/site-packages/cryptography-44.0.3.dist-info/licenses/`) and CFFI (`runtime/Lib/site-packages/cffi-2.1.1.dist-info/licenses/`) projects provide additional runtime components.

## License

The repository [LICENSE](LICENSE) corresponds to `LICENSE-AGPL.txt` in the Windows ZIP. The ZIP’s `LICENSE` contains the upstream GPLv3 text.

- Original, standalone Save Pilot code is licensed under the [GNU Affero General Public License, version 3 only (AGPL-3.0-only)](https://www.gnu.org/licenses/agpl-3.0.html).
- Inherited GPL code and modifications to it remain under the GNU General Public License, [version 3](LICENSE-GPL.txt) and the [additional terms in NOTICE](NOTICE).

Save Pilot is independent of Rockstar Games and Take-Two Interactive and is neither endorsed nor sponsored by them.
