# Volleyball Trainer - Unity prototype

Local prototype, Unity 6000.7.1f1 LTS, URP 17.7.0 (mobile quality), WebGL module installed. No cloud link or remote repository.

Open Assets/Scenes/BeachCourt.unity and press Play. WASD / arrow keys move; click in the Game view to control the camera with the mouse; Esc frees cursor; F switches between both ends of the court.

Court: 16 x 8 m, net top 2.43 m, lines 5 cm, eye height 1.70 m. Camera-bound replaceable arms have 50 bones; the arm model is a temporary low-poly rig, not the final realistic art. Source: https://github.com/wwwriks/wrad-arms (CC0 1.0; LICENSE included). No ball simulation, pose tracking, or serve/receive exercises yet. Those will be separate layers.

QA 2026-12-22: Play Mode running, console 0 errors; injected W moved z=-9.000 to -4.168; F switched z=+9.000 yaw=180; injected mouse delta rotated yaw +6.60 and pitch -2.40; both sides captured, hands visible. Native desktop verified; WebGL export not tested.

Rebuild scene with the local Unity Pipeline after compiling: unity command script run --file AgentScripts/CourtBuilder.cs --entry CourtBuilder.Build --project-path .

## COURT001 - coastal visual pass (2026-12-22)

- Real CC0 Poly Haven sand scan + normal and HDRI sky, source URLs and license stored in Assets/ThirdParty/PolyHaven/SOURCES.txt. Verified download MD5s.
- Small dune vegetation, a world-fixed side shoreline, animated gentle water shading, warm directional sunlight. Exact 16 x 8 m court, 5 cm lines, net top 2.43 m, original court/player collision and input unchanged.
- Transparent anti-aliased net grid (10 cm squares), round posts, protective padding, tension cables and red/white antennas. No solid panel hiding the view. Original physics/collision objects retained.
- Rebuild order: CourtBuilder.Build, CourtVisuals001.Apply, CourtVisuals001Finish.Apply, CourtCoast001.Apply (after each dependent asset is imported); scripts are local tools, not runtime scripts.
- QA: real Play Mode, camera captures both ends + sea; W z -9.000 to -5.739, F z +9.000 yaw=180, 50 arm bones preserved. One sampled frame ~67.5 FPS; not a benchmark. Console 0 errors. WebGL not exported/tested yet. Visual foundation only, not a finished game or photorealistic art.

## COURT002 - visual quality and native Full HD (2026-12-22)

Root cause: Game View was 673 x 470 with Low Resolution Aspect Ratios enabled and 1.5x scale. Editor maximized, Low Resolution disabled, Full HD 1920 x 1080 selected. PC profile renders at 1.0x scale with FXAA, 1024 main-light shadows, one cascade, unnecessary SSAO and depth/opaque passes disabled. Standalone defaults to 1920 x 1080 fullscreen-window. The editor preference is local; choose Full HD and disable Low Resolution if the editor layout is reset.

New 8192 x 4096 real Mondello coastal panorama (distant sky, mountains, vegetation and buildings only; fixed in world coordinates); 4096 x 4096 actual sand diffuse + normal, natural grass atlas; improved visible regulation 5 cm blue lines. Court geometry, player collision and input unchanged. The coast remains world-space geometry. No giant 3D landscape; distant background is a photographic panorama, not navigable geometry.

QA: Game View and camera 1920 x 1080, renderScale=1, actual capture source screen Full HD. Sampled smooth FPS 43.6 after all visuals (before optimization ~23 at Full HD); no sustained benchmark claimed. F switched to +9m facing 180 degrees; 50 arm bones still present; console 0 errors. Hands remain the temporary model; not final character art. Native editor verified; WebGL export not tested.

Rebuild after COURT001: AgentScripts/CourtVisuals002.cs -> CourtVisuals002.Apply. Sources and CC0 licenses in Assets/ThirdParty/PolyHaven/SOURCES.txt.

## HANDS001 - articulated volleyball arms (2026-12-22)

