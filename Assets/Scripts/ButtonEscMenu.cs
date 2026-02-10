using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public class ButtonEscMenu : MonoBehaviour
{
    private UIDocument _document;
    private Keyboard _keyboard;

    private VisualElement _pauseMenu;
    private Button _pauseButton;
    private Button _resumeButton;
    private Button _settingsButton;
    private Button _mainMenuButton;
    [SerializeField] private GameObject _editor;
    [SerializeField] private GameObject _console;

    private VisualElement _settingsContainer;
    private DropdownField _resolutionDropdown;
    private DropdownField _fullscreenDropdown;
    private Slider _musicSlider;
    private Slider _effectsSlider;
    private Label _musicValueLabel;
    private Label _effectsValueLabel;
    private Button _backSettingsButton;

    private Resolution[] _availableResolutions;

    [SerializeField] private AudioMixer _audioMixer;

    private const string MUSIC_VOLUME_PARAM = "MusicVolume";
    private const string EFFECTS_VOLUME_PARAM = "EffectsVolume";

    [SerializeField] private AudioClip _buttonHoverSound;
    [SerializeField] private AudioClip _buttonClickSound;
    [SerializeField] private AudioSource _uiAudioSource;
    [SerializeField] private AudioSource _uiAudioSourceClick;
    private float _lastHoverSoundTime = 0f;
    private const float HOVER_SOUND_COOLDOWN = 0.1f;
    
    private void OnValidate()
    {

        if (_uiAudioSource != null && _uiAudioSource.gameObject != this.gameObject)
        {

            _uiAudioSource = null;
        }
    }
    
    private void Awake()
    {
        _keyboard = Keyboard.current;
        _document = GetComponent<UIDocument>();

        if (_document == null)
        {
            Debug.LogError("ButtonEscMenu: UIDocument component not found!");
            return;
        }

        if (_document.rootVisualElement == null)
        {
            Debug.LogError("ButtonEscMenu: rootVisualElement is null! Make sure UIDocument has a sourceAsset assigned.");
            return;
        }

        _pauseMenu = _document.rootVisualElement.Q("PauseMenu") as VisualElement;
        _pauseButton = _document.rootVisualElement.Q("PauseButton") as Button;
        _resumeButton = _document.rootVisualElement.Q("ResumeButton") as Button;
        _settingsButton = _document.rootVisualElement.Q("SettingsButton") as Button;
        _mainMenuButton = _document.rootVisualElement.Q("MainMenuButton") as Button;

        _settingsContainer = _document.rootVisualElement.Q("SettingsContainer") as VisualElement;
        _resolutionDropdown = _document.rootVisualElement.Q("ResolutionDropdown") as DropdownField;
        _fullscreenDropdown = _document.rootVisualElement.Q("FullscreenDropdown") as DropdownField;
        _musicSlider = _document.rootVisualElement.Q("MusicSlider") as Slider;
        _effectsSlider = _document.rootVisualElement.Q("EffectsSlider") as Slider;
        _musicValueLabel = _document.rootVisualElement.Q("MusicValueLabel") as Label;
        _effectsValueLabel = _document.rootVisualElement.Q("EffectsValueLabel") as Label;
        _backSettingsButton = _document.rootVisualElement.Q("BackSettingsButton") as Button;

        if (_pauseButton != null)
            _pauseButton.RegisterCallback<ClickEvent>(OnPauseButtonClick);
        
        if (_resumeButton != null)
            _resumeButton.RegisterCallback<ClickEvent>(OnResumeClick);
        
        if (_settingsButton != null)
            _settingsButton.RegisterCallback<ClickEvent>(OnSettingsClick);
        
        if (_mainMenuButton != null)
            _mainMenuButton.RegisterCallback<ClickEvent>(OnMainMenuClick);
        
        if (_backSettingsButton != null)
            _backSettingsButton.RegisterCallback<ClickEvent>(OnBackSettingsClick);

        if (_musicSlider != null)
            _musicSlider.RegisterValueChangedCallback(OnMusicSliderChanged);
        
        if (_effectsSlider != null)
            _effectsSlider.RegisterValueChangedCallback(OnEffectsSliderChanged);

        InitializeSettings();
        LoadSettings();

        SetupUIAudioSource();
        SetupUIClickAudioSource();

        SetupButtonHoverSounds();
        SetupButtonClickSounds();
    }
    
    private void Start()
    {

        if (_document != null && _document.rootVisualElement != null)
        {

            if (_uiAudioSource != null && _buttonHoverSound != null)
            {
                SetupButtonHoverSounds();
            }
            if (_uiAudioSourceClick != null && _buttonClickSound != null)
            {
                SetupButtonClickSounds();
            }
        }

        _lastHoverSoundTime = Time.unscaledTime;
    }
    
    private void Update()
    {
        if (_keyboard != null && _keyboard[Key.Escape].wasPressedThisFrame)
        {
            TogglePauseMenu();
        }
    }
    
    private void InitializeSettings()
    {

        _availableResolutions = Screen.resolutions;
        List<string> resolutionOptions = new List<string>();
        
        foreach (var resolution in _availableResolutions)
        {
            resolutionOptions.Add($"{resolution.width}x{resolution.height}");
        }
        
        if (_resolutionDropdown != null)
            _resolutionDropdown.choices = resolutionOptions;

        if (_fullscreenDropdown != null)
            _fullscreenDropdown.choices = new List<string> { "Полноэкранный", "Оконный" };

        if (_musicSlider != null)
        {
            _musicSlider.lowValue = 0;
            _musicSlider.highValue = 100;
        }
        
        if (_effectsSlider != null)
        {
            _effectsSlider.lowValue = 0;
            _effectsSlider.highValue = 100;
        }
    }
    
    private void LoadSettings()
    {

        if (_resolutionDropdown != null && _resolutionDropdown.choices.Count > 0)
        {
            Resolution currentRes = Screen.currentResolution;
            string currentResString = $"{currentRes.width}x{currentRes.height}";
            int resIndex = _resolutionDropdown.choices.IndexOf(currentResString);
            if (resIndex >= 0)
            {
                _resolutionDropdown.index = resIndex;
            }
            _resolutionDropdown.RegisterValueChangedCallback(OnResolutionChanged);
        }

        if (_fullscreenDropdown != null)
        {
            _fullscreenDropdown.index = Screen.fullScreen ? 0 : 1;
            _fullscreenDropdown.RegisterValueChangedCallback(OnFullscreenChanged);
        }

        float musicVolume = PlayerPrefs.GetFloat("MusicVolume", 50f);
        float effectsVolume = PlayerPrefs.GetFloat("EffectsVolume", 50f);
        
        if (_musicSlider != null)
        {
            _musicSlider.value = musicVolume;
            if (_musicValueLabel != null)
                _musicValueLabel.text = $"{Mathf.RoundToInt(musicVolume)}%";
        }
        
        if (_effectsSlider != null)
        {
            _effectsSlider.value = effectsVolume;
            if (_effectsValueLabel != null)
                _effectsValueLabel.text = $"{Mathf.RoundToInt(effectsVolume)}%";
        }

        if (_audioMixer != null)
        {
            _audioMixer.SetFloat(MUSIC_VOLUME_PARAM, ConvertPercentToDecibels(musicVolume));
            _audioMixer.SetFloat(EFFECTS_VOLUME_PARAM, ConvertPercentToDecibels(effectsVolume));
        }
    }
    
    private void OnResolutionChanged(ChangeEvent<string> evt)
    {
        if (_resolutionDropdown != null && _availableResolutions != null)
        {
            int index = _resolutionDropdown.index;
            if (index >= 0 && index < _availableResolutions.Length)
            {
                Resolution selectedRes = _availableResolutions[index];
                Screen.SetResolution(selectedRes.width, selectedRes.height, Screen.fullScreen);
            }
        }
    }
    
    private void OnFullscreenChanged(ChangeEvent<string> evt)
    {
        if (_fullscreenDropdown != null)
        {
            bool isFullscreen = _fullscreenDropdown.index == 0;
            Screen.fullScreen = isFullscreen;
        }
    }
    
    private void OnMusicSliderChanged(ChangeEvent<float> evt)
    {
        float value = evt.newValue;
        if (_musicValueLabel != null)
            _musicValueLabel.text = $"{Mathf.RoundToInt(value)}%";
        
        PlayerPrefs.SetFloat("MusicVolume", value);
        PlayerPrefs.Save();

        if (_audioMixer != null)
        {
            float volumeInDb = ConvertPercentToDecibels(value);
            _audioMixer.SetFloat(MUSIC_VOLUME_PARAM, volumeInDb);
        }
    }
    
    private void OnEffectsSliderChanged(ChangeEvent<float> evt)
    {
        float value = evt.newValue;
        if (_effectsValueLabel != null)
            _effectsValueLabel.text = $"{Mathf.RoundToInt(value)}%";
        
        PlayerPrefs.SetFloat("EffectsVolume", value);
        PlayerPrefs.Save();

        if (_audioMixer != null)
        {
            float volumeInDb = ConvertPercentToDecibels(value);
            _audioMixer.SetFloat(EFFECTS_VOLUME_PARAM, volumeInDb);
        }
    }
    
    /// <summary>
    /// Преобразует значение в процентах (0-100) в децибелы для AudioMixer
    /// </summary>
    private float ConvertPercentToDecibels(float percent)
    {
        if (percent <= 0)
            return -80f;
        
        float linearValue = percent / 100f;
        float decibels = Mathf.Log10(linearValue) * 20f;
        
        return Mathf.Clamp(decibels, -80f, 0f);
    }
    
    /// <summary>
    /// Настраивает AudioSource для UI звуков
    /// </summary>
    private void SetupUIAudioSource()
    {
        if (_uiAudioSource == null)
        {
            _uiAudioSource = GetComponent<AudioSource>();
            
            if (_uiAudioSource == null)
            {
                _uiAudioSource = gameObject.AddComponent<AudioSource>();
                _uiAudioSource.playOnAwake = false;
                _uiAudioSource.loop = false;
                _uiAudioSource.ignoreListenerPause = true;
                
                if (_audioMixer != null)
                {
                    AudioMixerGroup[] groups = _audioMixer.FindMatchingGroups("Effects");
                    if (groups.Length > 0)
                    {
                        _uiAudioSource.outputAudioMixerGroup = groups[0];
                    }
                }
            }
            else
            {

                _uiAudioSource.ignoreListenerPause = true;
            }
        }
    }
    
    /// <summary>
    /// Настраивает AudioSource для UI звуков клика
    /// </summary>
    private void SetupUIClickAudioSource()
    {
        if (_uiAudioSourceClick == null)
        {

            if (_uiAudioSource != null)
            {
                _uiAudioSourceClick = _uiAudioSource;
            }
            else
            {

                _uiAudioSourceClick = gameObject.AddComponent<AudioSource>();
                _uiAudioSourceClick.playOnAwake = false;
                _uiAudioSourceClick.loop = false;
                _uiAudioSourceClick.ignoreListenerPause = true;
                
                if (_audioMixer != null)
                {
                    AudioMixerGroup[] groups = _audioMixer.FindMatchingGroups("Effects");
                    if (groups.Length > 0)
                    {
                        _uiAudioSourceClick.outputAudioMixerGroup = groups[0];
                    }
                }
            }
        }
        else
        {

            _uiAudioSourceClick.ignoreListenerPause = true;
        }
    }
    
    /// <summary>
    /// Настраивает воспроизведение звука при наведении на все кнопки
    /// </summary>
    private void SetupButtonHoverSounds()
    {
        if (_buttonHoverSound == null || _uiAudioSource == null)
            return;
        
        if (_document == null || _document.rootVisualElement == null)
            return;

        var allButtons = _document.rootVisualElement.Query<Button>().ToList();

        foreach (var button in allButtons)
        {
            button.UnregisterCallback<MouseEnterEvent>(OnButtonHover);
        }

        foreach (var button in allButtons)
        {
            button.RegisterCallback<MouseEnterEvent>(OnButtonHover);
        }
    }
    
    /// <summary>
    /// Настраивает воспроизведение звука при клике на все кнопки
    /// </summary>
    private void SetupButtonClickSounds()
    {
        if (_buttonClickSound == null || _uiAudioSourceClick == null)
            return;
        
        if (_document == null || _document.rootVisualElement == null)
            return;

        var allButtons = _document.rootVisualElement.Query<Button>().ToList();

        foreach (var button in allButtons)
        {
            button.UnregisterCallback<ClickEvent>(OnButtonClick);
        }

        foreach (var button in allButtons)
        {
            button.RegisterCallback<ClickEvent>(OnButtonClick);
        }
    }
    
    /// <summary>
    /// Обработчик события клика на кнопку (для автоматического воспроизведения звука)
    /// </summary>
    private void OnButtonClick(ClickEvent evt)
    {
        var button = evt.target as Button;
        if (button != null && button.enabledSelf)
        {
            PlayButtonClickSound();
        }
    }
    
    /// <summary>
    /// Обработчик события наведения мыши на кнопку
    /// </summary>
    private void OnButtonHover(MouseEnterEvent evt)
    {
        if (_buttonHoverSound == null || _uiAudioSource == null)
            return;

        if (Time.unscaledTime - _lastHoverSoundTime < HOVER_SOUND_COOLDOWN)
            return;
        
        var button = evt.target as Button;
        if (button != null && button.enabledSelf)
        {
            _uiAudioSource.PlayOneShot(_buttonHoverSound);
            _lastHoverSoundTime = Time.unscaledTime;
        }
    }

    private void TogglePauseMenu()
    {
        if (_pauseMenu != null)
        {
            bool isVisible = _pauseMenu.style.display == DisplayStyle.Flex;

            if (isVisible || (_settingsContainer != null && _settingsContainer.style.display == DisplayStyle.Flex))
            {

                if (_settingsContainer != null)
                {
                    _settingsContainer.style.display = DisplayStyle.None;
                }

                _pauseMenu.style.display = DisplayStyle.None;

                Time.timeScale = 1f;

                SetEditorPanelVisible(true);
            }
            else
            {

                CloseReferenceBook();

                _pauseMenu.style.display = DisplayStyle.Flex;

                Time.timeScale = 0f;

                SetEditorPanelVisible(false);
            }
        }
    }
    
    /// <summary>
    /// Проверяет, открыто ли ESC меню
    /// </summary>
    public bool IsPauseMenuOpen()
    {
        return _pauseMenu != null && _pauseMenu.style.display == DisplayStyle.Flex;
    }
    
    /// <summary>
    /// Закрывает справочник (вызывается при открытии ESC меню)
    /// </summary>
    private void CloseReferenceBook()
    {
        if (_document == null || _document.rootVisualElement == null)
            return;
            
        var referenceBook = _document.rootVisualElement.Q("ReferenceBookContainer") as VisualElement;
        if (referenceBook != null)
        {
            referenceBook.style.display = DisplayStyle.None;
        }
    }
    
    /// <summary>
    /// Воспроизводит звук клика кнопки
    /// </summary>
    private void PlayButtonClickSound()
    {
        if (_buttonClickSound == null || _uiAudioSourceClick == null)
            return;
        
        _uiAudioSourceClick.PlayOneShot(_buttonClickSound);
    }
    
    private void OnPauseButtonClick(ClickEvent evt)
    {

        TogglePauseMenu();
    }
    
    private void OnResumeClick(ClickEvent evt)
    {

        if (_pauseMenu != null)
        {

            if (_settingsContainer != null)
            {
                _settingsContainer.style.display = DisplayStyle.None;
            }

            _pauseMenu.style.display = DisplayStyle.None;
            Time.timeScale = 1f;

            SetEditorPanelVisible(true);
        }
    }
    
    private void OnSettingsClick(ClickEvent evt)
    {

        if (_settingsContainer != null)
        {
            _settingsContainer.style.display = DisplayStyle.Flex;
        }

        SetEditorPanelVisible(false);
    }
    
    private void OnBackSettingsClick(ClickEvent evt)
    {

        if (_settingsContainer != null)
        {
            _settingsContainer.style.display = DisplayStyle.None;
        }

        SetEditorPanelVisible(false);
    }
    
    private void OnMainMenuClick(ClickEvent evt)
    {

        Time.timeScale = 1f;
        SceneManager.LoadScene(0);
    }
    
    /// <summary>
    /// Управляет видимостью панели редактора
    /// </summary>
    /// <param name="visible">true - показать, false - скрыть</param>
    private void SetEditorPanelVisible(bool visible)
    {
        if (_editor != null)
        {
            _editor.SetActive(visible);
        }
        if (_console != null)
        {
            _console.SetActive(visible);
        }
    }
    
    /// <summary>
    /// Переподписывает все кнопки на звуки (для динамически создаваемых кнопок)
    /// </summary>
    public void RefreshButtonSounds()
    {
        SetupButtonHoverSounds();
        SetupButtonClickSounds();
    }
}
