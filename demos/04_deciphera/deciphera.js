/**
 * ==============================================================
 * ÇARKIŞİFRE TV: TELEVİZYON STÜDYOSU MOTORU
 * 3 Yarışmacı Podyumu, İkonik Şehir Kodları, Gerçek Kasa & İflas,
 * Dönen Çark Fiziği, Yapay Zeka Rakipler ve Büyük Final Etabı
 * ==============================================================
 */

// Haptics safe fallback
const haptics = window.haptics || (window.parent && window.parent.haptics) || {
  light: () => {},
  medium: () => {},
  heavy: () => {},
  error: () => {},
  success: () => {},
  triggerScreenShake: () => {}
};

// Turkish Alphabet & Vowels
const VOWELS = ['A', 'E', 'I', 'İ', 'O', 'Ö', 'U', 'Ü'];
const CONSONANTS = [
  'B', 'C', 'Ç', 'D', 'F', 'G', 'Ğ', 'H', 'J', 'K', 'L', 'M',
  'N', 'P', 'R', 'S', 'Ş', 'T', 'V', 'Y', 'Z'
];
const ALL_LETTERS = [...CONSONANTS, ...VOWELS];

// Nostalgic Turkish TV City Letter Codes (İkonik Şehir Anonsları)
const CITY_CODES = {
  'A': 'Adana', 'B': 'Bursa', 'C': 'Ceyhan', 'Ç': 'Çanakkale',
  'D': 'Denizli', 'E': 'Edirne', 'F': 'Fatsa', 'G': 'Giresun',
  'Ğ': 'Yumuşak G', 'H': 'Hatay', 'I': 'Isparta', 'İ': 'İstanbul',
  'J': 'Jandarma', 'K': 'Kastamonu', 'L': 'Lüleburgaz', 'M': 'Manisa',
  'N': 'Niğde', 'O': 'Ordu', 'Ö': 'Ödemiş', 'P': 'Polatlı',
  'R': 'Rize', 'S': 'Sivas', 'Ş': 'Şanlıurfa', 'T': 'Trabzon',
  'U': 'Uşak', 'Ü': 'Ünye', 'V': 'Van', 'Y': 'Yozgat', 'Z': 'Zonguldak'
};

// 14 Segments (Televizyon Şovu Dilimleri)
const WHEEL_SEGMENTS = [
  { label: '500', type: 'score', val: 500, color: '#10b981', textColor: '#ffffff' },
  { label: '250', type: 'score', val: 250, color: '#06b6d4', textColor: '#ffffff' },
  { label: 'İFLAS', type: 'bankrupt', val: 0, color: '#0f172a', textColor: '#ef4444' },
  { label: '750', type: 'score', val: 750, color: '#8b5cf6', textColor: '#ffffff' },
  { label: '100', type: 'score', val: 100, color: '#3b82f6', textColor: '#ffffff' },
  { label: 'PAS', type: 'pass', val: 0, color: '#ea580c', textColor: '#ffffff' },
  { label: '1000', type: 'score', val: 1000, color: '#f59e0b', textColor: '#0f172a' },
  { label: '300', type: 'score', val: 300, color: '#ec4899', textColor: '#ffffff' },
  { label: '2X', type: 'double', val: 0, color: '#d946ef', textColor: '#ffffff' },
  { label: '150', type: 'score', val: 150, color: '#14b8a6', textColor: '#ffffff' },
  { label: '🎁 JOKER', type: 'joker', val: 0, color: '#eab308', textColor: '#0f172a' },
  { label: '400', type: 'score', val: 400, color: '#6366f1', textColor: '#ffffff' },
  { label: '2500', type: 'score', val: 2500, color: '#059669', textColor: '#ffffff' },
  { label: '200', type: 'score', val: 200, color: '#f97316', textColor: '#ffffff' }
];

