using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine.UI;
using UnityEngine;

public class CellularAutomaton : MonoBehaviour
{
    public static CellularAutomaton Instance;

    // Every 'Gravity' pixels a particle moves,
    // it will decrease its y velocity by -1
    public const int Gravity = 24;


    [SerializeField] private GameObject PixelPrefab;
    [SerializeField] private GameObject NoDrawZonePrefab;
    [SerializeField] private GameObject PreviewPixelPrefab;

    [SerializeField] private Transform GameCanvas;
    [SerializeField] private Transform LevelEditorCanvas;
    [SerializeField] private GameObject EscapeMenuCanvas;

    [SerializeField] private bool LevelEditorMode = false;
    [SerializeField] private bool PlayingGame = false;
    [SerializeField] private bool MenuSimulation = false;
    [SerializeField] private bool TestingScene = false;

    [SerializeField] private Image PauseButton;
    [SerializeField] private Image RestartButton;
    [SerializeField] private Sprite PauseSprite;
    [SerializeField] private Sprite ResumeSprite;
    [SerializeField] private GameObject BlackEscapeMenuDimmer;

    [SerializeField] private Text TutorialText;


    private bool Drawing = false;
    private bool Paused = false;
    private float SpoutDelayTimer = 5;
    private float SpoutDuration = 35;
    private float SpoutElapsedTime = 0;
    private int BrushSize = 1;

    private float DefaultSpoutDelay = 5;
    private float DefaultSpoutDuration = 35;

    private Vector3 PrevMousePos;
    private bool ExecutingSpouts = false;
    private bool SetPreviousMousePosOnce = false;
    private bool InGameMenuOpen = false;
    private List<GameObject> InstantiatedLevelTexts = new List<GameObject>();
    private Vector3 LastCameraPanPosition;
    private float PanSensitivity = 0.2f;
    private GameObject DrawRosterRoot;
    private Text rosterSelectedParticleText;
    private Font rosterUIFont;
    private TMP_FontAsset worldTextFontAsset;

    private class DrawRosterButtonEntry
    {
        public ParticleType ParticleType;
        public Image Image;
    }
    private readonly List<DrawRosterButtonEntry> drawRosterButtons = new List<DrawRosterButtonEntry>();

    CellSpace cellSpace;
    NewWorldGen worldGen;

