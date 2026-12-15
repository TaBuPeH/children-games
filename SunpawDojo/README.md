# Sunpaw Dojo

Double-click **SunpawDojo.exe** on 64-bit Windows 10 or 11. The game runs offline from this one file. It uses .NET Framework 4.8 and includes the artwork, sounds and SDL3 controller runtime. You can also use Play.ps1 to launch through Explorer.

## Start with two controllers

1. Wake both pads. For an 8BitDo Ultimate 2 Wireless, set the rear switch to BT and press Home if it is paired, or use its 2.4G receiver.
2. On the title screen, move the first stick right to **2 Players** and press Start.
3. Each player moves their own stick or D-pad to an animal and taps a face button to confirm. The first player to confirm an animal claims it. If your panel says **TAKEN**, pick a different fighter. The duel starts when both players have confirmed different animals.

Two players share the screen. A keyboard can fill in for either player. With a single controller, use it for P1 and the arrow keys and H J K L for P2. If a side still says KEYBOARD, check that the pad is awake and responds in Windows Game Controllers (joy.cpl). The game scans again automatically.

## Play

On **Pick Your Fighter**, use **LB / RB** or **Q / E** to preview the opening arena. You can also click the left or right half of the arena strip. Choose Sunset, Bamboo Grove, Rain, Thunderstorm, Snow, Dusk or Moonlight. The arena changes after each solo win or versus rematch. A solo retry keeps the same scenery and rival.

**Use the stick to get close.** Your fighter faces the rival, but pressing an attack button alone leaves you in place. Move left or right to approach or back away, even during a combo. Steering toward the rival while attacking doubles your walking speed. Tap a face button again to queue the next move.

**Flick up to jump.** Push diagonally to leap toward or away from the rival. You can steer and attack in midair. Time a jump to clear low strikes and jabs. High kicks and rising blows can still catch you. Return the stick to neutral before jumping again.

| Action | Controller | P1 keyboard | P2 keyboard |
|---|---|---|---|
| Pick an animal | Left stick or D-pad | W A S D | Arrow keys |
| Change arena while picking | LB / RB | Q / E | Q / E |
| Walk or boost | Left or right | A / D | Left / right arrows |
| Jump | Left stick up or D-pad up | W | Up arrow |
| First two-hit move | A | Z | H |
| Second two-hit move | B | X | J |
| First three-hit move | X | C | K |
| Second three-hit move | Y | V | L |
| Confirm fighter | Any face button | Z | H |
| Start, pause, resume or rematch | Start / + / Options | Enter or Space | Enter or Space |
| Change animals after a versus match | Y | V | L |
| Sound during a duel | Back / − | M | M |
| Return to title while paused or choosing fighters | Back / − | Esc | Esc |

On pads with different symbols, use the bottom, right, left and top face buttons in that order. In solo play the arrow keys also work for P1. F11 toggles full screen. Esc leaves full screen, pauses a fight or goes back. Switching windows or losing a connected pad pauses a live duel.

Each fighter has four distinct moves. Read the move names along the bottom of the screen. Fox can rake with Fire Paw, roll into an axe kick with Sun Kick, sweep into a rising hook with Flurry, or flip into a ground smash with Blaze. Try Cobra’s tail strikes, Eagle’s diving attacks and Roo’s paired kicks.

## Knockouts

Each fighter starts with **100 HP**. The bar above each fighter shows their remaining health. Two-hit combos deal **5 then 6** damage. Three-hit combos deal **4 per hit**. Each move lasts 1.2 seconds. Strikes out of range miss.

A knockout ends the duel at zero HP. A double knockout is a draw. If both fighters are still standing after two minutes of active play, the fighter with more health wins. Equal health is a draw. Paused time never counts.

## Climb the Dojo Tree

Choose **1 Player** and confirm your fighter. Watch the gold CPU cursor pick your first rival. The game shuffles all 15 rivals for each new climb. Each rival waits outside a different house. Follow the mint **YOU** marker to find your animal. A win sends you jumping up one branch automatically. Beat the last rival to reach the golden shrine. The crown flies onto your fighter’s head and fireworks light up the summit until you press Start or Enter.

Each duel starts automatically after the preview. Press **Start** or **Enter** to start sooner once you land. The climb uses none of your two minutes. The side you start on alternates so you can practice both stick directions.

A bell and an exclamation mark signal an incoming attack. The rival follows through even if you hit them. You can trade hits, jump or back away. Each new rival moves faster, gives less warning and recovers sooner. From duel 4, rivals jump to dodge. From duel 6, they use quick counters up close. From duel 10, they look for high strikes when you jump.

You can retry the same opponent after a loss or draw. Land a boosted hit and win the duel to earn a speed star. The best star total, log and extracted controller library live in %LOCALAPPDATA%\SunpawDojo.

## Build and test

Run this from the SunpawDojo folder in Windows PowerShell.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Test
```

The first build downloads and checks the official [SDL 3.4.22](https://github.com/libsdl-org/SDL/releases/tag/release-3.4.22) x64 archive, including its license. Input uses the 8BitDo Ultimate 2 Bluetooth mapping for 2DC8:6012, XInput and SDL gamepads. Tests exercise virtual controllers, fighter and arena selection, timeouts, knockouts, all 64 combos from both sides and a full solo campaign. Sample screens go in checks.

The original art is included. To regenerate it, install Python, Pillow and NumPy and add -Art to the build command.
