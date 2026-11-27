# Inventory implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task.

**Goal:** Deliver a 5×10 backpack and immediate-opening searchable containers with thirty items.
**Architecture:** Pure C# catalog, grid and reveal queue; Unity interaction component coordinates input and an overlay grid window. Static session backpack survives scene transitions; scene containers reset per map visit.
**Tech Stack:** Existing Unity 6, C#, uGUI, Input System.
**Spec:** docs/superpowers/specs/2026-11-15-inventory-design.md

## Constraints / review focus
No lost or duplicated items on failed placement or cancellation. Hidden items cannot be selected. R/UI clicks must not reload/fire. F opening a box cannot also exit. Closing freezes search and preserves progress. Unknown items never expose names or rarity early.

- [x] Catalog of 30 items; pure grid placement/rotation/atomic transfer and reveal queue; failing then passing focused tests.
- [x] Grid overlay: pointer pickup/drag/drop, R rotate, ghost placement, details, cancellation and reveal progress.
- [x] World containers and Tab/F interaction; SceneView input gates, weapon mouse-release latch; session persistence.
- [x] EditMode and PlayMode regression; inspect initial/partial/full UI, build v04, document controls and catalog.

Implementation proceeds natively in the existing checkout. No purchase or external publication.
