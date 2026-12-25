# Manager on Duty

You run a diner. You never cook, take an order or carry a plate. You keep the people who do on track.

![The restaurant, rendered in Blender](Blender/preview.png)

## Play
1. Open this folder in **Unity 6000.7.1f1** (Unity 6.7 LTS).
2. Press **Play**. If the scene isn't open, it's `Assets/Scenes/Restaurant.unity`.

| | Keyboard / mouse | Gamepad |
|---|---|---|
| Walk | WASD, arrows, or click | Left stick |
| Deal with someone | E or Space, or click them | A |
| Pick a fix | 1, 2, 3 | X, Y, B |
| The Look (stops all goofing off in the room; recharges) | Q | Right bumper |
| Pause | Esc or P | Start |

<details>
<summary><b>Spoilers: something happens on Tuesday</b> (don't show her this bit)</summary>

About 30 seconds into Tuesday, light starts leaking out round the walk-in door. Up close it switches to her eyes: she looks around, everyone's on their phones, so she opens it, finds a portal and walks in anyway. She comes out in a forest as a Wood Elf with four waves of goblins who want the manager. Win and she's back at the diner on Wednesday, with one piece of gear and the ears.

| | Keyboard / mouse | Gamepad |
|---|---|---|
| Walk | WASD or arrows | Left stick |
| Bow (hold to draw, let go to shoot) | Left click, aim with the mouse. Or F, which aims for her | Right trigger (right stick aims) |
| Blink | Space or Shift | A |
| Clipboard (blocks; time it right to send tomatoes back) | E or right click | Left trigger or X |
| The Look (stuns) | Q | Right bumper |
| Open the door, walk in | E, Space or click (move the mouse to look around) | A (right stick looks around) |
| Skip a scene | Esc | Start |

To see it quickly: **Manager on Duty > Skip to the surprise**, press Play, then Continue. The game saves after each wave.

Every goblin, joke and number is in `Assets/Scripts/Sim/ForestContent.cs`. `PortalDay` and `PortalAt` set when it happens.
</details>

## Make it hers
**Manager on Duty > Edit names and looks** changes her name, the restaurant, the crew and the note she sees after Saturday.
Jokes, problems, reviews and difficulty are in `Assets/Scripts/Sim/Content.cs`.

**Manager on Duty > Clear saved progress** resets your test runs in the editor.

## Build it
**Manager on Duty > Build the game** writes to `Builds/`.

## Models
Two ways to change them. Pick one, because running a script replaces its `.blend` file.

- **By hand:** open a `.blend` from `Blender/` in Blender 5.3 or newer, then export over the matching file in `Assets/Resources/Models/` (FBX, Forward: -Z, Up: Y, Apply Scalings: FBX Units Scale, Add Leaf Bones: off). Keep object and animation names the same.
- **By script:** `pip install bpy pillow`, edit `Blender/build_person.py` (or `_food`, `_restaurant`, `_icons`, `_elf`, `_forest`) and run it.

`Blender/library/` holds models from the Model-Storage repo that `build_forest.py` recolours and places.

## Check the difficulty
`dotnet run -c Release --project Tools/Balance` plays every day, and the surprise, with bots of different skill.
