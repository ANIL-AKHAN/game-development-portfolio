let activeHighlight = null; // Physics highlight object
let isAiming = false;
let aimStart = { x: 0, y: 0 };
let aimCurrent = { x: 0, y: 0 };

function bindPitchInput(pitchCanvas) {
  // Touch & Mouse Interaction on Pitch Canvas
  pitchCanvas.addEventListener("mousedown", onPointerDown);
  window.addEventListener("mousemove", onPointerMove);
  window.addEventListener("mouseup", onPointerUp);

  pitchCanvas.addEventListener("touchstart", (e) => {
    e.preventDefault();
    const touch = e.touches[0];
    onPointerDown({ clientX: touch.clientX, clientY: touch.clientY });
  }, { passive: false });

  window.addEventListener("touchmove", (e) => {
    if (!isAiming) return;
    const touch = e.touches[0];
    onPointerMove({ clientX: touch.clientX, clientY: touch.clientY });
  }, { passive: true });

  window.addEventListener("touchend", (e) => {
    if (isAiming) onPointerUp(e);
  });
}

function setupHighlightScenario(role) {
  const bannerTag = document.getElementById("hl-type-tag");
  const bannerInstr = document.getElementById("hl-instr");
  const hintEl = document.getElementById("arena-hint");

  if (role === "ST") {
    bannerTag.innerText = "⚡ BİTİRİCİLİK & ŞUT HIGHLIGHT'I!";
    bannerInstr.innerText = "Topu geriye çek, falso ver ve kaleciyi 90'dan avla!";
    hintEl.innerText = "👆 Topu basılı tutup geriye çek, bırakınca falso ile uçar!";
    initStrikerHighlight();
  } else if (role === "CAM") {
    bannerTag.innerText = "🎯 TEAMMATE IQ: KİLİT ARA PASI!";
    bannerInstr.innerText = "Yeşil koşu koridoruna pas at, forvet tek vuruşla bitirsin!";
    hintEl.innerText = "👆 Forvetin koşu yoluna doğru topu kaydır!";
    initPlaymakerHighlight();
  } else if (role === "CB") {
    bannerTag.innerText = "🛡️ STOPER: KAYARAK MÜDAHALE!";
    bannerInstr.innerText = "Rakip forvet topu açtığında parmağını kaydırarak topu kap!";
    hintEl.innerText = "👆 Yeşil pencere parladığında hızla ileri kaydır!";
    initTackleHighlight();
  } else if (role === "GK") {
    bannerTag.innerText = "🧤 KALECİ: REFLEKS KURTARIŞ!";
    bannerInstr.innerText = "Köşeye gelen sert şuta doğru parmağınla uzan!";
    hintEl.innerText = "👆 Top falso alıp kaleye yaklaşırken köşeye dokun/kaydır!";
    initGoalkeeperHighlight();
  }

  startHighlightRenderLoop();
}

// ----------------------------------------------------
// A. FORVET (STRIKER SHOT & SWIPE MECHANIC)
// ----------------------------------------------------
function initStrikerHighlight() {
  activeHighlight = {
    type: "ST",
    ball: { x: 195, y: 310, r: 9, vx: 0, vy: 0, vz: 0, z: 0, curl: 0, moving: false },
    goal: { x: 70, y: 35, w: 250, h: 45 },
    keeper: { x: 195, y: 55, r: 14, vx: 1.8, diveX: 0, diveY: 0, diving: false },
    defenders: [
      { x: 150, y: 190, r: 12, vx: 0.8 },
      { x: 240, y: 190, r: 12, vx: -0.8 }
    ],
    state: "AIMING", // AIMING, FLIGHT, RESOLVED
    resultText: ""
  };
}

// ----------------------------------------------------
// B. ORTA SAHA (TEAMMATE IQ & THROUGH BALL)
// ----------------------------------------------------
function initPlaymakerHighlight() {
  activeHighlight = {
    type: "CAM",
    ball: { x: 195, y: 320, r: 9, vx: 0, vy: 0, moving: false },
    passer: { x: 195, y: 320, r: 12 },
    teammate: { x: 120, y: 220, r: 13, targetX: 195, targetY: 100, speed: 1.6, hasBall: false },
    defenders: [
      { x: 170, y: 170, r: 12 },
      { x: 230, y: 160, r: 12 }
    ],
    goal: { x: 70, y: 35, w: 250, h: 45 },
    keeper: { x: 195, y: 55, r: 14 },
    laneColor: "rgba(16, 185, 129, 0.5)", // Green IQ lane
    state: "AIMING",
    resultText: ""
  };
}

