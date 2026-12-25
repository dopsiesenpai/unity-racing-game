# R33 • Hyperreal car rebuild

A Blender-to-Unity production plan for Midnight Ridge. Keep the purple finish, squared shoulders, four rear lamps and current three-projector styling. Aim for a photographed, road-going coupe with believable joints, curved sheet metal and transparent optics. Factory accuracy needs a single year, trim and reference set. Until those are locked, treat the existing car as a custom build.

![Original Blender model in side profile under strip lights](AuditProfile.jpg)

**First decision.** Rebuild one continuous section from the rear edge of the door around the wheel arch, bumper corner and outer tail lamp. Bring that section into Unity under a moving white reflection before spending time on the rest of the shell. It tests the main issues in one place and sits in view throughout a race.

## 01 / Diagnose the shape

The three studio images are fresh renders of the original workshop model. The lamp comparison later uses a separate Blender study. These images isolate the asset from the night scene. The plan below is proposed work.

| What stands out | What the source does | First correction |
|---|---|---|
| Rectangles ahead of the front wheel and behind the rear wheel | Separate Return boxes butt into sparsely sampled bumper skins | Build the corner and return as one wrapping surface. Preserve the bumper-to-wing seam. |
| Hard changes of direction at roof and pillars | Straight interpolation between a few roof heights drives the glass and roof | Draw a continuous roof spine and two curved roof rails. Derive glass edges from them. |
| Repeated straight lines along the door | A small number of height rows control the side and some collapse close together near arches | Redraw the shoulder, door crown, lower tuck and arch as separate flowing curves. |
| Toy-like blue windows | Unity Tint uses an opaque surface and depth writes | Finish the dark cabin and interior trim before revealing it through glass. |
| Lamps look like buttons | Six stacked discs per rear lamp and opaque front projector surfaces | Build cavities, bezels, lenses, gaskets and isolated emitters. |
| Sparkling edges in motion | PC asset has MSAA at 1× and serialized camera AA is off | Compare a preview-only anti-aliasing pass after correcting the model. Inspect moving footage. |

A previous Play Mode inventory counted 377 active mesh renderers and 212,264 first-submesh triangles. Those figures include runtime additions. They do not measure actual visible draw calls. The imported plate number alone reported 8,572 vertices, compared with 115 on RearApron. A plate texture frees geometry for the body contours.

**Quick test.** Pause on an objectionable edge. Look at its silhouette against a white card, then move a narrow reflected light across it. A stepped outline needs geometry. A clean outline with a broken reflection needs surface or normal correction. A clean still that flickers only in motion needs sampling, mip or level-of-detail work.

## 02 / Lock the reference and gameplay rig

1. Duplicate BCNR33.blend into a working file. Keep the source hidden and locked. Put reference planes, construction curves, high-detail surfaces, export meshes, collision proxies and studio lights into separate collections. Only export the game meshes and required pivots.
2. Choose front, rear, side, elevated three-quarter and low three-quarter photos of the same variant. Add close-ups of bumper seams, wheel lips, lamp edges and window trim. Avoid mixing aftermarket shoulders with stock arches. Mark which details are intentional custom choices.
3. Match the side view at both axle centers. Use the 2.72 m game wheelbase as the scale anchor. Compare roof peak, base of windscreen, belt line, bumper overhangs and tyre-to-arch space. Perspective-match angled photos separately. A single wide-angle photo will distort the nose.
4. Make named cameras for the reference angles. Add a grey floor, a long narrow white light above the belt line and a dark card opposite. Lock exposure and camera transforms for all comparisons. Save neutral grey, reflective black and purple material overrides.
5. In a separate Unity preview prefab, record root scale, renderer paths, wheel centers, collider bounds and movable pivots. Keep the solver, route, rigidbody and camera targets unchanged. Use the same preview lighting for the old and new shells.

| Contract | Preserve and test |
|---|---|
| Wheels | Hub centers near local Z ±1.36 m, solver radius 0.326 m. Retain the serialized FR, FL, RR, RL ordering even if display names differ. |
| Hinges | Door_L and Door_R open 58° in opposite directions. Hood opens −40° and Boot +38° on their existing local axes. |
| Wing | Spoiler follows Boot. Blade tilts independently from −10° to +20°. StopBar follows Blade. |
| Tuning | Width 0.88–1.12, ride height −35 to +55 mm and camber 0–5°. Inspect extreme combinations and full steering lock. |
| Effects | Preserve the Exhaust anchor, rear contact positions and low-beam orientation. Recheck alignment after reshaping. |

