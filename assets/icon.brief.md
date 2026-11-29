# Catchy icon

How the package icon is made, so it can be regenerated. NuGet takes PNG or JPEG only (128×128 recommended), so the
packages get `icon.png`; `icon.svg` is the source.

- **Source:** `icon.svg`, traced from the earlier `icon_1000x1000.png`: a low-poly beetle in olive greens with orange
  claws.
- **Palette (the earlier PNG's own colours):** orange `#fcad05`, light orange `#fcb905`, olive `#82ae12`, light olive
  `#8cbf12`, dark olive `#508007`.
- **How the SVG was made:** each visible pixel assigned to the colour that dominates around it among the five (from
  fully opaque pixels, smoothed, so the boundaries between colours are clean); the thin dark rim around the shapes in the
  earlier PNG, an export artefact invisible at icon sizes, counted as background; each colour area traced with potrace
  into paths, larger areas first and each grown slightly under its neighbours so no seams show.
- **PNGs:** `icon.png` (128×128, packed into every package) and `icon_1000x1000.png` rendered from the SVG with resvg.

Checked on white, GitHub dark (`#0d1117`) and light grey: the icon reads the same as before, with clean edges.
