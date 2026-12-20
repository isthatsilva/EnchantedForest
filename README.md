# Enchanted Forest

A 2D platformer built with MonoGame. You play as **Lyra**, a forest guardian, racing to collect every crystal in each level while being hunted by a wolf — with your fairy companion **Lumi** at your side to warn you of danger.

## Screenshots

![Level 1: Lyra and Lumi at the start, with the wolf patrolling ahead](docs/screenshots/level-1.png)

| Main menu | Level 3 |
|---|---|
| ![Main menu with controls](docs/screenshots/main-menu.png) | ![Level 3 with more crystals and flower monsters](docs/screenshots/level-3.png) |

| Paused |
|---|
| ![Pause overlay on Level 2](docs/screenshots/paused.png) |

## Story

The forest's crystals have been scattered, and a wolf prowls the woods looking for you. Guide Lyra through three levels, grab every crystal, dodge (or outrun) the wolf, and stay away from the flower monsters rooted along the path. Collect all the crystals in the final level and the Forest Heart is restored.

## Controls

| Key | Action |
|---|---|
| **A / D** or **Arrow Keys** | Move left / right |
| **Space** | Jump |
| **Enter** | Start the game (main menu) / advance past Level Complete, Game Over, and Victory screens |
| **Escape** | Pause / resume |
| **R** | Restart the current level (while paused) |
| **Q** | Quit to the main menu (while paused) |

## Gameplay

- **Levels** — 3 levels, each tougher than the last: the wolf gets faster, more flower monsters appear, and there are more crystals to collect per level.
- **Crystals** — Scattered around each level in random spawn points and colors (blue, green, pink, purple, red). Collect every crystal in a level to complete it.
- **The Wolf** — Patrols, then chases once you're within range. It can jump between platforms to follow you. If it catches you, it bites and it's game over — unless you're invincible.
- **Flower Monsters** — Stationary hazards planted around the level. They "wake up" and snap at you when you get close, but that's just a warning animation — only actually touching one ends the game.
- **Lumi (companion)** — Flutters along beside you and flashes a warning tint when a wolf or flower monster gets close.
- **Power-ups** — One power-up spawns per level with a random effect:
  - **Invincibility** — Pass through wolves and flower monsters safely for a few seconds.
  - **Speed Boost** — Move faster for a few seconds.
- **Platforms** — A mix of solid ground, a static floating platform, and a moving floating platform you can ride.
- **HUD** — Shows the current level, crystals collected, elapsed time, and any active power-up with its remaining duration.

## Game states

- **Main Menu** — Title screen with controls and a quick how-to-play line.
- **Playing** — Normal gameplay.
- **Paused** — Freezes the game with options to resume, restart the level, or quit to the main menu.
- **Level Complete** — Shown after collecting all crystals in a level (except the last).
- **Game Over** — Shown when the wolf or a flower monster catches you.
- **Victory** — Shown after collecting all crystals in the final level.

## Audio

Background music loops throughout, with sound effects for jumping, collecting crystals, grabbing a power-up, and winning the game. Audio loading is "plug and play" — if an audio file isn't present in `Content/`, the game simply plays without that sound instead of crashing.

| Asset name | Type | Used for |
|---|---|---|
| `BackgroundMusic` | Song (looping) | Background music |
| `JumpSound` | Sound effect | Jumping |
| `CrystalSound` | Sound effect | Collecting a crystal |
| `PowerUpSound` | Sound effect | Collecting a power-up |
| `VictorySound` | Sound effect (one-shot) | Reaching the Victory screen |

To add or replace a sound, drop the file into `Content/` using one of the names above, then add it in the MGCB Editor (open `Content/Content.mgcb`, **Add > Existing Item**, build). No code changes are needed.

## Project structure

| File | Role |
|---|---|
| `Game1.cs` | Main game loop — state machine, level setup, Update/Draw dispatch, HUD, menus |
| `Player.cs` | Lyra — movement, gravity/jumping, platform collision, power-up effects, animation |
| `Companion.cs` | Lumi — follows the player, warns of nearby danger |
| `Wolf.cs` | Chasing enemy — patrol/chase AI, platform jumping, bite attack |
| `FlowerMonster.cs` | Stationary hazard — proximity animation, contact-based game over |
| `Crystal.cs` | Collectible crystal — color, animation, collection |
| `PowerUp.cs` | Invincibility / Speed Boost pickups |
| `Platform.cs` | Ground and floating platforms (static and moving) |
| `Background.cs` | 5-layer parallax forest background |
| `LevelData.cs` | Per-level configuration (start positions, wolf speed, hazards, crystal count) |
| `SpriteAnimation.cs` | Reusable frame-cycling animation helper |
| `Program.cs` | Entry point |

## Requirements

- [.NET SDK](https://dotnet.microsoft.com/download) (net9.0 or later)
- [MonoGame](https://www.monogame.net/) (DesktopGL)

## Running the game

```
dotnet restore
dotnet run
```

If you make changes to any assets in `Content/`, open `Content/Content.mgcb` in the MGCB Editor to add/rebuild them before running.
