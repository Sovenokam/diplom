using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;
using Python.Runtime;
using System.Threading;

namespace PythonGames
{
    /// <summary>
    /// Интерпретатор Python на основе Python.NET для выполнения кода и вызова методов Unity объектов
    /// </summary>
    public class PythonInterpreter
    {
        private Dictionary<string, object> _variables = new Dictionary<string, object>();
        private Player _player;
        private PyModule _scope;
        private bool _pythonInitialized = false;
        private PythonGames.TextEditor.PythonTextEditorSimple _console;
        private PythonEditorUIToolkit _uiToolkitConsole;

        private static readonly object _movementLock = new object();

        /// <summary>
        /// Список запрещенных методов, которые нельзя вызывать из Python кода
        /// Можно расширять по необходимости
        /// </summary>
        private static readonly HashSet<string> ForbiddenMethods = new HashSet<string>
        {
            "addMoney",
            "getFinished"
        };

        public PythonInterpreter(Player player, PythonGames.TextEditor.PythonTextEditorSimple console = null)
        {
            _player = player;
            _console = console;

            var dispatcher = UnityMainThreadDispatcher.Instance;
            
            InitializePython();
            InitializeScope();

            if (_player != null && _pythonInitialized)
            {
                _variables["player"] = _player;
                SetVariable("player", _player);

                SetVariable("_interpreter", this);

                ExportPlayerToGlobalScope();
            }
        }
        
        /// <summary>
        /// Устанавливает UI Toolkit консоль для работы с input()
        /// </summary>
        public void SetUIToolkitConsole(PythonEditorUIToolkit console)
        {
            _uiToolkitConsole = console;
        }
        
        /// <summary>
        /// Выводит сообщение в консоль (вызывается из Python)
        /// </summary>
        public void WriteToConsole(string message)
        {

            if (_uiToolkitConsole != null)
            {
                UnityMainThreadDispatcher.Enqueue(() => _uiToolkitConsole.WriteToConsole(message, false));
            }
            else if (_console != null)
            {
                UnityMainThreadDispatcher.Enqueue(() => _console.WriteToConsole(message));
            }
        }
        
        /// <summary>
        /// Выводит ошибку в консоль (вызывается из Python)
        /// </summary>
        public void WriteErrorToConsole(string message)
        {

            if (_uiToolkitConsole != null)
            {
                UnityMainThreadDispatcher.Enqueue(() => _uiToolkitConsole.WriteToConsole(message, true));
            }
            else if (_console != null)
            {
                UnityMainThreadDispatcher.Enqueue(() => _console.WriteErrorToConsole(message));
            }
        }

        /// <summary>
        /// Синхронно получает ввод от пользователя (для функции input() в Python)
        /// </summary>
        public string InputSync(string prompt = "")
        {
            try
            {

                if (_uiToolkitConsole != null)
                {
                    string result = null;
                    bool inputReceived = false;

                    try
                    {
                        UnityMainThreadDispatcher.EnqueueAndWait(() =>
                        {
                            try
                            {
                                _uiToolkitConsole.RequestInput(prompt, (input) =>
                                {
                                    result = input;
                                    inputReceived = true;
                                });
                            }
                            catch (Exception ex)
                            {
                                Debug.LogError($"Ошибка при запросе ввода в UI Toolkit: {ex.Message}");
                                inputReceived = true;
                            }
                        });
                    }
                    catch (System.Threading.ThreadAbortException)
                    {
                        Thread.ResetAbort();
                        return "";
                    }

                    int maxWaitIterations = 10000;
                    int iteration = 0;
                    while (!inputReceived && iteration < maxWaitIterations)
                    {
                        Thread.Sleep(10);
                        iteration++;
                    }

                    if (iteration >= maxWaitIterations)
                    {
                        Debug.LogWarning("Превышено время ожидания ввода");
                        return "";
                    }

                    return result ?? "";
                }

                if (_console != null)
                {
                    string result = null;
                    bool inputReceived = false;

                    try
                    {
                        UnityMainThreadDispatcher.EnqueueAndWait(() =>
                        {
                            try
                            {
                                _console.RequestInput(prompt, (input) =>
                                {
                                    result = input;
                                    inputReceived = true;
                                });
                            }
                            catch (Exception ex)
                            {
                                Debug.LogError($"Ошибка при запросе ввода: {ex.Message}");
                                inputReceived = true;
                            }
                        });
                    }
                    catch (System.Threading.ThreadAbortException)
                    {
                        Thread.ResetAbort();
                        return "";
                    }

                    int maxWaitIterations = 10000;
                    int iteration = 0;
                    while (!inputReceived && iteration < maxWaitIterations)
                    {
                        Thread.Sleep(10);
                        iteration++;
                    }

                    if (iteration >= maxWaitIterations)
                    {
                        Debug.LogWarning("Превышено время ожидания ввода");
                        return "";
                    }

                    return result ?? "";
                }
            }
            catch (System.Threading.ThreadAbortException)
            {
                Thread.ResetAbort();
                return "";
            }
            catch (Exception ex)
            {

                if (ex is System.Threading.ThreadAbortException || 
                    ex.GetType().FullName.Contains("System.Threading"))
                {
                    Debug.LogWarning($"Системное исключение в InputSync проигнорировано: {ex.GetType().Name}");
                    return "";
                }
                
                Debug.LogError($"Ошибка в InputSync: {ex.Message}");
                return "";
            }

            return "";
        }

