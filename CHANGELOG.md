# Changelog

## 0.1.2
First version tested in game.
- New split dialog in Valheim's own style (a copy of the game's split dialog), with slider, arrow keys and typing.
- "Split into the chest / inventory" checkbox: untick it to take 1/N of a stack to your hand instead.
- Take 1/N is now resumable: if your inventory fills up, the message lists what you are still owed and
  "Resume share" takes only that, instead of sharing the chest again.
- Take 1/N button moved below the chest panel, so it no longer covers the first slot.
- Fix: works with the current Valheim. 0.1.0 and 0.1.1 were built against a 2021 version of the game and did not work.
- Fix: the game no longer freezes at the splash screen.
- Fix: Take 1/N no longer fails with a missing System.ValueTuple error.

## 0.1.1
- Fix: the split menu could close straight away from the same click that opened it.
- Fix: the gamepad's "Take all" button no longer also triggers "Take 1/N".

## 0.1.0
- Ctrl+Shift+right-click a stack (inventory or chest) to split it into 2 or more even stacks.
- "Take 1/N" button on the chest panel takes 1/N of every item type in the chest.
