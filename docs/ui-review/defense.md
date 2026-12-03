# Interface review: Defense

The player, 3 December 2026: "please review all the current uis you have created for improvements like these. however, you
don't only have to change for the sake of changing something, it should be an improvement and where things are already
looking good and up to the standard, you can keep as is", and "ideally always use existing game images when possible".

This group covers the defense window: the Defenses page (with its defense lines and plans), the defense planner that
opens while a plan is placed, and the Hired help page with its request windows (guards and escorts, bounties, work and
skills, the world and goods). The preview is `docs/ui-review-defense-preview.png`
(`python3 Tools/ui_review_defense_preview.py`). The checks are in `Tools/Tests/UiReviewDefenseTests.cs`.

## Verdicts

| Page or window | Verdict | What and why |
|---|---|---|
| The defense window (`UI/MainTabWindow_Defenses.cs`) | keep | Two views as tabs with their icons, each with the view header and its "?" to the Almanac. Nothing in the shell names a thing. |
| Defenses: the map (`UI/DefensePanel.cs`, the map card) | keep | A drawn map of the ways in, the gaps and the gates with a legend and click-to-go. Already a picture, not words. |
| Defenses: where they come from | improve | Each narrow place was one long sentence ("To the north: a gap, 3 wide. About 4 in 10 raids would pass it. Covered by ..."). Each gap is now a row: where and how wide, ten marks for how many raids in ten would pass it, and its state as a pill (held by a line, a gate, open), the old sentence as its tooltip. The sentences about the edges stay. |
| Defenses: what you face | improve | The hostile peoples were names inside a sentence, and every threat had the same small dot. The peoples are now chips with their icon in their colour (each a link to its card), and each threat has the game's own picture: the threat letter for the raids' size, a transport pod for drop pods, the mortar for sieges, the mine designator for sappers, the mechanoids', insects' and entities' own faction icons, the wastepack. |
| Defenses: enemies on the land (`Services/BountyPanels.cs`) | keep | Already the enemies by portrait or icon, their people as a chip, pills for days and walled in, and the bounty's act. |
| Defenses: who fights | improve | Three sentences of counts and names. Now one bar of ranged, melee and no weapon (each with the game's own weapon icon), the fighters as small portraits ringed by how they fight (ranged, melee, no weapon in soon's colour; their weapon in the tooltip, a click opens their card), and the best shot and best in close each as their portrait chip (a link), their weapon by its own icon in its material and their skill. The longest reach stays a sentence. |
| Defenses: what stands already | improve | Counts in sentences. Now chips with the colony's own commonest wall, door, turret, piece of cover, trap, embrasure and mortar (any mod's, in its material; a base game one when the colony has none) and how many stand; walled in or not as a pill; the share of the outer wall that is two thick as a meter. |
| Defenses: how it's commonly done | keep | General advice in a few lines; nothing in it is a thing with a picture. |
| Defense lines (`UI/DefenseLinesPanel.cs`) | improve | A line's state was only its card's edge colour and a sentence at the foot. The header now has the verdict as a pill (holds well, holds, close, would break) and the aim's button carries the aim's own picture (a door, sandbags, a turret, a great bow). A folded line shows its steps as marks. The strength bar was one fill: it is now the parts it is made of (people, turrets, traps) with the raids' size as a mark, and under it the line's fighters by their faces and its turrets and traps by their own icons with their counts. The ladder, steps, notes and acts stay as they were. |
| Defenses: advice | keep | Level pills with the warning icon, the level's colour on the edge, acts greyed with why, the marshal by their portrait. Up to the standard already. |
| Defenses: weapons and clothes for each colonist (`Weapons/WeaponPickUi.cs`, `Apparel/ApparelPickUi.cs`) | keep | Already item portraits and the colonists' faces. |
| Defenses: defense plans | improve | Each plan's contents were a comma line ("Contains: 6× wall, 2× sandbags"). They are now chips with each piece's own icon in its material and its count. A plan that can't be built yet keeps its reason line. |
| Defense planner (`Defense/Window_DefensePlanner.cs`) | improve | The costs were coloured text lines and the colours were made in the window. Costs are now chips (the material's icon, what the plan takes, what the colony has, a red foot when short, amber when only just), as in the room planner. Each part's row shows the building in its chosen material with its name as a tooltip. "Another plan" lists each plan with its picture. The colours are the kit's tokens. The window keeps the game's own buttons, as a game-owned window. |
| Map labels (`Defense/DefenseOverlay.cs`) | keep | The game's own map labels over the cells. |
| Turning a plan (`Defense/RotateControls.cs`) | keep | The game's own rotate buttons with their keys. |
| Naming a line (`Dialog_NameLine`) | keep | One text field in Rimfolk's frame. |
| Hired help: the tiles (`Services/HiredBoard.cs`) | keep | Three groups of tiles, each with its icon, price from as a silver chip and its act greyed with why not. The guard, escort and bounty tiles use Rimfolk's glyphs as the work has no thing of the game's. |
| Hired help: the chips (`Services/HiredUi.cs`) | improve | The hired chips drew the game's square frame in both looks, unlike every other chip in the kit, and measured their words each frame. They now follow Rimfolk's look (rounded, raised) like the kit's chips, with their widths kept. |
| Hired help: guard, escort and bounty cards | improve | These came before "Looks matter". Work and world cards show their steps; guards and escorts on the road showed nothing on the right. They now show their steps (taken, on the road, on watch; taken, at the gate, away) until the term and spirits take over. A bounty's card had the hunters but not the hunted: it now shows its steps and the enemies by portrait or icon, those dealt with ticked off, with how many are left. Bug: the bounty's card was 96 px tall and its pay chip sat under its foot; it is now as tall as a guard's card. |
| Hired help: requests and lately | improve | The work's game icons (a wall, the harvest designator, medicine) were tinted gold in a request and grey in the lately rows, where the tiles show them in their own colours. They now keep their own colours in both, Rimfolk's glyphs in the heading's colour. A bounty request now shows the enemies it is about by portrait, beside its steps. |
| Hired help: work and skills cards (`Services/HandsBoard.cs`) | keep | Already the band, skill chips, materials short as chips, a progress bar, students and animals, made after "Looks matter". |
| Hired help: world and goods cards (`Services/WorldBoard.cs`) | keep | Already a world-map sketch, steps, goods and pieces by their icons, an "along" meter. |
| Hiring guards or an escort (`Dialog_Hire`, `Services/HiredWindow.cs`) | keep | Count cards, living choices by the campfire and the bed, a silver chip and the price as a stacked bar, the peoples with their likelihood as dots. |
| Asking for work and skills (`Dialog_HireHands`, `Services/HandsWindow.cs`) | keep | The same form, with skill chips and materials as chips. |
| Asking for help with the world (`Dialog_HireWorld`, `Services/WorldWindow.cs`) | keep | The same form, with a sketch, goods and pieces by their icons and the quality odds. |
| Posting a bounty (`Dialog_Bounty`, `Services/BountyWindow.cs`) | keep | Enemies by portrait, the peoples with their likelihood, the silver chip and the price bar. |
| A bounty's offers (`Dialog_BountyOffers`) | keep | Steps, each offer with its people's chip, skill chip, quality pill and pay as chips. |

## What changed

- `Source/ColonyCouncil/UI/UiKitDefense.cs` (new, `DefenseUi`): the drawing shared by the Defense window.
  - Pictures: the colony's own building of a kind with a base game fallback (`Standing`, `Fallback`), a line's aim
    (`AimPicture`), each threat by the game's own picture (`Threat`: the big threat letter, the transport pod, the mortar,
    the mine designator, the mechanoids', insects' and entities' faction icons, the wastepack). Textures loaded once and
    softly.
  - Forms: a gap as a row (`GapRow`, its pill colour in `GapColor`), the fighters' faces ringed by how they fight
    (`FighterFaces`, `FightColor`, `FightIcon`), a verdict's pill (`VerdictWord`, `VerdictColor`), a line's strength as its
    parts with the raids as a mark (`PartsBar`), a bounty's hunted by face or icon with how many are left (`Hunted`).
- `Source/ColonyCouncil/UI/DefenseLooksMath.cs` (new, pure, linked into the tests): the gap's marks and state, how a
  colonist fights, the bar's widths, a line's parts as shares, the verdict's tone and word, the kinds of standing
  defences, the commonest of a kind, the outer wall's tone, the hunt's step, how many are left, how many faces fit.
- `Source/ColonyCouncil/Defense/DefenseSurvey.cs`: the survey keeps who can fight (`fighterPawns`) and each kind's
  commonest building with its material (`commonest`), counted with the survey once a game hour. Neither is saved.
- `Source/ColonyCouncil/Defense/DefenseLineFacts.cs`: a line's facts keep its fighters (`fighterPawns`) for their faces.
- `Source/ColonyCouncil/UI/DefensePanel.cs`: where they come from, what you face, who fights and what stands already as
  described above, built in the page's model once a second; each fact line with the game's picture of what it is about
  (a dot where none); a plan's pieces as chips. The old sentences are the tooltips.
- `Source/ColonyCouncil/UI/DefenseLinesPanel.cs`: the verdict as a pill and the aim's picture in a line's header; a folded
  line's steps as marks; the strength as its parts, with the line's fighters' faces and its turrets and traps as chips
  under it (made once for each review).
- `Source/ColonyCouncil/Defense/Window_DefensePlanner.cs`: the costs as chips (made at most twice a second), each part's
  building in its chosen material, "Another plan" with each plan's picture, the colours as the kit's tokens.
- `Source/ColonyCouncil/Services/HiredUi.cs`: the chips in Rimfolk's own look with their widths kept; `KindTint` for a
  kind's icon.
- `Source/ColonyCouncil/Services/HiredBoard.cs`: a bounty's card as tall as its pay, with the hunt's steps and the
  hunted; guards and escorts on the road or waiting with their steps; the kinds' icons in their own colours in
  requests and lately; a bounty request's hunted beside its steps.
- `Languages/English/Keyed/Rimfolk_Defense.xml`: bug, the fighters' count said "1 have no weapon."; it now says "Without
  a weapon: 1.", right for any number.
- `Languages/English/Keyed/Rimfolk_UiReview_Defense.xml` (new): the gap row's words (its width before what it is, so a
  cut in a narrow column keeps it), the hostile peoples' caption, the bar's parts, the best two's captions, each kind of
  standing defence, walled in or not, the outer wall's meter, the verdicts, a folded line's row, how many are left.
