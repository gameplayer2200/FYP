# 平面相位潜行 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use executing-plans to implement task-by-task. Steps use checkbox syntax for tracking. User has approved the design; native execution in this session.

**Goal:** Replace generic rotation/battery recharge with true 3D-to-2D sticker unfolding that grants bounded, useful phase-stealth.

**Architecture:** Pure C# TopologicalUnfold poses existing renderer transforms; BatterySystem owns one static phase gate consumed by damage/tick; EnemyGhoul respects gate; controller and standalone prop share same math.

**Tech Stack:** Unity 2022.3 C#, MCP dynamic compile/play inspection.

**Spec:** docs/superpowers/specs/2026-12-28-dimensional-phase-design.md

## Global Constraints
- 54 actual sticker transforms, 26 cubie bodies hidden only during unfolding; no glass cabin in prefab.
- 3 charges; one consumed per unfold; inspect time does not tick; active first-person duration 8 s.
- No battery recharge; expiry/fold/sale closes gate.

## Review Focus
- Pause must not consume phase time; inspect likewise.
- Expired phase must immediately allow normal damage again.
- Repeated F during long unfold must reverse without corrupting original transforms.

### Task 1: Core unified phase gate
- [ ] Add BatterySystem static owner-counted gate methods Enter/Exit/IsActive and reset; guard TakeHit, Drain, Update drains; EnemyGhoul CanSeePlayer returns false and drops chase while active. Verify compile then Play battery40 TakeHit/Drain unchanged active, restored -20 after exit.

### Task 2: True topological unfold helper
- [ ] Create World/VerificationWing/TopologicalUnfold.cs plain class: captures54 sticker local poses +26 body renderers, maps direction+cubie positions to 9x3-3x9 cross; SetFlat/Tick lerps local/world poses. Verify compile, 54 targets 26 bodies, six face groups each9.

### Task 3: Integrate controller and standalone prefab, remove recharge
- [ ] FreeTwistPalmInspect: remove PalmResonance* recharge fields, use charges3 for unfolding; F unfolds or folds; close with flat arms phase8s and shows compact net charm; LateUpdate tick expiry. Standalone AnomalyRubiksCube same. Save prefab no cabin, static scene no dirty. Verify build.

### Task 4: Runtime acceptance
- [ ] Play instantiate prefab, pickup, F unfold, sample flatness/rot/positions; screenshot mid/final. Battery40: active TakeHit,Drain,Update drains unchanged; enemy CanSee gating; inspect time frozen; close counts down; expiry damage restored; charges decrement; fold back cancels; sell300; no console errors; stop/save/docs.
