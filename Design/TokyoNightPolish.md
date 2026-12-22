# Tokyo Night gameplay polish

## Audit and module boundaries

The target is `Assets/Scenes/TokyoNight.unity` in Unity 6000.7.1f1. The course asset reports 1,487.7 m. The scene already interpolates the player's Rigidbody and the project steps physics every 0.02 s. The player drives with WASD or the arrows, Space applies the handbrake, R resets, C switches between Chase and High Chase, and L toggles the driving line. Assume local single-player, keyboard as the baseline, and gamepad as an optional input and haptic device. Wheel and touch support would require separate input adapters. The simulated drivetrain currently exposes wheel torque and speed, so gear and engine RPM in this spec are synthesized for audio and display.

| Existing module | Audit | Proposed owner and contract |
|---|---|---|
| `Assets/Racing/Scripts/TokyoCarDynamics.cs` | Reads keyboard in Update. FixedUpdate mixes reset, steering, WheelCollider commands, slip force and smoke. Steering already falls from 31° to 7.5° with speed. | Keep this as the only writer of vehicle physics. Read `DriverCommand` and consume explicit outputs from `SteeringAssist`, `DriftAssist`, `WallSlideAssist`, `SurfaceGrip` and `RecoveryPlanner`. Publish one `VehicleFrame` per tick. |
| `TokyoRaceCamera.cs`, `TokyoBrakeLights.cs` | Two chase presets, a spherecast, target-relative follow and speed pullback. Brake lights have a separate presentation path. | Camera composition runs in LateUpdate. Brake lights keep their own renderer and consume effective brake state. Drift and impact effects have independent presentation channels. |
| `TokyoRaceRoute.cs`, `TokyoRacingLine.cs` | Route contains sampled center, racing line and speed limits. Global nearest sample ignores continuity and height. Guide is an existing pooled-in-place mesh. | Add baked `CourseData` with arc lengths, tangent/up, legal lane widths, surface IDs and ordered gates. `CourseProgress` emits stationary-safe, direction-aware progress. Reuse the guide mesh. |
| `TokyoCityStreaming.cs` | Loads city scenes around the player asynchronously. The streamer's sample-based neighborhood has a different job from timed race sectors. | Keep collision geometry used for racing and recovery resident. If inspection finds required colliders in streamed scenes, bake or move them first. Streaming can read course progress without owning it. |
| `TokyoRaceHud.cs`, `TokyoTelemetryGraphic.cs` | Existing speed dial and map. Progress is estimated from sample index and position text is fixed at P1 / 1. | `RaceDirector` owns gate state, grid, rank, ticks and eligibility. HUD samples its read-only `RaceFrame`. Ghost is separate, visual-only playback. |
| New modules | No race director, opponent controller or vehicle audio mixer in the Tokyo runtime scripts audited. | `AiDriver` emits the same command as the player. `VehicleFeedback` owns particles, decals, audio, haptics and rumble. `ImpactFeedback` owns cosmetic part states and hit-stop. |

## Fixed-step contract

Use the existing Unity automatic physics loop. A race coordinator invokes the phases explicitly in one FixedUpdate so enable order and script execution order cannot change when commands are committed. Unity solves after FixedUpdate. Read the completed previous solve at the start of the next tick. Collision callbacks append observations tagged with the step being solved. Keep stable car, gate and barrier IDs in gameplay data. Process cars and batch competing reservations by stable ID.

```text
DriverCommand = { throttleSigned, steer, handbrakeHeld, resetPressed }
WheelFrame    = { grounded, surfaceId, point, normal, forwardSlip, sidewaysSlip, loadN, rpm }
VehicleFrame  = { completedTick, pose, velocity, signedForwardMps, lateralMps,
                  planarLongitudinalG, planarLateralG, slipYaw, appliedBrake,
                  groundedWheelCount, wheels, driftState, recoveryEpoch }
Contact       = { tick, carId, otherId, point, outwardNormal, impulseNs }
CoursePose    = { unwrappedMeters, segment, lateralMeters, tangent, up, legalLane }
RaceFrame     = { tick, startTick, lap, nextGate, rank, sectorDeltaTicks, eligible }

FixedUpdate:
    observe previous solve: sample rigidbodies and call GetGroundHit once per wheel
    drain and sort contact and input-event inboxes
    update progress and gates from previous/current observed poses
    plan recovery and grid release for all cars using this same snapshot
    for car in stable order:
        commit accepted recovery, or consume command and apply one vehicle step
    publish observed frames and step events with monotonic sequence numbers

LateUpdate:
    read interpolated chassis transform for camera and wheel presentation
    interpolate scalar telemetry between completed ticks where needed
    clear filters on recovery epoch change and consume each event once
```