- [ ] Source remains recoverable, and reference cameras and dimensions are saved.
- [ ] A duplicate preview car drives and opens its panels before the visual swap.

## 03 / Prove one rear corner

![Rear corner of the original workshop car](AuditQuarter.jpg)

**Read the picture.** Follow the bright stripe over the rear wheel. At the back it runs into a squared block below the tail lamp. The stacked lamp rings project from the panel, the wing feet resemble little boxes and the plate sits on a flat plinth. Fix that sequence from the largest surface to the smallest.

1. **Build the scaffold.** On one side draw longitudinal guides for boot shoulder, arch crest, side crown, bumper split and lower return. Draw cross sections at the door shut line, arch entrance, axle, arch exit, lamp center and rear face. Check all guides in top and side view.
2. **Lay a sparse quad cage.** Bridge adjoining sections with evenly spaced rows. Start with Mirror and one level of subdivision preview. Add a second level for inspection. Pin the center seam. The cage should carry the shoulder into the rear corner without an abrupt vertical crease.
3. **Shape the arch.** Use the existing wheel as a clearance guide. Create an inner opening loop, a rolled lip, a wider loop where the flare blends into the quarter and an inward return to the dark wheel liner. Let the flare widen smoothly above the tyre. Avoid circular tubing glued to the panel.
4. **Wrap the bumper.** Start from a duplicated edge of the quarter so the neighboring shapes match. Sweep the bumper around the rear in top view. Gradually flatten the center for the plate and taper the bottom toward the undertray. Delete the overlapping Return and ReturnLip geometry on the working copy once the new skin closes.
5. **Cut the actual joint.** Separate the bumper only after the reflection flows across it. Start with a 3–5 mm visible gap and 2–4 mm edge rolls, then tune against photos. Roll both edges inward and put a dark backing strip behind the gap. The road must never show through.
6. **Sink the lamp.** Work from the outer lens diameter inward. Form a body recess, dark mounting gasket, inner bucket, reflector and red cover. Let the surrounding metal turn toward the opening. Keep the existing inner and outer size difference. Use a narrow bevel on the lip to catch a highlight.
7. **Check the reflection.** Sweep a white strip across the panel in glossy black. If it pinches, redistribute uneven control points and move high-valence vertices away from the highlight. Recheck split normals and triangulation only after the shape reads correctly.
8. **Prove it in the engine.** Export the single corner plus adjacent original parts to the preview prefab. Compare at normal chase distance and close inspection. Keep the remaining body untouched until the corner passes.

- [ ] The rectangular return disappears in profile and rear three-quarter views.
- [ ] The highlight broadens over the flare, bends around the corner and only breaks at intentional seams.
- [ ] The wheel clears the lip through travel. No light leaks around the lamp or bumper.
- [ ] The same improvement survives the Unity import with neutral grey paint.

## 04 / Rebuild the rest of the shell

**Use one master surface across adjoining painted panels.** Shape the car closed. Split off independent parts after their boundaries agree. Keep separate hinges and inner flanges. Apply support loops selectively around folds. Uniform subdivision will soften the intended body lines and preserve underlying box intersections.

| Zone | Modeling sequence | Failure to look for |
|---|---|---|
| Rear deck and boot | Crown the deck gently, curl the trailing edge into the rear face, add jamb and latch recess, then form a shallow plate pocket with mounting screws and plate lights. | Huge flat rear face, bright cracks when the boot opens. |
| Wing | Loft an airfoil from rounded leading edge to thin trailing edge. Taper the uprights, form feet with rubber pads and blend end caps. Keep the blade pivot independent. | Slab profile, floating feet or blade crossing caps at full angle. |
| Doors and sills | Carry the upper shoulder through the door, add a shallow convex middle and tuck the lower skin inward. Recess the handle, add a finger pocket and model the sill end returns. | A continuous flat wall, handles stuck on top, doubled seams. |
| Roof and pillars | Build the center crown and side rails first. Match windscreen and rear screen boundaries to them. Give the A-pillar a rounded leading edge. Taper the C-pillar into the shoulder. | A sharp bend where the roof meets the rear screen, oversized tubular rails. |
| Mirrors | Loft a tapered shell from mirror perimeter to rounded nose. Recess mirror glass, add black lip, articulating stalk and triangular door mount. | Rectangular blocks at the sides of the car. |
| Underbody | Close the wheel wells, add visible liners, a front undertray and dark sill backs. Roll the exhaust tips into inner walls with a shadowed bore. | Road visible through arches or brightly capped exhaust pipes. |

