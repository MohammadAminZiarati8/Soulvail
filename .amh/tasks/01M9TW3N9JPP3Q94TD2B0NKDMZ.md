---
id: 01M9TW3N9JPP3Q94TD2B0NKDMZ
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDMQ
index: 7
slug: document-local-axe-master-review
title: Document the local Axe Master review route
stage: docs
acceptance:
  commands: []
  checks:
    - README provides reproducible normal and accelerated review routes, both
      casting controls, the 29-point build and the stage-26 Continue procedure.
    - Docs/Characters.md describes the delivered Beastmaster and Axe Master
      accurately, with the original Hound, six skills, twenty ranks and disabled
      third slot.
    - Relative links resolve, documented outcomes agree with the Editor review,
      and remaining limitations are retained.
    - Only the assigned documentation changes, with existing private and
      third-party licensing preserved.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDMY
requires: []
touches:
  - README.md
  - Docs/Characters.md
resources: []
parallelSafe: true
estimate: xs
filesHint:
  - README.md
  - Docs/Characters.md
needs: []
needsUserInput: false
evidence: []
---

# Document the local Axe Master review route

## Goal
Give the owner concise, accurate instructions for reviewing the completed Beastmaster specialization in Unity using the evidence gathered by t47.

## Scope
Update `README.md` and the applicable Beastmaster sections of `Docs/Characters.md`. Keep the documentation specific to the delivered path and local development review.

In README, document the pinned Unity Editor version, opening `Assets/_Project/Scenes/Boot.unity`, entering Play Mode and using the existing landscape Game view. Explain the ordinary Heroes → Places → Play route, Beastmaster's existing eligibility, banking skill points, level-10 preview, free level-11 choice and obtaining the first active and passive. Mention pointer controls, WASD and Space.

Provide a short accelerated walkthrough using Test start (dev), Jungle or Sunscar stage 25, level 30 and 29 unspent points. Show how nine base purchases and the twenty path ranks complete the build. Include the active and passive names, the two stages of control through the battle arc and Pause → Skills, tap versus hold, Wild Swap, status indicators and where to inspect rank details.

Explain the normal non-final clear, gate, stage-26 arrival, Quit and Continue sequence. State that Test Start shares ordinary profile, rewards and checkpoints, that a saved purchased path rank identifies the specialization, and that temporary attacks and buffs do not return. Explain the fresh choice after a finished attempt. Link to `Docs/plan/AxeMasterReview.md` for the observed results, focused local checks and any remaining limitations.

In `Docs/Characters.md`, remove the obsolete claim that the currently playable Beastmaster is unbuilt where it conflicts with the delivered feature. Bring the Axe Master description into agreement with the verified six skills and 4/4/3/3/3/3 rank distribution, gates, retained original Hound, cyan identity, automatic triggers and ranked Continue behavior. Keep unrelated designs and future paths untouched, clearly retaining the disabled third slot. Avoid broad documentation rewrites and changes to licenses, runtime code or assets.

## Directives
Retain the Existing single Unity project with Git base branch main and Existing private project licensing. Document the existing Unity Editor 6000.3.23f1 Play Mode review procedure and the approved local-only delivery scope.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> a game that is developing by unity.
> at the end i will check this new feature in unity.
> so no google play or server here. we are just in developing stage.

## Conventions
Follow `AGENTS.md`, `CLAUDE.md` and `Docs/Architecture.md` §§7, 10.3, 12 and 15. Use `Docs/Characters.md` §§3.6–3.7 as the content reference, reconciled with `.amh/requirements.final.md`, `.amh/decisions.md` and `.amh/blueprint/blueprint.md`. The approved main-only instruction supersedes the earlier branch workflow. Keep the instructions consistent with the implemented landscape campaign and existing local tooling.

## Acceptance
Check the walkthrough against t47's actual results, the ranked catalog and the current Editor panel. Verify the 29-point arithmetic, gates, checkpoint conditions and all relative links. Include only commands and review steps supported by the project. Preserve reported limitations and distinguish automated checks from gameplay observations. The owner should be able to reproduce both review routes without an account, hosted service, publishing setup or additional debug UI.

## Hints
Read `Docs/plan/AxeMasterReview.md` produced by t47 and `.amh/context/repo-map.md`. Verify the instructions against `ProjectSettings/ProjectVersion.txt`, `Assets/_Project/Game/Presentation/TestStartPanel.cs`, `Assets/_Project/Core/Save/TestStart.cs`, `Assets/_Project/Data/Characters/Beastmaster.asset` and `Assets/_Project/Data/Paths/AxeMaster.asset`. Keep README concise and link to the detailed character reference and review evidence. Preserve third-party asset and package license notices and avoid claiming distribution rights or device certification.
