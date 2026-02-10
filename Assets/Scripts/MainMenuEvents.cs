using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UIElements;
using UnityEngine.SceneManagement;

public class MainMenuEvents : MonoBehaviour
{
    private UIDocument _document;

    private Button _buttonStartGame;
    private Button _buttonSettingsGame;
    private Button _buttonOutGame;

    private VisualElement _levelsContainer;
    private VisualElement _levelsList;
    private Button _backLevelButton;

    private VisualElement _levelInfoContainer;
    private Label _levelInfoNumber;
    private Label _levelInfoName;
    private Label _levelInfoDescription;
    private Button _startLevelButton;
    private Button _backLevelInfoButton;
    private LevelData _selectedLevel;

    private VisualElement _settingsContainer;
    private DropdownField _resolutionDropdown;
    private DropdownField _fullscreenDropdown;
    private Slider _musicSlider;
    private Slider _effectsSlider;
    private Label _musicValueLabel;
    private Label _effectsValueLabel;
    private Button _backSettingsButton;

    private List<LevelData> _levels = new List<LevelData>();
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
    
    private void Awake()
    {
        _document = GetComponent<UIDocument>();

        _buttonStartGame = _document.rootVisualElement.Q("StartGameButton") as Button;
        _buttonSettingsGame = _document.rootVisualElement.Q("SettingsGameButton") as Button;
        _buttonOutGame = _document.rootVisualElement.Q("OutGameButton") as Button;

        _levelsContainer = _document.rootVisualElement.Q("LevelsContainer") as VisualElement;
        _levelsList = _document.rootVisualElement.Q("LevelsList") as VisualElement;
        _backLevelButton = _document.rootVisualElement.Q("BackLevelButton") as Button;

        _levelInfoContainer = _document.rootVisualElement.Q("LevelInfoContainer") as VisualElement;
        _levelInfoNumber = _document.rootVisualElement.Q("LevelInfoNumber") as Label;
        _levelInfoName = _document.rootVisualElement.Q("LevelInfoName") as Label;
        _levelInfoDescription = _document.rootVisualElement.Q("LevelInfoDescription") as Label;
        _startLevelButton = _document.rootVisualElement.Q("StartLevelButton") as Button;
        _backLevelInfoButton = _document.rootVisualElement.Q("BackLevelInfoButton") as Button;

        _settingsContainer = _document.rootVisualElement.Q("SettingsContainer") as VisualElement;
        _resolutionDropdown = _document.rootVisualElement.Q("ResolutionDropdown") as DropdownField;
        _fullscreenDropdown = _document.rootVisualElement.Q("FullscreenDropdown") as DropdownField;
        _musicSlider = _document.rootVisualElement.Q("MusicSlider") as Slider;
        _effectsSlider = _document.rootVisualElement.Q("EffectsSlider") as Slider;
        _musicValueLabel = _document.rootVisualElement.Q("MusicValueLabel") as Label;
        _effectsValueLabel = _document.rootVisualElement.Q("EffectsValueLabel") as Label;
        _backSettingsButton = _document.rootVisualElement.Q("BackSettingsButton") as Button;

        _buttonStartGame.RegisterCallback<ClickEvent>(OnClickStartGame);
        _buttonSettingsGame.RegisterCallback<ClickEvent>(OnClickSettingsGame);
        _buttonOutGame.RegisterCallback<ClickEvent>(OnClickOutGame);
        _backLevelButton.RegisterCallback<ClickEvent>(OnClickBackLevel);
        _startLevelButton.RegisterCallback<ClickEvent>(OnClickStartLevel);
        _backLevelInfoButton.RegisterCallback<ClickEvent>(OnClickBackLevelInfo);
        _backSettingsButton.RegisterCallback<ClickEvent>(OnClickBackSettings);

        _musicSlider.RegisterValueChangedCallback(OnMusicSliderChanged);
        _effectsSlider.RegisterValueChangedCallback(OnEffectsSliderChanged);

        InitializeLevels();
        InitializeSettings();
        LoadSettings();

        SetupUIAudioSource();

        SetupButtonHoverSounds();
    }
    
    /// <summary>
    /// Настраивает AudioSource для UI звуков (создает автоматически, если не назначен)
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