        /// <summary>
        /// Экспортирует все публичные методы и свойства Player в глобальную область видимости Python
        /// </summary>
        private void ExportPlayerToGlobalScope()
        {
            if (!_pythonInitialized || _scope == null || _player == null) return;

            try
            {
                using (Py.GIL())
                {

                    var playerType = _player.GetType();

                    var properties = playerType.GetProperties(BindingFlags.Public | BindingFlags.Instance);
                    foreach (var prop in properties)
                    {

                        if (prop.DeclaringType == typeof(MonoBehaviour) || 
                            prop.DeclaringType == typeof(UnityEngine.Component) ||
                            prop.DeclaringType == typeof(UnityEngine.Object))
                            continue;

                        try
                        {
                            var value = prop.GetValue(_player);
                            SetVariable(prop.Name, value);
                }
                catch (Exception e)
                {
                            Debug.LogWarning($"Не удалось экспортировать свойство {prop.Name}: {e.Message}");
                        }
                    }

                    string exportCode = @"
# Экспортируем методы Player в глобальную область видимости
# Все методы вызывают синхронные C# обертки из интерпретатора

# Методы движения - СИНХРОННЫЕ (ждут завершения)
def MoveForward(repeat=1):
    _interpreter.MoveForwardSync(repeat)

def MoveBackward(repeat=1):
    _interpreter.MoveBackwardSync(repeat)

def MoveLeft(repeat=1):
    _interpreter.MoveLeftSync(repeat)

def MoveRight(repeat=1):
    _interpreter.MoveRightSync(repeat)

# Методы получения данных - синхронные через C#
def GetFirst():
    return _interpreter.GetFirstSync()

def GetLast():
    return _interpreter.GetLastSync()

# Методы проверки (булевы) - синхронные через C#
def getIsPickUp():
    return _interpreter.GetIsPickUpSync()

def GetOrange():
    return _interpreter.GetOrangeSync()

# Методы действия - синхронные через C#
def SetPass(password):
    _interpreter.SetPassSync(password)

def PickUpMoney():
    _interpreter.PickUpMoneySync()
";
                    _scope.Exec(exportCode);
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"Ошибка экспорта методов Player: {e.Message}");
            }
        }

        /// <summary>
        /// Инициализирует Python.NET
        /// </summary>
        private void InitializePython()
        {
            if (!_pythonInitialized)
            {
                try
                {
                    if (!PythonEngine.IsInitialized)
                    {

                        if (string.IsNullOrEmpty(Runtime.PythonDLL))
                        {
                            string pythonDll = FindPythonDLL();
                            if (!string.IsNullOrEmpty(pythonDll))
                            {
                                Runtime.PythonDLL = pythonDll;
                                Debug.Log($"Python DLL найден: {pythonDll}");
                    }
                    else
                            {
                                Debug.LogError("Не удалось найти Python DLL. Установите Python 3.7-3.12 и убедитесь, что он в PATH.");
                                _pythonInitialized = false;
                                return;
                            }
                        }
                        
                        PythonEngine.Initialize();
                        PythonEngine.BeginAllowThreads();
                    }
                    _pythonInitialized = true;
                }
                catch (Exception e)
                {
                    Debug.LogError($"Ошибка инициализации Python.NET: {e.Message}");
                    _pythonInitialized = false;
                }
            }
        }

