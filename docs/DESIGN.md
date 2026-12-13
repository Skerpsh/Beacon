# District 7: design notes

## Pitch

You are the new technician of District 7, a fog-bound valley full of relay masts. Every tower must keep
its red obstruction lights burning. You work from a small keeper's hut with a bed, a stove, a
landline to dispatch and an old computer on the same line. You find your way with a printed survey map, a compass and your own pencil.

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
  notes found in the world stay Swedish. The hut computer is the exception: everything on it is
  English, from FYR/OS, which Fyrdata wrote for export, to Per's files.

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
- Inside: natural forest of spruce and pine, thinning towards the bog and the rock faces.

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
4. **Hands-on work.** Ladders, lamps, batteries, a pencil and a phone, not menus. The one computer is
   an old box in the hut: slow, tied to the phone line, and it never shows where you are.

## Core loop

1. Morning: at 07:30 the phone rings in the hut with the day's work orders; a missed call waits as
   a voicemail. Some mornings it stays silent: no work that day, it is yours. The old computer in
   the hut prints the order sheet with each site's grid reference.
2. Plan on the map: find the sites, choose the route and what to carry (spare lamps, torch batteries).
3. Travel through the fog by map, compass and beacons. Annotate the map as you learn the land.
4. Climb, repair, take bearings from the deck, find Per's traces.
5. Get back before dark (daylight shrinks every week) and report by phone. The evening and the
   night are yours: the map, your own trips, the lights seen from a deck. Sleep when tired.

Repairs are one kind of job among several: surveying (triangulating lights that are not on the
chart, listing masts for demolition) and, in December, switching lights off.

## Days, sleep and fatigue

The clock never jumps: sleep only makes it run faster, so every day of the contract is lived through.

- **Calendar.** Monday 4 November to Friday 20 December 2019, 47 days. The date turns at midnight;
  the watch shows the day, the date and the time.
- **Daylight follows the date**, as in Östersund (63° N): sunrise 07:45 and sunset 15:44 on
  4 November, 09:39 and 14:18 on 20 December, with an hour of twilight either side. The sky, fog
  and light stretch to fit.
- **Clock speed.** One game day takes 60 real minutes, so daylight lasts about 20 real minutes in
  early November and about 11 by the end.
- **Work orders most days.** Overnight the network breaks on its own (wind, frost, ice, age); those
  alarms become the next morning's orders, 1–3 a day, so no two days repeat. After a calm night
  nothing has broken and the phone stays silent: a free day for your own trips, about one in four or
  five (pick up the phone and dispatch has nothing new). Story orders are scripted on fixed dates.
  Unfinished orders carry over, and dispatch reads the overdue ones first.
- **Sleep fast-forwards.** Lie down in the bed at any hour: the screen goes dark and the clock runs
  about 60 times faster, so a night takes about 20 seconds. Oskar wakes when rested, when the
  phone rings, or when the player gets up. With the wind-up alarm clock by the bed set (05:00–10:00,
  07:00 to begin with) he sleeps on until it rings, if that is less than 16 hours away, so a long dark
  evening can be slept through.
- **Fatigue**, 0–100 %. A day awake (about 16 hours) brings it to about 80 %, a night in the warm
  hut (about 8 hours) takes it back to zero. Ladders, running, deep snow and the bog wear Oskar
  down faster, and so do cold and wet clothes (wind on a deck, wading the river) and a long time
  without food. Coffee takes a little off at once.
- **Levels, not a bar**, shown next to the watch: *Rested*; *Tired*: yawns, shorter runs;
  *Exhausted*: slower walking and climbing, heavier sway, dark edges, a shaky compass needle and
  pencil; *Falling asleep*: micro-sleeps, a second of black and a few minutes gone. At 100 % Oskar
  falls asleep where he stands and wakes hours later, cold, in the dark. No hallucinations: the
  world itself does not shift.
- **Saving.** Lying down in the bed saves the game; loading puts Oskar back in that bed.

## The hut computer

A beige Fyrdata FD 520 from 1998 stands on the desk in the hut. It has a 14-inch CRT, a Swedish
keyboard, a dot-matrix printer and an external modem on the copper line it shares with the phone.
There is a Teracom asset sticker on the case: Halcrest inherited the PC with the sites and never
replaced it. It runs FIELD TERMINAL 2.1, the relay network's text-mode client, on Fyrdata's own
operating system, FYR/OS.

