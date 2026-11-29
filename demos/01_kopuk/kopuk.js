/**
 * ==========================================================
 * KOPUK (LexiLoop) - Full Triple Package Engine (Polished)
 * Floating Word Popover & High-Responsiveness Syllable Placement
 * ==========================================================
 */

const haptics = window.haptics || (window.parent && window.parent.haptics) || {
  light: () => {},
  medium: () => {},
  heavy: () => {},
  error: () => {},
  success: () => {},
  triggerScreenShake: () => {}
};

// TDK Sözlük Veritabanı
const TDK_DICT = {
  "EKRAN": { type: "İsim", meaning: "Üzerinde ışık veya görüntü beliren düzlem; monitör.", example: "Telefon ekranına saatlerce baktı." },
  "ANKET": { type: "İsim", meaning: "Belli bir konuda kamuoyunun düşüncesini öğrenmek için hazırlanan soru cetveli.", example: "Araştırma şirketi sokakta anket yapıyordu." },
  "ETKEN": { type: "İsim / Sıfat", meaning: "Belirli bir sonucu doğuran sebep, faktör, amil.", example: "Başarıda en büyük etken disiplinli çalışmaktır." },
  "ENFES": { type: "Sıfat", meaning: "Pek güzel, çok tatlı, nefis.", example: "Akşam yemeğinde enfes bir çorba içtik." },
  "ESNEK": { type: "Sıfat", meaning: "Büküldükten sonra eski biçimine dönebilen; değişken durumlara uyum sağlayan.", example: "Esnek çalışma saatleri verimi artırdı." },
  "LİMON": { type: "İsim", meaning: "Ilıman bölgelerde yetişen sarı renkli, ekşi meyve.", example: "Çayına bir dilim limon attı." },
  "ORTAM": { type: "İsim", meaning: "Bir kimsenin veya nesnenin içinde bulunduğu çevre, atmosfer.", example: "Çalışma ortamı son derece ferahtı." },
  "AMASYA": { type: "Özel İsim", meaning: "Karadeniz Bölgesi'nde tarihi ve elmalarıyla ünlü bir ilimiz.", example: "Amasya elması pazarda hemen tükendi." },
  "YALAN": { type: "İsim", meaning: "Gerçeğe aykırı olarak söylenen söz; asılsız şey.", example: "Söylediği yalan kısa sürede ortaya çıktı." },
  "ANCAK": { type: "Zarf / Bağlaç", meaning: "Yalnızca, sadece; fakat, lakin.", example: "Trene ancak son dakikada yetişebildi." },
  "AKKOR": { type: "Sıfat", meaning: "Işık saçacak kadar beyazlaşmış olan kızgın madde.", example: "Demir ocakta akkor haline gelmişti." },
  "ÇORBA": { type: "İsim", meaning: "Tahıl, sebze veya etle pişirilen sıcak sulu yemek.", example: "Soğuk günde sıcak çorba içti." },
  "BALIK": { type: "İsim", meaning: "Suda yaşayan, solungaçla nefes alan omurgalı hayvan.", example: "Boğazda balık tutan insanları seyretti." },
  "İKRAM": { type: "İsim", meaning: "Konuğa sunulan yiyecek veya içecek; ağırlama.", example: "Misafirlere kahve ve lokum ikram edildi." },
  "AMBAR": { type: "İsim", meaning: "Tahıl veya çeşitli eşyaların saklandığı büyük depo.", example: "Köyün buğday ambarı dolup taşmıştı." },
  "ARABA": { type: "İsim", meaning: "Tekerlekler üzerinde hareket eden insan veya yük taşıtı.", example: "Klasik arabasıyla tura çıktı." },
  "GÜNEŞ": { type: "İsim", meaning: "Dünya'ya ışık ve ısı veren merkez gök cismi.", example: "Sabah güneşi odayı aydınlattı." },
  "AKREP": { type: "İsim", meaning: "Kuyruğunda zehirli iğnesi olan eklem bacaklı; saat yelkovanının eşi.", example: "Saat beşi gösterirken akrep kımıldamıyordu." },
  "EPİK": { type: "Sıfat", meaning: "Destansı, kahramanlık konusunu işleyen edebi eser.", example: "Film epik bir sahneyle açıldı." }
};

