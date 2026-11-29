function toggleNSLSound(btn) {
  if (window.audioSynth) {
    window.audioSynth.enabled = !window.audioSynth.enabled;
    btn.innerText = window.audioSynth.enabled ? "🔊" : "🔇";
  }
}
