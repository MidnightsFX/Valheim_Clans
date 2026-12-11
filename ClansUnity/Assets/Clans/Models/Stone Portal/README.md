# Stone Portal

A freestanding Norse gateway: two tall rough-hewn grey standing stones carved with vertical rune bands, joined at the top by one heavy flat lintel stone that overhangs both sides, standing on a low round platform of fitted flagstones with two shallow steps up to it; the opening between the stones is empty open air, about twice as tall as it is wide and wide enough for two people side by side; each standing stone is about a quarter as wide as the opening; a carved raven head juts from the middle of the lintel, and a few small rocks and moss patches sit at the stones' feet.. valheim style, building, 4.5 m tall.

| Variant | Unity / Unreal | Godot / glTF |
|---------|----------------|--------------|
| dark | `StonePortal.fbx` | `StonePortal.glb` |

- **LODs**: `_LOD0` 7869 triangles, `_LOD1` 3885 triangles, `_LOD2` 1965 triangles. Unity builds an LOD Group from the `_LOD0`.. names when the FBX imports.
  The GLB holds LOD0 only.
- **Collider**: `_Collider` (96 triangles), a convex hull for a mesh collider; turn its renderer off. Unreal expects the name `UCX_<mesh>` if you want it picked up automatically.
- **Material**: one per variant (`M_StonePortal`), each with its own base colour (`Textures/StonePortal_BaseColor.png`, ...) and the shared normal map `Textures/StonePortal_Normal.png` (tangent space, OpenGL +Y, as Unity and Godot read it). 2048 px, bilinear filtering with mipmaps, smoothness 0.15, not metallic. LOD0 to LOD2 share the texture.
- **Source**: `StonePortal.blend` keeps each variant's material.

Usable in: noncommercial, commercial, mods, packs. Made with AI models; raw AI output may not be protected by copyright.

AI disclosure: 3D model generated with AI (TRELLIS.2 from a Z-Image Turbo concept), reduced and painted by AssetForge scripts in Blender, with human review at each stage.

Made by AssetForge from workspace `stone-portal`; see `asset.json` and `NOTICES.txt`.