// ----------------------------------------------------
// C. STOPER (SLIDING TACKLE)
// ----------------------------------------------------
function initTackleHighlight() {
  activeHighlight = {
    type: "CB",
    defender: { x: 195, y: 280, r: 14, tackleProgress: 0, isTackling: false },
    attacker: { x: 195, y: 80, r: 13, speed: 2.2, ballOffset: 12 },
    vulnerability: 0, // 0 to 1 pulsing window
    state: "APPROACHING", // APPROACHING, TACKLE, RESOLVED
    resultText: ""
  };
}

// ----------------------------------------------------
// D. KALECİ (GOALKEEPER DIVING SAVE)
// ----------------------------------------------------
function initGoalkeeperHighlight() {
  // Attacker strikes ball towards a random corner
  const targetX = Math.random() > 0.5 ? 90 + Math.random() * 50 : 250 + Math.random() * 50;
  const targetY = 70 + Math.random() * 20;

  activeHighlight = {
    type: "GK",
    goal: { x: 50, y: 40, w: 290, h: 55 },
    gloves: { x: 195, y: 80, r: 16, targetX: 195, targetY: 80 },
    ball: {
      x: 195, y: 330, r: 8,
      startX: 195, startY: 330,
      targetX: targetX, targetY: targetY,
      progress: 0,
      speed: 0.016
    },
    state: "SHOT_FIRED", // SHOT_FIRED, RESOLVED
    resultText: ""
  };
}

/* ==========================================================
   5. INTERACTION & POINTER EVENTS
   ========================================================== */
function onPointerDown(e) {
  if (!activeHighlight) return;
  const rect = pitchCanvas.getBoundingClientRect();
  const px = (e.clientX - rect.left) * (pitchCanvas.width / rect.width);
  const py = (e.clientY - rect.top) * (pitchCanvas.height / rect.height);

  if (activeHighlight.type === "ST" || activeHighlight.type === "CAM") {
    if (activeHighlight.state === "AIMING") {
      isAiming = true;
      aimStart = { x: px, y: py };
      aimCurrent = { x: px, y: py };
      if (window.audioSynth) window.audioSynth.startTension();
    }
  } else if (activeHighlight.type === "CB") {
    if (!activeHighlight.defender.isTackling) {
      triggerSlideTackle();
    }
  } else if (activeHighlight.type === "GK") {
    if (activeHighlight.state === "SHOT_FIRED") {
      activeHighlight.gloves.targetX = px;
      activeHighlight.gloves.targetY = py;
      if (window.audioSynth) window.audioSynth.playClick();
      if (window.haptics) window.haptics.medium();
    }
  }
}

function onPointerMove(e) {
  if (!isAiming || !activeHighlight) return;
  const rect = pitchCanvas.getBoundingClientRect();
  aimCurrent = {
    x: (e.clientX - rect.left) * (pitchCanvas.width / rect.width),
    y: (e.clientY - rect.top) * (pitchCanvas.height / rect.height)
  };

  const dist = Math.hypot(aimCurrent.x - aimStart.x, aimCurrent.y - aimStart.y);
  if (window.audioSynth) window.audioSynth.updateTension(Math.min(1, dist / 120));
}

function onPointerUp(e) {
  if (!isAiming || !activeHighlight) return;
  isAiming = false;
  if (window.audioSynth) window.audioSynth.stopTension();

  const dx = aimStart.x - aimCurrent.x;
  const dy = aimStart.y - aimCurrent.y;
  const dist = Math.hypot(dx, dy);

  if (dist < 15) return; // Too short to register as a kick

  if (activeHighlight.type === "ST") {
    fireStrikerShot(dx, dy, dist);
  } else if (activeHighlight.type === "CAM") {
    fireThroughPass(dx, dy, dist);
  }
}