- [ ] Side view reads correctly in a flat silhouette with all detail materials hidden.
- [ ] Panel returns and hinge cavities are visible with inspection mode open.
- [ ] Rear bumper and boot remain readable with spoiler hidden and lamps off.

## 05 / Fit the front end around the optics

![Original front bumper with separate rectangular intake plates and projecting markers](AuditNose.jpg)

1. Trace the continuous hood-to-fender line and establish the top of the headlights. Shape the hood with a subtle longitudinal crown and restrained edge ridges. Roll its leading lip inward. Build a dark channel under it that stays on the fixed body when the hood opens.
2. Define a shared perimeter for the housing, fender and bumper. Duplicate this loop for the weather seal. Check the outermost projector against the wing from above, straight ahead and at a grazing angle. Keep the study's orange marker inside the cover.
3. Build the bumper as a wrapping skin. Cut the center intake and both side openings into it. Form radiused lips and inward tunnels. As an initial scale test, set the intercooler face 40–70 mm behind the leading edge, then check real reference depth and collision with the shell.
4. Place a dark backing behind fins and duct walls. Keep enough real edge depth for parallax. Bake the dense core to a normal and occlusion map for race view. Form the grille surround and a separate recessed mesh. Do not leave a bright road visible through it.
5. Fit indicators and vents into molded openings. Add subtle lip thickness, mounting recesses and end transitions to the splitter. Check the corner nearest the wheel for a flush bumper split and sufficient steering clearance.

- [ ] No hood lip, wing or orange plastic crosses a projector from either side.
- [ ] The bumper reads as one molded part. Ducts show parallax when the camera moves.
- [ ] Looking up from bumper height reveals closed housings and real undertray edges.

## 06 / Make glass read as glass

**Original workshop lamp**

![Three original flat lamps](OpticsBefore.png)

**Design study under the same studio lights**

![Clear outer shield over recessed optics](OpticsAfter.png)

The long white streak is a studio reflection. Never paint that stripe into the lens texture. In the study, check the uneven upper joint and the opening beneath the lamp before export. Blender transmission is a visual reference for a cheaper real-time construction.

### Front lamp construction, outside to inside

| Layer | Build | Unity race treatment |
|---|---|---|
| Cover | Compound curvature with a shallow forward bow. About 2–3 mm wall thickness for the close-up study. | One outward-facing transparent surface. Keep specular visible as opacity falls. Omit the inner wall if it causes duplicate highlights. |
| Perimeter | Narrow black gasket, stepped edge, restrained polished rim and a fully closed inner bucket. | Opaque trim writes depth before the cover. Check for cracks and double faces. |
| Projector | Convex cap, metal retaining ring and bowl that deepens toward a small source. Separate the three caps from the outer cover. | Use opaque reflective inner caps with a baked radial depth gradient at racing distance. Reserve additional transparent caps for a proven close-up need. |
| Marker | Ribbed amber prism over a dark reflector. | Bake repeated ribs into a tangent-space normal map. Keep the amber color and housing separate from the white emitter. |
| Source | Put light only at the optical center. Keep the two road spotlights independent. | Drive HDR emission on a small region. Test front halo quads disabled, then reintroduce a faint controlled halo only if necessary. |

**Shader starting point.** Preview URP transparent premultiplied blending, depth writes off, backface culling, smoothness 0.94–0.98 and low frontal tint. If a custom shader is needed, use a dielectric reflection starting near 4% when viewed straight on and rising at grazing angles. One approximation is F = 0.04 + 0.96 × (1 − saturate(N·V))⁵. Apply it once. Avoid duplicating a built-in Fresnel response. Keep refraction off for the first pass. If a distant lamp turns grey, check the reflection source, sorting order and cover alpha separately.

### Rear lamps

