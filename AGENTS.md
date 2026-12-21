# AGENTS.md — Volleyball Trainer

## Назначение и границы

Volleyball Trainer — интерактивный волейбольный тренер: камера и MediaPipe отслеживают игрока, виртуальный мяч работает на собственной физике, экран/проектор показывает сцену, а система считает контакт, результат и спортивные метрики. Проект развивается от браузерного MVP к тренажёру с несколькими камерами, projection mapping, реальным мячом и опциональными IMU.

Работай только в `vitvolny26-art/volleyball-trainer`. Не смешивай проект с Go IRL, другими репозиториями или посторонними задачами. План проекта хранится в Roadmap на Google Диске; здесь фиксируются правила работы и технические ограничения.

## Git и порядок работы

Основная ветка — `main`. Рабочие ветки создавай от актуального `main`:

```
feature/<short-name>
fix/<short-name>
import/<short-name>
research/<short-name>
```

Не изменяй `main` напрямую без явного разрешения.

Перед изменением: проверь ветку и `git status`, прочитай `README.md` и `ROADMAP.md`, найди существующий модуль и не создавай дубликат. После изменения: запусти тесты, сервер и health-check, проверь `git diff`, создай понятный commit, push только рабочей ветки и открой PR в `main`.

Не выполняй автоматически merge, deploy, удаление веток, изменение secrets, branch protection или настроек репозитория.

## Честный статус

Всегда разделяй состояния:

- `LOCAL` — только текущая среда;
- `PUSHED` — записано в GitHub;
- `PR` — находится в Pull Request;
- `MERGED` — попало в `main`;
- `DEPLOYED` — опубликовано в рабочем окружении.

Нельзя называть код опубликованным без подтверждённого push/API. При ошибке укажи точную операцию, репозиторий, ветку, путь, текст ошибки, выполненные действия и оставшиеся шаги.

## Технологические ограничения

MVP: Node.js, Express, WebSocket/WebRTC, JavaScript ES Modules, MediaPipe Pose/Hands, Canvas 2D, собственная JS-физика мяча, `node:test`.

Целевые слои:

`Capture → Tracking → Calibration → World Model → Physics → Exercises → Scoring → Rendering → Persistence`.

Физика не должна зависеть от DOM, Canvas, MediaPipe, камеры, WebSocket или UI; модуль физики тестируется отдельно через Node.js. Упражнения описываются конфигурациями: движение, цель, радиус, скорость, повторы, сложность, камеры, метрики, правила успеха/ошибки и подсказка. Минимальные метрики: hit, miss, false positive, missed detection, скорость и направление руки, reaction time, стабильность серии.

Canvas — первый renderer. Three.js/WebGL добавляй только после стабильной физики, калибровки, первого упражнения и измерения latency. Unity не использовать без отдельного обоснования.

Внешний код подключай только после проверки точной ссылки, LICENSE, запуска и соответствия задаче. MediaPipe — основной tracking reference; Hand Interactions Demo — только reference collision/velocity; Pool Guide/BilliardsOverlay — только reference calibration/homography/reprojection и разделения physics/display; sideOut — reference telemetry и synthetic ground truth; TrackNetV3 — только поздний этап для real-ball. GPL/Python/PyGame/Panda3D-проект PROGAF не копировать. Неподтверждённые проекты не включать в critical path.

## Порядок MVP

1. Запускаемый скелет: Node-сервер, главный экран, WebRTC-телефон, WebSocket-пульт, Pose, Canvas, виртуальный мяч, reset/pause, базовое упражнение, `/api/health`.
2. Физика в `src/physics/ball.js`: `createBall()`, `stepBall()`, `collideBallWithHand()`. Тесты: движение, отскок, границы, collision, miss, velocity reflection, reset, pause, deterministic result.
3. Debug input без камеры: мышь, WASD, debug confidence, виртуальная рука и мяч.
4. Первое упражнение — нижняя передача: цель → мяч → контакт → новая траектория → результат → серия из 10 повторений.
5. MediaPipe Hands: ладонь, wrist, radius, velocity, direction, confidence, smoothing, cooldown и защита от двойного срабатывания.
6. Telemetry через `HTMLVideoElement.requestVideoFrameCallback()`: captureTime, receiveTime, presentedFrames, dropped frames, FPS, latency. Не использовать только `requestAnimationFrame()`.
7. Calibration: сначала ручные 4 точки, затем ArUco/homography, `calibration.json`, test grid, reprojection error и запрет упражнения при плохой калибровке. Ориентир 3–5 px для MVP, выше 8 px — предупреждение; подтвердить на реальном проекторе.
8. Вторая камера: timestamps, сопоставление кадров, рассинхронизация, ограничение очереди, fallback при потере камеры. Genlock не нужен для MVP.
9. После virtual-ball MVP: projection renderer, библиотека упражнений, аналитика техники, real ball/TrackNetV3, затем IMU и sensor fusion. Не переходи к следующему крупному слою без теста и критерия готовности.

## Обязательные проверки

```bash
npm install
npm test
npm start
curl http://localhost:3000/api/health
```

Ожидается:

```json
{"ok":true,"service":"volleyball-trainer"}
```

CI в `.github/workflows/ci.yml` должен устанавливать Node.js, выполнять `npm ci`, `npm test`, запускать сервер и проверять `/api/health`. PR нельзя считать готовым без успешного CI.

## Формат отчёта

```
Проект:
Ветка:
Задача:
Что изменено:
Что проверено:
npm test:
Server health:
CI:
Commit SHA:
Pull Request:
Merge: НЕ ВЫПОЛНЕН
Deploy: НЕ ВЫПОЛНЕН
Блокеры:
Следующий шаг:
```

Остановись и сообщи пользователю при 403/отсутствии push-доступа, конфликте, пользовательских изменениях, неизвестной лицензии, непроходящих тестах, невозможности проверки, необходимости merge/deploy или риске удаления данных. Не скрывай ошибку и не называй неудачу «почти готово».
