# Camfrog Color 1.3 by DJRetard

A Windows utility for choosing a custom chat text color in Camfrog.

1. Download [CamfrogColor-1.3.exe](./CamfrogColor-1.3.exe) using **Download raw file** and run it from a writable folder.
2. Open **Change Font** in Camfrog and leave the dialog open.
3. Pick a color or enter a six-digit HEX code. Click **Apply color to Camfrog**.
4. Check **Sample** and click **OK** in Camfrog. The color name may stay the same.

Save up to ten favorites next to the executable in `favorieten.txt`. Right-click a favorite to remove it.

The tool targets the standard Windows font dialog with 16 or 17 colors. Color display for other chat participants has not been verified.

## Build from source

Run this in PowerShell with the .NET Framework C# compiler installed.

```powershell
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /target:winexe /out:CamfrogColor.exe Color.cs
```
