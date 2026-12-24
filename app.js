(() => {
  const rosterGrid = document.getElementById("rosterGrid");
  const searchInput = document.getElementById("searchInput");
  const gradeFilter = document.getElementById("gradeFilter");
  const canvas = document.getElementById("unity-canvas");
  const loader = document.getElementById("loader");
  const loadProgress = document.getElementById("loadProgress");
  const loadCaption = document.getElementById("loadCaption");
  const roundProgress = document.getElementById("roundProgress");
  const state = { roster: [], heroes: [], selected: null, unity: null, lastEvent: null, toastTimer: 0 };
  const gradeInfo = (code) => code === 200 ? ["불멸자", "gold"] : ["신장", "blue"];

  const callUnity = (method, value) => {
    if (!state.unity) { state.queued = { method, value }; return; }
    try {
      if (value == null) state.unity.SendMessage("DefenseGame", method);
      else state.unity.SendMessage("DefenseGame", method, String(value));
    }
    catch (error) { console.warn("Unity call failed:", method, error); }
  };

  function portraitFor(character) { return `portraits/${character.id}.png`; }

  function renderRoster() {
    const query = searchInput.value.trim().toLowerCase();
    const grade = gradeFilter.value;
    const visible = state.heroes.filter((c) => {
      const matchesName = !query || c.name.toLowerCase().includes(query) || String(c.id).includes(query);
      const matchesGrade = grade === "all" || (grade === "shinjang" ? c.grade >= 100 && c.grade <= 104 : String(c.grade) === grade);
      return matchesName && matchesGrade;
    });
    rosterGrid.innerHTML = "";
    if (!visible.length) {
      rosterGrid.innerHTML = '<div class="roster-empty">검색 결과가 없습니다.</div>';
      return;
    }
    for (const character of visible) {
      const [gradeName] = gradeInfo(character.grade);
      const card = document.createElement("button");
      card.type = "button";
      card.className = `unit-card${state.selected && state.selected.id === character.id ? " selected" : ""}`;
      card.dataset.id = character.id;
      card.innerHTML = `<span class="card-portrait"><span class="fallback-glyph">✦</span><img alt="" loading="lazy"></span><span class="card-copy"><span class="card-title"><b></b><span>${gradeName}</span></span><span class="card-sub"><span>ID ${character.id}</span><span class="card-cost">출전 ${character.grade === 200 ? 210 : 130}</span></span></span>`;
      card.querySelector(".card-title b").textContent = character.name;
      const image = card.querySelector("img");
      image.src = portraitFor(character);
      image.addEventListener("load", () => card.querySelector(".fallback-glyph").style.display = "none", { once: true });
      image.addEventListener("error", () => image.remove(), { once: true });
      card.addEventListener("click", () => selectCharacter(character));
      rosterGrid.appendChild(card);
    }
  }

  function selectCharacter(character) {
    state.selected = character;
    const [gradeName] = gradeInfo(character.grade);
    document.getElementById("unitId").textContent = `ID ${character.id}`;
    document.getElementById("unitName").textContent = character.name;
    document.getElementById("gradeBadge").textContent = gradeName;
    document.getElementById("unitGradeName").textContent = `등급 코드 ${character.grade} · 수비 전투원`;
    const power = character.grade === 200 ? 88 : 58 + (character.grade - 100) * 5;
    const hp = character.grade === 200 ? 93 : 69 + (character.grade - 100) * 4;
    const cost = character.grade === 200 ? 210 : 130;
    document.getElementById("attackValue").textContent = character.grade === 200 ? "강력" : "표준";
    document.getElementById("healthValue").textContent = character.grade === 200 ? "높음" : "보통";
    document.getElementById("costValue").textContent = `${cost} ✦`;
    document.getElementById("attackMeter").style.width = `${power}%`;
    document.getElementById("healthMeter").style.width = `${hp}%`;
    document.getElementById("costMeter").style.width = `${cost === 210 ? 82 : 49}%`;
    document.getElementById("inspectButton").disabled = false;
    document.getElementById("deployHint").textContent = `${character.name} 선택됨 · 레인 선택`;
    const portrait = document.getElementById("unitPortrait");
    const fallback = document.getElementById("portraitFallback");
    portrait.classList.remove("visible");
    portrait.onload = () => { portrait.classList.add("visible"); fallback.style.display = "none"; };
    portrait.onerror = () => { portrait.classList.remove("visible"); fallback.style.display = "flex"; };
    portrait.src = portraitFor(character);
    fallback.style.display = "flex";
    renderRoster();
    callUnity("SelectUnit", character.id);
    showToast(`${character.name} · ${gradeName}`);
  }

  function showToast(message) {
    const toast = document.getElementById("arenaToast");
    toast.textContent = message;
    toast.classList.add("show");
    clearTimeout(state.toastTimer);
    state.toastTimer = setTimeout(() => toast.classList.remove("show"), 1900);
  }

  function updateGame(eventData) {
    state.lastEvent = eventData;
    document.getElementById("goldValue").textContent = eventData.gold ?? 900;
    document.getElementById("baseHpValue").textContent = eventData.baseHp ?? 100;
    document.getElementById("deployedCount").textContent = eventData.deployed ?? 0;
    document.getElementById("enemyCount").textContent = eventData.spawned ?? 0;
    roundProgress.style.width = `${Math.max(0, Math.min(100, ((eventData.spawned ?? 0) / 23) * 100))}%`;
    document.getElementById("roundStatus").textContent = eventData.roundEnded ? (eventData.victory ? "방어 성공" : "거점 함락") : eventData.roundStarted ? "전투 진행 중" : "전투 준비";
    document.getElementById("connectionStatus").textContent = eventData.message || "전장을 준비하고 있습니다";
    document.getElementById("startButton").disabled = !!eventData.roundStarted || !!eventData.roundEnded || (eventData.deployed ?? 0) === 0;
    document.getElementById("startButton").querySelector("span:last-child").textContent = eventData.roundEnded ? "라운드 종료" : eventData.roundStarted ? "전투 중" : "전투 시작";
    document.querySelectorAll(".lane-button").forEach((button) => button.disabled = !!eventData.roundStarted || !!eventData.roundEnded || (eventData.deployed ?? 0) >= 5);
    document.querySelectorAll("#squadSlots i").forEach((slot, index) => slot.classList.toggle("filled", index < (eventData.deployed ?? 0)));
    document.querySelector(".enemy-state").textContent = eventData.roundStarted ? "교전" : "대기";
    document.getElementById("deployHint").textContent = eventData.roundStarted ? `${eventData.kills ?? 0}명 격퇴 · 적 ${eventData.spawned ?? 0}/23` : eventData.deployed ? `${eventData.deployed}명 출전 · 최대 5명` : (state.selected ? `${state.selected.name} 선택됨 · 레인 선택` : "캐릭터 선택 후 레인을 눌러 출전");
    if (eventData.message) showToast(eventData.message);
    if (eventData.roundEnded) showResult(eventData);
  }

  function showResult(eventData) {
    const overlay = document.getElementById("resultOverlay");
    document.getElementById("resultTitle").textContent = eventData.victory ? "방어 성공" : "거점 함락";
    document.getElementById("resultCopy").textContent = eventData.victory ? "수비대가 수정 협곡을 지켜냈습니다." : "적군이 거점까지 도달했습니다.";
    document.getElementById("resultKills").textContent = eventData.kills ?? 0;
    document.getElementById("resultHp").textContent = `${eventData.baseHp ?? 0}%`;
    overlay.hidden = false;
  }

  async function launchGame() {
    if (typeof createUnityInstance !== "function") {
      loadCaption.textContent = "3D 엔진 파일을 찾을 수 없습니다";
      return;
    }
    const config = {
      dataUrl: "Build/index.html.data",
      frameworkUrl: "Build/index.html.framework.js",
      codeUrl: "Build/index.html.wasm",
      streamingAssetsUrl: "StreamingAssets",
      companyName: "YeNa-929",
      productName: "Monster Defense 46",
      productVersion: "0.1",
      showBanner: (message, type) => showToast(message)
    };
    try {
      state.unity = await createUnityInstance(canvas, config, (progress) => {
        loadProgress.style.width = `${Math.round(progress * 100)}%`;
        loadCaption.textContent = `3D 전투 자산 불러오기 ${Math.round(progress * 100)}%`;
      });
      window.unityInstance = state.unity;
      loadProgress.style.width = "100%";
      loader.classList.add("hidden");
      setTimeout(() => loader.remove(), 500);
      if (state.queued) {
        const queued = state.queued;
        state.queued = null;
        callUnity(queued.method, queued.value);
      }
    } catch (error) {
      console.error(error);
      loadCaption.textContent = "게임을 불러오지 못했습니다. 새로고침해 주세요.";
      showToast("3D 전투 로딩 오류");
    }
  }

  document.getElementById("startButton").addEventListener("click", () => callUnity("StartRound"));
  document.getElementById("resetButton").addEventListener("click", () => {
    document.getElementById("resultOverlay").hidden = true;
    callUnity("ResetRound");
  });
  document.getElementById("playAgainButton").addEventListener("click", () => {
    document.getElementById("resultOverlay").hidden = true;
    callUnity("ResetRound");
  });
  document.querySelectorAll(".lane-button").forEach((button) => button.addEventListener("click", () => callUnity("DeployLane", button.dataset.lane)));
  document.getElementById("zoomIn").addEventListener("click", () => callUnity("ZoomBy", "-0.9"));
  document.getElementById("zoomOut").addEventListener("click", () => callUnity("ZoomBy", "0.9"));
  document.getElementById("inspectButton").addEventListener("click", () => { if (state.selected) { callUnity("SelectUnit", state.selected.id); showToast(`${state.selected.name} 모델 확인`); } });
  searchInput.addEventListener("input", renderRoster);
  gradeFilter.addEventListener("change", renderRoster);
  window.addEventListener("defense-event", (event) => updateGame(event.detail));

  fetch("characters.json").then((response) => response.json()).then((data) => {
    state.roster = data.characters || [];
    state.heroes = state.roster.filter((character) => character.team === "defense");
    renderRoster();
    if (state.heroes.length) selectCharacter(state.heroes[0]);
  }).catch((error) => {
    console.error(error);
    rosterGrid.innerHTML = '<div class="roster-empty">캐릭터 명단을 불러오지 못했습니다.</div>';
  });
  launchGame();
})();
