using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using PythonGames.TextEditor;

namespace PythonGames
{
    /// <summary>
    /// Компонент для выполнения Python кода из редактора на объекте Player
    /// </summary>
    public class PythonExecutor : MonoBehaviour
    {
        [Header("Ссылки")]
        [SerializeField] private PythonTextEditorSimple textEditor;
        [SerializeField] private Player player;
        public GameObject CompleteLevelPanel;

        [Header("Настройки выполнения")]
        [SerializeField] private Key executeKey = Key.F5;
        [SerializeField] private bool executeOnStart = false;

        private PythonInterpreter _interpreter;

        /// <summary>
        /// Словарь для хранения пользовательских функций (имя функции -> строки тела функции)
        /// </summary>
        private Dictionary<string, string[]> _userFunctions = new Dictionary<string, string[]>();

        /// <summary>
        /// Обертка для хранения текущей строки (для работы с корутинами)
        /// </summary>
        private class LineCounter
        {
            public int Value { get; set; }
            public LineCounter(int initialValue) { Value = initialValue; }
        }

        private void Awake()
        {
            if (player == null)
                player = FindFirstObjectByType<Player>();

            if (player == null)
            {
                Debug.LogError("PythonExecutor: Player не найден!");
                return;
            }

            _interpreter = new PythonInterpreter(player, textEditor);

            PythonEditorUIToolkit uiToolkitConsole = FindFirstObjectByType<PythonEditorUIToolkit>();
            if (uiToolkitConsole != null)
            {
                _interpreter.SetUIToolkitConsole(uiToolkitConsole);
            }

            if (textEditor != null && textEditor.Console != null)
            {
                textEditor.ClearConsole();
            }
        }

        private void Start()
        {
            if (executeOnStart && textEditor != null)
            {
                ExecuteCode();
            }
            Player play = FindFirstObjectByType<Player>();
            if (play != null)
            {
                player = play.GetComponent<Player>();
            }
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard[executeKey].wasPressedThisFrame && textEditor != null)
            {
                ExecuteCode();
            }
        }

        /// <summary>
        /// Выполняет код из редактора
        /// </summary>
        public void ExecuteCode()
        {
            if (textEditor == null || _interpreter == null)
            {
                Debug.LogError("PythonExecutor: Редактор или интерпретатор не инициализирован!");
                return;
            }

            string code = textEditor.GetCode();
            if (string.IsNullOrWhiteSpace(code))
            {
                Debug.LogWarning("PythonExecutor: Код пуст!");
                return;
            }

            StopAllCoroutines();
            
            Debug.Log("PythonExecutor: Выполнение кода...");
            StartCoroutine(ExecuteCodeCoroutine(code));
        }

        /// <summary>
        /// Выполняет переданный код
        /// </summary>
        public void ExecuteCode(string code)
        {
            if (_interpreter == null)
            {
                Debug.LogError("PythonExecutor: Интерпретатор не инициализирован!");
                return;
            }

            if (string.IsNullOrWhiteSpace(code))
            {
                Debug.LogWarning("PythonExecutor: Код пуст!");
                return;
            }

            StopAllCoroutines();
            
            StartCoroutine(ExecuteCodeCoroutine(code));
        }

