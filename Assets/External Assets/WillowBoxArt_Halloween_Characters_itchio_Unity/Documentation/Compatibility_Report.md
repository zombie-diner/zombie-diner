# Engine compatibility and limitations

Tests cover the five unrigged T-pose and five rigged static FBXs per engine. The fifteen existing animation FBXs were not imported into these engine tests. No engine animation playback is certified.

## Per-character results

| Character | Unity 6000.3.10f1 | Unreal 5.6.1 | Godot 4.7.2 | Roblox Studio 0.744.0.7441077 |
|---|---|---|---|---|
| Monster Plant | PASS_WITH_WEIGHT_PRECISION_WARNING | PASS_WITH_WARNINGS | PASS_WITH_PRECISION_WARNINGS | PASS_FUNCTIONAL_WITH_PORTABILITY_WARNING |
| Mummy | PASS_WITH_WEIGHT_PRECISION_WARNING | PASS_WITH_WARNINGS | PASS_WITH_PRECISION_WARNINGS | PASS_FUNCTIONAL_WITH_PORTABILITY_WARNING |
| Skeleton | PASS_WITH_WEIGHT_PRECISION_WARNING | PASS_WITH_WARNINGS | PASS_WITH_PRECISION_WARNINGS | PASS_FUNCTIONAL_WITH_PORTABILITY_WARNING |
| Witch | PASS_WITH_WEIGHT_PRECISION_WARNING | PASS_WITH_WARNINGS | PASS_WITH_PRECISION_WARNINGS | PASS_FUNCTIONAL_WITH_PORTABILITY_WARNING |
| Zombie | PASS | PASS_WITH_WARNINGS | PASS_WITH_PRECISION_WARNINGS | PASS_FUNCTIONAL_WITH_PORTABILITY_WARNING |

## Unity

Unity Generic 6000.3.10f1 imported the five T-pose and rigged pairs and passed hierarchy, materials/atlas, scale/orientation, neutral pose, no-clips, body deformation, independent digit deformation, and restoration checks. Rigged UV corner values matched exactly; geometry and normals were within floating-point tolerances. The genuine package is `Unity/WBA_Halloween_Characters.unitypackage` (SHA-256 `3a6a764540800e6eab191bf7af423d58716d31f11a6a61b82d1b81c1f69d28ea`, 9,461,596 bytes). It was exported from an explicit whitelist and imported into a fresh project; ten prefabs passed functional checks. It contains ten FBXs, ten prefabs, ten materials, two PNGs, and two text files, with no animation FBXs/clips/controllers, scripts, native scenes or validation evidence.

Four characters (Monster Plant, Mummy, Skeleton, Witch) have small source influences below 0.001 dropped and remaining weights renormalized; their maximum absolute weight deltas are 0.000984903457, 0.000974346924, 0.000987949657, and 0.000821199251. Zombie’s maximum is 8.84e-8. The copied serialized importer setting remains `minBoneWeight: 0`, while Unity 6000.3.10f1’s getter reports an effective 0.001. Source FBX weights remain unchanged; exact destination-weight preservation is not claimed for those four.

## Unreal

Unreal 5.6.1 used legacy FBX import with Convert Scene, Convert Scene Unit, and Force Front X Axis enabled (+X forward, +Z up, centimeters). Functional body and independent digit motion, neutral restoration, hierarchy, materials and numeric source correspondence passed for all five. PASS_WITH_WARNINGS records unweighted terminal joints that may be absent from the bind pose but remain in hierarchy, and GeometryScript unused source-model vertices. These terminal joints are unweighted. Numeric comparisons cover imported SOURCE_MODEL data; GPU/render-LOD precision and rendered shading are not certified.

## Godot

Godot 4.7.2 imported all ten static FBXs using the `ufbx` importer (root scale 1, named skins, animation import enabled, compression/LOD/shadow mesh generation disabled). All five pairs passed hierarchy, valid weights, atlas/material, scale/orientation, neutral restoration, no-clips, body and independent digit deformation checks. Source correspondence found zero unmatched vertices; UV values after V flip were within 2.98e-8, weight deltas about 1.53e-5, and normal-angle deltas up to 0.0135 degrees. Position delta was at most 0.010575 cm (Witch). These are engine representation precision differences, not source edits. A nonfatal texture reimport `get_multiple_md5` null-path warning occurred; all ten imports completed and functional tests passed. GPU/render-LOD, final shading/render appearance, and animation playback are not certified.

## Roblox

Roblox Studio 0.744.0.7441077 imported both variants for all five characters. Bone names/parents matched; unrigged imports had zero bones. Visual body and independent digit deformation, neutral restoration, scale and atlas appearance passed. Numeric imported weights and per-corner UV correspondence were not measured. `Roblox/Project/WBA_Halloween_Characters.rbxlx` reopened in a fresh Studio process on the test machine with all ten textured neutral models visible. The project has no scripts, clips, controllers or validation nodes. Mesh and texture content are external `rbxassetid://` references, not embedded. The referenced meshes and atlas are private assets owned by the WillowBoxArt Roblox account (checked 2026-10-21), so the project shows missing meshes on any other account. Other users should import the supplied FBXs and atlas instead (see `Roblox/Project/README.md`). No public experience was published. Post-reopen pose retesting was not run.

## Scope limits and character notes

These checks cover static model import and tested deformation only; GPU/render-LOD behavior, rendered appearance except stated visual checks, other software versions and game integration are not certified. The existing fifteen 24 fps clips remain for Zombie, Skeleton, Mummy, and Monster Plant. Witch remains a neutral rig with no timed clips; previously documented hand, knee and hair stress limits are unchanged. No new Witch animations or corrections were made.

Per-character measurements and exact reports are kept in the WillowBoxArt internal QA archive and are not part of this download.