// Rich Turkish Puzzle Database with Deep Hints
const PUZZLE_DATABASE = [
  {
    id: 42,
    category: "Günün Özel Çarkıfeleği",
    phrase: "TATLI DİL YILANI DELİĞİNDEN ÇIKARIR",
    hint: "Güler yüzün, tatlı dilin ve uzlaşmacı konuşmanın en sert, öfkeli düşmanları dahi ikna edip dize getireceğini anlatan asırlık bir atasözü."
  },
  {
    id: 43,
    category: "Atasözü & Deyim",
    phrase: "DAMLAYA DAMLAYA GÖL OLUR",
    hint: "Önemsiz gibi görünen küçük birikimlerin zaman ve sabırla devasa zenginliklere dönüşeceğini hatırlatan tasarruf ilkesi."
  },
  {
    id: 44,
    category: "Yeşilçam Klasiği",
    phrase: "BİZİM AİLE BİR ARADA GÜZEL",
    hint: "Münir Özkul (Yaşar Usta) ve Adile Naşit'in başrollerinde olduğu, zorluklara karşı sevgiyle kenetlenmiş aileyi anlatan Yeşilçam repliği."
  },
  {
    id: 45,
    category: "Tarihi Vecize",
    phrase: "YURTTA SULH CİHANDA SULH",
    hint: "Mustafa Kemal Atatürk'ün hem millet içinde huzuru hem de dünyadaki tüm ülkelerle barış içinde yaşamayı amaçlayan evrensel ilkesi."
  },
  {
    id: 46,
    category: "Atasözü & Deyim",
    phrase: "GÜNEŞ GİRMEYEN EVE DOKTOR GİRER",
    hint: "Güneş ışığının ve temiz havanın sağlığın temeli olduğunu, karanlık ve havasız yerlerin hastalığa yol açtığını anlatan sağlık öğüdü."
  },
  {
    id: 47,
    category: "Türk Sineması",
    phrase: "SEVGİ NEYDİ SEVGİ EMEKTİ",
    hint: "Selvi Boylum Al Yazmalım'da Türkan Şoray (Asya) ve Kadir İnanır'ın aşk, sadakat ve fedakarlık üzerine kalplere kazınan repliği."
  },
  {
    id: 48,
    category: "Atasözü & Deyim",
    phrase: "MEYVE VEREN AĞAÇ TAŞLANIR",
    hint: "Topluma faydalı işler yapan, yetenekli ve başarılı insanların kıskançlıkla taşlanıp eleştirileceğini vurgulayan hayat tecrübesi."
  },
  {
    id: 49,
    category: "Tarihi Vecize",
    phrase: "EGEMENLİK KAYITSIZ ŞARTSIZ MİLLETİNDİR",
    hint: "Türkiye Büyük Millet Meclisi'nin duvarında yazan, hakimiyetin şahıslara değil doğrudan halka ait olduğunu bildiren devlet esası."
  },
  {
    id: 50,
    category: "Nostalji Şarkı",
    phrase: "ARKADAŞIM EŞEK",
    hint: "Barış Manço'nun 7'den 77'ye herkesin ezberlediği, köy hayatındaki sevimli bir dosta duyulan masum özlemi anlatan ölümsüz çocuk şarkısı."
  }
];

class CarkifelekEngine {
  constructor() {
    this.currentPuzzle = null;
    this.revealedLetters = new Set();
    this.usedLetters = new Set();

    // 3 Contestants (Podyum Yarışmacıları)
    this.players = [
      { id: 0, name: 'SEN', isHuman: true, roundScore: 0, bankScore: 0, lives: 3 },
      { id: 1, name: 'AHMET', isHuman: false, roundScore: 0, bankScore: 2500, lives: 3 },
      { id: 2, name: 'AYŞE', isHuman: false, roundScore: 0, bankScore: 1000, lives: 3 }
    ];
    this.activePlayerIndex = 0; // 0: Sen, 1: Ahmet, 2: Ayşe
    this.gameMode = 'show';     // 'show' (3 yarışmacı) | 'solo' (klasik tek kişi)

    this.currentWheelScore = 0;
    this.currentSegment = null;
    this.spinCount = 0;
    this.state = 'SPIN'; // 'SPIN' | 'PICK_CONSONANT' | 'PICK_VOWEL' | 'DECIDE' | 'SOLVED' | 'BOT_TURN'

    // Canvas Wheel
    this.canvas = document.getElementById('wheel-canvas');
    this.ctx = this.canvas ? this.canvas.getContext('2d') : null;
    this.wheelAngle = 0;
    this.angularVelocity = 0;
    this.isSpinning = false;
    this.lastPegIndex = -1;

    // DOM Elements
    this.boardGridEl = document.getElementById('board-grid');
    this.categoryEl = document.getElementById('category-text');
    this.hintTextEl = document.getElementById('detailed-hint-text');
    this.hostSpeechEl = document.getElementById('host-speech-text');
    this.toastEl = document.getElementById('toast-notice');
    this.pointerEl = document.getElementById('wheel-pointer');

    // Final Etabı State
    this.finalTimer = null;
    this.finalTimeLeft = 20;
    this.finalSelectedEnvelope = null;

    this.initCanvasWheel();
    this.initEventListeners();
    this.loadPuzzle(PUZZLE_DATABASE[0]);
  }

  // 1. PUZZLE SETUP & RESET
  loadPuzzle(puzzle) {
    this.currentPuzzle = puzzle;
    this.revealedLetters = new Set();
    this.usedLetters = new Set();

    // Reset round scores, keep banked scores
    this.players.forEach(p => p.roundScore = 0);
    this.activePlayerIndex = 0;
    this.state = 'SPIN';
    this.currentWheelScore = 0;
    this.currentSegment = null;

    if (this.categoryEl) {
      this.categoryEl.innerText = puzzle.category.toUpperCase();
    }
    if (this.hintTextEl) {
      this.hintTextEl.innerText = puzzle.hint;
    }

    this.renderBoard();
    this.updatePodiums();
    this.updateKeyboard();
    this.setHostSpeech("🎤 Stüdyoya hoş geldiniz! Çarkı çevirerek başlayın.");
  }

