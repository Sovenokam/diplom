using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Класс для хранения данных справочника с разделением по главам
/// </summary>
[Serializable]
public class ReferenceBookData
{
    [Serializable]
    public class Chapter
    {
        public string title;
        public List<ReferenceItem> items;

        public Chapter(string chapterTitle)
        {
            title = chapterTitle;
            items = new List<ReferenceItem>();
        }
    }

    [Serializable]
    public class ReferenceItem
    {
        public string name;
        public string description;
        public string codeExample;

        public ReferenceItem(string itemName, string itemDescription, string example = "")
        {
            name = itemName;
            description = itemDescription;
            codeExample = example;
        }
    }

    public List<Chapter> chapters;

    public ReferenceBookData()
    {
        chapters = new List<Chapter>();
        InitializeDefaultData();
    }

    /// <summary>
    /// Инициализирует справочник с базовыми данными
    /// </summary>
    private void InitializeDefaultData()
    {

        var consoleChapter = new Chapter("Работа с консолью");
        consoleChapter.items.Add(new ReferenceItem(
            "print",
            "Выводит текст или значения переменных в консоль. Можно выводить несколько значений через запятую.",
            "print(\"Привет, мир!\")\nprint(\"Число:\", 42)\nx = 10\nprint(\"x = \", x)"
        ));
        consoleChapter.items.Add(new ReferenceItem(
            "input",
            "Запрашивает ввод данных у пользователя. Программа ждет, пока пользователь введет текст и нажмет Enter. Возвращает введенную строку.",
            "name = input(\"Введите имя: \")\nprint(\"Привет, \", name)\n\nage = input(\"Сколько лет? \")\nprint(\"Вам \", age, \" лет\")"
        ));
        chapters.Add(consoleChapter);

        var basicsChapter = new Chapter("Основы Python");
        basicsChapter.items.Add(new ReferenceItem(
            "Переменные",
            "Переменные используются для хранения данных. В Python не нужно объявлять тип переменной.",
            "x = 5\nname = \"Игрок\"\nprice = 10.5"
        ));
        basicsChapter.items.Add(new ReferenceItem(
            "Присваивание",
            "Для присваивания значения переменной используется знак =",
            "x = 5\ny = 10\nresult = x + y"
        ));
        basicsChapter.items.Add(new ReferenceItem(
            "Инкремент и декремент",
            "Для увеличения или уменьшения переменной на 1 используйте += 1 и -= 1.",
            "x = 10\nx += 1  # Увеличить x на 1 (x теперь равен 11)\nx -= 1  # Уменьшить x на 1 (x теперь равен 10)\n\n# Эквивалентно:\nx = x + 1  # Увеличить на 1\nx = x - 1  # Уменьшить на 1"
        ));
        basicsChapter.items.Add(new ReferenceItem(
            "Тернарный оператор",
            "Тернарный оператор позволяет присвоить одно из двух значений в зависимости от условия. Синтаксис: значение_если_истина if условие else значение_если_ложь",
            "x = 10\nresult = 5 if x <= 10 else 2  # Если x <= 10, то result = 5, иначе result = 2\n\n# Эквивалентно:\nif x <= 10:\n    result = 5\nelse:\n    result = 2"
        ));
        basicsChapter.items.Add(new ReferenceItem(
            "Комментарии",
            "Комментарии начинаются с символа # и помогают документировать код. Комментарии игнорируются при выполнении.",
            "# Это комментарий\nx = 10  # Переменная x равна 10\n# Комментарии можно использовать для объяснения кода"
        ));
        chapters.Add(basicsChapter);

        var conditionsChapter = new Chapter("Условные операторы");
        conditionsChapter.items.Add(new ReferenceItem(
            "if",
            "Условный оператор if выполняет код, если условие истинно. Не забывайте ставить двоеточие в конце условия!",
            "x = 5\nif x > 3:\n    print(\"x больше 3\")\n    MoveForward()"
        ));
        conditionsChapter.items.Add(new ReferenceItem(
            "else",
            "Блок else выполняется, если условие в if ложно.",
            "x = 5\nif x > 10:\n    MoveForward()\nelse:\n    MoveBackward()\n    print(\"x не больше 10\")"
        ));
        conditionsChapter.items.Add(new ReferenceItem(
            "elif",
            "elif используется для проверки дополнительных условий. Может быть несколько elif между if и else.",
            "x = 7\nif x > 10:\n    MoveForward()\n    print(\"Большое число\")\nelif x > 5:\n    MoveForward()\n    print(\"Среднее число\")\nelse:\n    MoveForward()\n    print(\"Маленькое число\")"
        ));
        chapters.Add(conditionsChapter);

        var loopsChapter = new Chapter("Циклы");
        loopsChapter.items.Add(new ReferenceItem(
            "for",
            "Цикл for повторяет код заданное количество раз. Используйте отступы для кода внутри цикла!",
            "for i in range(3):\n    MoveForward()\n    print(\"Шаг\", i)"
        ));
        loopsChapter.items.Add(new ReferenceItem(
            "range",
            "range создает последовательность чисел для цикла for. range(n) дает числа от 0 до n-1.",
            "range(5)        # 0, 1, 2, 3, 4\nrange(1, 5)      # 1, 2, 3, 4\nrange(0, 10, 2)  # 0, 2, 4, 6, 8\n\nfor i in range(5):\n    print(i)  # Выведет 0, 1, 2, 3, 4"
        ));
        loopsChapter.items.Add(new ReferenceItem(
            "while",
            "Цикл while повторяет код, пока условие истинно. Будьте осторожны - цикл может быть бесконечным!",
            "x = 5\nwhile x > 0:\n    MoveForward()\n    x = x - 1\n    print(\"Осталось шагов:\", x)"
        ));
        chapters.Add(loopsChapter);

        var operatorsChapter = new Chapter("Операторы");
        operatorsChapter.items.Add(new ReferenceItem(
            "Операторы сравнения",
            "Операторы сравнения: == (равно), != (не равно), < (меньше), > (больше), <= (меньше или равно), >= (больше или равно).",
            "x == 5   # Равно\nx != 5   # Не равно\nx < 10   # Меньше\nx > 0    # Больше\nx <= 10  # Меньше или равно\nx >= 0   # Больше или равно\n\nif x == 5:\n    print(\"x равен 5\")"
        ));
        operatorsChapter.items.Add(new ReferenceItem(
            "Логические операторы",
            "and (и), or (или), not (не) - логические операторы для комбинации условий.",
            "if x > 5 and x < 10:\n    print(\"x между 5 и 10\")\n\nif x == 0 or x == 10:\n    print(\"x равен 0 или 10\")\n\nif not x == 0:\n    print(\"x не равен 0\")"
        ));
        chapters.Add(operatorsChapter);

        var functionsChapter = new Chapter("Функции");
        functionsChapter.items.Add(new ReferenceItem(
            "def",
            "def используется для создания функций - блоков кода, которые можно вызывать многократно. Это позволяет не повторять один и тот же код.",
            "def move_square():\n    MoveForward()\n    MoveRight()\n    MoveBackward()\n    MoveLeft()\n\nmove_square()  # Вызов функции"
        ));
        functionsChapter.items.Add(new ReferenceItem(
            "Параметры функции",
            "Функции могут принимать параметры для гибкости. Параметры указываются в скобках при определении функции.",
            "def move_n_times(n):\n    for i in range(n):\n        MoveForward()\n        print(\"Шаг\", i + 1)\n\nmove_n_times(5)  # Движение 5 раз"
        ));
        functionsChapter.items.Add(new ReferenceItem(
            "Возврат значения",
            "Функция может возвращать значение с помощью return. После return выполнение функции прекращается.",
            "def add_numbers(a, b):\n    result = a + b\n    return result\n\nsum = add_numbers(5, 3)\nprint(sum)  # Выведет 8"
        ));
        chapters.Add(functionsChapter);

        var movementChapter = new Chapter("Движение игрока");
        movementChapter.items.Add(new ReferenceItem(
            "MoveForward",
            "Движение игрока вперед на один шаг.",
            "MoveForward()  # Движение вперед на 1 шаг"
        ));
        movementChapter.items.Add(new ReferenceItem(
            "MoveBackward",
            "Движение игрока назад на один шаг.",
            "MoveBackward()  # Движение назад на 1 шаг"
        ));
        movementChapter.items.Add(new ReferenceItem(
            "MoveLeft",
            "Движение игрока влево на один шаг.",
            "MoveLeft()  # Движение влево на 1 шаг"
        ));
        movementChapter.items.Add(new ReferenceItem(
            "MoveRight",
            "Движение игрока вправо на один шаг.",
            "MoveRight()  # Движение вправо на 1 шаг"
        ));
        chapters.Add(movementChapter);

        var playerChapter = new Chapter("Работа с игроком");
        playerChapter.items.Add(new ReferenceItem(
            "getIsPickUp",
            "Проверяет, есть ли возможность подобрать объект (монету). Возвращает True или False.",
            "MoveForward()\nif getIsPickUp():\n    PickUpMoney()\n    print(\"Монета подобрана!\")\nelse:\n    print(\"Рядом нет монет или нельзя подобрать\")"
        ));
        playerChapter.items.Add(new ReferenceItem(
            "PickUpMoney",
            "Подбирает монету, если она находится рядом. Всегда проверяйте getIsPickUp() перед вызовом!",
            "MoveForward()\nif getIsPickUp():\n    PickUpMoney()\n    print(\"Монета подобрана!\")\nelse:\n    MoveForward()"
        ));
        playerChapter.items.Add(new ReferenceItem(
            "GetOrange",
            "Проверяет, находится ли игрок на оранжевом блоке. Возвращает True или False. Важно: проверка происходит только после движения!",
            "MoveForward()  # Сначала движение\nif GetOrange():\n    print(\"Игрок на оранжевом блоке\")\n    # Получаем данные с плитки\n    first = GetFirst()\n    last = GetLast()\n    print(\"Данные:\", first, last)\nelse:\n    print(\"Игрок не на оранжевом блоке\")"
        ));
        playerChapter.items.Add(new ReferenceItem(
            "GetFirst",
            "Получает первый параметр из оранжевой плитки. Работает только если игрок находится на оранжевой плитке. Всегда проверяйте GetOrange() перед использованием!",
            "MoveForward()  # Сначала движение\nif GetOrange():\n    first = GetFirst()  # Получаем данные только на оранжевой плитке\n    print(\"Первый параметр:\", first)\n    if first > 5:\n        MoveForward()"
        ));
        playerChapter.items.Add(new ReferenceItem(
            "GetLast",
            "Получает последний параметр из оранжевой плитки. Работает только если игрок находится на оранжевой плитке. Всегда проверяйте GetOrange() перед использованием!",
            "MoveForward()  # Сначала движение\nif GetOrange():\n    last = GetLast()  # Получаем данные только на оранжевой плитке\n    print(\"Последний параметр:\", last)\n    if last == 0:\n        MoveBackward()"
        ));
        playerChapter.items.Add(new ReferenceItem(
            "SetPass",
            "Устанавливает пароль для разблокировки дверей или механизмов. Чаще всего пароль получают с оранжевой плитки через GetFirst() или GetLast().",
            "# Получение пароля с оранжевой плитки\nMoveForward()\nif GetOrange():\n    password = GetFirst()  # Пароль получен с плитки\n    SetPass(password)\n    print(\"Пароль установлен:\", password)\n\n# Или ввод пароля от пользователя\npassword_text = input(\"Введите пароль: \")\npassword = int(password_text)\nSetPass(password)"
        ));
        chapters.Add(playerChapter);

        var environmentChapter = new Chapter("Работа с окружением");
        environmentChapter.items.Add(new ReferenceItem(
            "Монетки",
            "Монетки можно подбирать с помощью PickUpMoney(). Всегда проверяйте наличие монет через getIsPickUp() перед подбором. Проверка происходит после движения.",
            "# Поиск и подбор монетки\nfor i in range(5):\n    MoveForward()  # Сначала движение\n    if getIsPickUp():  # Затем проверка\n        PickUpMoney()\n        print(\"Монета найдена!\")\n        break"
        ));
        environmentChapter.items.Add(new ReferenceItem(
            "Оранжевые плитки",
            "Оранжевые плитки можно обнаружить с помощью GetOrange(). Важно: проверка GetOrange() происходит только после движения! На оранжевой плитке можно получить данные через GetFirst() и GetLast().",
            "# Поиск оранжевой плитки и получение данных\nfor i in range(10):\n    MoveForward()  # Сначала движение\n    if GetOrange():  # Затем проверка (после движения!)\n        print(\"Оранжевая плитка найдена!\")\n        # Получаем данные с плитки\n        first = GetFirst()\n        last = GetLast()\n        print(\"Данные с плитки:\", first, last)\n        # Используем данные (например, для пароля)\n        SetPass(first)\n        break"
        ));
        environmentChapter.items.Add(new ReferenceItem(
            "Пароли и механизмы",
            "Используйте SetPass() для установки паролей и разблокировки механизмов. Пароль обычно получают с оранжевой плитки через GetFirst() или GetLast(). Помните: сначала движение, потом проверка GetOrange(), затем получение данных.",
            "# Получение пароля с оранжевой плитки\nMoveForward()  # Сначала движение\nif GetOrange():  # Проверка после движения\n    password = GetFirst()  # Получаем пароль с плитки\n    SetPass(password)\n    print(\"Пароль установлен:\", password)\n\n# Или получение пароля от пользователя\npassword_text = input(\"Введите пароль для двери: \")\npassword = int(password_text)\nSetPass(password)\nprint(\"Дверь открыта!\")"
        ));
        chapters.Add(environmentChapter);
    }

    /// <summary>
    /// Получает количество глав
    /// </summary>
    public int GetChapterCount()
    {
        return chapters != null ? chapters.Count : 0;
    }

    /// <summary>
    /// Получает главу по индексу
    /// </summary>
    public Chapter GetChapter(int index)
    {
        if (chapters == null || index < 0 || index >= chapters.Count)
            return null;
        return chapters[index];
    }

    /// <summary>
    /// Получает название главы по индексу
    /// </summary>
    public string GetChapterTitle(int index)
    {
        var chapter = GetChapter(index);
        return chapter != null ? chapter.title : "";
    }
}
