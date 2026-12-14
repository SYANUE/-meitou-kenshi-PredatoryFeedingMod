# PredatoryFeeding

Stand-alone hold-right-click feeding for MeitouClient: a player character (or a player-squad animal) walks to a corpse, an
unconscious victim or a restrained/caged captive, eats it, and regains hunger while the body loses real flesh and limbs.
Extracted from Playable Hivers' Fogmen feeding, with its own settings page.

Requires **MeitouClient >= 0.27.1**. The original Kenshi cannot run code mods.

## What it does

| Setting | Meaning |
|---|---|
| Enable predatory feeding | Master switch. Off: no `Feed` row anywhere, and ongoing feeding stops. |
| Feed on corpses | Hold right-click a non-robot corpse. |
| Feed on the downed | Hold right-click an unconscious, restrained or caged non-robot victim. |
| Only the listed races may feed | Off by default: every character that starves may feed. On: the allow list below applies. |
| Races that may feed (; separated) | The allow list. Default: the words the game names Fogmen (Deadhive) and Cannibals with. |
| Fill / Write | Re-fill the lore default, or write every loaded race and whether it may feed to the log. |
| Feeding speed (x) | 0.05-3.0, how fast flesh and limbs are consumed (about 0.15 = vanilla pole). |
| Hunger per flesh (x) | 0.25-3.0, hunger restored per point of flesh. |
| Feeder picks up blood | Victim-coloured blood on head, chest and arms, drying and washing off. |
| Blood buildup / dries away | 0.25-5.0 each. |
| Log feeding | One log line per feeding start/end. |

The allow list matches a race by its shown name, its record name or its record id, by substring, ignoring case and
character width. Mod-added races are in the same catalog, so typing `MyCannibalRace` works for them too.

### Player-squad animals (0.1.2, menu fix 0.1.3)

A player-owned animal that can eat (race `hunger rate` above 0) gets the same `Feed` row: select the animal, hold
right-click a corpse/downed target. It walks over and plays its own skeleton's `eat` clip. This includes dogs, wolves, beak
things, spiders, goats, bulls, garru, turtles and anything else with a hunger rate; the same whitelist switch and race list
apply to them (`骨犬` / `Bonedog` matches its race id or any part of its name).

0.1.3 fixes the 0.28.x menu rule that keeps only the original's animal orders (attack, follow, bodyguard, smash) when the
selection is all animals. That filter dropped every code-mod row, so a lone dog had no menu on a corpse at all. The mod now
patches the caption-to-order lookup (`ContextMenuWindow.OrderOf`) so its `Feed` caption gets one of those accepted numbers;
the row then shows for animals-only selections, and all other rows are unchanged.

Animal targets also work: an animal that is down (corpse, out cold, playing dead) can be eaten when either target switch
allows it. The snapshot has no dead flag for animals, so the row shows for any downed animal and `FeedSystem` decides
whether it is a corpse or an unconscious victim. A player-faction animal is not offered as a target from the menu (a dead
pet cannot be told apart from a knocked-out one there); the system itself still accepts a dead one.

Behaviour otherwise follows the vanilla engine: `LiftItem`-free, the eating job is the game's own `BeingEaten` path, so
stealth, crime (eating a lawful faction's people is an Assault), screaming, dismemberment and the Fogman eating sounds all
behave as in the base game. Feeding never eats robots or living player-faction members; a player animal does not create a
crime report (the engine refuses an animal culprit).

## Install

1. Copy the `PredatoryFeeding` folder into `Kenshi\mods\`.
2. Tick it in the launcher.
3. Settings -> Mods -> Predatory feeding.

`meitou.json` declares `playable-hivers` incompatible: both mods would offer a `Feed` row and fight over the same task, so
disable Playable Hivers while this one is on.

## Build

```
.\build.ps1                 # builds, stages to out\, installs into Kenshi\mods, enables in mods.cfg
.\build.ps1 -NoInstall      # build + stage only
```

The project references the installed Meitou assemblies from `%LOCALAPPDATA%\Meitou\launcher.json`'s `InstallFolder`.
Pass `-InstallFolder` / `-Version` / `-KenshiPath` to override.

## Notes

- Task type `400003` is reserved by this mod (`400002` belongs to Playable Hivers).
- Feeding assignments are saved in the save's mod data (magic `PFD1`), so a save made mid-meal resumes it.
- The bloodspatter is display-only: it never touches `MedicalState` or the simulation hash.

## Versions

- `0.1.3` — the `Feed` row now survives the game's animals-only selection filter (`ContextMenuWindow.OrderOf` patch); built
  against Meitou 0.28.2.
- `0.1.2` — player-squad animals can feed; downed animal targets; animal eat clip via `ActionClip`; no crime report for
  animal feeders.
- `0.1.1` — race whitelist switch (off by default); default list `Deadhive; Cannibal` / `僵尸蜂巢族; 食人族`.
- `0.1.0` — first release.
