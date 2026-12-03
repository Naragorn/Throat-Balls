# Throat Balls - development notes

Everything about how the mod is built and tested: versions, the game APIs used and what is verified vs. assumed, how a hit and a reaction are decided, test status. The player-facing description and the Mod Menu reference are in [`README.md`](README.md); the spec is [`CLAUDE.md`](CLAUDE.md).

## Status

| Step | State |
|---|---|
| 1. Project, pure logic + unit tests, game glue, Mod Menu, scenarios | built 2026-11-22 on Windows. **Unit tests: 169/169 pass** (`dotnet test`; written first each time: the first run failed to compile with the logic missing (110 errors), the chance tests failed to compile before the rolls existed (9 errors); logs in `artifacts/tests/`, not committed). **Release build: 0 warnings, 0 errors** against the Windows install's `ThunderRoad.dll`. All five scenarios parse with BasHarness 1f678cf's parser (0 errors). |
| 1b. Chances (v0.2.0, Nadi 2026-11-22) | Groin Knockdown Chance (50 %), Both Hits Knockdown Chance (100 %), Throat and Groin Reaction Chance (100 %); 25 new unit tests (`ReactionChanceTests`, option specs). |
| 2. Headless runs (fix: v0.2.1) | **5/5 pass** on Linux (2026-11-22, `artifacts/harness/20261122-204123`). The first run failed `3-combo` (4/5): after the brain woke, the HumanDummy fought, walked off and the next groin hit landed 0.30 m from the zone. Cause: `SkillDiscombobulate.BrainToggle(conscious: true)` sets `brain.instance.updateTree = true`, so a brain that ran no tree (HumanDummy: `updateTree` false in `Brain_HumanDummy.json`) came back fighting. Fix: the reaction keeps `updateTree` from before the stun and gives it back after the wake (`Reaction.TreeWasRunning`). `1-throat` and `3-combo` now check `expect-npc tree False` after each wake (red before the fix: `tree is 'True'`, green after). Needs BasHarness with `expect-npc tree` (2026-11-22). |
| 3. Headset | **Started** 2026-11-23 (Windows, Debug Logging and Show Zones on, `Player.log`): throat and groin punches counted (`LOW BLOW` at 2.3 to 10.2 m/s), groin down with Curl Up, throat made longer by a second hit; slashes refused (`HitNotAllowed`), women refused. Not seen yet: both hits one after the other, getting up after Down Duration (every downed NPC was killed first), how it looks. |
| 3a. Fix: hit markers without collider (v0.2.2) | The headset log had 519 Unity errors "Destroying components immediately is not permitted during physics trigger/contact" and 1258 game warnings "Target physics material not found [/ThroatBalls.Hit]". A hit marker is made in the game's contact callback, where Unity refuses `DestroyImmediate`, so the marker kept its sphere collider and weapons bumped into it for 5 s. Now the collider is disabled at once and destroyed at the end of the frame. Red/green: `5-show-zones.txt` (`artifacts/harness/20261124-084502` red, `20261124-084545` green). Only with Show Zones on. |
| 3b. Own sounds, Allowed Hits titles (v0.3.0, Nadi 2026-11-24) | WAV files from the mod's `Sounds` folder: `throat*.wav` at the start and on every repeat, `groin*.wav` once at the start of Groin and Down; Own Sounds option (on), no files or off: the game's dialogs. Allowed Hits shows "Fists, Kicks, Blunt Weapons" / "Fists And Kicks Only" / "Any Hit, Blades Too". 46 new unit tests (`WavReaderTests`, `OwnSoundsTests`, `OptionTitlesTests`), red first (did not compile). Harness 6/6 with test tones (`artifacts/harness/20261124-095208`); the first run failed `2-groin` because `1-throat` left Own Sounds off in the run's saved options, now every scenario that needs it sets it. Not heard in the headset yet: there are no real sound files yet. |
| 3c. Game sounds, Throat Sound (v0.4.0, Nadi 2026-11-24) | Nadi listened to the game's male voice clips (read out of `audio_assets_all.bundle`) and picked: throat = the four clips of `Bas.AudioGroup.Voice.Male.BreathlessDeath`, Throat Sound Random (default) or Sound 1 to 4; groin start = `male2_get_hit_07` (MaleCottage2.Hit) or `Male_Hurt_10_Edwyn` (MaleEdwyn.Hit), taking turns. Order: own file (Own Sounds on and files there), then the game clip, then the voice's own dialog (`breathlessdeath`, `hit`) if the clips did not load (`Logic/GameSounds.SourceFor`). 36 new unit tests (`GameSoundsTests`, `OptionTitlesTests`), red first (did not compile, `artifacts/tests/0.4.0-red.log`), 251/251 green. Harness 6/6 (`artifacts/harness/20261124-132325`): `Game sounds: 4 throat, 2 groin` at load (all six clips found by name); Own Sounds off: `game Throat 'Male_Shout-of-Pain_087'`; Throat Sound 2: `Male_Shout-of-Pain_054` at the start and on every repeat; groin: `game Groin 'male2_get_hit_07' (0.2 s)`, repeats `heavybreath`. The groin check that the voice's `hit` did not play was first written as `| HumanMale | hit`, which cannot match (the label carries `#id`); corrected to `| hit` and replayed against that run's log (0 game lines after the mark), not re-run in the game. Not heard: the headless runs have no audio output. |
| 3d. Throat Zone Size 9 cm (v0.4.1, Nadi 2026-11-24: "go für 9cm") | In the headset session of 2026-11-23 two fist hits missed the 7 cm throat zone at 7.2 and 7.7 cm; the default is now 9 cm (still 3 to 15 cm). A saved menu value stays as the player set it. Unit test red first (expected 0.09, got 0.07), 252/252 green. Harness 6/6 (`artifacts/harness/20261124-212127`): smoke checks the 9 cm default; the chest punch that must be refused lands 0.326 m from the throat zone, still `OutsideZones`. |
| 3e. Punch with the choke (v0.5.0, Nadi 2026-11-25) | "die zusammen mit rand(der h2h punch sounds aus dem game) zusammenlegen": the first choke of a throat reaction comes with one of the eight clips of `Bas.AudioGroup.Collision.Punch` (`SFX_punch_intens1_01`-`04`) and `.PunchHeavy` (`SFX_punch_intens2_01`-`04`), at random and never the same twice in a row (`GameSounds.Punch`, `GameSounds.PunchDue`), light below Heavy Punch Speed and heavy from it on (`GameSounds.HeavyPunch`, `GameSounds.PunchChoices`; Nadi: "leicht abspielen wenn der schlag auch leichter ist und schwer wenn er schwerer ist"; default 4.5 m/s = the median 4.3 of the seven counted headset hits of 2026-11-23, 2.3/2.6/3.2/4.3/4.5/6.6/10.2 m/s, on the 0.5 step; the impact speed is `CollisionInstance.impactVelocity.magnitude`, the same value as Min Hit Speed), on its own head `AudioSource` through the Effect mixer at 0.6 (`SoundBank.PlayPunch`). Not on the repeats, not for groin and down. Punch Sound option (on, Throat). Read in the catalog 2026-11-25: the game's `Effect_HitRagdoll` (used by the Flesh, Leather, Chainmail and Plate materials) already plays these two groups at the hit for the `Punch`, `Kick` and `KickTracked` damagers, volume by intensity (Punch 0 to 0.6 to 0, PunchHeavy 0.2 to 0.6), so this punch comes on top of the game's own. 10 new unit tests for the punch, red first (did not compile, `artifacts/tests/0.5.0-red.log`), then 12 for light and heavy, red first (`artifacts/tests/0.5.0-weight-red.log`); 279/279 green (`artifacts/tests/0.5.0-weight-green.log`). Harness 6/6 (`artifacts/harness/20261125-154446`): `Game sounds: 4 throat, 2 groin, 8 punch` at load; throat hits at 5 m/s: `game punch 'SFX_punch_intens2_04' (0.5 s) | heavy, hit 5.0 m/s`, then `2_03`, `2_02` (never the same twice); at 3 m/s: `SFX_punch_intens1_01 | light, hit 3.0 m/s`; the repeats (Groan Interval 1 s) without a punch; Punch Sound off: no punch. Not heard: the headless runs have no audio output, and the game's own hit sound plays at the same moment. |
| 3f. The choke ships with the mod (v0.5.0, Nadi 2026-11-25) | "throat: gefällt mir nur: Male choking, being strangled or dying vocal, gag. Version 9 By ZapSplat und zwar die ersten 2 ausschläge", "soll ins release". Nadi downloaded the MP3 (free account: 48 kHz mono, 5.08 s). Bursts measured on 5 ms peak windows (threshold 30 dB below the peak, 60 ms of quiet ends one): 0.015-0.140 s and 0.260-0.530 s, then quiet until 0.775 s; the same two as the waveform on the ZapSplat page. `Sounds/throat-choke.wav` = 0.005-0.600 s, 8 ms fade in, 60 ms fade out from 0.535 s, +1.1 dB to a peak of -2.0 dBFS, 16-bit mono 48 kHz, 0.595 s, -21.5 LUFS (the four breathless-death clips: peaks -2.1 to -2.5 dBFS, -20.0 to -22.3 LUFS). Built into `dist/ThroatBalls/Sounds`, copied by `tools/deploy.sh` (md5 checked); README credits ZapSplat. As an own file it takes turns with the player's `throat*.wav`; Own Sounds off: the game's clips. 3 new unit tests (`ShippedSoundsTests`: the file reads as mono 48 kHz, 0.58 to 0.61 s, peak -2.3 to -1.7 dBFS), red first without the file (`artifacts/tests/0.5.0-choke-red.log`), 265/265 green. Harness 6/6 (`artifacts/harness/20261125-154446`): `Own sounds: 2 throat, 1 groin` (the shipped choke and the harness's test tone), no skip of `throat-choke.wav`; in `1-throat` the repeats take turns and both files play: `own Throat 'throat-choke.wav' (0.6 s)`. Nadi listened to the cut and the eight punch mixes on a page (2026-11-25): "sound ist gut". |
| 3g. Films with sound (2026-11-26, Nadi: "will aber nun das als video mit sound sehen. einmal chop in throat und in balls", then every reaction) | `harness/films/sound.txt`, run with `tools/harness.sh --as-shipped` (the mod without the harness's test sounds): seven films on the same man, each with the game's sound (BasHarness `record-start ... audio=true`: the AudioListener's mix, taken in `OnAudioFilterRead` on its object `AudioListenerManager`, 48 kHz stereo): throat 5 m/s, throat 3 m/s, throat with Own Sounds off, groin, groin knockdown, throat then groin (Curl Up), groin then throat (Ragdoll). PASS (`artifacts/harness/20261126-115125/sound`). The first full run (`20261126-113941`) showed the sound drifting: the ragdoll film had 16.33 s of pictures and 15.23 s of sound, because the game's mixer stalled and handed over less sound than the time that passed. BasHarness 000f2f3 fills such a stretch with silence and names it; the rerun: every film's sound as long as its pictures (within 0.07 s), gaps filled 0.09-0.10 s each. In sync, measured: choke + punch within 0.03 s of the log line in all four throat films. Loudness, measured (first run, 20261126-100740): choke + heavy punch peak -4.9 dBFS, the groin grunt `male2_get_hit_07` -11.0 dBFS. So the headless runs do run the game's sound mix (rows 3c and 3e said "no audio output"; whether it reaches the speakers was not checked). The hits come through `Creature.Damage` without a physics contact, so the game's own hit sound is not in the films; in the game it comes on top. |
| 3h. New choke cut and Choke Repeats (v0.6.0, Nadi 2026-11-26) | "nicht nur die ersten 2 spitzen, sondern auch die letzten 3 ... das dazwischen rausgeschnitten", then "wir nehmen startlaut und fertig den wiederholen wir dann halt paar mal, erstmal 2x einstellbar". Bursts of ZapSplat Version 9 measured on 5 ms windows (30 dB below the peak, 60 ms quiet ends one): 0.015-0.140, 0.260-0.530, ... 3.585-3.935, 4.075-4.240, 4.360-4.415 s. `Sounds/throat-choke.wav` is now 0.005-0.600 s joined to 3.520-4.475 s (8 ms fade in, 60 ms fade out each), 1.55 s, peak -2 dBFS; about 0.13 s of quiet at the join, like the gaps between bursts 3, 4 and 5. Choke Repeats (Throat, 2, 0 to 5): after the first throat sound, Choke Repeats more, each 0.6 s after the one before ended (`PoseRules.ChokeDue`, `ChokePause`); the throat reaction lasts until the last has ended (`PoseRules.ChokesEnd`), with 2 repeats and the shipped file 5.85 s instead of Throat Duration's 3 s; the punch only with the first; Groan Interval paces only groin and down. Nadi listened first on a page with the cut and the sequences (`Würgen mit Nachwürgen`). Unit tests red first (13 compile errors, `artifacts/tests/0.6.0-red.log`), 289/289 green (`0.6.0-green.log`). Harness 6/6 (`artifacts/harness/20261126-131739`): smoke with 39 options and Choke Repeats 2; `1-throat` three chokes with the two own files taking turns, the reaction past 3 s, Choke Repeats 0 = one choke and the end after Throat Duration. |
| 3j. No jumps (v0.7.2, Nadi 2026-11-30: "scan den code und schau ob noch wo flackern auftreten könnte und fix das") | Code scan against the state-change rules: twelve places where the body or an overlay could change in one frame, see "Flicker scan" below. Every pose curve now starts where the body is and moves over time (`Logic/BodyPose`, `Logic/HandRules`, `Logic/SharedFloat`). Unit tests red first (did not compile, `artifacts/tests/0.7.2-red.log`), the old behaviour fails them (two mutation runs: 10 and 6 failures), a random search over 360,000 hits and ends finds no step steeper than the steepest curve the options allow; 406/406 green (`artifacts/tests/0.7.2-green.log`). In the game (headless, 90 fps): the same seven pose changes filmed with 0.7.1 and with 0.7.2, 36 `POSE JUMP` before, 0 after; suite 7/8, `5-show-zones` stops at `player-stab`, which no longer reaches the NPC (0.7.1 too). See "Flicker scan". |
| 3i. Advanced tab (Nadi 2026-11-26: "ein advanced sub menü ... wie es das schon gibt für die mod", "hierfür kein harness run") | Category "Advanced" (last, as in Heel of Achilles): Max Hit Angle, Heavy Punch Speed, Groan Interval, the throat and groin zone sizes and offsets, Groin Crouch Height, Lying Height, Fall Time, Get Up Time. Only the menu attributes moved; build clean, 289/289. Not run in the game, as Nadi asked; `0-smoke.txt` expects the new categories and parses (BasHarness parser, offline). |
| 3j. Strong punch at the throat (v0.7.3, Nadi 2026-12-01) | Picked by ear from all the game's sounds (a page of 1841 clips read out of `audio_assets_all.bundle`): "PunchStrong ... Punch1 ... das statt dem punch sound den wir jz haben bei der throat". `GameSounds.Punch` is now that one clip (`Bas.AudioGroup.Collision.PunchStrong`, `Punch1`, 0.68 s, address from `catalog_bas.json`); the light/heavy pick and the Heavy Punch Speed option are gone (one clip leaves nothing to pick). Volume stays 0.6: no game effect plays PunchStrong, so the punch keeps the loudness it had. Tests red first (3 failing), then 393/393 green. Not heard in the headset yet; no harness run. |
| 3k. Groin "ooh" after the punch (v0.8.0, Nadi 2026-12-01) | The game's male voices were "zu generisch"; from 25 Freesound candidates (CC0/CC BY only) Nadi kept one: "Damage Hurt ooh!" by gunpowderstudios (863709, CC0), "zuerst der punch ... und dann nach 1s dieser sound wie im slap stick TV", and "Hit, OWWWWWWWW!" by xtrgamr (261855, CC BY 4.0) as the second choice, not the default. Both ship in `Sounds/` (from Freesound's 128 kbit/s previews, decoded to 16-bit mono 44.1 kHz; the ooh's quiet first 0.24 s and the OWWW's desk slam, its first 0.42 s, cut off; 0.82 s and 2.26 s). New: Groin Sound (Ooh, Owww; `GroinSoundRules.Pick`: the chosen file, else any groin*.wav), Groin Sound Delay (Advanced, 1 s, 0-2 s); the groin gets no punch of the mod: the game's own hit sound, light or heavy by the hit (Nadi, same day: "so wie das game machen würde ... aber danach unseren damage hurt ooh"; a first build had Punch Sound on the groin too); the waiting sound plays from `Hold` (`Reaction.VoiceAt`), the groans count from it, an ended reaction drops it. Harness 0-smoke, 1-throat, 2-groin updated (also the Heavy Punch Speed lines 0.7.3 left behind), not run (Linux). Tests red first (did not compile), 411/411 green. Not heard in the headset. |
| 3l. Grace Period and no throat hit while holding him (v0.8.3, Nadi 2026-12-01) | "eine grace period in der der gegener betäubt ist ... nicht dass man ihn aus versehen noch woanders hittet", "lass throat hit nicht triggern wenn man ihn nur an der kehle hält und würgt". `ReactionRules.OnOtherHit` returns `Grace` for another hit within Grace Period (main tab, 1 s, 0-3 s) after the reaction began; the hand that holds him (a `HandleRagdoll` of his in the hitting hand, or in the hand of the hitting arm; `GameAdapters.HoldsTarget`) gives `LowBlowRejection.HeldByAttacker` and does not count as his next hit either (`LowBlowClassifier.CountsAsOtherHit`). Tests red first (did not compile), 425/425 green; harness 0-smoke and 6-next-hit (Grace Period 0 there) updated, not run. |
| 3m. Down holds; the stun clip stops (v0.8.4, headset 2026-12-03) | "he goes to the ground, and then for one frame he jumps to standing, then partly back on the ground". See "Down: standing for a frame (fixed in 0.8.4)". Tests red first (did not compile), 443/443 green; harness `8-down-far.txt` written, not run. |

The headless runs and one headset session (2026-11-23) are the in-game evidence so far. Every other "verified" below means read in the decompiled DLL and compiled against it.

## Down: standing for a frame (fixed in 0.8.4)

Headset run 2026-12-03 (Windows, v0.8.3, Debug Logging on, Pose Trace off, `Player.log`, log time = local - 1 h). Report: "both hits landed (throat then groin), he goes to the ground, and then for one frame he jumps to standing, then partly back on the ground".

- Measured (log): HumanMale #-409936 `Down start (both hits ...) (was Throat) | 8.0 s | weapons dropped | fall CurlUp` at 20:36:26.793, no "from height" (he stood at 1 when it began); `REACTION | ... | height set by something else (1.00), left alone` at 20:36:29.027, 2.23 s later, when the Curl Up curve held him at Lying Height 0.20. No `POSE JUMP` line for that 0.20 -> 1.00 although Debug Logging runs the height check. The other two Downs of the run (#-407422 at 20:36:54.782, the one DMCS had disarmed; #-409936 at 20:44:49.807) have no such line. DMCS did nothing to #-407422 during its Down but log `is done with its reaction (cowers)` / `may re-arm` (no brain swap: Stay Disarmed off); Achilles logged only misses and TURN lines (crippled=False).
- Derived: the height check of the trace compares only frames in which the ragdoll is Standing in both (`PoseTracer.Check`), so the 1.00 came with a ragdoll state change. Read in ThunderRoad 1.4.0: `Ragdoll.SetState` writes Height 1 for Standing, NoPhysic, Kinematic, Frozen, Disabled and 0 for Destabilized/Inert; `StandUpCoroutine` 1. Destabilized/Inert are excluded (the mod would have seen 0.00 first; no "from height" at the start). Frozen is only burning, Kinematic only the player, Disabled only spawn/scale (`Creature.SetHeight`, VariedHeights at spawn). The installed mods were decompiled for `SetState`: DMCS, FromSoftwareParryRekindled, TotT only Destabilized/Inert. What remains is the game's `PhysicsToggleManager.UpdatePhysicToggle`: Standing -> NoPhysic when no player or moving item is close (`physicTogglePlayerRadius`, 5 in code), Standing for longer than `physicEnabledDuration` (2 s) and `!IsAnimatorBusy()` - the Curl Up Down plays no clip and the knock-out resynced IsBusy. The mod then took the 1.00 as someone else's height and left it there for the rest of the Down ("partly back on the ground": Height 1 with Injured still 1).
- Unverified: that the player was out of the toggle's radius at 20:36:29 (the prefab's `physicTogglePlayerRadius` and the player's position were not read); the switch itself was not traced (Pose Trace was off; v0.8.4 logs it as `POSE STATE`).
- Fix (`Logic/PhysicsHold`, `ReactionBody.HoldPhysics`): the mod holds the ragdoll's `forcePhysic` from the reaction's start (before the knock-out) until the body is back (`BodySettled`), and gives it back at death, despawn and unload. `UpdatePhysicToggle` skips a creature whose `forcePhysic` is set; the game's own burning drop (Height 0.2, Injured 1) and Heel of Achilles' crawl hold it for the same reason. Taking it on a man in NoPhysic switches him to Standing at once (`Ragdoll.OnForcePhysicChange`, Height 1): that happens before the knock-out, so it counts as the knock-out's reset and the first pose frame writes over it. Cost: physics stays on for one reacting NPC (at most the reaction plus Get Up Time).
- Same run, the same gap as Heel of Achilles found (AchillesBAS v0.8.24, DEVELOPMENT.md "Windows headset run 2026-12-03"): `Creature.StopAnimation` acts only while `isPlayingDynamicAnimation` is set, which `UpdateDynamicAnimation` drops whenever IsBusy is false; Achilles saw this mod's `StunLoop` play on for 15 s with the flag down after `Throat end (hit again)` (#-409936, 20:30:50). The mod stopped the stun with that call at the throat's end and at the Down's start (throat, then groin). Now `ReactionBody.StopStunClip` (`Logic/StunClipRules`): the game's StopAnimation while the flag is up, otherwise the same writes on the animator (DynamicInterrupt when interrupting, DynamicLoop/DynamicLoop3 off, speed 1), only while the loop override is still one of HumanStun's clips and DynamicLoop3 is set. Not seen in this run's Downs (the player saw him go down, so the stun was not over the fall then); the fix closes the path.
- Trace: `POSE STATE | ... | ragdoll A -> B | height ... | injured ... | physics held` whenever the ragdoll goes in or out of Standing between two traced frames (`PoseTrace.StandingChanged`); `PHYSICS | ... | kept on while he reacts` / `given back`.

## Flicker scan (2026-11-30, fixed in 0.7.2)

Nadi: "scan den code und schau ob noch wo flackern auftreten könnte und fix das". The code of 0.7.1 read against the decompiled `ThunderRoad.dll` 1.3.2 and the global rule "State changes without glitches". Labels: **read** = seen in the code, **derived** = follows from code read, **guessed** = not backed.

| # | Where it jumped | Evidence | Fix |
|---|---|---|---|
| 1 | Both hands to the throat or groin in one frame, back in one frame at the end; throat then groin from one spot to the other | read: `IKControllerFIK.SetHandAnchor` applies weight 1 at once, a null anchor 0; the mod set and cleared the anchors in one call. derived: 20-50 cm in one frame | `HandRules`: the IK weight moves over 0.3 s (`ReachTime`), is back at 0 when the reaction ends, an anchor travels from one spot to the other |
| 2 | Curl Up switched to the lying pose in one frame and back at the end | read: `Injured` 0 to 1 at the end of the bend, 1 to 0 at the end. Read by the Achilles session from the game's `Human` controller: `Injured` is a blend-tree parameter (`Laying`/`LayingInjured`), so the pose follows at once | `PoseRules.Curl`: comes in over the fall, goes over the get-up |
| 3 | Groin, then throat: up from the bend in one frame | read: `BodyHeight(Throat)` returned the rest height | the throat eases from where he is over the bend time |
| 4 | The same spot again while he straightened up: back to the bend in one frame | derived: the longer reaction put the get-up curve (`remaining / Get Up Time`) back to its low end | `BodyPose.Again`: the curve starts over from where he is |
| 5 | Hit again (Next Hit Ends Reaction) and the mod turned off: up in one frame | read: `End` wrote the rest height, Injured 0 and cleared the hands at once | `BodyPose.LetGo`: eases back over 0.3 s, a man on the ground over Get Up Time, while the brain is already on |
| 6 | A ducking man stood up for a frame at the hit | read: the knock-out stops the brain, `BrainModuleDefense.OnBrainStop` -> `StopDefense` writes Height 1 when it defends; 0.7.1 started the curve from the height after the knock-out | the curve starts from the height before the knock-out and is written in the same call; he rests at the height after it |
| 7 | A man lower than the bend (deep duck, a crawler stood up by the knock-out) rose into the bend | derived from `BodyHeight`: the get-up envelope held the crouch above him | the low point is never above where he is |
| 8 | A reaction shorter than Get Up Time started its rise above him (found by `PoseFuzzTests`) | derived: `remaining / Get Up Time` < 1 at the start | the rise fits into the reaction's own time |
| 9 | Where its value was the rest value (the ragdoll lying, a man already below the bend) the mod wrote the height every frame without checking, against the ragdoll's 0 or another mod | read: the takeover check needed `HeightSet`, which a write of the rest value cleared | `SharedFloat`: every write checks that the value still reads what the mod left there; the ragdoll gets the height handed over at the fall |
| 10 | Injured was not shared: a Curl Up down ending on an Achilles crawler wrote 0 for a frame | read: `End` wrote Injured 0 whatever it was before; Achilles writes Injured every frame. derived: one frame of the other pose when Throat Balls runs after Achilles | `SharedFloat` for Injured, rest read at the start |
| 11 | A reaction ending while the player held the wrist cleared the grab's IK target | read: `ClearHands` called `SetHandAnchor(side, null)` whoever had set it; `HandleRagdoll.OnGrab` sets the NPC's hand target for an arm or hand grab | a hand whose IK target someone else set is left to them (`HandStep.Yield`); it goes back to the spot when the IK is free again |
| 12 | Show Zones off: hit markers stayed up to 5 s (audit finding 6) | read | zones and markers go in the same frame |

Also from the 2026-11-28 audit: one failing NPC no longer stops the others (finding 1: a try per reaction, the failing one is undone). Finding 2 (unload during a throat reaction leaves the stun clip running) needs no change: read in `SkillDiscombobulate.BrainToggle`, waking the brain stops a running dynamic clip itself.

Not changed: the stun clip is cut with `StopAnimation(interrupt: true)` when the throat turns into a groin reaction or Down, and when he is hit again (the spec: "no stun end clip"). How fast the game's controller leaves the clip on that trigger is in the controller asset, not in code (not read). The films and the head and hands in the trace show it (below).

In the game (headless, Linux, `frame-rate 90`, Pose Trace on; `harness/films/transitions.txt`, the same seven cases with each build; `tools/pose-report.py`):

| Case | `POSE JUMP` 0.7.1 | 0.7.2 | largest step per frame, 0.7.1 -> 0.7.2 |
|---|---|---|---|
| 1 Groin | 4 | 0 | hand weight 1.0 -> 0.038 |
| 2 Groin, then throat | 5 | 0 | height 0.40 -> 0.015, hand weight 1.0 -> 0.038 |
| 3 Throat, then groin: down | 6 | 0 | Injured 1.0 -> 0.018, hand weight 1.0 -> 0.063 |
| 4 Groin again while he straightens up | 5 | 0 | height 0.23 -> 0.015 |
| 5 Hit again | 5 | 0 | height 0.40 -> 0.021 |
| 6 Mod off while down | 7 | 0 | height 0.80 -> 0.022, Injured 1.0 -> 0.012 |
| 7 Ragdoll down | 4 | 0 | hand weight 1.0 -> 0.038 |

- Runs: before `artifacts/harness/20261130-112012-before-0.7.1` (commit 71d0e87, the trace on 0.7.1), after `20261130-112152` (57c3bbc). Both PASS; the films' slow versions are on the Throat Balls page.
- What a jump was (measured): the value jumped in one frame, the body followed over about 0.1 s, because the ragdoll's parts follow the animation through springs. Case 2 in 0.7.1: Height 0.6 -> 1.0 in one frame, the hips rose 19 cm over the next 8 frames (at most 3.3 cm per frame). A jerk, not a teleport. No body part moved more than 8 cm in a frame while he reacted, in either build; in 0.7.2 the hands reach the throat at up to 5.6 m/s (case 6: 10 cm in an 18 ms frame).
- Ragdoll (measured): while he lay as a ragdoll, the animator's Height read 1.0 in all 334 frames with 0.7.1 (the mod wrote it against the ragdoll's 0) and 0.0 with 0.7.2.
- The stun clip cut at throat -> groin/down and at hit again: no body part moved more than 7 cm per frame within 0.5 s after the switch, in either build. Not looked at in the headset.
- Suite with 0.7.2 (`20261130-112335`): 7/8. Smoke (41 options), `1-throat`, `2-groin`, `3-combo`, `4-refusals`, `6-next-hit` (its first run, see 0.7.0) and `7-transitions` pass: no `POSE JUMP` in seven cases; the grab of his forearm logs `left hand taken by something else (BodyAnchorHandleArmLeft)` and the hand returns to the groin after the release (the grab itself moves head, hand and hips up to 32 cm in a frame: the game's grab). `5-show-zones` fails at `player-stab`: the sword tip stays 1.8-1.9 m from the NPC (`closest 1.88 m`), the same with the 0.7.1 build (run `20261130-113100`); it passed on 2026-11-26 with the same BasHarness, so the cause is outside this change and not found yet. The new Show Zones check now runs before the stab: `removed the zones of 1 NPCs and 1 hit markers` (run `20261130-113207`).
- Not covered in the game: the duck (a HumanDummy does not defend), the Achilles crawl (needs both mods), the headset look.

Tests: `SharedFloatTests` (every flow of the shared value), `SmoothPoseTests` (the curves), `HandRulesTests`, `PoseSequenceTests` (the body frame by frame at 90 fps through every change, with other writers: the knock-out's reset, the Achilles crawl before and after the mod, a grab, the ragdoll), `PoseFuzzTests` (random hits and ends with random option values: no step above 5 per second, everything let go 10 s after the last change).

## Pose Trace (Debug, 2026-11-30)

- The frame-wise check the state-change rules ask for. With **Pose Trace** on (Debug, off by default), every frame while he reacts writes a `POSE` line: the animator's Height and Injured, both IK hand weights, ragdoll state, and head, hands and hips in the NPC's own space (`PoseTracer.cs`).
- A jump from one frame to the next is logged as `POSE JUMP` (`Logic/PoseTrace.cs`, unit-tested): a value that moved more than 0.05 in one frame and faster than 7.5 per second, a body part more than 8 cm and faster than 6 m/s. Every curve the options allow stays below that (the steepest: a 0.2 s fall from 1 to 0, 5 per second). Height and Injured count only while he stands (`Ragdoll.SetState` writes the height itself); body parts only while he reacts. The values are also checked with Debug Logging alone, without the per-frame lines.
- `harness/films/transitions.txt` films seven cases with the trace on (groin; groin then throat; throat then groin down; the same spot again while he straightens up; hit again; mod off while down; ragdoll). `tools/pose-report.py <Player.log>` lists each NPC's reactions, its `POSE JUMP` lines and the largest step per frame of every value.
- This commit adds only the trace; the behaviour is that of 0.7.1. Its film run is the "before" of the flicker fix.

## Bug: NPCs stood still after a reaction (fixed in 0.6.1)

- Seen: Windows run 2026-11-28 (`Player.log`). After a groin or throat reaction ended, NPCs did not turn, walk or attack.
  HumanMale8 (`#-289242`, groin down until 11:59:27): yaw stays 45.7 from 11:59:42 to 11:59:47 while the player walks from -7 to 44 deg (AchillesTendon watch lines).
  HumanMale6 (`#-291756`, throat until 11:57:58): `busy=True`, no turn requests, 11:58:09 to 11:58:20.
  No NPC swung a weapon after the first reaction at 11:57:37 (DMCS logs every swing, last at 11:57:00).
- Cause (read in ThunderRoad 1.3.2): `Creature.Damage` fires `OnDamageEvent(OnEnd)` before `EventManager.onCreatureHit(OnEnd)`.
  So `BrainModuleHitReaction.TryPush` has often started `StaggerCoroutine` before the mod reacts. That coroutine sets `brain.currentStagger`, the `Hit` trigger and `SetAnimatorBusy(true)` by hand.
  The mod's `BrainToggle(false)` then runs `StopStagger`: it stops the coroutine and resets `Hit`, so the hit animation never plays. Without the toggle flag, it also puts `currentStagger` back.
  `IsBusy` is normally cleared by `ThunderRoad.Utilities.BusyState` when a busy state exits. No busy state ran, so it stayed true: `MoveTo`, `TurnTo`, `AttackMelee`, `DrawItem` and `PickupItem` fail. The stuck `currentStagger` turns off `canDodge` and `canBlock`.
  The game's own stun (`SkillDiscombobulate`) works on `OnStart`, before the stagger starts, and so avoids this.
- Also: `BrainToggle(true)` calls `OnBrainStart` on every module, but `BrainToggle(false)` without `toggleHitReaction` skips `OnBrainStop` on the hit reaction. Each reaction added one more `OnDamage` subscription, so every later hit was pushed twice, then three times.
- Fix (`ReactionBody.KnockOut`, `Logic/KnockOutRules.cs`): `BrainToggle(false, toggleHitReaction: true)` stops the hit reaction with the brain. That clears `currentStagger` and its subscriptions, and waking subscribes them once. After the toggle, `IsBusy` is set by the game's own rule, `BusyState.animatorBusyStates[animator] > 0`. This logs `BRAIN | ... | busy flag True -> False`.
- Side effect: while he reacts, later hits no longer play the game's stagger on top of the pose (the hit reaction is off with the brain).
- Not verified in the game yet: run the harness on Linux, or check in the headset.
- Open risk, not seen in this run: `WakeNow` puts back `updateTree` as it was at the hit. DMCS (kneel, back off) and HJ_Threat (panic) pause the tree for a while. If their release falls inside a reaction, the tree stays paused.

## Shared body height: he stood up and lay down again (fixed in 0.7.1)

- Seen: headset run 2026-11-28 21:26 to 21:48 (Nadi: "teilweise stehen npcs wieder auf und liegen dann wieder nach balls oder heels"). 21:37:11: a groin hit on a man the Achilles mod held crawling at animator height 0.2. Achilles logged `height before=0.84`, then `before=0.60` every 0.5 s: the mod started its bend at 1.0, held 0.6 against Achilles' 0.2 (Achilles writes on its 0.5 s check, the mod every frame), and ended at 1.0 until Achilles' next check.
- Cause: the animator height is shared (Achilles crawl, `BrainModuleDefense` duck, a grab via `HandleRagdoll`, the ragdoll), and the mod treated it as its own: bends started at 1, ends wrote 1.
- Fix: `Reaction.RestHeight` is the height read after the knock-out (`Creature.GetAnimatorHeightRatio`); `PoseRules.BodyHeight` never rises above it and returns to it. If the height no longer reads what the mod wrote (`PoseRules.HeightIsOurs`), something else took it: the mod stops writing and does not restore (`ReactionBody.HeightTakenOver`, `RestoreHeight`). The start line shows `he was at height 0.20 and returns there`.
- Not changed: a crawling man still gets the hands, the sound and the brain off for the reaction. Not verified in the game.
- 0.7.2: `PoseRules.HeightIsOurs`/`HoldsHeight` became `Logic/SharedFloat` (also for Injured), which checks every write, not only those below the rest height; see "Flicker scan".

## Headset run 2026-11-28 evening: three changes (0.7.0)

- **Next Hit Ends Reaction** (Nadi: "mich nervt dass die npcs nach dem throat oder balls incapacitated sind; der nächste hit setzt sie zurück"). `ReactionRules.OnOtherHit`: any other hit of the player with damage ends a throat or groin reaction at once (no stun end clip, brain on), a man on the ground gets up over Get Up Time. Not counted: further contacts of the blow that started or lengthened the reaction (`SameBlowWindow`), and counted low blows, which keep their meaning (same spot: longer; other spot: down). Option Always (default), Not On The Ground, Never. Grabs do not end it.
- **Body jumped up between two reactions.** Seen 19:56:32 to 19:56:34: groin (bent over at height 0.6), then throat: Down started its bend from height 1, so he stood up for a moment and bent again. `PoseRules.BodyHeight` now starts from the height he has (`Reaction.StartHeight`).
- **No death sound when killed while he reacts.** Read in ThunderRoad 1.3.2: `BrainToggle(false)` calls `BrainModuleSpeak.OnBrainStop`, which unsubscribes its kill and damage events, and `Play` refuses while `brain.isUnconscious`. Now the voice module listens again after the knock-out (`ManageEventHandlers(true)`, guarded against double subscription by the game), and `EventManager.onCreatureKill` OnStart, which fires before the creature's own kill event, lifts the unconscious flag (`ReactionController.OnDying`). The game then picks its own death voice.
- Harness: `6-next-hit.txt`; scenarios 1 to 4 pin Next Hit Ends Reaction to Never. Not run yet (Linux).

## Bug: one blow counted up to three times (fixed in 0.6.2)

- Seen: Windows run 2026-11-28. One kick reached the groin three times within 22 ms (11:58:45.543, .564, .565). One punch reached the throat twice within 41 ms (12:00:14.177, .218, logged as "Throat longer").
- Effect: each contact rolled the chances again. With two contacts, the 50 % Groin Knockdown Chance became about 75 %.
- Fix: `ReactionRules.SameBlowWindow` = 0.25 s. A contact on the spot that just counted, within that time, is `SameBlow`. Nothing changes and nothing is rolled. A different spot still counts, so throat and groin together still take him down. Tests: `SameBlowTests`.

## Versions

| What | Version | Source |
|---|---|---|
| Game (Windows install) | `ThunderRoad.dll` 1.3.2, same as AchillesBAS | decompiled `C:\Steam\steamapps\common\Blade & Sorcery\BladeAndSorcery_Data\Managed\ThunderRoad.dll` with ilspycmd 9.1 on 2026-11-22 |
| Catalog | the game's `StreamingAssets/Default/bas.jsondb` (voices, animations) | unzipped and read on 2026-11-22 |
| Manifest `GameVersion` | `1.0.0.0` | as AchillesBAS (`ModManager` requires an exact match) |
| Target framework | .NET Framework 4.7.2, C# 9 | as AchillesBAS |
| Tests | net8.0, xunit 2.9.2 | |

## API check

### Verified in `ThunderRoad.dll` 1.3.2 (read and compiled against)

| Used for | API | Notes |
|---|---|---|
| Hits | `EventManager.onCreatureHit (Creature, CollisionInstance, EventTime)` | `OnEnd` only for hits that did not kill, after the damage. |
| Men only | `CreatureData.gender` (`None, Male, Female`) | The game itself picks male/female hurt sounds and the animator's femininity by it. |
| Metal armor | `ItemModuleWardrobe.isMetal` of `Equipment.GetEquipmentOnPart(part)` | Exactly the game's `RagdollPart.HasMetalArmor`. `GetEquipmentOnPart` logs a warning for a part without `wearable`, so that is checked first. Groin: the thighs (`LeftLeg/RightLeg`, `Section.Upper`), whose channel holds the Pants, Skirt, Armor and Underwear layers (`ArmorStats`). Throat: the neck part. |
| Body parts | `Ragdoll.GetPart(Neck)`, `Ragdoll.rootPart`, `GetPart(Torso, Lower)` | |
| Attacker, unarmed | `sourceColliderGroup.collisionHandler.item.lastHandler.creature`, `.ragdollPart.ragdoll.creature`, `casterHand.mana.creature` | Same chain as AchillesBAS. Unarmed = a body part source, no item, no spell. |
| Out of the fight | `SkillDiscombobulate.BrainToggle(creature, conscious)` (public static) | The game's stun: brain modules stop (hit reaction keeps running), AI tree stops, `brain.isUnconscious` set. The stun also zeroes `locomotion.moveDirection` every frame; so does this mod. Waking sets `brain.instance.updateTree = true` whatever the brain had; the mod restores the value from before (seen in the harness 2026-11-22: a HumanDummy fought after the wake). |
| Throat sway | `Creature.PlayAnimation("HumanStun")`, `StopAnimation()` | The stun skill's clip (start, loop, end). On the end, the brain comes back after 0.75 x the end clip, as `SkillDiscombobulate.EndStun` does. |
| Hands to the spot | `ragdoll.ik.SetHandAnchor(side, transform)`, `SetHandWeight(side, pos, rot)`; clear with `SetHandAnchor(side, null)` | `IKControllerFIK` sets the target and weight 1/1; this mod then sets rotation weight 0 (position only). The game's bow, cast and defense AI use it on NPCs. |
| Bent over, down | `Creature.SetAnimatorHeightRatio(h)`, `animator.SetFloat(Brain.hashInjured, 1)` | What `Burning` does to a burning NPC that drops. |
| Ragdoll fall | `Ragdoll.SetState(Destabilized)`, `Brain.AddNoStandUpModifier / RemoveNoStandUpModifier` | The hold is a list without duplicates; re-added every frame as AchillesBAS does. |
| Voice | `BrainModuleSpeak.Play(dialogId, abnormalNoise)` | Refuses while `brain.isUnconscious` (read once at its start); this mod lifts the flag around the call when it set it. Dialog ids `breathlessdeath`, `hit`, `heavybreath` are in all eight `HumanMale*` voices of the catalog. Used for the groin repeats, and for the throat and the groin start only when the game clips did not load. |
| Drop weapons | `RagdollHand.TryRelease()` | |
| Own sounds | `ModManager.ModData.fullPath` (the mod folder), `AudioClip.Create` + `SetData`, an `AudioSource` on `ragdoll.headPart` routed to `ThunderRoadSettings.GetAudioMixerGroup(AudioMixerName.Voice)` | WAV decoded in pure code (`Logic/WavReader`), no web request. The male voices of the catalog (`Voices/Voice_HumanMale*.json`, read 2026-11-24) have the dialogs attackbow, attackcast, attackmelee, breathlessdeath, death, deathlong, enemyspotted, falling, grappled, heardnoise, heavybreath, hit, jump, muffled, muffleddeath: no "ow", and the game's `choke` dialog (`BrainModuleSpeak.speakOnChoke`) is in none of them. |
| Game clips | `Catalog.LoadAssetAsync<ScriptableObject>(address, callback, handlerName)`; `AudioContainer.sounds`; `AdvancedAudioContainer.audioContainer` | Loaded as `VoiceData.Dialog.LoadAddressableAssetsCoroutine` loads a dialog's group (a `ScriptableObject` that is an `AudioContainer` or an `AdvancedAudioContainer` around one); clips found by `AudioClip.name`, played on the same head `AudioSource` as the own files. Addresses from `Voices/Voice_HumanMale*.json` (breathlessdeath = `Bas.AudioGroup.Voice.Male.BreathlessDeath` in all eight; hit = `Bas.AudioGroup.Voice.MaleCottage2.Hit`, `Bas.AudioGroup.Voice.MaleEdwyn.Hit`). Clip names read from `StreamingAssets/Default/audio_assets_all.bundle` with UnityPy 1.25.4 (2026-11-24, Unity 2021.3.38f1); `catalog_bas.json` lists the groups as `.../AudioContainers/Voices/Male/VoiceMale_BreathlessDeath.asset`, `.../MaleCottage2/VoiceMale_CottageMale2_Hit.asset`, `.../MaleEdwyn/VoiceMale_Edwyn_Hit.asset`. Loaded in `ScriptLoaded`: `ModManager.LoadCoroutine` loads the addressable assets before `LoadModThunderScripts`, the catalog refresh comes after. |
| Punch with the choke | `AudioSource.PlayOneShot(clip, volume)` on a second head source routed to `ThunderRoadSettings.GetAudioMixerGroup(AudioMixerName.Effect)` | The game's own collision sounds play on the Effect mixer (`EffectModuleAudio.audioMixer` = `Effect` in `Effect_HitRagdoll`). Groups `Bas.AudioGroup.Collision.Punch` and `.PunchHeavy`: keys in `catalog_bas.json` (decoded `m_KeyDataString`), assets `.../AudioContainers/Collisions/Punch.asset` and `PunchHeavy.asset`, four clips each, 0.5 s (UnityPy, 2026-11-25). `Collision.PunchStrong` (`Punch1`-`5`) exists but no effect in the catalog uses it. |
| Enum titles in the menu | `ModOptionInt(title, value)` from a value-source method | The game shows raw enum names otherwise ("BluntOnly"); `UIArrowListModOption` only takes its own parameter types (`ModOptionInt` etc.), so no custom subclass. The menu saves the index, so a new title keeps the player's choice. |
| Kill, despawn | `EventManager.onCreatureKill` (OnEnd), `onCreatureDespawn` (OnStart) | Hands, height, Injured and the hold are undone; the brain is **not** woken: `Brain.Stop` (death, despawn; AchillesBAS read it) clears `isUnconscious` and stops the brain, and a pooled NPC gets a fresh brain (`Brain.Load`). The game's own stun does wake a killed NPC (`WaitConditionAction` ends when it is killed, then `EndStun` toggles the brain on after the end clip); not copied, as it starts the modules of a dead body again. |

### Assumed - must be confirmed in the game

| Assumption | Why it matters | How it shows |
|---|---|---|
| `ragdoll.rootPart` is the pelvis of a human NPC | The groin zone sits in front of and below it | Show Zones; `2-groin.txt` hits `Torso section=Lower` + offset and expects a groin hit |
| The neck part's position is at the base of the neck, so +5 cm up and forward is the Adam's apple | Throat zone placement | Show Zones; `1-throat.txt` |
| The NPC's IK works while the brain is off, and moves the hands to the anchors | Hands on throat and groin | Screenshots in `1-throat`, `2-groin`, film in `3-combo` |
| A full-body dynamic clip would hide the animator's `Height`; so the groin and the combo play none | The bend and the fall | `2-groin` picture: bent over; if not, the Height route is wrong |
| `Height` 0.6 bends him over, 0.2 + `Injured` lays him down (AchillesBAS measured 0.2 + Injured as its sitting/lying crawl pose) | Groin crouch, Curl Up | Pictures; Debug Logging |
| The hips' wardrobe channel | Not used for the groin armor (if it were the torso's, a chest plate would shield the groin) | `SKIP`/`LOW BLOW` lines print `hips: <channel> [...]` with Debug Logging |
| `impactVelocity` is the closing speed of a punch | Min Hit Speed default 1.5 m/s | Real punches in the headset with Debug Logging (`speed x.x m/s`) |

## How a hit is decided

Pure logic in `src/ThroatBalls/Logic/LowBlowClassifier.cs`, unit-tested. Checks in this order; the first failing one is the reason in the log (`SKIP | <npc> | <reason> | ...`):

1. `SelfHit` - not logged.
2. `NotPlayerVsNpc` - attacker must be the player, the target an NPC.
3. `TargetDead`
4. `NotMale` - with Men Only.
5. `HitNotAllowed` - Allowed Hits: Blunt Only (damage type Blunt), Fists And Kicks Only (the player's own hand or foot), Any Hit.
6. `TooSlow` - `impactVelocity` below Min Hit Speed.
7. `OutsideZones` - the contact point is in neither sphere. Throat center = neck + Throat Forward Offset along the NPC's horizontal facing + Throat Height Offset up; groin center = hips + Groin Forward Offset + Groin Height Offset. The nearest zone is taken.
8. `ZoneTurnedOff` - Throat Hits or Groin Hits off.
9. `MetalArmor` - with Metal Armor Protects, metal on that spot.
10. `AttackAngleUndetermined` / `NotFromTheFront` - the attacker's horizontal angle from the NPC's facing above Max Hit Angle (180 = no check).

## How a reaction runs

`ReactionRules` (pure, unit-tested), one state per NPC:

Checked in this order for every counted hit. Each chance is a roll in [0, 1) (`System.Random.NextDouble`, as `UnityEngine.Random.value` can return 1) that hits below the chance, so 100 % always and 0 % never; the rolls are inputs of the pure logic, so every branch is unit-tested.

| Situation | Action |
|---|---|
| Any hit while down | Ignored |
| The other spot within Time Between Hits of the first (also after the first reaction ended), in an allowed Hit Order, Both Hits Knockdown Chance hits | Down for Down Duration (`Down start (both hits ...)`) |
| Otherwise: Throat or Groin Reaction Chance misses | Shrugged off; the hit still counts as the first of both hits |
| Groin hit and Groin Knockdown Chance hits (every groin hit that gets to him rolls, also while doubled over) | Down for Down Duration (`Down start (groin ...)`) |
| Same spot while it still reacts | Extend: lasts at least its duration from now |
| Otherwise | Start that spot's reaction for its duration (replaces the other spot's) |
| Time up, or the mod turned off | End: everything given back |

`PoseRules` (pure, unit-tested): the animator height over a reaction from where he is (bend to Groin Crouch Height in 0.3 s; the combo then down to Lying Height over Fall Time; up over Get Up Time at the end, or over the reaction's own time when that is shorter; the higher of the two curves, so short reactions never drop too far; the throat brings him up from a bend in 0.3 s), the curl of Curl Up (`Curl`), the ragdoll moment (end of bend + fall), where the hands go, when weapons drop, the voice lines.

`BodyPose` (pure, unit-tested): one NPC's Height and Injured over his reactions and the let-go after them, each a `SharedFloat` (written only while the mod needs another value, every write checked, left to whatever else set it). `HandRules` (pure, unit-tested): the IK weight over the reach time, the anchor's travel, place / hold / clear / yield per hand.

`ReactionController` + `ReactionBody` (game side): Begin = voice, drop weapons, brain off, stun clip (throat only), the first pose frame at once (from what was shown before the knock-out), hand anchors at weight 0. Each frame = ragdoll fall + hold (Ragdoll; the ragdoll then has the height), Height and Injured, hands, no walking, groans. End = hold back, brain on (after the stun clip's end for the throat, at once when hit again); the body lets go over the following frames, then the NPC is forgotten after Time Between Hits. Death, despawn, unload: undo at once. Debug Logging: `LOW BLOW`, `SKIP`, `REACTION | <npc> | Throat start / end (time up)`, `HANDS`, `SOUND`, `POSE JUMP`.

## Performance

Per hit: one classification (a few vector operations, three wardrobe lookups). Per frame: nothing while nobody reacts; else one small state step per reacting NPC (no allocation: settings objects are kept and refilled). Show Zones (debug, off by default) walks the active creatures every frame. Not measured in the game.

## Harness

Scenarios (Linux, `tools/harness.sh`; one fresh prefix per run, files run in name order, smoke first):

| File | Checks |
|---|---|
| `0-smoke.txt` | load lines, 41 options with categories and defaults (chances 100/100/50/100 %, Allowed Hits by its title, Throat Sound Random), own sounds loaded (1 throat, 1 groin, the broken file skipped), game clips found (4 throat, 2 groin), a live toggle, no exceptions |
| `1-throat.txt` | throat punch: `LOW BLOW`, Throat start, the own throat file plays (not a game clip), picture of the hands, end after 3 s, brain back without a tree (HumanDummy); chest punch `OutsideZones`; slash `HitNotAllowed`; Own Sounds off: a game throat clip (not the voice's line); Throat Sound 2: only `Male_Shout-of-Pain_054`, repeats included |
| `2-groin.txt` | groin punch at Groin Knockdown Chance 0 %: Groin start, the own groin file, picture bent over, the repeat is the game's `heavybreath`, end after 4 s; at 100 %: Down start (groin), the own groin file, picture down, end; Own Sounds off: a game groin clip (not the voice's `hit`), repeats `heavybreath` |
| `3-combo.txt` | throat then groin: Down start (both hits), film + picture down, a hit while down ignored, end, alive, no tree after the wake; Ragdoll: Destabilized, held, then up, no tree |
| `4-refusals.txt` | woman refused, then reacts with Men Only off; second hit after the window starts its own reaction; mod off mid-reaction ends it |
| `5-show-zones.txt` | Show Zones off removes the hit markers with the zones; Show Zones with a real physics hit (`player-stab` into a downed NPC, refused as Pierce): no "Destroying components immediately" error, nothing bumps into `ThroatBalls.Hit` (since 2026-11-30 the stab no longer reaches the NPC, see "Flicker scan") |
| `6-next-hit.txt` | Next Hit Ends Reaction: throat or groin ended by a chest punch, a downed man gets up, Not On The Ground, Never |
| `7-transitions.txt` | Pose Trace on, no `POSE JUMP` in: groin; groin then throat (hands travel); throat then groin down (hands travel); the same spot again while he straightens up; hit again (let-go lines); mod off while down; ragdoll fall (no "set by something else": handed over). Then a grab of his forearm takes that hand (`taken by something else`) and the hand returns to the groin after the release |

`tools/harness.sh` runs a copy of the mod (`artifacts/harness-mod/ThroatBalls`) with the test sounds of `harness/fixtures/Sounds` added to its `Sounds` folder (`--as-shipped`: without them, for `harness/films/sound.txt`, the films with sound to listen to; `harness/films` is not part of the regression runs): `throat-test.wav` (16-bit mono tone), `groin-test.wav` (32-bit float stereo tone), `groin-broken.wav` (not a WAV), next to the shipped `throat-choke.wav`. The release ships `Sounds/README.txt` and `Sounds/throat-choke.wav`; `tools/deploy.sh` copies those two and never touches the player's other files.

Every scenario but the smoke pins the four chances (reactions 100 %, groin knockdown 0 % unless the case tests it, both hits 100 %), so no run depends on a roll.

`hit-npc` raises the hit through `Creature.Damage` (no physics contact, so it runs outside the contact callback; `5-show-zones.txt` uses a real stab for that reason); the contact point is the part's position moved with `at=` (BasHarness 1f678cf, added for this mod).

## Build

```sh
dotnet test                                                  # unit tests (no game needed)
dotnet build src/ThroatBalls -c Release                      # mod in dist/ThroatBalls
dotnet build src/ThroatBalls -c Release -p:DeployToGame=true # copy into the game's Mods folder
tools/harness.sh                                             # headless scenarios via BasHarness (Linux)
tools/deploy.sh                                              # both installs (Linux)
# other install path:  -p:BasDir="/path/to/Blade & Sorcery"
```

Log: `Player.log` - all lines start with `[ThroatBalls]`.

## State-change audit (2026-11-28)

Status 0.7.2 (2026-11-30): findings 1, 3, 6 and 7 fixed, 2 settled by reading (waking the brain stops the clip), 4 left to the films (see "Flicker scan"), 5 unchanged (a normal end lets the last sound ring out on purpose).

Audit against the rule set "State changes without glitches or side effects": every visible switch the mod makes happens exactly as specified, never a frame in the wrong state; an explicit state machine instead of scattered flags; prepare, then show; clean starts and ends; robust against repeats and interruptions; every side effect (brain, animator, IK, ragdoll, audio, events) set and fully given back; checked by a per-frame log or a frame-wise test. The rule file `D:\Modding\claude-md-state-changes.md` was not found on disk, so the audit used the rule summary given with the task. Code read only: nothing built, run or changed.

Labels: **read** = seen in the code; **derived** = follows from code that was read; **guessed** = not backed by code or a run.

1. **One failing NPC stops every reaction from ending.**
   Transition: any reaction's per-frame tick throws. Rule: interrupts must not leave state stuck; side effects always given back.
   What happens: `Update` walks all reactions in one `foreach` with no per-entry guard; `ScriptUpdate` only logs the exception. An exception in one `Tick` (e.g. `creature.brain` or `creature.locomotion` null at `Hold`) aborts the loop every frame, so the NPCs after it in the dictionary never reach `End`: brain off, hands on the IK anchors, bent over, for good. The `done` removal after the loop is skipped too.
   Evidence: `src/ThroatBalls/ReactionController.cs:83-94`, `:141-144` (read); `src/ThroatBalls/ThroatBallsScript.cs:72-79` (read); that a null brain/locomotion occurs on a living NPC (guessed).
   Fix: try/catch per reaction inside the loop; on failure `Undo(r, "error", wake: true)` and remove only that one.

2. **Mod unloaded during a throat reaction: the stun clip keeps running.**
   Transition: `ScriptDisable`/`ScriptUnload` -> `ReleaseAll` -> `Undo(wake: true)`. Rule: everything set is given back.
   What happens: `Undo` sets `PlayedClip = false` without `creature.StopAnimation()`, unlike `End`. The brain is woken, but the `HumanStun` clip the mod started is left to the game.
   Evidence: `src/ThroatBalls/ReactionController.cs:247-273` vs `:220-223` (read); whether the woken brain or the clip's own end stops it (guessed, not seen).
   Fix: in `Undo`, call `creature.StopAnimation()` when `PlayedClip` and the creature is alive.

3. **Hands jump to the throat or groin and back in one frame.**
   Transition: reaction start (`SetHands`) and end (`ClearHands`). Rule: clean animation start and end, no pop.
   What happens: the IK anchor is set with position weight 1 at once and cleared with `SetHandAnchor(side, null)` at once; nothing blends the weight. The height and the fall are eased by `PoseRules` (0.3 s bend, Fall Time, Get Up Time), the hands are not.
   Evidence: `src/ThroatBalls/ReactionBody.cs:143-145`, `:157-168` (read); DEVELOPMENT.md "API check": `IKControllerFIK` sets weight 1/1 (read); that it shows as a visible jump (derived; whether FinalIK smooths it internally is guessed).
   Fix: ramp the hand weight in `Hold` over a short reflex time (as `PoseRules.BendTime`), and down before clearing the anchor.

4. **Throat turns into Down: the stun clip is cut in one frame.**
   Transition: Throat -> Down (both hits) or Throat -> Groin. Rule: clean animation end.
   What happens: `SetStunClip(r, false)` calls `StopAnimation(interrupt: true)`, which skips the clip's end; the body then starts the bend from wherever the clip left it.
   Evidence: `src/ThroatBalls/ReactionBody.cs:79-83`, called from `ReactionController.cs:186` (read); the look (guessed).
   Fix: check in the headset; if it pops, stop with the end clip (`interrupt: false`) and start the bend after it.

5. **The voice keeps sounding after the reaction ended or the mod was turned off.**
   Transition: reaction end (time up, or mod off). Rule: side effects (audio) reset with the state.
   What happens: `End` does not stop the reaction's audio sources; they are only destroyed when the reaction is forgotten (`Forgettable`: Time Between Hits after the last hit). A choke started just before the end plays on while the NPC fights again; with the mod turned off it plays to its end.
   Evidence: `src/ThroatBalls/ReactionController.cs:90-94`, `:107-116`, `:213-240`; `src/ThroatBalls/SoundBank.cs:157-169`; `src/ThroatBalls/Logic/ReactionRules.cs:267-270` (read).
   Fix: stop `r.Voice` in `End` (the spec lets the throat reaction last until the last choke ends, so a normal end only cuts a groin groan; mod-off cuts everything).

6. **Show Zones turned off: hit markers stay up to 5 s.**
   Transition: Show Zones on -> off. Rule: an overlay disappears exactly when switched off.
   What happens: `Update` clears the zone spheres at once but leaves the hit markers to their 5 s expiry.
   Evidence: `src/ThroatBalls/ZoneMarkers.cs:16`, `:40-51` (read).
   Fix: clear the hit markers in the same branch as the zones.

7. **Body changes are tracked in five flags beside the state.**
   Rule: explicit state machine instead of scattered flags.
   What happens: `ReactionState` is a real state (pure, unit-tested), but what was changed on the body sits in `BrainOff`, `PlayedClip`, `HeightSet`, `InjuredSet`, `KnockedDown` plus anchors, set and cleared in different places; finding 2 is one of these drifting apart (`End` and `Undo` clear them differently).
   Evidence: `src/ThroatBalls/Reaction.cs:17-35`; `ReactionController.cs:213-273` (read).
   Fix: one "undo everything applied" routine used by both `End` and `Undo`, differing only in the wake-up timing.

What holds up (read): event hooks are guarded and removed (`ThroatBallsScript.cs:91-110`); death, despawn and unload undo at once, and the delayed wake-up checks a generation counter so a stale one does nothing (`ReactionController.cs:224-233`, `:271`); the same blow counted twice is caught (`SameBlow`); the no-stand-up hold is a list without duplicates per the API check; hit markers get their collider disabled before the next physics step.

### Not verified

- Nothing was built, run, or checked in the game or the harness. All findings come from reading the code.
- Not checked: whether the IK hands and the stun-clip cut actually show as a pop in the headset (findings 3, 4); whether the stun clip stops by itself after `ReleaseAll` (finding 2); whether a living NPC can have a null brain or locomotion (finding 1).
- There is no frame-wise check of the reaction's start and end: the harness scenarios check log lines and end states. A per-frame trace of hand IK weight, animator Height and brain state over one reaction, or a filmed run of the start and end at full frame rate, would settle 3 and 4.
