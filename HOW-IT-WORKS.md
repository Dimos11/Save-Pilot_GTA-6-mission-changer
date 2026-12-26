# How Story Pilot works

**Implementation guide · Windows x64 · v1.0.0-beta.1**  
The README calls the project Save Pilot. The executable is `Story Pilot.exe`. Both names refer to this build.

Story Pilot changes which story missions the game can offer when it reads a save. It does this by simulating story transitions offline, writing the resulting state into a new save, and checking that the requested mission appears in the active list. It does not run the game, start a mission script, or choose an objective within a mission.

**Three things can differ after a successful edit** — the mission available in the world, the title in the load menu, and the place where the character appears. Each comes from a different part of the save.

> **Before editing, close the game and back up the entire profile.** The app writes a separate file. Importing it into an occupied slot can still replace progress. Prison recovery replaces the world even when it preserves your inventory and money.

[Worked example](#worked-example) · [Opening a save](#opening-a-save) · [Recovery](#prison-recovery) · [Planning](#how-the-planner-chooses-a-route) · [Save sections](#what-changes-in-the-save) · [Percentages](#percentages-and-the-load-menu) · [Export](#verification-and-export) · [Mission index](#mission-index)

## Worked example

These are two consecutive tests using temporary copies. The second started from the decrypted contents of the first output. The results below come from inspecting the exported files. No in-game playthrough was performed for this trace.

| Step | First edit | Second edit |
| --- | --- | --- |
| Input | Clean PC slot reporting Prologue | Decrypted JSAV from the first edit |
| Target | First Impressions · `rob_drive` | Lab Fees · `com_kbos_shop` |
| Starting world | Recovery checkpoint | First edit’s world |
| Successful operation | Forward skip | Rewind and replay |
| Target node | `10BB0C98` | `AA6777D0` |
| Simulated content passes | 35 | 2 |
| Sections returned by the planner | All six standard sections | All six standard sections |
| Computed total progress | 19.936508% | 1.621509% |
| Available after reopening | Mami Knows Best, **First Impressions** | Gear Up, Just a Scratch, **Lab Fees**, Unwanted Attention |

For the first edit, the planner proposed “(Autosave) Car Service” from its last-completion statistic. Python selected **Dealer’s Choice** as a known menu milestone. The exported slot still contained the active First Impressions node. On the second edit Python resolved the label Lab Fees, but a standalone JSAV has no outer PC slot header to display it.

A simulated pass is an intermediate content result. Its count need not match a walkthrough’s mission number. The planner stops with the target available, without passing the target itself.

## Process boundaries

~~~text
Story Pilot.exe   Windows Forms, selection and confirmation
    |
    | one JSON request per Python process
    v
engine/pilot.py   reads the source, selects a slot, manages export
    |
    +-- platforms.py / xboxsave.py     PC folders, archives and containers
    +-- featurelib.py / money.py       JSAV sections, balances and rebuilding
    +-- storytransfer.py               recovery checkpoint and personal records
    |
    +-- missiongraph.py                selects the allowed sections
            |
            | {texts, mid} over standard input
            v
        runtime/node.exe -> engine/storygraph/runner.js
            +-- targets.json          picker ID to candidate node IDs
            +-- storyflow.json        graph, behavior tables and start state
            +-- storyskip.js          simulation, serialization and checks
            |
            +-- changed sections and report fields back to Python
~~~

The Windows source is `source/StoryPilot.cs` in the release ZIP. Each UI operation starts `runtime/python.exe -B engine/pilot.py` in the application folder. The form serializes a UTF-8 request, closes the input stream, reads standard output and error, and waits up to 120 seconds for Python. Python gives the Node subprocess 60 seconds. There is no background save watcher. The editing path does not upload the save. The attribution link opens a website only when clicked.

| Request | What Python does | What the interface receives |
| --- | --- | --- |
| `check` | Builds the picker list | Mission IDs and labels. The executable’s `--check` mode exits with 0 when there are exactly 93 entries. |
| `open` | Reads the file or folder and enumerates slots | Slot IDs and labels, missions, and whether a key file is missing |
| `inspect` | Rereads the chosen slot, decodes it if necessary and examines story state | A SHA-256 tag, prison detection result, and available mission titles |
| `edit` | Rereads the slot, checks the tag, plans, verifies and writes a new file | Resolved title, successful direction and output path |

The UI selects the first input slot. Changing the slot or keys runs inspection again and clears the mission, destination and confirmation. Changing the mission or destination clears confirmation. The UI disables controls while busy. A PC export needs a destination, while JSAV export disables that selector. The confirmation checkbox records the user’s acknowledgment. It does not make a backup.

## Opening a save

See [pilot.py](engine/pilot.py), especially `folder_entries`, `read_entries` and `process`.

### Folder selection

1. **Larp saves** checks `%LOCALAPPDATA%\CNF-Larp-AMD\data\7952987A\saves`, falling back to the folder dialog. Drag and drop uses the first path dropped.
2. A directory containing `0` is treated as a version folder. Otherwise Python sorts valid `vN` subdirectories numerically, newest first. It chooses the first with a parseable manifest of at most 65,536 bytes. Only if none qualifies does it fall back to the highest version containing `0`.
3. If there is no direct version, Python searches up to six levels through recognized data, title, saves and profile directories. It recognizes `SARC` plus four digits and an optional `~` hexadecimal suffix. It skips symbolic links and junctions in the child scan. A guard rejects more than 256 accumulated slot groups plus current child candidates.
4. It reads eligible `0` files, validates ASAV story headers and indexes by the header’s slot ID. Different bytes for the same slot ID cause an ambiguity error. Identical duplicates collapse into one entry. Folder results sort by header timestamp, newest first. A selected version with a bad payload can be skipped without trying an older version.

### Files, keys and input identity

The leading bytes select the reader, regardless of the filename. `JSAV` means a decrypted save, `ASAV` means a wrapped save, and `PK` selects ZIP handling. The ZIP reader validates the archive and collects recognized profile saves in memory. The editor does not unpack the input over the profile.

The outer file or folder payload limit is 64 MiB. Individual folder candidates use a 32 MiB limit. The archive module defines a 4,096-entry limit and a 96 MiB unpacked-data limit. The decoded JSAV limit is 64 MiB. Passing these limits alone does not establish that a file is valid.

Encrypted inputs use a compatible user-supplied key file selected for this session, or `%LOCALAPPDATA%\SaveGarage\xbox\keys.json`. Pilot checks that the file exists and is at most 65,536 bytes before calling the container reader. The Python side handles the keys. Node receives only the selected section texts and mission ID. Never attach keys or private saves to a public issue.

The input tag is SHA-256 of the **selected raw slot bytes**. For a profile ZIP it covers the selected ASAV, not every file in the ZIP. A missing slot or changed tag stops the export. This check is a comparison between reads. It neither locks the profile nor checks whether a destination slot in the game is occupied.

## Reading mission state

[missions.py](engine/missions.py) provides ordered entries, titles, chapters, completion records and the optional flag. [targets.json](engine/storygraph/targets.json) maps internal mission IDs to one or more candidate content nodes. The picker takes non-optional catalog entries with a mapping. Missing Node or story graph files cause the catalog helper to return an empty mapping. It does not simulate every target during startup.

The bundled graph has **13,339 node rows, 164 node types, 266 mission entries, 93 chain steps and 5 chapters**. The picker’s 93 selectable entries come from a separate catalog filter. The counts describe different things.

During inspection, `offers()` takes the active ScriptFlow IDs, treats them as unsigned 32-bit values and returns every mapped mission with at least one match. A record saying a mission was completed, a high percentage or a matching menu title alone cannot satisfy that test. If inspection cannot parse the relevant lists, the helper can return an empty list. “No mapped offers” does not prove that the game has no possible activity.

## Prison recovery

[missiongraph.py](engine/missiongraph.py) uses a narrow test for an empty prison world. All of these conditions must hold.

- The character block `56e4cf96` matches the expected three empty arrays, and the vehicle block `7e56d644` matches its empty array.
- The resume section `c99f0815` contains both prison identifiers from [storytransfer.py](engine/storytransfer.py), **or** the money scan finds no cash or bank item.
- Every task record has type 1. An empty record list also passes this test.

If the test is false, or the target is `int_prolo` or `int_chase`, Python edits the input world directly. Otherwise it requires recovery confirmation and runs the following sequence.

1. Load `ft_amuco.bin` using the index in `engine/storypresets.zip`. The archive holds 13 checkpoints, but this path always uses this one. **Gone Fishing** describes its saved milestone. **Gear Up** (`ft_amuco`) is its next mission. The archive reader checks the entry digest and next mission.
2. Compare the first eight bytes and the first three fields of each section-table entry. Reject incompatible layouts. Require empty JSON objects in the checkpoint inventory and ledger before replacing them with the source sections.
3. Compare the balance table layouts and copy the matching money and stash statistic values into the checkpoint. Rebuild and check the copied sections, untouched checkpoint sections, balance values and next mission. Reject unexpected non-story task records.
4. Apply the requested mission to this prepared checkpoint through the same planner used for normal edits. Verify that prison state has cleared, neither prison identifier remains in the resume section, the mission is available and the inventory and ledger still match the original.
5. For PC output, use the checkpoint’s menu bits as the fallback instead of the old prison slot’s bits.

**The checkpoint supplies the rest of the world.** Map state, vehicles, phone contacts, unlocks, location and other records can therefore differ from the input. This explains a possible Key Lento spawn. Only the normal path starts with every original section in place.

## How the planner chooses a route

The [Node wrapper](engine/storygraph/runner.js) tries actions in this order. A failure moves to the next candidate. Each attempt starts with the same input texts.

~~~text
for action in [skip, rewind]
    for node in targets[selected mission] in file order
        simulate action with dropAhead enabled
        apply the special chapter 2 placement if required
        merge the changed sections over the original texts
        find an active node belonging to this mission
        validate the merged state
        return the first successful result
if none succeeds, return the last error
~~~

A forward attempt can fail even for a mission later in the picker. The action is chosen by reachability and validation. There is no comparison of the two missions’ row numbers. If multiple variants represent the mission, any active candidate for that ID can satisfy the wrapper.

### Forward simulation

The key functions in [storyskip.js](engine/storygraph/storyskip.js) are `open`, `stateOf`, `aheadOf`, `resolve`, `play`, `write` and `verify`.

1. **Read the graph and save.** The planner parses the six sections and retains the original numeric spelling with `JSON.rawJSON`. Each input must serialize back to the same text. ScriptFlow must have version `4099` and flow ID `5b5eeffe`.
2. **Detect inconsistent completion records.** A trial simulation toward the end looks for type-1 completions whose nodes are still active or can still activate. The planner excludes records explained by backfill rules. This helps it handle saves where someone marked missions complete without advancing the story.
3. **Resolve prerequisites.** The target is a content node. The planner finds its mission, equivalent variants and required earlier chain steps, excluding completed steps. It rejects a genuinely completed target or a set of variants that have all ended. The default final mission preference is option 1, ending A.
4. **Search backward from the next goal.** `Search.need` traces incoming connections and considers active nodes, dependencies, tokens, flags, joins and allowed output ports. Ordinary world pushes cost 1, content passes 100 and holds 1,000. Impossible routes are excluded. Where several inputs can satisfy a join, it takes the cheapest required inputs, using node IDs to break cost ties.
5. **Move the simulated state forward.** The runner keeps active nodes with activation counts and fired-port masks, finished nodes, tokens, flags, queued links and queued events. It processes links before the next queued event. A pass adds result tokens and posts the chosen result. Propagation can activate one group of downstream nodes and cancel another. The planner handles some cancellation races by pushing world events before a content result.
6. **Repeat until the target is reached.** Each step considers the first reachable unfinished prerequisite, then the target if no prerequisite is selected. It schedules non-pass actions and at most one ordinary content pass, ordered by chain position and ID. It stops on a target hit, an unreachable goal or the 3,000-step limit per `play` call. The wrapper still requires a matching active node in the final data.

### Rewind

`unwind` reconstructs the story-owned portion from `storyflow.json`’s start state. It restores the initial active list, clears finished nodes to the empty sentinel, resets graph-owned GUIDs, tokens and flags, and restores starting story completions and discovery. It preserves non-story completion records and unrelated entries. It resets the last-completion statistic and applicable mission status rows.

`rewind` then calls the forward planner from that reconstructed state with `dropAhead` and automatic placement disabled. It compares the result to the original input and returns only changed sections. It does not retrieve a historic snapshot of the player’s world. A later phone message, unlock, vehicle, restriction or script effect can survive a rewind.

## What changes in the save

[featurelib.Save](engine/featurelib.py) separates a JSAV into a header, section table, section bytes, gaps and tail. The Python bridge passes a dictionary of UTF-8 section texts keyed by eight-digit hexadecimal identifiers. The standard allowlist contains exactly six entries.

| Section ID | Purpose | Changes the planner can make |
| --- | --- | --- |
| `d9851844` | ScriptFlow | Active nodes with counts and masks, finished nodes, and triggered content GUIDs |
| `5299e475` | ScriptGameCompletion | Completed records, types, backfilled prerequisites and removal of inconsistent future records |
| `8496351d` | ContentTags | Story tokens added or removed by the simulated route, including active holder tokens |
| `c5c89169` | ScriptContentPersistent | Persistent boolean flags set by graph operations |
| `940e954d` | Discovery | Offered and passed flags plus the ordered list of offers |
| `0635cbd9` | Stats_2 | Last-completion ID, existing per-mission status rows, story percentage and total percentage |

ScriptFlow stores active entries under `aabfe8db` and finished entries under `e528edb8` within `b1c573d9`. An active entry contains node ID `e30a73b2`, activation count `fd24cf9c` and fired mask `7c27f103`. The planner sorts those lists and the completion list by **signed** 32-bit ID. It writes a zero sentinel for an empty finished list.

New eligible completion records use type 1. The completion hook skips duplicates, applies configured backfills and updates the last-completion stat unless frozen. Existing non-story types must retain their values. Tokens use the low nine bits of their ID for bucket ordering. Discovery normally gives a new offer `0x140`, sets the passed bit `0x80` on existing entries and uses `0x1C0` for eligible new passes. End-of-story offers can use `0x40`.

**Placement exception.** Only `mtl_wake` permits the wrapper to pass two additional sections, PlayerPed (`e528fe31`) and ScriptInitialSpawn (`ec2a7ce9`). For this target it writes Lucia’s model in both, sets both positions to `(-2349.977295, -5532.449219, 6.911500)` and sets the ped heading to 130. The app has no general spawn selector. Recovery can change position separately because it starts with the checkpoint world.

The planner can report cash awards for simulated passes. Pilot does not deposit those amounts. It does not run mission-specific scripts that grant rewards, deliver texts, update contacts, or handle wanted levels. A successful export cannot guarantee that a house-arrest restriction is cleared.

## Percentages and the load menu

### Progress arithmetic

The story statistic scope is `5b5eeffe`. The last completed content stat is `702d5a0c`. For a passed record, the planner tries to set an existing `88b7a27f` row to 1, including known aliases. It does not create missing rows. Percentage values come from `d3526971` with the subkeys below. Missing inputs to `v` count as zero. `f32` means rounding to a single-precision floating-point number.

~~~text
n         = number of completion records with type 1
story     = 100 if the final chapter completion token is present
            otherwise min(100, f32(0.99 × n))
oldOther  = v(00000000) − 0.5 × v(ae6e9c22)
estimate  = 0.02 × v(986f9d9b) + 0.01 × v(7f85cc27) + 0.076508
total     = f32(0.5 × story + max(oldOther, estimate))
~~~

With one type-1 record and no final token the story value is about **0.99%**. The second term estimates other progress when the original rows are inconsistent. The planner writes existing story and total rows to six decimal places when the completion count or membership changes relative to that forward pass’s starting state. On rewind this comparison uses the unwound state. It still calculates report values for the menu. The calculation is the editor’s model and can differ from a later in-game recalculation.

### Slot label and packed values

The outer PC save has a title string, a percentage field and a packed list word. The wrapper passes the planner’s **total** percentage for the separate field. The list word contains both percentages. The code identifies it at offset `0x154` in file `0`, mirrored at `0x18` in file `1`.

| Bits | Value |
| --- | --- |
| 31–25 | Total progress |
| 24–18 | Story progress |
| 17–16 | Preserved source bits |
| 15–8 | Mission list index |
| 7–0 | Preserved source bits |

Each percentage is clamped to 0–100, multiplied by 1.27 and rounded with `floor(x + 0.5)`. The result ranges from 0 to 127. A story field of 127 lets the menu show total progress.

The Node planner first uses the last completed record. Python augments the graph’s 16 mappings with nine additional pairs in `EXTRA_INDEX`. It resolves mission records to known indices and tries the requested mission, the last completed mission, then completed missions in reverse catalog order. It avoids substituting Prologue for another target. A resolved index replaces bits 8–15 and supplies the associated title.

If Python cannot resolve a label, the planner’s title remains. If the planner also lacks an index, the source index is preserved. The merge mask is `0x3FFFF` when preserving the index and `0x300FF` otherwise. Recovery takes these bits from the checkpoint. A changed label alone cannot move the player through the story.

## Verification and export

| Stage | Checks |
| --- | --- |
| JavaScript | Sorted, unique active, finished and completion lists. Known nodes. No active/finished overlap. Valid new completion types, counts and masks. Unique GUIDs and tokens. Holder-token consistency and bucket ordering. Unchanged original counts and masks receive special handling. |
| Python bridge | The returned node belongs to the requested mission. Every returned section is allowed. After rebuilding, the target is active and unfinished. Untouched section bytes match the base. Sorted non-type-1 task records and scanned money items match. |
| Recovery | The checkpoint identity and layout match. Personal sections and balance rows survive transfer. The result clears the prison checks. |
| Final JSAV | Structural checks pass, the selected ID is in the offers, and inventory and ledger texts match the original input byte for byte. |
| PC ZIP | The editor reopens the in-memory ZIP, decodes file `0` and compares the JSAV bytes, destination slot and packed word. It validates file `1` against `0`. |

[money.py](engine/money.py) rebuilds the section layout and normalizes trailing padding. For a body ending at byte count `end`, the padding length is `2 + (-(end + 2) mod 16)` zero bytes. This gives 2–17 bytes and an aligned result. Rebuilding can change offsets even when the underlying section text was preserved.

**Decrypted JSAV input** produces a new `.jsav`. No PC slot, outer header or ZIP is generated.

**PC input** requires `SARC0001` through `SARC0014`. [platforms.py](engine/platforms.py) builds the new header and ASAV, updates its timestamp to at least the new container’s previous time plus one second or the current time, whichever is later, and packages one slot. The call passes no destination profile, so `folder_version` uses `MERGE_VERSION = 1000`. The ZIP uses this layout.

~~~text
7952987A/saves/<user>/<profile>/SARCnnnn~<suffix>/v1000/
    0          main save container
    1          companion save header
    manifest   slot metadata
~~~

The app checks the output extension and opens the destination in exclusive-create mode (`xb`). An existing path fails even if the Windows dialog offered to overwrite it. Verification happens in memory before writing. There is no automatic import, final disk reread or transactional rollback if a physical write fails.

Extract the ZIP away from the live profile first. Check for an existing slot with the same number, including other suffixes or versions. Choose a different destination if occupied. Copy the new slot into the matching backed-up profile with the game closed, then load it manually.

## Diagnosing a result

| Observation | What to check |
| --- | --- |
| No selectable missions | Keep the bundled runtime and engine together. Run `Story Pilot.exe --check`. A successful check counts entries only. |
| Folder finds no saves | Select the specific version containing `0`. Check the directory names, header and size limits. |
| Correct slot, unexpected load title | Reopen the exported ZIP in Story Pilot and read **On offer**. The label can be a fallback. |
| Target appears alongside other missions | Multiple branches can be active. A call, travel or a character switch may be required. |
| Location or world changed | Check whether recovery used the Gone Fishing checkpoint or the target was `mtl_wake`. |
| Target is unavailable after loading | Confirm the game loaded the exported manual slot. Compare the reopened export with a fresh in-game save. File checks cannot validate the game’s runtime scripts. |
| Export refused | Reopen a changed input, select a fresh output filename, or review the reported verification failure. Keep the original backup. |

## Mission index

The table follows the actual picker order. IDs come from the mission catalog and nodes from the shipped mapping. A node ID identifies an active story event. It is distinct from a completion record or a menu index. Multiple candidates are listed in attempt order. A mapping is not a guarantee of reachability from every save.

<!-- generated table -->

| # | Chapter | Mission | Internal ID | Candidate nodes |
| ---: | ---: | --- | --- | --- |
| 1 | 1 | Prologue | `int_prolo` | `92396B93` |
| 2 | 1 | Gone Fishing | `int_chase` | `8584206E` |
| 3 | 1 | Gear Up | `ft_amuco` | `941FF956`, `9D6E8379` |
| 4 | 1 | Just a Scratch | `ft_kmodshp` | `1F918674`, `D4C46B13` |
| 5 | 1 | Lab Fees | `com_kbos_shop` | `AA6777D0` |
| 6 | 1 | Unwanted Attention | `com_kbos_colat` | `BE16EF50` |
| 7 | 1 | Pipework | `com_kbos_neighb` | `3A0F4AB6` |
| 8 | 1 | Hey Arnold! | `com_kbos_radr` | `8D1D5CB9` |
| 9 | 1 | Island Dreams | `csc_trh_chart` | `CF59487D` |
| 10 | 1 | Feng Shui | `com_sfh_mvfn` | `2BDCBCCF` |
| 11 | 1 | Coming Home | `int_priso` | `76020812`, `82F71C77` |
| 12 | 1 | Buck Me | `int_bank` | `286E9662` |
| 13 | 1 | Donnie's Drop | `cti_pil_rd_bc_parent` | **Unavailable** |
| 14 | 1 | Down to Earth | `com_kbos_plndate` | `018E507B` |
| 15 | 1 | Building a Life | `com_sfh_fltpk` | `9958F01A` |
| 16 | 1 | Clear Skies | `int_plnsh` | `EA7EAE22` |
| 17 | 1 | Day Release | `bil_fun` | `CD5BE500` |
| 18 | 1 | Swamped | `int_air` | `8A13EAEB` |
| 19 | 1 | Don Gone | `com_kbos_clean` | `C0247E09` |
| 20 | 1 | Recalibration | `ho_par_keyco` | `25012A4D` |
| 21 | 1 | Tourist Trap | `bil_pick` | `57992DCC`, `C86B8CD3` |
| 22 | 1 | Home Sweet Home | `bil_house` | `9FD70CAD` |
| 23 | 1 | Discharge Time | `bil_wheel` | `553AED00` |
| 24 | 2 | What's in the Bag? | `mtl_wake` | `A03CE927` |
| 25 | 2 | Ambulance Chaser | `mtl_ambul` | `4D0DD718` |
| 26 | 2 | Just Moved In | `ft_motel_shop` | `2ED28E2C` |
| 27 | 2 | Play Nurse | `mtl_check` | `898411BC`, `8C9868E8` |
| 28 | 2 | Girls' Trip | `mtl_drive` | `33EE17F7` |
| 29 | 2 | Overnight Charges | `up_mlspm` | `65BFF777`, `8B4CA7DE` |
| 30 | 2 | Behind on Payments | `ft_up_mmrent` | `5B56FAC9`, `C32DF869`, `0EA3EE18`, `2292A831` |
| 31 | 2 | Moses | `com_mech_intr` | **Unavailable** |
| 32 | 2 | Daily Driver | `cti_mech_stfc` | **Unavailable** |
| 33 | 2 | Slam Dunk | `mtl_pain` | `2485051D` |
| 34 | 2 | Breakfast Run | `mtl_mont` | `2C0933CE` |
| 35 | 2 | Coffee Break | `ho_par_frint` | `A0E1218E` |
| 36 | 2 | Afternoon Delight | `mtl_cont` | `AF9FDBBE` |
| 37 | 2 | Checking Out | `bil_motel` | `54204C4D`, `CFF805D4` |
| 38 | 3 | Welcome to Vice City | `clb_meet` | `ED45730F` |
| 39 | 3 | Dealer's Choice | `clb_deal` | `B2150F00` |
| 40 | 3 | Meet the Heders | `rob_veh` | `2AEA11A4` |
| 41 | 3 | Dubious Provenance | `ant_intro` | `1654C7A8` |
| 42 | 3 | Mami Knows Best | `csc_mom_flip` | `6BECA975` |
| 43 | 3 | South Leonida Real Estate | `csc_mom_msevn` | `1C44A526` |
| 44 | 3 | Tyrone | `com_deal_intr` | `D0D962A8` |
| 45 | 3 | Here, Kitty Kitty | `com_dlr_miss` | `DC43C745` |
| 46 | 3 | Car Service | `com_rob_driveprep` | `2A54BD24` |
| 47 | 3 | Top Billing | `clb_scuff` | `180036EA` |
| 48 | 3 | Boobie Time | `com_cbo_cbint` | `3F7D2082` |
| 49 | 3 | First Impressions | `rob_drive` | `10BB0C98` |
| 50 | 3 | Caught Slipping | `bil_red` | `6E99A861` |
| 51 | 3 | Crosstown Traffic | `rob_boat_j` | `6DA1950F`, `C3253109` |
| 52 | 3 | Credit Check | `rob_bank` | `85AD5E13` |
| 53 | 3 | Sinfrontera National Bank | `ban_setup` | `C7C740D8` |
| 54 | 3 | Security Expert | `ban_rescu` | `FA81A355` |
| 55 | 3 | Ride or Die | `clb_steal` | `3CF5D21B` |
| 56 | 3 | Company Property | `ban_explo` | `8E675A9F` |
| 57 | 3 | The Missing Link | `ban_carte` | `685239C0` |
| 58 | 3 | Safe Word | `ban_safe` | `8A7DD197` |
| 59 | 3 | Cooties | `clb_video` | `1541778F` |
| 60 | 3 | Bricked Up | `clb_tower` | `AAAC9F8A` |
| 61 | 3 | Hidden Charges | `ban_pkbmb` | `85EB6AB9` |
| 62 | 3 | The Cartel Heist | `ban_final` | `B90DD244` |
| 63 | 4 | Ocean Beach | `mny_hotel` | `14145070` |
| 64 | 4 | Another Life | `sfh_taxi` | `F43E37C2` |
| 65 | 4 | Dubious Provenance | `ant_recov` | **Unavailable** |
| 66 | 4 | Company Cars | `mny_car` | `5B2FAC83` |
| 67 | 4 | Lawyer Up | `csc_dig_data` | `3515AEE3` |
| 68 | 4 | Party Hard | `mny_party` | `A898E844` |
| 69 | 4 | Heavy Lifting | `air_tail` | `9545B768` |
| 70 | 4 | Photo/Shoot | `clb_heli` | `D897FCC6` |
| 71 | 4 | Making Gainz | `air_train` | `F4E396F2` |
| 72 | 4 | Blood Sweat and Gear | `com_up_bbwor` | `86241177` |
| 73 | 4 | Watch It | `clb_promo` | `C4006BED` |
| 74 | 4 | Cash Injections | `air_beach` | `AFDA6AF7` |
| 75 | 4 | Amateur Hour | `air_bus` | `877CB7AC` |
| 76 | 4 | Dirty Work | `air_gang` | `A6757BD6` |
| 77 | 4 | Too Much Baggage | `air_scope` | `20AEA9DC` |
| 78 | 4 | Adventures in Babysitting | `mny_escrt` | `F6CC073B` |
| 79 | 4 | Fresh Evidence | `clb_evi` | `E6700EEA` |
| 80 | 4 | Power Play | `air_truck` | `BAC3B1A5` |
| 81 | 4 | Child's Play | `mny_kidnp` | `7D77DE74`, `53771CA4` |
| 82 | 4 | Headliners | `clb_party` | `E187592C` |
| 83 | 4 | Close Surveillance | `air_drone` | `1FDF224F` |
| 84 | 4 | Delivery Method | `air_hack` | `427A4991` |
| 85 | 4 | Team Building | `air_recru` | `23DCA5C3` |
| 86 | 4 | Fully Catered | `air_cater` | `D9573744`, `8DBD397B`, `BF3459D5` |
| 87 | 4 | VCIA Takedown | `air_final` | `10FFCE8D`, `D734A81D` |
| 88 | 4 | Sunset | `rob_death` | `905FCFFC` |
| 89 | 4 | Starting From Zero | `bil_confr` | `D56CD134` |
| 90 | 5 | Bird in the Hand | `coa_helis` | `5D9F71F5` |
| 91 | 5 | Honest Abe | `bil_law` | `A03CAEC5` |
| 92 | 5 | Taking Liberties | `bil_boss` | `12D68F90` |
| 93 | 5 | VC Baby | `bil_preg` | `D737BF42` |
| 94 | 5 | Doggie Bag | `coa_dog` | `531D79BB` |
| 95 | 5 | Operation Savage Glory | `coa_ship` | `2D95FB88` |
| 96 | 5 | Protective Custody | `bil_preci` | `F729F426` |
| 97 | 5 | The End of the Road | `bil_pent` | `35697AD2`, `79791CD0` |

The row numbers include the four unavailable entries. They are catalog positions, not the values stored in the save menu.

## Sources and scope

Based on Save Garage by NotHGM (https://github.com/NotHGM/save-garage)

Story Pilot is an unofficial modification by [Dimos11](https://github.com/Dimos11). NotHGM does not develop, review or support this build. The planner adapts [Ethan Aldrich's story editor](https://github.com/0x000NULL/gta6-save-editor). See [source notes](engine/storygraph/ORIGIN.txt) and the [README](README.md) for data origins and licensing. This guide describes the shipped implementation and its checks. It is not an official specification of the game.