// Seviye Veritabanı (Zorluk Kademeleri)
const LEVELS = [
  {
    id: 1,
    title: "GÜNLÜK BULMACA #42",
    theme: "MODERN TASARIM",
    themeIcon: "🎨",
    difficulty: "Standart (5'li)",
    words: [
      { text: "EKRAN", isBroken: false },
      { text: "ANKET", isBroken: true, prefix: "ANK", missing: "ET" },
      { text: "ETKEN", isBroken: false },
      { text: "ENFES", isBroken: false },
      { text: "ESNEK", isBroken: false }
    ],
    intruders: [{ text: "LİMON", insertAfterIndex: 2 }],
    syllableOptions: ["ET", "İK", "AL"]
  },
  {
    id: 2,
    title: "GÜNLÜK BULMACA #43",
    theme: "ŞEHİR & İLETİŞİM",
    themeIcon: "🏙️",
    difficulty: "Standart (5'li)",
    words: [
      { text: "ORTAM", isBroken: false },
      { text: "AMASYA", isBroken: false },
      { text: "YALAN", isBroken: false },
      { text: "ANCAK", isBroken: false },
      { text: "AKKOR", isBroken: true, prefix: "AKK", missing: "OR" }
    ],
    intruders: [{ text: "ÇORBA", insertAfterIndex: 1 }],
    syllableOptions: ["OR", "UT", "EM"]
  },
  {
    id: 3,
    title: "KOLAY ALIŞTIRMA",
    theme: "LİMAN SEVKİYATI",
    themeIcon: "⚓",
    difficulty: "Kolay (4'lü)",
    words: [
      { text: "BALIK", isBroken: false },
      { text: "İKRAM", isBroken: false },
      { text: "AMBAR", isBroken: true, prefix: "AMB", missing: "AR" },
      { text: "ARABA", isBroken: false }
    ],
    intruders: [{ text: "GÜNEŞ", insertAfterIndex: 0 }],
    syllableOptions: ["AR", "AY", "EL"]
  },
  {
    id: 4,
    title: "USTA MEYDAN OKUMASI",
    theme: "EDEBİYAT & DOĞA",
    themeIcon: "🦂",
    difficulty: "Usta (6'lı)",
    words: [
      { text: "İKRAM", isBroken: false },
      { text: "AMASYA", isBroken: true, prefix: "AMAS", missing: "YA" },
      { text: "YALAN", isBroken: false },
      { text: "ANCAK", isBroken: false },
      { text: "AKREP", isBroken: true, prefix: "AKR", missing: "EP" },
      { text: "EPİK", isBroken: false }
    ],
    intruders: [{ text: "ÇORBA", insertAfterIndex: 2 }],
    syllableOptions: ["YA", "EP", "İZ", "UL"]
  }
];

class KopukEngine {
  constructor() {
    this.currentLevelIndex = 0;
    this.gameMode = "daily";
    this.streak = 3;
    this.ringRadius = 120;

    // Blitz Mode State
    this.blitzTimer = 60;
    this.blitzInterval = null;
    this.blitzScore = 0;

    // State
    this.activeNodes = [];
    this.intrudersFlung = 0;
    this.requiredIntruders = 1;
    this.slotsFilled = 0;
    this.requiredSlots = 1;
    this.isLocked = false;
    this.hintsUsed = 0;

    // Canvas FX
    this.canvas = document.getElementById("fx-canvas");
    this.ctx = this.canvas.getContext("2d");
    this.particles = [];
    this.shockwaves = [];
    this.setupCanvas();

    // DOM References
    this.arenaEl = document.getElementById("arena-wrapper");
    this.nodesContainer = document.getElementById("nodes-container");
    this.svgCords = document.getElementById("elastic-cords");
    this.themeEmblem = document.getElementById("center-emblem");
    this.syllableContainer = document.getElementById("syllable-container");
    this.statusPill = document.getElementById("status-text");
    this.modalEl = document.getElementById("completion-modal");
    this.popoverEl = document.getElementById("word-popover");

    this.bindGlobalEvents();
    this.bindModeButtons();
    this.initLevel();
    this.startFXLoop();
  }

  setupCanvas() {
    const resize = () => {
      const rect = this.arenaEl.getBoundingClientRect();
      this.canvas.width = rect.width;
      this.canvas.height = rect.height;
    };
    window.addEventListener("resize", resize);
    setTimeout(resize, 50);
  }