  // 2. RENDER PUZZLE BOARD (3D FLIPPING TILES)
  renderBoard() {
    if (!this.boardGridEl || !this.currentPuzzle) return;
    this.boardGridEl.innerHTML = '';

    const words = this.currentPuzzle.phrase.split(' ');
    words.forEach(word => {
      const wordContainer = document.createElement('div');
      wordContainer.className = 'board-word';

      for (const ch of word) {
        const upper = ch.toLocaleUpperCase('tr-TR');
        const tile = document.createElement('div');
        tile.className = 'board-tile';

        if (ALL_LETTERS.includes(upper)) {
          tile.classList.add('is-letter');
          if (this.revealedLetters.has(upper)) {
            tile.classList.add('revealed');
            tile.innerText = upper;
          } else {
            tile.innerText = '';
          }
        } else {
          // Punctuation
          tile.classList.add('punctuation');
          tile.innerText = ch;
        }

        wordContainer.appendChild(tile);
      }

      this.boardGridEl.appendChild(wordContainer);
    });
  }

  // 3. CANVAS WHEEL RENDERING & PHYSICS (210px TV Show Wheel)
  initCanvasWheel() {
    if (!this.canvas || !this.ctx) return;

    const size = 210;
    const dpr = window.devicePixelRatio || 1;
    this.canvas.width = size * dpr;
    this.canvas.height = size * dpr;
    this.canvas.style.width = size + 'px';
    this.canvas.style.height = size + 'px';

    this.drawWheel();

    // Wheel drag & flick physics
    let isDragging = false;
    let lastY = 0;
    let dragStartTime = 0;

    this.canvas.addEventListener('mousedown', (e) => {
      if (this.isSpinning || (this.state !== 'SPIN' && this.state !== 'DECIDE')) return;
      if (!this.isCurrentPlayerHuman()) return;
      isDragging = true;
      lastY = e.clientY;
      dragStartTime = Date.now();
    });

    window.addEventListener('mouseup', (e) => {
      if (!isDragging) return;
      isDragging = false;
      const deltaY = e.clientY - lastY;
      const time = Date.now() - dragStartTime;
      const velocity = Math.abs(deltaY) / (time || 1);
      if (velocity > 0.35) {
        this.spinWheel(Math.min(0.35, Math.max(0.18, velocity * 0.16)));
      } else {
        this.spinWheel();
      }
    });

    // Touch support for mobile
    this.canvas.addEventListener('touchstart', (e) => {
      if (this.isSpinning || (this.state !== 'SPIN' && this.state !== 'DECIDE')) return;
      if (!this.isCurrentPlayerHuman()) return;
      isDragging = true;
      lastY = e.touches[0].clientY;
      dragStartTime = Date.now();
    }, { passive: true });

    window.addEventListener('touchend', (e) => {
      if (!isDragging) return;
      isDragging = false;
      this.spinWheel();
    });
  }

  drawWheel() {
    if (!this.ctx) return;
    const ctx = this.ctx;
    const dpr = window.devicePixelRatio || 1;
    const size = 210;

    ctx.setTransform(1, 0, 0, 1, 0, 0);
    ctx.clearRect(0, 0, this.canvas.width, this.canvas.height);
    ctx.scale(dpr, dpr);

    const centerX = size / 2;
    const centerY = size / 2;
    const radius = size / 2 - 5;
    const numSegments = WHEEL_SEGMENTS.length;
    const arcAngle = (2 * Math.PI) / numSegments;

    ctx.save();
    ctx.translate(centerX, centerY);
    ctx.rotate(this.wheelAngle);

    // Beveled Outer Golden Ring
    ctx.beginPath();
    ctx.arc(0, 0, radius + 2, 0, Math.PI * 2);
    ctx.strokeStyle = '#f59e0b';
    ctx.lineWidth = 5;
    ctx.stroke();

    // Segments
    WHEEL_SEGMENTS.forEach((seg, i) => {
      const startAngle = i * arcAngle;
      const endAngle = startAngle + arcAngle;

      ctx.beginPath();
      ctx.moveTo(0, 0);
      ctx.arc(0, 0, radius, startAngle, endAngle);
      ctx.closePath();

      ctx.fillStyle = seg.color;
      ctx.fill();
      ctx.strokeStyle = 'rgba(255, 255, 255, 0.28)';
      ctx.lineWidth = 1.2;
      ctx.stroke();

      // Peg (Nail) on rim
      const pegX = Math.cos(startAngle) * (radius - 3.5);
      const pegY = Math.sin(startAngle) * (radius - 3.5);
      ctx.beginPath();
      ctx.arc(pegX, pegY, 2.4, 0, Math.PI * 2);
      ctx.fillStyle = '#fef3c7';
      ctx.fill();

      // Segment Text Label
      ctx.save();
      ctx.rotate(startAngle + arcAngle / 2);
      ctx.textAlign = 'right';
      ctx.fillStyle = seg.textColor;
      ctx.font = 'bold 10.5px system-ui, -apple-system, sans-serif';
      ctx.shadowColor = 'rgba(0, 0, 0, 0.7)';
      ctx.shadowBlur = 3;
      ctx.fillText(seg.label, radius - 10, 3.8);
      ctx.restore();
    });

    ctx.restore();
  }