        /// <summary>
        /// Корутина для выполнения кода с ожиданием завершения корутин Player
        /// (Версия для Python.NET - выполнение в отдельном потоке)
        /// </summary>
        private System.Collections.IEnumerator ExecuteCodeCoroutine(string code)
        {
            if (string.IsNullOrWhiteSpace(code)) yield break;

            Debug.Log("PythonExecutor: Начинаем выполнение через Python.NET");

            if (textEditor != null && textEditor.Console != null)
            {
                textEditor.ClearConsole();
            }

            if (player != null)
            {
                player.ClearMoveQueue();
            }

            bool pythonFinished = false;
            bool pythonError = false;
            string errorMessage = "";

            System.Threading.Thread pythonThread = new System.Threading.Thread(() =>
            {
                try
                {
                    _interpreter.Execute(code);
                    pythonFinished = true;
                }
                catch (System.Exception e)
                {
                    pythonError = true;
                    errorMessage = e.Message;
                    if (e.InnerException != null)
                    {
                        errorMessage += "\nВнутренняя ошибка: " + e.InnerException.Message;
                    }
                }
            });

            pythonThread.Start();

            while (!pythonFinished && !pythonError)
            {
                yield return null;
            }

            if (pythonError)
            {
                Debug.LogError($"PythonExecutor: Ошибка выполнения Python кода:");
                Debug.LogError(errorMessage);
                StartCoroutine(HighlightEditorError());
                yield break;
            }

            Debug.Log("PythonExecutor: Python код выполнен");

            yield return new WaitForSeconds(0.3f);

            if (player != null)
            {
                int maxWaitFrames = 1000;
                int waitedFrames = 0;
                
                while (player.IsMoving && waitedFrames < maxWaitFrames)
                {
                    yield return null;
                    waitedFrames++;
                }
                
                if (waitedFrames >= maxWaitFrames)
                {
                    Debug.LogWarning("PythonExecutor: Превышено время ожидания анимаций");
                }
            }

            Debug.Log("PythonExecutor: Все команды выполнены");

            yield return StartCoroutine(CheckExecutionResult());
        }

        private System.Collections.IEnumerator ExecuteCodeCoroutineOld(string code)
        {
            if (string.IsNullOrWhiteSpace(code)) yield break;

            _userFunctions.Clear();

            string[] lines = code.Split(new[] { "\r\n", "\r", "\n" }, System.StringSplitOptions.None);

            int[] indentLevels = new int[lines.Length];
            for (int i = 0; i < lines.Length; i++)
            {
                indentLevels[i] = GetIndentLevel(lines[i]);
            }
            
            int currentLine = 0;
            while (currentLine < lines.Length)
            {
                string line = lines[currentLine].Trim();

                if (string.IsNullOrEmpty(line) || line.StartsWith("#"))
                {
                    currentLine++;
                    continue;
                }

                if (line.StartsWith("for "))
                {
                    var lineCounter = new LineCounter(currentLine);
                    yield return StartCoroutine(ExecuteForLoop(lines, indentLevels, lineCounter));
                    currentLine = lineCounter.Value;
                    continue;
                }

                if (line.StartsWith("while "))
                {
                    var lineCounter = new LineCounter(currentLine);
                    yield return StartCoroutine(ExecuteWhileLoop(lines, indentLevels, lineCounter));
                    currentLine = lineCounter.Value;
                    continue;
                }

                if (line.StartsWith("if ") || line.StartsWith("elif ") || line == "else:")
                {
                    var lineCounter = new LineCounter(currentLine);
                    yield return StartCoroutine(ExecuteIfStatement(lines, indentLevels, lineCounter));
                    currentLine = lineCounter.Value;
                    continue;
                }

                if (line.StartsWith("def "))
                {

                    var match = System.Text.RegularExpressions.Regex.Match(line, @"def\s+(\w+)\s*\(([^)]*)\)\s*:");
                    if (match.Success)
                    {
                        string funcName = match.Groups[1].Value;
                        int functionIndent = indentLevels[currentLine];

                        List<string> functionBody = new List<string>();
                        currentLine++;
                        while (currentLine < lines.Length && 
                               (string.IsNullOrWhiteSpace(lines[currentLine]) || 
                                indentLevels[currentLine] > functionIndent))
                        {
                            functionBody.Add(lines[currentLine]);
                            currentLine++;
                        }

                        _userFunctions[funcName] = functionBody.ToArray();
                    }
                    else
                    {

                        int functionIndent = indentLevels[currentLine];
                        currentLine++;
                        while (currentLine < lines.Length && 
                               (string.IsNullOrWhiteSpace(lines[currentLine]) || 
                                indentLevels[currentLine] > functionIndent))
                        {
                            currentLine++;
                        }
                    }
                    continue;
                }

                if (line.Contains("=") && !line.Contains("==") && !line.Contains("!=") && !line.Contains("<=") && !line.Contains(">="))
                {

                    try
                    {
                        _interpreter.ExecuteLine(line);
                    }
                    catch (System.Exception e)
                    {
                        Debug.LogError($"Ошибка присваивания на строке {currentLine + 1}: {e.Message}");
                        yield break;
                    }
                    currentLine++;
                    continue;
                }

                var functionCallMatch = System.Text.RegularExpressions.Regex.Match(line, @"(\w+)\s*\(([^)]*)\)");
                if (functionCallMatch.Success)
                {
                    string funcName = functionCallMatch.Groups[1].Value;

                    if (_userFunctions.ContainsKey(funcName))
                    {

                        yield return StartCoroutine(ExecuteUserFunction(funcName, indentLevels));
                        currentLine++;
                        continue;
                    }
                }

                if (!CheckVariablesInLine(line))
                {

                    StartCoroutine(HighlightEditorError());
                    yield break;
                }

                bool isMovementCall = IsMovementMethodCall(line);

                try
                {
                    _interpreter.ExecuteLine(line);
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"Ошибка на строке {currentLine + 1}: {e.Message}");
                    yield break;
                }

                if (isMovementCall && player != null)
                {
                    yield return new WaitWhile(() => player.IsMoving);

                    yield return new WaitForSeconds(0.1f);
                }
                else
                {

                    yield return null;
                }

                currentLine++;
            }

