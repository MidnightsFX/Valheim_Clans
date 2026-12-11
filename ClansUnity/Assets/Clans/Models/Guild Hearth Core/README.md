# Guild Hearth Core

A Norse guild hall hearth: a wide round fire pit ringed by a thick raised rim of fitted grey stones, knee high, with a heap of split logs in its centre; at the back of the ring rises a carved standing stone about twice as tall as the rim is wide, with a round hollow near its top cradling a large faceted amber crystal the size of a head; three squat iron offering bowls on short legs sit evenly spaced on the rim, and a band of carved runes runs round the rim's outer face.. valheim style, static prop, 2.6 m tall.

| Variant | Unity / Unreal | Godot / glTF |
|---------|----------------|--------------|
| dark | `GuildHearthCore.fbx` | `GuildHearthCore.glb` |

- **LODs**: `_LOD0` 9955 triangles, `_LOD1` 4961 triangles, `_LOD2` 4049 triangles. Unity builds an LOD Group from the `_LOD0`.. names when the FBX imports.
  The GLB holds LOD0 only.
- **Collider**: `_Collider` (96 triangles), a convex hull for a mesh collider; turn its renderer off. Unreal expects the name `UCX_<mesh>` if you want it picked up automatically.
- **Material**: one per variant (`M_GuildHearthCore`), each with its own base colour (`Textures/GuildHearthCore_BaseColor.png`, ...) and the shared normal map `Textures/GuildHearthCore_Normal.png` (tangent space, OpenGL +Y, as Unity and Godot read it). 1024 px, bilinear filtering with mipmaps, smoothness 0.15, not metallic. LOD0 to LOD2 share the texture.
- **Source**: `GuildHearthCore.blend` keeps each variant's material.

Usable in: noncommercial, commercial, mods, packs. Made with AI models; raw AI output may not be protected by copyright.

AI disclosure: 3D model generated with AI (TRELLIS.2 from a Z-Image Turbo concept), reduced and painted by AssetForge scripts in Blender, with human review at each stage.

Made by AssetForge from workspace `guild-hearth-core`; see `asset.json` and `NOTICES.txt`.
