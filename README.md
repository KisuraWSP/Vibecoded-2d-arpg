# Emberfall

A single-player pixel action RPG built with C# and MonoGame DesktopGL. All graphics and sounds are generated in code.

Run `dotnet run` with the .NET 10 SDK. Click the game window to focus it. Press H for the field guide.

## PS4 controller (DualShock 4)

Connect by USB or pair via Bluetooth, then press Options to pause and see the controls. The game reads the first MonoGame controller. Keyboard and mouse remain available.

| Control | Action |
| --- | --- |
| Left stick | Move |
| Cross / Circle | Jump or respawn / dash |
| Right stick / R3 | Move the cursor within reach / reset it in front of you |
| R2 | Swing your sword. Aim left or right with the right stick to override facing. |
| L2 / Square | Hold to mine / place at the cursor |
| L1 / R1 | Cycle materials |
| Triangle | Heal during play, save and quit while paused |
| D-pad left / up | Craft torches / forge the Star Blade |
| D-pad down / right | Recall home / summon the Hollow King |
| Options / Share | Pause or resume / toggle field guide |

Release the right stick to keep the cursor at the same offset from your character. Disconnecting the active controller pauses the game.

## First expedition

Mine the glowing blue deposits just below the grass on both sides of home. Follow the slopes into the caves for more. Six shards let you forge the Star Blade with C. Defeat slimes and flying shades to gain levels, then press B to call the Hollow King. When the king flashes red, dash through the charge.

| Input | Action |
| --- | --- |
| A / D, Space or W | Move and jump |
| Left Shift | Dash with brief invulnerability |
| Left mouse or J | Swing toward the cursor or in the facing direction |
| Hold right mouse | Mine within reach |
| 1–4 or scroll, E | Select a material and place it at the cursor |
| T | Turn two stone into four torches |
| F | Heal with a 15-second cooldown |
| R | Recall to home |
| Enter | Respawn after defeat |
| Escape, then Q | Pause, save and quit |

The world, inventory, experience, blade and victory state persist in `Emberfall/world.json` under .NET's LocalApplicationData folder. On macOS this is normally `~/Library/Application Support/Emberfall/world.json`. Saves happen every 30 seconds of gameplay, on Escape and on normal exit. Sessions start at home with full health and fresh enemies. To start a new world, move the save elsewhere while the game is closed.

## Checks

- `dotnet run -- --test` checks 32 seeded worlds, collision, mining, placement and save round trips.
- `dotnet run -- --smoke` opens a window, renders a sample world to `bin/preview.png` and exits without touching your save.
- `dotnet run -- --test-pad` exercises simulated controller input without changing your save.
