const { contextBridge, ipcRenderer } = require('electron');

contextBridge.exposeInMainWorld('playerApi', {
  selectVideo: () => ipcRenderer.invoke('select-video'),
  getDisplays: () => ipcRenderer.invoke('get-displays'),
  getCurrentState: () => ipcRenderer.invoke('get-current-state'),
  openOutput: (videoPath, displayId) => ipcRenderer.invoke('open-output', { videoPath, displayId }),
  closeOutput: () => ipcRenderer.invoke('close-output'),
  command: (command, value) => ipcRenderer.invoke('playback-command', { command, value }),
  onDisplaysChanged: (callback) => {
    ipcRenderer.on('displays-changed', (_event, displays) => callback(displays));
  }
});
