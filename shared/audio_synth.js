/**
 * ZERO-DEPENDENCY WEB AUDIO API SOUND SYNTHESIZER
 * Designed for ASMR, UI clicks, bubbles, sword impacts, and harmonic notes.
 */

class AudioSynthesizer {
  constructor() {
    this.ctx = null;
    this.enabled = true;
    this.volume = 0.4;
    this.tensionOsc = null;
    this.tensionGain = null;
  }

  init() {
    if (!this.ctx) {
      const AudioCtx = window.AudioContext || window.webkitAudioContext;
      this.ctx = new AudioCtx();
    }
    if (this.ctx.state === 'suspended') {
      this.ctx.resume();
    }
  }

  // Soft mechanical typewriter / key click (for KOPUK & UI)
  playClick() {
    if (!this.enabled) return;
    this.init();
    const now = this.ctx.currentTime;
    
    const osc = this.ctx.createOscillator();
    const gain = this.ctx.createGain();
    osc.type = 'triangle';
    osc.frequency.setValueAtTime(600, now);
    osc.frequency.exponentialRampToValueAtTime(120, now + 0.04);

    gain.gain.setValueAtTime(this.volume * 0.5, now);
    gain.gain.exponentialRampToValueAtTime(0.001, now + 0.04);

    osc.connect(gain);
    gain.connect(this.ctx.destination);

    osc.start(now);
    osc.stop(now + 0.04);
  }

  // Crisp staccato typewriter click for letter cascade
  playStaccatoClick(freq = 800) {
    if (!this.enabled) return;
    this.init();
    const now = this.ctx.currentTime;
    const osc = this.ctx.createOscillator();
    const gain = this.ctx.createGain();
    osc.type = 'square';
    osc.frequency.setValueAtTime(freq, now);
    osc.frequency.exponentialRampToValueAtTime(200, now + 0.025);

    gain.gain.setValueAtTime(this.volume * 0.35, now);
    gain.gain.exponentialRampToValueAtTime(0.001, now + 0.025);

    osc.connect(gain);
    gain.connect(this.ctx.destination);
    osc.start(now);
    osc.stop(now + 0.025);
  }

  // Dynamic tension glide when pulling cord
  startTension() {
    if (!this.enabled) return;
    this.init();
    if (this.tensionOsc) return;

    const now = this.ctx.currentTime;
    this.tensionOsc = this.ctx.createOscillator();
    this.tensionGain = this.ctx.createGain();

    this.tensionOsc.type = 'sawtooth';
    this.tensionOsc.frequency.setValueAtTime(180, now);

    this.tensionGain.gain.setValueAtTime(0.001, now);
    this.tensionGain.gain.linearRampToValueAtTime(this.volume * 0.15, now + 0.05);

    // Filter to soften the sawtooth
    const filter = this.ctx.createBiquadFilter();
    filter.type = 'lowpass';
    filter.frequency.setValueAtTime(800, now);

    this.tensionOsc.connect(filter);
    filter.connect(this.tensionGain);
    this.tensionGain.connect(this.ctx.destination);

    this.tensionOsc.start(now);
  }

  updateTension(distRatio) {
    if (!this.tensionOsc || !this.ctx) return;
    const now = this.ctx.currentTime;
    // Map distRatio (0 to 1) to frequency (180Hz to 520Hz)
    const freq = 180 + Math.min(1, Math.max(0, distRatio)) * 340;
    this.tensionOsc.frequency.setTargetAtTime(freq, now, 0.03);
  }

  stopTension() {
    if (!this.tensionOsc || !this.ctx) return;
    const now = this.ctx.currentTime;
    this.tensionGain.gain.linearRampToValueAtTime(0.001, now + 0.05);
    setTimeout(() => {
      if (this.tensionOsc) {
        try { this.tensionOsc.stop(); } catch(e){}
        this.tensionOsc.disconnect();
        this.tensionOsc = null;
        this.tensionGain = null;
      }
    }, 60);
  }

  // Elastic spring rebound "boing"
  playBoing() {
    if (!this.enabled) return;
    this.stopTension();
    this.init();
    const now = this.ctx.currentTime;

    const osc = this.ctx.createOscillator();
    const gain = this.ctx.createGain();
    osc.type = 'sine';
    osc.frequency.setValueAtTime(320, now);
    osc.frequency.exponentialRampToValueAtTime(120, now + 0.18);

    gain.gain.setValueAtTime(this.volume * 0.45, now);
    gain.gain.exponentialRampToValueAtTime(0.001, now + 0.18);

    osc.connect(gain);
    gain.connect(this.ctx.destination);
    osc.start(now);
    osc.stop(now + 0.18);
  }