    private void Awake()
    {
        // By assigning this instance of the class as soon as
        // it is created, external scripts can access non-static
        // properties of this class using CellularAutomaton.Instance.
        Instance = this;
        // We swap which canvas (set of buttons, other UI elements) we use 
        // based on whether or not we are using the level editor or playing
        // the game.
        if (!TestingScene)
        {
            string gameMode = PlayerPrefs.GetString("GameMode");
            if (gameMode == "LevelEditor")
            {
                LevelEditorMode = true;
                PlayingGame = false;
            }
            else
            {
                LevelEditorMode = false;
                PlayingGame = true;
            }
            MenuSimulation = false;
        }
        if (MenuSimulation)
        {
            InitializeMenuSim();
            return;
        }
        if (LevelEditorMode)
        {
            GameCanvas.gameObject.SetActive(false);
            LevelEditorCanvas.gameObject.SetActive(true);
        }
        else
        {
            GameCanvas.gameObject.SetActive(true);
            LevelEditorCanvas.gameObject.SetActive(false);
        }
        int currentLevel = PlayerPrefs.GetInt("CurrentLevel", 0);
        if (currentLevel == 0)
        {
            currentLevel = 1;
        }
        // By assigning this instance of the class as soon as
        // it is created, external scripts can access non-static
        // properties of this class using CellSpace.Instance.
        CellSpace.Instance = new CellSpace(pixelPrefab: PixelPrefab, 
                                           noDrawZonePrefab: NoDrawZonePrefab, previewPixelPrefab: PreviewPixelPrefab,
                                           gameMode: PlayingGame, levelEditorMode: LevelEditorMode, MenuSimulation, currentLevel);
        cellSpace = CellSpace.Instance;
        if (!TestingScene)
        {
            ParticleColors.UnInitializeColors();
        }
        ParticleColors.InitialiseColors();
        rosterUIFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
        if (rosterUIFont == null)
        {
            rosterUIFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        worldGen = NewWorldGen.Instance;
        worldGen.SetCellSpace(); 
        worldTextFontAsset = Resources.Load<TMP_FontAsset>("WorldFont SDF");
        if (worldTextFontAsset == null)
        {
            worldTextFontAsset = TMP_Settings.defaultFontAsset;
        }
        if (!TestingScene)
        {
            worldGen.SetWorldHeight(150);
            worldGen.SetWorldWidth(150);
        }
        if (LevelEditorMode)
        {
            LevelEditor.Instance.SetCellAutoAndCellSpace();
        }

        ResetObjects();

        if (TutorialText != null)
        {
            TutorialText.gameObject.SetActive(false);
        }
    }
    private void Update()
    {
        if (!MenuSimulation && !MainMenuController.currentlyAnimating && !MainMenuController.anyMenuCurrentlyActive)
        {
            if (Input.GetKeyDown(KeyCode.Escape) && InGameMenuOpen)
            {
                ReturnToGameFromEscapeMenu();
                InGameMenuOpen = false;
            }
            else if (Input.GetKeyDown(KeyCode.Escape))
            {
                InGameMenuOpen = true;
                EscapeMenuCanvas.GetComponent<Canvas>().sortingOrder = 1000;
                GameCanvas.GetComponent<Canvas>().sortingOrder = -1000;
                BlackEscapeMenuDimmer.GetComponent<SpriteRenderer>().sortingOrder = 999;
                Paused = true;
                StartCoroutine(MainMenuController.Instance.BeginFadingUIParentUp());
                BlackEscapeMenuDimmer.SetActive(true);
                return;
            }
        }

        if (LevelEditorMode) return;

        if (MenuSimulation)
        {
            if (!ExecutingSpouts)
            {
                SpoutDelayTimer -= Time.deltaTime;
                if (SpoutDelayTimer <= 0)
                {
                    SpoutDelayTimer = 0;
                    ExecutingSpouts = true;
                }
            }
            if (ExecutingSpouts)
            {
                SpoutElapsedTime += Time.deltaTime;
                    //PopupImageController.Instance.DeleteAllPopUps();
                cellSpace.ExecuteSpouts(SpoutElapsedTime);
            }
            return;
        }
        if (InGameMenuOpen) return;
        ControlCameraZoom();
        ControlCameraPan();
        DrawSelectedOnMouseCursor();

        if (Paused) return;

        if (PlayingGame)
        {
            if (!ExecutingSpouts)
            {
                SpoutDelayTimer -= Time.deltaTime;
                if (SpoutDelayTimer <= 0)
                {
                    SpoutDelayTimer = 0;
                    ExecutingSpouts = true;
                }
            }
            if (ExecutingSpouts)
            {
                SpoutElapsedTime += Time.deltaTime;
                if (SpoutDuration < 0 || SpoutElapsedTime <= SpoutDuration)
                {
                    PopupImageController.Instance.DeleteAllPopUps();
                    cellSpace.ExecuteSpouts(SpoutElapsedTime);
                }
            }
            if (cellSpace.AllLevelCriteriaMet())
            {
                ResetObjects();
            }
        }
    }

    // FixedUpdate() is called based on a fixed time, unlike Update() which is called every frame.
    // This means that the physics step will not be called any more or less frequently on a system
    // that performs differently to another 
    private void FixedUpdate()
    {
        if (Paused) return;
        cellSpace.ResetChunks();
        cellSpace.StepAll();
    }
    
    private void InitializeMenuSim()
    {
        CellSpace.Instance = new CellSpace(PixelPrefab, NoDrawZonePrefab, PreviewPixelPrefab, PlayingGame, LevelEditorMode, MenuSimulation);
        cellSpace = CellSpace.Instance;
        ParticleColors.InitialiseColors();

        worldGen = NewWorldGen.Instance;
        worldGen.SetCellSpace();
        
        ResetObjects();
    }
    private void ResetObjects()
    {
        ClearSpawnedLevelTexts();
        if (TutorialText != null)
        {
            TutorialText.gameObject.SetActive(false);
        }

        if (PopupImageController.Instance != null)
        {
            PopupImageController.Instance.DeleteAllPopUps();
        }

        cellSpace.ResetLists();
        cellSpace.ResetChunks();

        worldGen.CreateTestingArea();
        CenterCameraOnCurrentWorld();

        // When we click the reset button while playing the game (not level editor) the delay of the 
        // spouts spawning particles is reset.
        if (!LevelEditorMode)
        {
            SpoutDelayTimer = DefaultSpoutDelay;
            SpoutDuration = DefaultSpoutDuration;
            SpoutElapsedTime = 0;
            ExecutingSpouts = false;
            if (MenuSimulation)
            {
                return;
            }
            RebuildDrawRosterUI();
            if (PopupImageController.Instance != null)
            {
                PopupImageController.Instance.SpawnPopUpsAtBuckets(cellSpace);
            }
            if (BucketRequirementTextUpdate.Instance != null)
            {
                BucketRequirementTextUpdate.Instance.ResetTexts();
            }
        }
    }

    public void SpawnLevelTexts(List<LevelTextData> levelTextDataList)
    {
        ClearSpawnedLevelTexts();
        if (levelTextDataList == null || levelTextDataList.Count == 0) return;

        foreach (LevelTextData levelTextData in levelTextDataList)
        {
            if (levelTextData == null) continue;

            GameObject textObject = new GameObject($"LevelText ({levelTextData.PositionX}, {levelTextData.PositionY})", typeof(RectTransform));
            textObject.transform.position = new Vector3(levelTextData.PositionX, levelTextData.PositionY, 2f);

            TextMeshPro textComponent = textObject.AddComponent<TextMeshPro>();
            textComponent.text = levelTextData.Message;
            textComponent.enableWordWrapping = true;
            textComponent.overflowMode = TextOverflowModes.Truncate;
            textComponent.alignment = TextAlignmentOptions.Center;
            textComponent.fontSize = 48f;
            textComponent.enableAutoSizing = true;
            textComponent.fontSizeMin = 18f;
            textComponent.fontSizeMax = 90f;
            textComponent.color = Color.white;
            textComponent.rectTransform.sizeDelta = new Vector2(levelTextData.Width, levelTextData.Height);
            if (worldTextFontAsset != null)
            {
                textComponent.font = worldTextFontAsset;
            }
            if (TutorialText != null)
            {
                textComponent.color = TutorialText.color;
            }
            textComponent.GetComponent<MeshRenderer>().sortingOrder = 55;
            InstantiatedLevelTexts.Add(textObject);

            if (levelTextData.DurationSeconds > 0f)
            {
                StartCoroutine(FadeAndDestroyLevelText(textComponent, textObject, levelTextData.DurationSeconds));
            }
        }
    }

    private IEnumerator FadeAndDestroyLevelText(TextMeshPro textComponent, GameObject textObject, float delaySeconds)
    {
        yield return new WaitForSeconds(delaySeconds);
        if (textComponent != null)
        {
            float fadeDuration = 0.5f;
            float elapsed = 0f;
            Color startColor = textComponent.color;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / fadeDuration);
                textComponent.color = new Color(startColor.r, startColor.g, startColor.b, Mathf.Lerp(startColor.a, 0f, t));
                yield return null;
            }
        }
        if (textObject != null)
        {
            InstantiatedLevelTexts.Remove(textObject);
            Destroy(textObject);
        }
    }

    private void ClearSpawnedLevelTexts()
    {
        for (int i = 0; i < InstantiatedLevelTexts.Count; i++)
        {
            if (InstantiatedLevelTexts[i] == null) continue;
            Destroy(InstantiatedLevelTexts[i]);
        }
        InstantiatedLevelTexts.Clear();
    }

    public void DrawSelectedOnMouseCursor(bool noDrawZone = false, bool deleting = false)
    {
        if (InGameMenuOpen) return;
        if (PlayingGame && !NewWorldGen.Instance.IsParticleAllowedForDrawing(NewWorldGen.Instance.GetSelectedPixel())) return;
        if (Input.GetMouseButton(0)) Drawing = true;
        else Drawing = false;
        Vector3 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        if (!Drawing)
        {
            PrevMousePos = mousePos; 
            return;
        }

        if (!SetPreviousMousePosOnce)
        {
            PrevMousePos = mousePos;
            SetPreviousMousePosOnce = true;
        }
        int mouseX = Mathf.RoundToInt(mousePos.x);
        int mouseY = Mathf.RoundToInt(mousePos.y);

        // Here we check to see if the current mouse position is not equal to the previous mouse
        // position. If it isn't, we use the IterateBetweenTwoPointsAndDrawSelected() function
        // in CellSpace which draws a line of the currently selected particles between the
        // current and previous mouse positions.
        if (mousePos != PrevMousePos)
        {
            int prevMouseX = Mathf.RoundToInt(PrevMousePos.x);
            int prevMouseY = Mathf.RoundToInt(PrevMousePos.y);
            Particle particle1 = cellSpace.GetParticleAt(mouseX, mouseY);
            Particle particle2 = cellSpace.GetParticleAt(prevMouseX, prevMouseY);
            if (particle1 == null || particle2 == null) return;
            cellSpace.IterateBetweenTwoPointsAndDrawSelected(prevMouseX, prevMouseY, mouseX, mouseY, NewWorldGen.Instance.GetSelectedPixel(), noDrawZone, deleting);
            PrevMousePos = mousePos;
            return;
        }
        
        // If the current and previous mouse positions are in fact equal, we can simply draw
        // the selected particle at the current mouse position.
        Particle particle = cellSpace.GetParticleAt(mouseX, mouseY);
        if (particle != null && (particle is EmptySpace || noDrawZone))
        {
            DrawSelectedParticle(NewWorldGen.Instance.GetSelectedPixel(), mouseX, mouseY, noDrawZone, deleting);
        }
        PrevMousePos = mousePos;
    }
    public void DrawSelectedParticle(ParticleType type, int x, int y, bool noDrawZone = false, bool deleting = false)
    {
        if (PlayingGame)
        {
            // We check to see if the mouse position is within the area of a bucket
            // as we dont want to allow the player to draw inside of one as 
            // to not make the level impossible.
            foreach (Bucket bucket in cellSpace.GetAllBuckets())
            {
                if (bucket.IsInBoundsOfBucket(x, y))
                {
                    return;
                }
            }
        }
        if (cellSpace.IsCoordinateInBoundsOfANoDrawZone(x, y)) return;
        if (BrushSize <= 0)
        {
            if (cellSpace.GetParticleAt(x, y) != null)
            {
                // If the particle at the x and y positions is not empty space, 
                // we delete this particle and continue with the rest of the function
                // so that is replaces any particle you draw over. This is especially 
                // usefull to minimize gaps in your lines caused by a single pixel of 
                // a certain particle.
                if (cellSpace.GetParticleAt(x, y) is not EmptySpace && !noDrawZone)
                {
                    cellSpace.DeleteParticle(x, y);
                }

                // The delete tool not only deletes particles but also no draw zones.
                if (deleting)
                {
                    cellSpace.DeleteParticle(x, y);
                    cellSpace.TryRemoveNoDrawZone(x, y);
                    return;
                }
                if (noDrawZone)
                {
                    cellSpace.AddCoordinateToNoDrawZone(x, y);
                    return;
                }
                cellSpace.SpawnParticleByType(type, x, y);
            }
        }
        else
        {
            // All the same code explanations for the code below can be found in the
            // originating 'if' statement.
            for (int i = -BrushSize; i <= BrushSize; i++)
            {
                for (int j = -BrushSize; j <= BrushSize; j++)
                {
                    if (cellSpace.GetParticleAt(x + i, y + j) != null)
                    {
                        if (cellSpace.GetParticleAt(x + i, y + j) is not EmptySpace && !noDrawZone)
                        {
                            cellSpace.DeleteParticle(x + i, y + j);
                        }
                        if (deleting)
                        {
                            cellSpace.DeleteParticle(x + i, y + j);
                            cellSpace.TryRemoveNoDrawZone(x + i, y + j);
                            continue;
                        }
                        if (noDrawZone)
                        {
                            cellSpace.AddCoordinateToNoDrawZone(x + i, y + j);
                            continue;
                        }
                        cellSpace.SpawnParticleByType(type, x + i, y + j);
                    }
                }
            }
        }
    }

    // This function is called by the pause button
    public void PauseGame()
    {
        Paused = !Paused;
        if (Paused)
        {
            PauseButton.sprite = ResumeSprite;
        }
        else
        {
            PauseButton.sprite = PauseSprite;
        }
    }

    public bool IsPlayingGame()
    {
        return PlayingGame;
    }
    public bool IsLevelEditorMode()
    {
        return LevelEditorMode;
    }
    public bool IsMenuSimulationMode()
    {
        return MenuSimulation;
    }
    public void SetSpoutDelay(float delay)
    {
        DefaultSpoutDelay = delay;
        SpoutDelayTimer = delay;
    }
    public void SetSpoutDuration(float duration)
    {
        DefaultSpoutDuration = duration;
        SpoutDuration = duration;
    }

    public void ReturnToGameFromEscapeMenu()
    {
        GameCanvas.GetComponent<Canvas>().sortingOrder = 1000;
        EscapeMenuCanvas.GetComponent<Canvas>().sortingOrder = -1000;
        Paused = false;
        InGameMenuOpen = false;
        StartCoroutine(MainMenuController.Instance.BeginFadingUIParentDown(false));
        BlackEscapeMenuDimmer.SetActive(false);
    }

    public void CenterCameraOnCurrentWorld()
    {
        if (MenuSimulation || Camera.main == null) return;
        float centerX = NewWorldGen.Instance.GetWidth() * 0.5f;
        float centerY = NewWorldGen.Instance.GetHeight() * 0.5f;
        Camera.main.transform.position = new Vector3(centerX, centerY, Camera.main.transform.position.z);
    }

    public void RebuildDrawRosterUI()
    {
        if (!PlayingGame || LevelEditorMode || MenuSimulation || GameCanvas == null)
        {
            if (DrawRosterRoot != null) Destroy(DrawRosterRoot);
            DrawRosterRoot = null;
            rosterSelectedParticleText = null;
            drawRosterButtons.Clear();
            return;
        }

        if (DrawRosterRoot != null) Destroy(DrawRosterRoot);
        drawRosterButtons.Clear();
        rosterSelectedParticleText = null;

        DrawRosterRoot = new GameObject("DrawRosterUI", typeof(RectTransform));
        DrawRosterRoot.transform.SetParent(GameCanvas, false);
        RectTransform rootRect = DrawRosterRoot.GetComponent<RectTransform>();
        rootRect.anchorMin = new Vector2(0f, 1f);
        rootRect.anchorMax = new Vector2(0f, 1f);
        rootRect.pivot = new Vector2(0f, 1f);
        rootRect.anchoredPosition = new Vector2(14f, -14f);
        rootRect.sizeDelta = new Vector2(270f, 0f);

        Image rootBg = DrawRosterRoot.AddComponent<Image>();
        rootBg.color = new Color32(25, 25, 25, 220);

        VerticalLayoutGroup rootLayout = DrawRosterRoot.AddComponent<VerticalLayoutGroup>();
        rootLayout.padding = new RectOffset(8, 8, 8, 8);
        rootLayout.spacing = 4;
        rootLayout.childControlHeight = true;
        rootLayout.childControlWidth = true;
        rootLayout.childForceExpandHeight = false;
        rootLayout.childForceExpandWidth = true;

        ContentSizeFitter fitter = DrawRosterRoot.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        GameObject titleObj = new GameObject("Title", typeof(RectTransform));
        titleObj.transform.SetParent(DrawRosterRoot.transform, false);
        titleObj.AddComponent<LayoutElement>().preferredHeight = 20f;
        Text titleText = titleObj.AddComponent<Text>();
        titleText.font = rosterUIFont;
        titleText.text = "Draw Particles";
        titleText.fontSize = 12;
        titleText.alignment = TextAnchor.MiddleLeft;
        titleText.color = Color.white;
        titleText.raycastTarget = false;

        GameObject infoObj = new GameObject("Info", typeof(RectTransform));
        infoObj.transform.SetParent(DrawRosterRoot.transform, false);
        infoObj.AddComponent<LayoutElement>().preferredHeight = 18f;
        Text infoText = infoObj.AddComponent<Text>();
        infoText.font = rosterUIFont;
        infoText.text = "LMB draw | RMB pan | Wheel zoom";
        infoText.fontSize = 10;
        infoText.alignment = TextAnchor.MiddleLeft;
        infoText.color = new Color32(165, 165, 165, 255);
        infoText.raycastTarget = false;

        GameObject selectedRow = new GameObject("SelectedRow", typeof(RectTransform));
        selectedRow.transform.SetParent(DrawRosterRoot.transform, false);
        selectedRow.AddComponent<LayoutElement>().preferredHeight = 24f;
        HorizontalLayoutGroup rowLayout = selectedRow.AddComponent<HorizontalLayoutGroup>();
        rowLayout.spacing = 4;
        rowLayout.childControlHeight = true;
        rowLayout.childControlWidth = true;
        rowLayout.childForceExpandHeight = true;
        rowLayout.childForceExpandWidth = false;

        GameObject selectedLabel = new GameObject("SelectedLabel", typeof(RectTransform));
        selectedLabel.transform.SetParent(selectedRow.transform, false);
        selectedLabel.AddComponent<LayoutElement>().preferredWidth = 58f;
        Text selectedLabelText = selectedLabel.AddComponent<Text>();
        selectedLabelText.font = rosterUIFont;
        selectedLabelText.text = "Selected:";
        selectedLabelText.fontSize = 11;
        selectedLabelText.alignment = TextAnchor.MiddleLeft;
        selectedLabelText.color = new Color32(210, 210, 210, 255);
        selectedLabelText.raycastTarget = false;

        GameObject selectedName = new GameObject("SelectedName", typeof(RectTransform));
        selectedName.transform.SetParent(selectedRow.transform, false);
        selectedName.AddComponent<LayoutElement>().preferredWidth = 120f;
        rosterSelectedParticleText = selectedName.AddComponent<Text>();
        rosterSelectedParticleText.font = rosterUIFont;
        rosterSelectedParticleText.text = NewWorldGen.Instance.GetSelectedPixel().ToString();
        rosterSelectedParticleText.fontSize = 11;
        rosterSelectedParticleText.alignment = TextAnchor.MiddleLeft;
        rosterSelectedParticleText.color = Color.white;
        rosterSelectedParticleText.raycastTarget = false;

        GameObject selectedColor = new GameObject("SelectedColor", typeof(RectTransform));
        selectedColor.transform.SetParent(selectedRow.transform, false);
        selectedColor.AddComponent<LayoutElement>().preferredWidth = 22f;
        selectedColor.AddComponent<LayoutElement>().preferredHeight = 22f;
        Image selectedColorImage = selectedColor.AddComponent<Image>();
        selectedColorImage.color = ParticleColors.GetPrimaryColor(NewWorldGen.Instance.GetSelectedPixel());

        GameObject gridObj = new GameObject("Grid", typeof(RectTransform));
        gridObj.transform.SetParent(DrawRosterRoot.transform, false);
        GridLayoutGroup grid = gridObj.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(62f, 26f);
        grid.spacing = new Vector2(4f, 4f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 4;

        List<ParticleType> drawableParticles = new List<ParticleType>(NewWorldGen.Instance.GetAllowedDrawParticles());
        for (int i = 0; i < drawableParticles.Count; i++)
        {
            ParticleType particleType = drawableParticles[i];
            GameObject buttonObj = new GameObject("Btn_" + particleType, typeof(RectTransform));
            buttonObj.transform.SetParent(gridObj.transform, false);

            Image buttonImage = buttonObj.AddComponent<Image>();
            buttonImage.color = ParticleColors.GetPrimaryColor(particleType);
            Button button = buttonObj.AddComponent<Button>();
            button.targetGraphic = buttonImage;
            button.onClick.AddListener(() => { NewWorldGen.Instance.SetSelectedParticle(particleType); });

            GameObject labelObj = new GameObject("Text", typeof(RectTransform));
            labelObj.transform.SetParent(buttonObj.transform, false);
            RectTransform labelRect = labelObj.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;

            Text buttonText = labelObj.AddComponent<Text>();
            buttonText.font = rosterUIFont;
            buttonText.text = FormatParticleNameForRoster(particleType);
            buttonText.fontSize = 10;
            buttonText.alignment = TextAnchor.MiddleCenter;
            buttonText.color = Color.white;
            buttonText.raycastTarget = false;

            drawRosterButtons.Add(new DrawRosterButtonEntry { ParticleType = particleType, Image = buttonImage });
        }

        for (int i = 0; i < drawRosterButtons.Count; i++)
        {
            drawRosterButtons[i].Image.transform.localScale = Vector3.one;
        }
        selectedColorImage.color = ParticleColors.GetPrimaryColor(NewWorldGen.Instance.GetSelectedPixel());
        HighlightSelectedRosterParticle(selectedColorImage);
    }

    private void HighlightSelectedRosterParticle(Image selectedColorImage)
    {
        ParticleType selectedParticle = NewWorldGen.Instance.GetSelectedPixel();
        for (int i = 0; i < drawRosterButtons.Count; i++)
        {
            bool selected = drawRosterButtons[i].ParticleType == selectedParticle;
            drawRosterButtons[i].Image.transform.localScale = selected ? new Vector3(1.06f, 1.06f, 1f) : Vector3.one;
            drawRosterButtons[i].Image.color = selected ? ParticleColors.GetPrimaryColor(drawRosterButtons[i].ParticleType) : Color.Lerp(ParticleColors.GetPrimaryColor(drawRosterButtons[i].ParticleType), Color.black, 0.2f);
        }
        if (selectedColorImage != null)
        {
            selectedColorImage.color = ParticleColors.GetPrimaryColor(selectedParticle);
        }
        if (rosterSelectedParticleText != null)
        {
            rosterSelectedParticleText.text = FormatParticleNameForRoster(selectedParticle);
        }
    }

    private string FormatParticleNameForRoster(ParticleType particleType)
    {
        string name = particleType.ToString();
        if (particleType == ParticleType.ETERNALEMBER) return "E.Ember";
        if (particleType == ParticleType.FLAMMABLEGAS) return "F.Gas";
        return name.Substring(0, 1) + name.Substring(1).ToLowerInvariant();
    }

    private void ControlCameraZoom()
    {
        if (!PlayingGame) return;
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (scroll < 0f) Camera.main.orthographicSize += 10;
        else if (scroll > 0f) Camera.main.orthographicSize -= 10;
    }

    private void ControlCameraPan()
    {
        if (!PlayingGame) return;
        if (Input.GetMouseButtonDown(1)) LastCameraPanPosition = Input.mousePosition;
        if (Input.GetMouseButton(1))
        {
            Vector3 delta = Input.mousePosition - LastCameraPanPosition;
            Camera.main.transform.Translate(-delta.x * PanSensitivity, -delta.y * PanSensitivity, 0);
            LastCameraPanPosition = Input.mousePosition;
        }
    }
}
