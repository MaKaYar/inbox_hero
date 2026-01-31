# Inbox Hero: Office Roguelite (Docs Pack)

This folder contains the data-driven design docs + starter content used by the Unity implementation.

## Folder contents
- `GDD.md` — mini game design doc (rules + MVP)
- `DataSchema.md` — JSON contract for content
- `tasks.json` — task definitions (inbox items)
- `cards.json` — player card definitions
- `perks.json` — passive perk definitions
- `bosses.json` — boss events
- `content_guidelines.md` — how to add content safely (balance + style)
- `agent_prompts_unity.md` — ready-to-paste Cursor agent prompts for Unity

## How the Unity project should load this
Recommended: put these JSON files in `Assets/StreamingAssets/`.
At runtime load via `Application.streamingAssetsPath`.

### Suggested Unity paths
- `Assets/StreamingAssets/tasks.json`
- `Assets/StreamingAssets/cards.json`
- `Assets/StreamingAssets/perks.json`
- `Assets/StreamingAssets/bosses.json`

## Quick MVP checklist
- Playable loop: Menu → Run (10 turns) → Win/Lose
- Data loads from JSON (no hardcoded card/task logic)
- Deterministic RNG with seed for debugging
- Basic saves: settings + unlocked perks (optional)

## Versioning
This docs pack: **v2**
