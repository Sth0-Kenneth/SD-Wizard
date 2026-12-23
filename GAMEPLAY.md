# SD Wizard

**SD Wizard is a top-down, real-time 1v1 magic duel.** You see the whole courtyard from above. Both wizards move, aim, and cast at the same time. You can play against the CPU or duel over LAN or online.

![Azure sprays fire at Ember while a lightning warning circle appears beneath Azure.](Preview.png)

In this duel, Azure can keep attacking with Flame or move out of the circle before Ember’s lightning hits.

## Meet the wizards

| Character | Appearance | Who controls them |
| --- | --- | --- |
| **Azure** | Blue hat and robes | Player 1 |
| **Ember** | Red hat and robes | Player 2 or the CPU |

Both wizards start each round with **100 HP** and draw from the same six spells. Their pixel-art animations show when they’re standing still, running, casting, taking a hit, or falling in defeat.

## How to win

Each round lasts up to **60 seconds**. Reduce your opponent’s HP to zero or have more HP when time runs out. A tie gives neither player a point. The first wizard to win **two rounds** wins the match.

## Choosing spells

Each wizard starts the match with **three different spells** chosen at random. You keep your spells between rounds. To swap one, select its slot and walk into a purple portal. The portal disappears and replaces that spell with one you didn’t already have. Your other two spells stay in place.

## Spells and effects

| Spell | Effect | When to use it |
| --- | --- | --- |
| **Fireball** | Fires a projectile for **14 damage**. Hold its slot key for **1.2 seconds** and release for a fully charged shot worth **42 damage**. | Fire immediately at an opening, or charge while your opponent is behind cover. |
| **Flame** | Sprays fire up to **110 pixels** while held. Each hit deals **4 damage** and burns the target for 3 more damage over 1.5 seconds. | Keep the stream on a nearby opponent for repeated hits. |
| **Frost** | Sprays ice up to **124 pixels** while held. Each hit deals **3 damage** and slows movement for **1 second**. | Slow a fleeing opponent to set up your next attack. |
| **Shard** | Launches a fast projectile for **11 damage** and causes 6 more damage from bleeding over 1.5 seconds. | Catch an opponent crossing a gap between pillars. |
| **Strike** | Marks a circle on the ground. After about **0.58 seconds**, lightning deals **32 damage** to an opponent inside it. | Aim ahead of a moving opponent or force them out of cover. |
| **Ward** | Shields you for about **0.87 seconds**, blocking damage and preventing new status effects. | Cast it just before a charged Fireball or lightning strike lands. |

## How spells interact

- **Stone pillars** block projectiles. Strike can still target the ground behind a pillar.
- **Opposing projectiles** cancel each other when they collide. A well-timed Shard can stop a fully charged Fireball.
- **Lightning** clears enemy projectiles inside its circle when it lands. If two overlapping Strikes land at the same instant, they cancel each other.