function fireStrikerShot(dx, dy, dist) {
  const h = activeHighlight;
  h.state = "FLIGHT";

  // Power & Velocity calculation
  const power = Math.min(14, dist * 0.12) + (NSL_STATE.stats.shot * 0.04);
  const angle = Math.atan2(dy, dx);

  h.ball.vx = Math.cos(angle) * power;
  h.ball.vy = Math.sin(angle) * power;
  h.ball.vz = 8;
  h.ball.curl = (dx / dist) * (NSL_STATE.stats.curl * 0.03); // Curve effect
  h.ball.moving = true;

  if (window.audioSynth) window.audioSynth.playKick(true);
  if (window.haptics) window.haptics.heavy();

  // Keeper AI reacts
  setTimeout(() => {
    h.keeper.diving = true;
    h.keeper.diveX = h.ball.vx > 0 ? 1 : -1;
  }, 120);
}

function fireThroughPass(dx, dy, dist) {
  const h = activeHighlight;
  h.state = "PASS_IN_FLIGHT";

  const power = Math.min(10, dist * 0.09) + (NSL_STATE.stats.pass * 0.03);
  const angle = Math.atan2(dy, dx);

  h.ball.vx = Math.cos(angle) * power;
  h.ball.vy = Math.sin(angle) * power;
  h.ball.moving = true;

  if (window.audioSynth) window.audioSynth.playKick(false);
  if (window.haptics) window.haptics.medium();
}

function triggerSlideTackle() {
  const h = activeHighlight;
  h.defender.isTackling = true;
  h.defender.tackleProgress = 0;

  if (window.audioSynth) window.audioSynth.playKick(false);
  if (window.haptics) window.haptics.medium();

  // Check vulnerability timing
  const isClean = h.vulnerability > 0.65;
  if (isClean) {
    NSL_STATE.tackles++;
    showSplash("TEMİZ MÜDAHALE!", "Topu mükemmel çaldın!");
    if (window.audioSynth) window.audioSynth.playApplause();
    if (window.haptics) window.haptics.success();
  } else {
    showSplash("FAUL!", "Geç kaldın, hakem uyardı!");
    if (window.audioSynth) window.audioSynth.playBuzzer();
    if (window.haptics) window.haptics.error();
  }

  setTimeout(resolveHighlightAndResume, 1800);
}

