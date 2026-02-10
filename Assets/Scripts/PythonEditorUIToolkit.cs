using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using PythonGames;
using PythonGames.TextEditor;

/// <summary>
/// Компонент для управления редактором Python в UI Toolkit
/// Реализует IConsoleWriter для работы с PythonInterpreter
/// </summary>
[RequireComponent(typeof(UIDocument))]
public class PythonEditorUIToolkit : MonoBehaviour, IConsoleWriter
{
    [Header("Ссылки")]
    [SerializeField] private Player player;
    [SerializeField] private PythonExecutor pythonExecutor;
    [SerializeField] private ButtonEscMenu buttonEscMenu;

    private PythonGames.TextEditor.PythonTextEditorSimple _legacyEditor;
    
    [Header("Настройки сохранения")]
    [SerializeField] private bool autoSave = true;
    [SerializeField] private float saveDelay = 0.5f;

    private UIDocument _document;
    private VisualElement _root;

    private TextField _codeEditor;
    private Label _consoleText;
    private ScrollView _consoleScrollView;
    private TextField _consoleInputField;

    private bool _waitingForInput = false;
    private string _inputResult = null;
    private System.Action<string> _onInputReceived = null;

    private Button _playButton;
    private Button _stopButton;
    private Button _infoButton;

    private VisualElement _referenceBookContainer;
    private VisualElement _chaptersList;
    private VisualElement _referenceContent;
    private Button _closeReferenceButton;
    private ReferenceBookData _referenceData;
    private int _currentChapterIndex = 0;

    private string _saveKey;
    private Coroutine _saveCoroutine;
    private string _lastSavedText = "";

    private bool _isExecuting = false;

    private static HashSet<string> _loadedScenes = new HashSet<string>();

    private void Awake()
    {
        _document = GetComponent<UIDocument>();
        if (_document == null)
        {
            Debug.LogError("PythonEditorUIToolkit: UIDocument component not found!");
            return;
        }

        _root = _document.rootVisualElement;
        if (_root == null)
        {
            Debug.LogError("PythonEditorUIToolkit: rootVisualElement is null!");
            return;
        }

        InitializeUIElements();

        _referenceData = new ReferenceBookData();

        _saveKey = GetSaveKey();
    }

    private void Start()
    {

        LoadSavedText();

        if (pythonExecutor == null)
        {
            pythonExecutor = FindFirstObjectByType<PythonExecutor>();
        }
        
        if (pythonExecutor != null && player == null)
        {
            player = FindFirstObjectByType<Player>();
        }

        if (buttonEscMenu == null)
        {
            buttonEscMenu = FindFirstObjectByType<ButtonEscMenu>();
        }

        UpdatePythonExecutorReference();

        var currentSceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        if (!_loadedScenes.Contains(currentSceneName) && _referenceBookContainer != null)
        {
            _loadedScenes.Add(currentSceneName);
            ShowReferenceBook();
        }
    }
    
    /// <summary>
    /// Показывает справочник
    /// </summary>
    private void ShowReferenceBook()
    {
        if (_referenceBookContainer != null)
        {
            _referenceBookContainer.style.display = DisplayStyle.Flex;
            LoadReferenceBook();
        }
    }
    
    /// <summary>
    /// Обновляет ссылку на редактор в PythonExecutor (если нужно)
    /// </summary>
    private void UpdatePythonExecutorReference()
    {

    }

    private void OnEnable()
    {
        if (_root != null)
        {
            SubscribeToEvents(true);
        }
    }

    private void OnDisable()
    {
        if (_root != null)
        {
            SubscribeToEvents(false);

            if (autoSave)
            {
                SaveText();
            }
        }
    }

    private void OnApplicationQuit()
    {
        if (autoSave)
        {
            SaveText();
        }
    }

    /// <summary>
    /// Инициализирует все элементы UI
    /// </summary>
    private void InitializeUIElements()
    {

        _codeEditor = _root.Q<TextField>("CodeEditor");
        if (_codeEditor != null)
        {
            _codeEditor.multiline = true;
        }

        _consoleText = _root.Q<Label>("ConsoleText");
        _consoleScrollView = _root.Q<ScrollView>("ConsoleScrollView");
        _consoleInputField = _root.Q<TextField>("ConsoleInputField");

        if (_consoleInputField != null)
        {
            _consoleInputField.multiline = false;

            _consoleInputField.RegisterCallback<KeyDownEvent>(OnConsoleInputKeyDown, TrickleDown.TrickleDown);

            _consoleInputField.RegisterCallback<ExecuteCommandEvent>(OnConsoleInputExecuteCommand, TrickleDown.NoTrickleDown);
        }

        _playButton = _root.Q<Button>("PlayButton");
        _stopButton = _root.Q<Button>("StopButton");
        _infoButton = _root.Q<Button>("InfoButton");

        _referenceBookContainer = _root.Q<VisualElement>("ReferenceBookContainer");
        _chaptersList = _root.Q<VisualElement>("ChaptersList");
        _referenceContent = _root.Q<VisualElement>("ReferenceContent");
        _closeReferenceButton = _root.Q<Button>("CloseReferenceButton");
    }

