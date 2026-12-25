# WISS — A Birthday Wish

A little cat wakes up on their birthday craving chocolate cake for breakfast. The stove is cold, the cupboards are bare, and there are four empty chairs at the table. Time to head into town.

WISS is a pixel-art adventure in active development. Grow wheat, repair roofs in Honeywick, follow fireflies through a cave, and sing a cow to sleep under the moon.

![The village in WISS](Exports/MilkMoon/milkmoon-village-final.png)

[Run the game](#run-the-game) · [First birthday cake](#your-first-birthday-cake) · [Controls](#controls) · [Saves](#saves) · [Development](#development)

## Run the game

You'll need Git, Unity Hub, and **Unity 6000.6.0f1**, the [version used by this project](ProjectSettings/ProjectVersion.txt).

1. Clone the repository.

   ```sh
   git clone https://github.com/SheriPrime/wiss.git
   cd wiss
   ```

2. In Unity Hub, add the cloned folder containing `Assets`, `Packages`, and `ProjectSettings`. Open it with the editor version above.
3. Wait for package installation, asset import, and script compilation to finish.
4. Open [menu.unity](Assets/_Project/Scenes/menu.unity) and press **Play**. Choose **New Game** for the birthday opening or **Continue** to resume a save.

## Your first birthday cake

The furnace at home needs **one wood** for fuel and **one each of wheat, milk, egg, sugar, and either chocolate or a cocoa pod** for the cake.

| What you need | Where to find it |
| --- | --- |
| Wood | Face a tree and press **F** to chop. Pick up the wood it drops. |
| Wheat | Head east to Honeywick and spend some time exploring. When the storm arrives, repair roofs to earn seeds. Press **E** at tilled soil to plant, then again when the wheat is ripe. |
| Egg | Talk to the hen during Dawn or Day to earn eggs in **Sunrise Nest**. |
| Sugar | Buy **1 sugar for 5 coins** at Honeywick’s farm stall. Sugar is the only ingredient sold for coins. |
| Milk | Cross the bridge west of the house at night. Follow the west fork to the crescent sign, offer the cow **1–3 wheat**, and finish a song in **Milk Moon**. |
| Chocolate | Take the north fork after the same bridge. Accept the forager's request, enter the cave at the lantern, and return with **10 cocoa pods** for **2 pieces of chocolate**. |

**Earn coins at Honeywick’s bakery.** Press **E** at the baker’s counter to sell wheat for 2 coins, an egg or milk for 3, or Moon Milk, a spare cocoa pod or chocolate for 5. Sell one extra wheat and one extra egg to afford sugar. The baker leaves you the forager’s quest pods and your last cocoa pod or chocolate for the cake.

Back home, press **E** at the furnace. If you're missing ingredients, the fire stays lit and the prompt lists what you still need. With the full recipe, click or drag each ingredient to the bowl, or choose with **A/D** and add with **Space**. Hold **Space** or stir in circles, then drag the pan to the oven or press **Space**. Leaving with **Esc** before that point keeps the ingredients and the fire.

The cake bakes for **30 seconds**. Hold and release **Space** or press and release on the tray to pipe optional icing swirls. You can also leave with **Esc** and check back with **E**. Press **E** when the cake is ready to collect it.

### Around the village

- **Storm Roof Run** — Change lanes to dodge obstacles, jump gaps, and hit the repair keys as they appear. The score target is 1,200. Repairing a larger share of the roofs you attempt earns more seeds.
- **Glowing Cave of Cocoa** — Walk close to pods while they're inside your lantern's glow. Follow fireflies and stand near glowing mushrooms to replenish light. The forager offers extra hints if you're stuck.
- **Milk Moon** — Match the directions as fireflies reach the rings. Hold long notes or enable **Tap-only**. **Relaxed timing** gives you a wider window. Once you return to the village, the cow sleeps until the next night.

![Milk Moon rhythm game with four direction rings beneath the moon](Exports/MilkMoon/milkmoon-native-final.png)

### Sunrise Nest

Talk to the hen with **E** during Dawn or Day. Drag mirrors and water prisms from the shelves onto the floor. Each prism splits a beam in two. Right-click a mirror to rotate it, or turn it with **E/Q** while carrying it or standing nearby. You can reposition any piece. Keep **every egg lit together** for three seconds to hatch the whole round. Losing a beam resets the shared progress. Clouds slow it down.

The three rounds give you one, two and three of each piece to light two, three and four nests respectively. The first completed visit each morning earns 1–4 eggs. Hatch 3, 6 or all 9 chicks to earn the next tier. Extra visits are for practice. Eggs that don't fit wait until you make room. Leaving early preserves your chance to earn eggs.

### Time and rest

A full day lasts nine minutes after the opening. The clock pauses during conversations, menus, transitions, and mini-games. Home stays bright even when the village is dark.

Press **E** beside the bed to rest until night, or until morning if it's already night. Resting advances the village clock without fast-forwarding crop growth or the furnace timer.

## Controls

| Where | Action | Input |
| --- | --- | --- |
| Village and cave | Move | **WASD** or arrow keys |
| Village and home | Talk, advance dialogue, use doors, farm, or interact | **E** |
| Village | Chop in the direction you're facing | **F** |
| Village | Close dialogue or open and close the pause menu | **Esc** |
| Inventory | Swap items between slots | Drag and drop |
| Map | Pan, zoom, or return to your position | Drag, scroll, or use the center button |
| Storm Roof Run | Switch lanes | **A / D** or **← / →** |
| Storm Roof Run | Jump | **Space**, **W**, or **↑** |
| Storm Roof Run | Repair | Press **A**, **S**, **D**, or **F** as prompted |
| Milk Moon | Tap or hold a direction | **WASD** or arrow keys |
| Sunrise Nest | Drag a piece or rotate a mirror | Left drag or right-click |
| Sunrise Nest | Pick a piece, move, fine-tune, place or cancel | **Tab**, **WASD** or arrows, **Left Shift**, **Enter**, **Esc** |
| Sunrise Nest | Turn clockwise or counterclockwise | **E**, **Q** |
| Milk Moon, Sunrise Nest and Storm Roof Run | Pause | **Esc** |

In the village, open **Settings** from the pause menu to adjust volume, fullscreen mode, resolution, night brightness, and dialogue speed. You can also review the controls or reset preferences there.

## Saves

Use the **Player** tab in the village pause menu to resume, save, return to the main menu, or save and quit. If saving fails, the game stays open so you can try again.

- Save version 5 adds Sunrise Nest progress and pending eggs. Older saves migrate automatically.
- Progress is stored in `savefile.json` under Unity's `Application.persistentDataPath`. The rolling backup is `savefile.json.bak`.
- A damaged primary save can recover from the backup. A missing primary starts a fresh game.
- Confirming **New Game** archives the previous save with a timestamp and a `.previous` suffix.

## Development

The project uses Unity's 2D Universal Render Pipeline, Tilemaps, Cinemachine, TextMesh Pro, and the Input System. See the [package manifest](Packages/manifest.json) for dependencies and [Build Settings](ProjectSettings/EditorBuildSettings.asset) for the seven enabled scenes in launch order.

| Location | Contents |
| --- | --- |
| [Scenes](Assets/_Project/Scenes) | Title menu, village, home, Milk Moon, Cocoa Cave, and Roof Run |
| [Sunrise Nest](Assets/SunriseNest/ASSETS.md) | Coop scene, rounds, sprite sheets, sound and puzzle logic |
| [Scripts](Assets/_Project/Scripts) | Core systems, gameplay, UI, ScriptableObject definitions, and editor tools |
| [Art](Assets/_Project/Art) · [Audio](Assets/_Project/Audio) · [UI](Assets/_Project/UI) | Sprites, tile palettes, animation, materials, music, effects, and fonts |
| [Data](Assets/_Project/Data) · [Prefabs](Assets/_Project/Prefabs) · [Settings](Assets/_Project/Settings) | Dialogue, manifests, resource catalogs, reusable objects, input, and rendering |
| [Tools](Tools) · [Tests](Tests) | Asset generators, validators, Unity checks, and standalone regression suites |

Keep Unity's `.meta` files with their assets. Some shared scripts, prefabs, and source art still live outside `Assets/_Project`. The [Python path helper](Tools/AssetPaths.py) and [Unity editor path helper](Assets/_Project/Scripts/Editor/ProjectAssetPaths.cs) map logical asset names to files.

### Village walking areas

In EnterLobby, select a villager such as Pip and enable Scene view Gizmos. Drag the green rectangle edges or edit **Village Roamer → Range**. The area uses offsets from the character's saved position, which is also their home. Each walker takes short trips, pauses and returns home. Adjust **Speed**, **Rest Seconds** and **Greeting Distance** per character.

Use **Animation preview** in the Village Roamer Inspector to see idle and directional walk cycles outside Play Mode. The **Poses** asset holds each character's frames and stride length in world units. The hen uses the same side-view waddle in every direction. To regenerate the artwork after editing the original sprites, run `AuthorVillagePoses.Bake` from `Tools/AuthorVillagePoses.cs` with the saved EnterLobby scene open.

### Run the checks

From the repository root, use the .NET 8 SDK to run the three standalone test executables. Their assertions run through `dotnet run`.

```sh
dotnet run --project Tests/InventoryModel/InventoryModel.Tests.csproj
dotnet run --project Tests/DayNight/DayNight.Tests.csproj
dotnet run --project Tests/SunriseNest
```

In the Unity Editor, choose **Tools → Wissgame → Run Regression Checks** to check inventory, save migration, backup recovery, dialogue, and asset references. For Play Mode automation, set the Editor session key `Wissgame.TestSavePath` to a fresh temporary save path before entering Play Mode. Check the relevant script in [Tools](Tools) for its required filename and starting scene.

### Validate generated assets

The validators use Python 3, Pillow, NumPy, and SoundFile. The cave checks also require `ffmpeg` and `ffprobe` on your PATH.

```sh
python3 Tools/ValidateSunriseNestAssets.py
python3 Tools/ValidateDayNightAssets.py
python3 Tools/ValidateMilkMoonAssets.py
python3 Tools/ValidateCocoaCaveAssets.py
python3 Tools/ValidateStormRoofRunAssets.py
```

For generation instructions and asset provenance, see [Day and Night](Assets/_Project/Data/DayNight/Assets.md), [Milk Moon](Assets/_Project/Data/MilkMoon/Assets.md), [Glowing Cave of Cocoa](Assets/_Project/Data/CocoaCave/Assets.md), and [Storm Roof Run](Assets/_Project/Data/StormRoofRun/Assets.md).
