# HDMI Screen Player

A small Windows-friendly Electron app that opens one selected video file on a chosen display. It is meant for a laptop or PC connected to a TV/projector over HDMI.

## Run

```powershell
npm install
npm start
```

## Use

1. Connect the second screen through HDMI and set Windows to extend the display.
2. Start the app with `npm start`.
3. Choose a video file.
4. Select the target screen. The app prefers a non-primary screen when one is detected.
5. Click **Open on screen**.

The control window stays on your main monitor. The output window opens borderless and full-size on the selected monitor.

## Notes

- Chromium/Electron can play common formats such as MP4/H.264 and WebM. Some codecs inside MKV or AVI files may not play depending on the codec.
- If only one screen appears in the list, check Windows display settings and choose **Extend these displays**.