  // 4. SPINNING PHYSICS & TICK AUDIO
  spinWheel(customVelocity = null) {
    if (this.isSpinning) return;
    if (this.state !== 'SPIN' && this.state !== 'DECIDE') {
      this.showToast("Önce bir harf seçin veya işlem yapın!");
      return;
    }

    this.isSpinning = true;
    this.spinCount++;
    this.state = 'SPIN';
    this.updateKeyboard();

    this.angularVelocity = customVelocity || (0.22 + Math.random() * 0.16);

    audio.playClick();
    haptics.light();
    this.setHostSpeech("🌀 Çark dönüyor... Aman dikkat, İflas gelmesin!");

    const animate = () => {
      this.wheelAngle += this.angularVelocity;
      this.wheelAngle %= (2 * Math.PI);

      // Ticker ratchet detection (12 o'clock pointer)
      const numSegments = WHEEL_SEGMENTS.length;
      const arcAngle = (2 * Math.PI) / numSegments;
      const currentTopAngle = (Math.PI * 2 - (this.wheelAngle % (Math.PI * 2)) + Math.PI * 1.5) % (Math.PI * 2);
      const currentPeg = Math.floor(currentTopAngle / arcAngle);

      if (currentPeg !== this.lastPegIndex) {
        this.lastPegIndex = currentPeg;
        audio.playWheelTick(1000 + (currentPeg % 3) * 60);
        haptics.light();

        if (this.pointerEl) {
          this.pointerEl.style.transform = 'translateX(-50%) rotate(-18deg)';
          setTimeout(() => {
            if (this.pointerEl) this.pointerEl.style.transform = 'translateX(-50%) rotate(0deg)';
          }, 45);
        }
      }

      this.angularVelocity *= 0.983;
      this.drawWheel();

      if (this.angularVelocity < 0.0018) {
        this.isSpinning = false;
        this.angularVelocity = 0;
        this.onWheelStopped();
        return;
      }

      requestAnimationFrame(animate);
    };

    requestAnimationFrame(animate);
  }

  onWheelStopped() {
    const numSegments = WHEEL_SEGMENTS.length;
    const arcAngle = (2 * Math.PI) / numSegments;
    const topAngle = (Math.PI * 2 - (this.wheelAngle % (Math.PI * 2)) + Math.PI * 1.5) % (Math.PI * 2);
    const segIndex = Math.floor(topAngle / arcAngle) % numSegments;
    const seg = WHEEL_SEGMENTS[segIndex];

    this.currentSegment = seg;
    const curPlayer = this.getCurrentPlayer();

    if (seg.type === 'bankrupt') {
      // İFLAS! Tur puanı sıfırlandı, sıra geçti!
      curPlayer.roundScore = 0;
      audio.playBankrupt();
      haptics.heavy();
      haptics.triggerScreenShake();
      this.setHostSpeech(`💀 <b>İFLAS!</b> ${curPlayer.name}'in bu turdaki puanları buhar oldu!`);
      this.updatePodiums();

      setTimeout(() => this.passTurn("İflas nedeniyle sıra devredildi."), 1400);
    } 
    else if (seg.type === 'pass') {
      // PAS! Sıra geçti!
      audio.playBuzzer();
      haptics.error();
      this.setHostSpeech(`🛑 <b>PAS!</b> ${curPlayer.name} sırasını kaybetti.`);
      this.updatePodiums();

      setTimeout(() => this.passTurn("Pas nedeniyle sıra devredildi."), 1400);
    }
    else if (seg.type === 'double') {
      // 2X PUAN KATLAMA
      curPlayer.roundScore = curPlayer.roundScore > 0 ? curPlayer.roundScore * 2 : 500;
      audio.playCorrectDing();
      haptics.success();
      this.setHostSpeech(`🚀 <b>2X!</b> ${curPlayer.name}'in tur puanı ikiye katlandı!`);
      this.updatePodiums();

      if (curPlayer.isHuman) {
        this.state = 'DECIDE';
        this.updateKeyboard();
      } else {
        setTimeout(() => this.simulateBotDecision(), 1000);
      }
    }
    else if (seg.type === 'joker') {
      // JOKER / HEDİYE DİLİMİ
      audio.playCorrectDing();
      haptics.success();
      this.setHostSpeech(`🎁 <b>JOKER!</b> Panodan 1 harf hediye açılıyor...`);
      this.revealRandomLetter();

      if (curPlayer.isHuman) {
        this.state = 'DECIDE';
        this.updateKeyboard();
      } else {
        setTimeout(() => this.simulateBotDecision(), 1000);
      }
    }
    else {
      // PUAN DİLİMİ (Örn: 500, 750, 1000, 2500)
      this.currentWheelScore = seg.val;
      audio.playCorrectDing();
      haptics.medium();

      if (curPlayer.isHuman) {
        this.state = 'PICK_CONSONANT';
        this.setHostSpeech(`🎯 <b>${seg.val} PUAN!</b> Bir sessiz harf söyleyin!`);
        this.updateKeyboard();
      } else {
        this.setHostSpeech(`🎯 ${curPlayer.name} <b>${seg.val} PUAN</b> çevirdi. Harf düşünüyor...`);
        setTimeout(() => this.simulateBotLetterChoice(), 1200);
      }
    }
  }

