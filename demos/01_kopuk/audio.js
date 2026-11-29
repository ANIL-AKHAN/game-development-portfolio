const audio = window.audioSynth || (window.parent && window.parent.audioSynth) || {
  playClick: () => {},
  playLock: () => {},
  playSuccess: () => {},
  playPop: () => {},
  playBoing: () => {},
  playShockwave: () => {},
  playStaccatoClick: () => {},
  startTension: () => {},
  updateTension: () => {},
  stopTension: () => {},
  playPentatonic: () => {}
};

function toggleSound(btn) {
  const synth = window.audioSynth || (window.parent && window.parent.audioSynth);
  if (synth) {
    synth.enabled = !synth.enabled;
    btn.innerText = synth.enabled ? "🔊" : "🔇";
  }
}
