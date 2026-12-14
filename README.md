# Zombie Diner

CS 583 Game Programming, Fall 2026: 3D Game Project

## Group Members

- Nathan Nguyen
- Carter Voight
- Jared Lane
- Jarion Sarmiento
- Andrew Saluta

## Current Target

Zombie Diner is a single-player, wave-based horde defense shooter inspired by *Overcooked* and *Call of Duty: Zombies*. From a bird's-eye, third-person view, the player defends their kitchen from zombies while cooking and serving food to survivors. Completed orders earn cash for weapons and health between increasingly difficult waves. Weapons have unlimited ammunition.

### MVP goals

- **Level:** One kitchen with endless zombie waves
- **Cooking:** Three dishes of increasing difficulty, with infinite ingredients taken from boxes
- **Orders:** Survivors request dishes and pay money, sometimes with bonus items
- **Weapons:** A weak handgun that is always equipped, plus stronger guns that take both hands
- **Shop:** An intermission between waves to buy guns and health
- **Zombies:** Standard melee, food-eating (vegetarian), and exploding zombies
- **Controls:** Controller and keyboard and mouse support

### Play the demo

Open [HalfwayDemo](Assets/Scenes/HalfwayDemo.unity) in Unity. The kitchen is on the left and the shop is across the back of the room. For a quieter cooking test, open [Food_Testing](Assets/Features/Food/Food_Testing.unity).

1. Take a plate from its crate and put it on the prep table. Build an order in the ingredient sequence shown on the HUD. A raw patty cooks on the stove and is ready when it turns brown.
2. Carry the completed plate to the serving counter. Salad pays $15, Patty Plate pays $30, and Burger pays $45. A burger can also drop a bonus rifle.
3. Meet the revenue target before the quota timer expires and defeat every zombie in the wave. The shop opens for 20 seconds once both goals are met.
4. Approach an offer empty-handed and press Interact to buy it. Two-handed weapons occupy the same carry slot as food. Put the weapon down to use the pistol again.

The current demo restarts at wave 1 after death or a missed quota.

To add a dish, create a Recipe asset and add it to [Diner Menu](Assets/Features/Food/Recipes/Diner%20Menu.asset). The menu supplies the order queue and determines which dishes players can assemble. Tune the revenue target and time limit on RevenueQuota. Set prices and stock on the individual ShopOffer components.

In Unity's Test Runner, KitchenRunTests exercises a burger payout, shop purchase, transition to wave 2, and restart after a missed quota.

To swap a sound effect, import the clip into [Assets/Features/Audio](Assets/Features/Audio) and assign it in the Inspector. Weapon sounds are on the weapon assets, zombie sounds are on their prefabs, and station sounds are on the pan, serving counter, and shop offers.

## Team Roles and Goals

| Member | Area | Work so far | General goals |
| --- | --- | --- | --- |
| Nathan Nguyen | Zombie AI | Basic zombie AI, wave system, aiming contributions, test shooting, and bug fixes | Improve zombie behavior, balance the waves, and continue fixing bugs |
| Carter Voight | Zombie AI and food | Exploding zombie, food-eating zombie, food crate, food carrying, and interactable tables | Expand zombie types and connect food to the cooking system |
| Jared Lane | Player movement and aiming | Player movement and aiming | Refine movement, add dashing, and support controllers |
| Jarion Sarmiento | Player movement and aiming | Player movement and aiming | Refine aiming and support controllers |
| Andrew Saluta | UI | HUD for health, waves, ammo, and cash | Connect the remaining HUD elements and build order and shop UI |

## Controls

### Current

| Action | Keyboard and mouse | PlayStation controller |
| --- | --- | --- |
| Move | WASD or arrow keys | Left stick |
| Aim | Hold right mouse button and move the mouse | Right stick |
| Shoot | Hold left mouse button | Hold R2 |
| Pick up or put down an item | Space | Cross (×) |
| Interact, serve, or buy | E | Square |
| Dash | Left Shift | L1 |
