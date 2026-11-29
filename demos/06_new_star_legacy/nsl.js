/**
 * ====================================================================
 * PROJECT: NEW STAR LEGACY (NSL) - CORE GAME ENGINE
 * Combines 2D Match Simulation, Bullet-Time Physics Highlights,
 * Persona Decision Trees, Teammate IQ, and Kickr Social Media.
 * ====================================================================
 */

// Master Player State
const NSL_STATE = {
  name: "Arda Yıldız",
  number: 10,
  positionRole: "ST", // ST, CAM, CB, GK
  stamina: 85,
  cash: 1450,
  followers: 18400,
  brandLevel: 2,
  matchRating: 7.0,
  goals: 0,
  assists: 0,
  tackles: 0,
  saves: 0,
  coachTrust: 82,
  rivalTrust: 74,
  persona: {
    pro: 72,
    team: 80,
    fan: 65
  },
  stats: {
    shot: 76,
    curl: 71,
    pass: 74,
    tackle: 68,
    reflex: 73
  },
  inventory: createInventory(),
  currentMatch: {
    home: "Kadıköy SK",
    away: "Fenerbahçe",
    homeScore: 0,
    awayScore: 0,
    minute: 0,
    isPlaying: false,
    interval: null,
    highlightCount: 0,
    maxHighlights: 2
  }
};

// Canvas & Physics Context
let pitchCanvas, pitchCtx;
let radarCanvas, radarCtx;
let particles = [];
let animFrameId = null;

// Initialize on Load
window.addEventListener("DOMContentLoaded", () => {
  initCanvases();
  renderHUD();
  renderKickrFeed();
  initRadarLoop();
});

/* ==========================================================
   1. CANVAS & RENDER ENGINE SETUP
   ========================================================== */
function initCanvases() {
  pitchCanvas = document.getElementById("pitch-canvas");
  pitchCtx = pitchCanvas.getContext("2d");

  radarCanvas = document.getElementById("radar-canvas");
  radarCtx = radarCanvas.getContext("2d");

  bindPitchInput(pitchCanvas);
}

/* ==========================================================
   2. TOP HUD & TAB NAVIGATION
   ========================================================== */
function renderHUD() {
  document.getElementById("hud-energy-fill").style.width = NSL_STATE.stamina + "%";
  document.getElementById("hud-energy-txt").innerText = NSL_STATE.stamina + "%";
  document.getElementById("hud-cash").innerText = "$" + NSL_STATE.cash.toLocaleString();
  document.getElementById("kickr-followers").innerText = (NSL_STATE.followers / 1000).toFixed(1) + "K";
  document.getElementById("gauge-you").style.width = NSL_STATE.coachTrust + "%";
  document.getElementById("gauge-rival").style.width = NSL_STATE.rivalTrust + "%";
  document.getElementById("stat-trust").innerText = NSL_STATE.coachTrust + "%";

  document.getElementById("stat-shot").innerText = NSL_STATE.stats.shot;
  document.getElementById("stat-curl").innerText = NSL_STATE.stats.curl;
  document.getElementById("stat-pass").innerText = NSL_STATE.stats.pass;
  document.getElementById("stat-tackle").innerText = NSL_STATE.stats.tackle;
  document.getElementById("stat-reflex").innerText = NSL_STATE.stats.reflex;
}

function switchTab(tabId, tabBtn) {
  document.querySelectorAll(".tab-view").forEach(v => v.classList.remove("active"));
  document.querySelectorAll(".nav-tab").forEach(b => b.classList.remove("active"));

  document.getElementById(tabId).classList.add("active");
  tabBtn.classList.add("active");

  if (tabId === "view-kickr") {
    document.getElementById("kickr-unread-dot").classList.remove("show");
  }

  if (window.audioSynth) window.audioSynth.playClick();
  if (window.haptics) window.haptics.light();
}