  // 5. LETTER GUESSING & NOSTALGIC CITY ANNOUNCER
  guessLetter(letter) {
    if (this.usedLetters.has(letter)) return;

    if (this.state === 'PICK_CONSONANT' && VOWELS.includes(letter)) {
      this.showToast("Önce bir sessiz harf seçmelisiniz!");
      return;
    }

    this.usedLetters.add(letter);
    const curPlayer = this.getCurrentPlayer();
    const cityName = CITY_CODES[letter] || letter;

    // Count occurrences in puzzle
    let count = 0;
    const phrase = this.currentPuzzle.phrase;
    for (const ch of phrase) {
      if (ch.toLocaleUpperCase('tr-TR') === letter) count++;
    }

    if (count > 0) {
      // HARF PANODA VAR!
      this.revealedLetters.add(letter);

      if (this.state === 'PICK_CONSONANT') {
        const earned = count * this.currentWheelScore;
        curPlayer.roundScore += earned;
        this.setHostSpeech(`🎉 <b>${cityName}'nin ${letter}'si!</b> ${count} adet var! (+${earned} Puan)`);
      } else {
        this.setHostSpeech(`✨ <b>${cityName}'nin ${letter}'si!</b> ${count} adet açıldı.`);
      }

      audio.playTileFlip();
      audio.playCorrectDing();
      haptics.success();

      this.renderBoard();
      this.updatePodiums();

      if (this.checkWin()) {
        this.handleSolveVictory(curPlayer);
        return;
      }

      // Keep turn!
      if (curPlayer.isHuman) {
        this.state = 'DECIDE';
        this.updateKeyboard();
      } else {
        setTimeout(() => this.simulateBotDecision(), 1400);
      }
    } else {
      // HARF YOK! SIRA GEÇER!
      audio.playBuzzer();
      haptics.error();
      haptics.triggerScreenShake();
      this.setHostSpeech(`❌ Maalesef cümlede <b>${cityName}'nin ${letter}'si</b> yok!`);

      setTimeout(() => this.passTurn("Yanlış harf nedeniyle sıra geçti."), 1400);
    }
  }

  // 6. BUY A VOWEL (Sesli Harf Satın Al: 250 Puan)
  buyVowel() {
    const curPlayer = this.getCurrentPlayer();
    if (!curPlayer.isHuman) return;

    const VOWEL_COST = 250;
    if (curPlayer.roundScore < VOWEL_COST) {
      this.showToast(`Yetersiz tur puanı! Sesli harf için en az ${VOWEL_COST} puan gerekir.`);
      audio.playBuzzer();
      return;
    }

    curPlayer.roundScore -= VOWEL_COST;
    this.updatePodiums();
    this.state = 'PICK_VOWEL';
    audio.playClick();
    this.setHostSpeech(`🛒 <b>SESLİ HARF ALINDI (-250 Puan).</b> Hangi sesli harfi istiyorsunuz?`);
    this.updateKeyboard();
  }

  // 7. SOLVE PUZZLE (Cümleyi Tahmin Et - Tur Puanını Kasaya Kilitle!)
  openSolveModal() {
    const modal = document.getElementById('solve-modal');
    const input = document.getElementById('solve-input');
    if (modal) modal.classList.add('active');
    if (input) {
      input.value = '';
      input.focus();
    }
  }

  submitSolveGuess() {
    const input = document.getElementById('solve-input');
    if (!input) return;

    const guess = input.value.trim().toLocaleUpperCase('tr-TR');
    const target = this.currentPuzzle.phrase.toLocaleUpperCase('tr-TR');
    const curPlayer = this.getCurrentPlayer();

    document.getElementById('solve-modal').classList.remove('active');

    if (guess === target) {
      // Doğru Tahmin!
      curPlayer.roundScore += 2500;
      this.setHostSpeech(`🏆 <b>TEBRİKLER!</b> ${curPlayer.name} cümlenin tamamını tek hamlede çözdü! (+2500 Puan)`);
      this.handleSolveVictory(curPlayer);
    } else {
      // Yanlış Tahmin!
      audio.playBuzzer();
      haptics.error();
      haptics.triggerScreenShake();
      this.setHostSpeech(`❌ Yanlış tahmin! Sıra diğer yarışmacıya geçti.`);
      setTimeout(() => this.passTurn("Hatalı tahmin!"), 1400);
    }
  }