Replaced the visible 1,200-triangle WRAD placeholder with para's CC0 first-person arms (https://opengameart.org/content/fps-arms-rigged-only). The original author's page and CC0 license were checked; raw FBX and 1024 x 1024 skin texture plus source credit are included in Assets/ThirdParty/ParaArms. 4,600 vertices, 8,152 triangles, 50 mapped bones and 30 articulated finger segments. The previously visible mesh is disabled but preserved as a reversible fallback.

VolleyballHandRig.cs solves two-bone shoulder/elbow/wrist poses in eye camera space with anatomically bounded reach. The independent FBX hand-controls are explicitly moved to solved wrists; avoids unnatural outward/cut/clipped appearance. Ready position is symmetric and leaves the net and play space clear. Pose() allows independent wrist/direction targets; no live camera or ball physics yet. No collisions on the visual hand rig. CourtPlayer and COURT002 camera settings unchanged. Rebuild with Hands001Builder.Build once runtime script has compiled.

QA: native Full HD 1920 x 1080; both sides captured, F switches to +9m; camera-child attachment verified; 0 console errors. Tested right wrist from (0.230,-0.210,0.430) to (0.140,-0.050,0.430) and exact reset, left symmetric; no colliders. Approx. 43.6 FPS sample. Native editor verified; WebGL export not tested. Next: volleyball-specific receive/set/serve poses, animation and BALL001.

## HANDS002 - three first-person volleyball movement previews (2026-12-22)

In Play Mode: 1 = right-handed standing overhead serve, 2 = overhead set, 3 = forearm pass; Space pauses/resumes the preview and Esc cancels it. Only these three exercises are implemented. Press the number again to replay. All poses are animated, not static screenshots. Normal player controls and court geometry remain intact.

Serve: left palm holds a 21.4 cm ball, lifts and releases it; right arm cocks, strikes with an open palm and follows through. Set: both hands rise above the forehead, thumb/index/middle fingers shape the opening, other fingers support naturally, fingertips extend into the release. Forearm pass: hands come together, forearms form the reception platform and both arms follow through. The poses are first-pass procedural demonstrations, not motion capture or a validated biomechanics model. Reference: USA Volleyball coaching glossary https://usavolleyball.org/wp-content/uploads/2020/12/lesson-plan-elem-objectives-glossary-cue-words-NEW.pdf ; serving https://usavolleyball.org/resource/five-keys-to-better-serving/ ; FIVB https://www.fivb.com/beach-volleyball/the-game/ .

Independent wrists, palms and articulated fingers use the HANDS001 skeleton and bounded two-bone IK. A temporary gaze tilt keeps the movement visible while preserving shoulder frame; camera rotation and neutral pose are restored at completion/cancellation. The ball is a visual prop without collider, score, or interaction with live camera data. BALL001 will supply real collision and flight physics independently. Rebuild only once after HANDS001: GesturePreviewBuilder.Build.

Native editor QA: 1/2/3 injected through the real keyboard input system started their correct sequences and all returned to READY; deterministic phase checks returned HOLD_LEFT, TOSS_FLIGHT, STRIKE_RIGHT, FINGERTIP_SET and FOREARM_CONTACT; camera reset angle 0 degrees; screenshots of all three movements inspected, console 0 errors, compiler PASS. CourtPlayer unchanged. No WebGL/deployment or production changes.

## HANDS002A - central palm contact for standing float serve (2026-12-22)

Replaces only gesture 1. Right-handed standing overhand float serve: left palm holds in front of body, accelerates upward and releases at 1.30s, right elbow draws back, arm accelerates forward and extends at 1.73s, firm open palm contacts the rear of the ball, then follows through. USA Volleyball reference: https://usavolleyball.org/resource/top-ten-serving-secrets/ and https://usavolleyball.org/resource/five-keys-to-a-wicked-jump-float-serve/ . The ball is not struck with fingertips. Center of palm is between wrist and knuckles; baked skin triangle ray measures the actual palm surface, including imported FBX scale. The surface contact is tangent to the 0.107m radius sphere. No ball spin during held/toss phases, low spin after impact; gravitational ballistic toss and flight, sand landing stops the demonstration. Camera follows the toss without changing body frame, and resets exactly. This is a deterministic demonstration, not yet BALL001 interactive collisions, full biomechanics, or tracking.

