const { app, BrowserWindow, dialog, ipcMain, screen } = require('electron');
const path = require('node:path');
const { pathToFileURL } = require('node:url');

let controlWindow = null;
let outputWindow = null;
let currentVideoPath = null;
let currentDisplayId = null;

function createControlWindow() {
  controlWindow = new BrowserWindow({
    width: 860,
    height: 620,
    minWidth: 680,
    minHeight: 520,
    title: 'HDMI Screen Player',
    autoHideMenuBar: true,
    backgroundColor: '#f6f6f2',
    webPreferences: {
      preload: path.join(__dirname, 'preload.js'),
      contextIsolation: true,
      nodeIntegration: false
    }
  });

  controlWindow.loadFile(path.join(__dirname, 'renderer.html'));

  controlWindow.on('closed', () => {
    controlWindow = null;
    closeOutputWindow();
  });
}

function serializeDisplay(display) {
  const primaryId = screen.getPrimaryDisplay().id;

  return {
    id: display.id,
    isPrimary: display.id === primaryId,
    bounds: display.bounds,
    workArea: display.workArea,
    scaleFactor: display.scaleFactor
  };
}

function getDisplayList() {
  return screen.getAllDisplays().map(serializeDisplay);
}

function findDisplay(displayId) {
  const displays = screen.getAllDisplays();
  const numericId = Number(displayId);
  const selected = displays.find((display) => display.id === numericId);

  if (selected) {
    return selected;
  }

  return displays.find((display) => display.id !== screen.getPrimaryDisplay().id) || screen.getPrimaryDisplay();
}

function sendDisplayList() {
  if (!controlWindow) {
    return;
  }

  controlWindow.webContents.send('displays-changed', getDisplayList());
}

function createOutputWindow(videoPath, displayId) {
  closeOutputWindow();

  const display = findDisplay(displayId);
  const { x, y, width, height } = display.bounds;
  currentVideoPath = videoPath;
  currentDisplayId = display.id;

  outputWindow = new BrowserWindow({
    x,
    y,
    width,
    height,
    frame: false,
    resizable: false,
    movable: false,
    fullscreenable: true,
    skipTaskbar: true,
    backgroundColor: '#000000',
    autoHideMenuBar: true,
    show: false,
    webPreferences: {
      preload: path.join(__dirname, 'output-preload.js'),
      contextIsolation: true,
      nodeIntegration: false
    }
  });

  outputWindow.loadFile(path.join(__dirname, 'output.html'));

  outputWindow.once('ready-to-show', () => {
    outputWindow.setBounds(display.bounds);
    outputWindow.show();
    outputWindow.focus();
    outputWindow.webContents.send('load-video', {
      fileUrl: pathToFileURL(videoPath).toString(),
      fileName: path.basename(videoPath)
    });
  });

  outputWindow.on('closed', () => {
    outputWindow = null;
    currentDisplayId = null;
  });

  return serializeDisplay(display);
}

function closeOutputWindow() {
  if (outputWindow && !outputWindow.isDestroyed()) {
    outputWindow.close();
  }

  outputWindow = null;
}

function sendPlaybackCommand(command, value = null) {
  if (!outputWindow || outputWindow.isDestroyed()) {
    return false;
  }

  outputWindow.webContents.send('playback-command', { command, value });
  return true;
}

app.whenReady().then(() => {
  createControlWindow();

  screen.on('display-added', sendDisplayList);
  screen.on('display-removed', sendDisplayList);
  screen.on('display-metrics-changed', sendDisplayList);

  app.on('activate', () => {
    if (BrowserWindow.getAllWindows().length === 0) {
      createControlWindow();
    }
  });
});

app.on('window-all-closed', () => {
  if (process.platform !== 'darwin') {
    app.quit();
  }
});

ipcMain.handle('select-video', async () => {
  const result = await dialog.showOpenDialog(controlWindow, {
    title: 'Choose a video file',
    properties: ['openFile'],
    filters: [
      { name: 'Video files', extensions: ['mp4', 'mkv', 'mov', 'webm', 'avi', 'm4v', 'ogv'] },
      { name: 'All files', extensions: ['*'] }
    ]
  });

  if (result.canceled || result.filePaths.length === 0) {
    return null;
  }

  currentVideoPath = result.filePaths[0];

  return {
    path: currentVideoPath,
    name: path.basename(currentVideoPath)
  };
});

ipcMain.handle('get-displays', () => getDisplayList());

ipcMain.handle('open-output', (_event, { videoPath, displayId }) => {
  if (!videoPath) {
    throw new Error('Choose a video file first.');
  }

  const selectedDisplay = createOutputWindow(videoPath, displayId);

  return {
    display: selectedDisplay,
    videoName: path.basename(videoPath)
  };
});

ipcMain.handle('close-output', () => {
  closeOutputWindow();
  return true;
});

ipcMain.handle('playback-command', (_event, { command, value }) => {
  return sendPlaybackCommand(command, value);
});

ipcMain.handle('get-current-state', () => ({
  videoPath: currentVideoPath,
  videoName: currentVideoPath ? path.basename(currentVideoPath) : null,
  outputOpen: Boolean(outputWindow && !outputWindow.isDestroyed()),
  displayId: currentDisplayId
}));
