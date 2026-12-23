# GK Energy Drain (Graveyard Keeper mod)

A BepInEx 5 plugin that adds a moon slot to the right of the hotbar. One click empties your energy, and your next sleep lasts until morning.

* **How long you sleep**: until 6 in the morning, whatever time you go to bed. If you go to bed so late that energy or health is not full by 6, you sleep until they are, as in the plain game.
* **Get up early**: press the interact key or Esc, as with any sleep.
* **One sleep per click**: only the next sleep is long. Fill your energy up again before bed and it is a normal one.
* **No side effects**: the drain doesn't count as work, so it adds no hidden tiredness and can't bring on the Tired debuff.
* The slot is greyed out once you are drained and ready for bed.

It sits to the right of the [GK Item Chest](https://github.com/phrenzia/gk-item-chest) slot when that mod is installed. Clicked it by accident? The energy tonic from [GK Potions](https://github.com/phrenzia/gk-potions) fills you up again and cancels the long sleep.

## Install

1. Install [BepInEx 5](https://github.com/BepInEx/BepInEx/releases) (x64) into the Graveyard Keeper folder and run the game once.
2. Build with `dotnet build -c Release` (set `GameDir` if your game isn't in the default Steam folder). The build copies `GKEnergyDrain.dll` into `BepInEx/plugins/GKEnergyDrain`.