Native QA: both sides PASS, contact 0.107m from palm surface, closest of four distal finger bones 0.144m, elbow 165.9 degrees, 1.72s palm gap 0.119m before impact; net sample at z=-0.068m y=2.952m, landing (0.693,0.107,7.223)m (mirrored on opposite side), camera reset angle zero. Key 1 started and completed normally; gestures 2/3 still return FINGERTIP_SET and FOREARM_CONTACT; console 0 errors. Play Mode screenshots visually inspected. Repeat QA using unity command script run --file AgentScripts/Serve002ATest.cs --entry Serve002ATest.Verify --project-path . (while in Play Mode). No change to court or other gestures.

### HANDS002A refinement - visible palm follow-through and release (2026-12-22)

The standing serve now has an accentuated 70ms demonstration contact (1.73–1.80s). The ball remains tangent to the central palm while the wrist rotates down by 13.5 degrees and the ball advances 4.1cm. A distinct BALL_RELEASED phase begins immediately after 1.80s. The free ballistic path starts exactly at the final contact center instead of teleporting to the previous impact point. This accentuated animation phase is for visual instruction, not a measured real-world collision duration. Other gestures unchanged.

Serve002ATest.Verify PASS on both sides: contact radius 0.107m throughout, first post-release palm distance 0.119m, net center y 2.914m at z +/-0.027m, landing +/-7.202m, camera reset, set and bump regression PASS. Actual key 1 starts and returns to READY; console errors 0. Final release frame visually inspected.

### HANDS002A visual detail pass (2026-12-22)

Original CC0 ParaArms source retained. New 4096x4096 albedo atlas generated from the source with anatomical UV mapping: ten nails, thirty joint crease regions, 1,693 fine tapered forearm hairs and fine skin colour/pores. Dorsal hair placement only; joint tone and subtle highlights. New 2048x2048 normal and smoothness maps for pores, creases, nail sheen. The mesh remains skinned to the same 50 bindposes, subdivided from 4,600 to 17,348 vertices and 8,152 to 32,608 triangles, small normal-based edge rounding with original UVs and interpolated/normalized bone weights. Source FBX is unchanged. Generated assets are project-local, not a downloaded replacement; not a photorealistic scan. Rebuild: HandSurface002A.Build in Edit Mode once; HandDetails002A.Build in Play Mode, then SaveAssets. Material applied on the existing hand renderer; no gesture/court/camera code edits.

QA: native Full HD Game View, verified 4K texture bound and normal keyword active; actual serve screenshot examined. Serve002ATest.Verify PASS both sides, central palm contact 0.107m, flex 13.5 degrees, carry 0.041m, net and landing unchanged, Set+Bump PASS. Console 0 errors; sampled FPS 49.6 with refined geometry, not sustained benchmark.

## HANDS002B - stacked palm forearm reception / strong-serve cushion (2026-12-22)

Gesture 3: right palm rests inside the left; curled four fingers are tucked underneath, the two thumbs are paired on top (not interlaced and not two separate fists). Individual thumb articulation and deeper finger flexion apply only to this gesture. Forearms rotate toward an upward-facing, triangular stable platform with nearly straight elbows. The ball meets both measured forearm skin surfaces above the wrists, not the hands. The receive demonstrates a fast incoming ball in slowed time; the platform yields about 3cm during the accentuated 70ms contact, then guides the ball up and forward to a settable area of the same court. This is a deterministic demonstration, not yet physical interactive collision or measured athlete biomechanics. A real fast serve is primarily redirected by platform angle and efficient body positioning; avoid a large arm swing or bending the elbows.

References: USA Volleyball forearm passing lesson https://usavolleyball.org/wp-content/uploads/2020/12/High-school-lesson-plans.pdf#page=6 ; https://usavolleyball.org/resource/deliberate-practice-the-path-to-improvement/ ; https://usavolleyball.org/resource/five-keys-to-better-passing/ .

