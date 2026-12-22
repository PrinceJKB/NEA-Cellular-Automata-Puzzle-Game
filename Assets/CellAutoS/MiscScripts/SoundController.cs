using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SoundController : MonoBehaviour
{
    public static SoundController Instance;

    [SerializeField] private AudioSource m_LiquidAudioSource;
    [SerializeField] private AudioSource m_PowderAudioSource;

    [SerializeField] private AudioClip WaterDroplet1;

    [SerializeField] private AudioClip Sand1;


    private List<AudioClip> m_LiquidAudioList = new List<AudioClip>();
    private List<AudioClip> m_PowderAudioList = new List<AudioClip>();

    private List<AudioClip> liquidQueuedSounds = new List<AudioClip>();
    private List<AudioClip> powderQueuedSounds = new List<AudioClip>();

    private float originalLiquidVolume;
    private float originalPowderVolume;

    private void Awake()
    {
        // By assigning this instance of the class as soon as
        // it is created, external scripts can access non-static
        // properties of this class using SoundController.Instance.
        Instance = this;
        m_LiquidAudioList.Add(WaterDroplet1);
        m_PowderAudioList.Add(Sand1);

        InvokeRepeating(nameof(PlayQueuedSounds), 1, 0.05f);
    }
    private void Start()
    {
        originalLiquidVolume = m_LiquidAudioSource.volume;
        if (m_PowderAudioSource != null)
        {
            originalPowderVolume = m_PowderAudioSource.volume;
        }
    }
    private void PlayQueuedSounds()
    {
        PlayQueuedPowderSounds();
        PlayQueuedWaterSounds();
    }

    private void PlayQueuedWaterSounds()
    {
        if (liquidQueuedSounds.Count == 0) return;

        m_LiquidAudioSource.volume = originalLiquidVolume * (MainMenuController.Instance.GetSoundFXVolume() / 10f);

        m_LiquidAudioSource.pitch = Random.Range(0.2f, 0.52f);
        m_LiquidAudioSource.PlayOneShot(liquidQueuedSounds[0]);
        liquidQueuedSounds.Remove(liquidQueuedSounds[0]);
    }
    private void PlayQueuedPowderSounds()
    {
        if (powderQueuedSounds.Count == 0) return;

        m_PowderAudioSource.volume = originalPowderVolume * (MainMenuController.Instance.GetSoundFXVolume() / 10f);

        m_PowderAudioSource.pitch = Random.Range(0.94f, 1f);
        m_PowderAudioSource.PlayOneShot(powderQueuedSounds[0]);
        powderQueuedSounds.Remove(powderQueuedSounds[0]);
    }

    public void TryPlayWaterDroplet()
    {
        if (Random.value < Random.Range(0.5f, 0.9f)) return;
        if (liquidQueuedSounds.Count >= Random.Range(1, 4)) return; 
        liquidQueuedSounds.Add(m_LiquidAudioList[Random.Range(0, m_LiquidAudioList.Count)]);
    }
    public void TryPlayPowderSound()
    {
        if (Random.value < Random.Range(0f, 0.2f)) return;
        if (powderQueuedSounds.Count >= Random.Range(1, 2)) return;
        powderQueuedSounds.Add(m_PowderAudioList[Random.Range(0, m_PowderAudioList.Count)]);
    }
}
