using System.Collections;
using UnityEngine;
using System;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

public class MainMenuController : MonoBehaviour
{
    public static MainMenuController Instance { get; private set; }

    [SerializeField] private GameObject ContinueGameButton;

    [SerializeField] private GameObject NewGameValidationParent;
    [SerializeField] private GameObject UIParent;
    [SerializeField] private GameObject BlackBackgroud;
    [SerializeField] private GameObject OptionsParent;
    [SerializeField] private GameObject CollectionParent;
    [SerializeField] private GameObject LevelEditorValidation;

    [SerializeField] private Sprite VolumeFullSprite;
    [SerializeField] private Sprite VolumeEmptySprite;
    [SerializeField] private Image[] MusicVolumeButtons;
    [SerializeField] private Image[] SoundFXVolumeButtons;

    [SerializeField] private AudioSource ClickSound;
    [SerializeField] private AudioSource NewGameClickSound;
    [SerializeField] private AudioSource AmbienceSound;
    [SerializeField] private AudioSource WaterAudioSource;
    [SerializeField] private InputField SkipToLevelInput;

    // This is the time all animation take to complete.
    private float animationWaitTime = 0.5f;

    private float musicVolume = 10f;
    private float soundFXVolume = 10f;

    private float originalClickSoundolume;
    private float originalNewGameClickSoundVolume;
    private float originalAmbienceSoundVolume;

    // These are global flags that can be accessed by any 
    // script, not requiring instantiation of this class.
    public static bool currentlyAnimating = false;
    public static bool anyMenuCurrentlyActive = false;


    // This method is called before the first frame of
    // Update() and before all Start() methods.
    private void Awake()
    {
        // By assigning this instance of the class as soon as
        // it is created, external scripts can access non-static
        // properties of this class using MainMenuController.Instance.
        Instance = this;
    }
    private void Start()
    {
        originalClickSoundolume = ClickSound.volume;
        originalNewGameClickSoundVolume = NewGameClickSound.volume;
        originalAmbienceSoundVolume = AmbienceSound.volume;
        EnsureSkipLevelUI();

        int currentLevel = PlayerPrefs.GetInt("CurrentLevel", 1);
        int maxLevel = GetHighestAvailableLevel();
        // This script is also used by the in-game escape menu, which has no continue button.
        if (ContinueGameButton != null && (currentLevel <= 1 || currentLevel > maxLevel))
        {
            ContinueGameButton.GetComponent<Button>().enabled = false;
            Color32 color = ContinueGameButton.GetComponent<Text>().color;
            ContinueGameButton.GetComponent<Text>().color = new Color32(color.r, color.g, color.b, 100);
        }
        ClickSound.volume = originalClickSoundolume * (soundFXVolume / 10f);
        NewGameClickSound.volume = originalNewGameClickSoundVolume * (musicVolume / 10f);
        AmbienceSound.volume = originalAmbienceSoundVolume * (musicVolume / 10f);
    }

