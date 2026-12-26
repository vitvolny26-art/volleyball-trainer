> **Current delivery:** Unity source is maintained in `main`; `training` serves the verified Unity WebGL release through the independent Vercel trainer project. See [TRAINING-RELEASE.md](TRAINING-RELEASE.md) for source SHA, artifact and verification. The legacy JS description below is historical.

# Домашний Volleyball Pose Trainer

## Схема

- ноутбук: обработка, боковая веб-камера, проектор;
- телефон 1: фронтальная камера через `/phone`;
- телефон 2: пульт через `/remote`;
- всё работает в одной Wi-Fi сети.

## Запуск

```bash
npm install
npm start
```

На ноутбуке открыть `http://localhost:3000`. На телефонах открыть `http://IP_НОУТБУКА:3000/phone` и `/remote`. IP узнать через `ipconfig` (Windows) или `ip addr` (Linux/macOS).

Разрешить камеру. Для стабильной работы использовать Wi-Fi 5 GHz, а проектор подключить по HDMI.

Эта версия уже является рабочим вертикальным срезом: фронтальная камера приходит с телефона по WebRTC, боковая запускается на ноутбуке, MediaPipe Pose Landmarker отслеживает кисть, игровой цикл двигает мяч, а пульт управляет паузой и сбросом через WebSocket.

## Слои проекта

- `server.js` — единая точка запуска, статические файлы, health/config API и WebSocket-комната `trainer`;
- `public/app.js` — игровой цикл, Pose AI, калибровка, режимы и сложность;
- `public/phone.js` — передача камеры телефона по WebRTC;
- `public/remote.html` — простой пульт управления;
- `public/exercises.js` — каталог упражнений и параметры сложности.

Проверка состояния: `GET /api/health`. Конфигурация клиента: `GET /api/config`.

Физика мяча вынесена в общий модуль `public/physics.js`, который также покрывается Node-тестами через `src/physics/ball.js`. Следующий слой — добавить историю тренировки, telemetry и отдельный сценарий из 10 повторений.