  // Deep shockwave thud on intruder fling
  playShockwave() {
    if (!this.enabled) return;
    this.stopTension();
    this.init();
    const now = this.ctx.currentTime;

    const osc = this.ctx.createOscillator();
    const gain = this.ctx.createGain();
    osc.type = 'sine';
    osc.frequency.setValueAtTime(220, now);
    osc.frequency.exponentialRampToValueAtTime(30, now + 0.35);

    gain.gain.setValueAtTime(this.volume * 0.8, now);
    gain.gain.exponentialRampToValueAtTime(0.001, now + 0.35);

    osc.connect(gain);
    gain.connect(this.ctx.destination);
    osc.start(now);
    osc.stop(now + 0.36);
  }

  // Mechanical Clamp / Lock snap (Heavy satisfaction click)
  playLock() {
    if (!this.enabled) return;
    this.stopTension();
    this.init();
    const now = this.ctx.currentTime;

    const osc1 = this.ctx.createOscillator();
    const osc2 = this.ctx.createOscillator();
    const gain = this.ctx.createGain();

    osc1.type = 'sine';
    osc1.frequency.setValueAtTime(320, now);
    osc1.frequency.exponentialRampToValueAtTime(70, now + 0.08);

    osc2.type = 'square';
    osc2.frequency.setValueAtTime(180, now);
    osc2.frequency.exponentialRampToValueAtTime(40, now + 0.06);

    gain.gain.setValueAtTime(this.volume * 0.75, now);
    gain.gain.exponentialRampToValueAtTime(0.001, now + 0.1);

    osc1.connect(gain);
    osc2.connect(gain);
    gain.connect(this.ctx.destination);

    osc1.start(now);
    osc2.start(now);
    osc1.stop(now + 0.1);
    osc2.stop(now + 0.1);
  }

  // Water bubble / Jelly pop
  playPop(freq = 480) {
    if (!this.enabled) return;
    this.init();
    const now = this.ctx.currentTime;

    const osc = this.ctx.createOscillator();
    const gain = this.ctx.createGain();

    osc.type = 'sine';
    osc.frequency.setValueAtTime(freq * 0.6, now);
    osc.frequency.exponentialRampToValueAtTime(freq * 1.6, now + 0.07);

    gain.gain.setValueAtTime(this.volume * 0.8, now);
    gain.gain.exponentialRampToValueAtTime(0.001, now + 0.08);

    osc.connect(gain);
    gain.connect(this.ctx.destination);

    osc.start(now);
    osc.stop(now + 0.08);
  }

  // Pentatonic Chime / Bell note
  playPentatonic(index = 0, octave = 4) {
    if (!this.enabled) return;
    this.init();
    const scale = [261.63, 293.66, 329.63, 392.00, 440.00]; // C4, D4, E4, G4, A4
    const baseFreq = scale[index % scale.length] * Math.pow(2, octave - 4);

    const now = this.ctx.currentTime;
    const osc = this.ctx.createOscillator();
    const gain = this.ctx.createGain();

    osc.type = 'sine';
    osc.frequency.setValueAtTime(baseFreq, now);

    gain.gain.setValueAtTime(this.volume * 0.6, now);
    gain.gain.exponentialRampToValueAtTime(0.001, now + 0.55);

    osc.connect(gain);
    gain.connect(this.ctx.destination);

    osc.start(now);
    osc.stop(now + 0.55);
  }

  // Success Fanfare
  playSuccess() {
    const notes = [0, 2, 4, 0];
    const octaves = [4, 4, 4, 5];
    notes.forEach((n, i) => {
      setTimeout(() => this.playPentatonic(n, octaves[i]), i * 90);
    });
  }

