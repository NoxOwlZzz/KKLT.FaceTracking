# KKLT Face Tracking

This BepInEx plugin tracks each character's head rotation so KKLT can align facial SDF shadows and adjust how much of the face shows through the bangs with Angular Fade.

Angular Fade works with both native bangs and accessories that use `KKLT/HairFront`.

## Build

On Windows, run the command for your game in PowerShell. Use the game folder that contains BepInEx 5.

```powershell
.\Build.ps1 -Game KK  -GameRoot "<Koikatsu folder>"
.\Build.ps1 -Game KKS -GameRoot "<Koikatsu Sunshine folder>"
```

KK uses the .NET Framework 3.5 compiler and KKS uses 4.x. Copy KKLT.FaceTracking.dll from the matching bin/KK or bin/KKS folder into BepInEx/plugins. Each build targets both the game and Studio.
