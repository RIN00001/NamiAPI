using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif

/// <summary>Runtime-built uGUI presentation. All gameplay decisions live in the managers.</summary>
public partial class UIManager : MonoBehaviour
{
    static readonly Color Ink = Hex("0D172B"), Card = Hex("203553"), Muted = Hex("B8C9DC"),
        Cream = Hex("FFF5DA"), Blue = Hex("265DA2"), Green = Hex("4BD4A3"), Red = Hex("E94B55");
    static readonly Color Panel = Hex("172842"), Raised = Hex("304767"), Cyan = Hex("71EBE6");
    const string LanguagePreferenceKey = "NamiLanguageIndonesian";
    static readonly Dictionary<Vector2Int, Sprite> barSprites = new Dictionary<Vector2Int, Sprite>();

    GameManager game;
    RectTransform canvas, overlay, sheet, hud;
    Font font;
    TMP_FontAsset tmpFont;
    Sprite officePreview, riverSnapshot, riverDrying, riverDrought, waterIcon, happinessIcon, socialIcon, logo;
    MachineController spring, tidal;
    NamiBootstrap scene;
    PlayerInteraction controls;
    GamePhase lastPhase = (GamePhase)(-1);
    bool built, lastPaused, promptOpen, useIndonesian;
    RectTransform workstationHighlightLayer;
    RectTransform[] workstationHighlightFrames;
    RectTransform[][] workstationHighlightEdges;
    bool[] workstationHighlightVisible;
    public bool UseIndonesian => useIndonesian;
    public bool BlocksWorldInput => !built || overlay.gameObject.activeSelf;
    string L(string english, string indonesian) => useIndonesian ? indonesian : english;
    readonly Dictionary<string, Sprite> pictures = new Dictionary<string, Sprite>();

