# PowerPulse

**A fast, neon endless runner where color is everything.**

[▶ Play on itch.io](https://scotidev.itch.io/power-pulse) · [Visit my portfolio](https://scotidev.me)

## About the game

PowerPulse is a short-session arcade game. You guide a glowing sphere down an endless, five-lane track filled with colorful obstacles.

Match your sphere's color to collect an obstacle and score points. Touch a different color and the run is over. Every 500 meters, a bright portal sweeps across the track, changes your color, and unlocks the next one — until all five colors are available. The speed keeps increasing, so the real challenge is reading colors and reacting fast.

There is no story and no tutorial: the first run is the full experience. Chase your best score, restart instantly, and try again.

![Capa do Game](/Assets/UI/Images/Capa.jpg)

## How to play

### Keyboard

| Action     | Control                   |
| ---------- | ------------------------- |
| Dash left  | `A` or `←`                |
| Dash right | `D` or `→`                |
| Jump       | `Space` (also `W` or `↑`) |

### Touch

| Action     | Control                          |
| ---------- | -------------------------------- |
| Dash left  | Tap the left half of the screen  |
| Dash right | Tap the right half of the screen |
| Jump       | Swipe up                         |

### Basic rules

- **Same color:** collect it and earn points. Bigger obstacles are worth more.
- **Different color:** game over.
- **Portal:** covers all five lanes, so you always pass through it. It changes your active color and unlocks a new one.
- **Shield:** lets you survive one wrong-color collision.
- **Collect All Colors:** lets you collect any color for 10 seconds.
- Your best score is saved locally in your browser.

## Features

- Five-lane endless runner with one-tap controls
- Five-color matching system with progressive unlocks
- Mandatory color portals every 500 m
- Shield and Collect All Colors power-ups
- Increasing speed and density as the run goes on
- Neon visuals, particles, screen shake, flashes and camera punches
- Music, sound effects and a local high score
- Plays in the browser on desktop and mobile through WebGL

## Built with

PowerPulse was made with **Unity** and **C#**. It uses **URP** for the neon look, the **Input System** for keyboard and touch controls, **TextMeshPro** for the interface, and **WebGL** so it can be played directly in the browser. Game settings live in editable assets, and reusable objects are pooled to keep the game smooth.

## Course project

This game was created as a project for the **Mobile Games** course at **UNINTER**, focused on quick, readable gameplay and controls that work well on mobile screens.

## Author

Developed by **ScotiDev**.

More projects and experiments: [scotidev.me](https://scotidev.me)

[▶ Play PowerPulse on itch.io](https://scotidev.itch.io/power-pulse)