  bindGlobalEvents() {
    // Click outside to dismiss word popover
    document.addEventListener("pointerdown", (e) => {
      if (this.popoverEl && this.popoverEl.classList.contains("visible")) {
        if (!this.popoverEl.contains(e.target) && !e.target.closest(".word-node")) {
          this.closePopover();
        }
      }
    });
  }

  bindModeButtons() {
    document.querySelectorAll(".mode-tab").forEach(tab => {
      tab.addEventListener("click", () => {
        document.querySelectorAll(".mode-tab").forEach(t => t.classList.remove("active"));
        tab.classList.add("active");
        this.switchMode(tab.dataset.mode);
      });
    });
  }

  switchMode(mode) {
    this.gameMode = mode;
    audio.playClick();
    haptics.light();

    const blitzBar = document.getElementById("blitz-bar");
    if (mode === "blitz") {
      blitzBar.classList.add("active");
      this.startBlitz();
    } else {
      blitzBar.classList.remove("active");
      this.stopBlitz();
      if (mode === "daily") {
        this.currentLevelIndex = 0;
      } else if (mode === "endless") {
        this.currentLevelIndex = Math.floor(Math.random() * LEVELS.length);
      }
      this.initLevel();
    }
  }

  startBlitz() {
    this.blitzTimer = 60;
    this.blitzScore = 0;
    this.updateBlitzUI();
    clearInterval(this.blitzInterval);

    this.blitzInterval = setInterval(() => {
      this.blitzTimer -= 0.1;
      this.updateBlitzUI();
      if (this.blitzTimer <= 0) {
        this.endBlitz();
      }
    }, 100);

    this.currentLevelIndex = Math.floor(Math.random() * LEVELS.length);
    this.initLevel();
  }

  updateBlitzUI() {
    const fill = document.getElementById("blitz-timer-fill");
    const label = document.getElementById("blitz-time-text");
    const scoreLabel = document.getElementById("blitz-score-text");
    if (fill) fill.style.width = `${Math.max(0, (this.blitzTimer / 60) * 100)}%`;
    if (label) label.innerText = `${Math.max(0, Math.ceil(this.blitzTimer))}s`;
    if (scoreLabel) scoreLabel.innerText = `Puan: ${this.blitzScore}`;
  }

  stopBlitz() {
    clearInterval(this.blitzInterval);
    this.blitzInterval = null;
  }

  endBlitz() {
    this.stopBlitz();
    audio.playLock();
    haptics.heavy();
    alert(`⚡ 60s YARIŞ BİTTİ!\nToplam Skor: ${this.blitzScore} Puan!\nHarika performans!`);
    this.switchMode("daily");
    document.querySelector('[data-mode="daily"]').classList.add("active");
  }

  get currentLevel() {
    return LEVELS[this.currentLevelIndex % LEVELS.length];
  }

  initLevel() {
    this.intrudersFlung = 0;
    this.slotsFilled = 0;
    this.isLocked = false;
    this.hintsUsed = 0;
    this.activeNodes = [];

    // Clear UI
    this.nodesContainer.innerHTML = "";
    this.svgCords.innerHTML = "";
    this.syllableContainer.innerHTML = "";
    this.modalEl.classList.remove("active");
    this.themeEmblem.classList.remove("active");
    this.closePopover();

    const lvl = this.currentLevel;
    this.requiredIntruders = lvl.intruders.length;
    this.requiredSlots = lvl.words.filter(w => w.isBroken).length;

    document.getElementById("puzzle-title").innerText = lvl.title;
    document.getElementById("emblem-theme").innerText = lvl.theme;
    document.getElementById("emblem-icon").innerText = lvl.themeIcon;
    this.updateStatus(`Kural: <b>Son 2 harf = ilk 2 harf</b>. (${lvl.difficulty})`);

    // Interleave words & intruders
    const items = [...lvl.words];
    lvl.intruders.forEach(intr => {
      items.splice(intr.insertAfterIndex + 1, 0, {
        text: intr.text,
        isIntruder: true
      });
    });

    const total = items.length;
    items.forEach((item, index) => {
      const angle = (index / total) * 2 * Math.PI - Math.PI / 2;
      const targetX = Math.cos(angle) * this.ringRadius;
      const targetY = Math.sin(angle) * this.ringRadius;

      const el = document.createElement("div");
      el.className = "word-node";

      if (item.isBroken) {
        el.classList.add("broken-word");
        el.innerHTML = `<span>${item.prefix}</span><span class="missing-slot" data-missing="${item.missing}">?</span>`;
      } else {
        let charsHtml = "";
        for (let char of item.text) {
          charsHtml += `<span class="char-span">${char}</span>`;
        }
        el.innerHTML = charsHtml;
      }

      this.nodesContainer.appendChild(el);

      const nodeObj = {
        item: item,
        el: el,
        x: targetX,
        y: targetY,
        baseX: targetX,
        baseY: targetY,
        vx: 0,
        vy: 0,
        isDragging: false
      };

      this.activeNodes.push(nodeObj);
      this.setupNodeInteraction(nodeObj);
    });

    this.buildSyllables();
    this.updatePositions();
    this.renderCords();
  }

