# Art direction

Use the user’s December 1 reference board for framing, silhouette and tone. The game uses individual locations at full width and real controls over the world.

| Role | Treatment |
| --- | --- |
| Plum #21182F | Character outlines, interface surfaces and deep shadows |
| Lavender #A588C3 | Lunar regolith and secondary labels |
| Ivory #FFF0DF | Equipment paint and principal type |
| Orange #FFAC63 | Functional equipment, thrust and thrust vectors |
| Mint #B9F5D9 | Focus, velocity and communications restored |

The title uses the established pixel wordmark. Godot’s bundled UI font covers controls, captions and headings. The 1280×720 scene canvas keeps its aspect ratio. Artwork uses nearest sampling. Orange paint and ivory panels are shaded with plum, muted rose and warm edge highlights.

The title frames Tala and Sinag in the foreground, the chapter rover and Hiraya’s lit dome behind them, and Earth above the ridgeline. New Game and Continue sit under the wordmark, with Settings, Credits and Quit in a single row. Sinag makes one brief head tilt on arrival. Reduced Motion holds the resting pose.

The rover uses nine 228×120 frames on a common wheel baseline. The cutaway cab, twin cargo packs, suspension, three wheels and open payload rail use one palette and outline weight. The stowed rail clears the cab. Outriggers reach the ground before the rail finishes rising. The original authoring geometry is in `Tools/draw_rover.py`.

The opening call holds on three crew members at Hiraya’s control-room window. The radio operator’s portrait uses the same artwork. In the next shot, the head engineer reaches for the transmit switch with the damaged dish visible behind him. Tala nods during Earth’s reply, and Sinag looks down to check the module before looking up. Helmet turns pivot at the collar, and the engineer’s arm bends at the elbow while his boots stay planted. Reduced motion holds still poses and keeps the status cues visible. The Earth bay uses a coastal observation window and a module work stand. A wider ridge view and a paved foreground give the rover reveal a dedicated service apron. Each shot applies one scale to the cast. Sinag measures 55% of Tala’s height to the antenna, and the engineer measures 105%. The engineer’s 126×188 sprite uses Tala’s original suit artwork, including the orange harness, ivory gloves and boots, round knee guards, cyan chest display and Philippine flag patch. His face fits inside a separate helmet with a lower-rim shadow and tapered glass reflection. His dialogue portrait crops the same composed sprite. Amber denotes Tala, mint denotes Sinag and cool lavender denotes the engineer.

The scene heading, flight telemetry and conversation deck share clipped corners and short edge accents. Speaker names, portraits and subtitles remain visible together. Buttons have distinct normal, hover, pressed, keyboard focus and disabled treatments. Reduced motion presents the settled launcher and stabilizer frame.

## Medical coordinator

The Chapter 2 coordinator uses the 98×188 [medical suit sprite](../Assets/Art/medical-coordinator-suit.png). The rover yard and dialogue portrait use the same artwork. The character draft used the built-in image tool with the original coordinator portrait and the crew atlas as references. The import uses nearest-neighbor sampling and a clean opaque silhouette.

<details>
<summary>Sprite draft prompt</summary>

Create one transparent full-body pixel-art sprite of the elderly Filipina medical coordinator from the first reference, for the same TALA lunar rover scene. Use the second sprite sheet only for the small playable characters' proportions, 3/4 orthographic view, ground angle, edge clusters, and crisp deep plum outlines. Match the first reference's recognizable silver bob and sweeping forelock, round violet glasses, warm mature face, teal-and-ivory medical suit, white cross and cyan chest display. For the lunar exterior she is in an ivory pressure helmet with muted teal trim and an extremely clear open-looking convex face window around the intact glasses and silver hair; keep the hair and face readable and do not cover them with reflection. Standing idle facing screen right for horizontal mirroring in engine, both boots on one ground line, both hands naturally at rest with lightly bent elbows, compact proportions like the standing Tala sprite, approximately one third head and helmet. Put teal on the suit's forearms, boot accents, and straps, with ivory panels, lavender shadows, a little muted orange hardware and deep plum edge pixels. Orthographic three-quarter side view. Strong clear clustered true pixel art at a native feel of about 125 by 188 pixels like the small game actors, no anti-aliased gradients or painting, moderate pixel texture. Isolate a single subject, entire helmet and boots with comfortable padding, PNG alpha transparency. No ground, shadow, scenery, outline halo, labels, text, frames, portrait inset, or other characters.

</details>