QA: Bump002BTest.Verify PASS both directions; thumb distal bone distance 0.030m; all eight distal finger bones at least 0.015m below the thumbs; min elbow angle 165.9 degrees; ball tangent to both forearm points throughout contact (radius .107m); 0.030m wrist yield; pass sample y=2.748m z=+/-4.968m on own half; camera reset. Actual key 3 enters PLATFORM_READY and completes to READY. Serve002ATest.Verify PASS, set unchanged, compiler/console errors 0. Inspect the grip just before contact at 1.12s. No changes to the court or skin material.

### HANDS002B reference refinement (2026-12-22)

Based on owner-supplied photo: thumb distal phalanges now point forward and down; shoulder protraction and inward elbow cue reduce the elbow center spacing from approx 0.248m to 0.106m and the platform sample spacing from approx 0.123m to 0.074m. Same palm-in-palm grip; all non-thumb distal bones remain below thumbs. Re-measured contact on both actual forearm skins. Additional texture pass projects 391 anatomically placed line segments onto the curved palm/wrist/inner forearm UV: palmar creases, thenar fold, wrist folds, subtle flexor tendons and subcutaneous veins; improved nail lunula and retained 4K albedo, 2K normals, 1,693 forearm hairs. No change to source FBX.

QA: Bump002BTest.Verify PASS both sides, thumbs 0.026m apart, distal fingers >=0.010m below thumbs, elbow 165.9 degrees, wrist yield 0.030m, pass 2.764m high in own half. Serve002ATest.Verify PASS, set phase unchanged. 1080p actual frame captured; 0 console errors.

## HANDS002C - natural fingertip window, wrist cushion and release (2026-12-22)

Gesture 2: hands form a symmetrical cup/triangular opening above the forehead with primary thumb, index and middle pads and relaxed outer fingers. The former unrestricted endpoint IK was replaced with constrained forward kinematics: small MCP spread, limited flexion about the palmar hinge, no sideways bending at PIP/DIP. Candidate hand poses were evaluated against contact geometry and joint angles (2,592 contact and 3,375 release candidates); actual skin pad thickness calibrated by baked mesh ray measurements. A short accentuated 70ms contact from 1.25–1.32s: wrists soften back under the ball, then rotate/extend forward together as the ball leaves; the ball starts free ballistic flight at the exact release center, with no long carry. This is a scripted technical preview, not tracked whole-body mechanics or a live physics collision; do not infer official rule legality or measured real-body timing from it. References: https://usavolleyball.org/resource/thoughts-for-setters/ and https://usavolleyball.org/wp-content/uploads/2020/12/HS-glossary.pdf#page=2 .

Skin upgrade: albedo, normal and smoothness maps all 4096x4096; finer pores and relief, 10 nails, 30 joint crease regions, 1,700 hair strokes and 391 anatomical crease/vein/tendon segments. Previous skin geometry, source FBX and 50 bones retained.

QA: Set002CTest.Verify PASS both directions; estimated pad distance .104–.107m and sampled actual skin distance .102–.109m versus ball radius .107m (minor soft-contact overlap, not physical collision); min interior proximal finger angle 126.7 degrees; wrist forward change 11.5 degrees; palm clearance and free release checks PASS. Key 2 starts and returns to READY; three 4096 textures confirmed, sampled 66.9fps, not benchmark. Serve002ATest and Bump002BTest PASS. No new captured runtime errors; editor console status retained one pre-existing entry outside command capture. Camera/court unchanged outside preview.

### HANDS002C refinement - preformed triangle and wrist-only motion (2026-12-22)

Form the window during the raise, completed by 0.72s before ball arrival at 1.25s. Index proximal/distal segments straightened and their bend constrained to 0–2 degrees; thumb tips converge, middle fingers are behind the ball at contact. Capture all 30 finger local rotations once and blend into them while the hands rise. No per-frame refit or last-second narrowing; maintain exact finger-local rotations through cushion, release and initial follow-through. Whole wrists move around the cached ball-center anchors with two translation corrections at contact; follow-through begins at the corrected release pose for continuity.

