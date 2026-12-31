# Test plan

Corner cases tried in game so far. Add to this file whenever one is tested, and note the build and the Gene Data Center version.

"New" is Gene Data Center as updated on 29 December 2026, which added auto digitize. "Old" is the version before it. Unless a row says otherwise, cases were forced with code in a test game, not played by hand. "Mouse" means simulated mouse and keyboard input sent through the game's own input handling.

## Test lab

Turn on dev mode, open the debug actions, pick **Spawn test lab** and click a cell. It clears 26 by 16 cells round the click, floors them and builds a gene data center, a gene assembler, a gene extractor, 40 gene banks with 160 genepacks, data pipes, conduits and five vanometric power cells. Power takes a little game time to come on, so unpause first. It refuses on a map that already has a data center.

## Filters (build 0011, new)

Six packs: one two-gene pack and five single-gene packs, one of them archite.

| Case | Expected | Result |
| --- | --- | --- |
| Part of a gene name, any capitals | Packs with a gene that contains it | Pass |
| The name of a two-gene pack's second gene | That pack listed | Pass |
| A name nothing has | "No genepack matches the filters." | Pass |
| Metabolism min, max, both equal, min above max | Pack totals, limits included | Pass |
| Complexity min and max | Pack totals, limits included | Pass |
| Text that is not a number in a min or max box | Ignored | Pass |
| Archite genes only | Only packs with an archite capsule | Pass |
| Name and metabolism together | Both apply | Pass |
| Typing in the gene name box, ticking Archite genes only (mouse) | List follows | Pass |

## Hiding genes (build 0011, new)

| Case | Expected | Result |
| --- | --- | --- |
| Point at a gene (mouse) | Gene tooltip and a Hide button | Pass |
| Click Hide (mouse) | Gene in Hidden genes, its pack gone from the list, no info card opens | Pass |
| Tick Show hidden in list, click Unhide (mouse) | Pack shown, then no hidden genes | Pass |

## Multi-gene drop-down and changes mid-job (build 0011, new)

| Case | Expected | Result |
| --- | --- | --- |
| Pick each of the three choices (mouse) | Setting changes | Pass |
| Switch to Always ignore while a multi-gene pack is being digitized | That job finishes, a queued multi-gene pack waits | Pass |
| Switch back to Default | The waiting pack starts | Pass |

## Save, load, colonists and work time (build 0011, new)

| Case | Expected | Result |
| --- | --- | --- |
| Save and load with a job, 4 queued, one with progress, hidden genes and filters | All still there | Pass |
| Colonists work through that queue at 0% work time | Queue empties, 6 genes collected | Pass |
| Work time 100%, 0%, 1000% on one pack | 43750, 1, 437500 work | Pass |

## Two gene data centers (build 0011, new)

Two maps. Gene Data Center allows one data center per map.

| Case | Expected | Result |
| --- | --- | --- |
| Both have a job and a queue | Separate queues | Pass |
| Open the second data center's window | Only packs from its own banks | Pass |
| The first finishes a gene the second is digitizing | The second drops that job and starts its next | Pass |
| The first finishes a gene the second has queued | It leaves the second's queue | Pass |

## Gravship (build 0011, new)

Takeoff started with code, without the pilot console's launch dialog.

| Case | Expected | Result |
| --- | --- | --- |
| Save and load while the gravship is on no map, before the landing zone is confirmed | Job, queue and progress kept | Pass |
| Land | Job, queue and progress kept | Pass |

## Removing the mod (build 0011, new)

| Case | Expected | Result |
| --- | --- | --- |
| Load a save with a job, queue and hidden genes without this mod | Loads and plays | Pass, with two red errors on that load about `GameComponent_GDC_OMW_Tweaks` |

## Duplicate genepacks (build 0010, new)

| Case | Expected | Result |
| --- | --- | --- |
| Two packs with the same single gene (A, A) | One row | Pass |
| A+B, with single packs of A and of B | A+B not listed | Pass |
| A+C twice, genes in a different order, no single C | One row | Pass |
| C+D, no singles of C or D | Listed | Pass |
| The second copy of A is queued, then the window opens | The queued copy is the row shown | Pass |
| The second copy of A+C is queued, then the window opens | The queued copy is the row shown | Pass |
| The single B pack is taken out of the bank | A+B listed again | Pass |
| B already digitized, its single pack still in the bank | A+B not listed | Pass |

## Multi-gene packs setting (build 0011, new)

One bank with two single-gene packs and one two-gene pack of other genes. Each row was tried with Gene Data Center's setting both on and off.