  updateStatus(html) {
    this.statusPill.innerHTML = html;
  }

  updatePositions() {
    const arenaRect = this.arenaEl.getBoundingClientRect();
    const cx = arenaRect.width / 2;
    const cy = arenaRect.height / 2;

    this.activeNodes.forEach(node => {
      if (!node.flung) {
        node.el.style.left = `${cx + node.x}px`;
        node.el.style.top = `${cy + node.y}px`;
      }
    });
  }

  renderCords() {
    const arenaRect = this.arenaEl.getBoundingClientRect();
    const cx = arenaRect.width / 2;
    const cy = arenaRect.height / 2;
    const nodes = this.activeNodes.filter(n => !n.flung);

    let html = "";
    if (nodes.length > 1) {
      for (let i = 0; i < nodes.length; i++) {
        const p1 = nodes[i];
        const p2 = nodes[(i + 1) % nodes.length];

        const x1 = cx + p1.x;
        const y1 = cy + p1.y;
        const x2 = cx + p2.x;
        const y2 = cy + p2.y;

        const mx = (x1 + x2) / 2;
        const my = (y1 + y2) / 2;
        const sag = 0.15;
        const qx = mx + (cx - mx) * sag;
        const qy = my + (cy - my) * sag;

        const isStretched = p1.isDragging || p2.isDragging;
        const isHinted = p1.hintGlow || p2.hintGlow;
        const cordClass = `elastic-cord ${isStretched ? 'stretched' : ''} ${isHinted ? 'hint-glow' : ''} ${this.isLocked ? 'locked' : ''}`;

        html += `<path class="${cordClass}" d="M ${x1} ${y1} Q ${qx} ${qy} ${x2} ${y2}" />`;
      }
    }
    this.svgCords.innerHTML = html;
  }

  setupNodeInteraction(node) {
    let startPointerX = 0, startPointerY = 0;
    let initialX = 0, initialY = 0;
    let startTime = 0;
    let lastTime = 0, lastX = 0, lastY = 0;

    const onPointerDown = (e) => {
      if (this.isLocked || node.flung) return;
      // If clicking inside a slot, don't drag node
      if (e.target.closest(".missing-slot")) return;

      node.isDragging = true;
      node.el.classList.add("dragging");
      node.el.setPointerCapture(e.pointerId);

      startPointerX = e.clientX;
      startPointerY = e.clientY;
      initialX = node.x;
      initialY = node.y;
      startTime = performance.now();
      lastX = e.clientX;
      lastY = e.clientY;
      lastTime = performance.now();

      audio.playClick();
      audio.startTension();
      haptics.light();
    };

    const onPointerMove = (e) => {
      if (!node.isDragging) return;
      const dx = e.clientX - startPointerX;
      const dy = e.clientY - startPointerY;

      node.x = initialX + dx;
      node.y = initialY + dy;

      const now = performance.now();
      const dt = Math.max(1, now - lastTime);
      node.vx = (e.clientX - lastX) / dt;
      node.vy = (e.clientY - lastY) / dt;
      lastX = e.clientX;
      lastY = e.clientY;
      lastTime = now;

      const distFromBase = Math.hypot(dx, dy);
      audio.updateTension(distFromBase / 150);

      this.updatePositions();
      this.renderCords();
    };

    const onPointerUp = (e) => {
      if (!node.isDragging) return;
      node.isDragging = false;
      node.el.classList.remove("dragging");
      try { node.el.releasePointerCapture(e.pointerId); } catch(err){}
      audio.stopTension();

      const totalDist = Math.hypot(e.clientX - startPointerX, e.clientY - startPointerY);
      const duration = performance.now() - startTime;

      // If clicked/tapped without significant drag (<15px and <350ms): SHOW DEFINITION POPOVER!
      if (totalDist < 15 && duration < 350) {
        this.showWordPopover(node.item.text, node.el);
        this.springBack(node);
        return;
      }

      const distFromCenter = Math.hypot(node.x, node.y);
      const speed = Math.hypot(node.vx, node.vy);

      if (node.item.isIntruder && (distFromCenter > this.ringRadius + 50 || speed > 0.55)) {
        this.flingIntruder(node);
      } else {
        this.springBack(node);
      }
    };

    node.el.addEventListener("pointerdown", onPointerDown);
    node.el.addEventListener("pointermove", onPointerMove);
    node.el.addEventListener("pointerup", onPointerUp);
    node.el.addEventListener("pointercancel", onPointerUp);
  }

