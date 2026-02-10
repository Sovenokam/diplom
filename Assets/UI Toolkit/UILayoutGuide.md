# Руководство по расположению элементов в UI Toolkit

## Основные свойства для расположения элементов рядом

### 1. Горизонтальное расположение (слева направо)
```css
.container {
    flex-direction: row;  /* Элементы располагаются горизонтально */
    align-items: center;  /* Выравнивание по вертикали */
    justify-content: flex-start;  /* Выравнивание по горизонтали */
}
```

Варианты `justify-content`:
- `flex-start` - слева
- `center` - по центру
- `flex-end` - справа
- `space-between` - равномерно с промежутками
- `space-around` - равномерно с отступами по краям

Варианты `align-items`:
- `flex-start` - сверху
- `center` - по центру
- `flex-end` - снизу
- `stretch` - растянуть на всю высоту

### 2. Вертикальное расположение (сверху вниз)
```css
.container {
    flex-direction: column;  /* Элементы располагаются вертикально */
}
```

### 3. Отступы между элементами

**Вариант 1: Использовать margin на каждом элементе**
```css
.item {
    margin-right: 10px;  /* Отступ справа */
}
```

**Вариант 2: Использовать gap (если поддерживается)**
```css
.container {
    flex-direction: row;
    gap: 10px;  /* Отступ между всеми элементами */
}
```

## Примеры из вашего проекта

### Toolbar (кнопки рядом)
```css
.toolbar {
    flex-direction: row;  /* Кнопки идут горизонтально */
    align-items: center;  /* Выравнивание по вертикали */
    justify-content: flex-start;  /* Начинать слева */
}

.toolbar-button {
    margin-right: 10px;  /* Отступ между кнопками */
}
```

### Chapters List (главы справочника рядом)
```css
.chapters-list {
    flex-direction: row;  /* Главы идут горизонтально */
    align-items: center;  /* Выравнивание по центру */
    padding: 5px;
}
```

## Быстрое решение

Чтобы расположить элементы рядом, добавьте в CSS:

```css
.your-container {
    flex-direction: row;  /* Горизонтально */
    align-items: center;  /* По центру вертикально */
}

.your-item {
    margin-right: 10px;  /* Отступ между элементами */
}
```

Или в инлайн стилях в UXML:

```xml
<ui:VisualElement style="flex-direction: row; align-items: center;">
    <ui:Button text="Button 1" style="margin-right: 10px;" />
    <ui:Button text="Button 2" style="margin-right: 10px;" />
    <ui:Button text="Button 3" />
</ui:VisualElement>
```
