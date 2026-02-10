# Python Text Editor (Runtime Asset)

В набор входит компонент `PythonTextEditor`, подсветчик `PythonSyntaxHighlighter`,
а также настраиваемая тема `PythonSyntaxTheme`. Компонент можно добавить на любой
`RectTransform` внутри Canvas – он сам создаст UI, если не заданы ссылки.

## Быстрый старт

1. В сцене создайте Canvas и EventSystem (если их ещё нет).
2. Добавьте пустой `RectTransform` (например, UI → Panel) и растяните до нужного размера.
3. Повесьте на объект компонент `PythonTextEditor`.
4. В инспекторе назначьте `DefaultPythonTheme` или свою тему.
5. Нажмите Play – появится текстовый редактор с подсветкой Python, поддержкой табуляции и авто-отступов.

### Дополнительно

- Чтобы использовать собственную компоновку, отключите `autoCreateUI` и укажите ссылки на
  `TMP_InputField`, `HighlightLayer` и `Viewport`.
- Тема контролирует цвета, размер шрифта, паддинги и ширину табуляции. Создайте копию
  `PythonSyntaxTheme` через контекстное меню `Create/Python Editor/Syntax Theme`.