  springBack(node) {
    const startX = node.x;
    const startY = node.y;
    const targetX = node.baseX;
    const targetY = node.baseY;
    const startTime = performance.now();
    const duration = 260;

    audio.playBoing();
    haptics.light();

    const animate = (now) => {
      const elapsed = now - startTime;
      const t = Math.min(1, elapsed / duration);
      const ease = 1 - Math.pow(1 - t, 3) * Math.cos(t * Math.PI * 1.5);

      node.x = startX + (targetX - startX) * ease;
      node.y = startY + (targetY - startY) * ease;
      this.updatePositions();
      this.renderCords();

      if (t < 1) {
        requestAnimationFrame(animate);
      } else {
        node.x = targetX;
        node.y = targetY;
        this.updatePositions();
        this.renderCords();
      }
    };
    requestAnimationFrame(animate);
  }

  flingIntruder(node) {
    this.intrudersFlung++;
    node.flung = true;

    audio.playShockwave();
    haptics.heavy();

    const arenaRect = this.arenaEl.getBoundingClientRect();
    const cx = arenaRect.width / 2;
    const cy = arenaRect.height / 2;
    this.createShockwave(cx + node.x, cy + node.y, "#f43f5e");
    this.createFlingParticles(cx + node.x, cy + node.y, node.vx * 15, node.vy * 15, "#f43f5e");

    const angle = Math.atan2(node.y, node.x);
    const tx = Math.cos(angle) * 550;
    const ty = Math.sin(angle) * 550;

    node.el.style.transition = "transform 0.55s cubic-bezier(0.1, 0.9, 0.2, 1), opacity 0.45s ease";
    node.el.style.transform = `translate(calc(-50% + ${tx}px), calc(-50% + ${ty}px)) rotate(50deg) scale(0.15)`;
    node.el.style.opacity = "0";

    setTimeout(() => {
      node.el.remove();
      this.activeNodes = this.activeNodes.filter(n => n !== node);
      this.rebalanceRing();
      this.updateStatus("Yabancı kelime atıldı! Şimdi <b>heceye tıkla veya sürükle</b>.");
      this.checkCompletion();
    }, 320);
  }

  rebalanceRing() {
    const total = this.activeNodes.length;
    const startTime = performance.now();
    const duration = 380;

    const starts = this.activeNodes.map(n => ({ x: n.x, y: n.y }));
    const targets = this.activeNodes.map((n, i) => {
      const angle = (i / total) * 2 * Math.PI - Math.PI / 2;
      const bx = Math.cos(angle) * this.ringRadius;
      const by = Math.sin(angle) * this.ringRadius;
      n.baseX = bx;
      n.baseY = by;
      return { x: bx, y: by };
    });

    audio.playPentatonic(1);

    const animate = (now) => {
      const elapsed = now - startTime;
      const t = Math.min(1, elapsed / duration);
      const ease = 1 - Math.pow(1 - t, 3);

      this.activeNodes.forEach((node, i) => {
        node.x = starts[i].x + (targets[i].x - starts[i].x) * ease;
        node.y = starts[i].y + (targets[i].y - starts[i].y) * ease;
      });

      this.updatePositions();
      this.renderCords();

      if (t < 1) {
        requestAnimationFrame(animate);
      }
    };
    requestAnimationFrame(animate);
  }