                if (_audioMixer != null)
                {
                    AudioMixerGroup[] groups = _audioMixer.FindMatchingGroups("Effects");
                    if (groups.Length > 0)
                    {
                        _uiAudioSource.outputAudioMixerGroup = groups[0];
                    }
                }
            }
        }
    }
    
    private void InitializeLevels()
    {
        AddLevel("TestConsole", "Консоль", "Просто изучение работы консоли без задания", 1);
        AddLevel("1 level", "Основы", "Просто соберите монетки PS: посмотрите справочник", 2);
        AddLevel("2 level", "Основы 2", "Учимся использовать переменные PS: посмотрите справочник", 3);
        AddLevel("3 level", "Основы 3", "Учимся работать с логическими операторами PS: посмотрите справочник", 4);
        AddLevel("4 level", "Финиш", "Воспользуйтесь всеми полученными знаниями и соберите все монетки PS: посмотрите справочник", 5);
        
        RefreshLevelsList();
    }
    
    public void AddLevel(string sceneName, string levelName, string description, int levelNumber)
    {
        _levels.Add(new LevelData(sceneName, levelName, description, levelNumber));
    }
    
    private void RefreshLevelsList()
    {
        _levelsList.Clear();

        var sortedLevels = _levels.OrderBy(l => l.levelNumber).ToList();
        
        foreach (var level in sortedLevels)
        {
            Button levelButton = new Button();
            levelButton.text = $"Уровень {level.levelNumber}: {level.levelName}";
            levelButton.AddToClassList("level-button");
            levelButton.userData = level;
            levelButton.RegisterCallback<ClickEvent>(ev => OnLevelSelected(level));
            levelButton.RegisterCallback<MouseEnterEvent>(OnButtonHover);
            _levelsList.Add(levelButton);
        }
    }
    
    private void OnLevelSelected(LevelData level)
    {
        _selectedLevel = level;
        _levelInfoNumber.text = $"Уровень {level.levelNumber}";
        _levelInfoName.text = level.levelName;
        _levelInfoDescription.text = level.description;
        
        _levelsContainer.style.display = DisplayStyle.None;
        _levelInfoContainer.style.display = DisplayStyle.Flex;
    }
    
    private void InitializeSettings()
    {

        _availableResolutions = Screen.resolutions;
        List<string> resolutionOptions = new List<string>();
        
        foreach (var resolution in _availableResolutions)
        {
            resolutionOptions.Add($"{resolution.width}x{resolution.height}");
        }
        
        _resolutionDropdown.choices = resolutionOptions;

        _fullscreenDropdown.choices = new List<string> { "Полноэкранный", "Оконный" };

        _musicSlider.lowValue = 0;
        _musicSlider.highValue = 100;
        _effectsSlider.lowValue = 0;
        _effectsSlider.highValue = 100;
    }
    
    private void LoadSettings()
    {

        Resolution currentRes = Screen.currentResolution;
        string currentResString = $"{currentRes.width}x{currentRes.height}";
        int resIndex = _resolutionDropdown.choices.IndexOf(currentResString);
        if (resIndex >= 0)
        {
            _resolutionDropdown.index = resIndex;
        }
        _resolutionDropdown.RegisterValueChangedCallback(OnResolutionChanged);

        _fullscreenDropdown.index = Screen.fullScreen ? 0 : 1;
        _fullscreenDropdown.RegisterValueChangedCallback(OnFullscreenChanged);

        float musicVolume = PlayerPrefs.GetFloat("MusicVolume", 50f);
        float effectsVolume = PlayerPrefs.GetFloat("EffectsVolume", 50f);
        
        _musicSlider.value = musicVolume;
        _effectsSlider.value = effectsVolume;
        _musicValueLabel.text = $"{Mathf.RoundToInt(musicVolume)}%";
        _effectsValueLabel.text = $"{Mathf.RoundToInt(effectsVolume)}%";

        if (_audioMixer != null)
        {
            _audioMixer.SetFloat(MUSIC_VOLUME_PARAM, ConvertPercentToDecibels(musicVolume));
            _audioMixer.SetFloat(EFFECTS_VOLUME_PARAM, ConvertPercentToDecibels(effectsVolume));
        }
    }
    
    private void OnResolutionChanged(ChangeEvent<string> evt)
    {
        int index = _resolutionDropdown.index;
        if (index >= 0 && index < _availableResolutions.Length)
        {
            Resolution selectedRes = _availableResolutions[index];
            Screen.SetResolution(selectedRes.width, selectedRes.height, Screen.fullScreen);
        }
    }
    
    private void OnFullscreenChanged(ChangeEvent<string> evt)
    {
        bool isFullscreen = _fullscreenDropdown.index == 0;
        Screen.fullScreen = isFullscreen;
    }
    
    private void OnMusicSliderChanged(ChangeEvent<float> evt)
    {
        float value = evt.newValue;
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
    /// <param name="percent">Значение от 0 до 100</param>
    /// <returns>Значение в децибелах (-80 до 0)</returns>
    private float ConvertPercentToDecibels(float percent)
    {
        if (percent <= 0)
            return -80f;

        float linearValue = percent / 100f;

        float decibels = Mathf.Log10(linearValue) * 20f;

        return Mathf.Clamp(decibels, -80f, 0f);
    }
    
    /// <summary>
    /// Настраивает воспроизведение звука при наведении на все кнопки с классом "button"
    /// </summary>
    private void SetupButtonHoverSounds()
    {
        if (_buttonHoverSound == null || _uiAudioSource == null)
            return;

        var buttons = _document.rootVisualElement.Query<Button>(className: "button").ToList();
        foreach (var button in buttons)
        {
            button.RegisterCallback<MouseEnterEvent>(OnButtonHover);
            button.RegisterCallback<ClickEvent>(OnButtonClick);
        }

        var levelButtons = _document.rootVisualElement.Query<Button>(className: "level-button").ToList();
        foreach (var button in levelButtons)
        {
            button.RegisterCallback<MouseEnterEvent>(OnButtonHover);
            button.RegisterCallback<ClickEvent>(OnButtonClick);
        }

        var backButtons = _document.rootVisualElement.Query<Button>(className: "back-button").ToList();
        foreach (var button in backButtons)
        {
            button.RegisterCallback<MouseEnterEvent>(OnButtonHover);
            button.RegisterCallback<ClickEvent> (OnButtonClick);
        }
    }
    
    /// <summary>
    /// Обработчик события мыши на кнопку
    /// </summary>
    private void OnButtonHover(MouseEnterEvent evt)
    {
        if (_buttonHoverSound == null || _uiAudioSource == null)
            return;

        if (Time.time - _lastHoverSoundTime < HOVER_SOUND_COOLDOWN)
            return;

        var button = evt.target as Button;
        if (button != null && button.enabledSelf)
        {

            _uiAudioSource.PlayOneShot(_buttonHoverSound);
            _lastHoverSoundTime = Time.time;
        }
    }

    private void OnButtonClick(ClickEvent evt)
    {
        if (_buttonHoverSound == null || _uiAudioSourceClick == null)
            return;

        if (Time.time - _lastHoverSoundTime < HOVER_SOUND_COOLDOWN)
            return;

        var button = evt.target as Button;
        if (button != null && button.enabledSelf)
        {

            _uiAudioSource.PlayOneShot(_buttonClickSound);
            _lastHoverSoundTime = Time.time;
        }
    }

    private void OnClickStartGame(ClickEvent ev)
    {
        _levelsContainer.style.display = DisplayStyle.Flex;
    }
    
    private void OnClickBackLevel(ClickEvent ev)
    {
        _levelsContainer.style.display = DisplayStyle.None;
    }
    
    private void OnClickStartLevel(ClickEvent ev)
    {
        if (_selectedLevel != null)
        {
            SceneManager.LoadScene(_selectedLevel.sceneName);
        }
    }
    
    private void OnClickBackLevelInfo(ClickEvent ev)
    {
        _levelInfoContainer.style.display = DisplayStyle.None;
        _levelsContainer.style.display = DisplayStyle.Flex;
    }
    
    private void OnClickSettingsGame(ClickEvent ev)
    {
        _settingsContainer.style.display = DisplayStyle.Flex;
    }
    
    private void OnClickBackSettings(ClickEvent ev)
    {
        _settingsContainer.style.display = DisplayStyle.None;
    }
    
    private void OnClickOutGame(ClickEvent ev)
    {
        Application.Quit();
    }
}