            Debug.Log("PythonExecutor: Код выполнен.");

            yield return StartCoroutine(CheckExecutionResult());
        }

        /// <summary>
        /// Проверяет результат выполнения кода и обрабатывает завершение игры
        /// </summary>
        private System.Collections.IEnumerator CheckExecutionResult()
        {
            if (player == null)
            {
                Debug.LogWarning("PythonExecutor: Player не найден для проверки результата!");
                yield break;
            }

            bool isFinished = player.getFinished();
            
            if (isFinished)
            {
                Debug.Log("PythonExecutor: Игра завершена успешно!");
                CompleteLevelPanel.SetActive(true);
            }
            else
            {
                Debug.Log("PythonExecutor: Игра не завершена...");
                yield return new WaitForSeconds(1f);
            }
        }

        /// <summary>
        /// Получает уровень отступа строки
        /// </summary>
        private int GetIndentLevel(string line)
        {
            int indent = 0;
            foreach (char c in line)
            {
                if (c == ' ' || c == '\t')
                    indent++;
                else
                    break;
            }
            return indent;
        }

        /// <summary>
        /// Выполняет цикл for построчно с ожиданием корутин
        /// </summary>
        private System.Collections.IEnumerator ExecuteForLoop(string[] lines, int[] indentLevels, LineCounter lineCounter)
        {
            int currentLine = lineCounter.Value;
            string forLine = lines[currentLine].Trim();
            var match = System.Text.RegularExpressions.Regex.Match(forLine, @"for\s+(\w+)\s+in\s+(.+)");
            if (!match.Success)
            {
                lineCounter.Value = currentLine + 1;
                yield break;
            }

            string varName = match.Groups[1].Value;
            string iterableExpr = match.Groups[2].Value.TrimEnd(':').Trim();

            object iterable = _interpreter.EvaluateExpression(iterableExpr);
            if (iterable == null)
            {
                Debug.LogWarning($"PythonExecutor: Не удалось вычислить итерируемый объект: {iterableExpr}");
                lineCounter.Value = currentLine + 1;
                yield break;
            }

            System.Collections.IEnumerable items = null;
            if (iterable is System.Collections.IEnumerable)
            {
                items = (System.Collections.IEnumerable)iterable;
            }
            else
            {
                Debug.LogWarning($"PythonExecutor: Объект {iterableExpr} не является итерируемым (тип: {iterable.GetType()})");
                lineCounter.Value = currentLine + 1;
                yield break;
            }

            if (items == null)
            {
                Debug.LogWarning($"PythonExecutor: Не удалось преобразовать {iterableExpr} в IEnumerable");
                lineCounter.Value = currentLine + 1;
                yield break;
            }

            int loopIndent = indentLevels[currentLine];
            int loopStartLine = currentLine;

            foreach (var item in items)
            {

                _interpreter.SetVariable(varName, item);

                currentLine = loopStartLine + 1;
                while (currentLine < lines.Length)
                {

                    if (string.IsNullOrWhiteSpace(lines[currentLine]) || lines[currentLine].Trim().StartsWith("#"))
                    {
                        currentLine++;
                        continue;
                    }

                    if (indentLevels[currentLine] <= loopIndent)
                        break;

                    string bodyLine = lines[currentLine].Trim();

                    if (bodyLine.StartsWith("for "))
                    {
                        var nestedCounter = new LineCounter(currentLine);
                        yield return StartCoroutine(ExecuteForLoop(lines, indentLevels, nestedCounter));
                        currentLine = nestedCounter.Value;
                        continue;
                    }
                    if (bodyLine.StartsWith("while "))
                    {
                        var nestedCounter = new LineCounter(currentLine);
                        yield return StartCoroutine(ExecuteWhileLoop(lines, indentLevels, nestedCounter));
                        currentLine = nestedCounter.Value;
                        continue;
                    }
                    if (bodyLine.StartsWith("if ") || bodyLine.StartsWith("elif ") || bodyLine == "else:")
                    {
                        var nestedCounter = new LineCounter(currentLine);
                        yield return StartCoroutine(ExecuteIfStatement(lines, indentLevels, nestedCounter));
                        currentLine = nestedCounter.Value;
                        continue;
                    }

                    if (!CheckVariablesInLine(bodyLine))
                    {

                        StartCoroutine(HighlightEditorError());
                        yield break;
                    }

                    if (bodyLine.Contains("=") && !bodyLine.Contains("==") && !bodyLine.Contains("!=") && !bodyLine.Contains("<=") && !bodyLine.Contains(">="))
                    {

                        try
                        {
                            _interpreter.ExecuteLine(bodyLine);
                        }
                        catch (System.Exception e)
                        {
                            Debug.LogError($"Ошибка присваивания на строке {currentLine + 1}: {e.Message}");
                            yield break;
                        }
                        currentLine++;
                        continue;
                    }

                    var functionCallMatch = System.Text.RegularExpressions.Regex.Match(bodyLine, @"(\w+)\s*\(([^)]*)\)");
                    if (functionCallMatch.Success)
                    {
                        string funcName = functionCallMatch.Groups[1].Value;

                        if (_userFunctions.ContainsKey(funcName))
                        {

                            yield return StartCoroutine(ExecuteUserFunction(funcName, indentLevels));

                            yield return new WaitForSeconds(0.1f);
                            currentLine++;
                            continue;
                        }
                    }

                    bool isMovementCall = IsMovementMethodCall(bodyLine);
                    try
                    {
                        _interpreter.ExecuteLine(bodyLine);
                    }
                    catch (System.Exception e)
                    {
                        Debug.LogError($"Ошибка на строке {currentLine + 1}: {e.Message}");
                        yield break;
                    }

                    if (isMovementCall && player != null)
                    {
                        yield return new WaitWhile(() => player.IsMoving);

                        yield return new WaitForSeconds(0.1f);
                    }
                    else
                    {
                        yield return null;
                    }

                    currentLine++;
                }
            }

            while (currentLine < lines.Length && 
                   (string.IsNullOrWhiteSpace(lines[currentLine]) || 
                    indentLevels[currentLine] > loopIndent))
            {
                currentLine++;
            }

            lineCounter.Value = currentLine;
        }

        /// <summary>
        /// Выполняет цикл while построчно с ожиданием корутин
        /// </summary>
        private System.Collections.IEnumerator ExecuteWhileLoop(string[] lines, int[] indentLevels, LineCounter lineCounter)
        {
            int currentLine = lineCounter.Value;

            string remainingCode = string.Join("\n", lines, currentLine, lines.Length - currentLine);
            _interpreter.Execute(remainingCode);

            int whileIndent = indentLevels[currentLine];
            currentLine++;
            while (currentLine < lines.Length && 
                   (string.IsNullOrWhiteSpace(lines[currentLine]) || 
                    indentLevels[currentLine] > whileIndent))
            {
                currentLine++;
            }
            lineCounter.Value = currentLine;
            yield break;
        }

        /// <summary>
        /// Выполняет условный оператор if построчно с ожиданием корутин
        /// </summary>
        private System.Collections.IEnumerator ExecuteIfStatement(string[] lines, int[] indentLevels, LineCounter lineCounter)
        {
            int currentLine = lineCounter.Value;
            string ifLine = lines[currentLine].Trim();

            string condition = "";
            if (ifLine.StartsWith("if "))
            {
                condition = ifLine.Substring(3).TrimEnd(':').Trim();
            }
            else if (ifLine.StartsWith("elif "))
            {
                condition = ifLine.Substring(5).TrimEnd(':').Trim();
            }
            else if (ifLine == "else:")
            {

                condition = "True";
            }

            bool conditionResult = false;
            try
            {
                conditionResult = _interpreter.EvaluateCondition(condition);
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"Ошибка при вычислении условия на строке {currentLine + 1}: {ex.Message}");
                lineCounter.Value = currentLine + 1;
                yield break;
            }

            int ifIndent = indentLevels[currentLine];

            if (conditionResult)
            {

                currentLine++;
                while (currentLine < lines.Length)
                {
                    if (string.IsNullOrWhiteSpace(lines[currentLine]) || lines[currentLine].Trim().StartsWith("#"))
                    {
                        currentLine++;
                        continue;
                    }

                    if (indentLevels[currentLine] <= ifIndent)
                    {

                        string nextLine = lines[currentLine].Trim();
                        if (nextLine.StartsWith("elif ") || nextLine == "else:")
                        {

                            while (currentLine < lines.Length)
                            {
                                if (string.IsNullOrWhiteSpace(lines[currentLine]) || lines[currentLine].Trim().StartsWith("#"))
                                {
                                    currentLine++;
                                    continue;
                                }
                                if (indentLevels[currentLine] <= ifIndent && 
                                    !lines[currentLine].Trim().StartsWith("elif ") && 
                                    lines[currentLine].Trim() != "else:")
                                    break;
                                currentLine++;
                            }
                        }
                        break;
                    }

                    string bodyLine = lines[currentLine].Trim();

                    if (bodyLine.StartsWith("for "))
                    {
                        var nestedCounter = new LineCounter(currentLine);
                        yield return StartCoroutine(ExecuteForLoop(lines, indentLevels, nestedCounter));
                        currentLine = nestedCounter.Value;
                        continue;
                    }
                    if (bodyLine.StartsWith("while "))
                    {
                        var nestedCounter = new LineCounter(currentLine);
                        yield return StartCoroutine(ExecuteWhileLoop(lines, indentLevels, nestedCounter));
                        currentLine = nestedCounter.Value;
                        continue;
                    }
                    if (bodyLine.StartsWith("if ") || bodyLine.StartsWith("elif ") || bodyLine == "else:")
                    {
                        var nestedCounter = new LineCounter(currentLine);
                        yield return StartCoroutine(ExecuteIfStatement(lines, indentLevels, nestedCounter));
                        currentLine = nestedCounter.Value;
                        continue;
                    }

                    if (!CheckVariablesInLine(bodyLine))
                    {

                        StartCoroutine(HighlightEditorError());
                        yield break;
                    }

                    if (bodyLine.Contains("=") && !bodyLine.Contains("==") && !bodyLine.Contains("!=") && !bodyLine.Contains("<=") && !bodyLine.Contains(">="))
                    {

                        try
                        {
                            _interpreter.ExecuteLine(bodyLine);
                        }
                        catch (System.Exception e)
                        {
                            Debug.LogError($"Ошибка присваивания на строке {currentLine + 1}: {e.Message}");
                            yield break;
                        }
                        currentLine++;
                        continue;
                    }

                    var functionCallMatch = System.Text.RegularExpressions.Regex.Match(bodyLine, @"(\w+)\s*\(([^)]*)\)");
                    if (functionCallMatch.Success)
                    {
                        string funcName = functionCallMatch.Groups[1].Value;

                        if (_userFunctions.ContainsKey(funcName))
                        {

                            yield return StartCoroutine(ExecuteUserFunction(funcName, indentLevels));

                            yield return new WaitForSeconds(0.1f);
                            currentLine++;
                            continue;
                        }
                    }

                    bool isMovementCall = IsMovementMethodCall(bodyLine);
                    try
                    {
                        _interpreter.ExecuteLine(bodyLine);
                    }
                    catch (System.Exception e)
                    {
                        Debug.LogError($"Ошибка на строке {currentLine + 1}: {e.Message}");
                        yield break;
                    }

                    if (isMovementCall && player != null)
                    {
                        yield return new WaitWhile(() => player.IsMoving);

                        yield return new WaitForSeconds(0.1f);
                    }
                    else
                    {
                        yield return null;
                    }

                    currentLine++;
                }
            }
            else
            {

                currentLine++;
                while (currentLine < lines.Length)
                {
                    if (string.IsNullOrWhiteSpace(lines[currentLine]) || lines[currentLine].Trim().StartsWith("#"))
                    {
                        currentLine++;
                        continue;
                    }

                    if (indentLevels[currentLine] <= ifIndent)
                    {
                        string nextLine = lines[currentLine].Trim();
                        if (nextLine.StartsWith("elif "))
                        {

                            var elifCounter = new LineCounter(currentLine);
                            yield return StartCoroutine(ExecuteIfStatement(lines, indentLevels, elifCounter));
                            currentLine = elifCounter.Value;
                            lineCounter.Value = currentLine;
                            yield break;
                        }
                        if (nextLine == "else:")
                        {

                            var elseCounter = new LineCounter(currentLine);
                            yield return StartCoroutine(ExecuteIfStatement(lines, indentLevels, elseCounter));
                            currentLine = elseCounter.Value;
                            lineCounter.Value = currentLine;
                            yield break;
                        }
                        break;
                    }
                    currentLine++;
                }
            }

            lineCounter.Value = currentLine;
        }

        /// <summary>
        /// Выполняет пользовательскую функцию построчно с ожиданием корутин
        /// </summary>
        private System.Collections.IEnumerator ExecuteUserFunction(string functionName, int[] indentLevels)
        {
            if (!_userFunctions.ContainsKey(functionName))
                yield break;

            string[] functionBody = _userFunctions[functionName];

            int baseIndent = 0;
            foreach (string bodyLine in functionBody)
            {
                if (!string.IsNullOrWhiteSpace(bodyLine))
                {
                    baseIndent = GetIndentLevel(bodyLine);
                    break;
                }
            }

            int[] bodyIndentLevels = new int[functionBody.Length];
            for (int i = 0; i < functionBody.Length; i++)
            {
                bodyIndentLevels[i] = GetIndentLevel(functionBody[i]) - baseIndent;
            }

            int bodyLineIndex = 0;
            while (bodyLineIndex < functionBody.Length)
            {
                string line = functionBody[bodyLineIndex].Trim();

                if (string.IsNullOrEmpty(line) || line.StartsWith("#"))
                {
                    bodyLineIndex++;
                    continue;
                }

                if (line.StartsWith("for "))
                {
                    var lineCounter = new LineCounter(bodyLineIndex);
                    yield return StartCoroutine(ExecuteForLoop(functionBody, bodyIndentLevels, lineCounter));
                    bodyLineIndex = lineCounter.Value;
                    continue;
                }

                if (line.StartsWith("while "))
                {
                    var lineCounter = new LineCounter(bodyLineIndex);
                    yield return StartCoroutine(ExecuteWhileLoop(functionBody, bodyIndentLevels, lineCounter));
                    bodyLineIndex = lineCounter.Value;
                    continue;
                }

                if (line.StartsWith("if ") || line.StartsWith("elif ") || line == "else:")
                {
                    var lineCounter = new LineCounter(bodyLineIndex);
                    yield return StartCoroutine(ExecuteIfStatement(functionBody, bodyIndentLevels, lineCounter));
                    bodyLineIndex = lineCounter.Value;
                    continue;
                }

                var functionCallMatch = System.Text.RegularExpressions.Regex.Match(line, @"(\w+)\s*\(([^)]*)\)");
                if (functionCallMatch.Success)
                {
                    string nestedFuncName = functionCallMatch.Groups[1].Value;
                    if (_userFunctions.ContainsKey(nestedFuncName))
                    {
                        yield return StartCoroutine(ExecuteUserFunction(nestedFuncName, bodyIndentLevels));
                        bodyLineIndex++;
                        continue;
                    }
                }

                if (!CheckVariablesInLine(line))
                {

                    StartCoroutine(HighlightEditorError());
                    yield break;
                }

                if (line.Contains("=") && !line.Contains("==") && !line.Contains("!=") && !line.Contains("<=") && !line.Contains(">="))
                {

                    try
                    {
                        _interpreter.ExecuteLine(line);
                    }
                    catch (System.Exception e)
                    {
                        Debug.LogError($"Ошибка присваивания в функции {functionName} на строке {bodyLineIndex + 1}: {e.Message}");
                        yield break;
                    }
                    bodyLineIndex++;
                    continue;
                }

                bool isMovementCall = IsMovementMethodCall(line);
                try
                {
                    _interpreter.ExecuteLine(line);
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"Ошибка в функции {functionName} на строке {bodyLineIndex + 1}: {e.Message}");
                    yield break;
                }

                if (isMovementCall && player != null)
                {
                    yield return new WaitWhile(() => player.IsMoving);

                    yield return new WaitForSeconds(0.1f);
                }
                else
                {
                    yield return null;
                }

                bodyLineIndex++;
            }
        }

        /// <summary>
        /// Проверяет, является ли строка вызовом метода движения
        /// </summary>
        private bool IsMovementMethodCall(string line)
        {
            if (string.IsNullOrEmpty(line)) return false;

            if (line.StartsWith("MoveForward(") || 
                line.StartsWith("MoveBackward(") || 
                line.StartsWith("MoveLeft(") || 
                line.StartsWith("MoveRight("))
            {
                return true;
            }

            if (line.Contains("player.MoveForward(") || 
                line.Contains("player.MoveBackward(") || 
                line.Contains("player.MoveLeft(") || 
                line.Contains("player.MoveRight("))
            {
                return true;
            }
            
            return false;
        }

        /// <summary>
        /// Проверяет синтаксис кода на наличие ошибок
        /// </summary>
        private bool ValidateCodeSyntax(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
                return true;

            try
            {

                string[] lines = code.Split(new[] { "\r\n", "\r", "\n" }, System.StringSplitOptions.None);
                
                for (int lineIndex = 0; lineIndex < lines.Length; lineIndex++)
                {
                    string line = lines[lineIndex];
                    string trimmedLine = line.Trim();

                    if (string.IsNullOrEmpty(trimmedLine) || trimmedLine.StartsWith("#"))
                        continue;

                    int openParens = 0, closeParens = 0;
                    int openBrackets = 0, closeBrackets = 0;
                    int openBraces = 0, closeBraces = 0;
                    bool inString = false;
                    char stringChar = '\0';

                    foreach (char c in line)
                    {
                        if (!inString && (c == '"' || c == '\''))
                        {
                            inString = true;
                            stringChar = c;
                        }
                        else if (inString && c == stringChar)
                        {
                            inString = false;
                        }
                        else if (!inString)
                        {
                            if (c == '(') openParens++;
                            else if (c == ')') closeParens++;
                            else if (c == '[') openBrackets++;
                            else if (c == ']') closeBrackets++;
                            else if (c == '{') openBraces++;
                            else if (c == '}') closeBraces++;
                        }
                    }

                    if (openParens != closeParens || openBrackets != closeBrackets || openBraces != closeBraces)
                    {
                        Debug.LogError($"PythonExecutor: Ошибка синтаксиса - незакрытые скобки в строке {lineIndex + 1}: {trimmedLine}");
                        return false;
                    }

                    if (trimmedLine.Contains("```") || (trimmedLine.Contains("'''") && !trimmedLine.StartsWith("#")))
                    {
                        Debug.LogError($"PythonExecutor: Ошибка синтаксиса - недопустимые символы в строке {lineIndex + 1}: {trimmedLine}");
                        return false;
                    }

                    if ((trimmedLine.StartsWith("if ") || trimmedLine.StartsWith("elif ")) && trimmedLine.Contains("=") && !trimmedLine.Contains("==") && !trimmedLine.Contains("!=") && !trimmedLine.Contains("<=") && !trimmedLine.Contains(">="))
                    {
                        Debug.LogError($"PythonExecutor: Ошибка синтаксиса - используйте '==' для сравнения вместо '=' в строке {lineIndex + 1}: {trimmedLine}");
                        return false;
                    }

                    if (!IsValidPythonLine(trimmedLine))
                    {
                        Debug.LogError($"PythonExecutor: Ошибка синтаксиса - недопустимые символы в строке {lineIndex + 1}: {trimmedLine}");
                        return false;
                    }
                }

                return true;
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"PythonExecutor: Ошибка при проверке синтаксиса: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Проверяет, является ли строка валидной командой Python
        /// </summary>
        private bool IsValidPythonLine(string line)
        {
            if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#"))
                return true;

            int commentIndex = line.IndexOf('#');
            if (commentIndex >= 0)
            {
                line = line.Substring(0, commentIndex).Trim();
                if (string.IsNullOrEmpty(line))
                    return true;
            }

            string noSpaces = line.Replace(" ", "").Replace("\t", "");

            var validPatterns = new System.Text.RegularExpressions.Regex[]
            {

                new System.Text.RegularExpressions.Regex(@"^[a-zA-Z_][a-zA-Z0-9_]*\s*\([^)]*\)\s*$"),

                new System.Text.RegularExpressions.Regex(@"^[a-zA-Z_][a-zA-Z0-9_]*\.[a-zA-Z_][a-zA-Z0-9_]*\s*(\([^)]*\))?\s*$"),

                new System.Text.RegularExpressions.Regex(@"^[a-zA-Z_][a-zA-Z0-9_.]*\s*=\s*.+$"),

                new System.Text.RegularExpressions.Regex(@"^if\s+.+:\s*$"),

                new System.Text.RegularExpressions.Regex(@"^elif\s+.+:\s*$"),

                new System.Text.RegularExpressions.Regex(@"^else:\s*$"),

                new System.Text.RegularExpressions.Regex(@"^for\s+[a-zA-Z_][a-zA-Z0-9_]*\s+in\s+.+:\s*$"),

                new System.Text.RegularExpressions.Regex(@"^while\s+.+:\s*$"),

                new System.Text.RegularExpressions.Regex(@"^def\s+[a-zA-Z_][a-zA-Z0-9_]*\s*\([^)]*\):\s*$"),

                new System.Text.RegularExpressions.Regex(@"^[a-zA-Z_0-9.()+\-*/%<>=!]+$")
            };

            foreach (var pattern in validPatterns)
            {
                if (pattern.IsMatch(line))
                {

                    var functionCallMatch = System.Text.RegularExpressions.Regex.Match(line, @"^([a-zA-Z_][a-zA-Z0-9_]*\s*\([^)]*\))\s*(.*)$");
                    if (functionCallMatch.Success)
                    {
                        string afterFunction = functionCallMatch.Groups[2].Value.Trim();

                        if (!string.IsNullOrEmpty(afterFunction) && !afterFunction.StartsWith("#"))
                        {
                            return false;
                        }
                    }
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Проверяет использование переменных в строке кода
        /// </summary>
        private bool CheckVariablesInLine(string line)
        {
            if (string.IsNullOrWhiteSpace(line) || line.Trim().StartsWith("#"))
                return true;

            if (line.Trim().StartsWith("def "))
                return true;

            if (line.Contains("=") && !line.Contains("==") && !line.Contains("!=") && !line.Contains("<=") && !line.Contains(">="))
                return true;

            if (line.Trim().StartsWith("for "))
                return true;

            string expression = line.Trim();

            if (expression.StartsWith("if "))
                expression = expression.Substring(3).TrimEnd(':').Trim();
            else if (expression.StartsWith("while "))
                expression = expression.Substring(6).TrimEnd(':').Trim();
            else if (expression.StartsWith("elif "))
                expression = expression.Substring(5).TrimEnd(':').Trim();
            else if (expression == "else:")
                return true;

            var variableNames = _interpreter.ExtractVariableNames(expression);

            foreach (string varName in variableNames)
            {
                if (!_interpreter.HasVariable(varName))
                {
                    Debug.LogError($"PythonExecutor: Переменная '{varName}' не инициализирована на строке: {line}");
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Подсвечивает редактор красным на 10 секунд при ошибке
        /// </summary>
        private System.Collections.IEnumerator HighlightEditorError()
        {
            if (textEditor == null)
                yield break;

            Color originalColor = textEditor.GetDefaultBackgroundColor();

            Color errorColor = new Color(0.8f, 0.2f, 0.2f, 0.95f);
            textEditor.SetBackgroundColor(errorColor);

            Debug.LogError("PythonExecutor: Обнаружены ошибки в коде! Редактор подсвечен красным.");

            yield return new WaitForSeconds(10f);

            textEditor.SetBackgroundColor(originalColor);
        }
    }
}

