# Beacon: design notes

## Pitch

You are the new technician of District 7, a fog-bound valley full of relay masts. Every tower must keep
its red obstruction lights burning. You work from a small keeper's hut with a bed, a stove and a
landline to dispatch. You find your way with a printed survey map, a compass and your own pencil.

## Setting

Grounded in the real world: real institutions, infrastructure and events. Invented: the valley and
the company that owns the masts, Halcrest Infrastructure.

- **Where:** Rödådalen, a fictional forested valley in Jämtland/Härjedalen, Norrland, Sweden. Nearest real town: Östersund.
- **When:** November to December 2019. Short days, wet snow turning to frost, the moose hunt still on.
- **Who:** Oskar Berg, early 20s, from Gothenburg. Fresh engineering graduate with no job offers, took a
  one-winter contract with Halcrest's Swedish arm to service masts due for demolition in spring. Silent
  protagonist, no hidden personal reason: it is just a job.
- **No other people.** The only voice is dispatch on the hut's landline. Everyone else exists as traces:
  texts that arrive when Oskar gets signal on a tower deck, empty houses, notes, distant gunshots.
- **The towers:** a 1970s Televerket radio-relay network (Televerket's broadcast side became Teracom
  in 1992). In 2017 the US tower company **Halcrest Infrastructure** bought the package as an asset
  (site leases, land, scrap); in Norrland it does not pay, so it is kept alive until demolition in
  spring. Internally it is *Halcrest — Region SE-North, District 7*. Real background layers to draw on: the defence's
  fixed radio-relay network (FFRL) and old forest fire lookout towers (brandtorn). In 2019, Telia
  also started cutting off the copper phone network region by region, the hut's landline included.
- **Language:** the whole game is in English (UI, subtitles, the dispatch voice). Signs, labels and
  notes found in the world stay Swedish.

## Dispatch

The only voice in the game: a night-shift operator at Halcrest's Network Operations Center in the US.
Morning in Sweden is the middle of the night there, so it is a tired stranger reading tickets into
the phone. Name and gender still open.

