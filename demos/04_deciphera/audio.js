const audio = window.audioSynth || (window.parent && window.parent.audioSynth) || {
  playClick: () => {},
  playWheelTick: () => {},
  playCorrectDing: () => {},
  playTileFlip: () => {},
  playBankrupt: () => {},
  playBuzzer: () => {},
  playSuccess: () => {},
  playApplause: () => {},
  playPentatonic: () => {}
};