    /// <summary>
    /// Подписывается/отписывается от событий UI
    /// </summary>
    private void SubscribeToEvents(bool subscribe)
    {
        if (subscribe)
        {
            if (_codeEditor != null)
            {
                _codeEditor.RegisterValueChangedCallback(OnCodeChanged);
            }

            if (_playButton != null)
            {
                _playButton.clicked += OnPlayButtonClicked;
            }

            if (_stopButton != null)
            {
                _stopButton.clicked += OnStopButtonClicked;
            }

            if (_infoButton != null)
            {
                _infoButton.clicked += OnInfoButtonClicked;
            }

            if (_closeReferenceButton != null)
            {
                _closeReferenceButton.clicked += OnCloseReferenceButtonClicked;
            }
        }
        else
        {
            if (_codeEditor != null)
            {
                _codeEditor.UnregisterValueChangedCallback(OnCodeChanged);
            }

            if (_playButton != null)
            {
                _playButton.clicked -= OnPlayButtonClicked;
            }

            if (_stopButton != null)
            {
                _stopButton.clicked -= OnStopButtonClicked;
            }

            if (_infoButton != null)
            {
                _infoButton.clicked -= OnInfoButtonClicked;
            }

            if (_closeReferenceButton != null)
            {
                _closeReferenceButton.clicked -= OnCloseReferenceButtonClicked;
            }
        }
    }

    /// <summary>
    /// Обработчик изменения кода
    /// </summary>
    private void OnCodeChanged(ChangeEvent<string> evt)
    {
        if (autoSave)
        {
            ScheduleSave();
        }
    }

    /// <summary>
    /// Обработчик нажатия кнопки Play
    /// </summary>
    private void OnPlayButtonClicked()
    {
        if (_isExecuting)
        {
            Debug.LogWarning("Код уже выполняется!");
            return;
        }

        if (_codeEditor == null || string.IsNullOrWhiteSpace(_codeEditor.value))
        {
            WriteToConsole("Код пуст!", true);
            return;
        }

        if (pythonExecutor == null)
        {
            Debug.LogError("PythonExecutor не назначен!");
            WriteToConsole("Ошибка: PythonExecutor не назначен!", true);
            return;
        }

        _isExecuting = true;
        _playButton.SetEnabled(false);
        _stopButton.SetEnabled(true);

        ClearConsole();

        string code = _codeEditor.value;

        pythonExecutor.ExecuteCode(code);

        WriteToConsoleInternal("Выполнение кода начато...", false);

        StartCoroutine(WaitForExecutionCompletion());
    }

    /// <summary>
    /// Ожидает завершения выполнения кода
    /// </summary>
    private IEnumerator WaitForExecutionCompletion()
    {

        yield return new WaitForSeconds(0.1f);

        yield return new WaitForSeconds(2f);

        _isExecuting = false;
    }

    /// <summary>
    /// Обработчик нажатия кнопки Stop - перезагружает сцену
    /// </summary>
    private void OnStopButtonClicked()
    {

        if (pythonExecutor != null)
        {
            pythonExecutor.StopAllCoroutines();
        }

        _isExecuting = false;

        var currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        UnityEngine.SceneManagement.SceneManager.LoadScene(currentScene.name);
    }

    /// <summary>
    /// Обработчик нажатия кнопки Info (открытие справочника)
    /// </summary>
    private void OnInfoButtonClicked()
    {

        if (IsPauseMenuOpen())
        {
            return;
        }
        
        if (_referenceBookContainer != null)
        {
            bool isVisible = _referenceBookContainer.style.display == DisplayStyle.Flex;
            _referenceBookContainer.style.display = isVisible ? DisplayStyle.None : DisplayStyle.Flex;

            if (!isVisible)
            {

                LoadReferenceBook();
            }
            else
            {

                if (buttonEscMenu != null)
                {
                    buttonEscMenu.RefreshButtonSounds();
                }
            }
        }
    }
    
    /// <summary>
    /// Проверяет, открыто ли ESC меню
    /// </summary>
    private bool IsPauseMenuOpen()
    {
        if (buttonEscMenu != null)
        {
            return buttonEscMenu.IsPauseMenuOpen();
        }

        if (_root != null)
        {
            var pauseMenu = _root.Q("PauseMenu") as VisualElement;
            if (pauseMenu != null)
            {
                return pauseMenu.style.display == DisplayStyle.Flex;
            }
        }
        
        return false;
    }