    // These functions are all refereced by the Unity inspector when the user
    // clicks the buttons on the main menu.
    public void PressContinueGameButton()
    {
        if (currentlyAnimating)
        {
            return;
        }
        int maxLevel = GetHighestAvailableLevel();
        int currentLevel = Mathf.Clamp(PlayerPrefs.GetInt("CurrentLevel", 1), 1, maxLevel);
        PlayerPrefs.SetInt("CurrentLevel", currentLevel);
        PlayerPrefs.SetString("GameMode", "Game");

        NewGameClickSound.Play();
        StartCoroutine(BeginFadingUIParentDown(false, false, false, false));
        StartCoroutine(BeginFadingBlackbackgroundAlphaUp(255, false, 3.5f, true));
    }
    public void PressNewGameButton()
    {
        if (currentlyAnimating)
        {
            return;
        }
        SpawnNewGameValidation();
    }
    public void PressLevelEditorButton()
    {
        if (currentlyAnimating)
        {
            return;
        }
        StartCoroutine(BeginFadingUIParentDown(false, false, false, true));
        StartCoroutine(BeginFadingBlackbackgroundAlphaUp());
    }
    public void PressNoForLevelEditorValidation()
    {
        ClickSound.pitch = 0.8f;
        ClickSound.Play();
        StartCoroutine(BeginFadingBlackbackgroundAlphaDown());
        StartCoroutine(BeginFadingLevelEditorValidationBoxDown());
    }
    public void PressYesForLevelEditorValidation()
    {
        PlayerPrefs.SetString("GameMode", "LevelEditor");

        NewGameClickSound.Play();
        StartCoroutine(BeginFadingBlackbackgroundAlphaUp(255, false, 3.5f, true));
        StartCoroutine(BeginFadingLevelEditorValidationBoxDown(false));
    }
    public void PressViewCollectionButton()
    {
        if (currentlyAnimating)
        {
            return;
        }
        StartCoroutine(BeginFadingUIParentDown(false, false, true));
        StartCoroutine(BeginFadingBlackbackgroundAlphaUp());
        ParticleCollectionController.Instance.SetUnlockImages();
    }
    public void PressBackFromCollectionButton()
    {
        ClickSound.pitch = 0.8f;
        ClickSound.Play();
        StartCoroutine(BeginFadingBlackbackgroundAlphaDown());
        StartCoroutine(BeginFadingCollectionBoxDown());
    }
    public void PressOptionsButton()
    {
        if (currentlyAnimating)
        {
            return;
        }
        StartCoroutine(BeginFadingUIParentDown(false, true));
        StartCoroutine(BeginFadingBlackbackgroundAlphaUp());
    }
    public void PressBackFromOptionsButton()
    {
        ClickSound.pitch = 0.8f;
        ClickSound.Play();
        StartCoroutine(BeginFadingBlackbackgroundAlphaDown());
        StartCoroutine(BeginFadingOptionsBoxDown());
    }
    public void PressExitButton()
    {
        if (currentlyAnimating)
        {
            return;
        }
        NewGameClickSound.Play();
        UIParent.GetComponent<CanvasGroup>().interactable = false;
        StartCoroutine(BeginFadingUIParentDown(false));
        StartCoroutine(BeginFadingBlackbackgroundAlphaUp(255, true, 2.5f));
    }
    public void PressYesForNewGameValidation()
    {
        PlayerPrefs.SetInt("CurrentLevel", 1);
        PlayerPrefs.SetString("GameMode", "Game");
        PlayerPrefs.Save();
        Debug.Log($"Playerprefs, current level: {PlayerPrefs.GetInt("CurrentLevel")}");

        NewGameClickSound.Play();
        StartCoroutine(BeginFadingValidationBoxDown(false));
        StartCoroutine(BeginFadingBlackbackgroundAlphaUp(255, false, 3.5f, true));
    }
    public void PressNoForNewGameValidation()
    {
        ClickSound.pitch = 0.8f;
        ClickSound.Play();
        StartCoroutine(BeginFadingBlackbackgroundAlphaDown());
        StartCoroutine(BeginFadingValidationBoxDown());
    }
    public void PressSkipToLevelButton()
    {
        if (currentlyAnimating)
        {
            return;
        }
        int requestedLevel = PlayerPrefs.GetInt("CurrentLevel", 1);
        if (SkipToLevelInput != null && !string.IsNullOrWhiteSpace(SkipToLevelInput.text))
        {
            if (!int.TryParse(SkipToLevelInput.text, out requestedLevel))
            {
                requestedLevel = 1;
            }
        }
        SkipToLevel(requestedLevel);
    }
    public void PressSkipToSpecificLevel(int level)
    {
        if (currentlyAnimating)
        {
            return;
        }
        SkipToLevel(level);
    }
    public void ChangeMusicVolumeSlider(int volume)
    {
        musicVolume = volume;
        for (int i = 0; i < MusicVolumeButtons.Length; i++)
        {
            if (i + 1 <= volume)
            {
                MusicVolumeButtons[i].sprite = VolumeFullSprite;
            }
            else
            {
                MusicVolumeButtons[i].sprite = VolumeEmptySprite;
            }
        }

        ClickSound.volume = originalClickSoundolume * (soundFXVolume / 10f);
        NewGameClickSound.volume = originalNewGameClickSoundVolume * (musicVolume / 10f);
        AmbienceSound.volume = originalAmbienceSoundVolume * (musicVolume / 10f);
    }
    public void ChangeSoundFXVolumeSlider(int volume)
    {
        soundFXVolume = volume;
        for (int i = 0; i < SoundFXVolumeButtons.Length; i++)
        {
            if (i + 1 <= volume)
            {
                SoundFXVolumeButtons[i].sprite = VolumeFullSprite;
            }
            else
            {
                SoundFXVolumeButtons[i].sprite = VolumeEmptySprite;
            }
        }

        ClickSound.volume = originalClickSoundolume * (soundFXVolume / 10f);
        NewGameClickSound.volume = originalNewGameClickSoundVolume * (musicVolume / 10f);
        AmbienceSound.volume = originalAmbienceSoundVolume * (musicVolume / 10f);
    }

