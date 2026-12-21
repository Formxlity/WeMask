# WeMask

A small, offline screenshot editor for Windows. Paste a chat, review suggested redactions, draw extra rectangles and copy the result. The interface is in Simplified Chinese.

[Download for Windows x64](https://github.com/Formxlity/WeMask/releases/latest/download/WeMask.exe) · [Release notes and checksum](https://github.com/Formxlity/WeMask/releases) · [中文](README.md)

![WeMask with a synthetic group chat](docs/preview.png)

## Try it

Launch the portable executable to open a synthetic example. Hold **Space** to compare with the original.

1. Press **Ctrl + V**, drop a screenshot, or press **Ctrl + O** to open a PNG, JPG or BMP.
2. Review the suggestions for avatars, names and chat titles, phone numbers and other long identifiers, and email addresses. Each category has its own switch.
3. Drag to cover missed areas. Right-click to remove a rectangle. Use **Ctrl + Z / Y** to undo or redo rectangle edits.
4. Inspect the result closely. Use **Ctrl + C** to copy it or **Ctrl + S** to save a new PNG. Loading another image discards the current edits.

[Original sample](docs/sample.png) · [Redacted PNG](docs/masked.png)

## Limits and privacy

Detection uses layout heuristics and Windows OCR. Complex backgrounds, long images, small text, cropped avatars and custom chat layouts can cause false positives or missed details. Check addresses, faces and QR codes manually. Crop to the conversation area first. Manual editing works without OCR.

The app processes images locally and reads the clipboard only on paste. It does not access WeChat or its database. Exported pixels inside each mask are replaced by an opaque pattern. Originals and clipboard history can still contain private information.

The preview release targets Windows 10/11 x64 with .NET Framework 4.8. The portable executable is unsigned. The editor accepts one still image at a time, up to 24 megapixels and 20,000 pixels per side. Use opaque screenshots for best results.

## Build and test

Run in 64-bit PowerShell from the repository root. The build uses the Windows .NET Framework compiler and system WinMetadata.

```powershell
.\build.ps1
.\build.ps1 -Test
```

The executable is written to `bin\WeMask.exe`. Tests regenerate the synthetic screenshots in `docs/`. OCR checks are calibrated for the Simplified Chinese Windows OCR component and may vary across Windows installations.

Please use synthetic examples in [bug reports](https://github.com/Formxlity/WeMask/issues). Keep private screenshots off public issue trackers.