function selectPositionRole(role, chipBtn) {
  document.querySelectorAll(".pos-chip").forEach(c => c.classList.remove("active"));
  chipBtn.classList.add("active");
  NSL_STATE.positionRole = role;

  const directiveEl = document.getElementById("coach-directive-text");
  if (role === "ST") directiveEl.innerText = '"Ceza sahası etrafında fırsat kolla, falso ve sert vuruşla kaleciyi avla!"';
  else if (role === "CAM") directiveEl.innerText = '"Defans arkasına sarkan forvete yeşil koşu yolunda kilit ara pası bırak!"';
  else if (role === "CB") directiveEl.innerText = '"Rakip forvet topu açtığı anda doğru zamanlamayla kayarak müdahale et!"';
  else if (role === "GK") directiveEl.innerText = '"Köşeye gelen sert şuta doğru parmağınla uç ve topu kornere çel!"';

  if (window.audioSynth) window.audioSynth.playClick();
  if (window.haptics) window.haptics.light();
}

/* ==========================================================
   3. MATCH SIMULATION ENGINE (2D Radar & Minute Clock)
   ========================================================== */
function startMatchSimulation() {
  if (NSL_STATE.stamina < 15) {
    alert("Kondisyonun çok düşük! Kulüp mağazasından enerji içeceği almalısın.");
    return;
  }

  // Switch to Action tab
  const actionTabBtn = document.querySelectorAll(".nav-tab")[1];
  switchTab("view-action", actionTabBtn);

  if (window.audioSynth) window.audioSynth.playWhistle(false);
  if (window.haptics) window.haptics.medium();

  // Reset match state
  const m = NSL_STATE.currentMatch;
  m.homeScore = 0;
  m.awayScore = 0;
  m.minute = 0;
  m.highlightCount = 0;
  m.isPlaying = true;

  updateScoreboard();
  setTickerMessage("Hakem düdüğü çaldı, dev derbi başladı!");

  if (m.interval) clearInterval(m.interval);

  // Main match timer
  m.interval = setInterval(() => {
    if (!m.isPlaying) return;

    m.minute += 2;
    updateScoreboard();

    // Random commentary events
    if (m.minute === 14) setTickerMessage("14': Rakip sol kanattan hızlı geldi, savunma uzaklaştırdı.");
    else if (m.minute === 26) setTickerMessage("26': Orta alanda ikili mücadele, hakem oyunu devam ettiriyor.");
    else if (m.minute === 44) setTickerMessage("44': İlk yarının son anları, takımın pas trafiğini yönetiyor.");
    else if (m.minute === 60) setTickerMessage("60': İkinci yarı tempolu başladı. Tribünlerde büyük baskı var!");
    else if (m.minute === 74) setTickerMessage("74': Hoca kenardan direktif veriyor: İleri çıkın!");

    // Trigger Highlights
    if (m.minute === 32 && m.highlightCount === 0) {
      pauseMatchForHighlight(1);
    } else if (m.minute === 82 && m.highlightCount === 1) {
      pauseMatchForHighlight(2);
    } else if (m.minute >= 90) {
      finishMatch();
    }
  }, 350);
}

function updateScoreboard() {
  const m = NSL_STATE.currentMatch;
  document.getElementById("sb-home").innerText = `KDK ${m.homeScore}`;
  document.getElementById("sb-away").innerText = `${m.awayScore} FB`;
  document.getElementById("sb-clock").innerText = `${m.minute}'`;
  document.getElementById("sb-half").innerText = m.minute < 45 ? "1. Yarı" : "2. Yarı";
}

function setTickerMessage(msg) {
  document.getElementById("match-ticker-msg").innerText = msg;
}

function pauseMatchForHighlight(num) {
  const m = NSL_STATE.currentMatch;
  m.isPlaying = false;
  m.highlightCount++;

  // Trigger sound & visual cue
  if (window.audioSynth) window.audioSynth.playWhistle(false);
  if (window.haptics) window.haptics.heavy();

  // Show bullet-time border
  const fx = document.getElementById("bullet-time-fx");
  fx.classList.add("active");
  setTimeout(() => fx.classList.remove("active"), 1200);

  // Prepare Highlight scenario based on selected role
  setupHighlightScenario(NSL_STATE.positionRole);
}