- **FYR/OS** ("fyr" is Swedish for lighthouse).
  - **The maker.** Fyrdata AB of Sundsvall (1971–2002) built rugged computers for Televerket, later
    Teracom, and for the defence's radio-relay network, and wrote its own system for them, in
    English so that it could be sold abroad. This machine has version 4.2 from 1997. Nobody has
    supported it since Fyrdata went bankrupt.
  - **Booting.** It boots to a lighthouse drawn in text characters. Since 2017 Halcrest's login banner
    follows: "PROPERTY OF HALCREST INFRASTRUCTURE. UNAUTHORIZED ACCESS PROHIBITED."
  - **Two layers.** Daily work goes through Halcrest's numbered menus. Underneath is the command
    line, `FYR>`, with commands such as LIST, SHOW, PRINT, DIAL, LOG and RECOVER.
  - **Per's note.** A sticky note on the monitor, in Per's handwriting, lists the commands he used
    and the switches he found useful.
- **The same system in the bunker (Act 2).** The light controller under `T-??` is a 1980s Fyrdata
  cabinet running FYR/OS 1.3. Its commands are the ones learned at the hut desk. That is how Oskar
  reads its log (LOG) and sees what Per changed.

- **Sitting down.** Hold E at the desk and the view moves to the screen. The screen stays part of
  the room: 80 × 25 text, no overlay. Number keys and Enter pick menu items. Typing is only for a
  password or a command. Esc stands up. The clock keeps running.
- **A slow machine.** A cold boot takes about 20 seconds, with POST beeps and a disk check. At night
  the screen's glow lights the hut, and the fan hums under the wind.
- **Online means the line is busy.** Anything new needs a dial-up to the network's gateway: modem
  screech, half a minute. While the PC is online the phone cannot ring. A dispatch call gets the
  busy tone and becomes a voicemail.
- **The order sheet.** It has the details the voice skips:
  - ticket number and site code;
  - the site's grid reference;
  - fault code and due date;
  - access notes ("ladder cage damaged above 30 m").

  The dot-matrix prints the sheet. It goes into the satchel and is read next to the map, and
  plotting the grid reference is the player's job. This replaces the fax idea.
- **The alarm board.** Every District 7 site with its state: OK, LAMP FAULT, MAINS FAULT or NO DATA.
  A repaired tower clears on the next dial-up. The board shows whether a fix held and what broke
  during the day, but never where the player is.
- **SMHI forecast.** Tomorrow's wind, temperature and snow for Jämtland, with the class 1–3 warnings
  SMHI used in 2019. High wind makes the climbs harder, and it says when snow is coming.
- **Mail.** Halcrest's mailbox is all automated:
  - timesheet reminders;
  - a safety course whose video will not play;
  - the demolition schedule;
  - Per's record ("Equipment not returned: phone, district map").

  Life from home comes by phone on the tower decks. The computer is only work.
- **Per's account (Act 2).** The PC has two logins: the shared FIELD and PERSSON, which is locked.
  The password is somewhere in the hut, in his calendar or his book. His account holds:
  - notes and trip logs;
  - bearings to a light he calls "the old one";
  - a letter never sent;
  - deleted files that RECOVER brings back;
  - file dates long after he "ended assignment early" in February.

  In the site list he added a row that Halcrest's register does not have. It has no code, only a
  grid reference, and its lamps were replaced in October 2019.
- **The 03:12 call** (night disturbances, Act 2). The NOC has no record of it, but the modem's own
  log does.
- **The line goes dead (Act 3).** When the copper is cut after the last call, the modem finds no
  dial tone. The PC still boots and Per's files stay, but nothing new comes in.
- **Open:** can Oskar delete Per's row before he leaves, so that Halcrest never finds `T-??`?

## Oskar's phone

