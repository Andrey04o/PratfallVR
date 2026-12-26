<p align="center">
  <img src="assets/vr_logo_full.png" alt="Pratfall VR" width="420">
</p>

PratfallVR is a mod that adds full 6DOF VR support into [Pratfall](https://store.steampowered.com/app/4244510/Pratfall/).

# Trailer

[![Watch the PratfallVR trailer](https://img.youtube.com/vi/dmTNpANhgVA/maxresdefault.jpg)](https://youtu.be/dmTNpANhgVA)

# Install

Subscribe on the Steam Workshop, or drop the mod folder into:

```text
Pratfall/mods/
```

# Launch game in VR

Add this to the game's Steam launch options:

```text
--xr-mode on
```

# Controls

| Action | Button |
| --- | --- |
| Move | Left stick |
| Turn | Right stick |
| Grab an item / interact | Right grip |
| Throw | Release the right grip |
| Use the held item | Right trigger |
| Dig | Left trigger |
| Throw a flare | Left **X** |
| Stash the held item | Right **B** |
| Catch | Left grip |
| Pause menu | Left **Y** |

| Honk | Select an item slot |
| --- | --- |
| ![Pointing the right controller at the horn on the left wrist](https://github.com/Andrey04o/PratfallVR/blob/main/HonkButton.jpeg?raw=true) | ![Pointing the left controller at the item slots on the right wrist](https://github.com/Andrey04o/PratfallVR/blob/main/SlotButton.jpeg?raw=true) |

# Building from source

Requires the [.NET SDK](https://dotnet.microsoft.com/download) 8.0 or newer and Pratfall installed — the build references the game's assembly.

```sh
git clone https://github.com/Andrey04o/PratfallVR.git
cd PratfallVR
./deploy.ps1
```

`deploy.ps1` builds the project and copies `PratfallVR.dll`, `manifest.json` and `assets/` into the game's `mods/pratfall_vr/` folder. Pass `-GameDir` if Pratfall is not at the default Steam path.

Hand and panel positions are authored in `pratfall_vr/scenes/vr_layout.tscn` — open it in Godot, move the nodes, and press **Write config** to export them to `%APPDATA%/Pratfall/pratfallvr_panels.cfg`.

# Used assets

- VR controller model — Unity VR Template, by Unity Technologies
- Input Prompts (1.5A) — created and distributed by [Kenney](https://www.kenney.nl), Creative Commons Zero (CC0)

# See also

- [Mirror in Park](https://github.com/Andrey04o/Pratfall-MirrorInPark) — a mirror in the park
- [Paint Yourself](https://github.com/Andrey04o/Pratfall-PaintYourself) — paint your body in the park
- [PeakVR](https://github.com/Andrey04o/PeakVR) — the same mod, but for PEAK :)