Native QA, both sides PASS: lock drift 0.000 degrees from .75s through 1.47s across all 30 bones, index interior angle >=178 degrees, wrist orientation change 11.5 degrees, estimated and sampled skin/pad distances .106–.109m from ball center (radius .107m), release continuity and camera reset. Thumb pad center separation .0645m, visible tips separated by approximately a finger width. Actual screenshots of window and contact inspected. Key 2 starts and completes; Serve002ATest and Bump002BTest PASS. No change to other exercises, skin or court.

## TRAINING001 — interactive lessons (2026-12-22)

Play Mode: press 1 for serve, 2 for overhead set, 3 for forearm reception. F1/F2/F3 select difficulty, WASD or arrows move, mouse aims the first-person view. Serve: LMB tosses, RMB pressed at the cue charges the palm strike. Set: LMB charges at contact. Receive: LMB raises the platform, RMB charges at contact. Longer hold gives greater strength, timing affects accuracy. Release before contact or the charge resolves at contact. Blue ring is the target, green ring is the incoming position, orange ring predicts aim. Easy inbound goes directly to the player, medium shifts approximately one step, hard several steps and arrives faster. Serve difficulty narrows target and timing. A round ends only when either success or error reaches 15. Escape exits, Enter restarts a completed lesson. Shift+1/2/3 open the original isolated gesture demos.

