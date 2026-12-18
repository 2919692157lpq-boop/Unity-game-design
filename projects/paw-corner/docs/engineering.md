# Engineering notes · 工程设计

PAW CORNER is built in Unity 6 with URP. The playable project has two clocks. The shop changes state when players commit decisions such as closing the day or ordering stock. The white cat changes pose every frame as its paws find and leave the ground. The public project includes the first system's C# domain code and captured traces for the second.

## Shop state and saves

```mermaid
flowchart TD
  A["Counter, shelves, grooming UI"] --> B["PetShopBusinessDay"]
  B --> C["Retail inventory and care state"]
  B --> D["Complete candidate day snapshot"]
  D --> E["IBusinessDayStore.Write"]
  E -->|Success| F["Restore candidate into live state"]
  E -->|Failure| G["Keep current state and show save error"]
```

The [business-day code](../src/PetShop.Domain/PetShopBusinessDay.cs) controls the phase, intake and payments. [Retail](../src/PetShop.Domain/PetShopRetail.cs) tracks the item in hand, specific shelf slots, reserves and per-product sales. The player moves a unit from reserve to an eligible empty slot and picks items from actual stock. Checkout consumes the item in hand and updates the receipt and income. Pausing intake blocks accepting new jobs while already-accepted care proceeds. [Care order logic](../src/PetShop.Domain/CatCareOrder.cs) tracks progress and handling stress separately from the counter.

[Closing and purchase code](../src/PetShop.Domain/PetShopBusinessDay.Closing.cs) shows where durability matters. Closing checks for pending jobs and any item or reserve box that is still held. Purchase confirmation makes a complete candidate record with a charge and in-transit stock. The store must accept it before live state switches. A failed write leaves cash, stock and the day at the same boundary, so the player can retry. The next day transfers in-transit units to reserve and clears the arrivals from transit. A small dream discovery can be recorded at a saved boundary. The subsequent door repair updates that boundary without replacing the live work in progress.

```text
confirmed order → in transit → next-day reserve → shelf slot → checkout
```

The full Unity project resolves input, presentation, world objects and the disk-save implementation at the runtime layer. Its Editor tools assemble the scenes, wire references and make the Windows x64 build. The public tests drive the same rules through an in-memory store that can fail on demand. [Test harness](../tests/PetShop.DomainTests/DomainTests.cs).

## White cat locomotion

Movement supplies root position and heading. Existing skeletal clips establish the base pose. The flat-ground turning layer selects a swing paw, holds the planted paw's contact in world space and releases a paw when its stride would overextend. For tighter turns, a foot exchange moves weight between diagonal pairs. The head leads into the turn, the chest and hips transfer the load, and the first walking step continues from the resulting stance.

A trace per frame records the route, heading and all four plantar points. Pairing the same route across builds lets us measure planted-paw drift independently of how often the player turns. The ground sample gates by sole clearance and pad height, then tracks horizontal movement over consecutive support frames. That exposed the worst part of the old 180° turn in the first step as the cat resumed walking. [Data and contact metric](verification.md#paired-turn-test).

## Cat interactions

**Drinking.** The lower-bowl clip establishes the lean and lapping rhythm. Each check samples the currently skinned surface weighted to `tongue.4` and finds its lowest point. A ripple starts when the tip crosses the water plane inside the bowl's visible radius. The contact rearms after the tip clears the plane by over 1.5 mm or leaves the water radius, so a single dip yields a single ripple. Watch the tongue and jaw settle before returning to locomotion. [Drinking trace](../data/drink-v0.21.33.csv).

**High fall.** Lost support, a predicted drop of at least 0.8 m, and at least 0.30 s until arrival gate the righting pose. Near steps fall outside the maneuver. The pose adds offsets to the head, chest, hips, tail and legs on top of the fall clip. The controller retains the fall trajectory. Front paws reach first, rear paws settle, the body absorbs the landing, and the motor can resume walking. [High-fall trace](../data/fall-v0.21.33.csv).

[Windows evidence and test limitations](verification.md) · [Visual standards](art-direction.md)