        /// <summary>
        /// Ищет Python DLL в системе
        /// </summary>
        private string FindPythonDLL()
        {

            string[] versions = { "312", "311", "310", "39", "38", "37" };

            string appPath = Application.dataPath;
            string[] localSearchPaths = new string[]
            {
                System.IO.Path.Combine(appPath, "Plugins", "Python"),
                System.IO.Path.Combine(appPath, "Python"),
                System.IO.Path.Combine(Application.streamingAssetsPath, "Python"),

                System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "Python"),
            };

            foreach (var basePath in localSearchPaths)
            {
                if (!System.IO.Directory.Exists(basePath))
                    continue;

                foreach (var version in versions)
                {
                    string dllPath = System.IO.Path.Combine(basePath, $"python{version}.dll");
                    if (System.IO.File.Exists(dllPath))
                    {
                        return dllPath;
                    }
                }

                try
                {
                    var subDirs = System.IO.Directory.GetDirectories(basePath);
                    foreach (var subDir in subDirs)
                    {
                        foreach (var version in versions)
                        {
                            string dllPath = System.IO.Path.Combine(subDir, $"python{version}.dll");
                            if (System.IO.File.Exists(dllPath))
                            {
                                return dllPath;
                            }
                        }
                    }
                }
                catch { }
            }

