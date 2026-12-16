# Unity FBX set

This folder contains five T-pose FBXs and five rigged FBXs, each with adjacent Textures. It contains no animation FBXs and is not itself a Unity project. The genuine importable package is `WBA_Halloween_Characters.unitypackage` in this folder.

| Character | Result |
|---|---|
| MonsterPlant | PASS_WITH_WEIGHT_PRECISION_WARNING |
| Mummy | PASS_WITH_WEIGHT_PRECISION_WARNING |
| Skeleton | PASS_WITH_WEIGHT_PRECISION_WARNING |
| Witch | PASS_WITH_WEIGHT_PRECISION_WARNING |
| Zombie | PASS |

Unity 6000.3.10f1; Generic rig. Body/digit CPU BakeMesh tests and fresh package import passed for all five. Package SHA-256: `3a6a764540800e6eab191bf7af423d58716d31f11a6a61b82d1b81c1f69d28ea` (9,461,596 bytes). Animation import was enabled during FBX testing; no animation FBXs were included and zero clips were generated.

Tested settings: Generic / Create From This Model for rigged files; None / No Avatar for unrigged; Preserve Hierarchy; imported normals/tangents; mesh compression, welding and optimization off; Custom skin weights; 32 bones/vertex; serialized minimum bone weight 0. Unity's 6000.3.10f1 getter reports an effective 0.001, and four characters have tiny influences dropped and remaining weights renormalized. Source files remain unchanged. Source units are centimeters; Unity conversion yields meters, +Y up and +Z forward. See ../Documentation/Compatibility_Report.md.

The atlas is also embedded in every FBX here, so a model keeps its texture even without the adjacent Textures folder. For the raw FBXs, select the FBX and click Materials > Extract Textures; the .unitypackage needs no extra step.