Fit a dark mounting cup behind each circle, add a stepped chrome reflector, a textured red lens and a thin clear highlight on its convex face. Retain independent inner and outer diameters. Bake fine optical ridges into the red lens. Shape an inner emitting region with a radial mask so the bright area has detail. Recess the amber and reverse bars under separate clear covers. Keep the badge and lower reflectors passive.

| State | Visible requirement |
|---|---|
| Off in preview | Dark red lenses still show depth and pick up the strip light. |
| Night running | Four distinct circles, darker centers and readable rim edges. Stop bar dark. |
| Brake or handbrake | Brighter cores and spoiler strip. No single merged red patch. Preserve the outer lens reflection. |
| Reverse | White segments light independently. Confirm combined reverse and braking on the preview rig. |
| AI and distance | Distinct running and braking signals even without rival spotlights. No orphaned floating halos. |

- [ ] A reflected stripe travels across all three optics while the projector highlights move independently.
- [ ] The housing looks complete with emission and bloom disabled.
- [ ] Both sides stay visible without sorting pops during an orbit and the four tail lamps remain distinct in chase view.

## 07 / Paint, glass and cabin

### Paint under real lighting

1. Start with smooth grey, then glossy black. Use a neutral cubemap or a baked studio probe with bright and dark bands in the isolated preview. Exclude the car from its own capture. If the panel looks wavy here, return to the cage.
2. Restore midnight purple on Complex Lit. Sweep base smoothness around 0.62–0.78 with a separate coat around 0.90–0.96. Use the existing 0.4 metallic value as one comparison. Test a lower value on solid colors. Keep the coat mostly neutral and avoid coloring every highlight purple.
3. Compare body emission at zero against the current garage factor of 0.058 and the rival factor of 0.18. Remove artificial fill as lighting supports it. Keep the dark side legible through reflected sky and broad fill. Align player and rival treatment.
4. Add a very weak high-frequency finish normal on a second UV scale. Inspect at one meter, then in motion. If stationary flakes become dancing pixels, reduce contrast or fade the detail earlier. Do not use painted-in reflections, large glitter dots or deep scratches to hide bad surfaces.
5. Check all six garage colors. White reveals clipping. Graphite exposes a weak environment. Silver reveals poor normal continuity. Purple, cobalt and scarlet expose hue shifts.

### Glazing and the cabin behind it

Model the cabin before lowering tint. A visible empty void will make the car look hollow. Start with a dashboard brow, instrument hood, steering wheel rim and spokes, seat backs with head restraints, inner door cards, parcel shelf and matte headliner. Finish only the areas visible from gameplay and inspection cameras first.

Derive curved screen meshes from their frames, add a black ceramic border and a thin seal. Place wipers against the windscreen. Separate the front, side and rear glass so their tint and sorting can be tuned independently. Start with a lighter windscreen and slightly darker rear glass. Put defroster lines in a mipmapped texture. Keep interior plastics broad and matte so the road remains readable in bonnet view.

| Test | Expected result |
|---|---|
| Head-on, bright sky | Seat silhouettes are visible behind a restrained sky reflection. |
| Grazing orbit | Reflection strengthens toward the edge and follows the curved glass. |
| Open doors | Side glass moves with each door. The frame has thickness and inner trim. |
| Night under a bridge | Glass darkens gradually. The cabin stays dim and the body does not glow uniformly. |

- [ ] A bright streak reveals a continuous shoulder from front wing to rear quarter.
- [ ] All six finishes keep highlight detail and react to changing light.
- [ ] No opaque blue slabs, doubled reflections or glass disappearing through other panes.

## 08 / Wheels, contact and surface detail

1. Use the existing hub and tyre dimensions. Shape a real rim barrel, outer lip, tapered spokes with curved transitions, a recessed center, lug seats and a small valve. Retain the five-spoke identity unless a different wheel is approved.
2. Bake tread blocks, fine sipes, rim protector, sidewall texture and lettering from a detailed source. Use directional UVs around the tyre. Replace the temporary ink arcs only after the baked marks remain visible during slow rotation.
3. Treat the rotor face as machined metal with concentric wear. Keep the hat, edge and caliper distinct. The existing 24 vent discs per wheel can become a baked mask. Keep the bright caliper attached to the steering hub while the rotor and rim spin.
4. Check wheel axes, forward direction, reverse, rear-wheel lock and airborne spin. At speed, compare motion vectors against a speed-blended radial wheel texture. Use a fallback only if the spokes visibly strobe. Do not blur stationary calipers.
5. Add a subtle grounded contact treatment only if shadows fail in the preview. Use actual ground hits, fade with suspension droop and remove the contact darkening during jumps. Check banked roads so a projected shadow never floats beside the tyre.