  // Syllables Dock - 100% Reliable Tap & Drag
  buildSyllables() {
    const lvl = this.currentLevel;
    lvl.syllableOptions.forEach(syl => {
      const tile = document.createElement("div");
      tile.className = "syllable-tile";
      tile.innerText = syl;
      tile.dataset.syllable = syl;

      this.setupSyllableInteraction(tile, syl);
      this.syllableContainer.appendChild(tile);
    });
  }

  setupSyllableInteraction(tile, syl) {
    let startX = 0, startY = 0;
    let startTime = 0;
    let isDragging = false;

    const onPointerDown = (e) => {
      if (this.isLocked || tile.classList.contains("used")) return;
      isDragging = true;
      startX = e.clientX;
      startY = e.clientY;
      startTime = performance.now();

      tile.classList.add("dragging");
      tile.setPointerCapture(e.pointerId);
      audio.playClick();
      haptics.light();
    };

    const onPointerMove = (e) => {
      if (!isDragging) return;
      const dx = e.clientX - startX;
      const dy = e.clientY - startY;
      tile.style.transform = `translate(${dx}px, ${dy}px) scale(1.15)`;

      // Proximity highlight for all unfilled slots
      document.querySelectorAll(".missing-slot:not(.filled)").forEach(slot => {
        const rect = slot.getBoundingClientRect();
        const dist = Math.hypot(e.clientX - (rect.left + rect.width / 2),
                                e.clientY - (rect.top + rect.height / 2));
        if (dist < 85) {
          slot.classList.add("drop-hover");
        } else {
          slot.classList.remove("drop-hover");
        }
      });
    };

    const onPointerUp = (e) => {
      if (!isDragging) return;
      isDragging = false;
      tile.classList.remove("dragging");
      try { tile.releasePointerCapture(e.pointerId); } catch(err){}

      const duration = performance.now() - startTime;
      const totalDist = Math.hypot(e.clientX - startX, e.clientY - startY);

      let targetSlot = null;
      document.querySelectorAll(".missing-slot:not(.filled)").forEach(slot => {
        slot.classList.remove("drop-hover");
        const rect = slot.getBoundingClientRect();
        const dist = Math.hypot(e.clientX - (rect.left + rect.width / 2),
                                e.clientY - (rect.top + rect.height / 2));
        if (dist < 90) {
          targetSlot = slot;
        }
      });

      // A) Dropped onto or near a slot
      if (targetSlot) {
        this.attemptPlaceSyllable(syl, tile, targetSlot);
      } 
      // B) Quick Tap (<25px move or <350ms): Auto place into first matching or open slot!
      else if (totalDist < 25 || duration < 350) {
        this.autoPlaceSyllable(syl, tile);
      } 
      // C) Dragged and released in empty space: return to dock
      else {
        tile.style.transition = "transform 0.25s ease";
        tile.style.transform = "translate(0, 0)";
        setTimeout(() => tile.style.transition = "", 260);
      }
    };

    tile.addEventListener("pointerdown", onPointerDown);
    tile.addEventListener("pointermove", onPointerMove);
    tile.addEventListener("pointerup", onPointerUp);
    tile.addEventListener("pointercancel", onPointerUp);

    // Direct click fallback
    tile.addEventListener("click", () => {
      if (!tile.classList.contains("used") && !this.isLocked) {
        this.autoPlaceSyllable(syl, tile);
      }
    });
  }

  autoPlaceSyllable(syl, tile) {
    const openSlots = Array.from(document.querySelectorAll(".missing-slot:not(.filled)"));
    if (openSlots.length === 0) return;

    // Prefer slot that matches this syllable, else first open slot
    const matchingSlot = openSlots.find(s => s.dataset.missing === syl);
    const targetSlot = matchingSlot || openSlots[0];

    this.attemptPlaceSyllable(syl, tile, targetSlot);
  }