  // ASMR Pencil on Paper Graphite Scratch (For Deciphera)
  playPencilScratch() {
    if (!this.enabled) return;
    this.init();
    const now = this.ctx.currentTime;
    
    const duration = 0.07;
    const bufferSize = Math.floor(this.ctx.sampleRate * duration);
    const buffer = this.ctx.createBuffer(1, bufferSize, this.ctx.sampleRate);
    const data = buffer.getChannelData(0);
    for (let i = 0; i < bufferSize; i++) {
      data[i] = (Math.random() * 2 - 1) * Math.exp(-i / (bufferSize * 0.45));
    }
    
    const noise = this.ctx.createBufferSource();
    noise.buffer = buffer;
    
    // Bandpass filter to isolate paper friction frequencies (2200Hz - 3800Hz)
    const filter = this.ctx.createBiquadFilter();
    filter.type = 'bandpass';
    const randFreq = 2400 + Math.random() * 800;
    filter.frequency.setValueAtTime(randFreq, now);
    filter.Q.setValueAtTime(2.2, now);
    
    const gain = this.ctx.createGain();
    gain.gain.setValueAtTime(this.volume * 0.6, now);
    gain.gain.exponentialRampToValueAtTime(0.001, now + duration);
    
    noise.connect(filter);
    filter.connect(gain);
    gain.connect(this.ctx.destination);
    
    noise.start(now);
  }

  // Soft Rubber Eraser Swish (For Deciphera)
  playEraser() {
    if (!this.enabled) return;
    this.init();
    const now = this.ctx.currentTime;
    
    const duration = 0.11;
    const bufferSize = Math.floor(this.ctx.sampleRate * duration);
    const buffer = this.ctx.createBuffer(1, bufferSize, this.ctx.sampleRate);
    const data = buffer.getChannelData(0);
    for (let i = 0; i < bufferSize; i++) {
      data[i] = (Math.random() * 2 - 1) * 0.7;
    }
    
    const noise = this.ctx.createBufferSource();
    noise.buffer = buffer;
    
    const filter = this.ctx.createBiquadFilter();
    filter.type = 'lowpass';
    filter.frequency.setValueAtTime(950, now);
    filter.frequency.exponentialRampToValueAtTime(320, now + duration);
    
    const gain = this.ctx.createGain();
    gain.gain.setValueAtTime(this.volume * 0.45, now);
    gain.gain.exponentialRampToValueAtTime(0.001, now + duration);
    
    noise.connect(filter);
    filter.connect(gain);
    gain.connect(this.ctx.destination);
    
    noise.start(now);
  }

  // Pencil flourish for word completion
  playPencilFlourish() {
    this.playPencilScratch();
    setTimeout(() => this.playPencilScratch(), 55);
  }

  // Wheel of Fortune: Mechanical ratchet click on peg
  playWheelTick(freq = 1100) {
    if (!this.enabled) return;
    this.init();
    const now = this.ctx.currentTime;
    const osc = this.ctx.createOscillator();
    const gain = this.ctx.createGain();
    osc.type = 'triangle';
    osc.frequency.setValueAtTime(freq, now);
    osc.frequency.exponentialRampToValueAtTime(120, now + 0.018);

    gain.gain.setValueAtTime(this.volume * 0.45, now);
    gain.gain.exponentialRampToValueAtTime(0.001, now + 0.018);

    osc.connect(gain);
    gain.connect(this.ctx.destination);
    osc.start(now);
    osc.stop(now + 0.02);
  }

  // Wheel of Fortune: TV Show Correct Letter Bell Ding!
  playCorrectDing() {
    if (!this.enabled) return;
    this.init();
    const now = this.ctx.currentTime;
    
    // Twin bell frequencies (C6: 1046.5Hz, E6: 1318.5Hz)
    [1046.5, 1318.5].forEach((freq, idx) => {
      const osc = this.ctx.createOscillator();
      const gain = this.ctx.createGain();
      osc.type = 'sine';
      osc.frequency.setValueAtTime(freq, now + idx * 0.04);

      gain.gain.setValueAtTime(this.volume * 0.55, now + idx * 0.04);
      gain.gain.exponentialRampToValueAtTime(0.001, now + idx * 0.04 + 0.45);

      osc.connect(gain);
      gain.connect(this.ctx.destination);
      osc.start(now + idx * 0.04);
      osc.stop(now + idx * 0.04 + 0.46);
    });
  }

  // Wheel of Fortune: Tile flip card sound
  playTileFlip() {
    if (!this.enabled) return;
    this.init();
    const now = this.ctx.currentTime;
    const osc = this.ctx.createOscillator();
    const gain = this.ctx.createGain();
    osc.type = 'sine';
    osc.frequency.setValueAtTime(520, now);
    osc.frequency.exponentialRampToValueAtTime(260, now + 0.06);

    gain.gain.setValueAtTime(this.volume * 0.5, now);
    gain.gain.exponentialRampToValueAtTime(0.001, now + 0.06);

    osc.connect(gain);
    gain.connect(this.ctx.destination);
    osc.start(now);
    osc.stop(now + 0.065);
  }

