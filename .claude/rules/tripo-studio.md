---
paths:
  - "Assets/_Game/Art/Environment/**/*_CONCEPTS.md"
  - "Assets/_Game/Art/UI/Items/CLAUDE.md"
  - "Assets/_Game/Art/UI/Origins/CLAUDE.md"
  - "Tools/Blender/configs/heads/refs/PROMPTS.md"
---

# Tripo Studio — Image Generation (Claude in Chrome)

The current route for every generated image: site and area concept art, item icons, portraits, origin art.
Page: <https://studio.tripo3d.ai/fr/workspace/generate-image>, in the user's own Chrome (`mcp__claude-in-chrome__*`),
where they are signed in. The Tripo **MCP** is for 3D models: it has no prompt + image repaint, and Studio images are not
visible to it (`tripo_list_image_assets` stays empty). Never use the Unity MCP `generate_image` (OpenRouter).

Tripo MCP and four-legged models: its rig can name the tail as a leg (the ox), and it has one quadruped clip, a walk (10 credits). Export the rig
and look at its bones before paying for the clip, or rig in Blender (`Tools/Blender/make_ox.py`).

## Before generating

- List the images to make and the cost, and wait for the user's yes. Agree a cap on retries.
- **Read the cost on the generate button each time.** Nano Banana Pro has been free up to a monthly count shown on the
  page (100 in December 2026), but two origin paintings and the ox concept cost 20 credits each.
- Not signed in, or Chrome not connected: ask the user, don't switch to another tool.

## Steps

1. Pick **Nano Banana Pro**, the ratio (16:9 for concepts, 1:1 for icons and portraits, 3:4 for origins), one image.
2. Attach the input image(s) with `file_upload` on the page's file input. For a concept view: the capture first, the
   accepted look-setting artwork second. Remove the previous image's references (the cross on the thumbnail) first.
3. Fill the prompt with `form_input`. Typed key by key it must be on **one line**: a new line submits it.
4. Generate, wait, look at the result, then download it (it lands in `%USERPROFILE%/Downloads`).
5. **The download is a WebP named `.png`.** Unity imports it as nothing, without a console error. Check with `file` and
   re-save it as a real PNG before it goes under `Assets/`.

A 16:9 result is 1376 × 768, a 1:1 result 1024 × 1024.

## Prompts for repainting a capture

The lessons in `.claude/rules/meshy-mcp.md` → *Image to image* were learned with the same model and still apply. The main ones:

- Open with "Edit the input image: keep exactly the same framing, camera height, perspective and outlines, so that the
  result could be laid over the input and every edge would match". "Repaint" can move the camera.
- Name only what that view shows: every object a prompt names gets painted.
- Placeholders left unpainted: add "No flat single-coloured surface may remain in the result", and name the shapes.
- Objects the look-setting image invented come back in the later views: regenerate it, or name them as "In the second
  image only, do not copy: …".
