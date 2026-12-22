# BOL002 — реальная физика волейбольного мяча

Статус: **Implemented — ядро прототипа**, Unity-адаптер — Planned.

## Цель

Получить детерминированную физическую модель мяча в SI-единицах, которую можно одинаково использовать в browser prototype и Unity.

## Этапы

1. **BOL002.1 — базовые константы**: масса 0.270 kg, радиус 0.105 m, гравитация 9.81 m/s². Реализовано.
2. **BOL002.2 — drag**: Reynolds number и speed-dependent `Cd`, включая drag crisis. Реализовано.
3. **BOL002.3 — Magnus**: сила от угловой скорости и направления полёта. Реализовано.
4. **BOL002.4 — float serve**: seeded deterministic wobble для мяча с малым spin. Реализовано как первый прототип.
5. **BOL002.5 — интегратор**: fixed timestep, без зависимости от renderer. Реализовано.
6. **BOL002.6 — contact solver**: swept sphere/capsule, скорость поверхности рук и импульс контакта. Реализован первый moving-platform solver.
7. **BOL002.7 — net solver**: пересечение плоскости сетки, высота, антенны, restitution и боковое трение. Реализован первый solver отскока.
8. **BOL002.8 — contact profiles**: `SERVE`, `SET`, `BUMP` с разной силой, вертикальным bias и spin transfer. Реализовано.
9. **BOL002.9 — floor solver**: отскок, restitution, трение и затухание spin. Реализован первый solver.
10. **BOL002.10 — Unity adapter**: `BallIntegrator.cs`, `VolleyballAerodynamics.cs`, NUnit EditMode tests. Ожидает Unity-проект.
11. **BOL002.11 — calibration**: сравнение траекторий с видео реальных float/topspin/serve и подбор `Cd/Cl`.

## Training layer

Переносимая логика тренировок добавлена в `src/exercises/training-session.js`:

- `SERVE`, `SET`, `BUMP`;
- пять уровней скорости и перемещения;
- оценка контакта, момента, силы и направления;
- матч до 15 побед или 15 поражений;
- история каждой попытки и причина ошибки.

## Источники и решения

- FIVB: 65–67 cm circumference, 260–280 g, pressure 0.30–0.325 kg/cm².
- GitHub `SepEmmers/vr-volley`: reference для чистого C# ядра и swept contact.
- GitHub `51hhh/IsaacSim`: reference для `Cd(Re)`, Magnus и float wobble.
- Код внешних репозиториев не копируется; текущий модуль написан как собственная переносимая реализация.

## Критерий завершения BOL002

- unit tests PASS;
- одинаковый timestep даёт одинаковую траекторию;
- drag, Magnus и float проверяются отдельно;
- контакт мяча с рукой не зависит от частоты кадров;
- Unity adapter проходит NUnit EditMode tests.
