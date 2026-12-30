# Why aim at the wall?

**Revenant: Soulbound** · Combat design · Unity 6

A shielded skeleton stands between you and the exit. A straight throw bounces off its shield. I wanted that first block to make you look around the room.

![Combat diagram showing the axe bouncing off the far wall, then the right wall, to hit the skeleton from behind.](./ricochet.svg)

*One way past the shield. The skeleton faces left, so the last stretch of the throw comes in behind it.*

## Two ways through

**Read the room.** The shield checks the direction of the incoming axe. A bank shot can hit the skeleton in the back even while you stand right in front of it. The trajectory preview lets you line up the angle before you throw.

**Keep the rhythm.** Every wall bounce adds one charge. At three charges, an outgoing throw can break a shield head-on. Press throw up to **180 ms before the catch** and the game remembers the input. The axe flies straight back out with one charge already stored. Pressing up to 180 ms after the catch earns the same bonus.

| Starting throw | Charge at release | Wall bounces needed to break a shield |
| --- | ---: | ---: |
| Normal | 0 | 3 |
| Perfect catch | 1 | 2 |
| Perfect catch with the Perfect Rhythm boon | 2 | 1 |

The base axe starts to fall if it hits another wall at full charge. That puts a limit on a bank shot. The third bounce has to send it somewhere useful. A recall can still cut through an exposed enemy, but it cannot break a shield from the front.

## What I would test

Give a player the same shield encounter in a narrow corridor and an open chamber. After the first block, do they change their aim, move around the skeleton or recall the axe? If they keep throwing straight at the shield, I would look at the block effect and the trajectory preview first.

### In the project

[Wall collisions and charge](../Assets/Scripts/Player/SoulBlade.cs#L413-L450) · [Shield direction](../Assets/Scripts/Enemies/Enemy.cs#L296-L323) · [Catch timing](../Assets/Scripts/Player/PlayerController.cs#L183-L246) · [Boon modifiers](../Assets/Scripts/Boons/BoonSystem.cs#L91-L95)

[Full design document in Turkish](../TASARIM.md) · [Controls and setup](../README.md)