### Texture allocation for the first PC preview

| Set | Starting allocation | Purpose |
|---|---|---|
| Painted panels | One 2048² mask/normal set plus shared tiled micro detail | Panel-edge shading, recesses and finish breakup. Base color remains adjustable. |
| Trim and cabin | One 2048² atlas, reduction candidate at 1024² | Seals, plastics, grille, seat cloth and cabin trim. |
| Wheel | One shared 2048² set across four wheels | Tread, lettering, rotor wear, barrel and center. |
| Optics | One 1024² or 2048² atlas depending on close-up coverage | Rib normals, radial masks, rear lens patterns and independent light regions. |
| Small lettering | One 512²–1024² decal sheet | Plate, emblem faces and small graphics. Keep relief where the silhouette benefits. |

Unwrap the visible panels deliberately. The generator's planar UVs are a poor fit for continuous graphics over corners. Straighten long seals, isolate mirrored text, match texel density and leave padded borders. Use sRGB for color and linear sampling for data masks. Import normal maps as normals. Document channel assignments next to the shader. If the shader expects smoothness, invert roughness once. Validate mips on a moving car before increasing texture size.

- [ ] Sidewalls roll with the rim. The caliper stays fixed relative to the steering hub.
- [ ] Lettering does not mirror, shimmer or vanish too early.
- [ ] Contact shadows behave over banks, crests, landings and resets.

## 09 / Integrate the model into the existing game

**Proposed deliverables.** Keep a high-detail Blender master, an export-only collection, a new FBX with a distinct asset path, a preview prefab and a visual binding component. Keep the original car recoverable. The map and route remain independent of this work.

### Blender export checklist

1. Duplicate the approved surfaces to the game collection. Apply only the modifiers needed for the chosen detail tier. Clear duplicate faces and accidental overlaps. Check face orientation after mirroring. Avoid negative scales on exported wheel or lamp pivots.
2. Lock production triangulation before the final normal bake. Keep the same tangent basis and UV seams on the baked target and imported mesh. Use separate cages for nearby parts so the hood does not bake onto the lens.
3. Export selected meshes and required empties only. Match the existing FBX axis convention of −Z forward and Y up. Exclude lights, cameras, reference objects and studio floor. Confirm scale in Unity against the 2.72 m wheelbase before changing a single script.
4. Import as a new asset under a separate preview folder. Compare imported normals and tangents with Blender using the same moving light. Recheck normal-map orientation if highlights invert. Leave mesh compression off until there is an approved baseline.
5. Build a visual prefab under the existing rig. Keep the simulation car root, colliders and race behavior. Bind the wheels and movable panels explicitly. Disable the old renderers in the preview only. Check for duplicate lamp, tyre and glass surfaces.

### File-by-file changes when implementing

Paths below are relative to Assets/Racing/R33. These are proposed edits.

| File | Integration work | Regression check |
|---|---|---|
| R33.prefab and player instance | Wire the new visual hierarchy to existing mounts. Confirm whether the scene car is an independent object before switching the rival prefab. | Player and all three opponents show the correct version without duplicate meshes. |
| R33Drive.cs | Preserve the current hubs, spins, steering, interpolation and suspension. Pass a serialized visual reference set to the cosmetic helpers. | Same wheelbase, contact, acceleration, brake and reset behavior. |
| R33Lamps.cs | Replace front material identity and name-prefix assumptions with groups for covers, cups, emitters, running rings, brake cores, stop bar and reverse. Leave covers reflective at every state. | Lamps toggle independently. No badge emission or broken rivals. |
| Resources/R33LensScatter.shader | Tune front and rear intensity against the lit glass in motion. Fade at oblique angles or remove unnecessary quads. | No blue cloud, red disc floating behind the car or glow visible through bodywork. |
| R33Garage.cs | Replace fragile name lookups with references. Preserve existing finish selection and saved values. Control body and rim colors separately from trim, glass and gaskets. | All six colors work after a scene reload. Opening the door leaves its glass attached. |
| R33Pack.cs | Bind rival paint to the same painted renderer group. Keep rival road lights disabled if required for cost. Retain emissive lens states. | Changing one finish leaves all other cars unchanged. |
| R33Sidewalls.cs | Replace generated temporary arcs with baked marks when the texture is approved. | No doubled tyre ink or flickering decals. |
| R33Effects.cs | Recheck the exhaust anchor and both tip offsets once the rear skin is fitted. | Boost and exhaust effects start at the tips, never inside the bumper. |
| Editor/R33Finish.cs and Editor/R33Setup.cs | Keep new material roles and settings reproducible. Split any visual import utility from full scene creation. Avoid running the current Build method on the live map because it saves a scene and writes a prefab. | A clean import retains clear coat, glass, emission and all required references. |
| R33Race.cs | Keep the current chase, far chase and bonnet camera behavior during comparisons. | Framing is consistent and no body or glass clips into view. |