  attemptPlaceSyllable(syl, tile, slot) {
    const expected = slot.dataset.missing;
    if (syl === expected) {
      slot.innerText = syl;
      slot.classList.add("filled");
      tile.classList.add("used");
      tile.style.transform = "scale(0.85)";

      this.slotsFilled++;
      audio.playPentatonic(3);
      haptics.medium();

      const rect = slot.getBoundingClientRect();
      const arenaRect = this.arenaEl.getBoundingClientRect();
      this.createFlingParticles(rect.left - arenaRect.left + 15, rect.top - arenaRect.top + 10, 0, -2, "#10b981");

      this.checkCompletion();
    } else {
      audio.playPop(180);
      haptics.error();
      slot.style.borderColor = "var(--accent-rose)";
      slot.style.color = "var(--accent-rose)";
      slot.innerText = syl;

      tile.style.transition = "transform 0.25s ease";
      tile.style.transform = "translate(0, 0)";

      setTimeout(() => {
        slot.innerText = "?";
        slot.style.borderColor = "";
        slot.style.color = "";
        tile.style.transition = "";
      }, 500);
    }
  }

  checkCompletion() {
    if (this.intrudersFlung >= this.requiredIntruders && this.slotsFilled >= this.requiredSlots && !this.isLocked) {
      this.triggerClampLockSequence();
    }
  }

  // Climax
  triggerClampLockSequence() {
    this.isLocked = true;
    this.updateStatus("✨ <b>KOPUK ZİNCİR BAĞLANDI!</b>");

    audio.playLock();
    haptics.heavy();
    haptics.triggerScreenShake(document.body);

    const arenaRect = this.arenaEl.getBoundingClientRect();
    const cx = arenaRect.width / 2;
    const cy = arenaRect.height / 2;
    this.createShockwave(cx, cy, "#fbbf24");
    this.createLockConfetti(cx, cy);

    this.renderCords();

    // Cascade gold shine
    this.activeNodes.forEach((node, nodeIdx) => {
      setTimeout(() => {
        node.el.classList.add("locked");
        audio.playPentatonic(nodeIdx, 4);

        const chars = node.el.querySelectorAll(".char-span");
        chars.forEach((c, ci) => {
          setTimeout(() => {
            c.classList.add("cascade-gold");
            audio.playStaccatoClick(600 + ci * 60);
          }, ci * 45);
        });
      }, nodeIdx * 160);
    });

    setTimeout(() => {
      this.themeEmblem.classList.add("active");
      audio.playSuccess();
      haptics.success();
    }, 600);

    if (this.gameMode === "blitz") {
      this.blitzScore += 500;
      this.blitzTimer = Math.min(60, this.blitzTimer + 15);
      this.updateBlitzUI();
      setTimeout(() => {
        this.currentLevelIndex++;
        this.initLevel();
      }, 1400);
      return;
    }

    setTimeout(() => {
      document.getElementById("modal-theme-banner").innerText = `TEMA: ${this.currentLevel.theme}`;
      this.modalEl.classList.add("active");
    }, 1400);
  }

  // 💡 Hint System
  triggerHint() {
    if (this.isLocked) return;
    this.hintsUsed++;
    audio.playPentatonic(2);
    haptics.medium();

    const intruderNode = this.activeNodes.find(n => n.item.isIntruder && !n.flung);
    if (intruderNode) {
      intruderNode.hintGlow = true;
      intruderNode.el.style.borderColor = "var(--accent-rose)";
      this.renderCords();
      this.updateStatus("💡 İpucu: Kurala uymayan <b>yabancı kelime</b> kırmızıyla parlıyor!");

      setTimeout(() => {
        intruderNode.hintGlow = false;
        intruderNode.el.style.borderColor = "";
        this.renderCords();
      }, 2500);
    } else {
      const openSlot = document.querySelector(".missing-slot:not(.filled)");
      if (openSlot) {
        openSlot.classList.add("drop-hover");
        this.updateStatus("💡 İpucu: Eksik heceyi yuvaya oturt!");
        setTimeout(() => openSlot.classList.remove("drop-hover"), 2000);
      }
    }
  }

