# Tidelock

Open **Tidelock.app** on an Apple silicon Mac. You can play the single-player game offline. Skirmishes start with just your commander by default. The guided match gives you a forward base on a 15 × 15 km map. The enemy waits until you choose **Start battle**.

## Your first four orders

These guided match shortcuts use **Hotbuild**. Press **F1** for controls and the **Key labels** switch.

1. With the commander selected, press **F** or click **Mass extractor** in the build grid. Click the gold diamond marked **Mass deposit**. Watch your commander walk over and build it. Your mass income goes up when construction finishes.
2. Press **Ctrl+Shift+D** or click the marked **Land factory**. The grid now shows the units it can train. If you've scrolled away, use **Find factory**.
3. Press **T** to train your first frontline unit. Check **Queue** to follow production. You can try the next step with the group already nearby.
4. Click **Select group** and right-click open ground. Hold **Shift** and right-click another point to add a second stop.

Click **Start battle** when you're ready. The tutorial opponent keeps a small base and sends up to two ground units every three minutes. Keep your commander alive and defeat the other commander. To practice again, open **Menu → Start a new guided match**.

## Playing the four factions

Open the [unit concept guide](UnitConcepts.html) to see every mobile class from two angles. Click a portrait to preview the firing sequence of each mount. The stats in this concept build are provisional. The [v24 army planner](FactionPlaybook.html) and its matchup reports cover the previous roster.

The [v26 unit catalog](UnitAbilities.md) describes the earlier roster. The in-game **Unit guide** shows the ranges and firing cycles in your match.

- **GEU** repairs vehicles in the field. Keep a Rivet or Quartermaster alongside damaged armor, or a Fleet Tender alongside a damaged ship. Repairs start immediately and continue while both units move or take fire. Use **Guard** to keep the repair unit alongside. Glacier patrols for submarines. Stone Regiment finds targets for mortar crews.
- **Brigade** screens an advancing pack. Ghost Rams intercept missiles, Night Braids mask radar returns, and Latches check crossings for submarines. Brood Cells work independently. Assign engineers to assist them.
- **Iskur** uses observation to extend engagement range. Direct identification gives seven precision batteries 12% more reach on their primary mount. Send Prism ahead or power a Skyline Relay. Prize Angle shields the fleet.
- **Xebyll** lives off wrecks. Stop a Fenjaw or Ember Wren beside a wreck, then park next to a nurse or reef to deliver the remains. Bleached Eye and Black Spume can feed directly. Supplied healers can mend nearby units on the move and under fire. Ground nurses treat ground units and reefs treat ships. Use **Guard** to keep them close.

Mobile production decks accept hulls up to T2 that fit their deck. Stop land and naval yards before assembling units. Bring Breakwater Forge ashore and surface submerged carriers to resume work. Passive regeneration requires a stationary unit and five seconds clear of fire.

**Read the firing pattern.** Linked barrels fire together and share each shot's damage. Alternating barrels take turns. A burst repeats the firing pattern before the mount reloads. Separate mounts can track different targets. Use **Details → Next mount** to compare range, splash and reload time.

**Check the target's condition.** Slow reduces movement speed. Corrosion deals damage over time. A shield that absorbs a hit completely also prevents its effect. Multiple hits of the same type do not stack.

## Fighting at long range

New skirmishes start on a 10 km map. On a 10–20 km Estuary, send scouts to both crossings. Each bank has a cluster of mass deposits. Roads, bridges and abandoned buildings mark the terrain. Vehicles follow the underlying ground and ford routes.

