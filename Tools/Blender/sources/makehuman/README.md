# MakeHuman head (speech-ready base for NPC heads)

Source files of `Tools/Blender/make_talking_head.py` (spec-npc-talking-head-prototype). All **CC0**: free to use, change
and ship, no credit required.

| File | Origin |
|------|--------|
| `base.obj` | MakeHuman base mesh, from the MPFB repository (`makehumancommunity/mpfb2`, tag v2.0.18, `src/mpfb/data/3dobjs/`). Only its head, eyeballs, teeth and tongue are used |
| `targets/viseme_*.target` | MakeHuman asset pack *visemes02* by Mika Suominen |
| other `targets/*.target` | MakeHuman asset pack *faceunits01* (ARKit face units) by Mika Suominen |

Only the targets named in `configs/heads/tamtalking.json` are kept; the packs hold more (brows, pucker, jaw sideways…).
MPFB itself (the Blender add-on) is not needed or installed.
