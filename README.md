# Throat Balls

A Blade & Sorcery mod. Punch or kick a man in the throat or between the legs and he feels it.

## How it works

- **Throat:** hit him on the Adam's apple. He grabs his throat and gags for a few seconds.
- **Groin:** hit him between the legs. He doubles over with his hands on his groin. Half the time he goes down right away.
- **Both, one after the other:** he grabs his groin and goes down. After a while he gets back up.
- **On the ground:** a man lying on the ground can take a throat or groin hit too, whatever put him there. He cries out and stays down longer.
- Every one of these has its own chance in the Mods menu.
- Only men react, and only where no metal armor covers the spot. Leather and cloth don't protect.
- By default fists, kicks and blunt weapons count (maces, pommels). Blades don't.
- While he reacts, he doesn't fight back. Your next hit anywhere else ends that: he is back in the fight, and a man on the ground gets up.
- You can still shove, grab and throw him like any enemy. Knock him over and he stays down until the reaction is over, then gets up.

## Install

Copy the `ThroatBalls` folder into
`Blade & Sorcery/BladeAndSorcery_Data/StreamingAssets/Mods`, or install it with your mod manager.

## Mod Menu

Open the book, go to **Mods**, pick **Throat Balls**. Changes apply at once.

**Throat Balls**

| Setting | Default | Range | What it does |
|---|---|---|---|
| Throat Balls Enabled | on | | Turns the mod on or off |
| Men Only | on | | Off: women react too |
| Metal Armor Protects | on | | Metal armor on the spot stops the hit |
| Allowed Hits | Fists, Kicks, Blunt Weapons | Fists, Kicks, Blunt Weapons; Fists And Kicks Only; Any Hit, Blades Too | What can land the blow |
| Min Hit Speed | 1.5 m/s | 0–6 m/s | How hard you must hit |
| Drop Weapons | When They Go Down | When They Go Down, Always, Never | When he lets his weapons fall |
| Sounds | on | | He gags, groans and gasps |
| Own Sounds | on | | Plays the sound files in the Sounds folder: the choke that comes with the mod and your own (see below). Off: the game's sounds |
| Grace Period | 1 s | 0–3 s | Right after he is hit, how long your other hits do not snap him out of it. 0 = the very next hit does |
| Next Hit Ends Reaction | Always | Always, Not On The Ground, Never | Your next hit on him ends the reaction and he fights on. Not On The Ground: a man on the ground stays down. Never: he stays helpless until the time is up |

**Throat**

| Setting | Default | Range | What it does |
|---|---|---|---|
| Throat Hits | on | | Throat hits count |
| Throat Reaction Chance | 100 % | 0–100 % | Chance a throat hit gets to him |
| Throat Duration | 2 s | 1–15 s | How long he holds his throat |
| Throat Sound | Random | Random, Sound 1–4 | Which of the game's four choke sounds he makes when Own Sounds is off. Random: a different one each time |
| Punch Sound | on | | Adds a strong punch sound to his first choke. The game plays its own hit sound as well |
| Choke Repeats | 2 | 0–5 | How many more times he chokes after the first. He holds his throat until the last one ends |

**Groin**

| Setting | Default | Range | What it does |
|---|---|---|---|
| Groin Hits | on | | Groin hits count |
| Groin Reaction Chance | 100 % | 0–100 % | Chance a groin hit gets to him at all |
| Groin Knockdown Chance | 50 % | 0–100 % | Chance a groin hit alone takes him down |
| Groin Duration | 4 s | 1–15 s | How long he stays doubled over |
| Groin Sound | Ooh | Ooh, Owww | What he cries a moment after a groin hit: a deep, drawn-out ooh, or a long, loud owww |

**Going Down** (both hits in a row, a groin hit alone, or a hit on a man on the ground)

| Setting | Default | Range | What it does |
|---|---|---|---|
| Both Hits Take Him Down | on | | Throat and groin in a row put him on the ground |
| Both Hits Knockdown Chance | 100 % | 0–100 % | Chance both hits take him down |
| Hit Order | Either Order | Either Order, Throat Then Groin, Groin Then Throat | Which hit must come first |
| Time Between Hits | 4 s | 1–10 s | How soon the second hit must follow |
| Down Duration | 8 s | 2–30 s | How long he stays down |
| Fall Style | Curl Up | Curl Up, Ragdoll | Curl Up: he sinks down holding his groin. Ragdoll: he drops limp |
| Hits While Down | on | | A man on the ground, whatever put him there, can take a throat or groin hit too. He cries out and stays down longer |
| Stay Down Time | 5 s | 1–30 s | How long such a hit keeps him on the ground |