function finishMatch() {
  const m = NSL_STATE.currentMatch;
  m.isPlaying = false;
  clearInterval(m.interval);

  if (window.audioSynth) window.audioSynth.playWhistle(true);
  if (window.haptics) window.haptics.success();

  // Stamina cost
  NSL_STATE.stamina = Math.max(10, NSL_STATE.stamina - 22);

  // Calculate Match Rating & Rewards
  const baseRating = 6.5;
  const perfBonus = (NSL_STATE.goals * 1.5) + (NSL_STATE.assists * 1.0) + (NSL_STATE.tackles * 0.8) + (NSL_STATE.saves * 1.0);
  const finalRating = Math.min(10.0, Math.max(5.0, baseRating + perfBonus)).toFixed(1);

  const won = m.homeScore > m.awayScore;
  const cashPrize = won ? 650 : (m.homeScore === m.awayScore ? 350 : 150);
  const followersGained = Math.floor(finalRating * 220);

  NSL_STATE.cash += cashPrize;
  NSL_STATE.followers += followersGained;
  NSL_STATE.coachTrust = Math.min(100, NSL_STATE.coachTrust + (won ? 4 : -2));

  // Update Summary Modal
  document.getElementById("sum-score").innerText = `Kadıköy SK ${m.homeScore} - ${m.awayScore} Fenerbahçe`;
  document.getElementById("sum-rating").innerText = finalRating;
  document.getElementById("sum-cash").innerText = `+$${cashPrize}`;
  document.getElementById("sum-followers").innerText = `+${followersGained}`;
  document.getElementById("sum-trust").innerText = won ? "+4%" : "-2%";
  document.getElementById("sum-comment").innerText = finalRating >= 8.0 ? "🌟 MAÇIN ADAMI SEÇİLDİN!" : "İyi mücadele ettin, çalışmaya devam!";

  renderHUD();

  // Show summary modal
  setTimeout(() => {
    document.getElementById("summary-modal").classList.add("active");
  }, 1000);
}

/* ==========================================================
   6. HIGHLIGHT RENDERING
   ========================================================== */
function startHighlightRenderLoop() {
  if (animFrameId) cancelAnimationFrame(animFrameId);

  function loop() {
    updateHighlightPhysics();
    drawHighlightScene();
    animFrameId = requestAnimationFrame(loop);
  }
  loop();
}