    private void SpawnNewGameValidation()
    {
        StartCoroutine(BeginFadingUIParentDown());
        StartCoroutine(BeginFadingBlackbackgroundAlphaUp());
    }

    // All of these IEnumerator type functions are used to animate the main menu.
    // These two are refereced in other scripts and must be public.
    public IEnumerator BeginFadingUIParentUp()
    {
        UIParent.SetActive(true);
        float elapsedtime = 0;
        float waitTime = animationWaitTime;
        currentlyAnimating = true;

        while (elapsedtime < waitTime)
        {
            UIParent.GetComponent<CanvasGroup>().alpha = Mathf.Lerp(UIParent.GetComponent<CanvasGroup>().alpha, 1, (elapsedtime / waitTime));
            UIParent.transform.localScale = Vector3.Lerp(UIParent.transform.localScale,
                                                new Vector3(1, 1, 1), (elapsedtime / waitTime));
            elapsedtime += Time.deltaTime;

            yield return null;
        }
        currentlyAnimating = false;
        anyMenuCurrentlyActive = false;

        UIParent.GetComponent<CanvasGroup>().alpha = 1;
        UIParent.GetComponent<CanvasGroup>().interactable = true;
        UIParent.transform.localScale = Vector3.one;
        yield return null;
    }
    public IEnumerator BeginFadingUIParentDown(bool loadValidationBox = true, bool optionsBox = false, bool collectionBox = false, bool levelEditor = false)
    {
        ClickSound.pitch = 1.2f;
        ClickSound.Play();
        float elapsedtime = 0;
        float waitTime = animationWaitTime;
        currentlyAnimating = true;

        while (elapsedtime < waitTime / 2)
        {
            UIParent.GetComponent<CanvasGroup>().alpha = Mathf.Lerp(UIParent.GetComponent<CanvasGroup>().alpha, 0, (elapsedtime / waitTime));
            UIParent.transform.localScale = Vector3.Lerp(UIParent.transform.localScale,
                                    new Vector3(0, 0, 0), (elapsedtime / waitTime));
            elapsedtime += Time.deltaTime;

            yield return null;
        }
        currentlyAnimating = false;

        UIParent.GetComponent<CanvasGroup>().alpha = 0;
        UIParent.transform.localScale = Vector3.zero;
        UIParent.SetActive(false);
        if (loadValidationBox)
        {
            StartCoroutine(BeginFadingValidationBoxUp());
            anyMenuCurrentlyActive = true;
        }
        if (optionsBox)
        {
            StartCoroutine(BeginFadingOptionsBoxUp());
            anyMenuCurrentlyActive = true;
        }
        if (collectionBox)
        {
            StartCoroutine(BeginFadingCollectionBoxUp());
            anyMenuCurrentlyActive = true;
        }
        if (levelEditor)
        {
            StartCoroutine(BeginFadingLevelEditorValidationBoxUp());
            anyMenuCurrentlyActive = true;
        }
        yield return null;
    }

