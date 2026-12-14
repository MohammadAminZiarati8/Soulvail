# .amh

This folder is written by Auto Meta Harness, the orchestrator that builds this product with Claude Code.
Everything here except `logs/` is committed with the project.

| path | content |
| --- | --- |
| `requirements/` | the imported requirement documents (`requirements.typed.md` = the typed text; Word, Excel and PowerPoint files have a Markdown conversion next to them; folders and `.zip` archives keep their structure in a subfolder) |
| `stack/` | the technology review: Claude's decision and the conversation (`decision.md`, `review.json`) and the files the user attached (`attachments/`) |
| `blueprint/` | the product's blueprint: what the product is, what it always has, its surfaces, what a user meets there, the paths and the look (`blueprint.md` to read, `blueprint.json` once approved, `review.json`) and the files the user attached (`attachments/`) |
| `product-profile.json` | the approved decision: platforms, markets and the technology per area with the user's words and convention files |
| `analysis/` | the analysis rounds (`round-N.md` / `.json`) and the user's answers (`answers.md`) |
| `requirements.final.md` | the consolidated specification after the questions were answered |
| `decisions.md` | append-only log of decisions, assumptions and plan revisions |
| `plan.json`, `plan.previous.json`, `plan.imported.md` | the plan (phases and tasks), the plan before its last revision and, for imported projects, the original phasing |
| `tasks/`, `progress.md`, `STATE.md` | task specs and reports, progress, where the project is right now |
| `archive/` | the state of earlier projects on this repository, one folder each (a new round of work archives the previous one) |
| `logs/` | session logs (not committed) |

Change the technology and the answers through Auto Meta Harness; the other files are regenerated.