    Sprite StoryArt(string key)
    {
        if (!pictures.TryGetValue(key, out var picture))
        {
            var tex = Resources.Load<Texture2D>("NamiArt/Story/" + key);
            if (tex == null) return null;
            picture = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Vector2.one * .5f, 100f, 0, SpriteMeshType.FullRect);
            pictures.Add(key, picture);
        }
        return picture;
    }

    Sprite GuestArt(CustomerController guest)
    {
        var art = StoryArt(NamiWorld.CustomerVariantFor(guest.Prompt.customerName) == 0 ? "NPC1" : "NPC2");
        return art != null ? art : guest.Portrait;
    }

    public void ConfigureArtwork(Font pixelFont, TMP_FontAsset pixelTmpFont, Sprite office, Sprite river, Sprite dryingRiver,
        Sprite droughtRiver, Sprite waterSprite, Sprite happinessSprite, Sprite socialSprite, Sprite logoSprite,
        Sprite englishToggle, Sprite indonesianToggle)
    {
        font = pixelFont;
        tmpFont = pixelTmpFont;
        officePreview = office;
        riverSnapshot = river;
        riverDrying = dryingRiver;
        riverDrought = droughtRiver;
        waterIcon = waterSprite;
        happinessIcon = happinessSprite;
        socialIcon = socialSprite;
        logo = logoSprite;
    }

    public void Build(GameManager manager)
    {
        if (built) return;
        useIndonesian = PlayerPrefs.GetInt(LanguagePreferenceKey, useIndonesian ? 1 : 0) != 0;
        game = manager;
        if (font == null) Debug.LogError("NAMI UI requires the Pixelify Sans font from Assets/Font.");
        var c = new GameObject("NAMI Interface", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvasTransform = c.GetComponent<RectTransform>();
        c.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

        var scaler = c.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1400, 800);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        canvas = new GameObject("NAMI Layout", typeof(RectTransform)).GetComponent<RectTransform>();
        canvas.SetParent(canvasTransform, false);
        canvas.anchorMin = canvas.anchorMax = canvas.pivot = new Vector2(.5f, .5f);
        canvas.sizeDelta = new Vector2(1400, 800);
        if (FindAnyObjectByType<EventSystem>() == null)
        {
            var events = new GameObject("UI Event System", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            events.AddComponent<InputSystemUIInputModule>();
#else
            events.AddComponent<StandaloneInputModule>();
#endif
        }
        foreach (var machine in FindObjectsByType<MachineController>(FindObjectsInactive.Include))
            if (machine.Type == MachineType.Spring) spring = machine; else tidal = machine;

        scene = FindAnyObjectByType<NamiBootstrap>(FindObjectsInactive.Include);
        controls = FindAnyObjectByType<PlayerInteraction>(FindObjectsInactive.Include);
        BuildWorkstationHighlightLayer();
        BuildShiftHud();
        overlay = Box(canvasTransform, "Curtain", 0, 0, 0, 0, Ink);
        overlay.anchorMin = Vector2.zero;
        overlay.anchorMax = overlay.pivot = Vector2.one;
        overlay.offsetMin = overlay.offsetMax = Vector2.zero;
        overlay.GetComponent<Image>().raycastTarget = true;
        SetupInput();
        built = true;
        Refresh();
    }

    public void Refresh()
    {
        if (!built || game == null) return;
        if (game.Phase == lastPhase && game.IsPaused == lastPaused) return;
        if (lastPhase != game.Phase) messageUntil = 0;
        if (!game.IsPaused) finishingPractice = false;
        lastPhase = game.Phase;
        lastPaused = game.IsPaused;
        promptOpen = false;
        ticket = null;
        DrawScreen();
    }

    void Update()
    {
        if (!built) return;
#if ENABLE_INPUT_SYSTEM
        bool escape = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
        bool map = Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame;
#else
        bool escape = Input.GetKeyDown(KeyCode.Escape);
        bool map = Input.GetKeyDown(KeyCode.Tab);
#endif

        if (map && game.IsGameplayActive && !BlocksWorldInput && scene != null) scene.Overview = !scene.Overview;
        if (escape && backAction != null) { backAction(); return; }
        if (escape && game.IsTutorialRun && finishingPractice) { FinishTutorial(); return; }
        if (escape)
        {
            if (promptOpen) OnClosePromptDetail();
            else if (secondary) DrawScreen();
            else if (game.IsPaused) game.Resume();
            else if (game.IsGameplayActive) game.Pause();
        }
        if (game.IsGameplayActive)
        {
            TickWorkbench();
            UpdateWorkstationHighlights();
            TickShiftHud();
        }
        if (!escape) Navigate();
        if (game.Phase == GamePhase.MainMenu && !secondary) TickMenu();
    }

    bool secondary;

    void DrawScreen()
    {
        backAction = null;
        preferred = null;
        secondary = false;
        if (landscape != null) landscape.gameObject.SetActive(false);
        bool playing = game.Phase == GamePhase.Playing;
        hud.gameObject.SetActive(playing);
        overlay.gameObject.SetActive(!playing || game.IsPaused);
        if (game.IsPaused) { DrawPause(); return; }
        if (playing)
        {
            if (sheet != null) Destroy(sheet.gameObject);
            sheet = null;
            // Resume an externally paused offer without charging or accepting it.
            if (game.prompts.OfferedCustomer != null) ShowPromptDetail(game.prompts.OfferedCustomer.Prompt);
            return;
        }
        switch (game.Phase)
        {
            case GamePhase.MainMenu: DrawMainMenu(); break;
            case GamePhase.VisualNovel: DrawVisualNovel(); break;
            case GamePhase.Briefing: DrawBriefing(); break;
            case GamePhase.ShiftSummary: DrawSummary(); break;
            case GamePhase.Ending: DrawEnding(); break;
        }
    }

    void OpenSheet(string name, Vector2 size, Color background, Color surface)
    {
        preferred=null;
        backAction=null;
        if (sheet != null) { sheet.gameObject.SetActive(false); Destroy(sheet.gameObject); }
        overlay.gameObject.SetActive(true);
        overlay.GetComponent<Image>().color = background;
        sheet = Box(overlay, name, 0, 0, size.x, size.y, surface);
        sheet.anchorMin = sheet.anchorMax = sheet.pivot = new Vector2(.5f, .5f);
        sheet.anchoredPosition = Vector2.zero;
    }

    void PrepareFullScreen(string name, Color backdrop)
    {
        OpenSheet(name, new Vector2(1400, 800), backdrop, Color.clear);
    }

    void ClearSheet()
    {
        if (duskTint != null) duskTint.alpha = .34f;
        OpenSheet("Dialog", new Vector2(700, 660), game.Phase==GamePhase.MainMenu ? Ink : new Color(.02f, .05f, .11f, .78f), Panel);
        StartUiRoutine(PopIn(sheet, .16f, .95f));
    }

    public void HideMachineSelection() { if (built && !promptOpen && game.IsGameplayActive) DrawScreen(); }
    public void OnNewRun() => game.NewRun();
    public void OnContinue() => game.ContinueRun();
    public void OnStartShift() => game.StartShift();
    public void OnPause() => game.Pause();
    public void OnResume() => game.Resume();
    public void OnNextDay() => game.NextDayOrEnding();
    public void OnRestartShift() => game.RestartShift();
    public void OnBackToMenu() => game.BackToMainMenu();

    void OnDestroy()
    {
        if (navEvents != null) navEvents.sendNavigationEvents = wasNavigating;
        foreach (var picture in pictures.Values) if (picture != null) Destroy(picture);
        pictures.Clear();
    }

    void FinishTutorial()
    {
        if (game.IsTutorialRun) game.EndTutorialRun();
    }

    void StartUiRoutine(IEnumerator routine)
    {
        if (isActiveAndEnabled) StartCoroutine(routine);
    }

    IEnumerator PopIn(RectTransform target, float duration, float fromScale)
    {
        if (target == null) yield break;
        CanvasGroup group = target.GetComponent<CanvasGroup>();
        if (group == null) group = target.gameObject.AddComponent<CanvasGroup>();
        for (float t = 0f; t < duration && target != null; t += Time.unscaledDeltaTime)
        {
            float k = NamiArt.EaseOutBack(t / duration);
            group.alpha = Mathf.Clamp01(t / (duration * .7f));
            target.localScale = Vector3.one * Mathf.LerpUnclamped(fromScale, 1f, k);
            yield return null;
        }
        if (target != null) { group.alpha = 1f; target.localScale = Vector3.one; }
    }

    internal Sprite CurrentRiverSnapshot()
    {
        if (game == null || game.resources == null) return riverSnapshot;
        if (game.resources.Water < 30 && riverDrought != null) return riverDrought;
        if (game.resources.Water < 60 && riverDrying != null) return riverDrying;
        return riverSnapshot;
    }
    void ImageArt(Transform parent, string name, Sprite sprite, float x, float y, float width, float height)
    {
        var imageRect = Box(parent, name, x, y, width, height, Color.white);
        var image = imageRect.GetComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        if (sprite == null) image.color = Raised;
    }

    void BuildWorkstationHighlightLayer()
    {
        workstationHighlightLayer = new GameObject("Workstation drop highlight layer", typeof(RectTransform))
            .GetComponent<RectTransform>();
        workstationHighlightLayer.SetParent(canvas, false);
        Position(workstationHighlightLayer, 0f, 0f, 1400f, 800f);
        int count = game != null && game.spawner != null && game.spawner.workstationHighlightCenters != null
            ? game.spawner.workstationHighlightCenters.Length : 0;
        workstationHighlightFrames = new RectTransform[count];
        workstationHighlightEdges = new RectTransform[count][];
        workstationHighlightVisible = new bool[count];
        for (int i = 0; i < count; i++)
        {
            workstationHighlightFrames[i] = Box(workstationHighlightLayer, "Workstation drop zone " + (i + 1),
                0f, 0f, 100f, 100f, Color.clear);
            workstationHighlightFrames[i].GetComponent<Image>().raycastTarget = false;
            workstationHighlightEdges[i] = CreateTutorialFrame(workstationHighlightFrames[i], "Drop zone " + (i + 1));
            workstationHighlightFrames[i].gameObject.SetActive(false);
        }
    }

    public void SetWorkstationDropHighlight(int index, bool visible)
    {
        if (workstationHighlightVisible == null || index < 0 || index >= workstationHighlightVisible.Length) return;
        workstationHighlightVisible[index] = visible;
        if (workstationHighlightFrames[index] != null)
            workstationHighlightFrames[index].gameObject.SetActive(visible);
    }

    void UpdateWorkstationHighlights()
    {
        if (workstationHighlightFrames == null || game == null || game.spawner == null) return;
        Vector2[] centers = game.spawner.workstationHighlightCenters;
        Vector2[] sizes = game.spawner.workstationHighlightSizes;
        if (centers == null || sizes == null) return;
        for (int i = 0; i < workstationHighlightFrames.Length; i++)
        {
            if (!workstationHighlightVisible[i] || i >= centers.Length || i >= sizes.Length) continue;
            Vector2 center = centers[i];
            Vector2 size = sizes[i];
            var bounds = new Bounds(new Vector3(center.x, center.y, 0f), new Vector3(size.x, size.y, 0f));
            PositionWorldBoundsHighlight(workstationHighlightFrames[i], bounds, 5f);
            UpdateTutorialFrame(workstationHighlightFrames[i], workstationHighlightEdges[i]);
        }
    }

    RectTransform[] CreateTutorialFrame(RectTransform parent, string label)
    {
        var edges = new RectTransform[4];
        for (int i = 0; i < edges.Length; i++)
        {
            edges[i] = Box(parent, label + " edge " + i, 0, 0, 0, 0, new Color32(56, 255, 244, 255));
            edges[i].GetComponent<Image>().raycastTarget = false;
        }
        return edges;
    }

    void UpdateTutorialFrame(RectTransform frame, RectTransform[] edges)
    {
        if (frame == null || edges == null || edges.Length != 4) return;
        float width = frame.rect.width;
        float height = frame.rect.height;
        float pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * 5.2f);
        float thickness = Mathf.Min(6f + pulse * 1.5f, Mathf.Min(width, height) * .18f);
        Color edgeColor = Color.Lerp(new Color32(56, 255, 244, 255), new Color32(255, 234, 82, 255), pulse * .42f);
        for (int i = 0; i < edges.Length; i++)
            if (edges[i] != null) edges[i].GetComponent<Image>().color = edgeColor;
        Position(edges[0], 0f, 0f, width, thickness);
        Position(edges[1], 0f, height - thickness, width, thickness);
        Position(edges[2], 0f, thickness, thickness, Mathf.Max(0f, height - thickness * 2f));
        Position(edges[3], width - thickness, thickness, thickness, Mathf.Max(0f, height - thickness * 2f));
    }

    void PositionWorldBoundsHighlight(RectTransform highlight, Bounds bounds, float padding)
    {
        Camera worldCamera = Camera.main;
        if (worldCamera == null) return;
        Vector3 min = bounds.min;
        Vector3 max = bounds.max;
        Vector3[] worldCorners =
        {
            new Vector3(min.x, min.y, 0f), new Vector3(min.x, max.y, 0f),
            new Vector3(max.x, max.y, 0f), new Vector3(max.x, min.y, 0f)
        };
        Vector3[] screenCorners = new Vector3[worldCorners.Length];
        for (int i = 0; i < worldCorners.Length; i++)
            screenCorners[i] = worldCamera.WorldToScreenPoint(worldCorners[i]);
        PositionScreenProjectedHighlight(highlight, screenCorners, padding);
    }

    void PositionScreenProjectedHighlight(RectTransform highlight, Vector3[] screenCorners, float padding)
    {
        RectTransform parent = highlight != null ? highlight.parent as RectTransform : null;
        if (parent == null || screenCorners == null) return;
        float minX = float.MaxValue, maxX = float.MinValue;
        float minY = float.MaxValue, maxY = float.MinValue;
        for (int i = 0; i < screenCorners.Length; i++)
        {
            Vector2 localPoint;
            if (screenCorners[i].z < 0f || !TryScreenPointToLayer(parent, screenCorners[i], out localPoint)) return;
            minX = Mathf.Min(minX, localPoint.x);
            maxX = Mathf.Max(maxX, localPoint.x);
            minY = Mathf.Min(minY, localPoint.y);
            maxY = Mathf.Max(maxY, localPoint.y);
        }
        Position(highlight, minX - padding, -maxY - padding,
            maxX - minX + padding * 2f, maxY - minY + padding * 2f);
    }

    static bool TryScreenPointToLayer(RectTransform layer, Vector3 screenPoint, out Vector2 localPoint)
    {
        localPoint = Vector2.zero;
        return layer != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(
            layer, new Vector2(screenPoint.x, screenPoint.y), null, out localPoint);
    }
    static Color Hex(string s) { ColorUtility.TryParseHtmlString("#" + s, out var c); return c; }
    RectTransform Box(Transform parent, string name, float x, float y, float w, float h, Color color)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);
        var rect = obj.GetComponent<RectTransform>(); Position(rect, x, y, w, h);
        Image image = obj.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        image.preserveAspect = true;
        return rect;
    }
    static void Position(RectTransform r, float x, float y, float w, float h)
    {
        r.anchorMin = r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(0, 1);
        r.anchoredPosition = new Vector2(x, -y); r.sizeDelta = new Vector2(w, h);
    }
    TMP_Text Label(Transform parent, string text, float x, float y, float w, float h, int size, Color color, FontStyle style = FontStyle.Normal)
    {
        var obj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI)); obj.transform.SetParent(parent, false);
        Position(obj.GetComponent<RectTransform>(), x, y, w, h);
        var label = obj.GetComponent<TextMeshProUGUI>();
        label.font = tmpFont;
        label.text = text;
        label.fontSize = size;
        label.fontStyle = style == FontStyle.Bold ? FontStyles.Bold : FontStyles.Normal;
        label.characterSpacing = 0f;
        label.color = color;
        label.raycastTarget = false;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.overflowMode = TextOverflowModes.Truncate;
        return label;
    }

    Image Bar(Transform parent, string name, float x, float y, float w, float h, Color color)
    {
        var bg = Box(parent, name, x, y, w, h, Hex("354151"));
        var fill = Box(bg, "Fill", 0, 0, w, h, color).GetComponent<Image>();
        Vector2Int spriteSize = new Vector2Int(Mathf.Max(1, Mathf.RoundToInt(w)), Mathf.Max(1, Mathf.RoundToInt(h)));
        if (!barSprites.TryGetValue(spriteSize, out Sprite barSprite))
        {
            var texture = new Texture2D(spriteSize.x, spriteSize.y, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color[spriteSize.x * spriteSize.y];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            barSprite = Sprite.Create(texture, new Rect(0, 0, spriteSize.x, spriteSize.y), Vector2.one * .5f, 100f);
            barSprites.Add(spriteSize, barSprite);
        }
        fill.sprite = barSprite;
        fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal; fill.raycastTarget = false;
        return fill;
    }
    Button Action(Transform parent, string text, float x, float y, float w, float h, Color color, UnityEngine.Events.UnityAction callback, bool tap = true)
    {
        var frame = Box(parent, text + " frame", x, y, w, h, Hex("091527"));
        var box = Box(frame, text + " surface", 3, 3, w - 6, h - 6, color);
        var button = box.gameObject.AddComponent<Button>();
        var colors = button.colors;
        colors.highlightedColor = new Color(1.35f,1.35f,1.35f);
        colors.pressedColor = new Color(.8f,.8f,.8f);
        colors.disabledColor = new Color(.45f,.45f,.45f,.55f);
        colors.fadeDuration=.1f;
        button.colors=colors;
        button.targetGraphic = box.GetComponent<Image>();
        button.targetGraphic.raycastTarget = true;
        if (tap && game.Sound != null) button.onClick.AddListener(game.Sound.Tap);
        button.onClick.AddListener(callback);
        var label = Label(box, text, 10, 0, w - 26, h - 6, 22, Cream, FontStyle.Bold);
        label.alignment = TextAlignmentOptions.Center;
        return button;
    }
}