    private IEnumerator BeginFadingBlackbackgroundAlphaUp(int alpha = 60, bool exitGame = false, float animationTime = 0.5f, bool loadGame = false)
    {
        float elapsedtime = 0;
        float waitTime = animationTime;

        if (loadGame)
        {
            StartCoroutine(BeginFadingAllVolumeDown());
        }
        while (elapsedtime < waitTime)
        {
            BlackBackgroud.GetComponent<Image>().color = new Color32((byte)BlackBackgroud.GetComponent<Image>().color.r,
                                                                     (byte)BlackBackgroud.GetComponent<Image>().color.g,
                                                                     (byte)BlackBackgroud.GetComponent<Image>().color.b,
                                                                     (byte)Mathf.Lerp(BlackBackgroud.GetComponent<Image>().color.a, alpha, (elapsedtime / waitTime)));
            elapsedtime += Time.deltaTime;

            yield return null;
        }

        BlackBackgroud.GetComponent<Image>().color = new Color32((byte)BlackBackgroud.GetComponent<Image>().color.r,
                                                                 (byte)BlackBackgroud.GetComponent<Image>().color.g,
                                                                 (byte)BlackBackgroud.GetComponent<Image>().color.b,
                                                                 (byte)alpha);

        if (exitGame)
        {
            Debug.Log("ExitedGame");
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.ExitPlaymode();
#endif
        }
        if (loadGame)
        {
            currentlyAnimating = false;
            anyMenuCurrentlyActive = false;
            CellSpace.Instance.ResetLists();
            SceneManager.LoadSceneAsync(1);
        }
        yield return null;
    }
    private IEnumerator BeginFadingBlackbackgroundAlphaDown()
    {
        float elapsedtime = 0;
        float waitTime = animationWaitTime;

        while (elapsedtime < waitTime)
        {
            BlackBackgroud.GetComponent<Image>().color = new Color32((byte)BlackBackgroud.GetComponent<Image>().color.r,
                                                                    (byte)BlackBackgroud.GetComponent<Image>().color.g,
                                                                    (byte)BlackBackgroud.GetComponent<Image>().color.b,
                                                                    (byte)Mathf.Lerp(BlackBackgroud.GetComponent<Image>().color.a, (byte)0, (elapsedtime / waitTime)));
            elapsedtime += Time.deltaTime;

            yield return null;
        }

        BlackBackgroud.GetComponent<Image>().color = new Color32((byte)BlackBackgroud.GetComponent<Image>().color.r,
                                                                 (byte)BlackBackgroud.GetComponent<Image>().color.g,
                                                                 (byte)BlackBackgroud.GetComponent<Image>().color.b,
                                                                 (byte)0);
        yield return null;
    }
    private IEnumerator BeginFadingValidationBoxUp()
    {
        NewGameValidationParent.SetActive(true);
        float elapsedtime = 0;
        float waitTime = animationWaitTime;
        currentlyAnimating = true;

        while (elapsedtime < waitTime)
        {
            NewGameValidationParent.GetComponent<CanvasGroup>().alpha = Mathf.Lerp(NewGameValidationParent.GetComponent<CanvasGroup>().alpha, 1, (elapsedtime / waitTime));
            NewGameValidationParent.transform.localScale = Vector3.Lerp(NewGameValidationParent.transform.localScale,
                                                            new Vector3(1, 1, 1), (elapsedtime / waitTime));
            elapsedtime += Time.deltaTime;

            yield return null;
        }
        currentlyAnimating = false;

        NewGameValidationParent.GetComponent<CanvasGroup>().alpha = 1;
        NewGameValidationParent.transform.localScale = Vector3.one;
        NewGameValidationParent.GetComponent<CanvasGroup>().interactable = true;
        yield return null;
    }
    private IEnumerator BeginFadingValidationBoxDown(bool loadUIParent = true)
    {
        float elapsedtime = 0;
        float waitTime = animationWaitTime;
        currentlyAnimating = true;

        while (elapsedtime < waitTime / 2)
        {
            NewGameValidationParent.GetComponent<CanvasGroup>().alpha = Mathf.Lerp(NewGameValidationParent.GetComponent<CanvasGroup>().alpha, 0, (elapsedtime / waitTime));
            NewGameValidationParent.transform.localScale = Vector3.Lerp(NewGameValidationParent.transform.localScale,
                                                new Vector3(0, 0, 0), (elapsedtime / waitTime));
            elapsedtime += Time.deltaTime;

            yield return null;
        }
        currentlyAnimating = false;

        NewGameValidationParent.GetComponent<CanvasGroup>().alpha = 0;
        NewGameValidationParent.GetComponent<CanvasGroup>().interactable = false;
        NewGameValidationParent.transform.localScale = Vector3.zero;
        NewGameValidationParent.SetActive(false);
        if (loadUIParent)
        {
            StartCoroutine(BeginFadingUIParentUp());
        }
        yield return null;
    }
    private IEnumerator BeginFadingLevelEditorValidationBoxUp()
    {
        LevelEditorValidation.SetActive(true);
        float elapsedtime = 0;
        float waitTime = animationWaitTime;
        currentlyAnimating = true;

        while (elapsedtime < waitTime)
        {
            LevelEditorValidation.GetComponent<CanvasGroup>().alpha = Mathf.Lerp(LevelEditorValidation.GetComponent<CanvasGroup>().alpha, 1, (elapsedtime / waitTime));
            LevelEditorValidation.transform.localScale = Vector3.Lerp(LevelEditorValidation.transform.localScale,
                                                            new Vector3(1, 1, 1), (elapsedtime / waitTime));
            elapsedtime += Time.deltaTime;

            yield return null;
        }
        currentlyAnimating = false;

        LevelEditorValidation.GetComponent<CanvasGroup>().alpha = 1;
        LevelEditorValidation.transform.localScale = Vector3.one;
        LevelEditorValidation.GetComponent<CanvasGroup>().interactable = true;
        yield return null;
    }
    private IEnumerator BeginFadingLevelEditorValidationBoxDown(bool loadUIParent = true)
    {
        float elapsedtime = 0;
        float waitTime = animationWaitTime;
        currentlyAnimating = true;

        while (elapsedtime < waitTime / 2)
        {
            LevelEditorValidation.GetComponent<CanvasGroup>().alpha = Mathf.Lerp(LevelEditorValidation.GetComponent<CanvasGroup>().alpha, 0, (elapsedtime / waitTime));
            LevelEditorValidation.transform.localScale = Vector3.Lerp(LevelEditorValidation.transform.localScale,
                                                new Vector3(0, 0, 0), (elapsedtime / waitTime));
            elapsedtime += Time.deltaTime;

            yield return null;
        }
        currentlyAnimating = false;

        LevelEditorValidation.GetComponent<CanvasGroup>().alpha = 0;
        LevelEditorValidation.GetComponent<CanvasGroup>().interactable = false;
        LevelEditorValidation.transform.localScale = Vector3.zero;
        LevelEditorValidation.SetActive(false);
        if (loadUIParent)
        {
            StartCoroutine(BeginFadingUIParentUp());
        }
        yield return null;
    }
    private IEnumerator BeginFadingOptionsBoxUp()
    {
        OptionsParent.SetActive(true);
        float elapsedtime = 0;
        float waitTime = animationWaitTime;
        currentlyAnimating = true;

        while (elapsedtime < waitTime)
        {
            OptionsParent.GetComponent<CanvasGroup>().alpha = Mathf.Lerp(OptionsParent.GetComponent<CanvasGroup>().alpha, 1, (elapsedtime / waitTime));
            OptionsParent.transform.localScale = Vector3.Lerp(OptionsParent.transform.localScale,
                                                            new Vector3(1, 1, 1), (elapsedtime / waitTime));
            elapsedtime += Time.deltaTime;

            yield return null;
        }
        currentlyAnimating = false;

        OptionsParent.GetComponent<CanvasGroup>().alpha = 1;
        OptionsParent.transform.localScale = Vector3.one;
        OptionsParent.GetComponent<CanvasGroup>().interactable = true;
        yield return null;
    }
    private IEnumerator BeginFadingOptionsBoxDown()
    {
        float elapsedtime = 0;
        float waitTime = animationWaitTime;
        currentlyAnimating = true;

        while (elapsedtime < waitTime / 2)
        {
            OptionsParent.GetComponent<CanvasGroup>().alpha = Mathf.Lerp(OptionsParent.GetComponent<CanvasGroup>().alpha, 0, (elapsedtime / waitTime));
            OptionsParent.transform.localScale = Vector3.Lerp(OptionsParent.transform.localScale,
                                                new Vector3(0, 0, 0), (elapsedtime / waitTime));
            elapsedtime += Time.deltaTime;

            yield return null;
        }
        currentlyAnimating = false;

        OptionsParent.GetComponent<CanvasGroup>().alpha = 0;
        OptionsParent.GetComponent<CanvasGroup>().interactable = false;
        OptionsParent.transform.localScale = Vector3.zero;
        OptionsParent.SetActive(false);
        StartCoroutine(BeginFadingUIParentUp());
        yield return null;
    }
    private IEnumerator BeginFadingCollectionBoxUp()
    {
        CollectionParent.SetActive(true);
        float elapsedtime = 0;
        float waitTime = animationWaitTime;
        currentlyAnimating = true;

        while (elapsedtime < waitTime)
        {
            CollectionParent.GetComponent<CanvasGroup>().alpha = Mathf.Lerp(CollectionParent.GetComponent<CanvasGroup>().alpha, 1, (elapsedtime / waitTime));
            CollectionParent.transform.localScale = Vector3.Lerp(CollectionParent.transform.localScale,
                                                            new Vector3(1, 1, 1), (elapsedtime / waitTime));
            elapsedtime += Time.deltaTime;

            yield return null;
        }
        currentlyAnimating = false;

        CollectionParent.GetComponent<CanvasGroup>().alpha = 1;
        CollectionParent.transform.localScale = Vector3.one;
        CollectionParent.GetComponent<CanvasGroup>().interactable = true;
        yield return null;
    }
    private IEnumerator BeginFadingCollectionBoxDown()
    {
        float elapsedtime = 0;
        float waitTime = animationWaitTime;
        currentlyAnimating = true;

        while (elapsedtime < waitTime / 2)
        {
            CollectionParent.GetComponent<CanvasGroup>().alpha = Mathf.Lerp(CollectionParent.GetComponent<CanvasGroup>().alpha, 0, (elapsedtime / waitTime));
            CollectionParent.transform.localScale = Vector3.Lerp(CollectionParent.transform.localScale,
                                                new Vector3(0, 0, 0), (elapsedtime / waitTime));
            elapsedtime += Time.deltaTime;

            yield return null;
        }

        currentlyAnimating = false;
        CollectionParent.GetComponent<CanvasGroup>().alpha = 0;
        CollectionParent.GetComponent<CanvasGroup>().interactable = false;
        CollectionParent.transform.localScale = Vector3.zero;
        CollectionParent.SetActive(false);
        StartCoroutine(BeginFadingUIParentUp());
        yield return null;
    }
    private IEnumerator BeginFadingAllVolumeDown()
    {
        float elapsedtime = 0;
        float waitTime = 2f;

        while (elapsedtime < waitTime)
        {
            musicVolume = Mathf.Lerp(musicVolume, 0, Time.deltaTime);
            soundFXVolume = Mathf.Lerp(soundFXVolume, 0, Time.deltaTime);
            AmbienceSound.volume = Mathf.Lerp(AmbienceSound.volume, 0, Time.deltaTime);
            WaterAudioSource.volume = Mathf.Lerp(WaterAudioSource.volume, 0, Time.deltaTime);
            elapsedtime += Time.deltaTime;

            yield return null;
        }

        AmbienceSound.volume = 0;
        WaterAudioSource.volume = 0;
        soundFXVolume = 0;
        musicVolume = 0;

        yield return null;
    }