- `Tools/Tests/UiReviewDefenseTests.cs` (new, in `Program.cs`; `DefenseLooksMath.cs` linked in `Tests.csproj`): the math,
  and a source check for each change (the game's picture is used, the form is drawn, the fallback is kept, nothing new
  is saved, every key is used and present).
- `Tools/ui_review_defense_preview.py` (new) writes `docs/ui-review-defense-preview.png`: before and after strips of the
  page's left column, a line's card and a folded line, a plan's card, the planner's cost and hired help.
- `Tools/preview_icons.py`: names for the defences and threats (sandbags, barricade, granite wall, mini-turret,
  autocannon, mortar, spike trap, transport pod, wastepack, recurve bow, the mechanoids, the insects, the pirates); the
  short bow and great bow now take the game's texture first (the wiki's "Short bow.png" and "Great bow.png" are
  screenshots).
- `Tools/services_preview.py`, `Tools/services_work_preview.py`: the game's own icons through `preview_icons.py` (silver,
  a campfire, a bed; a wall, the harvest and tame designators, medicine, a textbook, a short bow, wood, stone blocks,
  steel, corn), with the drawn stand-ins as the fallback; the escort's card shows its steps. Both images drawn again.

## Left as it was

- The map card's colours (`DefensePanel`, `CRock` and the rest) are made in the page: they are the drawn map's own
  palette (rock, open ground, home, water, walls, doors), not the kit's tokens. Left.
- `DefenseUi.Hunted` builds each target's label for its tooltip every frame; a bounty has a handful of targets, so it was
  left.
- The bow and sword in the fighters' bar are the game's thin weapon icons at 12 px and read faintly; the faces under the
  bar and the tooltips carry it.
- The defense planner keeps the game's own buttons and sections, as a game-owned window (as the room planner).
- The guard, escort and bounty tiles keep Rimfolk's glyphs: the work has no thing of the game's to show.