| Case | Expected | Result |
| --- | --- | --- |
| Default, Gene Data Center allows | Two-gene pack listed, can be queued, auto digitize may pick it | Pass |
| Default, Gene Data Center disallows | Listed but blocked, a queued one waits | Pass |
| Always ignore, either setting | Not listed, auto digitize skips it, a queued one waits | Pass |
| Always allow, either setting | Listed, can be queued, auto digitize may pick it | Pass |
| The choice is written to the settings file | Saved | Pass |

## Auto digitize together with the queue (build 0010, new)

| Case | Expected | Result |
| --- | --- | --- |
| A pack is queued while an auto pick has no work done | The queued pack replaces it | Pass |
| A job finishes with auto on and a pack queued | The queued pack starts, not an auto pick | Pass |
| A pack is queued while an auto pick has progress | The auto pick finishes first | Pass |
| Cancel digitizing with a pack queued | Auto turns off, the queued pack starts | Pass |
| Cancel with an empty queue | Auto turns off, nothing starts | Pass |
| A job finishes with auto on and an empty queue | Auto picks the next pack | Pass |
| Buttons on the data center during an auto pick | One Digitize genepack button | Pass |

## Interrupted jobs

| Case | Expected | Result |
| --- | --- | --- |
| The pack being digitized is dropped out of its bank | Back at the front of the queue with its progress, next pack starts | Pass (0010, new) |
| That pack is returned and the current job cancelled | It resumes with its progress | Pass (0010, new) |
| A working gene assembler takes the pack being digitized | Queue moves on, pack keeps its progress | Pass (0010, new) |
| The assembler is removed | Pack resumes with its progress | Pass (0010, new) |
| Save and load with a pack waiting with progress | Progress kept | Pass (0008, old) |

## Queue and saving (builds 0005 to 0008, old)

| Case | Expected | Result |
| --- | --- | --- |
| 160 packs in banks, over 100 queued | List and queue usable | Pass |
| Finish, then cancel | Next queued pack starts each time | Pass |
| Save and load with a job, over 100 queued and 100 hidden genes | All still there | Pass |
| Colonists digitize through the queue (0% work time) | Queue drains from 106 to 64 | Pass |

## Work time setting (build 0005, old)

| Case | Expected | Result |
| --- | --- | --- |
| 100% | 87500 work for the test pack | Pass |
| 0% | 1 work | Pass |
| 1000% | 875000 work | Pass |

## Prepare for removing this mod (build 0012, new)

| Case | Expected | Result |
| --- | --- | --- |
| Click the button, then Confirm (mouse), with filters and two hidden genes set | Done message, both cleared, a save made then does not name a class of this mod | Pass |
| Load that save without this mod | No errors, the current job carries on, the queue is forgotten | Pass |

## Long genepack name (build 0013, new)

| Case | Expected | Result |
| --- | --- | --- |
| Current job is a two-gene pack with a long name, 43% done | Name shortened with dots, percentage shown in full | Pass |

## Removal preparation empties the queue (build 0014, new)

| Case | Expected | Result |
| --- | --- | --- |
| Four packs queued, one digitizing, then the preparation runs (called from code, button not clicked) | Queue (0), no hidden genes, current job carries on | Pass |

## Digitized message, cancel and gene extractors (build 0016, new)

Run from code: the jobs, the cancel button's action and the extractor's finish were called directly.

| Case | Expected | Result |
| --- | --- | --- |
| Message setting off | Genes stored, no message | Pass |
| Message setting on | Genes stored, one message | Pass |
| Cancel digitizing with four packs queued | Queue (0), no current job, auto off | Pass |
| Extractor, half the pawn's genes digitized, 40 extractions | No digitized gene in any pack | Pass |
| Library fills while the pawn is inside | Comes out, no genepack, no regrowth, message | Pass |
| Pawn with nothing new | Refused: No genes left to digitize | Pass |
| Chosen pawn still outside when the library fills | Selection cleared | Pass |
| Extractor setting off | Base game behaviour | Pass |
| No data center on the map | Base game behaviour | Pass |

## Settings window layout (build 0017)

| Case | Expected | Result |
| --- | --- | --- |
| Click Always ignore | Radio button moves, setting saved in memory | Pass |
| Click the Ignore digitized genes row | Box toggles | Pass |
| Work time at 1000% | Value fits, Reset enabled | Pass |
| Click Reset | 100%, Reset greyed | Pass |

Not tried: the window from the main menu, dragging the slider.

## Not tested yet

- A colonist walking to the extractor and a full 12 hour extraction.
- A prisoner carried to the extractor.

- The settings window from the main menu, where a note replaces the button.

- Saving while the gravship is still travelling across the world map.
- A gravship launch from the pilot console.
- Whether the two errors are gone after saving again without the mod.
- Clicking Add to queue, Select All Results, Clear queue, Unhide all and the queue's ✕ buttons with the mouse.
