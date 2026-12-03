---
layer: release
status: living
---
# Unity.Rea.Ricochet — Release charter

> The one finish line this repo is working toward. Every open ticket in this repo sits under one of the epics
> below, and every epic is part of the milestone. Work that does not fit is out of scope until this milestone is
> reached (owner, 2026-11-27, MAT-T319).

## 1. What this is
A faithful Unity 6 rebuild of the 2013 GameMaker game *Ricochet* (turn-based bounce-shot artillery for up to eight
tanks), with real networked multiplayer in place of the original's hotseat rooms (BIBLE §1–§2).

## 2. The milestone: Unity.Rea.Ricochet faithful port {#milestone}
- **Milestone:** MS-49, "Unity.Rea.Ricochet faithful playable port"
- **Published means:** one Release Windows player at `<Release folder>\Unity.Rea.Ricochet\`
  (internal; not on a store).
- **The natural stopping point:** every room of gmlricochet plays as the original did in the built player (verified
  by a real play-through, not by reading code), online play works by IP and by code, and the Release player is deployed.
  The owner rule holds: resurrect the original faithfully, fix bugs only, never change the gameplay.

## 3. Done when (acceptance checks)
1. build — `run.ps1 -Redeploy` (or /release) builds the Release Windows player clean on main.
2. exists — `<Release folder>\Unity.Rea.Ricochet` holds a player that launches.
3. harness — the `-autowalk` play-through reaches every room and RECONSTRUCTION §7 records no open gap.
4. signoff — the owner plays a match end to end (menu, players, a match, endgame recap).

## 4. Epics, in priority order
| Priority | Epic (ticket) | What it delivers | Features |
|---|---|---|---|
| 900 | U.RICO-T176 Faithful port | Room parity and a verified play-through | U.RICO-T177 Room parity fixes (990), U.RICO-T178 Parity play-through (980) |
| 800 | U.RICO-T179 Online play | Join by code over Unity Relay | U.RICO-T180 Unity Cloud Relay link (890), U.RICO-T181 Join by code (880) |
| 700 | U.RICO-T182 Windows release | Deployed players, CI, owner sign-off | U.RICO-T183 Release player deployed (790), U.RICO-T184 Unity CI gate (780), U.RICO-T185 Owner sign-off (770) |

## 5. Out of scope (not before this milestone)
Nothing is merely deferred: MS-49 is the finished product (`docs/SPEC.md` §7). The permanent exclusions (the gameplay
spikes behind data flags, anything the original did not have, the kit menu layout over the arena, mobile, console and
store builds) are on the spec's **Never in the product** list, §2.2.

## 6. Current verified state
- Every room and system of the original is built; RECONSTRUCTION §7 is the room-by-room record (U.RICO-T161, T163).
- The `-autowalk` player hook exists (U.RICO-T146) and its first run found three mismatches (T166–T168).
- The shared run menu deploys one flat Release player to `<Release folder>\Unity.Rea.Ricochet` (a76cb25, MAT-T312; Release-only since MAT-T550); it has not been redeployed there yet.
- Online by IP works; by code waits on the Unity Cloud Relay link (U.RICO-T62, owner action, in progress).

## 7. Decision record
- 2026-11-27 — charter drafted from README/BIBLE/RECONSTRUCTION/tickets; Legion vote: Approve, plurality quorum reached, 5/9 voters answered, all Approve; no dissent (the rest had no provider key).
- Triage: 9 open (besides this job ticket U.RICO-T175) -> done 0, duplicate 0, wont-do 0, kept 9 (U.RICO-T173 bughunt reworded to a bounded fix-bugs-only task; U.RICO-T62 left untouched, in progress); new tasks 1 (owner sign-off).
- 2026-11-30 — MAT-T360 consolidation: 20 open → done 0, superseded 0, wont-do 0, kept 20; spec: built 36, active 10,
  next milestones 0 stories (MS-49 is the finished product). The complete product is in `docs/SPEC.md` (MAT-T379).
