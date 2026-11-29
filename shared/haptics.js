/**
 * HAPTIC FEEDBACK CONTROLLER
 * Uses Navigator.vibrate where available, with visual micro-feedback fallbacks.
 */

class HapticsManager {
  constructor() {
    this.hasVibration = 'vibrate' in navigator;
  }

  // Soft tap (letter selection / light button)
  light() {
    if (this.hasVibration) {
      navigator.vibrate(12);
    }
  }

  // Medium tap (valid move, slot insertion)
  medium() {
    if (this.hasVibration) {
      navigator.vibrate(28);
    }
  }

  // Heavy snap (lock click, objection, critical hit)
  heavy() {
    if (this.hasVibration) {
      navigator.vibrate([45, 30, 60]);
    }
  }

  // Error buzz
  error() {
    if (this.hasVibration) {
      navigator.vibrate([60, 40, 60]);
    }
  }

  // Success double tap
  success() {
    if (this.hasVibration) {
      navigator.vibrate([20, 50, 40]);
    }
  }

  // Screen shake element helper
  triggerScreenShake(element) {
    const el = element || document.querySelector('.phone-screen') || document.body;
    el.classList.remove('shake-screen');
    void el.offsetWidth; // force reflow
    el.classList.add('shake-screen');
    setTimeout(() => el.classList.remove('shake-screen'), 400);
  }
}

window.haptics = new HapticsManager();
