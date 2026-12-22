using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

public class LevelEditor : MonoBehaviour
{
    public static LevelEditor Instance;

    // Only these need to be assigned in the Inspector.
    // UIRoot is the RectTransform the editor UI is built inside.
    // DrawBoxPreview is the translucent rectangle overlay used by the rect and level text tools.
    [SerializeField] private RectTransform UIRoot;
    [SerializeField] private RectTransform DrawBoxPreview;

    // Generated UI references
    private InputField LevelNumberText;
    private InputField BucketWidthText;
    private InputField BucketHeightText;
    private InputField LevelTextMessageInput;
    private InputField LevelTextWidthInput;
    private InputField LevelTextHeightInput;
    private InputField LevelTextDurationInput;
    private InputField WorldWidthInput;
    private InputField WorldHeightInput;
    private InputField SpoutDelayInput;
    private InputField SpoutDurationInput;
    private InputField AllowedDrawParticlesInput;
    private InputField SpoutSpawnRateInput;
    private InputField SpoutDelayPerSpoutInput;
    private InputField SpoutDurationPerSpoutInput;
    private InputField SpoutVelocityXInput;
    private InputField SpoutVelocityYInput;
    private Image CurrentlySelectedImage;

    private int CurrentLevelNumber = 1;

    private ParticleType[,] ParticleList;
    private bool[,] NoDrawZones;
    private List<Spout> SpoutList;
    private List<Bucket> BucketList;
    private List<LevelTextData> LevelTextList;

    private int BucketHeight = 10;
    private int BucketWidth = 10;
    private int LevelTextWidth = 30;
    private int LevelTextHeight = 12;
    private float LevelTextDuration = 10f;

    private int EditorWorldWidth = 150;
    private int EditorWorldHeight = 150;
    private float EditorSpoutDelay = 5f;
    private float EditorSpoutDuration = 35f;
    private List<ParticleType> EditorAllowedDrawParticles = new List<ParticleType> { ParticleType.STONE };

    private int SpoutSpawnRate = 1;
    private float SpoutDelayPerSpout = 0f;
    private float SpoutDurationPerSpout = -1f;
    private int SpoutVelocityX = -1;
    private int SpoutVelocityY = -1;

    private bool SelectingNoDrawZone = false;
    private bool DeleteToolToggled = false;
    private bool DrawingRectangle = false;
    private bool LineToolToggled = false;
    private bool DrawingLine = false;
    private bool StartedDrawingRectangle = false;

    private bool CreatingSpout = false;
    private bool CreatingBucket = false;
    private bool CreatingLevelText = false;
    private GameObject SpoutPreviewImage;

    private List<GameObject> PopupImages = new List<GameObject>();
    private List<LevelTextPreviewEntry> LevelTextPreviewEntries = new List<LevelTextPreviewEntry>();

    private Vector3 LastCameraPanPosition;
    private float PanSensitivity = 0.2f;

    private Vector2 RectangeOrigin;
    private Vector2 LinePosition1 = new Vector2(-1, -1);
    private Vector2 LinePosition2 = new Vector2(-1, -1);
    private Sprite cachedPreviewPixelSprite;

    private Font uiFont;

    private static readonly Color32 PanelColor = new Color32(30, 30, 30, 220);
    private static readonly Color32 HeaderColor = new Color32(50, 50, 50, 255);
    private static readonly Color32 FieldBgColor = new Color32(20, 20, 20, 255);
    private static readonly Color32 ButtonColor = new Color32(60, 60, 60, 255);
    private static readonly Color32 ActiveToolColor = new Color32(90, 140, 90, 255);

    private class LevelTextPreviewEntry
    {
        public LevelTextData Data;
        public GameObject GameObject;
    }

