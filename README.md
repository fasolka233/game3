# До десятого набега

1. Распакуйте ZIP в новую папку.
2. В Unity Hub выберите Add и укажите папку, где рядом находятся `Assets`, `Packages` и `ProjectSettings`. Откройте её в Unity 2022.3.62f3 LTS.
3. Дождитесь загрузки пакетов, откройте `Assets/Scenes/Settlement.unity` и нажмите Play. Чтобы победить, наймите воинов и отбейте десять набегов.

Для запуска из ZIP достаточно полного проекта. Unity UI 1.0.0 и TextMeshPro 3.0.6 указаны в `Packages/manifest.json`. Ресурсы шрифтов уже в проекте.

При переносе только `Submission/Settlement.unitypackage` в другой проект сначала установите **Unity UI 1.0.0** и **TextMeshPro 3.0.6** в Unity 2022.3.62f3. Пакет с ассетами не переносит зависимости из Package Manager. Импортируйте пакет без **TMP Examples & Extras**. Если в Console уже есть ошибки из `Assets/TextMesh Pro/Examples & Extras`, откройте полный проект из ZIP в новой папке. Для управления в проекте, куда импортирован пакет, выберите **Input Manager (Old)** или **Both** в Active Input Handling.
