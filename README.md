# Volleyball Trainer - Unity prototype

Local prototype, Unity 6000.7.1f1 LTS, URP 17.7.0 (mobile quality), WebGL module installed. No cloud link or remote repository.

Open Assets/Scenes/BeachCourt.unity and press Play. WASD / arrow keys move; click in the Game view to control the camera with the mouse; Esc frees cursor; F switches between both ends of the court.

Court: 16 x 8 m, net top 2.43 m, lines 5 cm, eye height 1.70 m. Camera-bound replaceable arms have 50 bones; the arm model is a temporary low-poly rig, not the final realistic art. Source: https://github.com/wwwriks/wrad-arms (CC0 1.0; LICENSE included). No ball simulation, pose tracking, or serve/receive exercises yet. Those will be separate layers.

QA 2026-12-22: Play Mode running, console 0 errors; injected W moved z=-9.000 to -4.168; F switched z=+9.000 yaw=180; injected mouse delta rotated yaw +6.60 and pitch -2.40; both sides captured, hands visible. Native desktop verified; WebGL export not tested.

Rebuild scene with the local Unity Pipeline after compiling: unity command script run --file AgentScripts/CourtBuilder.cs --entry CourtBuilder.Build --project-path .
