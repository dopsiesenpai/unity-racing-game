# R33 Ridge | Private online racing

**First playable milestone** — Two friends join by code, line up on R33Ridge, drive through each other without contact, finish in either order and see identical results. Prove this with two players before raising the cap to four.

## Design decisions

- Keep Single Player and Vs AI intact. Add Online as a separate mode using the existing track, race distance, road collisions, steering, boost, audio and camera.
- One friend hosts and races. Use Unity Netcode for GameObjects (NGO) for gameplay and Unity Multiplayer Services with Relay for private connections. The host owns the roster, grid, clock, checkpoint decisions and standings. Each machine runs its own R33Drive and sends motion samples. Steering stays immediate without a vehicle physics rewrite.
- Remote cars are animated visual copies. They never push another car, touch a checkpoint or drive a camera. Fade overlapping cars locally so a friend cannot obscure the road.
- Proposed scope is 2–4 players on desktop, one track, no AI fillers, no joining after grid lock and an end to the room if the host leaves. Locally simulated movement requires trust. This design is unsuitable for ranked competition.
- Initial budgets per player are one simulated car and up to three remote visuals, existing 50 Hz physics, 30 Hz network ticks, 20 motion samples per second and under 20 KB/s each way per guest including overhead. Measure host upload separately.

## Implementation order

Create new runtime scripts under `Assets/Racing/Online/`. Existing paths below are relative to `Assets/Racing/` unless specified. Save a checkpoint after each passing stage.

### 1. Connect two menus

1. Back up the project including scenes and prefabs. Record a solo run, a Vs AI run, garage resume, restart and return home. Current Editor is 6000.7.1f1. Neither networking package is in the manifest or lockfile.
2. In Unity Package Manager install compatible released versions of `com.unity.netcode.gameobjects`, `com.unity.services.multiplayer` and `com.unity.multiplayer.playmode`. Check authentication and Unity Transport dependencies. Save manifest and lockfile. The references below use NGO 2.7 as a planning baseline. Verify APIs against the resolved version before coding. If NGO 3.x adds Entities networking, disable its automatic client/server bootstrap for this NGO-only design.
3. Verify the intended Unity Cloud project in Project Settings, link it if needed and configure authentication and Relay. Check usage limits before inviting testers. Initialize services and sign in anonymously only on entering Online. Use separate profiles for local clients.
4. In `MainMenu/GameConfig.cs` append Online to RaceMode. In `MainMenu/MainMenuController.cs` and `Assets/Scenes/MainMenu.unity` add Online → Host Race / Join by Code → waiting room. Include copy code, player list, Ready, host Start, Cancel and visible error states. Keep offline LoadRace separate.
5. Create a persistent `OnlineSessionController` with NetworkManager and UnityTransport. Register a host-spawned `RaceRoom` NetworkObject with a NetworkBehaviour for state and messages. Leave automatic player prefab spawning off. Guard against duplicate managers on returning home.
6. Host calls `CreateSessionAsync` with `MaxPlayers = 2`, `IsPrivate = true` and `WithRelayNetwork()`. Display the returned session Code. Guest calls `JoinSessionByCodeAsync` with trimmed input. Let the session integration start networking once. Wait for connection before enabling Ready. Disable duplicate requests and restore controls on failure.
7. Host assigns each connected sender a stable slot, color and ready flag. Reject incompatible builds and extra entrants. Use authenticated participant identity for membership and transport sender ID for commands. Never accept a claimed player ID in a packet.

**Pass when** two separate processes show the same roster, toggle Ready, leave and rejoin. Invalid codes and full rooms allow a retry. Offline modes work without sign-in.

### 2. Load the track and release both cars together

- In `RaceRoom.cs` use host-written NetworkVariables for phase, race ID, start time and finish deadline. Use a NetworkList for roster records. Read initial state on network spawn, subscribe to changes and unsubscribe on despawn.
- Follow Waiting → Loading → Countdown → Racing → Results → Waiting. Require at least two drivers and everyone ready. Host locks admission, increments race ID and loads R33Ridge via NGO scene management. Set GameConfig to Online on every peer before the track awakens. Keep RaceRoom alive across loads.
- Keep `Scripts/RidgeStreaming.cs` loading additive Grove scenery around the local Rigidbody. Keep those scenes free of network objects. Test drivers in distant sectors.
- In `R33/R33Race.cs` preserve course setup and camera initialization. Replace the online Start → BeginCountdown path with a grid hold. In `OnlineRaceBridge.cs` bind the existing scene car, call `Respawn(0, 0f, lateralOffset)` for two equal-distance lanes and `SetStartHold(true)`. Measure lane clearance on the actual grid. Ensure `R33/R33Pack.cs` never spawns AI online.
- After local bindings and starting scenery are ready, acknowledge Loaded(raceId). Host waits for NGO scene completion and all acknowledgements. On a proposed 30-second timeout return everyone to the waiting room with the missing driver's name.
- Publish a start timestamp at least 3 seconds ahead. Use the same synchronized server clock for SecondsToGo, the online HUD timer and crossing times. Release on the first physics step at or after zero. Bypass local early release and timer reset paths.

**Pass when** delaying one client by five seconds holds everyone on the grid. Neither car accelerates early. Each process has one input-controlled car, one active race camera and one listener.