    /// <summary>
    /// Обработчик закрытия справочника
    /// </summary>
    private void OnCloseReferenceButtonClicked()
    {
        if (_referenceBookContainer != null)
        {
            _referenceBookContainer.style.display = DisplayStyle.None;
        }
    }

    /// <summary>
    /// Загружает справочник в UI
    /// </summary>
    private void LoadReferenceBook()
    {
        if (_referenceData == null || _chaptersList == null || _referenceContent == null)
            return;

        _chaptersList.Clear();
        _referenceContent.Clear();

        for (int i = 0; i < _referenceData.GetChapterCount(); i++)
        {
            int chapterIndex = i;
            string chapterTitle = _referenceData.GetChapterTitle(i);

            var chapterButton = new Button(() => OnChapterSelected(chapterIndex));
            chapterButton.text = chapterTitle;
            chapterButton.AddToClassList("chapter-button");
            
            if (i == _currentChapterIndex)
            {
                chapterButton.AddToClassList("active");
            }

            _chaptersList.Add(chapterButton);
        }

        if (_referenceData.GetChapterCount() > 0)
        {
            LoadChapter(_currentChapterIndex);
        }

        if (buttonEscMenu != null)
        {
            buttonEscMenu.RefreshButtonSounds();
        }
    }

    /// <summary>
    /// Обработчик выбора главы
    /// </summary>
    private void OnChapterSelected(int chapterIndex)
    {
        _currentChapterIndex = chapterIndex;
        LoadChapter(chapterIndex);

        var buttons = _chaptersList.Children();
        int index = 0;
        foreach (var button in buttons)
        {
            if (index == chapterIndex)
            {
                button.AddToClassList("active");
            }
            else
            {
                button.RemoveFromClassList("active");
            }
            index++;
        }
    }

    /// <summary>
    /// Загружает содержимое главы
    /// </summary>
    private void LoadChapter(int chapterIndex)
    {
        if (_referenceContent == null)
            return;

        _referenceContent.Clear();

        var chapter = _referenceData.GetChapter(chapterIndex);
        if (chapter == null)
            return;

        foreach (var item in chapter.items)
        {

            var itemContainer = new VisualElement();
            itemContainer.AddToClassList("reference-item");

            var nameLabel = new Label(item.name);
            nameLabel.AddToClassList("reference-item-name");
            itemContainer.Add(nameLabel);

            var descriptionLabel = new Label(item.description);
            descriptionLabel.AddToClassList("reference-item-description");
            itemContainer.Add(descriptionLabel);

            if (!string.IsNullOrEmpty(item.codeExample))
            {
                var codeLabel = new Label(item.codeExample);
                codeLabel.AddToClassList("reference-item-code");
                itemContainer.Add(codeLabel);
            }

            _referenceContent.Add(itemContainer);
        }

        var scrollView = _referenceContent.parent as ScrollView;
        if (scrollView != null)
        {
            scrollView.scrollOffset = Vector2.zero;
        }
    }

    /// <summary>
    /// Записывает сообщение в консоль
    /// </summary>
    public void WriteToConsole(string message, bool isError = false)
    {
        WriteToConsoleInternal(message, isError);
    }
    
    /// <summary>
    /// Реализация IConsoleWriter - выводит сообщение в консоль
    /// </summary>
    void IConsoleWriter.WriteToConsole(string message)
    {
        WriteToConsoleInternal(message, false);
    }
    
    /// <summary>
    /// Реализация IConsoleWriter - выводит ошибку в консоль
    /// </summary>
    void IConsoleWriter.WriteErrorToConsole(string message)
    {
        WriteToConsoleInternal(message, true);
    }
    
    /// <summary>
    /// Реализация IConsoleWriter - очищает консоль
    /// </summary>
    void IConsoleWriter.ClearConsole()
    {
        ClearConsole();
    }
    
    /// <summary>
    /// Внутренний метод для записи в консоль
    /// </summary>
    private void WriteToConsoleInternal(string message, bool isError)
    {
        if (_consoleText == null)
            return;

        var timestamp = DateTime.Now.ToString("HH:mm:ss");
        if (isError)
        {
            _consoleText.text += $"[{timestamp}] <color=red>ERROR: {message}</color>\n";
        }
        else
        {
            _consoleText.text += $"[{timestamp}] {message}\n";
        }

        if (_consoleScrollView != null)
        {
            StartCoroutine(ScrollConsoleToBottom());
        }
    }