function drawHighlightScene() {
  const ctx = pitchCtx;
  const w = pitchCanvas.width;
  const h = pitchCanvas.height;

  // Clear grass
  ctx.clearRect(0, 0, w, h);

  // Grass stripes
  ctx.fillStyle = "#064e3b";
  ctx.fillRect(0, 0, w, h);
  ctx.fillStyle = "#047857";
  for (let y = 0; y < h; y += 40) {
    ctx.fillRect(0, y, w, 20);
  }

  // Pitch white lines (Penalty box, arc, goal)
  ctx.strokeStyle = "rgba(255, 255, 255, 0.4)";
  ctx.lineWidth = 2.5;

  // Penalty box
  ctx.strokeRect(55, 30, 280, 160);
  // 6-yard box
  ctx.strokeRect(115, 30, 160, 60);
  // Penalty spot
  ctx.beginPath();
  ctx.arc(195, 130, 3, 0, Math.PI * 2);
  ctx.fillStyle = "#fff";
  ctx.fill();

  // Goal net & posts
  ctx.strokeStyle = "#e2e8f0";
  ctx.lineWidth = 4;
  ctx.strokeRect(70, 15, 250, 20);
  ctx.fillStyle = "rgba(255, 255, 255, 0.15)";
  ctx.fillRect(70, 15, 250, 20);

  const hl = activeHighlight;
  if (!hl) return;

  // 1. STROKER DRAWING
  if (hl.type === "ST") {
    // Defenders
    hl.defenders.forEach(d => {
      drawPlayerDot(ctx, d.x, d.y, "#ef4444", "#fff", "DEF");
    });
    // Goalkeeper
    drawPlayerDot(ctx, hl.keeper.x, hl.keeper.y, "#f59e0b", "#000", "GK");
    // User Striker
    drawPlayerDot(ctx, hl.ball.x, hl.ball.y + 16, "#3b82f6", "#fff", "YOU");
    // Ball
    drawSoccerBall(ctx, hl.ball.x, hl.ball.y, hl.ball.r);

    // Aiming trajectory line
    if (isAiming) {
      drawTrajectoryArrow(ctx, hl.ball.x, hl.ball.y, aimStart.x - aimCurrent.x, aimStart.y - aimCurrent.y);
    }
  }

  // 2. PLAYMAKER (CAM) DRAWING
  else if (hl.type === "CAM") {
    // Teammate IQ running corridor
    ctx.strokeStyle = hl.laneColor;
    ctx.lineWidth = 14;
    ctx.lineCap = "round";
    ctx.beginPath();
    ctx.moveTo(hl.teammate.x, hl.teammate.y);
    ctx.lineTo(hl.teammate.targetX, hl.teammate.targetY);
    ctx.stroke();

    // Defenders
    hl.defenders.forEach(d => drawPlayerDot(ctx, d.x, d.y, "#ef4444", "#fff", "DEF"));
    // Goalkeeper
    drawPlayerDot(ctx, hl.keeper.x, hl.keeper.y, "#f59e0b", "#000", "GK");
    // Teammate
    drawPlayerDot(ctx, hl.teammate.x, hl.teammate.y, "#34d399", "#000", "FWD");
    // Passer (You)
    drawPlayerDot(ctx, hl.passer.x, hl.passer.y, "#3b82f6", "#fff", "YOU");
    // Ball
    drawSoccerBall(ctx, hl.ball.x, hl.ball.y, hl.ball.r);

    if (isAiming) {
      drawTrajectoryArrow(ctx, hl.ball.x, hl.ball.y, aimStart.x - aimCurrent.x, aimStart.y - aimCurrent.y);
    }
  }

  // 3. STOPER (CB) DRAWING
  else if (hl.type === "CB") {
    // Vulnerability aura around attacker's ball
    const auraColor = hl.vulnerability > 0.65 ? "rgba(16, 185, 129, 0.7)" : "rgba(239, 68, 68, 0.4)";
    ctx.beginPath();
    ctx.arc(hl.attacker.x, hl.attacker.y + 14, 22 * hl.vulnerability, 0, Math.PI * 2);
    ctx.fillStyle = auraColor;
    ctx.fill();

    // Attacker
    drawPlayerDot(ctx, hl.attacker.x, hl.attacker.y, "#ef4444", "#fff", "ATT");
    drawSoccerBall(ctx, hl.attacker.x, hl.attacker.y + 14, 8);

    // Defender (You)
    drawPlayerDot(ctx, hl.defender.x, hl.defender.y, "#3b82f6", "#fff", "YOU");
  }

  // 4. KALECİ (GK) DRAWING
  else if (hl.type === "GK") {
    // Ball approaching from distance
    drawSoccerBall(ctx, hl.ball.x, hl.ball.y, hl.ball.r * (0.8 + hl.ball.progress * 0.6));

    // Gloves (Hands)
    ctx.fillStyle = "#fbbf24";
    ctx.strokeStyle = "#fff";
    ctx.lineWidth = 2;
    ctx.beginPath();
    ctx.arc(hl.gloves.x - 12, hl.gloves.y, 9, 0, Math.PI * 2);
    ctx.arc(hl.gloves.x + 12, hl.gloves.y, 9, 0, Math.PI * 2);
    ctx.fill();
    ctx.stroke();
  }

  // Render particles
  particles.forEach(p => {
    ctx.fillStyle = `rgba(255, 255, 255, ${p.alpha})`;
    ctx.beginPath();
    ctx.arc(p.x, p.y, p.r, 0, Math.PI * 2);
    ctx.fill();
  });
}

function drawPlayerDot(ctx, x, y, bg, fg, label) {
  ctx.beginPath();
  ctx.arc(x, y, 13, 0, Math.PI * 2);
  ctx.fillStyle = bg;
  ctx.fill();
  ctx.strokeStyle = "#fff";
  ctx.lineWidth = 2;
  ctx.stroke();

  ctx.fillStyle = fg;
  ctx.font = "bold 9px system-ui";
  ctx.textAlign = "center";
  ctx.textBaseline = "middle";
  ctx.fillText(label, x, y);
}

