# PAW CORNER · 街坊宠物店

**Run a neighborhood pet shop by day. Explore the same block as a cat after closing.**

白天在柜台接单、补货、照顾猫狗。打烊后变成白猫，从离地三十厘米的视角重新认识这条街。

[中文项目主页](projects/paw-corner/README.md) · [Art direction](projects/paw-corner/docs/art-direction.md) · [Engineering](projects/paw-corner/docs/engineering.md) · [Windows playtest data](projects/paw-corner/docs/verification.md)

![Promotional concept illustration of a white cat in front of PAW CORNER at dusk](projects/paw-corner/media/paw-corner-cover.jpg)

*Promotional concept illustration · 宣传概念图*

## One shop, two ways to play

| Day shift | After closing |
| --- | --- |
| Refill shelves from the stockroom, ring up a sale, or pause intake to finish grooming a nervous animal. Take stock at closing and place an order for the next morning. | Follow the curb, nose a cup off a ledge, drink from a bowl, and look for surfaces you can climb. Each interaction has a contact point to hit and a way back into movement. |

## A small game with measurable details

- **A 180° turn with a first step** went from **98.95 mm to 1.39 mm** of maximum planted-paw drift on a matched Windows test route. The stop segment rose from 3.44 mm to 3.64 mm. Both traces and the measurement script are available. [Read the comparison](projects/paw-corner/docs/verification.md#paired-turn-test).
- **A tongue touch makes a ripple.** The check measures the skinned tongue surface against the water surface. A separate fall trace records how each paw returns to the ground. [See the animation design](projects/paw-corner/docs/engineering.md#cat-interactions).
- **84 assertions run outside Unity.** The C# shop rules cover restocking, failed-save retries, checkout, next-day arrival, and cat and dog grooming. [Browse the source](projects/paw-corner/src/PetShop.Domain) · [Run the tests](projects/paw-corner/docs/verification.md#business-rules).

Built in **Unity 6 with URP**. This public edition includes the art guide, selected original source, and playtest evidence. [Asset credits and publication scope](projects/paw-corner/docs/asset-provenance.md).

[Data analysis projects](projects/) · [Notebooks](notebooks/)
