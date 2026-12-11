MARMARA FORUM — SOURCE PLAN PIPELINE

1. From the repository root, read public sources into a scratch directory:
   node Tools/MarmaraForumReference/snapshot.mjs ../mall-map-research
2. Compile source geometry and the full factual tenant directory:
   node Tools/MarmaraForumReference/compile.mjs ../mall-map-research <outputs-directory>
3. Regenerate the interactive reference report:
   node Tools/MarmaraForumReference/report.mjs <outputs-directory>
4. Export the four independent main-building source-plan OBJ models:
   node Tools/MarmaraForumReference/models.mjs <outputs-directory>

For a reproducible build without refreshing public sources, step 2 can read:
   node Tools/MarmaraForumReference/compile.mjs Docs/Research/MarmaraForum/ResmiPlan <outputs-directory>
The frozen snapshot excludes employee contact details. Source SVG geometry is
retained separately. OBJ units are named with the original official unit codes.
The 1.2m marker height and 0.3m display slab are schematic visualization choices,
not surveyed architectural heights. The four OBJ models are independent floors,
not a validated stack of the building. They are source blockouts, not final art.

Requires Node.js. No npm installation is required. Earcut 3.2.4 is included
under its ISC license in vendor/. Source: https://www.npmjs.com/package/earcut

Unity: Marmara Forum > Resmi Kat Planini Incele.
This editor-only tool produces temporary floor geometry. It clears the preview
before Play, assembly reload and window closure. It never replaces gameplay
geometry or writes temporary meshes into SampleScene.

The five source SVGs are visitor wayfinding diagrams, not construction drawings.
Floor 2/3 have different offsets and a different horizontal stretch from floor 1.
Main envelope normalization is an initial registration only. Internal shaft
positions do not all align; do not describe this as surveyed registration.

Approximate envelope calibration: OSM way 1273541163, 234.83 m north-south
by 158.47 m east-west geographic bounds. These are not measured wall lengths.
OSM tag building:levels=3 conflicts with official floors 0 through 3; official
retail floors take precedence. Do not use the OSM levels tag to remove a floor.
OpenStreetMap data © OpenStreetMap contributors, ODbL 1.0:
https://www.openstreetmap.org/copyright

Public mall plan and branding remain the property of their respective owners.
Reference photos are remotely linked in the report, never imported as textures.
Map-only tenants, unlocated directory entries, and ambiguous combined names
are explicitly retained as unresolved rather than placed into guessed units.
