# Wilds textures

| Files | Source | Licence |
|-------|--------|---------|
| `T_StreamBed_BaseColor.jpg`, `T_StreamBed_Normal.png`, `T_StreamBed_Mask.png` | Poly Haven, *Ganges River Pebbles* (`ganges_river_pebbles`, 2K), downloaded 2026-12-10 | CC0 |
| `T_Wilds_BeechAutumn_D.png`, `T_Wilds_BeechBare_D.png`, `T_Wilds_BeechOld_D.png`, `T_Wilds_LeafLitter_D.png` | Made by `Source~/make_wood_textures.py` from the Hivemind beech atlas | Derived from a Unity Asset Store pack: keep with the project, never share on its own |
| `T_Wilds_Straw_D.png`, `T_Wilds_FernBrown_D.png` | Same script, from the Hivemind wild grass and eagle fern atlases | Same |
| `T_Wilds_Moss_D.png`, `T_Wilds_TrunkMoss_D.png`, `T_Wilds_TrunkMoss_N.png` | Same script, generated noise | Ours |
| `T_Wilds_CutWood_D.png`, `T_Wilds_Needles_D.png`, `T_Wilds_Smoke.png` | Made by `Source~/make_felling_textures.py`, generated | Ours |
| `T_Wilds_CalfHide_D.png`, `T_Wilds_CalfHide_N.png` | Baked by `models/wolf meadow/Source~/build_meadow_calf.py` from a Tripo HD v3.5 model (2026-12-22) of our own reference image | Generated for this project |

`T_StreamBed_Mask.png` packs the source maps: R ambient occlusion, G roughness, B height (sRGB off). Used by
`Materials/M_Stream_Bed.mat` on `Game/StreamBed`, the pebble strip draped along the wilds stream.
