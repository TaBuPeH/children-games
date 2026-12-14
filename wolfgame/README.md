# Egg Shift

Double-click **EggShift.exe** on Windows 10 or 11. The game runs offline with art, sound and [SDL3](https://github.com/libsdl-org/SDL/releases/tag/release-3.4.22) built in. It uses the Windows .NET Framework and caches the matching SDL3 library under `%LOCALAPPDATA%\EggShift\SDL3` on first use.

From PowerShell, run `.\Play.ps1` to open the game through Windows Explorer. This lets you keep playing when the terminal or coding session shuts down. If the game closes unexpectedly, check `%LOCALAPPDATA%\EggShift\session.log` for the last startup, window close or exception.

![Egg Shift with gamepad controls](docs/title.png)

## Connect an 8BitDo Ultimate 2 Wireless

For **Bluetooth**, set the rear switch to **BT** and press **Home**. If the controller is already paired, wait for **8BITDO BLUETOOTH** at the bottom of the title screen. To pair for the first time, hold the pair button for three seconds, then add **8BitDo Ultimate 2 Wireless** in Windows Bluetooth settings. This build recognizes the Bluetooth model with hardware ID 2DC8:6012.

For **2.4G**, plug in the receiver, set the switch to **2.4G** and press **Home**. You can also use a USB data cable.

## Steam Controller and other gamepads

Connect your **Steam Controller** to Windows and open **EggShift.exe** directly. Look for **STEAM CONTROLLER** on the title screen. Move the left stick to practice, press **Start / Menu** to play or pause, and press **Back / View** to toggle sound. If Steam is already mapping the controller to desktop actions, exit Steam and reopen the game. You can also use [Steam Input](https://help.steampowered.com/en/faqs/view/33E8-5EDF-24E6-4CFB) with a Gamepad layout.

Egg Shift checks for the 8BitDo Ultimate 2 Bluetooth controller first, then XInput controllers such as Xbox pads, then SDL gamepads. SDL includes drivers for both generations of Valve Steam Controller and many PlayStation and Nintendo controllers. If the wrong controller is selected, disconnect the other pads. Switching away from the game pauses play and releases SDL controllers.

## Move the basket

Practice on the title screen by moving the left stick toward any of the four arrows. The basket follows the stick without eggs, scoring or lost hearts. Press **+** to start a round.

Use the **left stick** for all four directions. Tilt it diagonally to select a corner, or move it horizontally or vertically to change just the side or height. Releasing the stick keeps the basket in place. The right stick has no effect.

If only keyboard hints appear, check the connection in Windows with `joy.cpl`. For pairing instructions see the [8BitDo Ultimate 2 Wireless manual](https://download.8bitdo.com/Manual/Controller/Ultimate/Ultimate-2-Wireless-Controller.pdf).

| Action | Controller | Keyboard |
| --- | --- | --- |
| Start, pause, resume or retry | + | Enter or Space |
| Upper left / lower left | LB / LT | Q / A |
| Upper right / lower right | RB / RT | P / L |
| Change side | Left stick or D-pad left/right | Left/right arrows |
| Change height | Left stick or D-pad up/down | Up/down arrows |
| Sound | − | M |
| Toggle fullscreen | | F11 |
| Leave fullscreen, pause, return to title or exit | | Esc |

Tap once to position the basket. It stays there until you move it. You can also click a quarter of the playfield. The game pauses if it loses focus or detects a controller disconnect.

A catch earns one point. Every fifth consecutive catch earns three instead. Every tenth egg is golden and worth five points, and it restores one lost heart. Misses cost a heart and reset your streak. The first egg takes 5.3 seconds to arrive. The gap between spawns starts at 5.8 seconds and shortens to 1.64 seconds as the game speeds up. The best score is stored in `%LOCALAPPDATA%\EggShift\best.txt`.

## Play the vintage game in a browser

The 1984 handheld was **Elektronika IM-02 “Ну, погоди!”**. [This independent browser remake](https://nu-pogodi-im02.vercel.app/) has a [documented keyboard layout](https://github.com/troshkindm/nu-pogodi#controls). Egg Shift is a separate original game with its own artwork, timing and scoring.

1. Connect the controller. Open [AntiMicroX for Windows](https://github.com/AntiMicroX/antimicrox/releases/latest) and load **NuPogodi.gamecontroller.amgp** for your controller.
2. Open the browser remake and give the page focus. Use an English keyboard layout. Press **+** for Game A or **−** for Game B.
3. Use **LB / LT** on the left and **RB / RT** on the right. The profile sends Q / A, P / L, and 1 / 2 for the game modes.
4. Close AntiMicroX or unload the profile when done so those key presses don't go to other applications.

## Rebuild and test

Run `.\build.ps1 -Test` in PowerShell from this folder. The first build downloads the official SDL 3.4.22 Windows x86 and x64 archives into `checks/sdl` and verifies their SHA-256 hashes. Later builds can use the cached archives offline. The Windows Framework C# compiler embeds both archives, including their licenses, in the executable. The optional `-Art` switch regenerates the sprites with Python 3 and Pillow.

The tests save sample screens under `checks`, check the profile XML, and simulate Bluetooth, XInput and a 500-egg round. Virtual SDL gamepads exercise Steam and PlayStation device identification, stick movements, buttons, triggers and disconnects. These tests do not verify physical devices or wireless pairing.