**Suggested binding layout.** One component on the visual prefab can expose the following references. Each group is assigned once in the editor. Make missing required parts a validation error before entering a race.

~~~text
R33VisualBindings
  bodyPaint[], rimPaint[], glazing[], mirrorGlass[]
  hood, boot, leftDoor, rightDoor, spoiler, blade
  frontCovers[], frontEmitters[], frontReflectors[]
  rearCovers[], runningRings[], brakeCores[], stopStrip[], reverseEmitters[]
  wheelHubs[4], wheelSpins[4], fixedCalipers[4]
  exhaustTips[2], lowBeams[2], visualDetailGroups[]
~~~

- [ ] All required references resolve on both the player and rival prefab.
- [ ] Switching body color leaves glass, lamps, tyres and badges unchanged.
- [ ] Reimport, domain reload and standalone build preserve materials and animation.
- [ ] Restoring the original visuals requires no map or physics rollback.

## 10 / Keep detail where the player sees it

The camera spends most of a race behind the player. Protect the rear silhouette, wing, lamp rings, tyre contact and roofline before spending extra geometry on parts hidden from that view. Use the baseline measurements to choose final budgets.

| Tier | Initial triangle envelope per car | Keep | Simplify |
|---|---|---|---|
| Inspection | 200–300k | Full silhouettes, hinges, inner returns, close optics, wheels and cabin | Hidden hardware and repeated micro details |
| Player race | 90–150k | Main body curvature, wing, wheels, lamp depth and glass highlights | Dense projector internals, cabin switches, lettering and grille core |
| Mid-distance rival | 30–60k | Wheel openings, glass shape, major spoiler edges and four lamps | Interior, tread, ducts and brake detail |
| Distant rival | 8–18k | Roof, shoulder, wheels and readable brake cues | Opaque glass proxy, simplified wheel faces and baked lamp texture |

These are trial envelopes, not measured limits. Compare the same car at progressively smaller screen sizes. Use screen coverage to choose transitions. Freeze both levels at the same camera position and toggle them. Protect the silhouette and lamp spacing. If a reflection suddenly jumps, align normals across the levels. Keep inspection detail during hinge animations.

**Reduce renderer overhead.** Combine fixed opaque surfaces that share a material within each moving assembly. Do not merge doors into the shell, wheels into the body or glass into opaque paint. Share wheel meshes, texture sets and trim materials between cars. Measure actual batches, transparent overdraw, memory and CPU cost before and after each merge.

**Anti-aliasing test.** In the isolated PC preview, compare the current image against a spatial anti-aliasing option and a supported temporal option at the same resolution. Review a 10-second motion clip. Look for edge crawl on the spoiler, trails on the spokes, doubled taillights and lost grille detail. A stair-step along a straight line may improve with sampling. A flat segment in the outline of a curved arch still needs modeling.

**Reflections while the map changes.** Start with a fixed studio probe and two contrasting environments in the preview. Then test the existing course without editing it. Later, coordinate probes with the map owner for tunnels and lit straights. Only trial a moving capture if baked reflections demonstrably fail. Exclude the player car, limit capture distance and measure the cost before rollout.

- [ ] Detail transitions keep the roof, arches, spoiler and tail lamps stable.
- [ ] No sharp frame-time spikes when three rivals enter view.
- [ ] The higher-quality option wins in motion at a measured cost on the target hardware.