**Debug**

| Setting | Default | What it does |
|---|---|---|
| Debug Logging | off | Writes every hit to the game log, for bug reports |
| Show Zones | off | Shows the throat and groin spots as colored balls, to adjust them |
| Pose Trace | off | Writes his pose to the game log every frame while he reacts, to hunt down flicker. Makes the log large |

**Advanced**

Fine tuning. The defaults fit most players.

| Setting | Default | Range | What it does |
|---|---|---|---|
| Max Hit Angle | 100° | 30–180° | How far to his side you may stand. 180 = even from behind |
| Groin Sound Delay | 0.1 s | 0–2 s | How long after the hit he cries out, as in a slapstick show. 0 = at once |
| Groan Interval | 3 s | 0–10 s | How often he groans after a groin hit. 0 = only once |
| Throat Zone Size | 9 cm | 3–15 cm | How big the throat spot is |
| Throat Forward Offset | 5 cm | -5–15 cm | Moves the spot forward or back |
| Throat Height Offset | 5 cm | -10–15 cm | Moves the spot up or down |
| Groin Crouch Height | x0.6 | x0.3–x1 | How far he bends down |
| Groin Zone Size | 9 cm | 3–20 cm | How big the groin spot is |
| Groin Forward Offset | 8 cm | -5–20 cm | Moves the spot forward or back |
| Groin Height Offset | -8 cm | -25–10 cm | Moves the spot up or down |
| Lying Height | x0.2 | x0–x0.6 | Curl Up: how low he lies |
| Fall Time | 1 s | 0.2–3 s | How long he takes to go down |
| Get Up Time | 1.5 s | 0.5–4 s | How long he takes to get up |

## Sounds

Hit on the throat, he chokes. The choke comes with the mod (`Sounds/throat-choke.wav`, from ZapSplat). His first choke lands with the game's strong punch sound (Punch Sound). With Own Sounds off he chokes with one of the game's four choke sounds instead (Throat Sound picks one, or Random). Hit between the legs, the game's own hit sound lands (light or heavy by the hit), and a moment later he lets out a deep "ooh" (Groin Sound, or a long "owww"; both come with the mod), then breathes hard. With Own Sounds off he grunts with one of two of the game's hit sounds instead.

### Your own sounds

You can add your own sounds:

1. Open the `Sounds` folder inside the mod's folder.
2. Put WAV files in it. Name them `throat...wav` for the choke (for example `throat-gag.wav`) and `groin...wav` for the "ow" (for example `groin-ow.wav`).
3. Start the game.

- The throat sound plays when he is hit and again while he holds his throat. The groin sound plays once, when he is hit.
- Several files per spot take turns.
- Use WAV, 16-bit is safest. MP3 and OGG are not read.
- Your throat files take turns with the choke that comes with the mod. Delete `throat-choke.wav` if you only want yours.
- No files, or Own Sounds off: the game's sounds play.

## Credits

- Choke sound: ZapSplat (https://www.zapsplat.com)
- Groin "ooh": "Damage Hurt ooh!" by gunpowderstudios (https://freesound.org/s/863709/), public domain (CC0)
- Groin "owww": "Hit, OWWWWWWWW!" by xtrgamr (https://freesound.org/s/261855/), CC BY 4.0 (https://creativecommons.org/licenses/by/4.0/), shortened

## Works with

- Mods that change how enemies react to wounds (for example Realistic Deaths) may react to the same hit. Not tested together yet.

## Known limits

- A man on the ground who was put there by something else only cries out and stays down. He doesn't grab his throat or groin. A crippled man (Heel of Achilles) keeps crawling.
- If you grab a man's arm while he reacts, your grab takes that hand. It goes back to the spot when you let go. Anything else that moves his body (your grab, a fall, another mod) takes over the same way.

- Tested in the game once (throat and groin hits). The spots, the bend and the fall are first guesses: turn on Show Zones to see the spots.
