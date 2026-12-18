# Verification · 可复算的验收

The business tests here run outside Unity. The animation CSV files are exports from prior Windows x64 playtests with scripted input and a separate test save. Every value below is scoped to the recorded route, fixture and build.

## Business rules

From the repository root, run with .NET 10 SDK.

```sh
dotnet run --project projects/paw-corner/tests/PetShop.DomainTests/PetShop.DomainTests.csproj --configuration Release
```

The published code has been checked with **84 passing assertions**. The harness covers replenishment and checkout, failed-save retries, confirmation and next-day arrival, closing with outstanding work, the dream latch, and dog and cat care. The library targets `netstandard2.1` and has no Unity dependency. [Rule tests](../tests/PetShop.DomainTests/DomainTests.cs).

## Paired turn test

Both Windows builds recorded the same crosswalk input at 30 Hz. Across the 412 matched frames, root position and heading agreed at the precision stored in the CSV. This test isolates the white Cat03's ordinary flat-ground turns.

| Motion | Frames | v0.21.35 | v0.21.36 |
| --- | --- | ---: | ---: |
| Gentle turn, 44° | 155–184 | 7.36 mm | 2.30 mm |
| Right turn, 90° | 207–236 | 33.46 mm | 1.78 mm |
| Left turn, 90° | 260–289 | 43.20 mm | 1.50 mm |
| Standing turnaround, 180°, and first step | 325–376 | 98.95 mm | 1.39 mm |
| Stop | 389–411 | 3.44 mm | 3.64 mm |

![Maximum planted-paw drift before and after the turn change, with the stop result retained](../media/paw-turn-results.png)

A planted sample requires the absolute sole clearance `Gap` to be at most 3 mm and the tracked point's `Height` to be at most 4 mm. For each paw, collect contiguous runs of four or more such samples. Find the maximum pairwise XZ displacement of that same pad point within each run, then the maximum for the segment. The result includes some natural rolling of the paw. Three sharp-turn windows contain 112 frames. The count with fewer than two soles within 3 mm dropped from **45 to 0**. Stop drift rose by 0.20 mm.

Position, clearance, and pad values in the files are in metres. Time is in seconds and yaw is in degrees. `FL`, `FR`, `HL`, and `HR` identify the front-left, front-right, hind-left and hind-right paws.

```sh
python projects/paw-corner/tools/measure_paw_slip.py
```

The script runs with Python 3.8 or newer and uses only the standard library. [Before CSV](../data/turn-before-v0.21.35.csv) · [After CSV](../data/turn-after-v0.21.36.csv) · [Python source](../tools/measure_paw_slip.py).

## Drinking and high landing

Earlier Windows build **v0.21.33**. These are separate gameplay traces with their own frame numbering.

- **Bowl.** The water surface had a recorded height of 65.1 mm and a visible radius of 102.4 mm. At frame 33 the tongue tip remained 1.1 mm above the water with zero ripples. Frames **34, 48, and 61** produced three distinct sips, with a deepest measured dip of about **1.2 mm** and a largest horizontal ripple offset of **1.23 mm**. In side and three-quarter views the tongue withdrew behind the lower lip. [Drinking data](../data/drink-v0.21.33.csv).
- **High fall.** The tester used two stacks of boxes to reach the recycling bin, then ran off the edge. The drop was **1.181 m**, with zero jumps from the rim. Frames 25 and 27 show chest and hip overlays peaking at 29.7° and 42.9°. The front paws first came within 12 mm of the ground at frame 37, with hind paws at frames 42 and 44. Sole gaps at frame 62 were 0.0, 0.4, 0.5 and 0.4 mm. The cat stood through frame 64 and resumed on the next forward input. [Landing data](../data/fall-v0.21.33.csv).

The turn test covers a short route and a few follow-up maneuvers. Other surfaces, physical keyboard and mouse handling, and the full business day were outside that run. The drink review checked sampled mesh points and side views, so fine mouth-mesh intersections remain unverified.
