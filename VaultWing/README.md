# Vault Wing

Double-click **VaultWing.exe** in Windows Explorer. The game runs from one file. It uses its own save folder and leaves Egg Shift alone.

## First flight

Hand the controller to your child on the title screen. Try copying the arrow above a bug with the left stick. The plane turns to face that lane. The two small brackets mark the selected arrow. Let go to keep aiming there.

**Tap any face button or the right trigger** to fire once. Hold for rapid fire and release to stop. The nose fires blue shots. If the selected lane is empty and a bug or red orb is at least halfway down the lane next door, a wing fires a gold shot toward the closest one.

Practice runs at a steady speed for as long as you like. Try shooting the bug marked with an orange target to get homing rockets, or the one marked with a gold plus to add a wing gun. Practice costs no hearts and does not change the high score. Press **Start / +** for a scored flight with fresh equipment.

| Action | Controller | Keyboard |
|---|---|---|
| Choose a lane | Left, up-left, up, up-right or right on the left stick | 1 through 5 |
| Step one lane | D-pad left/right or shoulder buttons | Left/right arrows or A/D |
| Return to middle | D-pad up | Up arrow or W |
| Shoot (hold for rapid fire) | Any face button or right trigger | Space |
| Start, pause, resume or retry | Start / + / Options | Enter |
| Sound | Back / - / Create | M |
| Full screen | | F11 |
| Leave full screen, pause, return to practice or exit the title | | Esc |

You can also click a lane to aim and shoot. Hold the left mouse button for rapid fire and drag to change lanes. Switching windows or disconnecting the active controller pauses a scored flight.

## Enemies and rewards

Green beetles and purple mites stay on one track. Hold fire and leave the stick still at the start of a flight to see the first alien fire a red orb. It meets your first shot in a red and gold burst. Both shots disappear and your next shot can reach the alien. Later shooters fire near the top of the track.

Spiders jump at 4% and 40% of the way down. Each jump can land on any of the other four lanes, even across the whole screen. Aim at the takeoff or landing lane while the spider is in the air. Centipedes move between neighboring tracks at twice the normal speed.

Holding the button fires every 0.35 seconds per active lane. Fire rate upgrades speed up the nose and both wing guns.

In scored flights the gap between aliens drops smoothly from about 0.97 seconds at the start to 0.77 seconds at 30 seconds, 0.63 seconds at one minute and 0.57 seconds at 90 seconds. It stays there for the rest of the flight. Practice keeps a steady 1.45 seconds between aliens. Normal enemies start at one track length per 14 seconds and accelerate to triple speed over five minutes.

Shoot a marked alien to collect its reward immediately.

| Mark | Frequency | Reward |
|---|---|---|
| Green double chevron | 1 in 15 | Add 0.10 to the fire rate multiplier, up to 2x |
| Gold plus | 1 in 30 | Add a wing gun with its own lane, up to three lanes total |
| Orange target | Third alien of each flight, then 1 in 15 on ordinary drops | Add five homing rockets, up to ten in reserve |
| Violet rocket | One randomly timed carrier per 30 seconds of scored play | Ready a Nova Rocket for the next shot |

**Homing rockets** launch from the right wing when you shoot. One flies at a time. Orange brackets show which bug it follows, even across a jump. If that bug disappears, the rocket follows another bug or returns to your reserve if none remain.

**Nova Rockets** take priority on the next shot. The rocket flies from the left wing to the middle of the screen for 0.8 seconds, then clears all aliens and incoming shots once. You earn the points and upgrades from the aliens caught in the blast. New arrivals can fly through the fading rings.

At the limit for an upgrade, its marker stops appearing. Losing a bonus lane cuts the current fire rate by 10%. With only one lane left, a hit costs a heart and leaves the fire rate alone. The blue shield prevents repeat damage for seven seconds in the first sector and three seconds afterward. Each new 45-second sector restores one missing heart.

## Controllers and files

Vault Wing uses the same Windows input paths as Egg Shift. It checks the 8BitDo Ultimate 2 Wireless Bluetooth interface first, then XInput, then SDL3 gamepads including Valve Steam Controller, PlayStation and Switch Pro. If another program has taken control of a gamepad, close that program and reconnect the pad. The top right shows the active input.

The high score, session log and verified SDL runtime live under `%LOCALAPPDATA%\VaultWing`. The two official SDL 3.4.22 Windows packages and their licenses are embedded in the executable. See [SDL](https://github.com/libsdl-org/SDL/releases/tag/release-3.4.22).

## Build and test

On 64-bit Windows with .NET Framework 4.8, run the following command from this folder.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Test
```

The first build downloads and checks the SHA-256 digests of the SDL packages. The included artwork is ready to embed. Use `-Art` with Python and Pillow installed to regenerate it. Tests cover simulated input, virtual SDL gamepads, gameplay and rendering. They save sample screens under `checks`. The sample marked Flight uses a staged group of aliens to show the different types together.

When launching from a short-lived terminal, use `.\Play.ps1` to open the game through Explorer.
