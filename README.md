# ItemSplitter

A BepInEx mod for Valheim that makes splitting items less tedious.

## Features

- **Split a stack** into 2 or more even stacks with Ctrl+Shift+right-click, in your inventory or a chest.
- **Take 1/N of a chest:** take your share of every item type when several people split loot.
- **Resume a share:** if your inventory fills up, take the rest of your share later without sharing the chest again.

### Split a stack into several stacks
Hold **Ctrl + Shift** and **right-click** a stack in your inventory or in an open chest.
A dialog in Valheim's own style opens. Pick how many stacks with the slider, the arrow keys, or by typing a number,
then press **Split** (or Enter). Esc or Cancel closes it.

The stack is split as evenly as possible. For example, 50 stone split into 3 stacks gives 17 / 17 / 16.
You can split into as many stacks as you have free slots, plus one.

<img src="https://raw.githubusercontent.com/jensgh/ItemSplitter/main/docs/screenshots/split-dialog.png" alt="Split dialog: 3 stacks of 16-17" width="420">

### Take 1/N to your hand
Untick **Split into the chest** (or *Split into inventory*) in the same dialog, and **Take** puts 1/N of the stack
on your cursor instead, so you can drop it where you want. When it doesn't divide evenly you get the bigger share,
like Valheim's own split. The checkbox is remembered.

<img src="https://raw.githubusercontent.com/jensgh/ItemSplitter/main/docs/screenshots/take-to-hand.png" alt="Take 1/3 (16-17): 17 to your hand" width="420">

### Take 1/N of a chest
Open a chest and click **Take 1/N** below the chest panel. Pick how many people are sharing and press **Take**.
You get 1/N of **every item type** in the chest (same item and quality count as one type), rounded down.
For example, with 3 people and a chest holding 10 wood, 7 coins and 2 swords, you take 3 wood and 2 coins.
The swords stay because there are fewer than 3.

### Resume a share when your inventory is full
If your inventory fills up partway through *Take 1/N*, you keep what you got and a message lists what
you are still owed, for example *"Inventory full. Still owed: 37 Stone"*.
Stacks that only partly fit are split, so you get as much as you can carry.

<img src="https://raw.githubusercontent.com/jensgh/ItemSplitter/main/docs/screenshots/inventory-full.png" alt="Inventory full. Still owed: 37 Stone. The button now says Resume share" width="640">

The chest button then changes to **Resume share**. Make room and click it. The dialog shows what you are still owed:
**Resume** takes only that, so the chest is not shared a second time. **New share** starts over instead.

<img src="https://raw.githubusercontent.com/jensgh/ItemSplitter/main/docs/screenshots/resume-share.png" alt="Resume share dialog: Still owed: 37 Stone" width="420">

- You can walk away to empty your inventory and come back. The share is remembered for the last chest
  you shared until you start a new share or log out.
- If someone else took items from the chest in the meantime, you get what is still there,
  and the message lists what was missing.

## Installation

**r2modman / Thunderstore Mod Manager:** search for *ItemSplitter*.

**Manual:** install [BepInExPack_Valheim](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/),
then put `ItemSplitter.dll` in `BepInEx/plugins/ItemSplitter/`.

Only the player using it needs the mod. It is client-side.

## Configuration

Edit `BepInEx/config/jensgh.ItemSplitter.cfg`, or use r2modman's config editor:

| Section | Key | Default | Description |
|---|---|---|---|
| General | Enabled | `true` | Turn the mod on or off |
| Controls | Modifier1 | `LeftControl` | First key to hold while right-clicking (`None` = not required) |
| Controls | Modifier2 | `LeftShift` | Second key to hold while right-clicking (`None` = not required) |
| Split | SplitInPlace | `true` | The *Split into the chest / inventory* checkbox. `false` = take 1/N to your hand |
| Chest | TakeShareButton | `true` | Show the *Take 1/N* button (restart required) |
| Chest | TakeShareButtonNudge | `0, 0` | Move the *Take 1/N* button this many pixels (x right, y up) (restart required) |
| Chest | MaxSharePeople | `10` | Highest number of people on the *Take 1/N* slider |

## Known limitations
- No gamepad support yet (PRs welcome!).
- The dialog's header text is only replaced in English; in other game languages it keeps Valheim's own "Split stack" title.

## Contributing
PRs are welcome. See [CONTRIBUTING.md](CONTRIBUTING.md).

## License
MIT