Each lesson has its own Russian quick instructions on the right, with a Show/Hide button in the top-right and H shortcut. Tab releases the cursor and pauses the attempt for UI interaction; Tab resumes the game. The receive lesson uses a skinned Quaternius Man (CC0, https://quaternius.com/packs/animatedmen.html, https://poly.pizza/m/HMnuH5geEG), animated toss/strike from the opposite court. This is a stylized character and scripted hand animation with interactive ballistic flight, not yet athlete motion capture. No changes to the website deployment.

Native Unity QA: compiler 0 errors; Training001Test.Verify PASS correct and missed attempts in all three lessons, easy no movement, medium displacement 0.86m, hard 2.27m, faster release (2.62s / 1.96s), hard without movement fails, actual 15:0 win and 0:15 loss with terminal score lock. Actual serve HUD captured and visually inspected. Existing gesture demonstrations preserved.
## BALL002 - net collision and rebound (2026-12-22)

Replaces the old center-plane net fault that ended flight at the mesh. The live lesson uses a swept 0.107m radius sphere against the real 8.5m x 1m mesh and 35mm tape thickness (top 2.43m). Contact is resolved at the sphere surface, with normal/tangent velocity damping; mesh hits reverse normal velocity, while grazes against the rounded tape edge may deflect upward and continue over the net. Gravity continues through every rebound until sand contact. Serve scoring uses the real landing and requires a crossing above the net within the antennas; a legal tape graze can still score. Set/receive still evaluate target accuracy at the intended interception height; the ball no longer freezes there, and net contacts remain animated to the sand. The predicted aim marker accounts for collision. This is a simplified damped net model, not a fully deformable cloth or ball spin simulation.

Unity QA: Net002Test.Verify PASS both directions, high-speed continuous contact, reflected velocity, energy loss, no false contact above/below/outside, top-tape graze crossing, continuous rendered weak serve bounce and one error only after landing. Training001Test.Verify PASS all three lessons and 15:0 / 0:15 termination. No changes to the hand animations or scene geometry.
## BALL002 — integrated aerodynamic lessons (PR #41, 2026-12-22)

The initial PR contained a standalone C# physics library, but no call from the live lesson controller and NUnit files outside Assets. The physics library now has its own Unity assembly; EditMode tests are registered in `Assets/Tests/EditMode`. `VolleyballTraining` uses the actual fixed-step integrator for incoming feeds and released balls, with calibrated mouse-controlled launch, damped swept sphere/net contacts, first sand landing and bounded sand bounces. The contact solver maps intended mouse-controlled strike to an effective moving hand surface; it is not real hand velocity capture. Flight orientation is driven by integrated angular velocity, Magnus lift uses a bounded spin-ratio coefficient and seeded float disturbance fades with spin. The same solver predicts aim (throttled). The original analytic path stays only as a deterministic reference/gesture prototype and regression fixture. Aerodynamic coefficients and sand response are approximation parameters, not athlete measurements or full deformable ball/net cloth simulation.

Unity 6000.7.1f1 Windows verification: compilation PASS, 8/8 actual NUnit EditMode tests PASS; `Ball002IntegratedTest.Verify` PASS (air drag, top/backspin divergence, ground rebound and rest, integrated live flight and visual spin in serve/set/receive); `Training001Test.Verify` PASS all three lessons + actual 15:0 and 0:15, `Net002Test.Verify` PASS both directions and live mesh rebound. Current source has no mandatory camera or tracking changes. WebGL artifact predates this new integration and must be rebuilt before publishing it as BALL002.
## WEBGL001 - browser input and Cyrillic (2026-12-22)

Initial WebGL build succeeded at 29,158,819 bytes (Brotli; 21,153,619 data and 7,888,616 wasm), and rendered the court/arms in Brave. Smoke test identified missing Cyrillic glyphs and a recoverable pointer-lock rejection when activating the canvas. Embed the Noto Sans Regular static TTF from https://github.com/notofonts/noto-fonts/blob/main/hinted/ttf/NotoSans/NotoSans-Regular.ttf (SIL OFL, license alongside asset); assign it explicitly to all training HUD styles. Browser-only input waits for an active click and pauses gameplay while pointer lock is absent. WebGL postprocessor disables the browser context menu only on the game canvas and handles focus-related rejected pointer lock attempts. Unity native font glyph check PASS (Cyrillic) and integrated three-lesson regression PASS. Rebuild and verify in real browser before public deployment. No change to physics or desktop textures.
### WEBGL001 browser build check (fd9639f)

Unity WebGL build `build_e05b854beb11` succeeded with zero warnings/errors; total 29,404,984 bytes, data.br 21,390,791 and wasm.br 7,897,577 bytes. Local HTTP 200, Brotli and application/wasm headers verified. Brave rendered court, hands, Cyrillic HUD, and selected serve lesson (1). The browser handled a focus-related pointer-lock rejection as a warning; no fatal JS dialog. Physical pointer capture and uninterrupted gameplay still need a foreground browser check: Windows firewall consent for the local Node server obscured the desktop. Do not grant a firewall exception; the service is on loopback. Packaged preview available on the owner's desktop. Keep the PR draft until the foreground pointer lock and lesson control pass. Not deployed publicly.
Foreground browser QA: Windows firewall dialog dismissed, Brave displayed native pointer capture notification and Escape released the cursor. In the actual WebGL canvas, key 1 selected the serve lesson, LMB tossed the visible ball, and a missed strike advanced the score from 0:0 to 0:1. Cyrillic HUD and controls displayed correctly; no new console errors or fatal dialog. This is a browser input smoke test, not a complete manual playthrough; the three-lesson and 15-point native regression is documented above. Public deployment remains separate.

## CAMERA001 / ATTACK001 repair (2026-12-25)

PR #44: repair the missing argument in the attack state machine, missing
Technique namespace import and missing round-state field. Movement uses elapsed
phase time, a bounded offset, and clears the previous strike on restart.
Every new/repeated lesson resets all technique observations and the previous
report. A single final report is produced at 15 wins OR 15 losses after the
round feedback; 14:14 is not a terminal score. The report is placed above the
bottom panel. Mouse-based simulation does not claim camera-measured hand/body
technique; ATTACK001 remains a prototype, without scene jump wiring or a real
camera. No changes to the deployed WebGL artifact in this source patch.

Regression coverage: Camera001RegressionTest (Unity EditMode), Attack001LessonTest
and Training001Test.Verify (native Play Mode, updated for next-action and
repeat isolation). Actual Unity compilation, test execution, WebGL build and
public smoke test are required before release; the GitHub source-integrity
workflow is not an engine test. No engine QA claimed by this patch alone.
