# Finish Runestone

A Norse race finish marker: one tall upright flat runestone slab about three times as tall as it is wide, its face carved with a broad serpent band running round the edge and a large knotwork circle in the middle, set in a ring of small fist-sized stones; beside it a straight weathered wooden pole a little taller than the stone, topped by a small carved dragon head and flying a long swallow-tailed cloth pennant half as long as the pole; a round wooden shield with a painted cross leans against the stone's foot.. valheim style, static prop, 3.2 m tall.

| Variant | Unity / Unreal | Godot / glTF |
|---------|----------------|--------------|
| dark | `FinishRunestone.fbx` | `FinishRunestone.glb` |

- **LODs**: `_LOD0` 5944 triangles, `_LOD1` 2958 triangles. Unity builds an LOD Group from the `_LOD0`.. names when the FBX imports.
  The GLB holds LOD0 only.
- **Collider**: `_Collider` (96 triangles), a convex hull for a mesh collider; turn its renderer off. Unreal expects the name `UCX_<mesh>` if you want it picked up automatically.
- **Material**: one per variant (`M_FinishRunestone`), each with its own base colour (`Textures/FinishRunestone_BaseColor.png`, ...) and the shared normal map `Textures/FinishRunestone_Normal.png` (tangent space, OpenGL +Y, as Unity and Godot read it). 1024 px, bilinear filtering with mipmaps, smoothness 0.15, not metallic. LOD0 to LOD2 share the texture.
- **Source**: `FinishRunestone.blend` keeps each variant's material.

Usable in: noncommercial, commercial, mods, packs. Made with AI models; raw AI output may not be protected by copyright.

AI disclosure: 3D model generated with AI (TRELLIS.2 from a Z-Image Turbo concept), reduced and painted by AssetForge scripts in Blender, with human review at each stage.

Made by AssetForge from workspace `finish-runestone`; see `asset.json` and `NOTICES.txt`.
