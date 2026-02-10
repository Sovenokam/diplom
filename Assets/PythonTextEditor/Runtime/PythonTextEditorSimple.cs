using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace PythonGames.TextEditor
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public class PythonTextEditorSimple : UIBehaviour, IPointerClickHandler
    {
        [Header("References")]
        [SerializeField] private InputField inputField;
        [SerializeField] private RectTransform viewport;
        [SerializeField] private PythonSyntaxTheme theme;
        [SerializeField] private bool autoCreateUI = true;
        
        [Header("Console")]
        public GameObject Console;
        [SerializeField] private bool autoScrollConsole = true;

        [Header("Content")]
        [TextArea(5, 10)]
        [SerializeField] private string initialText = "";

        [Header("Zoom")]
        [SerializeField] private bool enableZoomWithCtrlScroll = true;
        [SerializeField, Min(1f)] private float zoomStep = 2f;
        [SerializeField, Min(4f)] private float minFontSize = 10f;
        [SerializeField, Min(4f)] private float maxFontSize = 40f;

        private Text _inputText;
        private float _currentFontSize;
        
        // Консоль
        private ScrollRect _consoleScrollRect;
        private Text _consoleText;
        private bool _consoleInitialized = false;
        private float _consoleFontSize = 14f;
        
        // Ввод для input()
        private InputField _consoleInputField;
        private bool _waitingForInput = false;
        private string _inputResult = null;
        private string _inputPrompt = "";
        private System.Action<string> _onInputReceived = null;

        // Undo
        private readonly Stack<string> _undoStack = new Stack<string>(64);
        private string _lastText;
        private bool _isRestoringUndo;

        // Сохранение
        private string _saveKey;
        private Coroutine _saveCoroutine;
        private const float SaveDelay = 0.5f; // Задержка перед сохранением после изменения текста

        protected override void Awake()
        {
            base.Awake();

            if (!Application.isPlaying)
            {
                return;
            }

            EnsureTheme();
            EnsureUiGraph();
            ConfigureTextComponents();
            ConfigureInputField();
            
            // Инициализируем консоль
            InitializeConsole();

            // Инициализируем ключ сохранения
            _saveKey = GetSaveKey();

            // Загружаем сохраненный текст
            LoadSavedText();

            // Инициализируем историю.
            _lastText = inputField.text;
        }

        protected override void OnEnable()
        {
            base.OnEnable();

            if (!Application.isPlaying)
            {
                return;
            }

            Subscribe(true);

            // Автоматически берём фокус при включении компонента.
            if (inputField != null)
            {
                StartCoroutine(FocusInputFieldDelayed());
            }
        }

        protected override void OnDisable()
        {
            base.OnDisable();

            if (!Application.isPlaying)
            {
                return;
            }

            Subscribe(false);

            // Сохраняем текст при отключении компонента
            SaveText();
        }

        private void OnApplicationQuit()
        {
            // Сохраняем текст при выходе из игры
            SaveText();
        }

        private void Update()
        {
            if (!Application.isPlaying || !isActiveAndEnabled || inputField == null)
            {
                return;
            }

            HandleUndoInput();
            HandleTabInput();
            HandleZoomInput();
            HandleConsoleZoomInput();
            HandleConsoleInput();
        }


        private void EnsureTheme()
        {
            if (theme == null)
            {
                theme = PythonSyntaxTheme.CreateRuntimeFallback();
            }
        }

        private void EnsureUiGraph()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            var rect = GetComponent<RectTransform>();

            if (viewport == null || inputField == null)
            {
                if (autoCreateUI)
                {
                    BuildRuntimeUi(rect);
                }
            }

            _inputText = inputField.textComponent;
            // Стандартный InputField не имеет textViewport, используем RectTransform текста
            if (viewport == null && _inputText != null)
            {
                viewport = _inputText.rectTransform.parent as RectTransform;
            }
        }

        private void BuildRuntimeUi(RectTransform host)
        {
            var image = GetComponent<Image>() ?? gameObject.AddComponent<Image>();
            image.color = theme.BackgroundColor;
            image.raycastTarget = true;

            if (viewport == null)
            {
                var viewportGo = new GameObject("Text Area", typeof(RectTransform), typeof(RectMask2D));
                viewport = viewportGo.GetComponent<RectTransform>();
                viewport.SetParent(transform, false);
                viewport.anchorMin = Vector2.zero;
                viewport.anchorMax = Vector2.one;
                viewport.offsetMin = theme.ViewportPadding;
                viewport.offsetMax = -theme.ViewportPadding;
            }

            // Создаем текстовый компонент
            var textGo = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer));
            var textRect = textGo.GetComponent<RectTransform>();
            textRect.SetParent(viewport, false);
            textRect.anchorMin = new Vector2(0f, 0f);
            textRect.anchorMax = new Vector2(1f, 1f);
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            _inputText = textGo.AddComponent<Text>();
            _inputText.font = theme.FontAsset != null ? theme.FontAsset.sourceFontFile : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _inputText.fontSize = (int)theme.FontSize;
            _inputText.color = theme.DefaultColor;
            _inputText.text = string.Empty;
            _inputText.supportRichText = false;
            _inputText.alignment = TextAnchor.UpperLeft;
            _inputText.horizontalOverflow = HorizontalWrapMode.Overflow;
            _inputText.verticalOverflow = VerticalWrapMode.Overflow;

            inputField = inputField ?? gameObject.AddComponent<InputField>();
            inputField.textComponent = _inputText;
        }

        private void ConfigureTextComponents()
        {
            if (_inputText == null && inputField != null)
            {
                _inputText = inputField.textComponent;
            }

            if (_inputText == null)
            {
                throw new InvalidOperationException("PythonTextEditorSimple requires input Text component.");
            }

            var font = theme.FontAsset != null ? theme.FontAsset.sourceFontFile : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            _inputText.font = font;
            _currentFontSize = theme.FontSize;
            _inputText.fontSize = (int)_currentFontSize;
            _inputText.color = theme.DefaultColor;

            if (viewport != null)
            {
                viewport.offsetMin = theme.ViewportPadding;
                viewport.offsetMax = -theme.ViewportPadding;
            }
        }

        private void ConfigureInputField()
        {
            inputField.lineType = InputField.LineType.MultiLineNewline;
            inputField.caretColor = theme.CaretColor;
            inputField.selectionColor = theme.SelectionColor;
            inputField.text = string.IsNullOrEmpty(inputField.text) ? initialText : inputField.text;
        }

        private void Subscribe(bool subscribe)
        {
            if (inputField == null)
            {
                return;
            }

            if (subscribe)
            {
                inputField.onValueChanged.AddListener(OnTextChanged);
            }
            else
            {
                inputField.onValueChanged.RemoveListener(OnTextChanged);
            }
        }

        private void OnTextChanged(string currentText)
        {
            // Запоминаем старое состояние для Undo.
            if (!_isRestoringUndo)
            {
                if (_lastText != null && !string.Equals(_lastText, currentText, StringComparison.Ordinal))
                {
                    _undoStack.Push(_lastText);
                    if (_undoStack.Count > 128)
                    {
                        // Ограничение размера стека
                    }
                }

                _lastText = currentText;

                // Отложенное сохранение текста
                ScheduleSave();
            }
        }

        private void HandleTabInput()
        {
            if (!inputField.isFocused)
            {
                return;
            }

            var keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (keyboard.tabKey.wasPressedThisFrame)
            {
                var shift = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
                var start = Math.Min(inputField.selectionAnchorPosition, inputField.selectionFocusPosition);
                var end = Math.Max(inputField.selectionAnchorPosition, inputField.selectionFocusPosition);

                if (shift)
                {
                    OutdentSelection();
                }
                else
                {
                    if (start == end)
                    {
                        return;
                    }
                    IndentSelection();
                }
            }
        }

        private void HandleZoomInput()
        {
            if (!enableZoomWithCtrlScroll)
            {
                return;
            }

            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard == null || mouse == null)
            {
                return;
            }

            if (!(keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed))
            {
                return;
            }

            var scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) < 0.01f)
            {
                return;
            }

            var direction = Mathf.Sign(scroll);
            _currentFontSize = Mathf.Clamp(_currentFontSize + direction * zoomStep, minFontSize, maxFontSize);
            ApplyCurrentFontSize();
        }

        private void HandleConsoleZoomInput()
        {
            if (!enableZoomWithCtrlScroll || !_consoleInitialized || _consoleText == null)
            {
                return;
            }

            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard == null || mouse == null)
            {
                return;
            }

            // Проверяем, что курсор над консолью
            if (Console != null && Console.activeSelf)
            {
                var mousePos = mouse.position.ReadValue();
                var consoleRect = Console.GetComponent<RectTransform>();
                if (consoleRect != null && RectTransformUtility.RectangleContainsScreenPoint(consoleRect, mousePos))
                {
                    if (keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed)
                    {
                        var scroll = mouse.scroll.ReadValue().y;
                        if (Mathf.Abs(scroll) > 0.01f)
                        {
                            var direction = Mathf.Sign(scroll);
                            _consoleFontSize = Mathf.Clamp(_consoleFontSize + direction * zoomStep, minFontSize, maxFontSize);
                            _consoleText.fontSize = (int)_consoleFontSize;
                        }
                    }
                }
            }
        }

        private void HandleUndoInput()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            var ctrl = keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed;
            if (!ctrl || !keyboard.zKey.wasPressedThisFrame)
            {
                return;
            }

            if (_undoStack.Count == 0)
            {
                return;
            }

            var previous = _undoStack.Pop();
            _isRestoringUndo = true;
            inputField.text = previous;
            _isRestoringUndo = false;
            _lastText = previous;

            var caret = inputField.text != null ? inputField.text.Length : 0;
            inputField.caretPosition = caret;
            inputField.selectionAnchorPosition = caret;
            inputField.selectionFocusPosition = caret;
        }

        private void IndentSelection()
        {
            const string tab = "\t";
            var text = inputField.text ?? string.Empty;
            var start = Math.Min(inputField.selectionAnchorPosition, inputField.selectionFocusPosition);
            var end = Math.Max(inputField.selectionAnchorPosition, inputField.selectionFocusPosition);

            if (start == end)
            {
                inputField.text = text.Substring(0, start) + tab + text.Substring(end);
                inputField.caretPosition = start + tab.Length;
                inputField.selectionAnchorPosition = start + tab.Length;
                inputField.selectionFocusPosition = start + tab.Length;
                return;
            }

            // Блочный отступ для выделения
            var lines = text.Substring(start, end - start).Split('\n');
            var result = new System.Text.StringBuilder();
            for (int i = 0; i < lines.Length; i++)
            {
                if (i > 0) result.Append('\n');
                result.Append(tab);
                result.Append(lines[i]);
            }

            inputField.text = text.Substring(0, start) + result.ToString() + text.Substring(end);
            inputField.caretPosition = start;
            inputField.selectionAnchorPosition = start;
            inputField.selectionFocusPosition = start + result.Length;
        }

        private void OutdentSelection()
        {
            const string tab = "\t";
            var text = inputField.text ?? string.Empty;
            var start = Math.Min(inputField.selectionAnchorPosition, inputField.selectionFocusPosition);
            var end = Math.Max(inputField.selectionAnchorPosition, inputField.selectionFocusPosition);

            if (start == end)
            {
                start = Mathf.Max(0, start - tab.Length);
                if (text.Substring(start, Math.Min(tab.Length, text.Length - start)) == tab)
                {
                    inputField.text = text.Substring(0, start) + text.Substring(start + tab.Length);
                    inputField.caretPosition = start;
                    inputField.selectionAnchorPosition = start;
                    inputField.selectionFocusPosition = start;
                }
                return;
            }

            // Блочное удаление отступа
            var block = text.Substring(start, end - start);
            var lines = block.Split('\n');
            var result = new System.Text.StringBuilder();
            for (int i = 0; i < lines.Length; i++)
            {
                if (i > 0) result.Append('\n');
                if (lines[i].StartsWith(tab))
                {
                    result.Append(lines[i].Substring(tab.Length));
                }
                else
                {
                    result.Append(lines[i]);
                }
            }

            inputField.text = text.Substring(0, start) + result.ToString() + text.Substring(end);
            inputField.caretPosition = start;
            inputField.selectionAnchorPosition = start;
            inputField.selectionFocusPosition = start + result.Length;
        }

        private void ApplyCurrentFontSize()
        {
            if (_inputText != null)
            {
                _inputText.fontSize = (int)_currentFontSize;
            }
        }

        private IEnumerator FocusInputFieldDelayed()
        {
            yield return null;

            if (inputField == null)
            {
                yield break;
            }

            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(inputField.gameObject);
            }

            inputField.ActivateInputField();
            var len = inputField.text != null ? inputField.text.Length : 0;
            inputField.caretPosition = len;
            inputField.selectionAnchorPosition = len;
            inputField.selectionFocusPosition = len;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!Application.isPlaying || inputField == null)
            {
                return;
            }

            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(inputField.gameObject);
            }

            inputField.ActivateInputField();
            inputField.Select();
        }

        /// <summary>
        /// Получает уникальный ключ для сохранения текста на основе сцены и GameObject
        /// </summary>
        private string GetSaveKey()
        {
            var sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            var objectName = gameObject.name;
            return $"PythonTextEditor_{sceneName}_{objectName}";
        }

        /// <summary>
        /// Загружает сохраненный текст из PlayerPrefs
        /// </summary>
        private void LoadSavedText()
        {
            if (string.IsNullOrEmpty(_saveKey) || inputField == null)
            {
                return;
            }

            var savedText = PlayerPrefs.GetString(_saveKey, string.Empty);
            if (!string.IsNullOrEmpty(savedText))
            {
                // Используем сохраненный текст только если initialText пустой или если есть сохранение
                if (string.IsNullOrEmpty(initialText) || PlayerPrefs.HasKey(_saveKey))
                {
                    inputField.text = savedText;
                }
            }
        }

        /// <summary>
        /// Сохраняет текущий текст в PlayerPrefs
        /// </summary>
        private void SaveText()
        {
            if (string.IsNullOrEmpty(_saveKey) || inputField == null)
            {
                return;
            }

            var textToSave = inputField.text ?? string.Empty;
            PlayerPrefs.SetString(_saveKey, textToSave);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Планирует отложенное сохранение текста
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
        /// Корутина для отложенного сохранения текста
        /// </summary>
        private IEnumerator SaveTextDelayed()
        {
            yield return new WaitForSeconds(SaveDelay);
            SaveText();
            _saveCoroutine = null;
        }

        /// <summary>
        /// Получает текущий код из редактора
        /// </summary>
        public string GetCode()
        {
            return inputField != null ? inputField.text : string.Empty;
        }

        /// <summary>
        /// Устанавливает код в редактор
        /// </summary>
        public void SetCode(string code)
        {
            if (inputField != null)
            {
                inputField.text = code ?? string.Empty;
            }
        }

        /// <summary>
        /// Получает компонент Image для изменения цвета фона
        /// </summary>
        public Image GetBackgroundImage()
        {
            return GetComponent<Image>();
        }

        /// <summary>
        /// Устанавливает цвет фона редактора
        /// </summary>
        public void SetBackgroundColor(Color color)
        {
            var image = GetBackgroundImage();
            if (image != null)
            {
                image.color = color;
            }
        }

        /// <summary>
        /// Получает исходный цвет фона из темы
        /// </summary>
        public Color GetDefaultBackgroundColor()
        {
            return theme != null ? theme.BackgroundColor : new Color(0.07f, 0.07f, 0.08f, 0.95f);
        }

        /// <summary>
        /// Инициализирует консоль для вывода
        /// </summary>
        private void InitializeConsole()
        {
            if (Console == null)
            {
                _consoleInitialized = false;
                return;
            }

            // Очищаем консоль
            foreach (Transform child in Console.transform)
            {
                Destroy(child.gameObject);
            }

            // Создаем ScrollView
            var scrollViewGo = new GameObject("ConsoleScrollView", typeof(RectTransform));
            scrollViewGo.transform.SetParent(Console.transform, false);
            
            var scrollRect = scrollViewGo.GetComponent<RectTransform>();
            scrollRect.anchorMin = Vector2.zero;
            scrollRect.anchorMax = Vector2.one;
            scrollRect.offsetMin = Vector2.zero;
            scrollRect.offsetMax = Vector2.zero;

            _consoleScrollRect = scrollViewGo.AddComponent<ScrollRect>();
            _consoleScrollRect.horizontal = false;
            _consoleScrollRect.vertical = true;
            _consoleScrollRect.movementType = ScrollRect.MovementType.Clamped;

            // Создаем Content для текста
            var contentGo = new GameObject("Content", typeof(RectTransform));
            contentGo.transform.SetParent(scrollViewGo.transform, false);
            
            var contentRect = contentGo.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0, 1);
            contentRect.anchorMax = new Vector2(1, 1);
            contentRect.pivot = new Vector2(0, 1);
            contentRect.sizeDelta = new Vector2(0, 100);

            // Добавляем ContentSizeFitter
            var fitter = contentGo.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

            // Добавляем VerticalLayoutGroup
            var layout = contentGo.AddComponent<VerticalLayoutGroup>();
            layout.childForceExpandHeight = false;
            layout.childControlHeight = true;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.padding = new RectOffset(5, 5, 5, 5);

            // Создаем Text компонент
            var textGo = new GameObject("ConsoleText", typeof(RectTransform));
            textGo.transform.SetParent(contentGo.transform, false);
            
            _consoleText = textGo.AddComponent<Text>();
            _consoleText.font = theme.FontAsset != null ? theme.FontAsset.sourceFontFile : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _consoleFontSize = 14f;
            _consoleText.fontSize = (int)_consoleFontSize;
            _consoleText.color = Color.white;
            _consoleText.alignment = TextAnchor.UpperLeft;
            _consoleText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _consoleText.verticalOverflow = VerticalWrapMode.Overflow;
            _consoleText.text = "=== Python Console ===\n";

            // Добавляем LayoutElement
            var layoutElement = textGo.AddComponent<LayoutElement>();
            layoutElement.preferredHeight = -1;
            layoutElement.flexibleHeight = 1;

            _consoleScrollRect.content = contentRect;
            _consoleScrollRect.viewport = scrollRect;

            // Создаем InputField для ввода в консоль
            var inputGo = new GameObject("ConsoleInputField", typeof(RectTransform));
            inputGo.transform.SetParent(contentGo.transform, false);
            
            var inputRect = inputGo.GetComponent<RectTransform>();
            inputRect.anchorMin = new Vector2(0, 1);
            inputRect.anchorMax = new Vector2(1, 1);
            inputRect.pivot = new Vector2(0, 1);
            inputRect.sizeDelta = new Vector2(0, 30);
            
            var inputBackground = inputGo.AddComponent<Image>();
            inputBackground.color = new Color(0.2f, 0.2f, 0.2f, 0.8f);
            
            var inputTextGo = new GameObject("InputText", typeof(RectTransform));
            inputTextGo.transform.SetParent(inputGo.transform, false);
            
            var inputTextRect = inputTextGo.GetComponent<RectTransform>();
            inputTextRect.anchorMin = Vector2.zero;
            inputTextRect.anchorMax = Vector2.one;
            inputTextRect.offsetMin = new Vector2(5, 2);
            inputTextRect.offsetMax = new Vector2(-5, -2);
            
            var inputTextComponent = inputTextGo.AddComponent<Text>();
            inputTextComponent.font = _consoleText.font;
            inputTextComponent.fontSize = (int)_consoleFontSize;
            inputTextComponent.color = Color.white;
            inputTextComponent.alignment = TextAnchor.MiddleLeft;
            inputTextComponent.horizontalOverflow = HorizontalWrapMode.Overflow;
            inputTextComponent.verticalOverflow = VerticalWrapMode.Truncate;
            
            _consoleInputField = inputGo.AddComponent<InputField>();
            _consoleInputField.textComponent = inputTextComponent;
            _consoleInputField.lineType = InputField.LineType.SingleLine;
            _consoleInputField.characterLimit = 1000;
            
            // Добавляем LayoutElement для InputField
            var inputLayoutElement = inputGo.AddComponent<LayoutElement>();
            inputLayoutElement.preferredHeight = 30;
            inputLayoutElement.flexibleHeight = 0;
            
            // Скрываем InputField по умолчанию
            inputGo.SetActive(false);

            _consoleInitialized = true;
        }

        /// <summary>
        /// Выводит сообщение в консоль
        /// </summary>
        public void WriteToConsole(string message, Color? color = null)
        {
            if (!_consoleInitialized || _consoleText == null)
                return;

            var timestamp = DateTime.Now.ToString("HH:mm:ss");
            _consoleText.text += $"[{timestamp}] {message}\n";

            // Автопрокрутка вниз
            if (autoScrollConsole && _consoleScrollRect != null)
            {
                StartCoroutine(ScrollToBottomDelayed());
            }
        }

        /// <summary>
        /// Выводит ошибку в консоль (красным цветом)
        /// </summary>
        public void WriteErrorToConsole(string message)
        {
            if (!_consoleInitialized || _consoleText == null)
                return;

            var timestamp = DateTime.Now.ToString("HH:mm:ss");
            _consoleText.text += $"[{timestamp}] <color=red>ERROR: {message}</color>\n";

            // Автопрокрутка вниз
            if (autoScrollConsole && _consoleScrollRect != null)
            {
                StartCoroutine(ScrollToBottomDelayed());
            }
        }

        /// <summary>
        /// Очищает консоль
        /// </summary>
        public void ClearConsole()
        {
            if (!_consoleInitialized || _consoleText == null)
                return;

            _consoleText.text = "=== Python Console ===\n";
        }

        /// <summary>
        /// Прокручивает консоль вниз с задержкой (для обновления layout)
        /// </summary>
        private IEnumerator ScrollToBottomDelayed()
        {
            yield return null; // Ждем обновления layout
            if (_consoleScrollRect != null)
            {
                _consoleScrollRect.verticalNormalizedPosition = 0f;
            }
        }

        /// <summary>
        /// Запрашивает ввод у пользователя (для функции input() в Python)
        /// </summary>
        public void RequestInput(string prompt, System.Action<string> onInputReceived)
        {
            if (!_consoleInitialized || _consoleInputField == null)
            {
                onInputReceived?.Invoke("");
                return;
            }

            _waitingForInput = true;
            _inputPrompt = prompt ?? "";
            _onInputReceived = onInputReceived;
            _inputResult = null;

            // Выводим приглашение в консоль
            if (!string.IsNullOrEmpty(_inputPrompt))
            {
                WriteToConsole(_inputPrompt);
            }

            // Показываем и активируем InputField
            _consoleInputField.gameObject.SetActive(true);
            _consoleInputField.text = "";
            
            // Подписываемся на событие завершения ввода (Enter)
            _consoleInputField.onEndEdit.RemoveAllListeners();
            _consoleInputField.onEndEdit.AddListener(OnConsoleInputEndEdit);
            
            // Настраиваем InputField для однострочного ввода с подтверждением Enter
            _consoleInputField.lineType = InputField.LineType.SingleLine;
            
            // Фокусируемся на InputField
            StartCoroutine(FocusConsoleInputDelayed());
        }

        /// <summary>
        /// Обработчик завершения ввода в консоли (при потере фокуса возвращает фокус обратно)
        /// </summary>
        private void OnConsoleInputEndEdit(string value)
        {
            // Если ожидается ввод и фокус потерян (не через Enter), возвращаем фокус
            if (_waitingForInput && _consoleInputField != null && !_consoleInputField.isFocused)
            {
                var keyboard = Keyboard.current;
                // Если Enter не нажат, возвращаем фокус
                if (keyboard == null || (!keyboard.enterKey.isPressed && !keyboard.numpadEnterKey.isPressed))
                {
                    StartCoroutine(FocusConsoleInputDelayed());
                }
            }
        }

        /// <summary>
        /// Фокусируется на InputField консоли с задержкой
        /// </summary>
        private IEnumerator FocusConsoleInputDelayed()
        {
            yield return null;
            
            if (_consoleInputField != null && _waitingForInput)
            {
                if (EventSystem.current != null)
                {
                    EventSystem.current.SetSelectedGameObject(_consoleInputField.gameObject);
                }
                
                _consoleInputField.ActivateInputField();
                _consoleInputField.Select();
            }
        }

        /// <summary>
        /// Обрабатывает ввод в консоли (проверяет нажатие Enter)
        /// </summary>
        private void HandleConsoleInput()
        {
            if (!_waitingForInput || _consoleInputField == null || !_consoleInputField.gameObject.activeSelf)
                return;

            var keyboard = Keyboard.current;
            if (keyboard == null)
                return;

            // Проверяем нажатие Enter
            if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
            {
                // Получаем введенное значение
                _inputResult = _consoleInputField.text ?? "";
                
                // Выводим введенное значение в консоль
                WriteToConsole(_inputResult);
                
                // Скрываем InputField
                _consoleInputField.gameObject.SetActive(false);
                
                // Вызываем callback
                _waitingForInput = false;
                var callback = _onInputReceived;
                _onInputReceived = null;
                
                if (callback != null)
                {
                    callback(_inputResult);
                }
            }
        }

        /// <summary>
        /// Проверяет, ожидается ли ввод
        /// </summary>
        public bool IsWaitingForInput()
        {
            return _waitingForInput;
        }
    }
}

