const { contextBridge, ipcRenderer } = require('electron');

contextBridge.exposeInMainWorld('outputApi', {
  onLoadVideo: (callback) => {
    ipcRenderer.on('load-video', (_event, payload) => callback(payload));
  },
  onPlaybackCommand: (callback) => {
    ipcRenderer.on('playback-command', (_event, payload) => callback(payload));
  }
});
