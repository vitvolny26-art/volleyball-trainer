# Volleyball Trainer — Roadmap v2.0

## Решение проекта

Строим собственный браузерный тренажёр из независимых слоёв. Не переносим чужой проект целиком. Текущий коммерчески пригодный MVP-стек: JavaScript/Node.js, WebRTC, WebSocket, MediaPipe Pose/Hands, собственная JS-физика и Canvas 2D.

Целевая цепочка:

```text
Capture → Tracking → Calibration → World Model → Physics
        → Exercises → Scoring → Rendering → Persistence
```

## Что используем

| Источник | Решение | Использование |
|---|---|---|
| MediaPipe | Используем | Pose/Hands, 33 точки тела и 21 точка кисти; основной tracking |
| Hand Interactions Demo | Используем как reference | line-circle collision, velocity reflection |
| Pool Guide/BilliardsOverlay | Архитектурный reference | ArUco, homography, reprojection error, JSON calibration, physics/display separation |
| ShadowBridge | Только reference после ручной проверки | браузерный proof-of-concept с Pose/Matter.js/Canvas; не источник проверенной projection-архитектуры |
| sideOut | Инженерный reference | timestamps, dropped frames, формулы и ground-truth tests |
| Tennis3DTracker/TrackNetV3 | Поздний этап | реальный быстрый мяч и восстановление траектории |
| Tennis Serve Analyzer | Идеи | углы, замах, сравнение с эталоном |
| HPE_volleyball | Поздний advanced reference | RTMDet/ByteTrack/RTMPose только после MVP |
| PROGAF | Не используем код | GPL-3.0 и Python/PyGame; только общая идея camera→event→projection |
| Ski.js, неподтверждённые HPE/sideOut/Tracer | Не включаем в критический путь | нет подтверждённого подходящего репозитория или запуска |

## Лицензии и правила

- GPL-3.0 код PROGAF в продукт не переносим.
- Каждый новый репозиторий проверяем по точной ссылке, LICENSE, commit history и запуску.
- Идеи и публичные алгоритмы отделяем от копируемого кода.
- MIT/Apache-компоненты сохраняем с attribution и лицензиями в `THIRD_PARTY_NOTICES`.

## Этап 0 — запускаемый скелет

Уже есть Node.js-сервер, главный экран, телефонная камера по WebRTC, пульт через WebSocket, MediaPipe Pose, Canvas-мяч, режимы и упражнения.

Критерий: запуск, подключение камеры, отображение мяча, pause/reset и выбор упражнения работают без падения.

## Этап 1 — чистое игровое ядро

Целевая структура:

```text
src/
  capture/
  tracking/
  calibration/
  world/
  physics/
  exercises/
  scoring/
  rendering/
  persistence/
test/
```

Физика не должна знать о DOM, камере или MediaPipe. Вынести ball state, fixed timestep, границы, collision и prediction. Добавить keyboard/mouse debug input и unit-тесты движения, отскока и контакта.

Критерий: физика проходит тесты и воспроизводится без браузера.

## Этап 2 — виртуальный мяч и первое упражнение

До калибровки и реального мяча закрыть полностью один сценарий: нижняя передача.

```text
Старт → мишень → виртуальный мяч → контакт руки
      → отскок → success/error → следующий мяч → серия 10
```

Критерий: 10 повторений, одно срабатывание на удар, измеряются успешные/ложные/пропущенные контакты.

## Этап 3 — MediaPipe Hands

Подключить кисти отдельно от Pose: ладонь, запястье, radius, velocity, direction, confidence. Добавить smoothing, cooldown и collision с ладонью. Pose пока используется только для общей ориентации и fallback.

Критерий: десять намеренных ударов распознаются, случайное движение не засчитывается.

## Этап 4 — telemetry и timing

Обрабатывать видео через `requestVideoFrameCallback()`, а не только `requestAnimationFrame()`. Для каждого кадра сохранять captureTime, receiveTime, presentedFrames, dropped frames, FPS и latency. Ограничить очередь кадров одним свежим кадром; отключить ненужный audio track.