### 3. Show the other driver

- Build `RemoteR33.prefab` from the visual hierarchy of `R33/R33.prefab`. Remove input, R33Drive, garage, physics bodies, colliders, cameras, listeners and scripts requiring local driving. Apply a slot color and name tag. Spawn one visual per other slot.
- `CarSnapshotSender.cs` samples the local Rigidbody after physics. Send race ID, sequence, respawn generation, timestamp, position, rotation, velocity, steering and brake/boost flags via unreliable RPC to the host. Route host samples through the same validation function. The shared room must allow guest requests with sender validation.
- Reject stale sequences, wrong rounds, nonfinite values, impossible jumps and out-of-window times. Forward accepted samples with the host-assigned slot. Ignore self echoes. Derive wheel spin, lights and audio locally.
- `RemoteCarView.cs` buffers samples by time. Start 100 ms behind, interpolate position and slerp rotation. Extrapolate up to 150 ms on loss, then hold. For manual reset or rollover recovery in R33Drive, send a reliable respawn event with a new generation, clear interpolation history and reject older generations. Preserve checkpoint progress and prevent forward skips.
- Replace the online HUD's single pack.Rival dependency with a roster loop. Use R33Race.CourseDistance and the last confirmed gate to order unfinished cars across the course seam. Display position, name and map markers. Keep the AI gap display offline.

**Pass when** both drivers can steer, boost, overlap, reset and separate by multiple sectors without phantom collisions, camera changes or a car sweeping across the map.

### 4. Decide the race once

1. In `R33/RaceCheckpoint.cs` and `R33/RaceFinishManager.cs` retain local body and forward-direction checks. Online, submit reliable gate requests with race ID, gate index, crossing time and bounding physics samples. Skip the offline CrossFinishLine branch.
2. `OnlineRaceJudge.cs` on the host tracks next gate, previous crossing, status and finish time per slot. Validate sender, race phase, ordered gates, forward crossing through gate bounds, timestamp against recent motion and plausible travel. Apply identical checks to the host. Acknowledge accepted progress and return the expected gate on rejection. Ignore duplicate submissions.
3. Rank by accepted crossing time minus shared start time, independent of packet arrival order. Break millisecond ties by slot. Keep standings provisional until all finish or a proposed 60-second deadline after the first finish expires. Mark remaining drivers DNF. Publish one ordered result list.
4. Split local presentation from scoring. Only the finishing driver starts SimpleCarAutopilot and FinishCinematic after confirmation. Keep networking alive outside R33Race because the current finish code disables that component. Display waiting status and final results. Skip offline BestKey writes because Online would otherwise share the solo .1Lap key.
5. Disable the development finish shortcut, unilateral restart and garage during online racing. R33Garage.cs can set Time.timeScale to zero. Offer a non-pausing Leave Race overlay. Keep customization in the menu.

**Pass when** a guest wins, a host wins, reverse and skipped gates fail, duplicate finishes have no effect and both screens agree after a close finish with asymmetric network delay.

### 5. Handle exits, rematches and four drivers

- Guest leaves before start → clear slot and readiness. During loading or countdown abort to waiting if fewer than two remain. During racing mark the disconnected driver DNF and remove their visual. Preserve confirmed finishes. Host leaves → stop networking, release session resources, restore cursor and time scale and return guests home with a clear message.
- Rematch → host returns everyone to waiting, clears per-round data, unlocks admission and requires fresh readiness. Use race ID to discard delayed messages. Leave → unsubscribe handlers, clear session and static mode state and ensure the next offline race is clean.
- Raise MaxPlayers to four after the two-player checks pass. Measure four grid positions with equal start distance where possible. If two rows are required, compensate start distance. Test all four HUD entries and three remote visuals.

## Release checklist

- [ ] Automated tests cover phase transitions, sender-to-slot mapping, checkpoint order, timing ties, stale packets, respawn generations, DNF and rematch reset.
- [ ] Run a host and guest in separate Multiplayer Play Mode processes with distinct identities. Repeat at 100 ms round-trip latency, 20 ms jitter and 2% loss. Target countdown skew below 100 ms and identical final results.
- [ ] Test two standalone builds on separate internet connections, then four drivers. Measure guest traffic, host upload, frame time and sector loading against offline runs.
- [ ] Run three rematches, disconnect during loading and racing, quit the host, retry a bad code, then play solo and Vs AI. Confirm no duplicate cars, stale results, frozen time or changed solo records.

## Unity documentation reviewed

[Create a session](https://docs.unity.com/en-us/mps-sdk/create-session) · [Find and join a session](https://docs.unity.com/en-us/mps-sdk/join-session) · [Session networking](https://docs.unity.com/en-us/mps-sdk/session-networking)

[networkobject](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.7/manual/components/core/networkobject.html) · [networkvariable](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.7/manual/basics/networkvariable.html) · [rpc](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.7/manual/advanced-topics/message-system/rpc.html) · [scene-management-overview](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.7/manual/basics/scenemanagement/scene-management-overview.html) · [client-anticipation](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.7/manual/advanced-topics/client-anticipation.html) · [dealing-with-latency](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.7/manual/learn/dealing-with-latency.html)