His own phone: a **Kestrel K6** from 2016, bought second-hand during his second year at Chalmers. The
screen is cracked in one corner and the battery is tired. It runs **AerieOS 7**, the maker's skin over
an old Android, abandoned on the security patch of 1 June 2017. It looks like a phone of its day: a
status bar, a lock screen, a home screen of app icons over a wallpaper (the Älvsborg Bridge at sunset),
coloured app headers and the back, home and recent-apps keys. Everything on it is in English, drawn in
the map's pixel font. In the hand it is a graphite slab with bevelled edges, black glass, side keys and
a camera on the back; the torch does not light it, a faint light of its own keeps its edges visible.

- **Taking it out.** P takes it out and puts it away, like the map (M) and the compass (C); only one is
  held at a time, and the crosshair hides while it (or the map) is up. It is held level, and turns a
  little towards wherever the pointer is. While it is up, the mouse moves a pointer (a dot) over the screen like the pencil over the map:
  the left button taps, dragging scrolls, the wheel scrolls (zooms in Maps, flips through photos), the
  right button is Back. It always wakes on the lock screen with the time, the date and the new texts;
  swipe up to unlock, or tap a notification to open that thread.
- **No coverage in the valley.** Only on the tower decks, and on the last metres of the ladder, a weak
  EDGE cell from over the ridge gets through: one bar, two on the tallest masts. Texts arrive, nothing
  else loads.
- **Maps from the trip.** The maps app kept the tiles it loaded on the train: a corridor along the
  railway from Gothenburg through Karlstad, Mora and Sveg to Östersund. Everything else is grey, and the
  valley, west of Östersund by the border, was never downloaded. The GPS only gets a fix under the open
  sky of a tower deck, after a few seconds: a blue dot alone on the grey grid, and the coordinates. Off
  the deck it keeps searching and shows the last fix in grey. Search needs a connection.
- **Norway.** On the westernmost deck the phone finds Telenor across the border, three bars, and Telia
  sends its welcome ("Welcome to Norway! You can call, text and surf as at home in the EU/EEA").
- **The city floods in.** Everything sent since the last contact arrives at once, with a buzz. The first
  time is on T-01's deck on the first evening: the texts from the trip north.
  - **Mamma** in Gothenburg: socks, food, the train, Sunday dinners, Advent candles.
  - **Elin**, his younger sister: school, his room, "is it true there are wolves".
  - **E16 Chalmers**, his class: job offers in Kista and Linköping, the julbord he will miss.
  - **Services:** Telia's missed-call texts, a PostNord parcel that goes back unclaimed, and SMHI's class 1
    wind warnings, the evening before, from the same forecast as the hut computer.
  - The texts are in English with Swedish words left in (gubben, julbord, tärna). Dense in the first two
    weeks, then fewer and further apart until 20 December.
- **Only a heart back.** Oskar never writes. In the threads of the people he knows, tapping a text sends
  it a heart. Mamma notices: her texts on the second evening and two weeks later depend on whether
  she has had one.
- **Battery.** It drains slowly on standby, faster with the screen lit and while it searches for a
  network (flight mode in Settings stops that). In the night cold, outdoors, it dies early below about
  15% and comes back once it is warm again. It charges on the plug by the bed while Oskar sleeps.
- **Photos.** Twelve pictures from home, June to the train north: graduation at Johanneberg, midsummer
  on Orust, the bridge, the skerries, a crayfish party, Liseberg, fika in Haga, Elin's birthday, Mamma's
  cat, Slottsskogen, a tram at Järntorget, snow through the train window. The backup never runs.
- **Camera.** It shows the valley live through the lens on the back, but the storage is full: each
  photo from home that Oskar deletes makes room for exactly one new one. Taken photos are kept in the
  save. (Photos that matter for work orders are for 0.5; Lucia photos from home and Per's phone come
  with Act 2.)
- **Weather** shows what SMHI sent at the last contact, three days of it, then goes out of date.
  **Settings** has flight mode, the network, the battery, the storage and the phone's details.

## Structure