  // 8. TURN MANAGEMENT (Sıra Geçişi)
  passTurn(reason = "") {
    if (this.gameMode === 'solo') {
      // Solo modda can kaybedilir
      this.players[0].lives--;
      this.updatePodiums();
      if (this.players[0].lives <= 0) {
        this.handleGameOver();
      } else {
        this.state = 'SPIN';
        this.updateKeyboard();
        this.setHostSpeech(`❤️ 1 Can gitti! Kalan can: ${this.players[0].lives}. Çarkı tekrar çevir!`);
      }
      return;
    }

    // TV Şov Modunda Sıra Sonraki Yarışmacıya Geçer
    this.activePlayerIndex = (this.activePlayerIndex + 1) % 3;
    const nextPlayer = this.getCurrentPlayer();
    this.updatePodiums();

    if (nextPlayer.isHuman) {
      this.state = 'SPIN';
      this.updateKeyboard();
      this.setHostSpeech(`🎙️ Sıra sende <b>SEN</b>! Çarkı çevir.`);
    } else {
      this.state = 'BOT_TURN';
      this.updateKeyboard();
      this.setHostSpeech(`🎙️ Sıra <b>${nextPlayer.name}</b>'de! Çarkı çeviriyor...`);
      setTimeout(() => this.simulateBotTurn(), 1200);
    }
  }

  // 9. AI BOTS SIMULATION (Ahmet & Ayşe)
  simulateBotTurn() {
    if (this.isCurrentPlayerHuman()) return;
    this.spinWheel();
  }

  simulateBotLetterChoice() {
    if (this.isCurrentPlayerHuman()) return;

    // Pick most frequent Turkish consonant that is not used
    const preferred = ['N', 'R', 'L', 'K', 'D', 'M', 'T', 'S', 'Y', 'B', 'P', 'V', 'C', 'Ç', 'Ş', 'G', 'H', 'Z'];
    let chosen = null;
    for (const c of preferred) {
      if (!this.usedLetters.has(c)) {
        chosen = c;
        break;
      }
    }
    if (!chosen) {
      for (const c of CONSONANTS) {
        if (!this.usedLetters.has(c)) { chosen = c; break; }
      }
    }

    if (chosen) {
      this.guessLetter(chosen);
    } else {
      this.passTurn();
    }
  }

  simulateBotDecision() {
    if (this.isCurrentPlayerHuman()) return;
    const bot = this.getCurrentPlayer();

    // If bot has high score (>= 2000), 40% chance it attempts to solve!
    if (bot.roundScore >= 2000 && Math.random() < 0.45) {
      this.setHostSpeech(`🤔 ${bot.name} panoyu çözmek istiyor!`);
      setTimeout(() => {
        bot.roundScore += 1500;
        this.handleSolveVictory(bot);
      }, 1200);
      return;
    }

    // Otherwise spin again
    this.spinWheel();
  }

  // 10. VICTORY & GRAND FINAL (Büyük Final Etabı)
  handleSolveVictory(winner) {
    this.state = 'SOLVED';
    audio.playApplause();
    haptics.heavy();

    // Lock round score into total bank!
    winner.bankScore += winner.roundScore;
    winner.roundScore = 0;
    this.updatePodiums();

    // Reveal whole board
    for (const ch of this.currentPuzzle.phrase) {
      const upper = ch.toLocaleUpperCase('tr-TR');
      if (ALL_LETTERS.includes(upper)) this.revealedLetters.add(upper);
    }
    this.renderBoard();

    setTimeout(() => {
      this.showRoundVictoryModal(winner);
    }, 600);
  }

  showRoundVictoryModal(winner) {
    const modal = document.getElementById('round-victory-modal');
    if (!modal) return;

    const winnerNameEl = document.getElementById('round-winner-name');
    const phraseEl = document.getElementById('round-win-phrase');
    const scoreEl = document.getElementById('round-win-score');
    const totalBankEl = document.getElementById('round-win-total-bank');

    if (winnerNameEl) winnerNameEl.innerText = `${winner.name} KAZANDI! 🏆`;
    if (phraseEl) phraseEl.innerText = `"${this.currentPuzzle.phrase}"`;
    if (scoreEl) scoreEl.innerText = winner.bankScore.toLocaleString('tr-TR') + ' ₺';
    if (totalBankEl) totalBankEl.innerText = `Toplam Kasası: ${winner.bankScore.toLocaleString('tr-TR')} ₺`;

    modal.classList.add('active');
  }

