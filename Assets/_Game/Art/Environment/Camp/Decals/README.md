# Camp ground decals — textures and materials

Built by `Tools/World/Build Camp Decal Textures` (`Editor/World/CampDecalTextures.cs`, spec-area-1-camp-ground-decals);
placed by `Tools/World/Place Area 1 Camp Decals` as draped meshes (`Editor/World/CLAUDE.md` → Camp decals).

| Files | Drawn from | Licence |
|-------|------------|---------|
| `T_Decal_Ruts_*`, `T_Decal_Puddle_*` | seeded noise shapes over `Art/TerrainLayers/Textures/T_WetMud_*` (Poly Haven, *Brown Mud 03*) | CC0 |
| `T_Decal_Prints_*`, `T_Decal_Ash_*` | seeded noise shapes over `Art/TerrainLayers/Textures/T_TroddenEarth_*` (Poly Haven, *Brown Mud 02*, Rob Tuytel) | CC0 |

- **Maps:** `_BaseColor` (sRGB, alpha = how much of the decal shows), `_Normal`, `_Mask` (linear: R metallic 0,
  G occlusion, A smoothness; the Lit forward pass reads it in both the metallic and the occlusion slot).
- **Strips** (ruts, prints) tile along V and clamp across; puddle and ash clamp both ways.
- **Materials** `M_Decal_*`: shader `Game/GroundMark` (`Assets/_Game/Shaders/GroundMark.shader`, generated from
  URP Lit by `Tools/Shaders/make_ground_mark.py`): Lit's forward pass only, with fixed alpha blend (no premultiply),
  no depth write and no shadow, depth or depth-normals pass. Queue 1950 + draw order (ruts, prints, ash, puddle):
  right after the terrain (1900) and before every other opaque, so anything lying on the ground and the grass draw
  over the marks. The tool makes a material only when it is missing and never touches an existing one (one on another shader gets a
  warning: delete it, rebuild, then place the decals again); it rewrites the textures every time (same seed, same
  files).