  // FLOATING WORD POPOVER (Kelimelerin Yanında / Üstünde Açılan Kart)
  showWordPopover(wordText, targetEl) {
    const data = TDK_DICT[wordText] || {
      type: "Kelime",
      meaning: "Bu kelime zincirin tamamlayıcı bir parçasıdır.",
      example: "Kopuk kelime zincirinde yer alıyor."
    };

    document.getElementById("popover-word").innerText = wordText;
    document.getElementById("popover-type").innerText = data.type;
    document.getElementById("popover-meaning").innerText = data.meaning;
    document.getElementById("popover-example").innerText = `Örnek: "${data.example}"`;

    const arenaRect = this.arenaEl.getBoundingClientRect();
    const wordRect = targetEl.getBoundingClientRect();

    // Position relative to the arena
    const left = (wordRect.left - arenaRect.left) + (wordRect.width / 2);
    const top = wordRect.top - arenaRect.top;

    this.popoverEl.style.left = `${left}px`;

    // If word is in top half, show below it; otherwise show above it
    if (top < arenaRect.height * 0.45) {
      this.popoverEl.style.top = `${top + wordRect.height + 8}px`;
      this.popoverEl.classList.add("arrow-top");
      this.popoverEl.classList.remove("visible");
      void this.popoverEl.offsetWidth;
      this.popoverEl.classList.add("visible");
    } else {
      this.popoverEl.style.top = `${top - 8}px`;
      this.popoverEl.classList.remove("arrow-top");
      this.popoverEl.classList.remove("visible");
      void this.popoverEl.offsetWidth;
      this.popoverEl.classList.add("visible");
    }

    audio.playClick();
  }

  closePopover() {
    if (this.popoverEl) {
      this.popoverEl.classList.remove("visible");
    }
  }

  // Canvas FX
  createShockwave(x, y, color) {
    this.shockwaves.push({ x, y, r: 10, maxR: 160, alpha: 1, color });
  }

  createFlingParticles(x, y, vx, vy, color) {
    for (let i = 0; i < 22; i++) {
      const angle = Math.random() * Math.PI * 2;
      const speed = Math.random() * 4 + 2;
      this.particles.push({
        x, y,
        vx: Math.cos(angle) * speed + vx * 0.2,
        vy: Math.sin(angle) * speed + vy * 0.2,
        r: Math.random() * 3 + 2,
        alpha: 1,
        color
      });
    }
  }

  createLockConfetti(x, y) {
    for (let i = 0; i < 35; i++) {
      const angle = Math.random() * Math.PI * 2;
      const speed = Math.random() * 5 + 3;
      this.particles.push({
        x, y,
        vx: Math.cos(angle) * speed,
        vy: Math.sin(angle) * speed - 2,
        r: Math.random() * 4 + 2,
        alpha: 1,
        color: Math.random() > 0.5 ? "#fbbf24" : "#10b981"
      });
    }
  }

  startFXLoop() {
    const loop = () => {
      this.ctx.clearRect(0, 0, this.canvas.width, this.canvas.height);

      for (let i = this.shockwaves.length - 1; i >= 0; i--) {
        const s = this.shockwaves[i];
        s.r += (s.maxR - s.r) * 0.12;
        s.alpha *= 0.92;

        this.ctx.beginPath();
        this.ctx.arc(s.x, s.y, s.r, 0, Math.PI * 2);
        this.ctx.strokeStyle = s.color;
        this.ctx.lineWidth = 3 * s.alpha;
        this.ctx.globalAlpha = s.alpha;
        this.ctx.stroke();

        if (s.alpha < 0.05) this.shockwaves.splice(i, 1);
      }

      for (let i = this.particles.length - 1; i >= 0; i--) {
        const p = this.particles[i];
        p.x += p.vx;
        p.y += p.vy;
        p.vy += 0.15;
        p.alpha *= 0.94;

        this.ctx.beginPath();
        this.ctx.arc(p.x, p.y, p.r, 0, Math.PI * 2);
        this.ctx.fillStyle = p.color;
        this.ctx.globalAlpha = p.alpha;
        this.ctx.fill();

        if (p.alpha < 0.05) this.particles.splice(i, 1);
      }

      this.ctx.globalAlpha = 1;
      requestAnimationFrame(loop);
    };
    requestAnimationFrame(loop);
  }

  nextLevel() {
    this.currentLevelIndex = (this.currentLevelIndex + 1) % LEVELS.length;
    this.streak++;
    document.getElementById("streak-count").innerText = `${this.streak} Gün`;
    this.initLevel();
  }
}

window.addEventListener("DOMContentLoaded", () => {
  window.kopukEngine = new KopukEngine();
});