  // 11. BÜYÜK FİNAL ETABI (TV Zarf & 20 Saniye Etabı)
  startGrandFinal() {
    document.querySelectorAll('.modal-overlay').forEach(m => m.classList.remove('active'));

    const modal = document.getElementById('grand-final-modal');
    if (!modal) return;

    this.finalSelectedEnvelope = null;
    this.finalTimeLeft = 20;

    // Reset final UI
    document.getElementById('final-envelope-step').style.display = 'block';
    document.getElementById('final-puzzle-step').style.display = 'none';

    modal.classList.add('active');
  }

  chooseFinalEnvelope(envelopeNum, prizeName) {
    this.finalSelectedEnvelope = { num: envelopeNum, prize: prizeName };
    audio.playCorrectDing();

    document.getElementById('final-envelope-step').style.display = 'none';
    document.getElementById('final-puzzle-step').style.display = 'block';

    const prizeBadge = document.getElementById('final-prize-badge');
    if (prizeBadge) prizeBadge.innerText = `🎁 ${envelopeNum} Numaralı Zarf: ${prizeName}`;

    // Standard given letters in Turkish Wheel of Fortune: A, E, K, L, R
    const GIVEN_LETTERS = ['A', 'E', 'K', 'L', 'R'];
    const finalWord = "GÜLÜMSEMEK"; // Iconic final word

    const finalBoard = document.getElementById('final-board-grid');
    if (finalBoard) {
      finalBoard.innerHTML = '';
      for (const ch of finalWord) {
        const tile = document.createElement('div');
        tile.className = 'board-tile is-letter';
        if (GIVEN_LETTERS.includes(ch)) {
          tile.classList.add('revealed');
          tile.innerText = ch;
        } else {
          tile.innerText = '';
        }
        finalBoard.appendChild(tile);
      }
    }

    // Start 20s Countdown
    const timerBadge = document.getElementById('final-timer-val');
    if (this.finalTimer) clearInterval(this.finalTimer);

    this.finalTimer = setInterval(() => {
      this.finalTimeLeft--;
      if (timerBadge) timerBadge.innerText = `${this.finalTimeLeft}s`;

      if (this.finalTimeLeft <= 5) {
        audio.playWheelTick(1400);
      }

      if (this.finalTimeLeft <= 0) {
        clearInterval(this.finalTimer);
        audio.playBankrupt();
        this.showToast("Süre doldu! Final kelimesi: GÜLÜMSEMEK");
        setTimeout(() => {
          document.getElementById('grand-final-modal').classList.remove('active');
        }, 2000);
      }
    }, 1000);
  }

  submitFinalGuess() {
    const input = document.getElementById('final-solve-input');
    if (!input) return;
    const guess = input.value.trim().toLocaleUpperCase('tr-TR');

    if (guess === 'GÜLÜMSEMEK') {
      if (this.finalTimer) clearInterval(this.finalTimer);
      audio.playApplause();
      haptics.heavy();

      // Reveal all letters
      document.querySelectorAll('#final-board-grid .board-tile').forEach((t, i) => {
        t.classList.add('revealed');
        t.innerText = 'GÜLÜMSEMEK'[i];
      });

      alert(`🚗 BÜYÜK ZAFER! ${this.finalSelectedEnvelope.prize} SİZİN OLDU!`);
      document.getElementById('grand-final-modal').classList.remove('active');
    } else {
      audio.playBuzzer();
      this.showToast("Yanlış tahmin, süreniz akıyor!");
    }
  }

  // 12. MODE TOGGLER (TV Şovu vs Solo)
  toggleGameMode() {
    this.gameMode = this.gameMode === 'show' ? 'solo' : 'show';
    const btn = document.getElementById('mode-toggle-btn');
    if (btn) {
      btn.innerText = this.gameMode === 'show' ? '📺 TV ŞOVU' : '⚡ SOLO';
      btn.classList.toggle('active', this.gameMode === 'show');
    }
    this.showToast(this.gameMode === 'show' ? '📺 3 Yarışmacılı TV Stüdyo Modu devrede!' : '⚡ Solo Zeka Modu devrede!');
    this.loadPuzzle(this.currentPuzzle);
  }

  // 13. JOKER REVEAL
  revealRandomLetter() {
    const unrevealed = [];
    for (const ch of this.currentPuzzle.phrase) {
      const upper = ch.toLocaleUpperCase('tr-TR');
      if (ALL_LETTERS.includes(upper) && !this.revealedLetters.has(upper)) {
        if (!unrevealed.includes(upper)) unrevealed.push(upper);
      }
    }

    if (unrevealed.length > 0) {
      const lucky = unrevealed[Math.floor(Math.random() * unrevealed.length)];
      this.revealedLetters.add(lucky);
      this.usedLetters.add(lucky);
      this.renderBoard();
      audio.playTileFlip();
      audio.playCorrectDing();
      this.showToast(`⭐ Joker ile "${lucky}" harfi açıldı!`);
      if (this.checkWin()) this.handleSolveVictory(this.getCurrentPlayer());
    }
  }

