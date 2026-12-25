# Car audio

The TokyoNight scene already has CarAudioController on the player car, with 16 synthesized fallback clips assigned and Tokyo Race Mix connected. Play the scene to hear it. These original synthesized sounds serve as replaceable placeholders.

## Vehicle inputs

TokyoCarDynamics provides speed, maximum speed, throttle, braking, boost, chassis slip and a reset version. The audio controller reads WheelCollider ground contacts and surface tags, Rigidbody velocity, and collision normals, relative velocity and impulse. Audio has no writes to driving forces, vehicle velocity or controller state. RPM and gears are simulated for sound. The arcade car visually offsets its chassis during drifting, so tire squeal combines that actual drift slip state with velocity slip. Steering alone does not activate it.

## Sound slots and mixing

- Idle, Pull and Redline are three distinct loops crossfaded with equal-power weights. GearTopKph defines gear speed limits and DownshiftFraction supplies hysteresis. ShiftSeconds and ShiftRpmDip control the shift envelope.
- EnginePitch, MidPeak, LoadGain, CutoffHz and Distortion control engine character and throttle presence. PopRpm, LiftLoadFrom, LiftLoadTo and PopCooldown control lift-off crackles.
- Screech follows grounded slip between SlipDegrees thresholds. TirePitch and TireGain control its tone and level.
- Asphalt, Gravel, Wet and Curb crossfade per wheel contact. Add CarAudioSurface to the road collider or an ancestor and choose its surface. Untagged roads use asphalt. This scene's existing pavement uses that default. Wet, gravel and curb textures are ready for authored surface regions.
- Wind starts at WindStart, measured as a fraction of maximum speed. Jet and Ignition follow the existing drift-exit boost while acceleration is applied. BoostCutoffMultiplier ducks brightness on other loops.
- Scrape follows tangential contact speed on grazing wall contact. Crash uses contact approach speed limited by impulse per mass. Landing follows an airborne-to-ground transition and preceding downward speed. Impact and pop cooldowns reduce repeated events.
- Mixer groups are Engine, Tires and Surface, SFX and Impacts, and Boost and Wind under Master. Master starts at minus 4 dB for headroom. Engine and tire emitters are partially spatial, wind is centered, and Doppler is disabled for the player's follow camera.

## Replacing the fallback sounds

Assign seamless mono WAV or OGG loops to each named slot on the player component. Preserve separate engine recordings for idle, pull and redline. Choose short one-shots with gentle onset and release for Shift, Pop, Ignition, Crash and Landing. Keep imported peaks below full scale and tune gains through the inspector and mixer. Existing fallback clips include onset/release envelopes and smoothed loop seams. Missing clips leave the corresponding voice silent.

## Checks

Live Unity verification covered 13 created voices, 11 running loops, all five mixer groups, engine crossfade, wind rise, slip-driven screech and boost activation. Driving physics receive only three read-only telemetry properties and a reset counter. Loop volume, pitch, cutoff and distortion use exponential smoothing. Transient voices limit overlap, and source playback stops when the component disables. Final sound balance needs listening on the intended speakers or headphones, including scrapes, landings, surface boundaries and concurrent boost/crash peaks.
