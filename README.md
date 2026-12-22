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