    CellSpace cellSpace;


    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        uiFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
        if (uiFont == null) uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        RemoveExistingStaticEditorUI();
        BuildUI();
        ChangeCurrentlySelectedImage();
        ResetLevelEditor();
    }

    private void Update()
    {
        if (DrawingRectangle)
        {
            DrawRectangle();
        }
        if (LineToolToggled)
        {
            DrawBetweenTwoPoints();
        }
        if (!CreatingBucket && !CreatingSpout && !CreatingLevelText && !DrawingRectangle && !LineToolToggled)
        {
            if (DeleteToolToggled)
            {
                TryRemoveLevelTextAtMouse();
                TryRemoveSpoutAtMouse();
                TryRemoveBucketAtMouse();
            }
            CellularAutomaton.Instance.DrawSelectedOnMouseCursor(SelectingNoDrawZone, DeleteToolToggled);
        }
        ControlCameraZoom();
        ControlCameraPan();
        DrawSpoutOnMouseClick();
        DrawBucketOnMouseClick();
        DrawLevelTextOnMouseClick();
    }

    #region Dynamic UI Builder

    private void BuildUI()
    {
        // Add a scroll view so the panel is scrollable if it gets tall
        GameObject scrollObj = CreateUIObject("ScrollView", UIRoot);
        RectTransform scrollRect = scrollObj.GetComponent<RectTransform>();
        ConfigureScrollRootRect(scrollRect);
        ScrollRect scroll = scrollObj.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.scrollSensitivity = 30f;
        Image scrollBg = scrollObj.AddComponent<Image>();
        scrollBg.color = new Color32(25, 25, 25, 240);

        // Viewport
        GameObject viewportObj = CreateUIObject("Viewport", scrollObj.transform);
        RectTransform viewportRect = viewportObj.GetComponent<RectTransform>();
        StretchToParent(viewportRect);
        Image viewportImage = viewportObj.AddComponent<Image>();
        viewportImage.color = new Color32(255, 255, 255, 1);
        viewportImage.raycastTarget = false;
        viewportObj.AddComponent<RectMask2D>();
        scroll.viewport = viewportRect;

        // Content
        GameObject contentObj = CreateUIObject("Content", viewportObj.transform);
        RectTransform contentRect = contentObj.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0, 1);
        contentRect.anchorMax = new Vector2(1, 1);
        contentRect.pivot = new Vector2(0.5f, 1);
        contentRect.offsetMin = new Vector2(0, 0);
        contentRect.offsetMax = new Vector2(0, 0);
        VerticalLayoutGroup contentLayout = contentObj.AddComponent<VerticalLayoutGroup>();
        contentLayout.spacing = 2;
        contentLayout.padding = new RectOffset(4, 4, 4, 4);
        contentLayout.childForceExpandWidth = true;
        contentLayout.childForceExpandHeight = false;
        contentLayout.childControlWidth = true;
        contentLayout.childControlHeight = true;
        ContentSizeFitter fitter = contentObj.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.content = contentRect;

        Transform content = contentObj.transform;

        // === File Section ===
        RectTransform fileSection = CreateSection(content, "File", true);
        RectTransform fileRow = CreateRow(fileSection);
        CreateLabel(fileRow, "Level #", 60);
        LevelNumberText = CreateInputField(fileRow, "1", 50);
        LevelNumberText.contentType = InputField.ContentType.IntegerNumber;
        LevelNumberText.onEndEdit.AddListener(delegate { ValidateLevelInputField(); });
        CreateButton(fileRow, "Save", ButtonColor, 55, SaveLevel);
        CreateButton(fileRow, "Load", ButtonColor, 55, LoadLevelForEditing);

        // === Particles Section ===
        RectTransform particleSection = CreateSection(content, "Particles", true);
        BuildParticleButtons(particleSection);

        // === Tools Section ===
        RectTransform toolSection = CreateSection(content, "Tools", true);
        RectTransform toolRow = CreateRow(toolSection);
        CreateButton(toolRow, "Draw", ButtonColor, 55, () => { ChangeCurrentlySelectedImage(); });
        CreateButton(toolRow, "Line", ButtonColor, 55, SelectLineTool);
        CreateButton(toolRow, "Rect", ButtonColor, 55, SelectRectTool);
        CreateButton(toolRow, "Delete", new Color32(140, 50, 50, 255), 65, SelectDeleteTool);
        CreateButton(toolRow, "NoDraw", new Color32(140, 100, 40, 255), 70, SelectNoDrawZone);

        // Currently selected indicator
        RectTransform selRow = CreateRow(toolSection);
        CreateLabel(selRow, "Selected:", 70);
        GameObject selImgObj = CreateUIObject("SelectedImage", selRow);
        selImgObj.AddComponent<LayoutElement>().preferredWidth = 24;
        selImgObj.AddComponent<LayoutElement>().preferredHeight = 24;
        CurrentlySelectedImage = selImgObj.AddComponent<Image>();
        CurrentlySelectedImage.color = new Color32(190, 172, 119, 255);

        // === Objects Section ===
        RectTransform objSection = CreateSection(content, "Objects", false);
        RectTransform objRow = CreateRow(objSection);
        CreateButton(objRow, "Spout", new Color32(70, 100, 70, 255), 65, SelectSpout);
        CreateButton(objRow, "Bucket", new Color32(70, 70, 100, 255), 65, SelectBucket);
        CreateButton(objRow, "Text", new Color32(100, 70, 100, 255), 55, SelectLevelText);

        // Bucket size
        RectTransform bucketRow = CreateRow(objSection);
        CreateLabel(bucketRow, "Bucket W:", 72);
        BucketWidthText = CreateInputField(bucketRow, "10", 45);
        BucketWidthText.contentType = InputField.ContentType.IntegerNumber;
        BucketWidthText.onEndEdit.AddListener(delegate { UpdateBucketWidth(); });
        CreateLabel(bucketRow, "H:", 20);
        BucketHeightText = CreateInputField(bucketRow, "10", 45);
        BucketHeightText.contentType = InputField.ContentType.IntegerNumber;
        BucketHeightText.onEndEdit.AddListener(delegate { UpdateBucketHeight(); });

        // Level text size
        RectTransform ltRow1 = CreateRow(objSection);
        CreateLabel(ltRow1, "Text W:", 55);
        LevelTextWidthInput = CreateInputField(ltRow1, "30", 40);
        LevelTextWidthInput.contentType = InputField.ContentType.IntegerNumber;
        LevelTextWidthInput.onEndEdit.AddListener(delegate { UpdateLevelTextWidth(); });
        CreateLabel(ltRow1, "H:", 20);
        LevelTextHeightInput = CreateInputField(ltRow1, "12", 40);
        LevelTextHeightInput.contentType = InputField.ContentType.IntegerNumber;
        LevelTextHeightInput.onEndEdit.AddListener(delegate { UpdateLevelTextHeight(); });
        CreateLabel(ltRow1, "Dur:", 35);
        LevelTextDurationInput = CreateInputField(ltRow1, "10", 40);
        LevelTextDurationInput.onEndEdit.AddListener(delegate { UpdateLevelTextDuration(); });

        // Level text message
        RectTransform ltRow2 = CreateRow(objSection);
        CreateLabel(ltRow2, "Msg:", 35);
        LevelTextMessageInput = CreateInputField(ltRow2, "Enter text...", 0);

        // === Level Settings Section ===
        RectTransform settingsSection = CreateSection(content, "Level Settings", false);
        RectTransform wsRow = CreateRow(settingsSection);
        CreateLabel(wsRow, "World W:", 65);
        WorldWidthInput = CreateInputField(wsRow, "150", 50);
        WorldWidthInput.contentType = InputField.ContentType.IntegerNumber;
        WorldWidthInput.onEndEdit.AddListener(delegate { UpdateWorldWidth(); });
        CreateLabel(wsRow, "H:", 20);
        WorldHeightInput = CreateInputField(wsRow, "150", 50);
        WorldHeightInput.contentType = InputField.ContentType.IntegerNumber;
        WorldHeightInput.onEndEdit.AddListener(delegate { UpdateWorldHeight(); });
        CreateButton(wsRow, "Apply", new Color32(70, 120, 70, 255), 55, ApplyWorldSize);

        RectTransform sdRow = CreateRow(settingsSection);
        CreateLabel(sdRow, "Spout Delay:", 90);
        SpoutDelayInput = CreateInputField(sdRow, "5", 50);
        SpoutDelayInput.onEndEdit.AddListener(delegate { UpdateSpoutDelay(); });
        CreateLabel(sdRow, "Duration:", 68);
        SpoutDurationInput = CreateInputField(sdRow, "35", 50);
        SpoutDurationInput.onEndEdit.AddListener(delegate { UpdateSpoutDuration(); });

        RectTransform drawRosterRow = CreateRow(settingsSection);
        CreateLabel(drawRosterRow, "Drawables:", 70);
        AllowedDrawParticlesInput = CreateInputField(drawRosterRow, "STONE", 0);
        AllowedDrawParticlesInput.onEndEdit.AddListener(delegate { UpdateAllowedDrawParticles(); });

        // === Per-Spout Settings Section ===
        RectTransform spoutSection = CreateSection(content, "Per-Spout Settings", false);
        RectTransform sr1 = CreateRow(spoutSection);
        CreateLabel(sr1, "Rate:", 42);
        SpoutSpawnRateInput = CreateInputField(sr1, "1", 40);
        SpoutSpawnRateInput.contentType = InputField.ContentType.IntegerNumber;
        SpoutSpawnRateInput.onEndEdit.AddListener(delegate { UpdateSpoutSpawnRate(); });
        CreateLabel(sr1, "Delay:", 48);
        SpoutDelayPerSpoutInput = CreateInputField(sr1, "0", 40);
        SpoutDelayPerSpoutInput.onEndEdit.AddListener(delegate { UpdateSpoutDelayPerSpout(); });
        CreateLabel(sr1, "Dur:", 35);
        SpoutDurationPerSpoutInput = CreateInputField(sr1, "-1", 40);
        SpoutDurationPerSpoutInput.onEndEdit.AddListener(delegate { UpdateSpoutDurationPerSpout(); });

        RectTransform sr2 = CreateRow(spoutSection);
        CreateLabel(sr2, "Vel X:", 48);
        SpoutVelocityXInput = CreateInputField(sr2, "-1", 40);
        SpoutVelocityXInput.contentType = InputField.ContentType.IntegerNumber;
        SpoutVelocityXInput.onEndEdit.AddListener(delegate { UpdateSpoutVelocityX(); });
        CreateLabel(sr2, "Vel Y:", 48);
        SpoutVelocityYInput = CreateInputField(sr2, "-1", 40);
        SpoutVelocityYInput.contentType = InputField.ContentType.IntegerNumber;
        SpoutVelocityYInput.onEndEdit.AddListener(delegate { UpdateSpoutVelocityY(); });
    }

    private void BuildParticleButtons(RectTransform parent)
    {
        List<ParticleType> editorParticles = new List<ParticleType>();
        foreach (ParticleType particleType in Enum.GetValues(typeof(ParticleType)))
        {
            if (particleType == ParticleType.NULL) continue;
            if (!ParticleColors.HasColor(particleType)) continue;
            editorParticles.Add(particleType);
        }

        RectTransform currentRow = null;
        int perRow = 4;
        for (int i = 0; i < editorParticles.Count; i++)
        {
            if (i % perRow == 0)
            {
                currentRow = CreateRow(parent);
            }
            ParticleType pType = editorParticles[i];
            Color32 color = ParticleColors.GetPrimaryColor(pType);
            string label = FormatParticleName(pType);
            CreateParticleButton(currentRow, label, color, pType);
        }
    }

    private void CreateParticleButton(RectTransform parent, string label, Color32 bgColor, ParticleType pType)
    {
        GameObject btnObj = CreateUIObject("Btn_" + pType, parent);
        LayoutElement le = btnObj.AddComponent<LayoutElement>();
        le.flexibleWidth = 1;
        le.preferredHeight = 26;

        Image img = btnObj.AddComponent<Image>();
        img.color = bgColor;

        Button btn = btnObj.AddComponent<Button>();
        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.3f, 1.3f, 1.3f, 1f);
        cb.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
        btn.colors = cb;
        btn.targetGraphic = img;
        btn.onClick.AddListener(() =>
        {
            NewWorldGen.Instance.SetSelectedParticle(pType.ToString());
        });

        // Text - white or black depending on brightness
        float brightness = (bgColor.r * 0.299f + bgColor.g * 0.587f + bgColor.b * 0.114f) / 255f;
        Color textColor = brightness > 0.45f ? Color.black : Color.white;

        GameObject textObj = CreateUIObject("Text", btnObj.transform);
        RectTransform textRect = textObj.GetComponent<RectTransform>();
        StretchToParent(textRect);
        Text text = textObj.AddComponent<Text>();
        text.text = label;
        text.font = uiFont;
        text.fontSize = 11;
        text.color = textColor;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
    }

    private string FormatParticleName(ParticleType pType)
    {
        string name = pType.ToString();
        switch (pType)
        {
            case ParticleType.ETERNALEMBER: return "E.Ember";
            case ParticleType.FLAMMABLEGAS: return "F.Gas";
            default:
                return name.Substring(0, 1) + name.Substring(1).ToLowerInvariant();
        }
    }

    private void RemoveExistingStaticEditorUI()
    {
        if (UIRoot == null) return;

        List<Transform> childrenToRemove = new List<Transform>();
        for (int i = 0; i < UIRoot.childCount; i++)
        {
            Transform child = UIRoot.GetChild(i);
            if (DrawBoxPreview != null && child == DrawBoxPreview.transform) continue;
            childrenToRemove.Add(child);
        }

        for (int i = 0; i < childrenToRemove.Count; i++)
        {
            Destroy(childrenToRemove[i].gameObject);
        }
    }

    // Creates a collapsible section: a header button that toggles a content panel
    private RectTransform CreateSection(Transform parent, string title, bool startOpen)
    {
        // Wrapper
        GameObject wrapperObj = CreateUIObject("Section_" + title, parent);
        LayoutElement wrapperLayoutElement = wrapperObj.AddComponent<LayoutElement>();
        wrapperLayoutElement.flexibleWidth = 1;
        VerticalLayoutGroup wrapLayout = wrapperObj.AddComponent<VerticalLayoutGroup>();
        wrapLayout.spacing = 0;
        wrapLayout.childForceExpandWidth = true;
        wrapLayout.childForceExpandHeight = false;
        wrapLayout.childControlWidth = true;
        wrapLayout.childControlHeight = true;
        ContentSizeFitter wrapFitter = wrapperObj.AddComponent<ContentSizeFitter>();
        wrapFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // Header button
        GameObject headerObj = CreateUIObject("Header", wrapperObj.transform);
        headerObj.AddComponent<LayoutElement>().preferredHeight = 26;
        Image headerImg = headerObj.AddComponent<Image>();
        headerImg.color = HeaderColor;
        Button headerBtn = headerObj.AddComponent<Button>();
        headerBtn.targetGraphic = headerImg;

        GameObject headerTextObj = CreateUIObject("Text", headerObj.transform);
        RectTransform headerTextRect = headerTextObj.GetComponent<RectTransform>();
        StretchToParent(headerTextRect);
        headerTextRect.offsetMin = new Vector2(8, 0);
        Text headerText = headerTextObj.AddComponent<Text>();
        headerText.font = uiFont;
        headerText.fontSize = 13;
        headerText.fontStyle = FontStyle.Bold;
        headerText.color = Color.white;
        headerText.alignment = TextAnchor.MiddleLeft;
        headerText.raycastTarget = false;

        // Content panel
        GameObject panelObj = CreateUIObject("Panel", wrapperObj.transform);
        Image panelImg = panelObj.AddComponent<Image>();
        panelImg.color = PanelColor;
        VerticalLayoutGroup panelLayout = panelObj.AddComponent<VerticalLayoutGroup>();
        panelLayout.spacing = 2;
        panelLayout.padding = new RectOffset(6, 6, 4, 4);
        panelLayout.childForceExpandWidth = true;
        panelLayout.childForceExpandHeight = false;
        panelLayout.childControlWidth = true;
        panelLayout.childControlHeight = true;
        ContentSizeFitter panelFitter = panelObj.AddComponent<ContentSizeFitter>();
        panelFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        panelObj.SetActive(startOpen);
        headerText.text = (startOpen ? "\u25BC " : "\u25B6 ") + title;

        headerBtn.onClick.AddListener(() =>
        {
            bool isActive = !panelObj.activeSelf;
            panelObj.SetActive(isActive);
            headerText.text = (isActive ? "\u25BC " : "\u25B6 ") + title;
        });

        return panelObj.GetComponent<RectTransform>();
    }

    private RectTransform CreateRow(RectTransform parent)
    {
        GameObject rowObj = CreateUIObject("Row", parent);
        rowObj.AddComponent<LayoutElement>().preferredHeight = 24;
        HorizontalLayoutGroup hlg = rowObj.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 4;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = true;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        return rowObj.GetComponent<RectTransform>();
    }

    private void CreateLabel(RectTransform parent, string text, float width)
    {
        GameObject labelObj = CreateUIObject("Label", parent);
        LayoutElement le = labelObj.AddComponent<LayoutElement>();
        le.preferredWidth = width;
        Text t = labelObj.AddComponent<Text>();
        t.text = text;
        t.font = uiFont;
        t.fontSize = 11;
        t.color = new Color32(200, 200, 200, 255);
        t.alignment = TextAnchor.MiddleLeft;
        t.raycastTarget = false;
    }

    private Button CreateButton(RectTransform parent, string label, Color32 bgColor, float width, UnityEngine.Events.UnityAction onClick)
    {
        GameObject btnObj = CreateUIObject("Btn_" + label, parent);
        LayoutElement le = btnObj.AddComponent<LayoutElement>();
        le.preferredWidth = width;

        Image img = btnObj.AddComponent<Image>();
        img.color = bgColor;

        Button btn = btnObj.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);

        GameObject textObj = CreateUIObject("Text", btnObj.transform);
        StretchToParent(textObj.GetComponent<RectTransform>());
        Text t = textObj.AddComponent<Text>();
        t.text = label;
        t.font = uiFont;
        t.fontSize = 11;
        t.color = Color.white;
        t.alignment = TextAnchor.MiddleCenter;
        t.raycastTarget = false;

        return btn;
    }

    private InputField CreateInputField(RectTransform parent, string defaultValue, float width)
    {
        GameObject fieldObj = CreateUIObject("InputField", parent);
        LayoutElement le = fieldObj.AddComponent<LayoutElement>();
        if (width > 0)
            le.preferredWidth = width;
        else
            le.flexibleWidth = 1;
        le.preferredHeight = 22;

        Image bg = fieldObj.AddComponent<Image>();
        bg.color = FieldBgColor;

        // Text area
        GameObject textObj = CreateUIObject("Text", fieldObj.transform);
        RectTransform textRect = textObj.GetComponent<RectTransform>();
        StretchToParent(textRect);
        textRect.offsetMin = new Vector2(4, 0);
        textRect.offsetMax = new Vector2(-4, 0);
        Text t = textObj.AddComponent<Text>();
        t.font = uiFont;
        t.fontSize = 11;
        t.color = Color.white;
        t.alignment = TextAnchor.MiddleLeft;
        t.supportRichText = false;

        // Placeholder
        GameObject placeholderObj = CreateUIObject("Placeholder", fieldObj.transform);
        RectTransform placeholderRect = placeholderObj.GetComponent<RectTransform>();
        StretchToParent(placeholderRect);
        placeholderRect.offsetMin = new Vector2(4, 0);
        placeholderRect.offsetMax = new Vector2(-4, 0);
        Text p = placeholderObj.AddComponent<Text>();
        p.font = uiFont;
        p.fontSize = 11;
        p.color = new Color32(120, 120, 120, 255);
        p.alignment = TextAnchor.MiddleLeft;
        p.fontStyle = FontStyle.Italic;
        p.text = defaultValue;

        InputField inputField = fieldObj.AddComponent<InputField>();
        inputField.textComponent = t;
        inputField.placeholder = p;
        inputField.text = defaultValue;

        return inputField;
    }

    private GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return obj;
    }

    private void StretchToParent(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private void ConfigureScrollRootRect(RectTransform rect)
    {
        if (UIRoot != null && UIRoot.GetComponent<Canvas>() != null)
        {
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(360f, 0f);
            return;
        }

        StretchToParent(rect);
    }

    #endregion

    #region Save / Load

    public void SaveLevel()
    {
        if (LevelNumberText.text == string.Empty)
        {
            CurrentLevelNumber = 1;
        }
        else
        {
            CurrentLevelNumber = Convert.ToInt32(LevelNumberText.text);
        }

        if (BucketList.Count == 0 && SpoutList.Count == 0)
        {
            Debug.LogWarning("There are missing a bucket or spout. Make sure your level has both of these before you save.");
            return;
        }

        bool[,] noDrawZonesFromCellSpace = cellSpace.GetNoDrawZone();
        for (int y = 0; y < ParticleList.GetLength(0); y++)
        {
            for (int x = 0; x < ParticleList.GetLength(1); x++)
            {
                if (noDrawZonesFromCellSpace[y, x] == true)
                {
                    NoDrawZones[y, x] = true;
                }
                Particle particle = cellSpace.GetParticleAt(x, y);
                if (particle == null) continue;
                if (particle is EmptySpace) continue;
                ParticleList[y, x] = particle.ParticleType;
            }
        }

        string streamLocationString = $"{Application.streamingAssetsPath}/NEA Levels/Level{CurrentLevelNumber}.txt";
        bool overwritingExistingLevel = File.Exists(streamLocationString);
        FileStream stream = File.Create(streamLocationString);
        stream.Dispose();
        StreamWriter writer = new StreamWriter(streamLocationString);

        writer.WriteLine("LevelSettings");
        writer.WriteLine($"WorldWidth,{EditorWorldWidth}");
        writer.WriteLine($"WorldHeight,{EditorWorldHeight}");
        writer.WriteLine($"SpoutDelay,{EditorSpoutDelay.ToString(CultureInfo.InvariantCulture)}");
        writer.WriteLine($"SpoutDuration,{EditorSpoutDuration.ToString(CultureInfo.InvariantCulture)}");
        UpdateAllowedDrawParticles();
        writer.WriteLine($"AllowedDrawParticles,{NewWorldGen.SerializeParticleTypeList(EditorAllowedDrawParticles)}");
        writer.WriteLine("EndLevelSettings");

        writer.WriteLine("Particles");
        for (int y = 0; y < ParticleList.GetLength(0); y++)
        {
            for (int x = 0; x < ParticleList.GetLength(1); x++)
            {
                if (ParticleList[y, x] == ParticleType.NULL) continue;
                writer.WriteLine($"{x},{y},{ParticleList[y, x]}");
            }
        }
        writer.WriteLine("EndParticles");

        writer.WriteLine("NoDrawZones");
        for (int y = 0; y < NoDrawZones.GetLength(0); y++)
        {
            for (int x = 0; x < NoDrawZones.GetLength(1); x++)
            {
                if (NoDrawZones[y, x] == false) continue;
                writer.WriteLine($"{x},{y}");
            }
        }
        writer.WriteLine("EndNoDrawZones");

        writer.WriteLine("Spouts");
        foreach (Spout spout in SpoutList)
        {
            writer.WriteLine($"{spout.PositionX},{spout.PositionY},{spout.ParticleType},{spout.SpawnRate},{spout.Delay.ToString(CultureInfo.InvariantCulture)},{spout.Duration.ToString(CultureInfo.InvariantCulture)},{spout.VelocityX},{spout.VelocityY}");
        }
        writer.WriteLine("EndSpouts");

        writer.WriteLine("Buckets");
        foreach (Bucket bucket in BucketList)
        {
            writer.WriteLine($"{bucket.BotLeftX},{bucket.BotLeftY},{bucket.TopRightX},{bucket.TopRightY},{bucket.GetRequiredParticleType()}");
        }
        writer.WriteLine("EndBuckets");

        writer.WriteLine("LevelTexts");
        foreach (LevelTextData levelTextData in LevelTextList)
        {
            writer.WriteLine(levelTextData.ToLevelFileLine());
        }
        writer.WriteLine("EndLevelTexts");
        writer.Close();

        if (overwritingExistingLevel)
            Debug.Log($"Succesfully updated existing Level{CurrentLevelNumber} in StreamingAssets/NEA Levels.");
        else
            Debug.Log($"Succesfully saved level{CurrentLevelNumber} to StreamingAssets/NEA Levels/Level{CurrentLevelNumber}.txt");
    }

    public void LoadLevelForEditing()
    {
        if (LevelNumberText.text == string.Empty)
        {
            CurrentLevelNumber = 1;
        }
        else
        {
            CurrentLevelNumber = Convert.ToInt32(LevelNumberText.text);
        }

        string levelPath = $"{Application.streamingAssetsPath}/NEA Levels/Level{CurrentLevelNumber}.txt";
        if (!File.Exists(levelPath))
        {
            Debug.LogWarning($"Level{CurrentLevelNumber} does not exist in StreamingAssets/NEA Levels.");
            return;
        }

        cellSpace.ResetLists();
        EditorAllowedDrawParticles = new List<ParticleType> { ParticleType.STONE };
        if (AllowedDrawParticlesInput != null) AllowedDrawParticlesInput.text = "STONE";

        StreamReader reader = new StreamReader(levelPath);
        string line;
        string currentTagline = string.Empty;
        while ((line = reader.ReadLine()) != null)
        {
            if (line == "LevelSettings") { currentTagline = "LevelSettings"; continue; }
            if (line == "Particles") { currentTagline = "Particles"; continue; }
            if (line == "NoDrawZones") { currentTagline = "NoDrawZones"; continue; }
            if (line == "Spouts") { currentTagline = "Spouts"; continue; }
            if (line == "Buckets") { currentTagline = "Buckets"; continue; }
            if (line == "LevelTexts") { currentTagline = "LevelTexts"; continue; }

            switch (currentTagline)
            {
                case "LevelSettings":
                    if (line == "EndLevelSettings") continue;
                    string[] settingParts = line.Split(new char[] { ',' }, 2);
                    if (settingParts.Length < 2) continue;
                    switch (settingParts[0])
                    {
                        case "WorldWidth":
                            EditorWorldWidth = Convert.ToInt32(settingParts[1]);
                            if (WorldWidthInput != null) WorldWidthInput.text = EditorWorldWidth.ToString();
                            break;
                        case "WorldHeight":
                            EditorWorldHeight = Convert.ToInt32(settingParts[1]);
                            if (WorldHeightInput != null) WorldHeightInput.text = EditorWorldHeight.ToString();
                            break;
                        case "SpoutDelay":
                            EditorSpoutDelay = float.Parse(settingParts[1], NumberStyles.Float, CultureInfo.InvariantCulture);
                            if (SpoutDelayInput != null) SpoutDelayInput.text = EditorSpoutDelay.ToString(CultureInfo.InvariantCulture);
                            break;
                        case "SpoutDuration":
                            EditorSpoutDuration = float.Parse(settingParts[1], NumberStyles.Float, CultureInfo.InvariantCulture);
                            if (SpoutDurationInput != null) SpoutDurationInput.text = EditorSpoutDuration.ToString(CultureInfo.InvariantCulture);
                            break;
                        case "AllowedDrawParticles":
                            EditorAllowedDrawParticles = NewWorldGen.ParseParticleTypeList(settingParts[1]);
                            if (AllowedDrawParticlesInput != null) AllowedDrawParticlesInput.text = NewWorldGen.SerializeParticleTypeList(EditorAllowedDrawParticles);
                            break;
                    }
                    break;
                case "Particles":
                    if (line == "EndParticles") continue;
                    string[] pv = line.Split(new char[] { ',' });
                    if (pv.Length < 3) continue;
                    int px = Convert.ToInt32(pv[0]);
                    int py = Convert.ToInt32(pv[1]);
                    ParticleType pt = (ParticleType)Enum.Parse(typeof(ParticleType), pv[2]);
                    if (!cellSpace.InBounds(px, py)) continue;
                    cellSpace.SpawnParticleByType(pt, px, py);
                    break;
                case "NoDrawZones":
                    if (line == "EndNoDrawZones") continue;
                    string[] ndv = line.Split(new char[] { ',' });
                    if (ndv.Length < 2) continue;
                    int ndx = Convert.ToInt32(ndv[0]);
                    int ndy = Convert.ToInt32(ndv[1]);
                    if (!cellSpace.InBounds(ndx, ndy)) continue;
                    cellSpace.AddCoordinateToNoDrawZone(ndx, ndy);
                    NoDrawZones[ndy, ndx] = true;
                    break;
                case "Spouts":
                    if (line == "EndSpouts") continue;
                    string[] sv = line.Split(new char[] { ',' });
                    if (sv.Length < 3) continue;
                    int sx = Convert.ToInt32(sv[0]);
                    int sy = Convert.ToInt32(sv[1]);
                    ParticleType st = (ParticleType)Enum.Parse(typeof(ParticleType), sv[2]);
                    int ssr = 1; float ssd = 0f; float ssdu = -1f; int svx = -1; int svy = -1;
                    if (sv.Length > 3) ssr = Convert.ToInt32(sv[3]);
                    if (sv.Length > 4) ssd = float.Parse(sv[4], NumberStyles.Float, CultureInfo.InvariantCulture);
                    if (sv.Length > 5) ssdu = float.Parse(sv[5], NumberStyles.Float, CultureInfo.InvariantCulture);
                    if (sv.Length > 6) svx = Convert.ToInt32(sv[6]);
                    if (sv.Length > 7) svy = Convert.ToInt32(sv[7]);
                    SpoutList.Add(new Spout(sx, sy, st, svx, svy, ssr, ssd, ssdu));
                    PopupImages.Add(PopupImageController.Instance.SpawnPopupAtPoint(st, sx, sy));
                    break;
                case "Buckets":
                    if (line == "EndBuckets") continue;
                    string[] bv = line.Split(new char[] { ',' });
                    if (bv.Length < 5) continue;
                    int blx = Convert.ToInt32(bv[0]);
                    int bly = Convert.ToInt32(bv[1]);
                    int trx = Convert.ToInt32(bv[2]);
                    int try_ = Convert.ToInt32(bv[3]);
                    ParticleType bt = (ParticleType)Enum.Parse(typeof(ParticleType), bv[4]);
                    Bucket bucket = new Bucket((blx, bly), (trx, try_), bt);
                    BucketList.Add(bucket);
                    cellSpace.CreateBucket(bucket);
                    break;
                case "LevelTexts":
                    if (line == "EndLevelTexts") continue;
                    if (!LevelTextData.TryParse(line, out LevelTextData ltd)) continue;
                    LevelTextList.Add(ltd);
                    SpawnLevelTextPreview(ltd);
                    break;
            }
        }
        reader.Close();
        Debug.Log($"Loaded Level{CurrentLevelNumber} for editing.");
    }

    #endregion

    #region Tool Selection

    public void SelectLineTool()
    {
        LineToolToggled = !LineToolToggled;
        DrawingRectangle = false;
        CreatingLevelText = false;
        if (DrawBoxPreview != null) DrawBoxPreview.gameObject.SetActive(false);
    }
    public void SelectRectTool()
    {
        DrawingRectangle = !DrawingRectangle;
        LineToolToggled = false;
        CreatingLevelText = false;
        if (DrawBoxPreview != null) DrawBoxPreview.gameObject.SetActive(false);
    }
    public void SelectNoDrawZone()
    {
        SelectingNoDrawZone = true;
        DeleteToolToggled = false;
        CreatingLevelText = false;
        if (CurrentlySelectedImage != null)
            CurrentlySelectedImage.color = new Color32(140, 100, 40, 255);
    }
    public void SelectDeleteTool()
    {
        SelectingNoDrawZone = false;
        DeleteToolToggled = true;
        CreatingLevelText = false;
        if (CurrentlySelectedImage != null)
            CurrentlySelectedImage.color = new Color32(140, 50, 50, 255);
        if (DrawBoxPreview != null) DrawBoxPreview.gameObject.SetActive(false);
    }
    public void SelectSpout()
    {
        CreatingBucket = false;
        CreatingLevelText = false;
        CreatingSpout = true;
        if (DrawBoxPreview != null) DrawBoxPreview.gameObject.SetActive(false);
    }
    public void SelectBucket()
    {
        CreatingSpout = false;
        CreatingLevelText = false;
        CreatingBucket = true;
        if (DrawBoxPreview != null) DrawBoxPreview.gameObject.SetActive(false);
    }
    public void SelectLevelText()
    {
        CreatingSpout = false;
        CreatingBucket = false;
        CreatingLevelText = true;
        UpdateLevelTextWidth();
        UpdateLevelTextHeight();
        UpdateLevelTextDuration();
    }

    #endregion

    #region Input Field Updates

    public void UpdateBucketWidth()
    {
        if (BucketWidthText == null || BucketWidthText.text == string.Empty) { BucketWidth = 10; return; }
        int val = Convert.ToInt32(BucketWidthText.text);
        BucketWidth = Mathf.Clamp(val, 5, 50);
        BucketWidthText.text = BucketWidth.ToString();
    }
    public void UpdateBucketHeight()
    {
        if (BucketHeightText == null || BucketHeightText.text == string.Empty) { BucketHeight = 10; return; }
        int val = Convert.ToInt32(BucketHeightText.text);
        BucketHeight = Mathf.Clamp(val, 5, 50);
        BucketHeightText.text = BucketHeight.ToString();
    }
    public void UpdateLevelTextWidth()
    {
        if (LevelTextWidthInput == null || LevelTextWidthInput.text == string.Empty) { LevelTextWidth = 30; return; }
        if (!int.TryParse(LevelTextWidthInput.text, out int v)) { LevelTextWidth = 30; return; }
        LevelTextWidth = Mathf.Clamp(v, 5, 100);
        LevelTextWidthInput.text = LevelTextWidth.ToString();
    }
    public void UpdateLevelTextHeight()
    {
        if (LevelTextHeightInput == null || LevelTextHeightInput.text == string.Empty) { LevelTextHeight = 12; return; }
        if (!int.TryParse(LevelTextHeightInput.text, out int v)) { LevelTextHeight = 12; return; }
        LevelTextHeight = Mathf.Clamp(v, 3, 60);
        LevelTextHeightInput.text = LevelTextHeight.ToString();
    }
    public void UpdateLevelTextDuration()
    {
        if (LevelTextDurationInput == null || LevelTextDurationInput.text == string.Empty) { LevelTextDuration = 10f; return; }
        if (!float.TryParse(LevelTextDurationInput.text, NumberStyles.Float, CultureInfo.InvariantCulture, out float v)) { LevelTextDuration = 10f; return; }
        LevelTextDuration = Mathf.Clamp(v, 0f, 120f);
        LevelTextDurationInput.text = LevelTextDuration.ToString(CultureInfo.InvariantCulture);
    }
    public void UpdateWorldWidth()
    {
        if (WorldWidthInput == null || WorldWidthInput.text == string.Empty) { EditorWorldWidth = 150; return; }
        if (!int.TryParse(WorldWidthInput.text, out int v)) { EditorWorldWidth = 150; return; }
        EditorWorldWidth = Mathf.Clamp(v, 50, 500);
        WorldWidthInput.text = EditorWorldWidth.ToString();
    }
    public void UpdateWorldHeight()
    {
        if (WorldHeightInput == null || WorldHeightInput.text == string.Empty) { EditorWorldHeight = 150; return; }
        if (!int.TryParse(WorldHeightInput.text, out int v)) { EditorWorldHeight = 150; return; }
        EditorWorldHeight = Mathf.Clamp(v, 50, 500);
        WorldHeightInput.text = EditorWorldHeight.ToString();
    }
    public void UpdateSpoutDelay()
    {
        if (SpoutDelayInput == null || SpoutDelayInput.text == string.Empty) { EditorSpoutDelay = 5f; return; }
        if (!float.TryParse(SpoutDelayInput.text, NumberStyles.Float, CultureInfo.InvariantCulture, out float v)) { EditorSpoutDelay = 5f; return; }
        EditorSpoutDelay = Mathf.Clamp(v, 0f, 120f);
        SpoutDelayInput.text = EditorSpoutDelay.ToString(CultureInfo.InvariantCulture);
    }
    public void UpdateSpoutDuration()
    {
        if (SpoutDurationInput == null || SpoutDurationInput.text == string.Empty) { EditorSpoutDuration = 35f; return; }
        if (!float.TryParse(SpoutDurationInput.text, NumberStyles.Float, CultureInfo.InvariantCulture, out float v)) { EditorSpoutDuration = 35f; return; }
        EditorSpoutDuration = Mathf.Clamp(v, -1f, 600f);
        SpoutDurationInput.text = EditorSpoutDuration.ToString(CultureInfo.InvariantCulture);
    }
    public void UpdateAllowedDrawParticles()
    {
        string serialized = AllowedDrawParticlesInput != null ? AllowedDrawParticlesInput.text : "STONE";
        EditorAllowedDrawParticles = NewWorldGen.ParseParticleTypeList(serialized);
        if (AllowedDrawParticlesInput != null)
        {
            AllowedDrawParticlesInput.text = NewWorldGen.SerializeParticleTypeList(EditorAllowedDrawParticles);
        }
    }
    public void UpdateSpoutSpawnRate()
    {
        if (SpoutSpawnRateInput == null || SpoutSpawnRateInput.text == string.Empty) { SpoutSpawnRate = 1; return; }
        if (!int.TryParse(SpoutSpawnRateInput.text, out int v)) { SpoutSpawnRate = 1; return; }
        SpoutSpawnRate = Mathf.Clamp(v, 1, 60);
        SpoutSpawnRateInput.text = SpoutSpawnRate.ToString();
    }
    public void UpdateSpoutDelayPerSpout()
    {
        if (SpoutDelayPerSpoutInput == null || SpoutDelayPerSpoutInput.text == string.Empty) { SpoutDelayPerSpout = 0f; return; }
        if (!float.TryParse(SpoutDelayPerSpoutInput.text, NumberStyles.Float, CultureInfo.InvariantCulture, out float v)) { SpoutDelayPerSpout = 0f; return; }
        SpoutDelayPerSpout = Mathf.Clamp(v, 0f, 300f);
        SpoutDelayPerSpoutInput.text = SpoutDelayPerSpout.ToString(CultureInfo.InvariantCulture);
    }
    public void UpdateSpoutDurationPerSpout()
    {
        if (SpoutDurationPerSpoutInput == null || SpoutDurationPerSpoutInput.text == string.Empty) { SpoutDurationPerSpout = -1f; return; }
        if (!float.TryParse(SpoutDurationPerSpoutInput.text, NumberStyles.Float, CultureInfo.InvariantCulture, out float v)) { SpoutDurationPerSpout = -1f; return; }
        SpoutDurationPerSpout = Mathf.Clamp(v, -1f, 600f);
        SpoutDurationPerSpoutInput.text = SpoutDurationPerSpout.ToString(CultureInfo.InvariantCulture);
    }
    public void UpdateSpoutVelocityX()
    {
        if (SpoutVelocityXInput == null || SpoutVelocityXInput.text == string.Empty) { SpoutVelocityX = -1; return; }
        if (!int.TryParse(SpoutVelocityXInput.text, out int v)) { SpoutVelocityX = -1; return; }
        SpoutVelocityX = Mathf.Clamp(v, -10, 10);
        SpoutVelocityXInput.text = SpoutVelocityX.ToString();
    }
    public void UpdateSpoutVelocityY()
    {
        if (SpoutVelocityYInput == null || SpoutVelocityYInput.text == string.Empty) { SpoutVelocityY = -1; return; }
        if (!int.TryParse(SpoutVelocityYInput.text, out int v)) { SpoutVelocityY = -1; return; }
        SpoutVelocityY = Mathf.Clamp(v, -10, 10);
        SpoutVelocityYInput.text = SpoutVelocityY.ToString();
    }

    public void ApplyWorldSize()
    {
        UpdateWorldWidth();
        UpdateWorldHeight();
        NewWorldGen.Instance.SetWorldWidth(EditorWorldWidth);
        NewWorldGen.Instance.SetWorldHeight(EditorWorldHeight);
        cellSpace.ResetLists();
        NewWorldGen.Instance.CreateTestingArea();
        cellSpace.ResetChunks();
        Debug.Log($"Applied world size: {EditorWorldWidth}x{EditorWorldHeight}");
    }

    public void ValidateLevelInputField()
    {
        if (LevelNumberText.text == string.Empty) LevelNumberText.text = "1";
        else if (Convert.ToInt32(LevelNumberText.text) <= 0) LevelNumberText.text = "1";
    }

    #endregion

    #region Drawing Tools

    private void DrawRectangle()
    {
        if (Input.GetMouseButtonDown(0))
        {
            if (DrawBoxPreview != null)
            {
                DrawBoxPreview.sizeDelta = Vector2.zero;
                DrawBoxPreview.gameObject.SetActive(true);
            }
            RectangeOrigin = Input.mousePosition;
            StartedDrawingRectangle = true;
        }
        else if (Input.GetMouseButton(0))
        {
            if (DrawBoxPreview != null)
            {
                var w = Input.mousePosition.x - RectangeOrigin.x;
                var h = Input.mousePosition.y - RectangeOrigin.y;
                DrawBoxPreview.anchoredPosition = RectangeOrigin + new Vector2(w / 2, h / 2);
                DrawBoxPreview.sizeDelta = new Vector2(Math.Abs(w), Math.Abs(h));
            }
        }
        else if (Input.GetMouseButtonUp(0) && StartedDrawingRectangle)
        {
            if (DrawBoxPreview != null)
            {
                DrawBoxPreview.sizeDelta = Vector2.zero;
                DrawBoxPreview.gameObject.SetActive(false);
            }
            StartedDrawingRectangle = false;

            int currentMouseX = Mathf.RoundToInt(Camera.main.ScreenToWorldPoint(Input.mousePosition).x);
            int currentMouseY = Mathf.RoundToInt(Camera.main.ScreenToWorldPoint(Input.mousePosition).y);
            int originX = Mathf.RoundToInt(Camera.main.ScreenToWorldPoint(RectangeOrigin).x);
            int originY = Mathf.RoundToInt(Camera.main.ScreenToWorldPoint(RectangeOrigin).y);

            for (int y = originY; y < originY + Math.Abs(originY - currentMouseY); y++)
            {
                for (int x = originX; x < originX + Mathf.Abs(originX - currentMouseX); x++)
                {
                    int posX = x;
                    int posY = y;
                    if (originY - currentMouseY > 0) posY = posY + 2 * (originY - posY);
                    if (originX - currentMouseX > 0) posX = posX + 2 * (originX - posX);
                    Particle particle = cellSpace.GetParticleAt(posX, posY);
                    if (particle == null) continue;
                    if (!SelectingNoDrawZone && !DeleteToolToggled) { if (particle is not EmptySpace) continue; }
                    if (SelectingNoDrawZone) { cellSpace.AddCoordinateToNoDrawZone(posX, posY); continue; }
                    if (DeleteToolToggled) { cellSpace.DeleteParticle(posX, posY); cellSpace.TryRemoveNoDrawZone(posX, posY); continue; }
                    cellSpace.SpawnParticleByType(NewWorldGen.Instance.GetSelectedPixel(), posX, posY);
                }
            }
        }
    }

    private void DrawBetweenTwoPoints()
    {
        if (Input.GetMouseButtonDown(0))
        {
            if (LinePosition1 == new Vector2(-1, -1))
                LinePosition1 = Input.mousePosition;
            else if (LinePosition2 == new Vector2(-1, -1))
            {
                LinePosition2 = Input.mousePosition;
                DrawingLine = true;
            }
        }
        if (DrawingLine)
        {
            Vector3 mp1 = Camera.main.ScreenToWorldPoint(LinePosition1);
            Vector3 mp2 = Camera.main.ScreenToWorldPoint(LinePosition2);
            cellSpace.IterateBetweenTwoPointsAndDrawSelected(
                Mathf.RoundToInt(mp1.x), Mathf.RoundToInt(mp1.y),
                Mathf.RoundToInt(mp2.x), Mathf.RoundToInt(mp2.y),
                NewWorldGen.Instance.GetSelectedPixel(), SelectingNoDrawZone, DeleteToolToggled);
            DrawingLine = false;
            LinePosition1 = new Vector2(-1, -1);
            LinePosition2 = new Vector2(-1, -1);
        }
    }

    private void DrawSpoutOnMouseClick()
    {
        if (!CreatingSpout) return;
        if (SpoutPreviewImage != null) Destroy(SpoutPreviewImage);
        Vector3 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        int mouseX = Mathf.RoundToInt(mousePos.x);
        int mouseY = Mathf.RoundToInt(mousePos.y);
        if (cellSpace.GetParticleAt(mouseX, mouseY) == null) return;
        SpoutPreviewImage = PopupImageController.Instance.SpawnPopupAtPoint(NewWorldGen.Instance.GetSelectedPixel(), mouseX, mouseY);
        if (Input.GetMouseButtonDown(0))
        {
            for (int i = -5; i <= 5; i++)
                for (int j = -5; j <= 5; j++)
                    if (!cellSpace.InBounds(mouseX + i, mouseY + j)) { Destroy(SpoutPreviewImage); CreatingSpout = false; return; }
            Particle particle = cellSpace.GetParticleAt(mouseX, mouseY);
            if (particle == null || particle is not EmptySpace) { CreatingSpout = false; return; }
            UpdateSpoutSpawnRate();
            UpdateSpoutDelayPerSpout();
            UpdateSpoutDurationPerSpout();
            UpdateSpoutVelocityX();
            UpdateSpoutVelocityY();
            PopupImages.Add(PopupImageController.Instance.SpawnPopupAtPoint(NewWorldGen.Instance.GetSelectedPixel(), mouseX, mouseY));
            SpoutList.Add(new Spout(mouseX, mouseY, NewWorldGen.Instance.GetSelectedPixel(), SpoutVelocityX, SpoutVelocityY, SpoutSpawnRate, SpoutDelayPerSpout, SpoutDurationPerSpout));
            CreatingSpout = false;
        }
    }

    private void DrawBucketOnMouseClick()
    {
        if (!CreatingBucket || DeleteToolToggled || SelectingNoDrawZone) return;
        ParticleType selectedType = NewWorldGen.Instance.GetSelectedPixel();
        if (selectedType == ParticleType.STONE || selectedType == ParticleType.WOOD || selectedType == ParticleType.VOID) return;
        Vector3 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        int mouseX = Mathf.RoundToInt(mousePos.x);
        int mouseY = Mathf.RoundToInt(mousePos.y);
        if (cellSpace.GetParticleAt(mouseX, mouseY) == null) return;
        if (!Bucket.SpawnBucketPreview(cellSpace, mouseX, mouseY, BucketWidth, BucketHeight)) { Bucket.DestroyAllPreviewImages(); return; }
        if (Input.GetMouseButtonDown(0))
        {
            Particle particle = cellSpace.GetParticleAt(mouseX, mouseY);
            if (particle == null || particle is not EmptySpace) { CreatingBucket = false; return; }
            Bucket.DestroyAllPreviewImages();
            Bucket.SpawnBucketPreview(cellSpace, mouseX, mouseY, BucketWidth, BucketHeight, true);
            BucketList.Add(new Bucket((mouseX, mouseY), (mouseX + BucketWidth, mouseY + BucketHeight), selectedType));
            CreatingBucket = false;
        }
    }

    private void DrawLevelTextOnMouseClick()
    {
        if (!CreatingLevelText) return;
        Vector3 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        int mouseX = Mathf.RoundToInt(mousePos.x);
        int mouseY = Mathf.RoundToInt(mousePos.y);
        if (cellSpace.GetParticleAt(mouseX, mouseY) == null)
        {
            if (DrawBoxPreview != null) DrawBoxPreview.gameObject.SetActive(false);
            return;
        }
        if (DrawBoxPreview != null)
        {
            DrawBoxPreview.gameObject.SetActive(true);
            DrawBoxPreview.anchoredPosition = Input.mousePosition;
            DrawBoxPreview.sizeDelta = ConvertWorldSizeToScreenSize(LevelTextWidth, LevelTextHeight);
        }
        if (!Input.GetMouseButtonDown(0)) return;
        string message = LevelTextMessageInput != null ? LevelTextMessageInput.text : string.Empty;
        if (string.IsNullOrWhiteSpace(message)) { Debug.LogWarning("Level text message is empty."); return; }
        int minX = mouseX - (LevelTextWidth / 2);
        int minY = mouseY - (LevelTextHeight / 2);
        for (int y = minY; y < minY + LevelTextHeight; y++)
            for (int x = minX; x < minX + LevelTextWidth; x++)
                if (!cellSpace.InBounds(x, y)) { Debug.LogWarning("Level text area is out of bounds."); return; }
        LevelTextData levelTextData = new LevelTextData(mouseX, mouseY, LevelTextWidth, LevelTextHeight, LevelTextDuration, message);
        LevelTextList.Add(levelTextData);
        SpawnLevelTextPreview(levelTextData);
        CreatingLevelText = false;
        if (DrawBoxPreview != null) DrawBoxPreview.gameObject.SetActive(false);
    }

    #endregion

    #region Delete Tools

    private void TryRemoveLevelTextAtMouse()
    {
        if (!Input.GetMouseButtonDown(0)) return;
        Vector3 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        int mouseX = Mathf.RoundToInt(mousePos.x);
        int mouseY = Mathf.RoundToInt(mousePos.y);
        for (int i = LevelTextPreviewEntries.Count - 1; i >= 0; i--)
        {
            LevelTextData data = LevelTextPreviewEntries[i].Data;
            int minX = data.PositionX - (data.Width / 2);
            int minY = data.PositionY - (data.Height / 2);
            if (mouseX < minX || mouseX > minX + data.Width - 1 || mouseY < minY || mouseY > minY + data.Height - 1) continue;
            if (LevelTextPreviewEntries[i].GameObject != null) DestroyImmediate(LevelTextPreviewEntries[i].GameObject);
            LevelTextPreviewEntries.RemoveAt(i);
            LevelTextList.Remove(data);
            Debug.Log("Removed level text.");
            return;
        }
    }

    private void TryRemoveSpoutAtMouse()
    {
        if (!Input.GetMouseButtonDown(0)) return;
        Vector3 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        int mouseX = Mathf.RoundToInt(mousePos.x);
        int mouseY = Mathf.RoundToInt(mousePos.y);
        for (int i = SpoutList.Count - 1; i >= 0; i--)
        {
            Spout spout = SpoutList[i];
            if (Math.Abs(mouseX - spout.PositionX) <= 3 && Math.Abs(mouseY - spout.PositionY) <= 3)
            {
                SpoutList.RemoveAt(i);
                if (i < PopupImages.Count && PopupImages[i] != null) { DestroyImmediate(PopupImages[i]); PopupImages.RemoveAt(i); }
                Debug.Log($"Removed spout at ({spout.PositionX}, {spout.PositionY}).");
                return;
            }
        }
    }

    private void TryRemoveBucketAtMouse()
    {
        if (!Input.GetMouseButtonDown(0)) return;
        Vector3 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        int mouseX = Mathf.RoundToInt(mousePos.x);
        int mouseY = Mathf.RoundToInt(mousePos.y);
        for (int i = BucketList.Count - 1; i >= 0; i--)
        {
            Bucket bucket = BucketList[i];
            if (bucket.IsInBoundsOfBucket(mouseX, mouseY))
            {
                for (int x = bucket.BotLeftX - 1; x <= bucket.TopRightX + 1; x++)
                    for (int y = bucket.BotLeftY; y <= bucket.TopRightY; y++)
                        if (x == bucket.BotLeftX - 1 || x == bucket.BotLeftX || x == bucket.TopRightX || x == bucket.TopRightX + 1 || y == bucket.BotLeftY || y == bucket.BotLeftY + 1)
                            cellSpace.DeleteParticle(x, y);
                BucketList.RemoveAt(i);
                Debug.Log($"Removed bucket at ({bucket.BotLeftX}, {bucket.BotLeftY}).");
                return;
            }
        }
    }

    #endregion

    #region Camera

    private void ControlCameraZoom()
    {
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (scroll < 0f) Camera.main.orthographicSize += 10;
        else if (scroll > 0f) Camera.main.orthographicSize -= 10;
    }

    private void ControlCameraPan()
    {
        if (Input.GetMouseButtonDown(1)) LastCameraPanPosition = Input.mousePosition;
        if (Input.GetMouseButton(1))
        {
            Vector3 delta = Input.mousePosition - LastCameraPanPosition;
            Camera.main.transform.Translate(-delta.x * PanSensitivity, -delta.y * PanSensitivity, 0);
            LastCameraPanPosition = Input.mousePosition;
        }
    }

    #endregion

    #region Helpers

    private Vector2 ConvertWorldSizeToScreenSize(int worldWidth, int worldHeight)
    {
        Vector3 screenOrigin = Camera.main.WorldToScreenPoint(Vector3.zero);
        Vector3 widthPoint = Camera.main.WorldToScreenPoint(new Vector3(worldWidth, 0, 0));
        Vector3 heightPoint = Camera.main.WorldToScreenPoint(new Vector3(0, worldHeight, 0));
        return new Vector2(Mathf.Max(20f, Mathf.Abs(widthPoint.x - screenOrigin.x)), Mathf.Max(20f, Mathf.Abs(heightPoint.y - screenOrigin.y)));
    }

    private void SpawnLevelTextPreview(LevelTextData levelTextData)
    {
        GameObject root = new GameObject($"LevelTextPreview ({levelTextData.PositionX}, {levelTextData.PositionY})");
        root.transform.position = new Vector3(levelTextData.PositionX, levelTextData.PositionY, 2f);
        GameObject area = new GameObject("Area");
        area.transform.SetParent(root.transform, false);
        SpriteRenderer areaRenderer = area.AddComponent<SpriteRenderer>();
        areaRenderer.sprite = CreateSinglePixelSprite();
        areaRenderer.color = new Color32(30, 30, 30, 90);
        area.transform.localScale = new Vector3(levelTextData.Width, levelTextData.Height, 1f);
        GameObject textChild = new GameObject("Text");
        textChild.transform.SetParent(root.transform, false);
        TextMesh textMesh = textChild.AddComponent<TextMesh>();
        textMesh.text = WrapTextForPreview(levelTextData.Message, levelTextData.Width);
        textMesh.fontSize = 64;
        textMesh.characterSize = 0.07f * Mathf.Max(0.8f, levelTextData.Width / 20f);
        textMesh.anchor = TextAnchor.MiddleCenter;
        textMesh.alignment = TextAlignment.Center;
        textMesh.color = new Color32(225, 225, 225, 255);
        LevelTextPreviewEntries.Add(new LevelTextPreviewEntry { Data = levelTextData, GameObject = root });
    }

    private string WrapTextForPreview(string text, int width)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        int charsPerLine = Mathf.Clamp((int)(width * 1.6f), 8, 120);
        string[] words = text.Replace("\r", " ").Replace("\n", " ").Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0) return string.Empty;
        string currentLine = string.Empty;
        List<string> lines = new List<string>();
        for (int i = 0; i < words.Length; i++)
        {
            if (currentLine.Length == 0) { currentLine = words[i]; continue; }
            if ((currentLine.Length + 1 + words[i].Length) <= charsPerLine) currentLine += " " + words[i];
            else { lines.Add(currentLine); currentLine = words[i]; }
        }
        if (currentLine.Length > 0) lines.Add(currentLine);
        return string.Join("\n", lines);
    }

    private Sprite CreateSinglePixelSprite()
    {
        if (cachedPreviewPixelSprite != null) return cachedPreviewPixelSprite;
        Texture2D texture = Texture2D.whiteTexture;
        cachedPreviewPixelSprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
        return cachedPreviewPixelSprite;
    }

    // Called from NewWorldGen when a particle is selected from the palette
    public void ChangeCurrentlySelectedImage()
    {
        SelectingNoDrawZone = false;
        CreatingBucket = false;
        CreatingSpout = false;
        CreatingLevelText = false;
        DeleteToolToggled = false;
        if (DrawBoxPreview != null) DrawBoxPreview.gameObject.SetActive(false);
        if (CurrentlySelectedImage != null)
        {
            ParticleType selected = NewWorldGen.Instance.GetSelectedPixel();
            CurrentlySelectedImage.color = ParticleColors.GetPrimaryColor(selected);
        }
    }

    public void SetCellAutoAndCellSpace()
    {
        cellSpace = CellSpace.Instance;
    }

    public void ResetLevelEditor()
    {
        ParticleList = new ParticleType[NewWorldGen.Instance.GetHeight(), NewWorldGen.Instance.GetWidth()];
        BucketList = new List<Bucket>();
        SpoutList = new List<Spout>();
        LevelTextList = new List<LevelTextData>();
        NoDrawZones = new bool[NewWorldGen.Instance.GetHeight(), NewWorldGen.Instance.GetWidth()];
        Bucket.DestroyAllPreviewImages(true);
        Destroy(SpoutPreviewImage);
        SpoutPreviewImage = null;
        CreatingLevelText = false;
        if (DrawBoxPreview != null) DrawBoxPreview.gameObject.SetActive(false);
        for (int i = 0; i < PopupImages.Count; i++) DestroyImmediate(PopupImages[i]);
        PopupImages = new List<GameObject>();
        for (int i = 0; i < LevelTextPreviewEntries.Count; i++)
            if (LevelTextPreviewEntries[i].GameObject != null) DestroyImmediate(LevelTextPreviewEntries[i].GameObject);
        LevelTextPreviewEntries = new List<LevelTextPreviewEntry>();
    }
}

    #endregion