- **Cold, almost a robot.** Ticket numbers and system phrasing ("Work order 4417. Site T-04, lamp
  fault. Due today. Report on completion."). Never asks how Oskar is, does not react to his silence:
  waits out the pause and moves on. Mispronounces Swedish place names read off the screen.
- **Speaking to a silent hero.** Oskar answers by actions: picking up or not, doing the job or not.
  A missed call leaves an identical voicemail.
- **Behind the voice:** an open-plan office at night, keyboards, someone laughing off-mic. The only
  sound of living people in the game, and none of it is for Oskar.
- **Jobs come from alarms.** Obstruction-light faults raise alarms in the NOC; that is where each work
  order comes from. `T-??` is not in Halcrest's asset register, so dispatch knows nothing about it.
- **Per is just data:** "Previous contractor ended assignment early, 2019-02-11. Equipment not
  returned: phone, district map. If found, leave in the box at the bridge." Cold, and a lead.
- **Act 3:** decommissioning is a list of work orders: "confirm switch-off".
- **Last call:** "Your assignment ends 2019-12-20. Leave the keys in the box at the bridge. The line
  will be disconnected. Happy holidays."
- Open: does the voice crack once (a single off-script line in the last call) or stay a machine to the end?

## World bounds

About 2 × 2 km, a basin closed by real Norrland geography, no invisible walls:

- North and west: **Gråberget**, rock faces in steps with wooded ledges, scree and boulder fields below; Rödån comes down out of it through a gorge.
- East: **Rödån**, a cold, fast river under a rock bluff; one bridge and a cutting blasted through the rock carry the only road out.
- South: **Stormyren**, an open bog of hummocks and pools, and the lake **Mörkvattnet** with its wooded islets.
- Inside: dense spruce plantations to steer the player.

Place names (Swedish on the map and signs; dispatch mispronounces them off the ticket screen):

| Name | Meaning | What |
|---|---|---|
| Rödådalen | "red river valley" | The valley; a quiet nod to the red lights |
| Rödån | "red river" | The river with the bridge, east |
| Lillsela | "little still water" | Per's empty village, by a calm stretch of Rödån |
| Gråberget | "grey mountain" | Cliffs and boulder fields, north and west |
| Stormyren | "the big bog" | The bog, south |
| Mörkvattnet | "dark water" | The lake, south |

Soft limits on top: the survey map ends at its border, and torch batteries, cold and daylight make
long trips costly. **Leaving by the road is an ending**: Oskar can quit the job and drive away at any time.

## Pillars

1. **Lights and paper are the map.** No GPS, no minimap, no "you are here". A physical map held in
   your hands, a compass, bearings and the blinking red points on the horizon.
2. **Height is the thrill.** Climbing is slow, exposed and windy. The view from the top is the reward,
   and the deck is where you take bearings.
3. **Quiet dread, no jump scares.** What you cannot see in the fog is scarier than anything you can.
4. **Hands-on work.** Ladders, lamps, batteries, a pencil and a phone, not computers and menus.

## Core loop

1. Morning: the phone rings in the hut and dispatch gives the next job. Not every day has a call;
   free days are for your own trips.
2. Plan on the map: which towers, which route, what to carry (spare lamps, torch batteries).
3. Travel through the fog by map, compass and beacons. Annotate the map as you learn the land.
4. Climb, repair, take bearings from the deck, find Per's traces.
5. Get back before dark (daylight shrinks every week), report by phone, sleep to the next day.

Repairs are one kind of job among several: surveying (triangulating lights that are not on the
chart, listing masts for demolition) and, in December, switching lights off.

## Structure

The contract runs from early November to Christmas 2019. About 15–20 playable days with skips
between them ("three days of rain, no work"), 15–25 minutes each: roughly 5–7 hours in total.
The game ends with dispatch's last call before Christmas: the copper line is cut over the holidays,
demolition crews come in spring, go home. After that call the phone is dead for good.

**Act 1 — The new guy (first week of November).** Arrival over the bridge, the hut, the first call.
Nearby towers T-01…T-03 teach the map, compass and ladders. First signal on a deck: the city floods
in through the phone. First trace of Per: "P. Ersson, 2019-01-14" on a service sheet. Act ends at
night on a high deck: a red light where the map shows nothing. Dispatch shrugs it off ("must be the
next district").

**Act 2 — Traces (late November).** Farther towers, new jobs: survey the network, list masts for
demolition. First snow, worse weather. Per's traces pile up: panel-door notes, his calendar and book
in the hut, his map in a hiding place, his empty village. Two bearings from two towers cross on
`T-??`: the core mechanic pays off. Midpoint: reaching `T-??`, the bunker, the controller, decoding
`JAG STANNAR`, and the October 2019 date in the log.

**Act 3 — Switch-off (December).** The network is being wound down and dispatch has Oskar switch
the lights off himself, tower by tower: the player turns the valley dark with his own hands. An early
log entry's bearing leads to Per's camp: tent, his phone, the photos. The trail breaks off. Deeper
snow, shortest days, riskier trips. Finale: the last call before Christmas.

### Endings

All decided by actions, not words, which suits a silent hero.

| Ending | When | Meaning |
|---|---|---|
| **Left early** | Driving out any time before Act 3 | Short and quiet; Per's story stays unknown |
| **Left at Christmas, `T-??` lit** | Finale | Kept his light burning, as Per wanted |
| **Left, `T-??` dark** | Finale | Closed the story; the valley is dark |
| **Stayed** | Not leaving after the last call | Dead line, falling snow, a red light in the fog. No answer, like Per |

## Mystery threads

- **`T-??`, the forgotten mast.** A tower blinking on the horizon that is on no chart. It is an FFRL
  (defence radio-relay) mast, written off on paper after the Cold War cutbacks, but nobody cut the
  power: the bill is still paid automatically by some other office. Below it: a bunker, duty logs,
  1980s equipment.
- **The predecessor: Per Ersson.** Born around 1975 in Lillsela, the valley's village, now empty. Did his
  military service as a signaller, so FFRL hardware is familiar to him; left for the city like everyone
  else, came back in his forties as a Halcrest contractor to hold Oskar's job last winter. He found
  `T-??`, got attached to it and kept its lights burning. Oskar's opposite: local, middle-aged, knows
  the forest without a map; for him the valley being switched off is home being switched off.
- **The dates don't add up.** Per officially "ended assignment early" on 2019-02-11; dispatch says no more.
  But the controller log's last entry is from October 2019, weeks before Oskar arrives. That is why
  the lamps on `T-??` are fresh.
- **How Per appears** (traces only): his signatures and dates on the service sheets in each tower's
  cabinet, marker notes inside panel doors, his own pencil-marked map to compare with Oskar's, things
  left in the hut (a book, a mug, a calendar with marks), his dead phone at the camp by `T-??` (charge
  it in the hut to see his photos), and the cold records dispatch reads out (equipment never returned).
- **The wrong rhythm.** He reprogrammed the mast's light controller: its lights blink Swedish Morse
  for **`JAG STANNAR`** ("I'm staying"). It answers whether he left and explains nothing: stayed in
  the valley, in the forest, alive? For Oskar it becomes his own question.
- **The controller log.** The controller keeps a dated log of every reprogramming. Earlier entries
  blinked other things (for example a bearing to his camp, which the compass can follow); `JAG
  STANNAR` is the last entry, and its date is his latest known trace.
- **Decoding.** Either look Morse up on the phone once you have signal on a tower deck, or use the
  table in a signals manual in the bunker.
- **Open ending for him.** Oskar reconstructs the predecessor's winter from traces (notes, belongings,
  his camp by the mast, photos on a left-behind phone), but the trail breaks off. Whether he walked out
  by the road, through the forest or not at all stays unanswered, mirroring Oskar's own choice to stay
  or leave.

The mystery stays grounded: people, history and things left behind. No one appears in person, and
the world itself does not shift.

## Roadmap

| Version | Scope |
|---|---|
| 0.1 | One failed tower at night in fog: walk, flashlight, climb, repair the beacon. |
| 0.2 | Paper map with pencil, compass and bearings, four serviceable towers, day/night, hut base (phone dispatcher, bed), spare lamps and torch batteries. |
| 0.3 | **The valley.** Norrland basin, 2 × 2 km: dense forest cheap enough for an iGPU, cliffs and boulder fields, river with the bridge and road out, bog and lake, spruce plantations. ~10 towers, Swedish signage, map re-baked from the new world. |
| 0.4 | **Act 1 slice.** Calendar from November to Christmas with shrinking daylight, scripted dispatch calls per day, save/load between days, phone signal and texts on tower decks, service sheets with Per's signatures, first sighting of `T-??`. |
| 0.5 | **Act 2.** Snow and worse weather, Per's traces (panel notes, hut items, his map, the empty village), triangulating `T-??`, the bunker, the controller, Morse and its log. |
| 0.6 | **Act 3 and endings.** Switching towers off, Per's camp and phone photos, the last call, driving out by the road, all four endings. |
| 1.0 | **Polish.** Sound and the dispatch voice, Swedish signage pass, localization, performance on target hardware. |

## Technical direction

- Unity 6 LTS, URP Forward, custom retro shaders. Target hardware: integrated GPUs (Radeon 780M class).
- Keep lighting cheap: few realtime shadowed lights, fog does the heavy lifting, bake GI when levels settle.
- Gameplay state lives on components (`Tower`, `Dispatcher`, `PlayerInventory`) and is broadcast with
  C# events, so systems (HUD, audio, save data) can subscribe without coupling to each other.
- The world is generated by editor code, and the survey map is printed from the same data.
