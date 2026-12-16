# ItemSplitter

A BepInEx mod for Valheim that makes splitting items less tedious.

## Features

### Split a stack into several stacks
Hold **Ctrl + Shift** and **right-click** a stack in your inventory or in an open chest.
A small menu asks how many stacks you want, from 2 up to the number of free slots.
The stack is split as evenly as possible. For example, 50 wood split into 3 stacks gives 17 / 17 / 16.

You can click one of the quick buttons or type a number and press Enter.
Press Esc or click outside the menu to cancel.

### Take 1/N of a chest
Open a chest and click **Take 1/N** next to *Take all*. Pick how many people are sharing.
You get 1/N of **every item type** in the chest (same item and quality count as one type), rounded down.
For example, with 3 people and a chest holding 10 wood, 7 coins and 2 swords, you take 3 wood and 2 coins.
The swords stay because there are fewer than 3.

If your inventory fills up partway, you keep what you got and a message lists what you are still owed.
The button then changes to **Resume share**. Make room and click it, then click the *Resume share* line at the
top of the menu, to take only what you are still owed. Nothing is shared a second time.
You can also pick a number again to start a new share instead.
The unfinished share is remembered for the last chest you shared, even if you walk away and come back,
until you start a new share or log out.
If someone else took items from the chest in the meantime, you only get what is still there.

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
| UI | MaxQuickButtons | `10` | Highest count shown as a quick button |
| UI | Scale | `0` | Menu scale. `0` = automatic |
| Chest | TakeShareButton | `true` | Show the *Take 1/N* button (restart required) |
| Chest | TakeShareButtonOffset | `0, -1.15` | Button position relative to *Take all*, in button widths and heights (restart required) |

## Known limitations
- No gamepad support yet (PRs welcome!).
- The menu uses Unity's built-in IMGUI style, not Valheim's look.

## Contributing
PRs are welcome. See [CONTRIBUTING.md](CONTRIBUTING.md).

## License
MIT