function drawSoccerBall(ctx, x, y, r) {
  ctx.beginPath();
  ctx.arc(x, y, r, 0, Math.PI * 2);
  ctx.fillStyle = "#fff";
  ctx.fill();
  ctx.strokeStyle = "#1e293b";
  ctx.lineWidth = 1.5;
  ctx.stroke();

  // Classic pentagon pattern center
  ctx.beginPath();
  ctx.arc(x, y, r * 0.4, 0, Math.PI * 2);
  ctx.fillStyle = "#0f172a";
  ctx.fill();
}

function drawTrajectoryArrow(ctx, sx, sy, dx, dy) {
  const ex = sx + dx * 1.4;
  const ey = sy + dy * 1.4;

  ctx.strokeStyle = "rgba(56, 189, 248, 0.8)";
  ctx.lineWidth = 3.5;
  ctx.setLineDash([6, 6]);
  ctx.beginPath();
  ctx.moveTo(sx, sy);
  ctx.lineTo(ex, ey);
  ctx.stroke();
  ctx.setLineDash([]);

  // Target reticle at destination
  ctx.beginPath();
  ctx.arc(ex, ey, 7, 0, Math.PI * 2);
  ctx.fillStyle = "#38bdf8";
  ctx.fill();
}

function showSplash(title, sub) {
  const splash = document.getElementById("result-splash");
  document.getElementById("splash-title").innerText = title;
  document.getElementById("splash-sub").innerText = sub;
  splash.classList.add("show");
  setTimeout(() => splash.classList.remove("show"), 1400);
}

function resolveHighlightAndResume() {
  activeHighlight = null;
  const m = NSL_STATE.currentMatch;
  m.isPlaying = true; // Resume ticking simulation

  setTickerMessage("Oyun yeniden hareketlendi. Mücadele sürüyor!");
}

/* ==========================================================
   7. 2D MINI RADAR CANVAS ANIMATION
   ========================================================== */
function initRadarLoop() {
  const dots = [];
  for (let i = 0; i < 16; i++) {
    dots.push({
      x: 30 + Math.random() * 330,
      y: 15 + Math.random() * 60,
      vx: (Math.random() - 0.5) * 1.2,
      vy: (Math.random() - 0.5) * 0.6,
      team: i < 8 ? "#38bdf8" : "#ef4444"
    });
  }

  function tick() {
    radarCtx.clearRect(0, 0, radarCanvas.width, radarCanvas.height);

    // Green field
    radarCtx.fillStyle = "#064e3b";
    radarCtx.fillRect(0, 0, radarCanvas.width, radarCanvas.height);

    // Center line
    radarCtx.strokeStyle = "rgba(255, 255, 255, 0.25)";
    radarCtx.lineWidth = 1;
    radarCtx.beginPath();
    radarCtx.moveTo(radarCanvas.width / 2, 0);
    radarCtx.lineTo(radarCanvas.width / 2, radarCanvas.height);
    radarCtx.stroke();

    // Dots
    dots.forEach(d => {
      d.x += d.vx;
      d.y += d.vy;
      if (d.x < 15 || d.x > radarCanvas.width - 15) d.vx *= -1;
      if (d.y < 10 || d.y > radarCanvas.height - 10) d.vy *= -1;

      radarCtx.beginPath();
      radarCtx.arc(d.x, d.y, 3, 0, Math.PI * 2);
      radarCtx.fillStyle = d.team;
      radarCtx.fill();
    });

    requestAnimationFrame(tick);
  }
  tick();
}

/* ==========================================================
   8. DYNAMIC INTERVIEW DIALOG (DECISION TREE)
   ========================================================== */
function closeSummaryAndOpenInterview() {
  document.getElementById("summary-modal").classList.remove("active");
  document.getElementById("interview-modal").classList.add("active");

  if (window.audioSynth) window.audioSynth.playClick();
}

