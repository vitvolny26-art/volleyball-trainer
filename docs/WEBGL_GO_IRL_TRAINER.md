# Unity WebGL → GO IRL Trainer

Целевой адрес: `https://go-irl.fun/training`.

## Сборка

Открыть проект в Unity **6000.7.1f1**, установить WebGL Build Support и выполнить:

```bash
Unity.exe -batchmode -quit -projectPath . \
  -executeMethod WebGLBuild.BuildGoIrlTraining \
  -logFile Builds/webgl-build.log
```

Артефакт появится в `Builds/WebGL/`. Каталог `Builds/` не коммитится.

## Публикация

Публиковать нужно содержимое WebGL-сборки в GO IRL, сохранив текущий `court.html` до runtime-проверки.

Обязательные headers для файлов сборки:

- `.wasm`: `application/wasm`
- `.data`: `application/octet-stream`
- `.js`: `application/javascript`
- `.br`: `Content-Encoding: br`
- `.gz`: `Content-Encoding: gzip`

Рекомендуемый безопасный маршрут:

1. разместить Unity-сборку в `/training/unity/`;
2. открыть её через отдельную кнопку/ссылку;
3. проверить Chrome desktop, Android Chrome и fullscreen;
4. только после этого заменить содержимое `/training`.

Unity source и WebGL build — разные артефакты. Сборку не следует запускать через Vercel из исходников Unity без отдельного build pipeline.