Capture player events through Input System actions and quantize them to tick boundaries. Hold the latest analog values and retain button edges until consumed, including when several physics ticks run in one rendered frame. Specify a late-event rule (apply at the next uncommitted tick) and record the actual quantized command for scripted tests. Derive acceleration from completed velocity samples projected onto the road plane and filter only its presentation copy. Pool snapshots and events. Reset previous samples, queued effects and event filters on a teleport. Timing uses integer ticks. Fixed stepping makes the game rules independent of the render cadence with the same tick inputs, while WheelCollider/PhysX results can still differ across runs or platforms. Use a pose-recorded ghost.

Switching off all flags delegates to the existing controller and camera paths. Keep both paths until baseline input recordings pass. Attach the ride and visual effects to separate transforms. Rigidbody interpolation is already enabled, so a second pose interpolator on the car would introduce extra lag. [Unity fixed simulation](https://docs.unity3d.com/ScriptReference/SimulationMode.FixedUpdate.html) · [Unity Rigidbody interpolation](https://docs.unity3d.com/Manual/rigidbody-interpolation.html)

## Handling and forgiveness

Compute signed slip yaw as `atan2(lateralMps, max(forwardMps, epsilon))` in degrees while grounded and moving forward. With Unity positive steer pointing right, positive slip yaw means velocity is to the right of the nose. Blend a bounded steering correction toward velocity only when the car is already slipping, the driver still steers into the bend opposite the slip, and recovery has a reasonable chance. Leave manual countersteer untouched. Use constant rates in degrees per second and one limit on the final steering command.

```text
limit = evaluate(maxAngleBySpeedKph, speedKph)
input = applyRescaledDeadzone(command.steer, deadzone)
request = input * limit
if groundedOnRoad && forwardKph >= countersteerMinKph && input * slipYaw < 0:
    weight = smoothstep(countersteerStartSlipDegrees, countersteerFullSlipDegrees, abs(slipYaw))
    correction = weight * clamp(slipYaw * countersteerGain, ±countersteerMaxDegrees)
    request += sign(correction) * min(abs(correction), abs(request))
rate = centerRate if input == 0 else reverseRate if request * current < 0 else applyRate
current = moveTowards(current, clamp(request, ±limit), rate * dt)
```

For wall slide, explicitly tag solid track barriers and reject vehicles, curbs, corners with competing normals, airborne contact and severe impacts. In `OnCollisionEnter/Stay`, collect contacts. Form a road-plane outward wall normal, oriented toward the subject car, and compare cached pre-solve approach velocity against it. Unity resolves the normal impulse. On the next FixedUpdate, restore at most the small lost tangent speed from the scrape. Reject cases where the current car is moving away beyond the short probe, where the tangent reverses, or where the projected envelope sweeps into another obstacle.

```text
inward = max(0, -dot(preSolvePlanarVelocity, normal))
tangent = projectOnPlane(preSolvePlanarVelocity, normal)
glance = atan2(inward, length(tangent))
if barrierEligible && 0 < glance <= maxGlance && cooldownReady:
    direction = normalize(tangent)
    lost = max(0, length(tangent) - dot(postSolveVelocity, direction))
    added = clamp(lost, 0, maxTangentRestoreMps)
    if absSpeed(postSolveVelocity + direction * added) <= absSpeed(preSolveVelocity)
       && sweepClear(direction) && grounded && noNewConflictingContact:
        body.AddForce(direction * added, ForceMode.VelocityChange)
```

Run that assist once per car per cooldown. The existing brake and wall response still apply. Profile contact speed against the same wall with the flag off and on. Use contact dot-product sign tests in both turn directions.

Run the drift state machine in fixed ticks. The current handbrake already lowers rear stiffness, so select a single rear grip target with a configured floor rather than multiplying the drift reduction onto the handbrake reduction. Compose the surface multiplier once afterward. Keep front grip and grounded yaw stabilization at baseline initially.

```text
Grip -> Entry   on initial handbrake intent with enough steering, forward speed and grounded wheels
Entry           hold front bite and blend rear dry-grip target toward entryRearGripMultiplier
Entry -> Slide  if abs(slipYaw) reaches entrySlipDegrees within entryTicks
Entry -> Grip   on timeout or cancelled intent before the slip threshold
Slide -> Exit   after handbrake release, positive throttle, and exit-slip threshold
                sustained for exitConfirmTicks
Exit -> Grip    when exitTicks elapse
Any -> Grip     on recovery, heavy impact, loss of ground, reverse or excessive slip
```

Apply entry and slide grip through the existing WheelCollider command loop. Select the stronger of the existing handbrake reduction and the bounded drift reduction. Exit torque is a decaying bonus applied to eligible drive torque only while below the existing speed cap. Share a conservative bonus budget with drafting and catch-up by choosing the strongest eligible bonus instead of stacking them. Use signed slip for up to 4° of visual yaw on a pivot holding the exterior shell and its light meshes. Keep wheel and steering-caliper pose transforms independent. Trigger the decaying FOV envelope from the entry into Exit. Cancel exit torque on brake, loss of traction, or recovery.

## Sensation of speed

Extend `TokyoRaceCamera.LateUpdate` and preserve the C toggle. Set a level look frame using road-plane heading and world up. The deliberate change in this preset caps extra chase distance at 0.40 m and high-chase distance at 0.50 m. Look-ahead mainly changes the aim point. Normalize speed against MaxForwardKph, evaluate the preset FOV curve, sum drift/FOV impulses within the cap, and apply independent exponential filters. Filter acceleration before deriving roll and pitch. Use time-based exposure for impulses so a single long frame can finish an envelope.

```text
aimLead = clampMagnitude(roadPlanarVelocity * lookAheadSeconds, maxLookAheadMeters)
aimLead = clampLocalLateralComponent(aimLead, maxLateralLookAheadMeters)
desired = levelChaseAnchor - forward * (baseDistance + speedCurve * maxPullback)
desired += boundedBandLimitedShake(cameraRight, worldUp, unscaledTime, roughness, impactEnvelope)
position = spherecastFromCar(desired, collisionRadius, padding, trackAndWorldMask)
position = contractImmediatelyAndSmoothExpansion(position)
spherecastFinalSmoothedOffsetAgain()
rotation = lookAt(aimPoint + aimLead, worldUp)
rotation *= localPitch(brakeDive - launchSquat) * localRoll(-filteredLateralG)
FOV = baseFOV + filtered(clamp(speedFOV + driftExitFOV, 0, maxTotalFovOffset))
```

Shake adds bounded translation on the stabilized camera axes. Use fixed-frequency smooth noise, attenuate when occluded, and fade during respawn. Reset follow/filter state on camera mode and recovery changes. Use an optional low-opacity peripheral UI overlay outside the HUD safe area with no flashes. Comfort profile disables shake, roll and peripheral motion, and reduces pitch and dynamic FOV. Use a dedicated environment collision mask that excludes the car and ghost. On a saturated nonalloc hit buffer, treat clearance conservatively rather than assuming the closest hit was returned.

## Surfaces, tires and sound

Bake one lookup for road collider identity to a surface ID or static patch data. A combined road mesh can store authored lateral/arc-length patches and look up its contact using the local projected segment. Classify curb before underlying wet asphalt where authored overlays meet. Unknown collider profiles use asphalt. Use WheelHit point, normal, force, slip and cached wheel RPM. Separate `surfaceGrip` from `surfaceFeedback` so dust or spray can ship with unchanged traction. For grip, use cached per-wheel baseline forward stiffness and the current steering/handbrake sideways target, apply the profile once and rate-limit transitions between surfaces. WheelCollider uses its own tire friction model. [Unity WheelCollider](https://docs.unity3d.com/ScriptReference/WheelCollider.html) · [Unity GetGroundHit](https://docs.unity3d.com/ScriptReference/WheelCollider.GetGroundHit.html)

```text
slip = max(abs(hit.sidewaysSlip), abs(hit.forwardSlip) * longitudinalSlipWeight)
scrub = saturate((slip - slipStart) / (slipFull - slipStart)) * smoothLoad(hit.force)
if grounded && speed >= minEffectsKph:
    orient pooled emitter to hit.normal, set emission from filtered scrub and profile
    place pooled decals along contact path at traveled spacing while above slip threshold
    drive scrub loop volume from axle aggregate; crossfade loop when surface changes
    on curb: rumbleHz = abs(alongStripeSpeedMps) / curbStripeMeters, limited to the feedback band
else:
    fade scrub and emission, break the current decal trail
haptics = bounded mix of loaded tire scrub, curb rumble and impact envelope
```

Use one haptic writer per player. Use `Gamepad.SetMotorSpeeds` when supported and explicitly zero motors on pause, disable, focus loss or device change. Decals belong in a bounded URP pool and need a project-approved material and pooling lifetime. Avoid spawning scene objects once per wheel per frame. Stop or clear effects on recovery and skip invisible or distant opponent emitters. Treat missing clips, particles, decal materials and optional controllers as disabled feedback channels.

For engine audio, estimate coupled RPM from signed driven-wheel RPM times current ratio and final drive. Favor loaded driven wheels and fall back to vehicle forward speed and rolling radius when spinning or airborne. Blend toward throttle-driven free-rev RPM for low coupling. Clamp to idle and limiter, smooth attack and release, and use separate up/down thresholds plus a cooldown. Latch a gear-shift event at the transition. Trigger lift-off pops only on the configured high-to-low throttle crossing at sufficient RPM, while in forward drive and outside cooldown. Route idle/on-load/off-load loops, scrub, shift and pop through separate AudioMixer groups. Use authored loop base RPM to calculate pitch and blend adjacent layers with equal-power weights. Audio gears do not feed torque back into the WheelCollider controller.

## Impact and recovery

The solver applies the collision impulse exactly once. Estimate severity from the incoming normal speed and `collision.impulse.magnitude / body.mass`. Combine those values after normalization with the preset and group duplicate colliders by car and obstacle ID. Use the strongest impact in a cooldown window for one presentation event. Ignore low-speed surface contacts and maintain continuous scrape sound separately.

```text
severity = max(scaleNormalApproach(normalMps), scaleImpulsePerMass(impulseNs / massKg))
if eventIsNew:
    dispatch camera impulse, audio transient and haptic envelope
    advance cosmetic part state Intact -> Scuffed -> LooseVisual
    if severity >= hitStopThreshold && comfortAllows:
        hold impact animation layer and camera response briefly in unscaled time
        release with easing while the chase anchor keeps following the interpolated car
```

Use cosmetic material swaps and pooled visual-only debris. Keep fixed time, global time scale, timer, car colliders and drivetrain out of that presentation path. This makes the hit-stop a local effect and prevents changing how far the car traveled during a crash.

Use the existing rollover/fall/reset triggers to request recovery. Build lane candidates backward from the latest legal pose or last valid gate, leaving the racer on the legal side of its next gate. Recovery data must cover track lane bounds, wall clearance, accepted ground normal and local tangent. Query the full chassis envelope on the physics collision mask and ground beneath multiple wheel positions. Reject occluded, airborne, off-track or flipped candidates. Compare all nearby racers and reservations using wrapped track distances plus lane overlap and a spatial occupancy check, including racers traveling the wrong way. Reject closing traffic with `gap / closingSpeed` below the threshold, and reject stationary cars within the front/rear safety gaps. Avoid a safety check that assumes every opponent follows the racing direction.

```text
for request in stable order:
    candidates = legal lane offsets at consecutive positions behind last legal progress
    choose first candidate with valid supporting road, clean chassis sweep,
        tangent alignment with authored lane, and safe occupancy/time-to-arrival
    reserve candidate for this tick before checking another car
    if no candidate: freeze race commands for that car, retry later without teleporting
    else commit in FixedUpdate:
        use Rigidbody.position/rotation, align up and forward to road normal and tangent
        reset velocities, steering, wheel torque/brake and the drift/contact states
        increment recovery epoch, reseed progress, bypass gate-crossing check this tick
        clear feedback and snap camera/ghost segment boundary
```

If the search is exhausted, retry the last certified checkpoint with the same safety tests. The UI can show a waiting state while all positions are occupied. The timer continues during recovery and any lap containing a teleport is ineligible for best lap and ghost publication. Keep the race running for other cars. Test Rigidbody interpolation across the teleport and suppress stale camera and wheel samples until the first fresh pose.

## Track readability, racing AI and race timing

Bake cumulative closed-loop arc length, wrapped neighbors, legitimate lane bounds, gate planes spanning the drivable width, and interpolated tangent/up in `CourseData`. For normal updates, project onto segments near the last resolved segment and compare 3D distance and plausible advancement from observed velocity. A deliberate reacquisition after recovery uses the chosen segment. Use ordered plane crossings on the swept path with lane, heading and forward-speed tests. Arm the next gate only after a valid crossing. Give lap/finish credit only after all intermediate gates were crossed in order. Progress for positions is gated lap distance, with stable ties by last gate crossing then car ID. Position on the map can remain visual while legal progress is gated.

Extend `TokyoRacingLine` to show a speed-dependent distance ahead using arc-length cropping and the existing mesh. Color it by speed error and upcoming braking demand. Compute braking preview backward from downstream target speed using `vAllowed = sqrt(vTarget² + 2 * previewDecel * distance)`. Retain L and boundary lighting. Expose editor gizmos for center/guide samples, lane bounds, sector planes, projection selection, braking point, AI target and unsafe recovery candidates.

```text
AiDriver.Decide(snapshot):
    lookAhead = max(minLookAhead, forwardSpeed * lookAheadSeconds)
    target = guideAt(progress + lookAhead)
    target += smoothedSeededLaneOffsetWithinBounds(carId, raceSeed, progress)
    steer = purePursuitCurvatureToNormalizedSteer(target, tuning, currentSpeed)
    targetSpeed = min(brakingPreview, trafficSafeSpeed) * boundedPace
    error = targetSpeed - forwardSpeed
    throttle = saturate(max(0, error - deadband) * speedControlThrottlePerMps)
    brake = saturate(max(0, -error - deadband) * speedControlBrakePerMps)
    send normalized steer, throttle and brake
    if blocked: slow or choose the clear adjacent in-bounds offset
    if progress stalled for blockedTicks: request the common recovery planner
```

Throttle and braking need distinct intents internally so AI slows down without commanding reverse. Map the keyboard's signed throttle into the existing forward/reverse behavior. Seed variance once per race and blend it along course distance. Evaluate expensive traffic decisions every configured number of ticks staggered by stable car ID, and hold the most recent decision between evaluations. Confirm path clearance again immediately before applying boosts. Draft only a similarly aligned car in range on the same route section with an unobstructed corridor and clean traction. Apply the preset's small capped torque bonus below the baseline speed cap and clear it on brake, imminent collision or excessive steer. AI-only catch-up uses clean traction and a clear straight. Give up to 2.5% torque to a trailing AI over the configured gap ramp. Disable both systems in time trials. Keep all torque bonuses subordinate to the normal traction, braking and speed limits.

RaceDirector arms a tick-stamped countdown while the grid is held with a brake command. Use each racer's scheduled release tick, `greenTick + seededReactionDelay`, and a tick-based launch window. The human release delay is zero. A pre-green high throttle hold may suppress the launch cue, with no pre-green motion. During the small post-green window use a staggered brake release and cue, with ordinary torque. Use the same green tick for race clocks and comparisons. Gate crossings store integer elapsed ticks and keep sector time as the difference between consecutive gate stamps. Compare against the matching sector of a complete eligible reference lap from the same track/layout/vehicle/tune identity. Update delta text once per gate, keep the speed dial top left with race position underneath and the circuit map top right, and keep telemetry presentation refresh independent of race timing.

Record ghost poses every two ticks plus a terminal sample, with a versioned header containing route, physics/tune identity and lap ticks. Render with position interpolation and quaternion slerp on the current lap clock. Use no colliders, Rigidbody, audio or haptics. Discard a recording if it is ineligible, discontinuous, incomplete, or from an incompatible layout. Load and save ghost data outside the driving hot path and preserve the previous valid ghost if writing is interrupted.

## Preset, rollout and verification

`TokyoNightPolishPreset.json` is the proposed baseline-safe preset. All feature switches default to off. Import as typed data with Unity-compatible serializable curve keys and arrays or deserialize with a JSON reader that supports nested arrays. Bake curve pairs to piecewise-linear curves with constant endpoints. Reject unknown schema versions, invalid ranges, missing IDs, duplicate or unsorted curve keys and unsorted gate positions. Compile validated data into read-only per-race settings and convert times affecting physics or rules to integer ticks at race start. Expose regular tuning in an inspector ScriptableObject or the preset. Constants such as math epsilon can remain in code. Site-specific collider masks, flash curve and part/clip bindings belong in the Unity component data.

1. Capture a no-assist input trace with speed, transforms, wheel outputs and event ticks. Integrate telemetry and display it in a debug inspector. Match the recorded baseline before using any new physics writes.
2. Enable camera and surface/audio/impact presentation separately. Use the comfort preset and keep the close view preset. Profile streaming at the same time.
3. Integrate route projection, gates, timing, ghost and recovery. After all gates and traffic checks pass, add AI, grid release, drafting and catch-up in that order.
4. Enable steering, wall slide, drift and surface grip one at a time. Compare replays, then tune at the shared-traction limits. Roll back a module by switching its flag off and restarting the race.

| Test | Setup | Acceptance |
|---|---|---|
| Baseline and frame drops | Same recorded tick commands at 30, 60, 144 fps. Inject 100–200 ms render stalls on track and at a city sector boundary. | Flags-off torque, steering and brake commands match by tick. Gate order and scripted sector ticks match in the same build within the measured baseline solver variation. No duplicated input edges, shifts or hits. |
| Shallow and head-on wall contact | Scrape a barrier at 10° and 20°. Repeat around 45° and head-on. | Assist fires only in-band and stays within speed/impulse caps. No velocity into the wall, repeated boost loop or impact effect spam. |
| Hairpin drift and exit | Keyboard handbrake left and right, full throttle through exit, and release mid-spin. | Expected Entry/Slide/Exit transitions, bounded visual slip and exit surge, no steering sign reversal, no bonus when off-track or above the speed cap. |
| Surface transitions | Run asphalt → wet → curb → gravel, then jump or slide to a stop. | Correct effect and sound per wheel contact, no stale effect when airborne, stable curb pulses, no grip change when surface-grip flag is off. Device disconnect zeros haptics. |
| Recovery with traffic | R, rollover and fall. Queue two respawns while a faster car and a wrong-way car approach. Repeat with no safe slot. | Correct chassis orientation, no overlapping reservations or oncoming placement, no gate credit, one camera snap. Retry safely if all slots are occupied. |
| Comfort | Full-speed straights, rapid brake/launch cycles and wall scrapes in both C modes, with comfort on/off. | Pullback ≤ 0.40/0.50 m from base speed blend and extra FOV ≤ 3°. No wall clipping. Comfort obeys per-effect scales. |
| Race and AI | Verify a normal lap, reversed gate, skipped gate, finish-line respawn, tied positions and replay. Watch AI in a traffic queue and through a hairpin. | Correct sector order and rank, only clean compatible laps publish a ghost, repeatable grid ticks and seeded decisions, AI retains legal lane and can recover. |
| Runtime cost | Multi-car lap in the Unity Profiler with two city boundaries and active particles/decals. | No per-tick managed allocations from new racing modules after warm-up. Pools and contact/event buffers stay within configured bounds. Capture timings before setting platform-specific budgets. |

The matrix is an execution checklist for the integration. This handoff contains the audited design, engine-hook pseudocode and tuning data.