The contract runs from Monday 4 November to Friday 20 December 2019, and all 47 days are played,
20–30 minutes each: roughly 15–25 hours in total. The story sits on fixed dates among the daily work.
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
  left in the hut (a book, a mug, a calendar with marks, his account and a sticky note on the
  computer), his dead phone at the camp by `T-??` (charge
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

## Ideas (agreed, not yet scheduled)

Work, so that 47 days do not repeat:

- **Signing the sheets.** Oskar signs each tower's service sheet under Per's name. (The paper work
  orders of the old fax idea now come from the hut computer's printer.)
- **More kinds of order:** a breaker or fuse in the power cabinet at the foot of the mast (no climb);
  ice on the lamp housings in December (climb and knock it off); meter readings phoned in; a photo
  of the panel sent from the deck, where there is signal; a night survey ("from T-04, report which
  lights are dark"), which is how Act 1 first shows `T-??`.
- **Overdue work piles up.** Ignore enough orders and Halcrest ends the assignment early, in the
  same words as Per's record: a fifth ending.
- **Supply crate.** Every Monday a courier leaves a crate in the box at the bridge: lamps, batteries,
  coffee, food, sometimes a note in Swedish. Someone was here, and there was nobody to meet.
- **Backpack slots.** A small pack forces a choice of what to carry for the day's orders.

Home and body:

- **Wood stove.** Fed from the woodshed in the evening. If it goes out in the night, the hut is cold
  by morning and sleep restores less.
- **Coffee and a thermos.** A cup in the morning, a thermos to take up the tower: a little less
  fatigue and some warmth.
- **Logbook.** When Oskar lies down, the day's service log fills in (date, orders, weather): the
  save point, and a record of the winter that gives the silent hero no voice.

The valley over the weeks:

- **Snow that stays.** Footprints mark the way home until the night's snow fills them; orange snow
  poles line the roads.
- **Northern lights** on clear, frosty December nights over Gråberget.
- **Moose hunt.** Shots at dawn and dusk, hunting towers (jakttorn) as small climbable landmarks,
  ravens over a gut pile, an orange vest on a hook in the hut.
- **Animals as traces:** tracks in the snow, eyes catching the torch beam between the trunks.
- **Advent and Lucia.** On the first Sunday of Advent (1 December) an advent star lights up in a
  window of an empty house in Lillsela: a timer plug, but who plugged it in? Lucia photos from home
  arrive on 13 December.
- **Night disturbances while asleep** (from Act 2): the phone rings once at 03:12 to an empty line,
  and the NOC has no record of a call; snow slides off the roof; T-01 is dark outside the window.
- **A car** (bigger, later): the hut's work car on the two roads saves time and fatigue, needs fuel
  from the crate, and is snowed in by December. It is also how Oskar leaves.

## Roadmap

| Version | Scope |
|---|---|
| 0.1 | One failed tower at night in fog: walk, flashlight, climb, repair the beacon. |
| 0.2 | Paper map with pencil, compass and bearings, four serviceable towers, day/night, hut base (phone dispatcher, bed), spare lamps and torch batteries. |
| 0.3 | **The valley.** Norrland basin, 2 × 2 km: dense forest cheap enough for an iGPU, cliffs and boulder fields, river with the bridge and road out, bog and lake, spruce plantations. ~10 towers, Swedish signage, map re-baked from the new world. |
| 0.4 | **Act 1 slice.** Calendar from November to Christmas with shrinking daylight, dispatch work orders on most days, the hut computer (order sheets with grid references, alarm board, SMHI forecast, mail, dial-up on the phone line), sleep that fast-forwards the clock, fatigue, save/load, phone signal and texts on tower decks, service sheets with Per's signatures, first sighting of `T-??`. |
| 0.5 | **Act 2.** Snow and worse weather, Per's traces (panel notes, hut items, his map, his account on the hut computer, the empty village), triangulating `T-??`, the bunker, the controller, Morse and its log. |
| 0.6 | **Act 3 and endings.** Switching towers off, Per's camp and phone photos, the last call and the dead line, driving out by the road, all four endings. |
| 1.0 | **Polish.** Sound and the dispatch voice, Swedish signage pass, localization, performance on target hardware. |

## Technical direction

- Unity 6 LTS, URP Forward, custom retro shaders. Target hardware: integrated GPUs (Radeon 780M class).
- Keep lighting cheap: few realtime shadowed lights, fog does the heavy lifting, bake GI when levels settle.
- Gameplay state lives on components (`Tower`, `Dispatcher`, `PlayerInventory`) and is broadcast with
  C# events, so systems (HUD, audio, save data) can subscribe without coupling to each other.
- The world is generated by editor code, and the survey map is printed from the same data.