## 11 / Acceptance run and release

### Fixed comparison shots

| Shot | Setup | Reject if |
|---|---|---|
| A | Side profile, wheel-center height, neutral grey | Body returns look attached, wheel openings are faceted, roof has abrupt kinks. |
| B | Rear three-quarter, moving strip light | Shoulder pinches, wing floats or lamps appear glued on. |
| C | Front three-quarter, low camera, lamps off | Intake faces are flat, the lamp has no clear cover or panels intersect. |
| D | Macro lamp orbit, off then on | Glow hides the reflector, the cover disappears or marker ribs flicker. |
| E | Neutral daylight, all six paints | Black becomes featureless, white clips or the vehicle appears self-lit. |
| F | Normal chase, braking at night | Four lamps merge, badge lights up or the road wash obscures the car. |
| G | Far chase, three opponents | Rival colors leak, brake cues disappear or detail levels visibly pop. |
| H | Bonnet camera, bridge or shadow transition | Camera enters the hood, reflections jump or glare obscures the road. |
| I | Garage, hinges open, extreme wheel tuning | Interior is hollow, floating trim appears or tyres cross fenders. |
| J | Steering, handbrake, reversing, jump, landing and reset | Calipers spin, wheel marks slide, lights lag or shadows detach. |

### Measurement sheet

Use a standalone build on the same hardware, resolution, quality and route for both cars. Warm up first, then record at least three comparable 60-second runs for solo and rival configurations. Keep graphics settings constant for the geometry comparison. Test anti-aliasing separately. Use a 16.67 ms whole-frame target only if choosing 60 fps. CPU and GPU can overlap, so inspect their timings separately.

| Record | Original solo | New solo | Original + 3 | New + 3 |
|---|---|---|---|---|
| Device, build, resolution, preset | — | — | — | — |
| Frame time median / 95th percentile, ms | — | — | — | — |
| Main thread / render thread, ms | — | — | — | — |
| GPU median / 95th percentile, ms | — | — | — | — |
| Batches / visible triangles | — | — | — | — |
| Mesh and texture memory | — | — | — | — |
| Worst visual issue and shot ID | — | — | — | — |

### Delivery order

1. **Reference and baseline.** Save the original shots, measurements and prefab bindings.
2. **One approved corner.** Build and compare the quarter, arch, bumper and outer lamp in Unity. Stop here to correct proportions or shading if the section fails.
3. **Complete the shell.** Match the approved corner across both sides, the nose, roof and rear. Approve clay, black and purple before texture detail.
4. **Optics and cabin.** Fit the existing lamp study to the final hood and fender. Validate the glass with the lights off first. Complete the cabin and glazing.
5. **Mechanical detail.** Finish rims, tyres, brakes, underbody, grille, badges and material bakes.
6. **Rig integration.** Validate doors, wheels, all lamp states, tuning and rivals in the isolated prefab.
7. **Optimization and release.** Tune levels of detail, compare motion clips and run the measurement sheet. Switch visual references only after the checks pass. Keep a rollback prefab.

- [ ] All ten comparison shots are reviewed at gameplay resolution.
- [ ] A clean standalone build has no missing shaders, broken references or new car errors.
- [ ] Frame-time and memory results are recorded for the intended device.
- [ ] The original map, input, physics and saved tuning still work.

## Project references

- [Editable Blender headlamp study](R33_OpticsStudy.blend) and [study script](optics.py)
- [Original headlight render](OpticsBefore.png) and [revised study](OpticsAfter.png)
- [Current in-game front](checkCar1.png), [rear](checkCar-1.png), [braking](braking-1.png) and [wheel](side1.png)
- [Original Unity model](../../Assets/Racing/R33/BCNR33.fbx) and [car prefab](../../Assets/Racing/R33/R33.prefab)
- [Vehicle script](../../Assets/Racing/R33/R33Drive.cs), [lamp script](../../Assets/Racing/R33/R33Lamps.cs), [garage](../../Assets/Racing/R33/R33Garage.cs) and [rivals](../../Assets/Racing/R33/R33Pack.cs)
- Original workshop files on this machine are C:/Users/Shres/Projects/R33Workshop/BCNR33.blend and C:/Users/Shres/Projects/R33Workshop/build.py.