  // Wheel of Fortune: Bankrupt / Loss sound (Descending sad buzz)
  playBankrupt() {
    if (!this.enabled) return;
    this.init();
    const now = this.ctx.currentTime;
    const osc = this.ctx.createOscillator();
    const gain = this.ctx.createGain();
    osc.type = 'sawtooth';
    osc.frequency.setValueAtTime(280, now);
    osc.frequency.linearRampToValueAtTime(80, now + 0.45);

    const filter = this.ctx.createBiquadFilter();
    filter.type = 'lowpass';
    filter.frequency.setValueAtTime(500, now);

    gain.gain.setValueAtTime(this.volume * 0.7, now);
    gain.gain.exponentialRampToValueAtTime(0.001, now + 0.45);

    osc.connect(filter);
    filter.connect(gain);
    gain.connect(this.ctx.destination);
    osc.start(now);
    osc.stop(now + 0.46);
  }

  // Wrong letter buzzer
  playBuzzer() {
    if (!this.enabled) return;
    this.init();
    const now = this.ctx.currentTime;
    const osc = this.ctx.createOscillator();
    const gain = this.ctx.createGain();
    osc.type = 'sawtooth';
    osc.frequency.setValueAtTime(140, now);

    gain.gain.setValueAtTime(this.volume * 0.6, now);
    gain.gain.exponentialRampToValueAtTime(0.001, now + 0.22);

    osc.connect(gain);
    gain.connect(this.ctx.destination);
    osc.start(now);
    osc.stop(now + 0.23);
  }

  // TV Studio Applause Simulation
  playApplause() {
    if (!this.enabled) return;
    this.init();
    const now = this.ctx.currentTime;
    const duration = 1.4;
    const bufferSize = Math.floor(this.ctx.sampleRate * duration);
    const buffer = this.ctx.createBuffer(1, bufferSize, this.ctx.sampleRate);
    const data = buffer.getChannelData(0);
    for (let i = 0; i < bufferSize; i++) {
      const t = i / this.ctx.sampleRate;
      const burst = Math.sin(t * 36) > 0.3 ? 1.3 : 0.4;
      data[i] = (Math.random() * 2 - 1) * burst * Math.exp(-t / 1.0);
    }
    const noise = this.ctx.createBufferSource();
    noise.buffer = buffer;
    const filter = this.ctx.createBiquadFilter();
    filter.type = 'bandpass';
    filter.frequency.setValueAtTime(1400, now);
    filter.Q.setValueAtTime(1.2, now);

    const gain = this.ctx.createGain();
    gain.gain.setValueAtTime(this.volume * 0.75, now);
    gain.gain.exponentialRampToValueAtTime(0.001, now + duration);

    noise.connect(filter);
    filter.connect(gain);
    gain.connect(this.ctx.destination);
    noise.start(now);

    this.playSuccess();
  }

  // ==========================================
  // FOOTBALL / SOCCER SYNTHESIZER SOUNDS
  // ==========================================

  // Referee Whistle: High-pitched modulated dual burst
  playWhistle(isFinal = false) {
    if (!this.enabled) return;
    this.init();
    const now = this.ctx.currentTime;
    const bursts = isFinal ? [0, 0.25, 0.55] : [0, 0.22];

    bursts.forEach((delay, idx) => {
      const startTime = now + delay;
      const dur = (isFinal && idx === bursts.length - 1) ? 0.45 : 0.16;

      const osc = this.ctx.createOscillator();
      const osc2 = this.ctx.createOscillator();
      const gain = this.ctx.createGain();

      osc.type = 'sine';
      osc.frequency.setValueAtTime(2600, startTime);
      osc.frequency.linearRampToValueAtTime(2850, startTime + dur * 0.5);
      osc.frequency.linearRampToValueAtTime(2700, startTime + dur);

      osc2.type = 'sawtooth';
      osc2.frequency.setValueAtTime(2620, startTime);

      // Tremolo/flutter
      const lfo = this.ctx.createOscillator();
      const lfoGain = this.ctx.createGain();
      lfo.frequency.setValueAtTime(32, startTime);
      lfoGain.gain.setValueAtTime(120, startTime);
      lfo.connect(osc.frequency);
      lfo.start(startTime);
      lfo.stop(startTime + dur);

      gain.gain.setValueAtTime(0.001, startTime);
      gain.gain.linearRampToValueAtTime(this.volume * 0.4, startTime + 0.02);
      gain.gain.setValueAtTime(this.volume * 0.4, startTime + dur - 0.03);
      gain.gain.linearRampToValueAtTime(0.001, startTime + dur);

      osc.connect(gain);
      osc2.connect(gain);
      gain.connect(this.ctx.destination);

      osc.start(startTime);
      osc2.start(startTime);
      osc.stop(startTime + dur);
      osc2.stop(startTime + dur);
    });
  }

