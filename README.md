# Egg Shift

[Download EggShift.exe](https://github.com/TaBuPeH/eggshift/releases/latest/download/EggShift.exe) and double-click it on Windows 10 or 11. The game runs offline with its art and sound built in. It uses the Windows .NET Framework and XInput. No separate controller software is needed.

![Egg Shift with gamepad controls](docs/title.png)

## Connect an 8BitDo Ultimate 2 Wireless

Set the switch to **2.4G**, plug the matching receiver into the PC and press **Home**. You can also use a USB data cable. The title screen will change from keyboard letters to LB, LT, RB and RT when it detects an XInput controller. Press **+** to play. If you have several controllers connected, the game uses the first XInput slot it finds.

If only keyboard hints appear, check the connection in Windows with `joy.cpl`. For pairing instructions see the [8BitDo Ultimate 2 Wireless manual](https://download.8bitdo.com/Manual/Controller/Ultimate/Ultimate-2-Wireless-Controller.pdf).

| Action | Controller | Keyboard |
| --- | --- | --- |
| Start, pause, resume or retry | + | Enter or Space |
| Upper left / lower left | LB / LT | Q / A |
| Upper right / lower right | RB / RT | P / L |
| Change side or height | D-pad or left stick | Arrow keys |
| Sound | − | M |
| Toggle fullscreen | | F11 |
| Leave fullscreen, pause, return to title or exit | | Esc |

Tap once to position the basket. It stays there until you move it. You can also click a quarter of the playfield. The game pauses if it loses focus or detects a controller disconnect.

A catch earns one point. Every fifth consecutive catch earns three instead. Every tenth egg is golden and worth five points, and it restores one lost heart. Misses cost a heart and reset your streak. The game speeds up as more eggs roll out. The best score is stored in `%LOCALAPPDATA%\EggShift\best.txt`.

## Play the vintage game in a browser

The 1984 handheld was **Elektronika IM-02 “Ну, погоди!”**. [This independent browser remake](https://nu-pogodi-im02.vercel.app/) has a [documented keyboard layout](https://github.com/troshkindm/nu-pogodi#controls). Egg Shift is a separate original game with its own artwork, timing and scoring.

1. Connect the controller. Open [AntiMicroX for Windows](https://github.com/AntiMicroX/antimicrox/releases/latest) and load **NuPogodi.gamecontroller.amgp** for your controller.
2. Open the browser remake and give the page focus. Use an English keyboard layout. Press **+** for Game A or **−** for Game B.
3. Use **LB / LT** on the left and **RB / RT** on the right. The profile sends Q / A, P / L, and 1 / 2 for the game modes.
4. Close AntiMicroX or unload the profile when done so those key presses don't go to other applications.

## Rebuild and test

Run `.\build.ps1 -Test` in PowerShell from this folder. This uses the Windows Framework C# compiler, regenerates the executable, runs the checks and saves sample screens under `checks`. The optional `-Art` switch regenerates the sprites with Python 3 and Pillow. The tests use simulated controller input and check the profile XML. A physical controller and a running AntiMicroX session are outside those checks.
