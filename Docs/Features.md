# Features

Gene Data Center - OMW Tweaks changes the Gene Data Center mod. It needs RimWorld 1.7, Biotech, Harmony and Gene Data Center.

## Digitize genepack window

The **Digitize genepack** button on a gene data center opens this mod's window instead of Gene Data Center's. The game is paused while it is open.

### The list

Each row is one genepack. It shows:

- the pack's complexity, metabolism and archite capsules
- its genes, with **New** on those you have not digitized. Point at a gene for its details.
- the gene bank it is in, and an info button
- how many of its genes are new and how long it takes, or why it can't be queued: it is being digitized, already queued, in use, already digitized or a blocked multi-gene pack

Packs you can digitize come first, then those with the most new genes.

### No duplicates

- Packs with the same genes share one row.
- A multi-gene pack is left out when every one of its genes is also in a single-gene pack. If even one gene is missing from the single-gene packs, it is listed.

### Search and filters

| Filter | What it does |
| --- | --- |
| Gene name | Shows packs with a gene whose name contains what you type. Capitals don't matter. |
| Metabolism, min and max | Checks the pack's total. |
| Complexity, min and max | Checks the pack's total. |
| Archite genes only | Shows only packs that need archite capsules. |

The filters work together, and a box left empty sets no limit. **Clear filters** empties the gene name, the ranges and the archite box. It leaves your hidden genes alone.

### Hidden genes

Point at a gene in the list and click **Hide**. A pack leaves the list when all the genes you still have to digitize from it are hidden. A pack with nothing new leaves when all its genes are hidden.

The **Hidden genes** panel lists them, with a search box, an **Unhide** button for each and **Unhide all**. Tick **Show hidden in list** to see the packs again without unhiding anything.

### Queueing packs

1. Click a row to tick it, or use **Select All Results** to tick every pack in the filtered list that can be queued.
2. The bottom of the window shows how many you ticked and the total work.
3. Click **Add to queue**.

## Queue

Each gene data center has its own queue. The next pack starts when the current one is finished.

- The **✕** next to a queued pack removes it.
- The **✕** next to the current pack cancels it and starts the next one. The work done on it is lost, and auto digitize is switched off.
- **Clear queue** empties the queue and lets the current pack finish.
- **Cancel digitizing** on the building empties the queue, cancels the current pack and switches auto digitize off.
- **Digitize genepack** stays available while a job runs, so you can add to the queue.

A pack that a gene assembler is using, or that is cut off from the data center, waits in the queue. If the pack being digitized is cut off, or an assembler takes it while another queued pack is ready, it goes back into the queue with its progress and the next pack starts. A pack leaves the queue when it is destroyed, moved to another map or has nothing left to digitize.

With auto digitize on, queued packs go first and auto digitize picks packs when the queue is empty. An automatic job that already has progress is finished first.

## Mod settings

These apply to all your saves.

### Work time

0% to 1000% of Gene Data Center's work time, in steps of 5. At 0% a pack is done as soon as the researcher reaches the keyboard. A lower value also speeds up the job in progress. A higher value applies to jobs started afterwards. **Reset** returns it to 100%.

### Multi-gene genepacks

- **Follow Gene Data Center:** uses that mod's own setting, shown in brackets.
- **Always ignore:** multi-gene packs are not listed and auto digitize skips them. Queued ones wait. A multi-gene pack already being digitized is finished.
- **Always allow:** multi-gene packs can be digitized whatever Gene Data Center's setting says.

### Message when a genepack is digitized

On by default. Untick it to digitize without the message.

### Gene extractors: ignore digitized genes

Off by default. When it is on, and the map has one of your gene data centers:

- A gene extractor only takes genes you have not digitized, counted at the moment the extraction ends.
- A pawn with nothing new is refused with "No genes left to digitize".
- If you digitize the last new gene while the pawn is still walking over, the extractor drops them as its chosen pawn.
- If it happens while they are inside, they come out with no genepack and no gene regrowth, and a message says so.

Without a data center on the map, gene extractors work as in the base game.

## Saves

- You can add the mod to a running save.
- Filters and hidden genes are saved with each game. Each data center saves its queue and the progress of interrupted packs.

### Removing the mod

1. Load the save, open the mod settings and click **Prepare for removing this mod**, then confirm.
2. Save, quit and turn the mod off.

This clears the queue, filters and hidden genes. Your digitized genes are kept, and the pack being digitized carries on. If you open the genepack list or load the save again with the mod still on, click the button again.
