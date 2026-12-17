---
name: game-ui-consistency
description: Align Eclipside UI with established visual and interaction patterns across related screens.
---

# Game UI Consistency

Compare the target with the closest shipped screens that serve the same purpose. Inspect their scenes and prefabs alongside rendered evidence when available. Extract the actual fonts, sprite treatments, spacing, button states, icon meanings, focus cues, and back behavior relevant to the task.

Identify the asset or prefab that owns each shared pattern before changing it. Check other callers before editing a shared asset. Prefer existing components or variants when they express the same meaning. Preserve deliberate differences such as a combat warning that needs greater prominence.

For a consistency audit, cite the target and the reference for each discrepancy. For a consistency edit, check the target and any sibling screens affected by the shared change.
