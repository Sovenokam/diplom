using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;

/// <summary>
/// Простой скрипт для воспроизведения звука при наведении и клике на элемент Canvas
/// Можно добавить на любой UI элемент (Button, Image, Panel и т.д.)
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class CanvasHoverSound : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
{
    [Header("Звук")]
    [SerializeField] private AudioClip hoverSound;
    [SerializeField] private AudioClip clickSound;

    [Header("AudioSource (опционально)")]
    [Tooltip("Если не назначен, будет использован глобальный UI AudioSource или создан новый")]
    [SerializeField] private AudioSource audioSourceHover;
    [SerializeField] private AudioSource audioSourceClick;

    [Header("Настройки")]
    [Tooltip("Минимальная задержка между воспроизведениями звука (в секундах)")]
    [SerializeField] private float cooldown = 0.1f;
    
    [Tooltip("Использовать глобальный AudioMixer для звуков UI")]
    [SerializeField] private AudioMixerGroup audioMixerGroup;
    
    private float lastPlayTime = 0f;
    
    private void Awake()
    {

        SetupAudioSource();
        SetupClickAudioSource();
    }
    
    /// <summary>
    /// Настраивает AudioSource для воспроизведения звука при наведении
    /// </summary>
    private void SetupAudioSource()
    {
        if (audioSourceHover == null)
        {

            CanvasHoverSound[] allHoverSounds = FindObjectsByType<CanvasHoverSound>(FindObjectsSortMode.None);
            foreach (var hoverSoundComponent in allHoverSounds)
            {
                if (hoverSoundComponent.audioSourceHover != null && hoverSoundComponent != this)
                {
                    audioSourceHover = hoverSoundComponent.audioSourceHover;
                    return;
                }
            }

            GameObject audioSourceObject = new GameObject("UI AudioSource Hover");
            audioSourceObject.transform.SetParent(transform);
            audioSourceHover = audioSourceObject.AddComponent<AudioSource>();
            audioSourceHover.playOnAwake = false;
            audioSourceHover.loop = false;
            audioSourceHover.ignoreListenerPause = true;

            if (audioMixerGroup != null)
            {
                audioSourceHover.outputAudioMixerGroup = audioMixerGroup;
            }
        }
        else
        {

            audioSourceHover.ignoreListenerPause = true;
            
            if (audioMixerGroup != null)
            {
                audioSourceHover.outputAudioMixerGroup = audioMixerGroup;
            }
        }
    }
    
    /// <summary>
    /// Настраивает AudioSource для воспроизведения звука при клике
    /// </summary>
    private void SetupClickAudioSource()
    {
        if (audioSourceClick == null)
        {

            CanvasHoverSound[] allHoverSounds = FindObjectsByType<CanvasHoverSound>(FindObjectsSortMode.None);
            foreach (var hoverSoundComponent in allHoverSounds)
            {
                if (hoverSoundComponent.audioSourceClick != null && hoverSoundComponent != this)
                {
                    audioSourceClick = hoverSoundComponent.audioSourceClick;
                    return;
                }
            }

            if (audioSourceHover != null)
            {

                audioSourceClick = audioSourceHover;
            }
            else
            {

                GameObject audioSourceObject = new GameObject("UI AudioSource Click");
                audioSourceObject.transform.SetParent(transform);
                audioSourceClick = audioSourceObject.AddComponent<AudioSource>();
                audioSourceClick.playOnAwake = false;
                audioSourceClick.loop = false;
                audioSourceClick.ignoreListenerPause = true;

                if (audioMixerGroup != null)
                {
                    audioSourceClick.outputAudioMixerGroup = audioMixerGroup;
                }
            }
        }
        else
        {

            audioSourceClick.ignoreListenerPause = true;
            
            if (audioMixerGroup != null)
            {
                audioSourceClick.outputAudioMixerGroup = audioMixerGroup;
            }
        }
    }
    
    /// <summary>
    /// Вызывается при наведении мыши на элемент
    /// </summary>
    public void OnPointerEnter(PointerEventData eventData)
    {
        PlayHoverSound();
    }
    
    /// <summary>
    /// Вызывается при клике на элемент
    /// </summary>
    public void OnPointerClick(PointerEventData eventData)
    {
        PlayClickSound();
    }
    
    /// <summary>
    /// Воспроизводит звук при наведении
    /// </summary>
    private void PlayHoverSound()
    {

        if (hoverSound == null)
            return;

        if (!gameObject.activeInHierarchy)
            return;

        if (Time.unscaledTime - lastPlayTime < cooldown)
            return;

        if (audioSourceHover == null)
        {
            SetupAudioSource();
        }

        if (audioSourceHover == null)
            return;

        audioSourceHover.PlayOneShot(hoverSound);
        lastPlayTime = Time.unscaledTime;
    }

    /// <summary>
    /// Воспроизводит звук при клике
    /// </summary>
    private void PlayClickSound()
    {

        if (clickSound == null)
            return;

        if (!gameObject.activeInHierarchy)
            return;

        if (Time.unscaledTime - lastPlayTime < cooldown)
            return;

        if (audioSourceClick == null)
        {
            SetupClickAudioSource();
        }

        if (audioSourceClick == null)
            return;

        audioSourceClick.PlayOneShot(clickSound);
        lastPlayTime = Time.unscaledTime;
    }
    
    /// <summary>
    /// Воспроизведение звука клика программно (можно вызвать из других скриптов)
    /// </summary>
    public void PlayClick()
    {
        PlayClickSound();
    }

    /// <summary>
    /// Воспроизведение звука программно (можно вызвать из других скриптов)
    /// </summary>
    public void PlaySound()
    {
        PlayHoverSound();
    }
}

