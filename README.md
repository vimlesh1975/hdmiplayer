# HDMI Screen Player

A small Windows desktop app that plays one selected media file through FFplay on a chosen display. It is meant for a laptop or PC connected to a TV/projector over HDMI.

## Run

```powershell
dotnet run
```

Keep `ffplay.exe` at `tools\ffplay.exe`. This local binary is intentionally ignored by Git because it is large.

## Use

1. Connect the second screen through HDMI and set Windows to extend the display.
2. Start the app with `dotnet run`.
3. Select a file from the `C:\casparcg\_media` tree.
4. Select the target screen. The app prefers a non-primary screen when one is detected.
5. Click **Play selected**.

The control window stays on your main monitor. FFplay opens borderless and full-size on the selected monitor.

## Notes

- The tree allows any extension. Playback uses only FFplay, so `tools\ffplay.exe` is required.
- Images and videos are stretched to fill the selected screen.
- Loop is checked by default. Image files stay on screen through FFplay until **Stop output** is clicked.
- FFplay starts playback immediately. **Stop output** closes FFplay; volume can be changed while output is open.
- If only one screen appears in the list, check Windows display settings and choose **Extend these displays**.
