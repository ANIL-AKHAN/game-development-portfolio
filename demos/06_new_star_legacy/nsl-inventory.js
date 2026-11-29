function createInventory() {
  return {
    boots: false,
    watch: false,
    car: false
  };
}

/* ==========================================================
   10. SHOP & LIFESTYLE PURCHASES
   ========================================================== */
function buyItem(type, cost) {
  if (NSL_STATE.cash < cost) {
    alert("Yeterli paran yok! Maç kazanıp prim toplamalısın.");
    if (window.audioSynth) window.audioSynth.playErrorBuzz();
    return;
  }

  NSL_STATE.cash -= cost;

  if (type === "energy") {
    NSL_STATE.stamina = 100;
  } else if (type === "boots") {
    NSL_STATE.inventory.boots = true;
    NSL_STATE.stats.shot += 8;
    NSL_STATE.stats.curl += 5;
    document.getElementById("btn-buy-boots").innerText = "Kullanımda ✓";
    document.getElementById("btn-buy-boots").className = "buy-btn owned";
  } else if (type === "watch") {
    NSL_STATE.inventory.watch = true;
    NSL_STATE.followers += 2500;
    document.getElementById("btn-buy-watch").innerText = "Satın Alındı ✓";
    document.getElementById("btn-buy-watch").className = "buy-btn owned";
  } else if (type === "car") {
    NSL_STATE.inventory.car = true;
    NSL_STATE.followers += 15000;
    document.getElementById("btn-buy-car").innerText = "Garajında ✓";
    document.getElementById("btn-buy-car").className = "buy-btn owned";
  }

  renderHUD();
  if (window.audioSynth) window.audioSynth.playSuccess();
  if (window.haptics) window.haptics.success();
}
