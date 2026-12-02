# Terrain layer textures (camp ground pass)

Textures of the `TL_Camp_*` terrain layers (`spec-area-1-camp-ground-pass`). Layer order and use:
`Editor/World/CLAUDE.md` → Camp ground.

## Sources and licences

| Files | Source | Licence |
|-------|--------|---------|
| `T_TroddenEarth_*` | Poly Haven, *Brown Mud 02* (`brown_mud_02`), Rob Tuytel, 2K | CC0 |
| `T_WetMud_*` | Poly Haven, *Brown Mud 03* (`brown_mud_03`), 2K | CC0 |
| `T_StonyMud_*` | Poly Haven, *Rocks Ground 08* (`rocks_ground_08`), 2K | CC0 |
| `T_CampGrass_Mask`, `T_CampMud_Mask`, `T_CampRoad_Mask`, `T_CampCobble_Mask` | Made from the Hivemind MedievalFantasyVillage `T_*_RMA` maps (licence of that pack) | Hivemind pack |

Base colour is the `_diff_2k.jpg`, normal the OpenGL `_nor_gl_2k.png`.

## Mask maps

URP Terrain Lit reads a mask map as **R metallic, G occlusion, B height, A smoothness**.

- Poly Haven: from `_arm` (R occlusion, G roughness, B metal) and `_disp`: R = arm.B, G = arm.R, B = disp, A = 1 − arm.G.
- Hivemind `T_*_RMA` (R roughness, G metal (0), B occlusion): R = 0, G = B, B = 0.5, A = 1 − R, downsized to 2048.
  Read as they were, their roughness became metallic and their alpha (1) a smoothness of 0.61 on Mud: the frosty sheen.

Masks import with sRGB off, alpha from input. Each layer limits smoothness through `maskMapRemapMax.w`
(wet mud 0.25–0.6, the rest 0.12–0.35) and darkens the new layers through `diffuseRemapMax`
(trodden 0.68, wet 0.55, stony 0.8) so they read against the packed earth.
