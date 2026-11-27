# Execution ledger — 2026-11-15-extraction-prototype

## v04 inventory iteration
- User approved sequential quality reveal times: white/green/blue/purple/gold/red = 0.5/1/1.5/2.5/4/6 seconds. Six colors retained despite the original phrase “five qualities”.
- Added 5-column × 10-row backpack, 30-item catalog, six map crates, immediate F opening, Tab bag, R rotation, pointer pickup/drag placement, valid/invalid preview, atomic moves and cancellation.
- Closed containers retain reveal progress in the same map. Static session backpack persists across scenes; exits reset it. Containers refresh on map re-entry. No disk persistence in this iteration.
- Final regression: 17 EditMode + 6 PlayMode tests passed. Independent review's underlying-menu keyboard navigation issue fixed and covered. Final empty/partial/transferred-item screenshots inspected.
- Windows v04 build follows through the compiled menu; final build evidence is recorded in verification.md.

## Original prototype ledger

- Design approved by user; execute inline under existing authorization.
- Existing directory was empty but inherited a home-directory Git repository. Initialized independent local repository to keep all game work within this workspace; branch codex/first-prototype.
- Ruling: editor installs in the CLI default editor directory; no worktree needed for a newly created project with no prior code.
- Unity 6000.3.28f1 download complete (4,208,792,576 bytes); installer running.
- Asset candidate changed from Arch-Chan to Sendagaya Shino: actual CC0 VRM file available, official license and embedded usage flags verified. Kenney weapon selected from downloaded CC0 pack.
- Navigation core red: unknown scene incorrectly accepted by initial stub. Green: invalid scene rejection, duplicate gate, completion reset and subsequent scene cycle passed with tools/Test-Navigation.ps1.
- Scene/runtime scripts prepared in staging pending editor installation. Unity compilation and visual verification not yet performed.
- Ruling: integrated PauseMenu and return-zone UI into SceneView to keep prototype small; no independent combat/world-interaction subsystem needed yet.
- Implementation completed in Nightfall/Assets; staging retained as ignored temporary preparation data.
- Final Unity test run: 5 passed / 0 failed. Visual captures and independent code review completed; missing overview return button fixed.
- Ruling: static pose is sufficient for this flow-first prototype; precise finger grip and idle animation remain visual polish.
- Ruling: build through a compiled editor menu after domain reload, avoiding a confirmed PipelineEval assembly metadata exception. Windows build succeeded.
- Standalone exe launched and hideout entry verified. User activity detected; stopped UI input and left player open. Remaining manual checks documented in verification.md.
- Reviewer-deferred behavior: final pose visually checked in executable; standalone launch/hideout checked; physical movement/focus and map-return E remain manual verification limits; combat excluded by approved scope.
