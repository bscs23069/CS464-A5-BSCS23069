# CS464 Assignment 05 · Mayasa Fakhar · BSCS23069

**Video (90–180 s):** https://drive.google.com/file/d/1btSIjnObiuaZERi5LmqfhxvjgKI3Xhc4/view?usp=sharing (1:51)

<p>
<img src="Docs/level-1.png" width="320" alt="Level 1 in its own light">
<img src="Docs/level-4.png" width="320" alt="Level 4 in its own light">
<img src="Docs/build-framestats.png" width="240" alt="FrameStats on the HUD of a build">
</p>

This repo is a copy of my Assignment 04 repo (history and both branches), carried on in Unity 6.3 (6000.3.27f1). **Flag Run** is the same game: a main menu, five levels and credits. Each level now has its own light, a door at the start that opens on an Animator Controller, coins that spin and bob in code, and an intro. I also measured the game in a development build before and after one performance fix.

- **Play:** open `Assets/Scenes/MainMenu.unity` and press Play.
- **Controls:** WASD or the arrow keys to move, Space to jump, **E** to open or close the door when you're next to it, Esc to pause.

<p>
<img src="Docs/level-2.png" width="250" alt="Level 2, late afternoon">
<img src="Docs/level-3.png" width="250" alt="Level 3, night by the fire">
<img src="Docs/level-5.png" width="250" alt="Level 5, the storm">
</p>

## The lights

`LevelLighting.cs` holds one array, `Looks`, with a row for each build index. In Awake it writes the scene's row: the sun's colour, intensity and angle (the time of day), the ambient colour (Environment Lighting set to Flat, because on Skybox the colour is ignored), the fog (Exponential Squared), and the camera's background. The background is the fog colour, so the fog fades into the sky. Credits (index 6) uses row 0. A level is 90% fogged at 1.52 / density.

| Level | Mood | Sun · intensity | Ambient | Fog · density | Lamps · range | Lamp mode | Why |
|---|---|---|---|---|---|---|---|
| Menu (0) | a room with the lights on | #FFFFFF · 0.60 | #4A5568 | none | — | — | The menus are only UI, so there is no sun and no fog. The row keeps the ambient even and the background the menu's own indigo, so the text reads |
| 1 | morning | #FFE6C4 · 1.10 | #6F86A6 | #A9BCD4 · 0.000 | 1 · 6 m | baked | A low sun (28°, from the east) at full strength gives long, warm shadows, and a cool ambient fills them. Clear air, no fog: it's the first level, and the flag 47 m away should be seen from the start. One warm lamp over the flag is the only warm spot. It never moves, so it's baked |
| 2 | late afternoon | #FFBE7A · 0.95 | #5C6A88 | #C4B49C · 0.006 | 2 · 5, 4 m | mixed | An orange sun just 18° up, from the west. Dusty haze, 90% at 253 m: the far end goes soft, but the goal 54 m away still shows. One lamp hangs over the narrow walkway where you can fall, and one over the goal terrace. They're mixed, so their direct light is realtime on the moving player and only the bounce is baked |
| 3 | night, by the fire | #4C5C7C · 0.28 | #222B42 | #0D121B · 0.012 | 1 · 9 m | realtime | Moonlight: the dimmest sun, a dark blue ambient, and near-black fog, 90% at 127 m. Everything is dark except the fire beside the goal, which lights the flag and the coins around it. The fire is realtime because it flickers (Perlin noise) |
| 4 | ice cavern | #BDE4FF · 0.55 | #3C5A78 | #14304A · 0.020 | 1 · 7 m | baked | A cold shaft of light straight down (76°), and a deep blue fog, 90% at 76 m. One pale cyan lamp over the goal. It's baked, and light probes carry it to anything that moves through it: the player and the coins by the goal |
| 5 | the storm | #C6CDDA · 0.50 | #545F6D | #394049 · 0.024 | 1 · 12 m | realtime | A flat grey overcast and the thickest fog, 90% at 63 m: the goal, 60 m away, is hidden at the start. A strong beacon over the flag pulses slowly (Perlin) across 12 m, so its light is what you walk towards. It's realtime because it pulses |