Критерий: есть debug-панель и отчёт о фактической задержке «движение → реакция мяча».

## Этап 5 — calibration layer

Модель Pool Guide:

```text
camera pixels → camera/world homography → world coordinates
              → world/projector homography → projected pixels
```

Сначала ручные четыре точки и Canvas-сетка. Затем ArUco 4–8 маркеров, reprojection error, `calibration.json`, повторная калибровка и блокировка упражнения при плохом профиле.

Целевой ориентир MVP: средняя ошибка 3–5 px; выше 8 px — warning/recalibration. Значение подтвердить на реальном проекторе, не считать гарантией Pool Guide.

Критерий: контрольная точка камеры появляется в правильном месте мира и проекции.

## Этап 6 — второй поток камеры

Добавить timestamps для каждого источника, ограничение очереди, сопоставление кадров и диагностику рассинхронизации. Сначала программная синхронизация; genlock не нужен для MVP. При пропаже боковой камеры продолжать работу с предупреждением.

Критерий: система показывает FPS/latency каждого потока и не ломает тренировку при потере одного источника.

## Этап 7 — projection renderer

Canvas остаётся MVP-renderer. После калибровки сравнить Canvas и Three.js/WebGL на проекторе. Three.js включать только когда нужны 3D-мяч, глубина, сетка, траектории и сложные эффекты. Unity не использовать в первой архитектуре.

Критерий: projection kiosk mode показывает цели, мяч, траекторию и feedback без технического HUD.

## Этап 8 — библиотека упражнений

Упражнение — конфигурация: тип движения, цель, радиус, скорость, серия, уровень, камеры, метрики, правила и подсказки.

Порядок: нижняя передача → верхняя передача → перемещение → защитная стойка → подача → блок → прыжок → атака/спайк → комбинированные серии.

## Этап 9 — scoring и аналитика

Минимум: попадание, ошибки, скорость руки, направление, reaction time, стабильность серии. Затем углы локтя/плеча/колена, присед, разбег, прыжок, высота контакта, timing и follow-through. Формулы проверять на synthetic ground truth, как в sideOut.

## Этап 10 — реальный мяч

Только после виртуального MVP. Исследовать TrackNetV3/TrackNet: стек кадров, тепловая карта, InpaintNet, восстановление пропусков. Предобученные теннисные/бадминтонные веса не считать готовыми для волейбола; понадобится небольшой датасет и проверка точности.

## Этап 11 — IMU

Только после camera-only benchmark. Сравнить camera-only и camera+IMU. Для прототипа рассмотреть BNO085 вместо устаревшего MPU6050: BLE, калибровка, timestamp и fusion. IMU дополняет положение камеры скоростью/ускорением, но не заменяет камеру.

## Этап 12 — production

Профили игроков, история, отчёты, offline-модели, projector kiosk, диагностика, Windows package, восстановление после потери камеры, лицензии third-party и QA в реальном помещении.

## Технические критерии готовности

- physics: unit tests PASS;
- MVP: 10 повторений с измеренными false/true/missed hits;
- tracking: confidence и smoothing видны в debug;
- timing: FPS, timestamps и dropped frames записываются;
- calibration: error измеряется, плохой профиль блокирует старт;
- projection: контрольная сетка совпадает с физической зоной;
- second camera: есть fallback;
- real ball/IMU: добавляются только после сравнительного benchmark.

## Что делаем сейчас

1. Закрыто: чистый physics-модуль подключён к `app.js`.
2. Закрыто: дублирующая физика удалена из UI-цикла.
3. Закрыто: keyboard/mouse debug input добавлен.
4. Закрыто: telemetry-заготовка, FPS/latency HUD и базовый miss counter добавлены.
5. Следующий шаг: стабилизировать 10-повторный сценарий и затем подключать MediaPipe Hands.

Не переходим к TrackNet, IMU или полноценному Three.js до прохождения критерия Этапа 2.