  // 14. HELPERS
  getCurrentPlayer() {
    return this.players[this.activePlayerIndex];
  }

  isCurrentPlayerHuman() {
    return this.getCurrentPlayer().isHuman;
  }

  checkWin() {
    for (const ch of this.currentPuzzle.phrase) {
      const upper = ch.toLocaleUpperCase('tr-TR');
      if (ALL_LETTERS.includes(upper) && !this.revealedLetters.has(upper)) {
        return false;
      }
    }
    return true;
  }

  updatePodiums() {
    this.players.forEach((p, idx) => {
      const card = document.getElementById(`podium-p${idx}`);
      const roundEl = document.getElementById(`podium-round-p${idx}`);
      const bankEl = document.getElementById(`podium-bank-p${idx}`);

      if (card) {
        card.classList.toggle('active-turn', idx === this.activePlayerIndex);
      }
      if (roundEl) roundEl.innerText = p.roundScore.toLocaleString('tr-TR') + ' ₺';
      if (bankEl) bankEl.innerText = 'Kasa: ' + p.bankScore.toLocaleString('tr-TR') + ' ₺';
    });
  }

  updateKeyboard() {
    const isHumanTurn = this.isCurrentPlayerHuman();

    document.querySelectorAll('.carki-key').forEach(btn => {
      const key = btn.dataset.key;
      const isVowel = VOWELS.includes(key);
      const isUsed = this.usedLetters.has(key);

      btn.classList.toggle('key-used', isUsed);

      if (!isHumanTurn || isUsed || this.state === 'SPIN' || this.state === 'SOLVED' || this.state === 'BOT_TURN') {
        btn.classList.add('key-disabled');
      } else if (this.state === 'PICK_CONSONANT') {
        btn.classList.toggle('key-disabled', isVowel);
      } else if (this.state === 'PICK_VOWEL') {
        btn.classList.toggle('key-disabled', !isVowel);
      } else if (this.state === 'DECIDE') {
        btn.classList.add('key-disabled');
      }
    });
  }

  setHostSpeech(html) {
    if (this.hostSpeechEl) {
      this.hostSpeechEl.innerHTML = html;
    }
  }

  showToast(msg) {
    if (!this.toastEl) return;
    this.toastEl.innerText = msg;
    this.toastEl.classList.add('show');
    setTimeout(() => {
      this.toastEl.classList.remove('show');
    }, 2400);
  }

  copyShareResult() {
    const p1 = this.players[0];
    const shareText = `Çarkıfelek TV 🎡\n🏆 BÖLÜM BİRİNCİSİ!\n💰 Kasa: ${p1.bankScore.toLocaleString('tr-TR')} ₺\n🎯 Cümle: "${this.currentPuzzle.phrase}"\n🟩🟩🟩🟩🟩\n🟩🟨🟩🟩🟩\nhttps://carkifelek.game`;

    if (navigator.clipboard && navigator.clipboard.writeText) {
      navigator.clipboard.writeText(shareText).then(() => {
        this.showToast("📋 Skor panoya kopyalandı!");
        audio.playClick();
      }).catch(() => {
        this.fallbackCopy(shareText);
      });
    } else {
      this.fallbackCopy(shareText);
    }
  }

  fallbackCopy(text) {
    const ta = document.createElement('textarea');
    ta.value = text;
    document.body.appendChild(ta);
    ta.select();
    document.execCommand('copy');
    document.body.removeChild(ta);
    this.showToast("📋 Skor panoya kopyalandı!");
    audio.playClick();
  }

  initEventListeners() {
    window.addEventListener('keydown', (e) => {
      if (e.key === ' ' || e.key === 'Enter') {
        if (this.state === 'SPIN' && this.isCurrentPlayerHuman()) {
          this.spinWheel();
        }
        return;
      }
      const upper = e.key.toLocaleUpperCase('tr-TR');
      if (ALL_LETTERS.includes(upper)) {
        if (!this.usedLetters.has(upper) && this.isCurrentPlayerHuman()) {
          this.guessLetter(upper);
        }
      }
    });

    document.querySelectorAll('.modal-overlay').forEach(overlay => {
      overlay.addEventListener('click', (e) => {
        if (e.target === overlay) {
          overlay.classList.remove('active');
        }
      });
    });
  }
}

// Robust auto-initialization
function startCarkiApp() {
  if (!window.carkiApp) {
    window.carkiApp = new CarkifelekEngine();
  }
}

if (document.readyState === 'loading') {
  document.addEventListener('DOMContentLoaded', startCarkiApp);
} else {
  startCarkiApp();
}