function updateHighlightPhysics() {
  if (!activeHighlight) return;
  const h = activeHighlight;

  // 1. FORVET ŞUT FİZİĞİ
  if (h.type === "ST" && h.state === "FLIGHT") {
    h.ball.x += h.ball.vx;
    h.ball.y += h.ball.vy;
    h.ball.vx += h.ball.curl * 0.15; // Apply aerodynamic curl

    // Keeper diving physics
    if (h.keeper.diving) {
      h.keeper.x += h.keeper.diveX * 2.8;
    }

    // Spawn ball trail particles
    particles.push({
      x: h.ball.x, y: h.ball.y,
      r: 3, alpha: 0.6,
      vx: (Math.random() - 0.5) * 0.8, vy: (Math.random() - 0.5) * 0.8
    });

    // Check Goal Collision
    if (h.ball.y <= h.goal.y + h.goal.h) {
      if (h.ball.x >= h.goal.x && h.ball.x <= h.goal.x + h.goal.w) {
        // Keeper save check
        const distToKeeper = Math.hypot(h.ball.x - h.keeper.x, h.ball.y - h.keeper.y);
        if (distToKeeper < 26) {
          h.state = "SAVED";
          showSplash("KALECİ KURTARDI!", "Müthiş uzandı!");
          if (window.audioSynth) window.audioSynth.playKick(false);
          if (window.haptics) window.haptics.medium();
          setTimeout(resolveHighlightAndResume, 1800);
        } else {
          h.state = "GOAL";
          NSL_STATE.goals++;
          NSL_STATE.currentMatch.homeScore++;
          updateScoreboard();
          showSplash("GOOOOL!", "90'a inanılmaz bir vuruş!");
          spawnConfetti();
          if (window.audioSynth) window.audioSynth.playGoalCheer();
          if (window.haptics) window.haptics.heavy();
          setTimeout(resolveHighlightAndResume, 2200);
        }
      } else {
        h.state = "OUT";
        showSplash("AUTA GİTTİ!", "Az farkla dışarıda!");
        if (window.audioSynth) window.audioSynth.playBuzzer();
        setTimeout(resolveHighlightAndResume, 1600);
      }
    }
  }

  // 2. ORTA SAHA ARA PASI FİZİĞİ
  else if (h.type === "CAM") {
    // Teammate runs towards open space
    if (h.teammate.y > h.teammate.targetY) {
      h.teammate.y -= h.teammate.speed;
      h.teammate.x += (h.teammate.targetX - h.teammate.x) * 0.02;
    }

    if (h.state === "PASS_IN_FLIGHT") {
      h.ball.x += h.ball.vx;
      h.ball.y += h.ball.vy;

      // Check if teammate intercepts
      const dist = Math.hypot(h.ball.x - h.teammate.x, h.ball.y - h.teammate.y);
      if (dist < 28) {
        h.state = "GOAL";
        NSL_STATE.assists++;
        NSL_STATE.currentMatch.homeScore++;
        updateScoreboard();
        showSplash("ASİST & GOOOL!", "Forvet nefis tek vuruşla bitirdi!");
        spawnConfetti();
        if (window.audioSynth) window.audioSynth.playGoalCheer();
        if (window.haptics) window.haptics.heavy();
        setTimeout(resolveHighlightAndResume, 2200);
      } else if (h.ball.y < 60 || h.ball.x < 30 || h.ball.x > 360) {
        h.state = "MISSED";
        showSplash("PAS HIZLI!", "Top auta çıktı!");
        setTimeout(resolveHighlightAndResume, 1600);
      }
    }
  }

  // 3. STOPER MÜDAHALE DÖNGÜSÜ
  else if (h.type === "CB") {
    h.attacker.y += h.attacker.speed;
    h.vulnerability = (Math.sin(Date.now() * 0.008) + 1) / 2; // Pulsing timing window

    if (h.defender.isTackling) {
      h.defender.tackleProgress += 0.1;
      h.defender.y -= 3.5;
    }

    if (h.attacker.y > 340 && !h.defender.isTackling) {
      showSplash("ÇALIM YEDİN!", "Rakip forvet sıyrıldı!");
      if (window.audioSynth) window.audioSynth.playBuzzer();
      setTimeout(resolveHighlightAndResume, 1600);
    }
  }

  // 4. KALECİ REFLEKS DÖNGÜSÜ
  else if (h.type === "GK" && h.state === "SHOT_FIRED") {
    h.ball.progress += h.ball.speed;
    h.ball.x = h.ball.startX + (h.ball.targetX - h.ball.startX) * h.ball.progress;
    h.ball.y = h.ball.startY + (h.ball.targetY - h.ball.startY) * h.ball.progress;

    // Move gloves towards touch target
    h.gloves.x += (h.gloves.targetX - h.gloves.x) * 0.18;
    h.gloves.y += (h.gloves.targetY - h.gloves.y) * 0.18;

    if (h.ball.progress >= 0.85) {
      const distToGloves = Math.hypot(h.ball.x - h.gloves.x, h.ball.y - h.gloves.y);
      if (distToGloves < 34) {
        h.state = "SAVED";
        NSL_STATE.saves++;
        showSplash("İNANILMAZ KURTARIŞ!", "90'dan tokatladın!");
        if (window.audioSynth) window.audioSynth.playApplause();
        if (window.haptics) window.haptics.success();
        setTimeout(resolveHighlightAndResume, 2000);
      } else if (h.ball.progress >= 1.0) {
        h.state = "CONCEDED";
        NSL_STATE.currentMatch.awayScore++;
        updateScoreboard();
        showSplash("GOL YENDİ!", "Köşeye çok sert gitti!");
        if (window.audioSynth) window.audioSynth.playBuzzer();
        setTimeout(resolveHighlightAndResume, 1800);
      }
    }
  }

  // Update particles
  for (let i = particles.length - 1; i >= 0; i--) {
    const p = particles[i];
    p.x += p.vx;
    p.y += p.vy;
    p.alpha -= 0.03;
    if (p.alpha <= 0) particles.splice(i, 1);
  }
}
