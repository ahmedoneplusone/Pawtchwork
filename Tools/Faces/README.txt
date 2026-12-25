Cat portraits (Assets/Pawtchwork/Resources/Cut/face_0..14.png), rendered from each cat's real 3D model.
TexGen.CatFace(coat) loads these, so they show everywhere a cat's face appears: the Cat Album, the talking cat in
level tips, the faces on finished tiles in the journey map, and friend / grumpy wish bubbles on the quilt.

To bake them again (after a cat's look changes):
1. Open Main.unity and enter play mode.
2. Put "0 14 C:\Games\Unity\Pawtchwork\Assets\Pawtchwork\Resources\Cut 256 1.0 1.5 1.12" in C:\Games\Unity\_pawtools\arg.txt
   (first cat, last cat, output folder, size, framing margin, unused fill, brightness).
3. unity command script eval --file facebake.cs  (wait about 10 s; it writes face_N.png and bake_log.txt).
4. Leave play mode, delete bake_log.txt from the folder, then: unity command script eval --file faceimport.cs
   (refresh + import settings: alpha is transparency, mipmaps, clamp, trilinear, max 256).
sheet.ps1 makes a contact sheet of a folder of faces to compare a bake at a glance.

How it works: each cat is built far from the scene with no toy, left 4 frames so it rests with its eyes open, and
everything but its head (head mesh, hat, nose, tongue, whiskers) is hidden. It is lit by chapter 1 daylight, and an
orthographic camera looks straight onto the face, ears up. Framing gives every head the same width (76% of the
picture) unless a tall hat needs more room. The camera renders 4 times at 1024 px (cat over black, cat over white,
and the empty background over each), which takes the background out exactly even through the game's
post-processing. The result is box-filtered down to 256, made a touch brighter and richer, and saved as PNG.
