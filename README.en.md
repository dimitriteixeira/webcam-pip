<div align="center">

<img src="docs/icone.png" width="88" alt="">

# Webcam PiP

**Your webcam floating on the screen, just the way you want it. Made for people who record lessons, tutorials and videos.**

[Português](README.md) · **English** · [Español](README.es.md)

[![Download](https://img.shields.io/badge/Download-WebcamPip.exe-1478E6?style=for-the-badge)](https://github.com/dimitriteixeira/webcam-pip/releases/latest/download/WebcamPip.exe)

![Windows 11](https://img.shields.io/badge/Windows-11-1478E6) ![C# WPF](https://img.shields.io/badge/C%23-WPF-7A5CFF) ![Dependencies: 0](https://img.shields.io/badge/dependencies-0-2BB673)

<img src="docs/demo.gif" width="820" alt="The webcam sliding between corners, changing style and docking to the side">

</div>

Webcam PiP shows your camera in a small frameless window that stays on top of everything else. Drag it anywhere, change its style with shortcuts, and record your screen with OBS or any other recorder. There is no settings window: everything lives in a menu next to the clock.

## What it does

- **Three shapes:** circle, rounded and square, at any size.
- **Borders and neon:** solid or neon, in three widths, with nine plain colors and six animated blends such as Cyberpunk, Aurora and Rainbow.
- **Shadows:** soft, strong, colored or none.
- **Image color:** the camera's white balance and eight filter options.
- **Smooth motion:** with the shortcuts, the webcam glides to its new place.
- **Dock to screen:** the webcam takes a vertical 9:16 strip and the other window fits itself into the rest.
- **Stays out of the way:** the program you are using keeps the focus, even while you drag the webcam.
- **Three languages:** Portuguese, English and Spanish.

<img src="docs/estilos.png" alt="Examples of shapes, borders, neon and shadows">

## Getting started

1. Download [`WebcamPip.exe`](https://github.com/dimitriteixeira/webcam-pip/releases/latest/download/WebcamPip.exe). There is nothing to install.
2. Open the file. The webcam appears in the corner of the screen.
3. Click the icon next to the clock, or right-click the webcam, to open the menu.

The menu starts in Portuguese. To switch, choose **Idioma › English**. If you can't see the icon, look behind the `^` arrow in the tray. To keep the program at hand, right-click the file and choose **Pin to taskbar**. After you open the program once, right-clicking the pinned icon also shows the main actions and the **Open full menu** item.

Built and tested on Windows 11. It should also work on Windows 10 version 1903 or newer, but that has not been tested yet.

> [!NOTE]
> The executable is not digitally signed, so Windows may show a SmartScreen warning the first time. If you prefer, [build it yourself](#building) in a few seconds.

## Shortcuts

Hold <kbd>Ctrl</kbd> + <kbd>Alt</kbd> and use the **numeric keypad**, with Num Lock on:

| Key | Action |
|:---:|---|
| <kbd>1</kbd> | Change shape |
| <kbd>2</kbd> | Change border |
| <kbd>3</kbd> | Change color |
| <kbd>4</kbd> | Dock to the left |
| <kbd>6</kbd> | Dock to the right |
| <kbd>0</kbd> | Back to floating |
| <kbd>7</kbd> | Left corners: bottom, then top |
| <kbd>9</kbd> | Right corners: bottom, then top |
| <kbd>5</kbd> | Center |
| <kbd>8</kbd> | Change filter |
| <kbd>+</kbd> <kbd>-</kbd> | Bigger or smaller (when docked, changes the strip width) |

<kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>H</kbd> shows or hides the webcam. With the mouse, drag to move it and use the wheel to resize it.

## Image color

<img src="docs/filtros.png" alt="The same image with the eight filters">

- **White balance:** in automatic mode, the camera compensates for the color of the light and can wash out the mood of your set. With a blue light in the background, for example, choose **Cool** or **Very cool** to keep the blue. The setting is made in the camera itself, so it also applies in other programs. To go back, choose **Automatic**.
- **Filters:** Natural, Cool, Warm, Vivid, Soft, Cinematic, Retro and Black and white. They work with any webcam and change only the image, not the border or the neon.

White balance depends on the camera: if yours lacks this control, the menu says so, and the filters remain available.

## Dock to screen

<img src="docs/encaixe.png" alt="Webcam in a vertical strip, with another window filling the rest of the screen">

Ideal for presenting a program: you stay on the side and the content fills the rest of the screen, with nothing hidden behind the webcam.

The strip can be a quarter of the screen, 9:16 or half. The program reserves that space the same way the taskbar does, so any maximized window respects it. When you undock, the windows return to their previous size and place.

## Recording with OBS

- Use the **Display Capture** source. Window Capture records only the chosen window, without the webcam.
- Do not add the same webcam as a source in OBS: many cameras only work in one program at a time.

## Privacy

The camera image is only shown on the screen. The program does not record, does not send anything and does not access the internet. Hiding the webcam turns the camera off. Preferences and a short log of the last run are kept in `%APPDATA%\WebcamPip`.

## Building

You need neither Visual Studio nor an SDK: the script uses the C# compiler that ships with Windows.

```powershell
git clone https://github.com/dimitriteixeira/webcam-pip.git
cd webcam-pip
powershell -ExecutionPolicy Bypass -File build.ps1
```

The code is in `src/`, with comments in Portuguese:

| File | Responsibility |
|---|---|
| `App.cs` | Startup, shortcuts and coordination |
| `PipWindow.cs` | Floating window, styles and animation |
| `Camera.cs` | Webcam capture |
| `Dock.cs` | Reserved strip and fitting other windows |
| `TrayMenu.cs`, `Menu.xaml` | Tray menu |
| `TaskbarMenu.cs` | Actions on the taskbar icon |
| `Lang.cs` | Translations |
| `Style.cs`, `Filter.cs`, `Settings.cs` | Colors, filters and preferences |

To try it without turning the camera on, use `WebcamPip.exe --teste` or `WebcamPip.exe --teste photo.png`. Want to help with another language? It only takes a new column in `Lang.cs`.

## License

[MIT](LICENSE): use it, change it and share it freely, keeping the copyright notice.

---

<sub>The person in the images is fictional, generated by AI.</sub>