Weapon and sensor radii follow [FAF 3841](https://unitdb.faforever.com/) at the same fraction of map width. The four armies keep their own equipment and firing rules. Open **Details → Next mount** to check a specific gun.

| GEU unit or installation | Radius |
| --- | --- |
| T1 Hearth patrol gun | 352 m |
| T1 Waymark scout | 469 m sight, 859 m radar |
| T1 Contact Mast | 2.27 km radar |
| T2 Range Mast | 3.91 km radar |
| T3 Far Survey | 11.72 km radar, 3.91 km omni |
| T1 and T2 sonar stations | 3.13 km and 5.63 km |
| T2 tactical missile launcher | 488 m to 5 km |
| T3 High Battery | 2.93 to 16.11 km |
| Experimental Copper Rain | 2.93 to 78.13 km |

- **Spot a target.** Friendly radar contacts let guns engage beyond visual range. Hills can still block a direct shot. Iskur precision batteries need visual identification to unlock their last 12% of base range.
- **Scout the coast.** A Hinterland sees ships out to about 977 m in open water. A nearby GEU cruiser can direct all three main turrets out to 2.93 km. Bring sonar to track submerged targets for torpedoes.
- **Bombard an area.** Select **Fire at ground** in the lower-left Orders panel. With troop shortcuts active, press **R** in Direct or **T** in Classic. Click for a fixed point or drag from the center to spread successive salvos over a circle. Press **Stop** to end the barrage. The Foundry’s smaller guns defend it independently unless you set **Hold fire**.
- **Evade the shot.** When sensors follow a heavy shell, a ping marks the estimated firing sector. Change course after launch. The Marching Foundry takes time to reload between volleys. Its shells take about 6.1 seconds to travel the full 1.95 km.
- **Use escorts.** The Foundry’s side autocannons leave the stern open. Keep the main guns facing the threat. Screen the rear with mobile troops and cover the sky. Send anti-submarine escorts with the Hinterland.
- **Time a volley.** Repeated hits within one second stall shield recharge for eight seconds. Heavy hull hits can interrupt an experimental’s weapons or propulsion. Automatic batteries account for damage already in flight. Explicit ground orders keep firing even when a target leaves.

## Reading the battlefield

Select your units to see **Orders** in the lower left. Hover over an icon for its effect and shortcut. Click an icon to give an order while keeping **Build** or **Queue** open. The first five columns stay in place. Support and transport commands appear alongside them when available.

Click **Map** beside **Orders** to open the minimap above the panel. When you have no units selected, the minimap fills that corner. It shows terrain, deposits and known units. Click or drag to move the camera. The thick edge of the view outline points forward. Right-click the minimap to send selected units or set a factory rally. Hold **Shift** to add a waypoint.

The vertical tabs beside Orders switch panels. Available plans run across the top of **Build**. The row below shows the lead unit’s queue in order. Click a waypoint to focus it or right-click a queued item to remove it. Scroll each row independently. Builders open **Build** at their highest available tier, including experimental plans when unlocked. Factories open **Build** so you can queue units immediately. Press **O** for order details and troop shortcuts. **Tab** returns to the main grid. The upper-right button shows health and progress. Click it for details, then click a unit type to isolate it or Shift-click to remove it.

Below the resource meters in the upper left, toggle weapon ranges, sensors, paths, health and salvage. The second row opens map layers, teams, selection filters, the unit guide and controls.

Press **B** to restore the default tier. Click a category to filter plans and click it again to clear the filter. **Build** and **Spawn** use the same order across factions. Choose a category and a tech tier to narrow the list. At a factory, select a higher tier to preview locked units and see how to unlock them. Press **B** again to return to all available units.

| Category | Look here for |
| --- | --- |
| Production | Factories, headquarters and support factories |
| Eco | Extractors, generators, fabricators and storage |
| Offense | Attack units, artillery and missile launchers |
| Defense | Turrets, shields, anti-air and missile defenses |
| Support | Engineers, transports, repair units and service pads |
| Intel | Scouts, radar, sonar and jammers |
| Special | Experimentals and sandbox commanders |

Open **Queue** to see construction and factory jobs **By category**. The numbers show the order in which your units will do the work. Choose **Sequence** to see the jobs in that order. Switching views leaves your orders intact.

## Hotbuild in a skirmish

Press **Comma** to center on the commander, then **W** to place a land factory. Repeat **W** before placement to cycle factories. **S** chooses power and **F** chooses extraction. The shortcuts follow the selected builder even when you change catalog pages.

As soon as the commander starts construction, press **Ctrl+Shift+D** to select the new factory. Press **W**, **E**, then **Shift+T** to queue an engineer, a scout and five tanks. Press **Z** to repeat the queue. **Shift+Esc** keeps the current job and turns repeat off.

Use **Ctrl+D** to select the land army. Right-drag open ground to preview a formation. Click a portrait to isolate that unit type or right-click it to remove it. See [Controls.txt](Controls.txt) for queue editing, camera controls and selection groups.

## Faster orders with Direct

Press the key shown on a tile. In Build, **Q W E R T** select the first five plans and **A S D F G** the next five. For example, **Q** selects the top left plan with a builder, trains a frontline unit at a land factory, or gives a move order to troops. Dimmed tiles require more technology or permission under the match rules.

On Mac, **Alt** means **Option** and **Ctrl** means **Control**. Press **F1** to change bindings or choose **Classic** for the previous layout. Classic keeps its own bindings and uses **Option** for grid tiles. Under **Key bindings**, press the proposed key a second time to confirm a compatible swap.

| Goal | Direct keys |
| --- | --- |
| Focus the commander | **Backtick** or **F4** |
| Find an idle engineer | **Z** cycles idle engineers. **Shift+Z** or **F2** selects them all. |
| Select factories without moving the camera | **X** cycles land, air and naval factories, including busy ones. **Shift+X** or **F3** selects all idle factories. |
| Select combat units | **C** selects your army. **Shift+C** limits it to the view. Builders, commanders and transports stay behind. |
| Build an extractor, generator or land factory | Select a builder. Press **Option+X** for a T1 extractor, **Option+B** for a T1 generator, or choose a factory in **Build**. Hold **Shift** while placing to queue construction. |
| Queue frontline units | With land factories selected, press **Q** for one or **Shift+Q** for five at each factory. |
| Take units out of production | Hold **Ctrl** and press the tile key, or right-click the tile. Each factory drops the last matching unit. Hold **Ctrl+Shift** and press the key to remove up to five. |
| Set rally, repeat queue or pause work | With a factory selected, use **V**, **N** or **M**. |
| Attack-move, stop or attack a target | With troops selected, use **A**, **S** or **D**. With a build grid open, hold **Option** for these orders. |
| Change combat behavior | With troops selected, **V** cycles stance and **N** opens priorities. Press the key next to a priority to apply it. |
| Browse the catalog | Press **B** to return to your builder’s highest available tier. Use **1–4** or click a tier to switch plans. Click an active category to clear it. Scroll or press **Page Up** or **Page Down** to change pages. |
| Open orders, abilities, queue or templates | **O**, **comma**, **period** or **apostrophe** |
| Show layers or selection filters | **Option+M** or **Option+N** |

To reinforce a fight, select land factories and press **Ctrl+1**. Select your front line and press **Ctrl+2**. Now press **1**, **Shift+Q**, then **2** to queue five units per factory and reselect the front line. Press **A** and click a destination to attack-move.

Saved groups take priority over tier shortcuts in Build. Click a tier if its key belongs to a group. Double-tap a group number to center it. The ten group slots show live counts. Ctrl-click a slot to assign it or Shift-click to add it to your selection.

## Building with T2 engineers

Select a **T2 or T3 engineer** and choose **T2** in **Build**. Pick a mass extractor or a factory HQ. Place extractors on free gold diamonds and naval HQs in clear water.

In either layout, **Option+X** selects a T1 extractor. With no tool active, **Ctrl+right-click** a free mass deposit to order one directly.

Buildings snap to the grid shown around the pointer. The preview includes lanes for moving units. Line up the edges with the gray squares around existing buildings to keep those lanes open and earn adjacency bonuses. A factory reserves **8×8** cells around its **4×4** foundation. Extractors and hydro plants reserve a narrower lane around fixed deposits. Walls still join edge to edge.

Green marks a valid site, cyan a queued building, and gold an adjacency bonus. A red border means placement is blocked. Red stripes show where terrain or the map edge gets in the way. When you drag a row or place a template, your builders skip blocked sites.

New buildings cost the full listed price. Upgrading an existing T1 factory or extractor credits its mass and energy cost.

To speed up an upgrade, select one or more engineers of any tier and right-click the building while it upgrades. If the building is damaged, choose **Repair** to restore its health instead.

You can build all three T2 support factories from **Build** before you have an HQ. They train T1 units immediately. To train T2 units there or convert a T1 factory into a support factory, your team needs a completed T2 or T3 HQ of the same faction and branch.

## What does this unit do?

Look for the portrait and the same icon you see on the map. The label tells you the unit’s job. For example, the Waymark is a **Land scout**.

Hover over a production tile, a queued unit or a visible unit in the field. A card above the command bar shows how to use it. Production cards include costs. Units in the field show their current health.

Press **/** while pointing at a unit or its tile, or select it and click **Details**. The guide explains how to get it and what to watch out for. Search by role, name, class or firing pattern, such as **land scout**, **Waymark**, **buggy** or **linked**. Hover over a result to preview it and click to keep it selected.

Choose **Inspect in 3D** under the portrait. Drag to look around, scroll to zoom or select **Auto-rotate**. Select another unit on the left to compare its shape and moving parts. **Unit details** returns to its role and abilities.

To compare sizes, choose **Shared scale** in the 3D view. A Hearth tank stays beside the selected model on a 10 m grid. Drag to rotate both.

Four corners mark selected units. At close range, look for larger turrets and heavier armor on advanced units. At map zoom, the bars under each icon show tiers 2 through 4.

In strategic view, yellow dots track projectiles in flight. Larger dots mean more damage per shot.

Factory shortcuts follow the visible tiles. Check the key on the tile after switching filters, factions or pages.

| Pick this | When you want to |
| --- | --- |
| Commander | Start your base, repair buildings and help with construction. Losing it ends the starting match for you. |
| Engineer | Expand away from your commander. Recover resources from wrecks, repair damage or help another builder. |
| Land scout | Find enemy units ahead of your ground forces and spot targets for artillery. |
| Air scout | Cross cliffs and water to identify radar contacts or patrol distant bases. |
| T1 frontline unit | Start a patrol with a Hearth, Needleback, Vane or Cindermaw. |
| T1 interceptor | Intercept enemy aircraft or escort a bomber. |
| Anti-air | Protect your group when enemy aircraft arrive. |
| Mass extractor | Bring in material from a gold diamond. |
| Generator | Supply energy for construction and powered buildings. |
| Land factory | Train ground units and additional engineers. |

Construction spends mass and energy over time. The top bar shows stored amounts and net income each second. If storage runs dry and **Build speed** drops, check which resource is short. Build an extractor for mass or a generator for energy. An extra engineer can speed up construction when you can afford the increased demand.

## Scouting and air support

Select an air factory and choose **Build → Intel**. Select **T1** for a basic scout or **T3** for the advanced aircraft. After upgrading the factory, you can still build both. Use **Find units** to select the two groups separately.

| Faction | T1 scout | T3 aircraft |
| --- | --- | --- |
| Galactic Earth Union GEU | Kiteglass | Glacier, maritime patrol aircraft |
| Brigade | Brisk | Night Braid, stealth pathfinder |
| Iskur | Lensbird | Needleglass, stealth mapping wing |
| Xebyll | Ember Kite | Ash Moth, veil seeker |

## Heavy weapons

Spread out before closing on heavy guns. Their volleys hit a wider area, then leave a longer opening to advance during reload. Heavy lasers stay on through a burst. If the first target falls, the gun swings toward the next one. Enemies in the beam’s path can take a hit as it turns.

## Naval gunnery

Frigates have one main turret at the bow. Destroyers and cruisers have one at each end. T3 battleships and battlecruisers carry two forward and one aft.

Give an **Attack** order and leave room to turn. Frigates point their bow at surface targets and turn their stern toward aircraft to use the rear missile rack. Larger ships turn broadside to bring all main guns to bear. Each turret holds fire until it can clear the ship. A **Move** order takes priority over lining up a shot.

## Aircraft orders

Select a fighter and right-click an enemy aircraft to engage. Fighters bank into pursuit and turn back for another pass. If the enemy slips out of sight, they briefly search its last known position. Use **Guard** on a bomber to escort it or **Patrol** to keep fighters in the air.

All aircraft land when idle. Right-click clear ground to choose a landing spot. Aircraft can also use a nearby staging pad or return to a carrier over water if there's room. With no safe spot available, they hold position aloft and try again. **Landed** means the engines are off and fuel use has stopped.

Issue a new order to take off. With **Fire at will**, armed aircraft can also launch to engage nearby enemies. Use **Hold fire** to prevent automatic launches against enemies.

## Move around and plan

- Scroll to zoom around the pointer. Pan with the arrow keys, middle drag or **Space+WASD**. Hold **Space** and press **Q** or **E** to rotate. Use **[** to lower the angle and **]** to look down. Press **Home** for the whole field. The close camera uses perspective and the strategic camera keeps distances uniform across the screen.
- Drag a box to select a group. Right-click to give a contextual order. Press **Esc** to cancel a tool. Press **Esc** again to close open panels and return to the main grid. **Esc** on the main grid opens the menu.
- Select an armed unit and click **Priority** below its orders to choose which targets it favors.
- Press **P** to pause in a local match. **Backslash** toggles split view.
- **Ranges** and **Intel** start on. Open **Layers** (**Alt+M**) for the color key and salvage controls. **F10** toggles selected units’ ranges. **F11** toggles friendly sensors and vision.
- Overlapping ranges of the same color share one outline. Red marks direct fire, yellow indirect fire, green torpedoes and light blue anti-air. A dashed inner edge marks a gap inside minimum range that no selected weapon of that type can cover. Open sectors on the largest guns show their firing arcs. Cyan marks radar and brown marks omni.
- With a second extended display, press **Shift+Backslash** to move the operations view there. Use **Ctrl+Backslash** to switch keyboard control between the two views.
- In **Menu → Set up a match**, pick a map, rules and teams. Try **Sandbox** for practice. **Match history** lets you revisit recordings.
- Under **Chart → Planets**, try **Ares Causeway** for a single land crossing, **Nix Caldera** for a central lake or **Pelagos Reefs** for naval play. **Umbra Craters** and **Viridia Ranges** are dry land maps. **Random planet** follows the seed.
- For open water and small islands, choose **Neris Shoals** or **Vela Atolls**. Ferry engineers to claim offshore mass deposits. On Vela, guard the breaks in each atoll to keep ships out of your lagoon.
- **Kestrel Narrows** has one land crossing with separate naval battles on either side. **Bastion Gates** has two defended land routes and a central sea that leads into the enemy harbor.
- Set teams under **Seats**. All planets except Nix and Umbra group allies by default. On any planet, set **Allied starts** to **Clustered** to group teammates or **Spread** to place seats manually on the chart.
- In **Sandbox**, click empty ground, then open **Spawn** (**B**). Choose **Friendly** for your army or **Enemy** for an opponent. Click **Enemy** again to cycle opponents. Click the faction name to change rosters, pick a unit and click the map. **Shift-click** to place more. In solo practice, enemy units fight nearby targets without a starting base. Fog of war still applies.
- While watching a match, choose **Broadcast** for team standings, then pick a player's perspective to see what they could see. **Full HUD** brings the regular interface back.
- Press **F1** for the full controls. See [Controls](Controls.txt), [Mod packs](Modding.md) and [Hosting a local game](Services/README.md) for more.

Keep the Services folder next to the app for local hosting. Multiplayer and the community vault use a self-hosted relay on a trusted network. Hosting requires Python 3.9 or later.