            string[] systemSearchPaths = new string[]
            {
                System.Environment.GetEnvironmentVariable("PYTHONHOME"),
                @"C:\Python312",
                @"C:\Python311",
                @"C:\Python310",
                @"C:\Python39",
                @"C:\Python38",
                @"C:\Python37",
                System.IO.Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData), "Programs", "Python"),
                System.IO.Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.ProgramFiles), "Python"),
            };

            string pathEnv = System.Environment.GetEnvironmentVariable("PATH");
            if (!string.IsNullOrEmpty(pathEnv))
            {
                var pathDirs = pathEnv.Split(';');
                foreach (var dir in pathDirs)
                {
                    if (string.IsNullOrWhiteSpace(dir)) continue;
                    
                    foreach (var version in versions)
                    {
                        string dllPath = System.IO.Path.Combine(dir, $"python{version}.dll");
                        if (System.IO.File.Exists(dllPath))
                        {
                            return dllPath;
                        }
                    }
                }
            }

            foreach (var basePath in systemSearchPaths)
            {
                if (string.IsNullOrEmpty(basePath) || !System.IO.Directory.Exists(basePath))
                        continue;

                foreach (var version in versions)
                {
                    string dllPath = System.IO.Path.Combine(basePath, $"python{version}.dll");
                    if (System.IO.File.Exists(dllPath))
                    {
                        return dllPath;
                    }
                }

                try
                {
                    var subDirs = System.IO.Directory.GetDirectories(basePath);
                    foreach (var subDir in subDirs)
                    {
                        foreach (var version in versions)
                        {
                            string dllPath = System.IO.Path.Combine(subDir, $"python{version}.dll");
                            if (System.IO.File.Exists(dllPath))
                            {
                                return dllPath;
                            }
                        }
                    }
                }
                catch { }
            }

            return null;
        }

        /// <summary>
        /// Инициализирует scope для выполнения Python кода
        /// </summary>
        private void InitializeScope()
        {
            if (!_pythonInitialized) return;

            try
            {
                using (Py.GIL())
                {
                    _scope = Py.CreateScope();

                    string setupCode = @"
import sys
import clr

# Добавляем ссылки на Unity сборки
clr.AddReference('UnityEngine')
clr.AddReference('UnityEngine.CoreModule')

# Пробуем добавить Assembly-CSharp (где находится Player)
try:
    clr.AddReference('Assembly-CSharp')
except:
    pass

# Импортируем Unity типы
from UnityEngine import Debug, MonoBehaviour

# Настраиваем вывод в Unity Console
class UnityLogger:
    def write(self, text):
        if text and text.strip():
            Debug.Log(str(text).rstrip())
    
    def flush(self):
        pass

# Переопределяем stdout/stderr
sys.stdout = UnityLogger()
sys.stderr = UnityLogger()

# Создаем улучшенную функцию print
def print(*args, **kwargs):
    sep = kwargs.get('sep', ' ')
    end = kwargs.get('end', '\n')
    output = sep.join(str(arg) for arg in args) + end
    message = output.rstrip()
    
    # Выводим в Unity Debug.Log
    Debug.Log(message)
    
    # Выводим в консоль редактора (если есть)
    try:
        _interpreter.WriteToConsole(message)
    except:
        pass

# Переопределяем встроенный print
import builtins
builtins.print = print

# Создаем функцию input для получения ввода от пользователя
def input(prompt=''):
    if prompt is None:
        prompt = ''
    prompt_str = str(prompt)
    return _interpreter.InputSync(prompt_str)

# Переопределяем встроенный input
builtins.input = input
";
                    _scope.Exec(setupCode);
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"Ошибка инициализации scope: {e.Message}");
                if (e.InnerException != null)
                {
                    Debug.LogError($"Внутренняя ошибка: {e.InnerException.Message}");
                }
            }
        }

        /// <summary>
        /// Выполняет Python код (синхронная версия)
        /// </summary>
        public void Execute(string code)
        {
            if (string.IsNullOrWhiteSpace(code)) return;
            if (!_pythonInitialized || _scope == null)
            {
                Debug.LogError("Python не инициализирован!");
                return;
            }

            try
            {
                using (Py.GIL())
                {

                    if (ContainsForbiddenMethods(code))
                    {
                        Debug.LogError("Ошибка: Код содержит вызовы запрещенных методов!");
                        return;
                    }

                    _scope.Exec(code);

                    UpdateVariablesFromScope();
                }
            }
            catch (System.Threading.ThreadAbortException)
            {

                Thread.ResetAbort();
            }
            catch (PythonException e)
            {
                string errorMsg = $"Python ошибка: {e.Message}";
                Debug.LogError(errorMsg);
                WriteErrorToConsole(errorMsg);
                
                if (e.StackTrace != null)
                {
                    string traceMsg = $"Python Traceback:\n{e.StackTrace}";
                    Debug.LogError(traceMsg);
                    WriteErrorToConsole(traceMsg);
                }
                if (e.InnerException != null)
                {
                    string innerMsg = $"Внутренняя ошибка: {e.InnerException.Message}";
                    Debug.LogError(innerMsg);
                    WriteErrorToConsole(innerMsg);
                }
            }
            catch (System.OutOfMemoryException e)
            {
                string errorMsg = $"Ошибка: Недостаточно памяти: {e.Message}";
                Debug.LogError(errorMsg);
                WriteErrorToConsole(errorMsg);
            }
            catch (System.StackOverflowException e)
            {
                string errorMsg = $"Ошибка: Переполнение стека: {e.Message}";
                Debug.LogError(errorMsg);
                WriteErrorToConsole(errorMsg);
            }
            catch (Exception e)
            {

                if (e is System.Threading.ThreadAbortException || 
                    e is System.OutOfMemoryException || 
                    e is System.StackOverflowException ||
                    e.GetType().Name.Contains("ThreadAbort") ||
                    e.GetType().FullName.Contains("System.Threading"))
                {
                    Debug.LogWarning($"Системное исключение проигнорировано: {e.GetType().Name}");
                    return;
                }
                
                string errorMsg = $"Ошибка выполнения кода: {e.Message}";
                Debug.LogError(errorMsg);
                WriteErrorToConsole(errorMsg);

                if (e.InnerException != null)
                {
                    string innerMsg = $"Внутренняя ошибка: {e.InnerException.GetType().Name}: {e.InnerException.Message}";
                    Debug.LogError(innerMsg);
                    WriteErrorToConsole(innerMsg);
                }
            }
        }

        /// <summary>
        /// Выполняет одну строку кода (публичный метод для внешнего использования)
        /// </summary>
        public void ExecuteLine(string line)
        {
            if (string.IsNullOrWhiteSpace(line)) return;
            if (!_pythonInitialized || _scope == null)
            {
                Debug.LogError("Python не инициализирован!");
                return;
            }

            try
            {
                using (Py.GIL())
                {

                    if (ContainsForbiddenMethods(line))
                    {
                        Debug.LogError("Ошибка: Строка содержит вызовы запрещенных методов!");
                                return;
                            }

                    _scope.Exec(line);

                    UpdateVariablesFromScope();
                }
            }
            catch (PythonException e)
            {
                string errorMsg = $"Ошибка выполнения Python строки: {e.Message}";
                Debug.LogError(errorMsg);
                WriteErrorToConsole(errorMsg);
                
                if (e.InnerException != null)
                {
                    string innerMsg = $"Внутренняя ошибка: {e.InnerException.Message}";
                    Debug.LogError(innerMsg);
                    WriteErrorToConsole(innerMsg);
                }
            }
            catch (Exception e)
            {
                string errorMsg = $"Ошибка выполнения строки: {e.Message}";
                Debug.LogError(errorMsg);
                WriteErrorToConsole(errorMsg);
            }
        }

        /// <summary>
        /// Обновляет словарь переменных из Python scope
        /// </summary>
        private void UpdateVariablesFromScope()
        {
            if (_scope == null) return;

            try
            {
                using (Py.GIL())
                {

                    using (var dirResult = _scope.Eval("[name for name in dir() if not (name.startswith('__') and name.endswith('__'))]"))
                    {

                        int length = (int)dirResult.Length();

                        for (int i = 0; i < length; i++)
                        {
                            try
                            {
                                using (var varNameObj = dirResult[i])
                                {
                                    string varName = varNameObj.ToString();
                                    
                                    if (_scope.Contains(varName))
                                    {
                                        using (var value = _scope.Get(varName))
                                        {

                                            object csValue = null;
                                            if (value.IsNone())
                                            {
                                                csValue = null;
                                            }
                                            else
                                            {

                                                try
                                                {

                                                    csValue = value.AsManagedObject(typeof(object));
                                                }
                                                catch
                                                {

                                                    string valueStr = value.ToString();
                                                    if (int.TryParse(valueStr, out int intVal))
                                                        csValue = intVal;
                                                    else if (double.TryParse(valueStr, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double doubleVal))
                                                        csValue = doubleVal;
                                                    else if (bool.TryParse(valueStr, out bool boolVal))
                                                        csValue = boolVal;
                                                    else
                                                        csValue = valueStr;
                                                }
                                            }
                                            
                                            _variables[varName] = csValue;
                                        }
                                    }
                                }
                            }
                            catch
                            {

                            }
                        }
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Ошибка обновления переменных из scope: {e.Message}");
            }
        }

        /// <summary>
        /// Проверяет, содержит ли код вызовы запрещенных методов
        /// </summary>
        private bool ContainsForbiddenMethods(string code)
        {
            if (string.IsNullOrWhiteSpace(code)) return false;

            foreach (string methodName in ForbiddenMethods)
            {

                if (code.Contains($"player.{methodName}(") || code.Contains($".{methodName}("))
                {
                    return true;
                }

                if (code.Contains($"{methodName}("))
                {

                    var regex = new Regex($@"\b{methodName}\s*\(");
                    if (regex.IsMatch(code))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        /// <summary>
        /// Устанавливает переменную (публичный метод для внешнего использования)
        /// </summary>
        public void SetVariable(string name, object value)
        {
            _variables[name] = value;
            
            if (!_pythonInitialized || _scope == null) return;

            try
            {
                using (Py.GIL())
                {

                    PyObject pyValue = null;
                    if (value == null)
                    {
                        pyValue = Runtime.None;
                    }
                    else
                    {

                        pyValue = PyObject.FromManagedObject(value);
                    }
                    
                    _scope.SetAttr(name, pyValue);
                    pyValue?.Dispose();
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"Ошибка установки переменной {name}: {e.Message}");
            }
        }

        /// <summary>
        /// Проверяет, существует ли переменная
        /// </summary>
        public bool HasVariable(string name)
        {
            if (!_pythonInitialized || _scope == null)
                return _variables.ContainsKey(name);

            try
            {
                using (Py.GIL())
                {
                    return _scope.HasAttr(name) || _variables.ContainsKey(name);
                }
            }
            catch
        {
            return _variables.ContainsKey(name);
            }
        }

        /// <summary>
        /// Извлекает имена переменных из выражения
        /// </summary>
        public List<string> ExtractVariableNames(string expression)
        {
            List<string> variables = new List<string>();
            if (string.IsNullOrWhiteSpace(expression))
                return variables;

            HashSet<string> keywords = new HashSet<string>
            {
                "if", "elif", "else", "for", "while", "def", "return", "True", "False",
                "and", "or", "not", "in", "is", "None", "range"
            };

            var matches = Regex.Matches(expression, @"\b[a-zA-Z_][a-zA-Z0-9_]*\b");
            
            foreach (Match match in matches)
            {
                string identifier = match.Value;

                if (keywords.Contains(identifier))
                    continue;

                int matchIndex = match.Index;
                if (matchIndex + identifier.Length < expression.Length)
                {
                    char nextChar = expression[matchIndex + identifier.Length];
                    if (nextChar == '(')
                        continue;
                }

                if (matchIndex > 0)
                {
                    char prevChar = expression[matchIndex - 1];
                    if (prevChar == '.')
                        continue;
                }

                if (double.TryParse(identifier, out _))
                    continue;

                if (!variables.Contains(identifier))
                    variables.Add(identifier);
            }

            return variables;
        }

        /// <summary>
        /// Вычисляет выражение (публичный метод для внешнего использования)
        /// </summary>
        public object EvaluateExpression(string expr)
        {
            if (string.IsNullOrWhiteSpace(expr)) return null;
            if (!_pythonInitialized || _scope == null)
            {
                Debug.LogError("Python не инициализирован!");
                return null;
            }

            try
            {
                using (Py.GIL())
                {

                    PyObject result = _scope.Eval(expr);

                    object csResult = null;
                    if (result.IsNone())
                    {
                        csResult = null;
                    }
                    else if (result.HasAttr("__clr_object__"))
                    {

                        csResult = result.AsManagedObject(typeof(object));
                    }
                    else
                    {

                        string resultStr = result.ToString();
                        if (int.TryParse(resultStr, out int intVal))
                            csResult = intVal;
                        else if (double.TryParse(resultStr, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double doubleVal))
                            csResult = doubleVal;
                        else if (bool.TryParse(resultStr, out bool boolVal))
                            csResult = boolVal;
                        else
                            csResult = resultStr;
                    }
                    
                    result.Dispose();
                    return csResult;
                }
            }
            catch (PythonException e)
            {
                Debug.LogError($"Ошибка вычисления выражения '{expr}': {e.Message}");
                                    return null;
                        }
                        catch (Exception e)
                        {
                Debug.LogError($"Ошибка вычисления выражения: {e.Message}");
                            return null;
                }
            }

        /// <summary>
        /// Вычисляет условие (булево выражение) (публичный метод для внешнего использования)
        /// </summary>
        public bool EvaluateCondition(string condition)
        {
            if (string.IsNullOrWhiteSpace(condition)) return false;
            if (!_pythonInitialized || _scope == null)
            {
                Debug.LogError("Python не инициализирован!");
                return false;
            }

            try
            {
                using (Py.GIL())
                {

                    PyObject result = _scope.Eval(condition);

                    bool boolResult = false;
                    if (!result.IsNone())
                    {
                        try
                        {

                            using (var builtins = _scope.Import("builtins"))
                            {
                                using (var boolFunc = builtins.GetAttr("bool"))
                                {
                                    using (var boolResultObj = boolFunc.Invoke(result))
                                    {
                                        string resultStr = boolResultObj.ToString();
                                        if (resultStr == "True" || resultStr == "1")
                                            boolResult = true;
                                        else
                                            boolResult = false;
                                    }
                                }
                            }
                        }
                        catch
                        {

                            try
                            {
                                string resultStr = result.ToString();
                                if (resultStr == "True" || resultStr == "1")
                                    boolResult = true;
                                else if (resultStr == "False" || resultStr == "0" || resultStr == "None")
                                    boolResult = false;
                                else

                                    boolResult = !string.IsNullOrEmpty(resultStr);
                            }
                            catch
                            {
                                boolResult = false;
                            }
                        }
                    }
                    
                    result.Dispose();
                    return boolResult;
                }
            }
            catch (PythonException e)
            {
                Debug.LogError($"Ошибка вычисления условия '{condition}': {e.Message}");
                return false;
            }
            catch (Exception e)
            {
                Debug.LogError($"Ошибка вычисления условия: {e.Message}");
            return false;
        }
        }

        /// <summary>
        /// Синхронный вызов движения вперед (для вызова из Python)
        /// </summary>
        public void MoveForwardSync(int repeat = 2)
        {
            UnityMainThreadDispatcher.Enqueue(() => _player.MoveForward(repeat));
            Thread.Sleep(50);
            while (UnityMainThreadDispatcher.EnqueueAndWait(() => _player.IsMoving))
            {
                Thread.Sleep(10);
            }
            Thread.Sleep(100);
        }

        /// <summary>
        /// Синхронный вызов движения назад (для вызова из Python)
        /// </summary>
        public void MoveBackwardSync(int repeat = 2)
        {
            UnityMainThreadDispatcher.Enqueue(() => _player.MoveBackward(repeat));
            Thread.Sleep(50);
            while (UnityMainThreadDispatcher.EnqueueAndWait(() => _player.IsMoving))
            {
                Thread.Sleep(10);
            }
            Thread.Sleep(100);
        }

        /// <summary>
        /// Синхронный вызов движения влево (для вызова из Python)
        /// </summary>
        public void MoveLeftSync(int repeat = 2)
        {
            UnityMainThreadDispatcher.Enqueue(() => _player.MoveLeft(repeat));
            Thread.Sleep(50);
            while (UnityMainThreadDispatcher.EnqueueAndWait(() => _player.IsMoving))
            {
                Thread.Sleep(10);
            }
            Thread.Sleep(100);
        }

        /// <summary>
        /// Синхронный вызов движения вправо (для вызова из Python)
        /// </summary>
        public void MoveRightSync(int repeat = 2)
        {
            UnityMainThreadDispatcher.Enqueue(() => _player.MoveRight(repeat));
            Thread.Sleep(50);
            while (UnityMainThreadDispatcher.EnqueueAndWait(() => _player.IsMoving))
            {
                Thread.Sleep(10);
            }
            Thread.Sleep(100);
        }

        /// <summary>
        /// Получает значение из главного потока (для вызова из Python)
        /// </summary>
        public bool GetIsPickUpSync()
        {
            return UnityMainThreadDispatcher.EnqueueAndWait(() => _player.getIsPickUp());
        }

        /// <summary>
        /// Получает значение из главного потока (для вызова из Python)
        /// </summary>
        public bool GetOrangeSync()
        {
            return UnityMainThreadDispatcher.EnqueueAndWait(() => _player.GetOrange());
        }

        /// <summary>
        /// Получает первый параметр из главного потока (для вызова из Python)
        /// </summary>
        public int GetFirstSync()
        {
            return UnityMainThreadDispatcher.EnqueueAndWait(() => _player.GetFirst());
        }

        /// <summary>
        /// Получает последний параметр из главного потока (для вызова из Python)
        /// </summary>
        public int GetLastSync()
        {
            return UnityMainThreadDispatcher.EnqueueAndWait(() => _player.GetLast());
        }

        /// <summary>
        /// Устанавливает пароль из главного потока (для вызова из Python)
        /// </summary>
        public void SetPassSync(int password)
        {
            UnityMainThreadDispatcher.EnqueueAndWait(() => _player.SetPass(password));
        }

        /// <summary>
        /// Подбирает монетку из главного потока (для вызова из Python)
        /// </summary>
        public void PickUpMoneySync()
        {
            UnityMainThreadDispatcher.EnqueueAndWait(() => _player.PickUpMoney());
        }

        /// <summary>
        /// Освобождает ресурсы Python.NET
        /// </summary>
        public void Dispose()
        {
            if (_scope != null)
            {
                try
                {
                    using (Py.GIL())
                    {
                        _scope.Dispose();
                    }
                }
                catch { }
                _scope = null;
            }
        }
    }
}