    public float GetSoundFXVolume()
    {
        return soundFXVolume;
    }

    private void SkipToLevel(int level)
    {
        int maxLevel = GetHighestAvailableLevel();
        int clampedLevel = Mathf.Clamp(level, 1, maxLevel);
        PlayerPrefs.SetInt("CurrentLevel", clampedLevel);
        PlayerPrefs.SetString("GameMode", "Game");
        PlayerPrefs.Save();
        Debug.Log($"Skipping to level: {clampedLevel} (max available: {maxLevel})");

        NewGameClickSound.Play();
        StartCoroutine(BeginFadingUIParentDown(false, false, false, false));
        StartCoroutine(BeginFadingBlackbackgroundAlphaUp(255, false, 3.5f, true));
    }
    private int GetHighestAvailableLevel()
    {
        string levelsDirectory = Path.Combine(Application.streamingAssetsPath, "NEA Levels");
        if (!Directory.Exists(levelsDirectory))
        {
            return 1;
        }

        string[] levelFiles = Directory.GetFiles(levelsDirectory, "Level*.txt");
        int highestLevel = 1;
        for (int i = 0; i < levelFiles.Length; i++)
        {
            string fileName = Path.GetFileNameWithoutExtension(levelFiles[i]);
            Match match = Regex.Match(fileName, @"^Level(\d+)$", RegexOptions.IgnoreCase);
            if (!match.Success) continue;
            if (!int.TryParse(match.Groups[1].Value, out int parsedLevel)) continue;
            if (parsedLevel > highestLevel)
            {
                highestLevel = parsedLevel;
            }
        }
        return highestLevel;
    }

