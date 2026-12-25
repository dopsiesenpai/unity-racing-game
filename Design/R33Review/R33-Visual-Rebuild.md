# R33 visual rebuild for Midnight Ridge

## Current state and target

The editable study is R33_OpticsStudy.blend. OpticsBefore.png and OpticsAfter.png use the same Blender camera, lights and exposure with the lamps off. The white band is a reflected light source. The clear cover, bezels, curved projectors and amber prisms are a design study. No Unity prefab, gameplay script or map was changed in this pass. The study keeps the existing three-projector styling. Factory-correct optics would need a specific trim and year reference.

![Original](OpticsBefore.png)
![Study](OpticsAfter.png)

## Why the silhouette breaks

The workshop generator in C:/Users/Shres/Projects/R33Workshop/build.py builds each apron row from 13 positions and fills the corners with separate boxes. The fender overlaps an optic, and the lamp and bonnet leave visible voids. The original SweptHeadlamp surface uses Projector alongside the flat Bulb discs. R33Lamps also adds an additive quad in front. Tint.mat writes opaque depth. None of these surfaces has a clear outer skin through which to see the interior.

A Play Mode sample counted 377 active child mesh renderers and 212,264 triangles across first submeshes. This includes runtime effects. It is an inventory, not a draw-call count. The 33 - 95 plate text alone reports 8,572 imported vertices. RearApron reports 115. Allocate detail to the contours and reduce repeated geometry before raising the overall budget.

## 1. Freeze the gameplay contract

- Work on a duplicate visual asset and preview prefab. Keep BCNR33.fbx and its meta intact. Do not run R33Setup.Build against the live scene. It saves a scene and replaces prefab content.
- Keep the Rigidbody, colliders, mass center, R33Drive, R33Effects, R33Garage and R33Race camera targets unchanged. Preserve the 2.72 m wheelbase and 0.326 m simulation radius. Verify the imported hub centers at local Z ±1.36 m.
- Preserve Bodywork, Door_L, Door_R, Hood, Boot, Spoiler, Blade and Exhaust transforms and pivots. Retain the FR, FL, RR, RL hub and spin references in their existing serialized order. Keep calipers under hubs and rotating parts under spins.
- Record the current car in chase, far chase, bonnet and open-panel inspection. Use one isolated preview scene with neutral softboxes, a narrow moving light and a grazing light. Reuse the live track only for read-only visual comparisons.

## 2. Rebuild the silhouette in Blender

1. Align front, side, rear and three-quarter references of one chosen R33 variant using the wheel centers and roofline. Check proportions with a long lens. Do not erase the model's straight beltline or square shoulders.
2. Start at the rear quarters and rear bumper, which dominate chase view. Replace abrupt corner returns with continuous cross sections. Carry the arch flare through the sill, door and quarter. Rebuild the boot seam and the recess around the rear lamps.
3. Rebuild the nose around the new lamp perimeter. Close the visible gap under the housing and the uneven hood seam above it with a recessed dark liner and shaped bumper lip. Remove hidden intersections. Keep the bonnet movable.
4. Add support loops where the profile changes. Apply local bevels to catch highlights. Start with 2–4 mm on folded metal edges and 3–5 mm panel gaps, then compare with the references. Use subdivision selectively and maintain continuous normals across smooth surfaces. Keep sharp creases intentional. The study's simple apron subdivision is a preview only.
5. Sweep a long rectangular reflection across both flanks. Rework any abrupt jump across a continuous panel. Inspect silhouette against a bright background at wheel height and chase height. Check both sides with panels open.

## 3. Build the optical stack for Unity 6.7 URP

| Element | Game implementation | Acceptance check |
|---|---|---|
| Outer cover | One curved outward-facing surface per assembly. Start with a transparent premultiplied URP material, depth writes off, smoothness 0.94–0.98. Preserve specular reflection at low opacity. Use a Fresnel response around 4% at normal incidence. | Reflections move continuously across the three projectors. Internals remain visible head-on. |
| Internal optics | Use opaque curved projector caps with a baked depth gradient and probe reflection in race view. Keep the high-detail study for close inspection. Bake the marker ribs to normals at distance. | No transparent sorting flicker from either side. The orange marker has visible depth. |
| Reflectors and backing | Separate bright polished cups, darker rings, matte gasket and opaque black inner bucket. Correct mirrored normals before export. | No visible road or body through the cavity. |
| Emitter | Bind only the small source inside each projector to emission. Retain the two low-beam spotlights. Reduce or remove front Lens scatter quads after tuning the camera response. | Lamps still read as glass when off. A lit lamp retains an identifiable rim and illuminates the road. |
| Rear optics | Use a tinted cover over four separate ring and core emitters. Keep stop strip, reverse, badge and bumper reflector bindings independent. | Running, brake and reverse are distinguishable in chase view. Badges stay dark. |

Do not import Blender transmission settings as the Unity material. Use a local reflection probe or authored cubemap in the preview. Check the actual URP result before committing to custom shading. Reserve screen-space refraction for a measured close-up need.

## 4. Paint, cabin and details

- Retain Complex Lit clear coat. Reduce flat paint emission in R33Finish and R33Garage together as reflection coverage improves. Test all six finishes, especially white and graphite. Bake subtle orange peel and flake variation into mipmapped normal and roughness maps. Inspect for sparkle during motion.
- Replace opaque Tint with separate windscreen, side and rear glazing. Add window seals, edge frit and a dark interior shell. Check the dashboard, seat silhouettes and pillars through the windows from both sides. Test the bonnet camera for reflections blocking the road.
- Bake lettering, fine grille patterns and small fasteners where they occupy only a few pixels. Keep spoke and tyre silhouettes, rotor depth and fixed calipers. Preserve the rotating sidewall marks.

## 5. Make it fit the game

- Export only production meshes from the working copy. Exclude studio lights, cameras and the ground. Preserve scale, local axes, pivot origins, material slots and custom normals. Import under a new asset name. Wire explicit renderer groups for the cover, emitters and rear optics. The current name and shared-material tests cannot distinguish every new part.
- Combine fixed parts by material within each movable assembly. Keep independent doors, hood, wing, wheels and lamp controls. Reuse meshes and materials for the three AI cars. Verify R33Pack paint assignment and its light disabling.
- Start with three visual tiers. Inspection keeps curved optics. Normal chase uses a single cover and baked internals. Distant rivals use opaque proxies and emissive rings. Choose transition points from projected size and inspect for popping at speed.
- Profile the original and candidate at identical resolution and quality, solo and with three rivals. Record median and 95th percentile CPU and GPU frame times, batches, transparent overdraw and memory after warm-up. For a provisional 60 fps target the whole frame has 16.67 ms. Measure on the intended device before deciding the car budget.
- Validate garage open and close, wing angle, width and camber, every finish, forward and reverse, full steering, handbrake, suspension travel, reset, boost and all camera modes. Check a standalone player for shader stripping. Swap visual references only after the preview passes. Roll back by restoring the original visual references.

## Reproduce the study

Run optics.py in Blender 5.3 with the original workshop BCNR33.blend open in a separate background process. The script writes its own study and images alongside itself. It reuses OpticsBefore.png when present. The original blend remains untouched. The preview uses Blender Cycles and is not a real-time performance test.