  // Football Kick / Header impact: Deep punchy acoustic thud
  playKick(isPower = false) {
    if (!this.enabled) return;
    this.init();
    const now = this.ctx.currentTime;
    const osc = this.ctx.createOscillator();
    const gain = this.ctx.createGain();

    osc.type = 'sine';
    const startFreq = isPower ? 180 : 130;
    const endFreq = 38;
    const dur = isPower ? 0.16 : 0.11;

    osc.frequency.setValueAtTime(startFreq, now);
    osc.frequency.exponentialRampToValueAtTime(endFreq, now + dur);

    gain.gain.setValueAtTime(this.volume * (isPower ? 0.9 : 0.65), now);
    gain.gain.exponentialRampToValueAtTime(0.001, now + dur);

    // Leather slap layer
    const noiseBuffer = this.ctx.createBuffer(1, Math.floor(this.ctx.sampleRate * 0.035), this.ctx.sampleRate);
    const data = noiseBuffer.getChannelData(0);
    for (let i = 0; i < data.length; i++) data[i] = Math.random() * 2 - 1;
    const noise = this.ctx.createBufferSource();
    noise.buffer = noiseBuffer;
    const noiseFilter = this.ctx.createBiquadFilter();
    noiseFilter.type = 'bandpass';
    noiseFilter.frequency.setValueAtTime(900, now);
    const noiseGain = this.ctx.createGain();
    noiseGain.gain.setValueAtTime(this.volume * 0.35, now);
    noiseGain.gain.exponentialRampToValueAtTime(0.001, now + 0.035);

    noise.connect(noiseFilter);
    noiseFilter.connect(noiseGain);
    noiseGain.connect(this.ctx.destination);
    noise.start(now);

    osc.connect(gain);
    gain.connect(this.ctx.destination);
    osc.start(now);
    osc.stop(now + dur);
  }

  // Goal Post / Crossbar Metallic Clang
  playPostClang() {
    if (!this.enabled) return;
    this.init();
    const now = this.ctx.currentTime;
    const freqs = [840, 1420, 2180];
    freqs.forEach(f => {
      const osc = this.ctx.createOscillator();
      const gain = this.ctx.createGain();
      osc.type = 'sine';
      osc.frequency.setValueAtTime(f, now);
      gain.gain.setValueAtTime(this.volume * 0.4, now);
      gain.gain.exponentialRampToValueAtTime(0.001, now + 0.7);
      osc.connect(gain);
      gain.connect(this.ctx.destination);
      osc.start(now);
      osc.stop(now + 0.75);
    });
  }

  // Stadium Goal Roar & Euphoric Cheer
  playGoalCheer() {
    if (!this.enabled) return;
    this.playWhistle(false);
    this.playApplause();
    this.init();
    const now = this.ctx.currentTime + 0.15;
    // Triumphant horn chord
    const chord = [392.00, 523.25, 659.25, 783.99]; // G4, C5, E5, G5
    chord.forEach((f, i) => {
      const osc = this.ctx.createOscillator();
      const gain = this.ctx.createGain();
      osc.type = 'triangle';
      osc.frequency.setValueAtTime(f, now + i * 0.06);
      gain.gain.setValueAtTime(0.001, now + i * 0.06);
      gain.gain.linearRampToValueAtTime(this.volume * 0.4, now + i * 0.06 + 0.05);
      gain.gain.exponentialRampToValueAtTime(0.001, now + 1.2);
      osc.connect(gain);
      gain.connect(this.ctx.destination);
      osc.start(now + i * 0.06);
      osc.stop(now + 1.25);
    });
  }
}

// Global instance
window.audioSynth = new AudioSynthesizer();