    private void EnsureSkipLevelUI()
    {
        if (UIParent == null || SkipToLevelInput != null) return;

        Font font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        if (font == null) return;

        GameObject panel = new GameObject("SkipLevelPanel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(UIParent.transform, false);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(1f, 0f);
        panelRect.anchorMax = new Vector2(1f, 0f);
        panelRect.pivot = new Vector2(1f, 0f);
        panelRect.anchoredPosition = new Vector2(-18f, 18f);
        panelRect.sizeDelta = new Vector2(230f, 60f);
        Image panelImage = panel.GetComponent<Image>();
        panelImage.color = new Color32(20, 20, 20, 200);

        GameObject labelObj = new GameObject("Label", typeof(RectTransform), typeof(Text));
        labelObj.transform.SetParent(panel.transform, false);
        RectTransform labelRect = labelObj.GetComponent<RectTransform>();
        labelRect.anchorMin = new Vector2(0f, 1f);
        labelRect.anchorMax = new Vector2(1f, 1f);
        labelRect.pivot = new Vector2(0.5f, 1f);
        labelRect.anchoredPosition = new Vector2(0f, -6f);
        labelRect.sizeDelta = new Vector2(-10f, 20f);
        Text label = labelObj.GetComponent<Text>();
        label.font = font;
        label.fontSize = 12;
        label.alignment = TextAnchor.MiddleLeft;
        label.color = Color.white;
        label.text = "Skip To Level";

        GameObject inputObj = new GameObject("SkipLevelInput", typeof(RectTransform), typeof(Image), typeof(InputField));
        inputObj.transform.SetParent(panel.transform, false);
        RectTransform inputRect = inputObj.GetComponent<RectTransform>();
        inputRect.anchorMin = new Vector2(0f, 0f);
        inputRect.anchorMax = new Vector2(0f, 0f);
        inputRect.pivot = new Vector2(0f, 0f);
        inputRect.anchoredPosition = new Vector2(8f, 8f);
        inputRect.sizeDelta = new Vector2(90f, 26f);
        Image inputBg = inputObj.GetComponent<Image>();
        inputBg.color = new Color32(245, 245, 245, 255);
        InputField inputField = inputObj.GetComponent<InputField>();
        inputField.contentType = InputField.ContentType.IntegerNumber;

        GameObject textObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
        textObj.transform.SetParent(inputObj.transform, false);
        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(8f, 2f);
        textRect.offsetMax = new Vector2(-8f, -2f);
        Text inputText = textObj.GetComponent<Text>();
        inputText.font = font;
        inputText.fontSize = 14;
        inputText.alignment = TextAnchor.MiddleLeft;
        inputText.color = Color.black;
        inputText.supportRichText = false;
        inputField.textComponent = inputText;
        inputField.text = PlayerPrefs.GetInt("CurrentLevel", 1).ToString();

        GameObject placeholderObj = new GameObject("Placeholder", typeof(RectTransform), typeof(Text));
        placeholderObj.transform.SetParent(inputObj.transform, false);
        RectTransform placeholderRect = placeholderObj.GetComponent<RectTransform>();
        placeholderRect.anchorMin = Vector2.zero;
        placeholderRect.anchorMax = Vector2.one;
        placeholderRect.offsetMin = new Vector2(8f, 2f);
        placeholderRect.offsetMax = new Vector2(-8f, -2f);
        Text placeholderText = placeholderObj.GetComponent<Text>();
        placeholderText.font = font;
        placeholderText.fontSize = 14;
        placeholderText.alignment = TextAnchor.MiddleLeft;
        placeholderText.color = new Color32(120, 120, 120, 255);
        placeholderText.text = "Level";
        placeholderText.supportRichText = false;
        inputField.placeholder = placeholderText;

        GameObject buttonObj = new GameObject("SkipButton", typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObj.transform.SetParent(panel.transform, false);
        RectTransform buttonRect = buttonObj.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0f, 0f);
        buttonRect.anchorMax = new Vector2(0f, 0f);
        buttonRect.pivot = new Vector2(0f, 0f);
        buttonRect.anchoredPosition = new Vector2(106f, 8f);
        buttonRect.sizeDelta = new Vector2(70f, 26f);
        Image buttonImage = buttonObj.GetComponent<Image>();
        buttonImage.color = new Color32(75, 120, 75, 255);
        Button button = buttonObj.GetComponent<Button>();
        button.onClick.AddListener(PressSkipToLevelButton);

        GameObject buttonTextObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
        buttonTextObj.transform.SetParent(buttonObj.transform, false);
        RectTransform buttonTextRect = buttonTextObj.GetComponent<RectTransform>();
        buttonTextRect.anchorMin = Vector2.zero;
        buttonTextRect.anchorMax = Vector2.one;
        buttonTextRect.offsetMin = Vector2.zero;
        buttonTextRect.offsetMax = Vector2.zero;
        Text buttonText = buttonTextObj.GetComponent<Text>();
        buttonText.font = font;
        buttonText.fontSize = 12;
        buttonText.alignment = TextAnchor.MiddleCenter;
        buttonText.color = Color.white;
        buttonText.text = "Skip";

        SkipToLevelInput = inputField;
    }
}