The brightest sun is 1.10 and the dimmest 0.28, so 3.9 : 1. Some more choices:

- **Shadows.** The sun is the only realtime shadow in every level: one shadowed light, under the limit of 3. The baked lamps' shadows are in the lightmap.
- **Level 3's fire.** It cast hard realtime shadows before my performance fix. See the frame section.
- **Baking.** The level geometry (floors, walls, blocks and the gate walls) is static and marked *Contribute GI*. Levels 1, 2 and 4 are baked with the Progressive CPU lightmapper, and I re-baked them every time the builder rebuilt the levels. Levels 3 and 5 have no baked lights, so they have no lightmaps.
- **Light probes.** Levels 1, 2 and 4 have a probe grid over the floor, every 4 m along the level and 2–3.5 m apart across it, at 0.5, 2.5 and 4.5 m up. This is what lets the baked lamps reach the player, the door, the guards, the crushers and the coins, which all move.

## The door

`Assets/Prefabs/Door.prefab` sits in a gate wall across each level's start room, 2 m in front of the player. The root holds the Animator, the `Door` script and a 3D AudioSource on the SFX group. The clips key a **Hinge** child, not the root.

The controller is `Assets/Animations/Door.controller`. It has four states (Closed, Opening, Open, Closing) and one bool parameter, `Open`.

| | Value | Why |
|---|---|---|
| Clips · swing | Door_Open, and Door_Close with its keys reversed · 0.6 s (36 frames) · 92° | 0.6 s is quick enough not to block you and long enough to see the door swing. 92° takes it just past square, so it's clearly out of the way. The angles are negative on the hinge's Y axis, so it swings away from the player |
| The curve | an ease with a small overshoot: 68.7° at 0.15 s, 94.3° at 0.30 s, peak 96.9° at 0.38 s, back to 92° at 0.6 s | Most of the swing happens early, so the door feels pushed, not motor-driven. The 4.9° overshoot is the door's weight carrying it past its stop. A linear clip would stop dead, like a robot. The tangents are Clamped Auto, so the peak key is flat and the swing doesn't wobble around it |
| Close delay · range | 1.5 s · 3 m | 3 m is about one step from the doorway, so E only works when you're at the door. The door closes 1.5 s after you leave that range, which is time to walk through and clear the swing. Standing in the doorway keeps it open |
| Blend · exit time | 0.08 s · at a clip's end only | The two bool transitions (Closed → Opening, Open → Closing) have no exit time and a 0.08 s blend, so pressing E answers at once. Opening → Open and Closing → Closed wait for the clip's end, with no blend, so the swing always finishes. The states don't write defaults, so Open and Closed hold the last pose |
| Animation Events | Door_Open at 0.02 s (frame 1): `door-open` · Door_Close at 0.58 s (frame 35): `door-shut` | `door-open` is the latch letting go and a creak, at the first frame the door moves. `door-shut` is the thud and the latch catching, as the door reaches its frame. Each event calls `Door.DoorSound(string)` on the root, so the sound is the clip's, on the right frame |

**One method writes the parameter.** The `Open` id is hashed once, in `static readonly int OpenId = Animator.StringToHash("Open")`. The E key, the level intro and the auto-close all call `Door.SetOpen`, so `IsOpen` can't disagree with the Animator. An "E open" label shows over the door while you're in range and it's shut. For example, after a respawn the door may have closed behind you.

## The pickup

`PickupSpin.cs` is on every coin. It moves the coin's **Visual** child, so the trigger on the root stays still. There's no clip and no Animator, just three lines in Update:

```csharp
visual.Rotate(0f, degreesPerSecond * Time.deltaTime, 0f, Space.Self);
float bob = Mathf.Sin(Time.time * bobSpeed * 2f * Mathf.PI + bobPhase) * bobHeight;
visual.localPosition = rest + new Vector3(0f, bob, 0f);
```

