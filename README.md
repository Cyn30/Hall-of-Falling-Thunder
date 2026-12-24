# Hall of Falling Thunder · 坠雷之殿

**Third-person action puzzle level** · Unity 2022.3.51f1c1 · Windows · Single player

A sealed well stands at the center of a ruined temple. To open it, the player learns to aim lightning at statues. In the chamber below, the statues become weapons. The puzzle changes from *where to aim* to *when to strike*.

![Two stone statues channel lightning into the guardian as the player closes in.](Images/guard.jpg)

**My role** — I designed the level layout, encounter pacing, puzzle rules and gameplay scripting. I built the level in Unity using third-party art, effects and gameplay foundations credited below.

[Level walkthrough](#level-walkthrough) · [Scripts](#gameplay-scripts) · [Controls](#controls) · [Asset credits](#third-party-assets-and-licenses)

## Level walkthrough

### 1. Find the way down

I placed the sealed well on the player's first route through the courtyard. From there, three raised platforms offer different sightlines to the statues. Each crystal can light any unlit rune, so players can explore without memorizing pairs. Once all three statues are active, three lightning strikes draw attention back to the well. The last strike opens the cover.

![A crystal beam aimed at a triangular rune across the courtyard.](Images/crystal.jpg)

### 2. Choose the last pressure plate

Four plates surround the guardian. Each stays lit once stepped on, and they work in any order. The fourth plate triggers two seconds of channeling, followed by a three-second stun that drops the guardian's shield.

The last plate is a positioning decision. Finish across the arena and much of the opening goes into closing the distance. Leave a nearby plate for last and the player can start moving in as the beams converge. The plates reset after the discharge, so a missed opportunity can be retried.

### 3. Cross the lightning pool

| Align five rings | Time the crossing |
| --- | --- |
| ![Rotating rings with moon phase markings.](Images/puzzle.jpg) | ![Moving stone platforms above the lightning pool.](Images/platform.jpg) |

Solving the wall puzzle sets three platforms in motion. Falling into the pool returns the player to the bank with full health. The rings stay solved and the platforms keep moving. The next attempt starts with a jump.

Beyond the pool, lightning breaks open a stack of crates, revealing a switch. A brief camera cut shows which distant door has opened. The final passage leads to the Thunder Core (雷魄).

<details>
<summary>View the 14-step route map · contains puzzle spoilers</summary>

![Chinese route map showing the courtyard, underground chambers and final altar.](Images/route.png)

The original route map uses Chinese labels and was prepared with assistance from Claude. Nodes 1–6 cover the courtyard, 7–8 the guardian and crystal room, 9–10 the pool, and 11–14 the return passage and altar.
</details>

## Gameplay scripts

The [Scripts](Scripts) folder contains selected project scripts. They depend on Unity scene bindings and Game Kit components. This public repository is a portfolio and code walkthrough. It does not contain a standalone Unity project or downloadable build.

| System | Where to start |
| --- | --- |
| Beam targeting | [StatueCrystalBeam.cs](Scripts/StatueCrystalBeam.cs) detects rune hits and counts distinct statues. [WellCoverLightning.cs](Scripts/WellCoverLightning.cs) sequences the well opening. |
| Guardian encounter | [LightningPressureTile.cs](Scripts/LightningPressureTile.cs) records plate state. [GuardRuneCircuit.cs](Scripts/GuardRuneCircuit.cs) coordinates the beams. [LightningGuardStun.cs](Scripts/LightningGuardStun.cs) handles the temporary vulnerability. |
| Ring puzzle | [WallCylinderPuzzle.cs](Scripts/WallCylinderPuzzle.cs) manages the close-up camera, ring positions and platform activation. |
| Final pickup | [PlanetPickupTeleport.cs](Scripts/PlanetPickupTeleport.cs) handles interaction, lightning, fade and teleportation. |

## Controls

| Action | Input |
| --- | --- |
| Move / look | WASD / mouse |
| Jump / attack | Space / left mouse button |
| Aim a crystal | A and D for yaw, W and S for pitch |
| Enter or exit the ring puzzle / collect the core | E |
| Rotate a ring | Click the ring or press 1–5 |

## Third-party assets and licenses

Credits identify the resources used in the level. The project does not grant rights to the underlying third-party assets. Asset names follow the publisher listing when available. Otherwise the table uses project folder names.

| Resource | Contribution | Source and license notes |
| --- | --- | --- |
| [Unity Learn – 3D Game Kit](https://assetstore.unity.com/packages/templates/tutorials/3d-game-kit-115747) | Movement, combat, enemies, platforms and temple environment | Unity Technologies. Free listing under the [Standard Unity Asset Store EULA](https://unity.com/legal/as-terms). |
| [Unity Starter Assets](https://assetstore.unity.com/packages/3d/characters/first-person-third-person-character-controllers-196526) | Third-person Armature model and textures | Unity Technologies. The free store listing points to the [Unity Companion License](https://unity.com/legal/licenses/unity-companion-license). The imported version’s original terms were not bundled with the project. |
| AP | Ring meshes, moon phase symbols and click sound | [爱给网](https://www.aigei.com/about/license), recorded in the project notes. AP is a folder name. The exact item and license are unverified. |
| FX | Lightning and ring effect meshes | [爱给网](https://www.aigei.com/about/license), recorded in the project notes. FX is a folder name. The exact item and license are unverified. |
| Magic Effects Lightning Vol. 01 | Lightning strikes, charging and orbiting effects | Scripts carry © 2013–2014 Luke Light&Magic. No redistribution grant was found in the package. |
| Rain Storm Effects | Lightning script, thunder and rain audio | Project package name. Publisher and license unverified. |
| ProximityEffects / RockLightning | Proximity and rock lightning effects | Project folder names. Origin and licensing unverified. |
| Noto Sans SC | Chinese dialogue and interaction prompts | [SIL Open Font License 1.1](https://openfontlicense.org/open-font-license-official-text/), as recorded in the bundled OFL.txt. See [the font notice](Notices/NotoSansSC-OFL.txt). |

Screenshots are from the project’s gameplay capture. The repository excludes the original asset packs, models, textures, fonts and audio files. For licensing questions, consult the original publishers.
