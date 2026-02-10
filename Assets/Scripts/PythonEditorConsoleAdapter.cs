using UnityEngine;
using PythonGames;
using PythonGames.TextEditor;

/// <summary>
/// Адаптер для подключения нового редактора UI Toolkit к старому PythonExecutor
/// Обертка, которая позволяет PythonInterpreter использовать новый редактор как консоль
/// </summary>
public class PythonEditorConsoleAdapter : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private PythonEditorUIToolkit newEditor;
    [SerializeField] private PythonExecutor pythonExecutor;
    
    private PythonGames.TextEditor.PythonTextEditorSimple _legacyEditorWrapper;

    private void Start()
    {
        if (newEditor == null)
        {
            newEditor = FindFirstObjectByType<PythonEditorUIToolkit>();
        }
        
        if (pythonExecutor == null)
        {
            pythonExecutor = FindFirstObjectByType<PythonExecutor>();
        }

        if (newEditor != null && pythonExecutor != null)
        {

            SetupConsoleConnection();
        }
    }
    
    /// <summary>
    /// Настраивает подключение консоли между новым редактором и PythonExecutor
    /// </summary>
    private void SetupConsoleConnection()
    {

        var consoleWrapper = gameObject.AddComponent<ConsoleWrapper>();
        consoleWrapper.Initialize(newEditor);

    }
    
    /// <summary>
    /// Получает код из нового редактора и передает его в PythonExecutor
    /// </summary>
    public void ExecuteCodeFromNewEditor()
    {
        if (newEditor != null && pythonExecutor != null)
        {
            string code = newEditor.GetCode();
            pythonExecutor.ExecuteCode(code);
        }
    }
}

/// <summary>
/// Обертка для консоли, которая перенаправляет вызовы в новый редактор
/// </summary>
public class ConsoleWrapper : MonoBehaviour
{
    private PythonEditorUIToolkit _newEditor;
    private PythonGames.TextEditor.PythonTextEditorSimple _legacyWrapper;
    
    public void Initialize(PythonEditorUIToolkit newEditor)
    {
        _newEditor = newEditor;
    }

}
