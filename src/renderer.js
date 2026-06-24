const videoPathInput = document.querySelector('#videoPath');
const chooseVideoButton = document.querySelector('#chooseVideo');
const displaySelect = document.querySelector('#displaySelect');
const displayList = document.querySelector('#displayList');
const openOutputButton = document.querySelector('#openOutput');
const closeOutputButton = document.querySelector('#closeOutput');
const playButton = document.querySelector('#playButton');
const pauseButton = document.querySelector('#pauseButton');
const stopButton = document.querySelector('#stopButton');
const loopToggle = document.querySelector('#loopToggle');
const volumeSlider = document.querySelector('#volumeSlider');
const outputStatus = document.querySelector('#outputStatus');
const message = document.querySelector('#message');

let selectedVideoPath = null;
let outputOpen = false;

function setMessage(text = '') {
  message.textContent = text;
}

function setOutputOpen(isOpen, label = '') {
  outputOpen = isOpen;
  outputStatus.textContent = isOpen ? `Output open${label ? `: ${label}` : ''}` : 'Output closed';
  outputStatus.classList.toggle('is-open', isOpen);
}

function displayLabel(display, index) {
  const { width, height, x, y } = display.bounds;
  const primaryText = display.isPrimary ? 'primary' : 'secondary';
  return `Screen ${index + 1} - ${width}x${height} at ${x}, ${y} (${primaryText})`;
}

function renderDisplays(displays) {
  const previousValue = displaySelect.value;
  displaySelect.innerHTML = '';
  displayList.innerHTML = '';

  displays.forEach((display, index) => {
    const option = document.createElement('option');
    option.value = String(display.id);
    option.textContent = displayLabel(display, index);
    displaySelect.append(option);

    const item = document.createElement('article');
    item.className = 'display-item';
    item.innerHTML = `
      <div>
        <p class="display-title">${displayLabel(display, index)}</p>
        <p class="display-meta">Scale ${display.scaleFactor} - Work area ${display.workArea.width}x${display.workArea.height}</p>
      </div>
      <span class="display-badge">${display.isPrimary ? 'Primary' : 'Available'}</span>
    `;
    displayList.append(item);
  });

  const preferred = displays.find((display) => !display.isPrimary) || displays[0];
  const previousStillExists = displays.some((display) => String(display.id) === previousValue);

  if (previousStillExists) {
    displaySelect.value = previousValue;
  } else if (preferred) {
    displaySelect.value = String(preferred.id);
  }

  if (displays.length < 2) {
    setMessage('Only one screen is detected. Connect the HDMI display, then reopen output.');
  } else {
    setMessage();
  }
}

async function refreshDisplays() {
  const displays = await window.playerApi.getDisplays();
  renderDisplays(displays);
}

async function sendCommand(command, value = null) {
  const delivered = await window.playerApi.command(command, value);

  if (!delivered) {
    setOutputOpen(false);
    setMessage('Open the output screen before using playback controls.');
  }
}

chooseVideoButton.addEventListener('click', async () => {
  setMessage();
  const selected = await window.playerApi.selectVideo();

  if (!selected) {
    return;
  }

  selectedVideoPath = selected.path;
  videoPathInput.value = selected.path;
});

openOutputButton.addEventListener('click', async () => {
  setMessage();

  try {
    const result = await window.playerApi.openOutput(selectedVideoPath, Number(displaySelect.value));
    const { bounds } = result.display;
    setOutputOpen(true, `${bounds.width}x${bounds.height}`);
  } catch (error) {
    setMessage(error.message || 'Could not open the output screen.');
  }
});

closeOutputButton.addEventListener('click', async () => {
  await window.playerApi.closeOutput();
  setOutputOpen(false);
});

playButton.addEventListener('click', () => sendCommand('play'));
pauseButton.addEventListener('click', () => sendCommand('pause'));
stopButton.addEventListener('click', () => sendCommand('stop'));
loopToggle.addEventListener('change', () => sendCommand('loop', loopToggle.checked));
volumeSlider.addEventListener('input', () => sendCommand('volume', Number(volumeSlider.value) / 100));

window.playerApi.onDisplaysChanged((displays) => {
  renderDisplays(displays);
});

window.addEventListener('DOMContentLoaded', async () => {
  const state = await window.playerApi.getCurrentState();

  if (state.videoPath) {
    selectedVideoPath = state.videoPath;
    videoPathInput.value = state.videoPath;
  }

  setOutputOpen(state.outputOpen);
  await refreshDisplays();
});