| Spin · bob | Phase across a row | Pooled | Why |
|---|---|---|---|
| 90° a second · 0.12 m at 1.5 bobs a second | bobPhase 0, 1.1, 2.2, 3.3 … (radians), in each level's coin order | The coin is switched off when collected, not destroyed. Its sparkle is pooled: 6 made at Awake, and each one goes back to the pool when it finishes | **Spin:** one turn every 4 s is slow enough to read as a coin. It's in degrees a second, so it's the same speed at 30 fps as at 120 (a test measured 90.0° a second). **Bob:** 0.12 m is visible from the camera 10 m away without the coin looking loose, and a sine turns round on its own. **Phase:** 1.1 rad (63°) between neighbours, so a row ripples instead of bobbing together; a test saw one row at heights from −0.11 to +0.11 m at once. **Pool:** a coin and a sparkle per pickup was the allocation I removed (below) |

## The frame, in a development build

**How I measured.** I made two Windows development builds: `Builds/Before` (the commit "… before the performance fix") and `Builds/After` (the fix commit).
- **The benchmark.** Started with `-bench`, a build runs `BenchRunner.cs` instead of waiting for you. In each level it waits out the intro, then puts the player on every coin in turn, 0.4 s apart, for 8 s.
- **What it records.** For every frame it records the frame time and two Profiler counters, read with `ProfilerRecorder`: **Batches Count** (the number in the Profiler's Rendering module) and **GC Allocated In Frame**. It also records whether a garbage collection ran. These are the same counters FrameStats shows.
- **The setup.** The window was 1280 × 720 with vsync off, so a frame's time is its cost. My target is 60 fps, which means 16.7 ms a frame. The machine is my laptop, which has no separate graphics card.
- **The runs.** I ran each build three times. The first launch of a freshly built exe had one-off stalls, 48 ms and 213 ms, while Windows and Unity loaded it for the first time. So the table uses runs 2 and 3 of each build. The raw frames are in `Docs/perf/`.

| Reading | Before | After | Cause |
|---|---|---|---|
| Average frame | 8.2 ms (8.11, 8.30) | 8.2 ms (8.23, 8.16) | No change: about half of the 16.7 ms budget either way. Fewer draw calls didn't make the frame faster on this laptop, so it isn't held back by draw calls; it's probably the drawing itself, the pixels and the fog |
| Worst frame | 12.2 ms (Level 3, both runs) | 11.8 ms, 12.1 ms (Level 3) | Level 3 was the slowest level, at about 10 ms a frame against 7–8.7 ms elsewhere. Its fire was a realtime Point light with hard shadows, which draws every shadow caster into a 6-face cube map. I turned that shadow off: Level 3's batches went from about 120 to 70, but its worst frame only dropped about 0.3 ms |
| Batches | 147 (median of all frames; by level 57, 92, 120, 197, 150) | 115 (by level 44, 80, about 70, 147, 119) | The level geometry is marked Batching Static, with Static Batching on in Player Settings, so walls and floors that share a material draw together. There's one material per family of props: Floor, Wall, HighBlock, Coin, Spikes, Goal, Door and so on, 17 in all, each one asset shared by every prop of that kind. Level 3 also lost the fire's shadow passes |
| GC Allocated In Frame | 104–128 B on the frame of a pickup (598 B on the first one); 0 B in an ordinary frame | 0 B on most pickup frames, 24–48 B on a few, 302 B on Level 1's first; 0 B in an ordinary frame | The pool: the sparkle is rented and returned, not created and destroyed, the coin is switched off, and the HUD's "Coins 3/6" uses `SetText` with number arguments instead of building a new string. No garbage collection ran in any measured run |

Not fixed, on purpose:
- **The goal message.** The first time "The goal is open!" shows, about 12 KB is allocated while its text is set up. It happens once per level, in both builds.
- **24 B on the benchmark's own frames.** A 24 B allocation shows up on the exact frames where the benchmark moves the player, in both builds, so it comes from the measuring, not the game.

**FrameStats** (`FrameStats.cs`, its own canvas in every level) is on the HUD of a development build and switches itself off in a release build. It shows three lines, rebuilt four times a second with `TMP_Text.SetText` number arguments, so the overlay doesn't allocate:
- the average and worst frame of the last quarter second;
- the Batches Count;
- the most GC Allocated In Frame in that quarter.

| Before (Level 1) | After (Level 1) |
|---|---|
| <img src="Docs/build-framestats-before.png" width="380"> | <img src="Docs/build-framestats.png" width="380"> |

## The first two seconds

`LevelIntro.cs` starts two coroutines in Start:
- **The sun comes up.** It goes from 0 to the intensity LevelLighting set in Awake, over 1.5 s with `Mathf.SmoothStep`.
- **The door opens on its own.** After 0.9 s (`yield return new WaitForSeconds(doorAtSeconds)`), it calls the same `SetOpen(true)` the E key uses.

Coroutines don't hold the frame, so you can move from the first frame. A test checked the sun goes 0 → 1.10 and the door reaches −92° by 1.6 s, peaking at −96.9° on the way.

## Answers

1. **Which mode my sun and one lamp use, and what that costs me:** My sun is Realtime in every level. The intro and LevelLighting change it while the game runs, and it casts the only realtime shadows, so every shadow caster is drawn again into its shadow map each frame. Level 1's goal lamp is Baked. It costs nothing while playing, but its light is frozen in the lightmap: it can't flicker, it needs a re-bake after any wall moves, and moving things only get it through light probes.

2. **What my Animator Controller's parameter does, and why the swing is not in the script:** `Open` is the controller's only parameter, a bool. True takes the door from Closed into Opening, and false takes it from Open into Closing. `Door.SetOpen` is the only method that writes it, through an id hashed once, and the E key, the intro and the auto-close all call it. The swing's shape, its ease and its 4.9° overshoot, is keyframes I tune in the Animation window. The sounds are events on the clips' frames. The script only decides when.

3. **What allocated in my Update, and what the fix was:** Nothing allocated in every frame, but some frames did. A pickup Instantiated a sparkle, Destroyed the coin and built "Coins 3/6" with string interpolation: 104–128 B a pickup. PlayerController's Update also started a squash coroutine on every landing. Now the sparkle comes from a pool of six made in Awake, the coin is switched off, the HUD uses SetText's number arguments, and the squash is a timer in Update.

4. **My worst frame before the fix: what it was, what caused it, what it became:** It was 12.2 ms, in Level 3, in both warm runs. Level 3 was my slowest level, about 10 ms a frame against 7–8.7 ms elsewhere, because its fire was a realtime Point light with hard shadows, drawing its shadow casters into six cube-map faces. With that shadow off and the static geometry batched, Level 3's batches fell from about 120 to 70. Its worst frame became 11.8–12.1 ms, so the shadow wasn't the main cost.

5. **What I cut, and why (Part D):** A camera fly-in from the goal back to the player at the start of each level. It would show off the light and where the goal is, but it takes the camera for about two seconds, and you can't play while it runs. The point of my intro is that you can move straight away, and the fly-in would also replay on every restart and every respawn after a fall.

## Checks before submitting

I ran 11 PlayMode tests on the final version: Assignment 04's nine, updated for the pool, and two new ones.

- **The door:** one bool, `Open`. Both clips are 0.6 s, with their events at 0.02 s and 0.58 s. The intro swings the door to −92°, overshooting to −96.9°, and `SetOpen(false)` shuts it with its sound.
- **The intro:** the sun rises 0 → 1.10, and the game keeps running frames while it does.
- **The coins:** a row is out of step, and the spin measures 90.0° a second.
- **The lights:** every level has its own sun, Flat ambient and Exponential Squared fog from its row, and no more than 3 realtime-shadow lights.
- **The pool:** a pickup switches the coin off, the sparkle goes back to the pool, and nothing is created or destroyed.
- **Assignment 04's flow still works:** a restart from pause, game over, Level 5 to Credits, one music player after three trips, the volume sliders, and one AudioListener in every scene.

## Credits

- Door sounds (latch and creak, thud and latch) · made for this game with Python and numpy · in `Assets/Audio` · no licence needed, my own
- Every other sound effect and the music track · made for this game (Assignment 04) · in `Assets/Audio` · my own
- Liberation Sans · from TextMesh Pro's Essential Resources (Unity) · SIL Open Font License 1.1
- The scripts follow CS464 Lecture 11: LevelLighting, the breathing lamp (Perlin), Door.SetOpen with a hashed id, PickupSpin, the pool's Rent/Return, FrameStats' ProfilerRecorder counters, and the intro coroutines
