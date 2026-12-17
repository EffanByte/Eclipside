---
name: game-ui-ux
description: Design how players move through and operate Eclipside game UI, including input, focus, feedback, and recovery.
---

# Game UI UX

Start from the player's goal and context on arrival. Trace entry actions, initial focus, primary action, cancel or back, and focus restoration to the opener. For overlays, specify who owns input and whether gameplay continues underneath. Derive supported devices from the project and target screen.

Map each relevant state to an available action and feedback. Cover disabled options, empty results, pending requests, and failure recovery where they apply. Check whether repeated input can trigger duplicate actions and whether rapid input-device switching can strand focus or leave stale prompts.

Deliver a flow or screen specification with observable acceptance criteria. For example, define where selection goes when the selected inventory slot disappears.
