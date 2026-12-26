(() => {
  const movesGrid = document.getElementById("movesGrid");
  const moveCountBadge = document.getElementById("moveCountBadge");
  const rulesSummary = document.getElementById("rulesSummary");
  const roundIdDisplay = document.getElementById("roundIdDisplay");
  const commitmentDisplay = document.getElementById("commitmentDisplay");
  const commitmentStatusBadge = document.getElementById("commitmentStatusBadge");
  const gameErrorAlert = document.getElementById("gameErrorAlert");

  const playerStageCard = document.getElementById("playerStageCard");
  const computerStageCard = document.getElementById("computerStageCard");
  const playerStageIcon = document.getElementById("playerStageIcon");
  const computerStageIcon = document.getElementById("computerStageIcon");
  const playerMoveResult = document.getElementById("playerMoveResult");
  const computerMoveResult = document.getElementById("computerMoveResult");

  const outcomeWrap = document.getElementById("outcomeWrap");
  const outcomeBadge = document.getElementById("outcomeBadge");
  const resultSection = document.getElementById("resultSection");
  const secretKeyDisplay = document.getElementById("secretKeyDisplay");
  const canonicalMessageDisplay = document.getElementById("canonicalMessageDisplay");
  const verifyResultAlert = document.getElementById("verifyResultAlert");
  const verifyBtn = document.getElementById("verifyBtn");
  const playAgainBtn = document.getElementById("playAgainBtn");

  const openSettingsBtn = document.getElementById("openSettingsBtn");
  const settingsModalEl = document.getElementById("settingsModal");
  const settingsModal = new bootstrap.Modal(settingsModalEl);
  const settingsMovesList = document.getElementById("settingsMovesList");
  const settingsCountLabel = document.getElementById("settingsCountLabel");
  const settingsValidationAlert = document.getElementById("settingsValidationAlert");
  const addMoveBtn = document.getElementById("addMoveBtn");
  const saveSettingsBtn = document.getElementById("saveSettingsBtn");

  const MOVE_IMAGES = {
    rock: "/picture/rock.png",
    paper: "/picture/paper.png",
    scissors: "/picture/scissor.png",
    scissor: "/picture/scissor.png"
  };

  const MOVE_ICONS = {
    rock: "🪨",
    paper: "📄",
    scissors: "✂️",
    lizard: "🦎",
    spock: "🖖",
    fire: "🔥",
    ice: "🧊",
    dragon: "🐉",
    phoenix: "🦅",
    thunder: "⚡",
    lightning: "🌩️",
    wizard: "🧙",
    shadow: "🌑",
    titan: "🗿",
    storm: "🌪️",
    osiris: "👁️",
    borg: "🤖",
    viper: "🐍",
    nova: "✨",
    zephyr: "💨",
    obsidian: "💎",
    falcon: "🦅",
    tempest: "🌊",
    aegis: "🛡️",
    specter: "👻",
    vortex: "🌀",
    ember: "🔥",
    cyclone: "🌀",
    griffin: "🦁"
  };

  let currentRound = null;
  let lastResolvedRound = null;
  let draftMoves = [];
  let draggedIndex = null;

  function getMoveVisualHtml(name, isStage = false) {
    const key = (name || "").trim().toLowerCase();
    const imgSrc = MOVE_IMAGES[key];
    if (imgSrc) {
      const cls = isStage ? "fighter-img" : "move-img";
      return `<img src="${imgSrc}" alt="${escapeHtml(name)}" class="${cls}" />`;
    }
    const emoji = MOVE_ICONS[key] || "⚔️";
    return isStage ? emoji : `<div class="move-emoji">${emoji}</div>`;
  }

  function showError(message) {
    gameErrorAlert.textContent = message;
    gameErrorAlert.classList.remove("d-none");
  }

  function clearError() {
    gameErrorAlert.classList.add("d-none");
    gameErrorAlert.textContent = "";
  }

  function updateRulesHeader(moves) {
    const n = moves.length;
    const beatsCount = (n - 1) / 2;
    moveCountBadge.textContent = `${n} Moves`;
    rulesSummary.textContent =
      `Each move beats the previous ${beatsCount} move${beatsCount === 1 ? "" : "s"} in circular order: ${moves.join(" → ")}`;
  }

  function renderMoveCards(moves, disabled = false, selectedIndex = null) {
    movesGrid.innerHTML = "";
    const colClass = moves.length <= 3 ? "col-4" : moves.length <= 5 ? "col-6 col-sm-4 col-md" : "col-6 col-sm-4 col-md-3";

    moves.forEach((move, idx) => {
      const col = document.createElement("div");
      col.className = colClass;

      const btn = document.createElement("button");
      btn.type = "button";
      btn.className = "move-card-btn";
      if (selectedIndex === idx) {
        btn.classList.add("selected-move");
      }
      btn.disabled = disabled;
      btn.innerHTML = `${getMoveVisualHtml(move, false)}<div class="fs-6">${escapeHtml(move)}</div>`;
      btn.addEventListener("click", () => playMove(idx));

      col.appendChild(btn);
      movesGrid.appendChild(col);
    });
  }

  function resetBattleStage() {
    playerStageCard.className = "fighter-card";
    computerStageCard.className = "fighter-card";
    playerStageIcon.innerHTML = '<img src="/picture/pickmove.png" alt="Pick a move" class="fighter-img" />';
    computerStageIcon.innerHTML = '<img src="/picture/locked.png" alt="Locked" class="fighter-img" />';
    playerMoveResult.textContent = "Pick a move";
    computerMoveResult.textContent = "Locked";
    outcomeWrap.classList.add("d-none");
    resultSection.classList.add("d-none");
    verifyResultAlert.classList.add("d-none");
  }

  async function startNewRound() {
    clearError();
    resetBattleStage();
    lastResolvedRound = null;

    commitmentStatusBadge.innerHTML = '<i class="bi bi-lock-fill me-1"></i>Computer has locked in its move';
    commitmentStatusBadge.className = "status-pill status-locked";

    try {
      const res = await fetch("/api/game/round/start", {
        method: "POST",
        credentials: "same-origin"
      });
      const data = await res.json();
      if (!res.ok) {
        showError(data.error || "Failed to start a new round.");
        return;
      }

      currentRound = data;
      roundIdDisplay.textContent = `Round ${data.roundId.slice(0, 8)}`;
      commitmentDisplay.textContent = data.commitment;
      updateRulesHeader(data.moves);
      renderMoveCards(data.moves, false, null);
    } catch {
      showError("Network error while starting a new round.");
    }
  }

  async function playMove(playerMoveIndex) {
    if (!currentRound) return;
    clearError();
    renderMoveCards(currentRound.moves, true, playerMoveIndex);

    try {
      const res = await fetch("/api/game/round/play", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        credentials: "same-origin",
        body: JSON.stringify({
          roundId: currentRound.roundId,
          playerMoveIndex
        })
      });
      const data = await res.json();
      if (!res.ok) {
        showError(data.error || "Failed to resolve round.");
        renderMoveCards(currentRound.moves, false, null);
        return;
      }

      lastResolvedRound = data;
      currentRound = null;

      commitmentStatusBadge.innerHTML = '<i class="bi bi-unlock-fill me-1"></i>Computer move revealed';
      commitmentStatusBadge.className = "status-pill status-revealed";

      playerStageIcon.innerHTML = getMoveVisualHtml(data.playerMove, true);
      computerStageIcon.innerHTML = getMoveVisualHtml(data.computerMove, true);
      playerMoveResult.textContent = data.playerMove;
      computerMoveResult.textContent = data.computerMove;

      secretKeyDisplay.textContent = data.secretKey;
      canonicalMessageDisplay.textContent = data.canonicalMessage;

      outcomeBadge.className = "outcome-banner mb-3";
      playerStageCard.className = "fighter-card";
      computerStageCard.className = "fighter-card";

      if (data.outcome === "Win") {
        outcomeBadge.textContent = "YOU WIN!";
        outcomeBadge.classList.add("outcome-win");
        playerStageCard.classList.add("winner-glow");
        computerStageCard.classList.add("loser-dim");
      } else if (data.outcome === "Lose") {
        outcomeBadge.textContent = "YOU LOSE";
        outcomeBadge.classList.add("outcome-lose");
        computerStageCard.classList.add("winner-glow");
        playerStageCard.classList.add("loser-dim");
      } else {
        outcomeBadge.textContent = "DRAW";
        outcomeBadge.classList.add("outcome-draw");
      }

      outcomeWrap.classList.remove("d-none");
      resultSection.classList.remove("d-none");
    } catch {
      showError("Network error while submitting your move.");
      if (currentRound) {
        renderMoveCards(currentRound.moves, false, null);
      }
    }
  }

  async function verifyLastRound() {
    if (!lastResolvedRound) return;

    try {
      const res = await fetch("/api/game/verify", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        credentials: "same-origin",
        body: JSON.stringify({
          commitment: lastResolvedRound.commitment,
          secretKey: lastResolvedRound.secretKey,
          canonicalMessage: lastResolvedRound.canonicalMessage
        })
      });
      const data = await res.json();

      verifyResultAlert.className = "alert mb-3";
      if (data.isValid) {
        verifyResultAlert.classList.add("alert-success");
        verifyResultAlert.innerHTML =
          `<strong><i class="bi bi-check-circle-fill me-1"></i>Verified!</strong> ${escapeHtml(data.message)}<div class="font-monospace small mt-1">Recomputed: ${escapeHtml(data.recomputedCommitment)}</div>`;
      } else {
        verifyResultAlert.classList.add("alert-danger");
        verifyResultAlert.innerHTML =
          `<strong><i class="bi bi-x-circle-fill me-1"></i>Verification Failed!</strong> ${escapeHtml(data.message)}`;
      }
    } catch {
      verifyResultAlert.className = "alert alert-danger mb-3";
      verifyResultAlert.textContent = "Failed to verify HMAC due to a network error.";
    }
  }

  // --- Settings Modal & Drag-and-Drop ---

  async function openSettings() {
    try {
      const res = await fetch("/api/settings", { credentials: "same-origin" });
      const data = await res.json();
      draftMoves = [...data.moves];
      renderSettingsList();
      settingsModal.show();
    } catch {
      showError("Could not load settings.");
    }
  }

  function validateDraftMoves(moves) {
    if (moves.length < 3) {
      return "At least 3 moves are required.";
    }
    if (moves.length % 2 === 0) {
      return `Move count must be odd (currently ${moves.length}). Add or remove a move before saving.`;
    }
    const seen = new Set();
    for (const raw of moves) {
      const trimmed = raw.trim();
      if (!trimmed) {
        return "Move names cannot be empty.";
      }
      const lower = trimmed.toLowerCase();
      if (seen.has(lower)) {
        return `Duplicate move name "${trimmed}" (names are case-insensitive).`;
      }
      seen.add(lower);
    }
    return null;
  }

  function updateSettingsValidationUI() {
    const err = validateDraftMoves(draftMoves);
    settingsCountLabel.textContent = `${draftMoves.length} moves (${err ? "Invalid" : "Valid odd count"})`;
    if (err) {
      settingsValidationAlert.textContent = err;
      settingsValidationAlert.classList.remove("d-none");
      saveSettingsBtn.disabled = true;
    } else {
      settingsValidationAlert.classList.add("d-none");
      saveSettingsBtn.disabled = false;
    }
  }

  function renderSettingsList() {
    settingsMovesList.innerHTML = "";

    draftMoves.forEach((move, idx) => {
      const li = document.createElement("li");
      li.className = "list-group-item settings-move-item d-flex align-items-center gap-2";
      li.draggable = true;
      li.dataset.index = String(idx);

      li.addEventListener("dragstart", (e) => {
        draggedIndex = idx;
        li.classList.add("dragging");
        if (e.dataTransfer) {
          e.dataTransfer.effectAllowed = "move";
          e.dataTransfer.setData("text/plain", String(idx));
        }
      });

      li.addEventListener("dragend", () => {
        draggedIndex = null;
        li.classList.remove("dragging");
        document.querySelectorAll(".settings-move-item").forEach((el) => el.classList.remove("drag-over"));
      });

      li.addEventListener("dragover", (e) => {
        e.preventDefault();
        li.classList.add("drag-over");
      });

      li.addEventListener("dragleave", () => {
        li.classList.remove("drag-over");
      });

      li.addEventListener("drop", (e) => {
        e.preventDefault();
        li.classList.remove("drag-over");
        if (draggedIndex === null || draggedIndex === idx) return;
        const [moved] = draftMoves.splice(draggedIndex, 1);
        draftMoves.splice(idx, 0, moved);
        renderSettingsList();
      });

      const handle = document.createElement("span");
      handle.className = "drag-handle px-1";
      handle.title = "Drag to reorder";
      handle.innerHTML = '<i class="bi bi-grip-vertical fs-5"></i>';

      const orderBadge = document.createElement("span");
      orderBadge.className = "badge text-bg-secondary";
      orderBadge.textContent = String(idx + 1);

      const input = document.createElement("input");
      input.type = "text";
      input.className = "form-control form-control-sm bg-dark text-light border-secondary-subtle";
      input.value = move;
      input.setAttribute("aria-label", `Move ${idx + 1} name`);
      input.addEventListener("input", (e) => {
        draftMoves[idx] = e.target.value;
        updateSettingsValidationUI();
      });

      const upBtn = document.createElement("button");
      upBtn.type = "button";
      upBtn.className = "btn btn-sm btn-outline-secondary";
      upBtn.title = "Move up";
      upBtn.disabled = idx === 0;
      upBtn.innerHTML = '<i class="bi bi-arrow-up"></i>';
      upBtn.addEventListener("click", () => {
        [draftMoves[idx - 1], draftMoves[idx]] = [draftMoves[idx], draftMoves[idx - 1]];
        renderSettingsList();
      });

      const downBtn = document.createElement("button");
      downBtn.type = "button";
      downBtn.className = "btn btn-sm btn-outline-secondary";
      downBtn.title = "Move down";
      downBtn.disabled = idx === draftMoves.length - 1;
      downBtn.innerHTML = '<i class="bi bi-arrow-down"></i>';
      downBtn.addEventListener("click", () => {
        [draftMoves[idx + 1], draftMoves[idx]] = [draftMoves[idx], draftMoves[idx + 1]];
        renderSettingsList();
      });

      const removeBtn = document.createElement("button");
      removeBtn.type = "button";
      removeBtn.className = "btn btn-sm btn-outline-danger";
      removeBtn.title = "Remove move";
      removeBtn.innerHTML = '<i class="bi bi-trash"></i>';
      removeBtn.addEventListener("click", () => {
        draftMoves.splice(idx, 1);
        renderSettingsList();
      });

      li.append(handle, orderBadge, input, upBtn, downBtn, removeBtn);
      settingsMovesList.appendChild(li);
    });

    updateSettingsValidationUI();
  }

  async function addRandomMove() {
    try {
      const res = await fetch("/api/settings/random-name", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        credentials: "same-origin",
        body: JSON.stringify({ moves: draftMoves })
      });
      const data = await res.json();
      draftMoves.push(data.name);
      renderSettingsList();
    } catch {
      settingsValidationAlert.textContent = "Could not generate a new move name.";
      settingsValidationAlert.classList.remove("d-none");
    }
  }

  async function saveSettings() {
    const err = validateDraftMoves(draftMoves);
    if (err) {
      updateSettingsValidationUI();
      return;
    }

    try {
      const res = await fetch("/api/settings", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        credentials: "same-origin",
        body: JSON.stringify({ moves: draftMoves })
      });
      const data = await res.json();
      if (!res.ok) {
        settingsValidationAlert.textContent = data.error || "Invalid move configuration.";
        settingsValidationAlert.classList.remove("d-none");
        return;
      }

      settingsModal.hide();
      await startNewRound();
    } catch {
      settingsValidationAlert.textContent = "Network error while saving settings.";
      settingsValidationAlert.classList.remove("d-none");
    }
  }

  function escapeHtml(text) {
    const div = document.createElement("div");
    div.textContent = text;
    return div.innerHTML;
  }

  openSettingsBtn.addEventListener("click", openSettings);
  addMoveBtn.addEventListener("click", addRandomMove);
  saveSettingsBtn.addEventListener("click", saveSettings);
  verifyBtn.addEventListener("click", verifyLastRound);
  playAgainBtn.addEventListener("click", startNewRound);

  startNewRound();
})();
