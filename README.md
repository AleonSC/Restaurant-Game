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

## Make it hers
**Manager on Duty > Edit names and looks** changes her name, the restaurant, the crew and the note she sees after Saturday.
Jokes, problems, reviews and difficulty are in `Assets/Scripts/Sim/Content.cs`.

**Manager on Duty > Clear saved progress** resets your test runs in the editor.

## Build it
**Manager on Duty > Build the game** writes to `Builds/`.

## Models
Two ways to change them. Pick one, because running a script replaces its `.blend` file.

- **By hand:** open a `.blend` from `Blender/` in Blender 5.3 or newer, then export over the matching file in `Assets/Resources/Models/` (FBX, Forward: -Z, Up: Y, Apply Scalings: FBX Units Scale, Add Leaf Bones: off). Keep object and animation names the same.
- **By script:** `pip install bpy pillow`, edit `Blender/build_person.py` (or `_food`, `_restaurant`, `_icons`) and run it.

## Check the difficulty
`dotnet run -c Release --project Tools/Balance` plays every day with bots of different skill.
