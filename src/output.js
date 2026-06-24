const video = document.querySelector('#video');
const fallback = document.querySelector('#fallback');

function hideFallback() {
  fallback.classList.add('is-hidden');
}

window.outputApi.onLoadVideo(({ fileUrl }) => {
  video.src = fileUrl;
  video.load();
  video.play().catch(() => {
    fallback.textContent = 'Press Play in the control window';
  });
  hideFallback();
});

window.outputApi.onPlaybackCommand(({ command, value }) => {
  if (command === 'play') {
    video.play();
  }

  if (command === 'pause') {
    video.pause();
  }

  if (command === 'stop') {
    video.pause();
    video.currentTime = 0;
  }

  if (command === 'loop') {
    video.loop = Boolean(value);
  }

  if (command === 'volume') {
    video.volume = Math.max(0, Math.min(1, Number(value)));
  }
});