function selectInterviewChoice(choiceId) {
  document.getElementById("interview-modal").classList.remove("active");

  let postText = "";
  if (choiceId === 1) {
    // Professional
    NSL_STATE.persona.pro = Math.min(100, NSL_STATE.persona.pro + 6);
    NSL_STATE.coachTrust = Math.min(100, NSL_STATE.coachTrust + 5);
    postText = "Basın toplantısında sakin ve saygılı duruşum övgü topladı. Hoca ile aram çok sağlam.";
    addKickrPost("Tribün Gözü", "@TribunGozuu", "⭐ Yıldız futbolcu basın toplantısında tam bir profesyonel gibi konuştu. Hocanın güveni tam!");
  } else if (choiceId === 2) {
    // Rebel
    NSL_STATE.persona.pro = Math.max(10, NSL_STATE.persona.pro - 5);
    NSL_STATE.coachTrust = Math.max(20, NSL_STATE.coachTrust - 6);
    NSL_STATE.followers += 3200;
    postText = "Açıklamam ortalığı salladı! Sosyal medyada trend listesine 1. sıradan girdim.";
    addKickrPost("Süper Lig Kulisi", "@KulisHaber", "🚨 FLAŞ: Genç yıldız hocasına bayrak açtı! 'Kalsaydım 3 atardım' açıklaması soyunma odasını karıştırdı!");
  } else if (choiceId === 3) {
    // Commercial
    NSL_STATE.cash += 300;
    NSL_STATE.brandLevel++;
    postText = "Krampon markamdan ekstra sponsorluk primi geldi.";
    addKickrPost("Marka & Futbol", "@SportBizTR", "👟 Yeni krampon modeliyle sahada parlayan genç yetenek, sponsorluk anlaşmasını uzatmaya hazırlanıyor.");
  }

  renderHUD();
  document.getElementById("kickr-unread-dot").classList.add("show");

  // Return to Match Hub
  const matchTabBtn = document.querySelectorAll(".nav-tab")[0];
  switchTab("view-match", matchTabBtn);

  if (window.audioSynth) window.audioSynth.playSuccess();
  if (window.haptics) window.haptics.success();
}

/* ==========================================================
   9. KICKR SOCIAL FEED GENERATOR
   ========================================================== */
function renderKickrFeed() {
  const container = document.getElementById("kickr-feed-list");
  container.innerHTML = `
    <div class="kickr-post">
      <div class="post-author-row">
        <span class="author-avatar">📰</span>
        <div class="author-info">
          <span class="author-name">Mehmet Demirkol</span>
          <span class="author-handle">@demirkolhaber • 10dk</span>
        </div>
      </div>
      <div class="post-content">
        Kadıköy SK'nın 10 numarası bu ligin standartlarının çok üstünde bir falso tekniğine sahip. Bu çocuk seneye Avrupa'ya gider.
      </div>
      <div class="post-meta-row">
        <span>💬 142</span>
        <span>🔄 890</span>
        <span>❤️ 5.4K</span>
      </div>
    </div>

    <div class="kickr-post">
      <div class="post-author-row">
        <span class="author-avatar">🔥</span>
        <div class="author-info">
          <span class="author-name">Kadıköy Tribünü</span>
          <span class="author-handle">@KDK_1907 • 25dk</span>
        </div>
      </div>
      <div class="post-content">
        Formayı Burak Yılmaz'dan çatır çatır aldı! Sahada basmadık yer bırakmıyor, helal olsun sana aslan parçası!
      </div>
      <div class="post-meta-row">
        <span>💬 88</span>
        <span>🔄 412</span>
        <span>❤️ 3.1K</span>
      </div>
    </div>
  `;
}

function addKickrPost(name, handle, text) {
  const container = document.getElementById("kickr-feed-list");
  const postEl = document.createElement("div");
  postEl.className = "kickr-post";
  postEl.innerHTML = `
    <div class="post-author-row">
      <span class="author-avatar">⚡</span>
      <div class="author-info">
        <span class="author-name">${name}</span>
        <span class="author-handle">${handle} • Az önce</span>
      </div>
    </div>
    <div class="post-content">${text}</div>
    <div class="post-meta-row">
      <span>💬 24</span>
      <span>🔄 185</span>
      <span>❤️ 1.2K</span>
    </div>
  `;
  container.prepend(postEl);
}

function spawnConfetti() {
  for (let i = 0; i < 40; i++) {
    particles.push({
      x: 195, y: 70,
      r: Math.random() * 4 + 2,
      vx: (Math.random() - 0.5) * 7,
      vy: (Math.random() - 0.5) * 7 - 2,
      alpha: 1.0
    });
  }
}