    /// <summary>
    /// Прокручивает консоль вниз
    /// </summary>
    private IEnumerator ScrollConsoleToBottom()
    {
        yield return null;
        if (_consoleScrollView != null)
        {
            _consoleScrollView.scrollOffset = new Vector2(0, float.MaxValue);
        }
    }

    /// <summary>
    /// Очищает консоль
    /// </summary>
    public void ClearConsole()
    {
        if (_consoleText != null)
        {
            _consoleText.text = "=== Python Console ===\n";
        }
    }
    
    /// <summary>
    /// Запрашивает ввод у пользователя (для функции input() в Python)
    /// </summary>
    public void RequestInput(string prompt, System.Action<string> onInputReceived)
    {
        if (_consoleInputField == null)
        {
            onInputReceived?.Invoke("");
            return;
        }

        _waitingForInput = true;
        _onInputReceived = onInputReceived;
        _inputResult = null;

        if (!string.IsNullOrEmpty(prompt))
        {
            WriteToConsoleInternal(prompt, false);
        }

        _consoleInputField.style.display = DisplayStyle.Flex;
        _consoleInputField.value = "";
        _consoleInputField.Focus();
    }
    
    /// <summary>
    /// Обработчик нажатия клавиш в поле ввода консоли
    /// </summary>
    private void OnConsoleInputKeyDown(KeyDownEvent evt)
    {
        if (!_waitingForInput || _consoleInputField == null)
            return;

        if (evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter)
        {
            evt.StopPropagation();
            evt.StopImmediatePropagation();
            SubmitConsoleInput();
        }
    }
    
    /// <summary>
    /// Обработчик команды выполнения (для Enter через ExecuteCommandEvent)
    /// Резервный вариант, если KeyDownEvent не сработал
    /// </summary>
    private void OnConsoleInputExecuteCommand(ExecuteCommandEvent evt)
    {
        if (!_waitingForInput || _consoleInputField == null)
            return;

        if (evt.commandName == "Submit")
        {
            evt.StopPropagation();
            SubmitConsoleInput();
        }
    }
    
    /// <summary>
    /// Отправляет введенное значение в input()
    /// </summary>
    private void SubmitConsoleInput()
    {

        if (!_waitingForInput || _consoleInputField == null)
            return;

        _waitingForInput = false;

        _inputResult = _consoleInputField.value ?? "";

        WriteToConsoleInternal(_inputResult, false);

        _consoleInputField.style.display = DisplayStyle.None;

        var callback = _onInputReceived;
        _onInputReceived = null;
        
        if (callback != null)
        {
            callback(_inputResult);
        }
    }
    
    /// <summary>
    /// Проверяет, ожидается ли ввод
    /// </summary>
    public bool IsWaitingForInput()
    {
        return _waitingForInput;
    }

    /// <summary>
    /// Получает код из редактора
    /// </summary>
    public string GetCode()
    {
        return _codeEditor != null ? _codeEditor.value : "";
    }

    /// <summary>
    /// Устанавливает код в редактор
    /// </summary>
    public void SetCode(string code)
    {
        if (_codeEditor != null)
        {
            _codeEditor.value = code ?? "";
        }
    }

    /// <summary>
    /// Получает уникальный ключ для сохранения
    /// </summary>
    private string GetSaveKey()
    {
        var sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        var objectName = gameObject.name;
        return $"PythonEditorUIToolkit_{sceneName}_{objectName}";
    }

    /// <summary>
    /// Загружает сохраненный текст
    /// </summary>
    private void LoadSavedText()
    {
        if (string.IsNullOrEmpty(_saveKey) || _codeEditor == null)
            return;

        var savedText = PlayerPrefs.GetString(_saveKey, "");
        if (!string.IsNullOrEmpty(savedText))
        {
            _codeEditor.value = savedText;
            _lastSavedText = savedText;
        }
    }

    /// <summary>
    /// Сохраняет текущий текст
    /// </summary>
    private void SaveText()
    {
        if (string.IsNullOrEmpty(_saveKey) || _codeEditor == null)
            return;

        string currentText = _codeEditor.value ?? "";
        if (currentText != _lastSavedText)
        {
            PlayerPrefs.SetString(_saveKey, currentText);
            PlayerPrefs.Save();
            _lastSavedText = currentText;
        }
    }

    /// <summary>
    /// Планирует отложенное сохранение
    /// </summary>
    private void ScheduleSave()
    {
        if (_saveCoroutine != null)
        {
            StopCoroutine(_saveCoroutine);
        }
        _saveCoroutine = StartCoroutine(SaveTextDelayed());
    }

    /// <summary>
    /// Корутина для отложенного сохранения
    /// </summary>
    private IEnumerator SaveTextDelayed()
    {
        yield return new WaitForSeconds(saveDelay);
        SaveText();
        _saveCoroutine = null;
    }
}
