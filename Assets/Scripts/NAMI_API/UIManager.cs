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
public class UIManager : MonoBehaviour
{
    static readonly Color Ink = Hex("18161B"), Card = Hex("2B222B"), Muted = Hex("C8C1CA"),
        Cream = Hex("F8F4F8"), Blue = Hex("3F7ED7"), Green = Hex("42A456"), Red = Hex("E94B55");
    static readonly Color Panel = Hex("231F26"), Raised = Hex("403545"), Cyan = Hex("32C6D4");
    const string LanguagePreferenceKey = "NamiLanguageIndonesian";
    static readonly Dictionary<Vector2Int, Sprite> barSprites = new Dictionary<Vector2Int, Sprite>();
    GameManager game;
    GameObject uiRoot;
    RectTransform canvas, sidebar, overlay, sheet, toastFrame;
    Image screenBackdrop;
    Font font;
    TMP_FontAsset tmpFont;
    Sprite officePreview, riverSnapshot, riverDrying, riverDrought, waterIcon, happinessIcon, socialIcon, logo;
    Sprite languageEnglish, languageIndonesian;
    TMP_Text day, water, happiness, social, request, instruction, patience, promptPatienceText, toast, progress, riverStatus, shiftClock;
    Image waterFill, happinessFill, socialFill, patienceFill, promptPatienceFill, riverArtwork;
    Image currentCardBackground, currentCustomerAvatar;
    TMP_Text currentQueueNumber;
    CustomerController currentConveyorCustomer;
    Image[] upcomingAvatars;
    TMP_Text[] upcomingNumbers, upcomingTitles;
    Button[] upcomingButtons;
    CustomerController[] queuedCustomers;
    readonly List<CustomerController> waitingQueue = new List<CustomerController>();
    Button promptCard, pauseButton, promptSpringButton, promptTidalButton, promptRejectButton;
    Image promptReservoirBadge;
    TMP_Text promptReservoirText;
    MachineController spring, tidal, tutorialSelectedMachine;
    GamePhase lastPhase = (GamePhase)(-1);
    bool lastPaused, built, promptOpen;
    bool tutorialVisible, tutorialComplete, tutorialJobStarted, tutorialFinishing;
    bool tutorialStepInitialized;
    int tutorialStep = -1;
    int tutorialPendingStep = -1;
    int tutorialResolvedAtStart;
    float tutorialTransitionUntil;

    RectTransform workstationHighlightLayer;
    RectTransform[] workstationHighlightFrames;
    RectTransform[][] workstationHighlightEdges;
    bool[] workstationHighlightVisible;
    RectTransform tutorialHighlight, tutorialSecondaryHighlight, tutorialPanel, tutorialLayer, tutorialCallout;
    RectTransform[] tutorialHighlightEdges, tutorialSecondaryHighlightEdges;
    PlayerMovement tutorialPlayer;
    TMP_Text tutorialText, tutorialCalloutText;
    Button tutorialSkipButton, tutorialFinishButton;
    Coroutine promptSlideRoutine;
    int dialogueIndex;
    string message = "";
    float messageUntil;
    bool useIndonesian;
    int reactionIndex;

    // Hands, reaction, banner, transitions and the prompt workbench.
    RectTransform reactionPanel, bannerFrame;
    CanvasGroup reactionGroup, bannerGroup, faderGroup, toastGroup;
    Image reactionAvatar;
    TMP_Text reactionTitle, reactionBody, reactionStats, reactionLesson;
    TMP_Text bannerTitle, bannerSubtitle;
    float reactionShownAt = -100f, reactionUntil = -100f, bannerShownAt = -100f, bannerUntil = -100f;
    readonly Image[] handBacks = new Image[2], handIcons = new Image[2];
    readonly TMP_Text[] handLabels = new TMP_Text[2];
    readonly Button[] handDiscards = new Button[2];
    readonly PromptJob[] handJobs = new PromptJob[2];
    Image[] upcomingPatience;
    Image riverFx;
    SpriteAnimator riverFxAnimator;
    int riverFxMode = -1;
    Coroutine transitionRoutine, typewriterRoutine;
    TMP_Text storyTextRef;
    float toastShownAt = -100f;
    string lastToast = "";
    PromptStyle? selectedStyle;
    PromptVariant[] currentVariants;
    Button[] variantButtons;
    Image[] variantFrames;
    RectTransform variantArea;
    TMP_Text workbenchHint;
    CustomerController workbenchCustomer;

    public bool UseIndonesian => useIndonesian;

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
        languageEnglish = englishToggle;
        languageIndonesian = indonesianToggle;
    }

    public void Build(GameManager manager)
    {
        if (built) return;
        useIndonesian = PlayerPrefs.GetInt(LanguagePreferenceKey, useIndonesian ? 1 : 0) != 0;
        game = manager;
        if (font == null) Debug.LogError("NAMI UI requires the Pixelify Sans font from Assets/Font.");
        var c = new GameObject("NAMI Interface", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        uiRoot = c;
        var canvasTransform = c.GetComponent<RectTransform>();
        c.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var backdropObject = new GameObject("Full-screen backdrop", typeof(RectTransform), typeof(Image));
        backdropObject.transform.SetParent(canvasTransform, false);
        var backdropRect = backdropObject.GetComponent<RectTransform>();
        backdropRect.anchorMin = Vector2.zero;
        backdropRect.anchorMax = Vector2.one;
        backdropRect.offsetMin = backdropRect.offsetMax = Vector2.zero;
        screenBackdrop = backdropObject.GetComponent<Image>();
        screenBackdrop.color = Ink;
        screenBackdrop.preserveAspect = true;
        screenBackdrop.raycastTarget = false;
        var scaler = c.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        // Keep the complete four-column layout inside the screen on narrower aspect ratios.
        scaler.matchWidthOrHeight = 0f;
        canvas = new GameObject("NAMI Layout", typeof(RectTransform)).GetComponent<RectTransform>();
        canvas.SetParent(canvasTransform, false);
        canvas.anchorMin = canvas.anchorMax = canvas.pivot = new Vector2(.5f, .5f);
        canvas.sizeDelta = new Vector2(1400, 800);
        canvas.localScale = Vector3.one * 1.35f;
        foreach (TMP_Text label in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include))
            if (tmpFont != null) label.font = tmpFont;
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

        // Gameplay layout: conveyor | NAMI Core world | river | operations.
        sidebar = Box(canvas, "CONVEYOR", 0, 0, 180, 800, Panel);
        Box(sidebar, "Conveyor border", 4, 4, 172, 792, Ink);
        Label(sidebar, "CONVEYOR", 14, 17, 150, 28, 20, Cream, FontStyle.Bold);
        var promptCardSurface = Box(sidebar, "Conveyor prompt card", 14, 58, 152, 88, Raised);
        currentCardBackground = promptCardSurface.GetComponent<Image>();
        promptCard = promptCardSurface.gameObject.AddComponent<Button>();
        promptCard.targetGraphic = currentCardBackground;
        promptCard.onClick.AddListener(OnTapPromptCard);
        currentQueueNumber = Label(promptCardSurface, "", 7, 4, 36, 18, 11, Cyan, FontStyle.Bold);
        currentCustomerAvatar = Avatar(promptCardSurface, "Current customer avatar", 7, 25, 34, 40);
        request = Label(promptCardSurface, "Waiting for a customer", 48, 9, 96, 54, 13, Cream, FontStyle.Bold);
        request.alignment = TextAlignmentOptions.MidlineLeft;
        request.characterSpacing = 0f;
        request.enableAutoSizing = true;
        request.fontSizeMin = 8;
        request.fontSizeMax = 13;
        request.textWrappingMode = TextWrappingModes.Normal;
        request.margin = Vector4.zero;
        patience = Label(sidebar, "Patience", 14, 148, 150, 20, 12, Muted);
        patienceFill = Bar(sidebar, "Patience", 14, 169, 150, 9, Green);
        upcomingAvatars = new Image[7];
        upcomingNumbers = new TMP_Text[7];
        upcomingTitles = new TMP_Text[7];
        upcomingButtons = new Button[7];
        queuedCustomers = new CustomerController[7];
        upcomingPatience = new Image[7];
        for (int i = 0; i < upcomingAvatars.Length; i++)
        {
            var slot = Box(sidebar, "Queue slot " + (i + 2), 14, 199 + i * 48, 152, 34, Hex("3A3942"));
            upcomingAvatars[i] = Avatar(slot, "Customer avatar", 6, 5, 24, 24);
            upcomingNumbers[i] = Label(slot, "", 36, 2, 28, 14, 10, Cyan, FontStyle.Bold);
            upcomingTitles[i] = Label(slot, "", 36, 16, 110, 15, 9, Muted);
            upcomingButtons[i] = slot.gameObject.AddComponent<Button>();
            upcomingButtons[i].targetGraphic = slot.GetComponent<Image>();
            upcomingPatience[i] = Box(slot, "Patience strip", 0, 31, 152, 3, Green).GetComponent<Image>();
            upcomingPatience[i].raycastTarget = false;
            int slotIndex = i;
            upcomingButtons[i].onClick.AddListener(() => OnTapQueuedCustomer(slotIndex));
        }
        // The room camera fills this widened center column; the river and status panels meet edge-to-edge.
        var river = Box(canvas, "Live river", 940, 0, 178, 800, Color.black);
        river.gameObject.AddComponent<RectMask2D>();
        ImageArt(river, "River artwork", riverSnapshot, 0, 0, 178, 800);
        riverArtwork = river.Find("River artwork").GetComponent<Image>();
        riverArtwork.preserveAspect = true;
        RectTransform riverRect = riverArtwork.rectTransform;
        float artAspect = riverSnapshot == null ? 178f / 800f : riverSnapshot.rect.width / riverSnapshot.rect.height;
        float artWidth = 178f, artHeight = 800f;
        if (artAspect > 178f / 800f) artWidth = 800f * artAspect;
        else artHeight = 178f / artAspect;
        riverRect.sizeDelta = new Vector2(artWidth, artHeight);
        riverRect.anchoredPosition = new Vector2((178f - artWidth) * .5f, (artHeight - 800f) * .5f);
        ImageArt(river, "River animation", null, 0, 0, 178, 800);
        riverFx = river.Find("River animation").GetComponent<Image>();
        riverFx.color = Color.white;
        riverFx.preserveAspect = true;
        riverFx.rectTransform.sizeDelta = riverRect.sizeDelta;
        riverFx.rectTransform.anchoredPosition = riverRect.anchoredPosition;
        riverFxAnimator = riverFx.gameObject.AddComponent<SpriteAnimator>();
        riverFxAnimator.unscaledTime = true;
        Box(river, "River header backing", 8, 14, 162, 40, Ink);
        riverStatus = Label(river, "RIVER · HEALTHY", 12, 21, 154, 25, 15, Cyan, FontStyle.Bold);
        riverStatus.characterSpacing = 1f;
        riverStatus.enableAutoSizing = true;
        riverStatus.fontSizeMin = 9;
        riverStatus.fontSizeMax = 15;
        Box(canvas, "River status divider", 1118, 0, 2, 800, Ink);
        var ops = Box(canvas, "Operations", 1120, 0, 280, 800, Panel);
        Box(ops, "Stats card", 8, 8, 262, 264, Card);
        day = Label(ops, "DAY 1 / 07", 25, 27, 220, 32, 22, Cyan, FontStyle.Bold);
        day.fontMaterial.SetFloat(ShaderUtilities.ID_FaceDilate, .12f);
        water = StatAt(ops, "Water", waterIcon, 82, Blue, out waterFill);
        happiness = StatAt(ops, "Happiness", happinessIcon, 138, Hex("F3D51F"), out happinessFill);
        social = StatAt(ops, "Social", socialIcon, 194, Hex("F3D51F"), out socialFill);
        Box(ops, "Hands and next step", 8, 282, 262, 358, Card);
        progress = Label(ops, "HANDS 0/2", 22, 296, 230, 28, 18, Cream, FontStyle.Bold);
        for (int i = 0; i < 2; i++)
        {
            var hand = Box(ops, "Hand " + (i + 1), 18, 332 + i * 76, 242, 68, Raised);
            handBacks[i] = hand.GetComponent<Image>();
            handBacks[i].raycastTarget = false;
            handIcons[i] = Avatar(hand, "Held item", 8, 10, 46, 46);
            handLabels[i] = Label(hand, "", 62, 5, 140, 58, 11, Cream);
            handLabels[i].characterSpacing = 0f;
            handLabels[i].enableAutoSizing = true;
            handLabels[i].fontSizeMin = 8;
            handLabels[i].fontSizeMax = 11;
            handLabels[i].alignment = TextAlignmentOptions.MidlineLeft;
            int handIndex = i;
            handDiscards[i] = Action(hand, "X", 202, 14, 36, 40, Red, () => OnDiscardHand(handIndex));
        }
        instruction = Label(ops, "Tap prompt card on the conveyor to read it.", 22, 494, 230, 136, 14, Muted);
        instruction.enableAutoSizing = true;
        instruction.fontSizeMin = 10;
        instruction.fontSizeMax = 14;
        instruction.characterSpacing = 1f;
        instruction.textWrappingMode = TextWrappingModes.Normal;
        Box(ops, "Shift clock backing", 8, 650, 194, 54, Card);
        shiftClock = Label(ops, "09:00 · Customer 1/4", 14, 663, 182, 28, 13, Cream, FontStyle.Bold);
        pauseButton = Action(ops, "||", 210, 650, 58, 54, Raised, OnPause);
        toastFrame = Box(canvas, "Toast notification", 260, 706, 560, 48, Ink);
        toast = Label(toastFrame, "", 8, 3, 544, 42, 13, Cream, FontStyle.Bold);
        toast.alignment = TextAlignmentOptions.Center;
        toastFrame.gameObject.SetActive(false);
        overlay = Box(canvas, "Screen overlay", 0, 0, 1280, 800, new Color(0f, 0f, 0f, .75f));
        overlay.anchorMin = Vector2.zero; overlay.anchorMax = Vector2.one;
        overlay.offsetMin = overlay.offsetMax = Vector2.zero;
        toastGroup = toastFrame.gameObject.AddComponent<CanvasGroup>();
        toastGroup.blocksRaycasts = false;
        BuildWorkstationHighlightLayer();
        BuildTutorialLayer();
        BuildReactionPanel();
        BuildBanner();
        BuildFader(canvasTransform);
        overlay.SetAsLastSibling();
        built = true;
        Refresh();
    }

    void BuildReactionPanel()
    {
        reactionPanel = Box(canvas, "Customer reaction (non-blocking)", 196, 588, 728, 154, new Color(.07f, .065f, .09f, .96f));
        reactionPanel.GetComponent<Image>().raycastTarget = false;
        reactionGroup = reactionPanel.gameObject.AddComponent<CanvasGroup>();
        reactionGroup.blocksRaycasts = false;
        reactionGroup.interactable = false;
        Box(reactionPanel, "Reaction accent", 0, 0, 728, 4, Cyan).GetComponent<Image>().raycastTarget = false;
        reactionAvatar = Avatar(reactionPanel, "Reaction avatar", 14, 16, 72, 90);
        reactionTitle = Label(reactionPanel, "", 100, 12, 610, 26, 16, Cyan, FontStyle.Bold);
        reactionBody = Label(reactionPanel, "", 100, 40, 610, 46, 13, Cream);
        reactionBody.characterSpacing = 0f;
        reactionBody.enableAutoSizing = true;
        reactionBody.fontSizeMin = 10;
        reactionBody.fontSizeMax = 13;
        reactionStats = Label(reactionPanel, "", 100, 86, 610, 22, 12, Hex("F3D51F"), FontStyle.Bold);
        reactionStats.characterSpacing = 1f;
        reactionLesson = Label(reactionPanel, "", 14, 112, 700, 38, 13, Hex("8BE8F0"), FontStyle.Bold);
        reactionLesson.characterSpacing = 0f;
        reactionLesson.enableAutoSizing = true;
        reactionLesson.fontSizeMin = 10;
        reactionLesson.fontSizeMax = 13;
        reactionGroup.alpha = 0f;
        reactionPanel.gameObject.SetActive(false);
    }

    void BuildBanner()
    {
        bannerFrame = Box(canvas, "Shift banner", 180, 300, 760, 120, new Color(.05f, .045f, .07f, .92f));
        bannerFrame.GetComponent<Image>().raycastTarget = false;
        bannerGroup = bannerFrame.gameObject.AddComponent<CanvasGroup>();
        bannerGroup.blocksRaycasts = false;
        Box(bannerFrame, "Banner top line", 0, 0, 760, 4, Cyan).GetComponent<Image>().raycastTarget = false;
        Box(bannerFrame, "Banner bottom line", 0, 116, 760, 4, Cyan).GetComponent<Image>().raycastTarget = false;
        bannerTitle = Label(bannerFrame, "", 20, 18, 720, 46, 32, Cream, FontStyle.Bold);
        bannerTitle.alignment = TextAlignmentOptions.Center;
        bannerSubtitle = Label(bannerFrame, "", 40, 68, 680, 44, 14, Hex("8BE8F0"));
        bannerSubtitle.alignment = TextAlignmentOptions.Center;
        bannerSubtitle.characterSpacing = 1f;
        bannerSubtitle.enableAutoSizing = true;
        bannerSubtitle.fontSizeMin = 10;
        bannerSubtitle.fontSizeMax = 14;
        bannerGroup.alpha = 0f;
        bannerFrame.gameObject.SetActive(false);
    }

    void BuildFader(RectTransform root)
    {
        var fader = new GameObject("Screen transition fader", typeof(RectTransform), typeof(Image));
        fader.transform.SetParent(root, false);
        var rect = fader.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        fader.GetComponent<Image>().color = Hex("0E0C11");
        faderGroup = fader.AddComponent<CanvasGroup>();
        faderGroup.alpha = 0f;
        faderGroup.blocksRaycasts = false;
        fader.transform.SetAsLastSibling();
    }

    /// <summary>Big title card across the office, e.g. "DAY 02 · SHIFT START".</summary>
    public void ShowBanner(string title, string subtitle)
    {
        if (!built || bannerFrame == null) return;
        bannerTitle.text = title;
        bannerSubtitle.text = string.IsNullOrEmpty(subtitle) ? "" : (useIndonesian ? "KIAT PROMPT · " : "PROMPT TIP · ") + subtitle;
        bannerShownAt = Time.unscaledTime;
        bannerUntil = bannerShownAt + (string.IsNullOrEmpty(subtitle) ? 1.6f : 3.4f);
        bannerFrame.gameObject.SetActive(true);
        bannerFrame.SetAsLastSibling();
        overlay.SetAsLastSibling();
    }

    void UpdateBanner()
    {
        if (bannerFrame == null || !bannerFrame.gameObject.activeSelf) return;
        float now = Time.unscaledTime;
        float inT = Mathf.Clamp01((now - bannerShownAt) / .35f);
        float outT = Mathf.Clamp01((bannerUntil - now) / .35f);
        bannerGroup.alpha = Mathf.Min(inT, outT);
        float slide = (1f - NamiArt.EaseOutBack(inT)) * -140f + (1f - outT) * 140f;
        bannerFrame.anchoredPosition = new Vector2(180f + slide, -300f);
        if (now >= bannerUntil) bannerFrame.gameObject.SetActive(false);
    }

    TMP_Text StatAt(Transform parent, string title, Sprite icon, float y, Color color, out Image fill)
    {
        ImageArt(parent, title + " icon", icon, 27, y + 1, 34, 34);
        Label(parent, title, 82, y, 116, 20, 14, Cream, FontStyle.Bold);
        var value = Label(parent, "100%", 204, y, 52, 20, 14, Cream, FontStyle.Bold);
        value.alignment = TextAlignmentOptions.MidlineRight;
        fill = Bar(parent, title, 82, y + 25, 172, 10, color);
        return value;
    }

    TMP_Text Stat(string title, float y, Color color, out Image fill)
    {
        Label(sidebar, title, 26, y, 250, 18, 11, Muted, FontStyle.Bold);
        var value = Label(sidebar, "100", 292, y - 3, 86, 24, 20, color, FontStyle.Bold);
        value.alignment = TextAlignmentOptions.MidlineRight;
        fill = Bar(sidebar, title, 26, y + 29, 352, 6, color);
        return value;
    }

    void Update()
    {
        if (!built) return;
        FitLayoutToScreen();
#if ENABLE_INPUT_SYSTEM
        bool escape = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        bool escape = Input.GetKeyDown(KeyCode.Escape);
#endif
        if (escape && game.Phase == GamePhase.Playing) { if (game.IsPaused) OnResume(); else OnPause(); }
        UpdateWorkstationHighlights();
        UpdateHUD();
        UpdateBanner();
        UpdateReactionPanel();
        UpdateToast();
    }

    void UpdateToast()
    {
        if (toastFrame == null || toastGroup == null) return;
        bool show = Time.unscaledTime < messageUntil;
        if (!show) { toastFrame.gameObject.SetActive(false); return; }
        toastFrame.gameObject.SetActive(true);
        float inT = Mathf.Clamp01((Time.unscaledTime - toastShownAt) / .18f);
        float outT = Mathf.Clamp01((messageUntil - Time.unscaledTime) / .3f);
        toastGroup.alpha = Mathf.Min(inT, outT);
        float top = tutorialLayer != null && tutorialLayer.gameObject.activeSelf ? 100f : 16f;
        toastFrame.anchoredPosition = new Vector2(260f, -top + (1f - NamiArt.SmoothStep01(inT)) * 18f);
    }

    void FitLayoutToScreen()
    {
        if (canvas == null || canvas.parent == null || Screen.width <= 0 || Screen.height <= 0) return;
        Vector3 parentScale = canvas.parent.lossyScale;
        float widthLimit = (Screen.width - 24f) / Mathf.Max(1f, canvas.rect.width * Mathf.Abs(parentScale.x));
        float heightLimit = (Screen.height - 24f) / Mathf.Max(1f, canvas.rect.height * Mathf.Abs(parentScale.y));
        float scale = Mathf.Min(1.35f, Mathf.Min(widthLimit, heightLimit));
        canvas.localScale = Vector3.one * Mathf.Max(.1f, scale);
    }

    public void Refresh()
    {
        if (!built || game == null) return;
        if (game.Phase != lastPhase || game.IsPaused != lastPaused)
        {
            promptOpen = false;
            if (game.Phase == GamePhase.VisualNovel)
            {
                dialogueIndex = 0;
                tutorialVisible = false;
                tutorialJobStarted = false;
                tutorialFinishing = false;
            }
            bool phaseChanged = game.Phase != lastPhase && lastPhase != (GamePhase)(-1);
            lastPhase = game.Phase; lastPaused = game.IsPaused;
            if (phaseChanged && faderGroup != null && isActiveAndEnabled) StartPhaseTransition();
            else DrawScreen();
        }
        UpdateHUD();
    }

    void UpdateHUD()
    {
        if (game == null || game.resources == null || game.spawner == null || game.prompts == null) return;
        var r = game.resources;
        day.text = (useIndonesian ? "HARI " : "DAY ") + game.CurrentDay.ToString("00") + " / 07";
        progress.text = game.spawner.ResolvedCount + " / " + game.spawner.ScheduledCount +
            (useIndonesian ? " permintaan selesai" : " requests resolved");
        water.text = r.Water + "%"; happiness.text = r.Happiness + "%"; social.text = r.Social + "%";
        if (riverStatus != null)
            riverStatus.text = r.Water < 30 ? (useIndonesian ? "SUNGAI · KEKERINGAN" : "RIVER · DROUGHT") :
                r.Water < 60 ? (useIndonesian ? "SUNGAI · MENYUSUT" : "RIVER · DRYING") :
                (useIndonesian ? "SUNGAI · SEHAT" : "RIVER · HEALTHY");
        if (riverArtwork != null) riverArtwork.sprite = CurrentRiverSnapshot();
        UpdateRiverFx();
        waterFill.fillAmount = r.Water / 100f; happinessFill.fillAmount = r.Happiness / 100f; socialFill.fillAmount = r.Social / 100f;
        waterFill.color = r.Water < 30 ? Red : Blue;

        var p = game.prompts;
        PromptData[] scheduled = game.days != null ? game.days.PromptsForCurrentDay() : new PromptData[0];
        CustomerController conveyorCustomer = p.OfferedCustomer != null ? p.OfferedCustomer : MostUrgentPendingCustomer();
        if (game.spawner.IsDayComplete) conveyorCustomer = null;
        bool canOpenQueue = game.IsGameplayActive && conveyorCustomer != null && p.JobFor(conveyorCustomer) == null &&
            conveyorCustomer.CanInteract;
        RefreshConveyor(conveyorCustomer, scheduled, canOpenQueue);
        CustomerController customer = conveyorCustomer;

        float patienceRatio = customer == null ? 0f : customer.PatienceRatio;
        bool showConveyorPatience = customer != null;
        bool conveyorQueueEmpty = customer == null && game.spawner.NextPromptIndex >= scheduled.Length &&
            game.spawner.ActiveCount == 0;
        patience.gameObject.SetActive(conveyorQueueEmpty || showConveyorPatience);
        patience.text = showConveyorPatience
            ? customer.Prompt.customerName + "  /  " + Mathf.CeilToInt(customer.PatienceRemaining) +
              (useIndonesian ? " dtk kesabaran" : "s patience")
            : conveyorQueueEmpty
                ? (useIndonesian ? "Meja penerimaan kosong." : "The intake desk is clear.")
                : "";
        patienceFill.transform.parent.gameObject.SetActive(showConveyorPatience);
        patienceFill.fillAmount = patienceRatio;
        patienceFill.color = customer != null && patienceRatio < .25f ? Red : customer != null && patienceRatio < .5f ? Hex("F3C21F") : Green;
        CustomerController reading = workbenchCustomer;
        if (promptPatienceText != null)
            promptPatienceText.text = reading == null ? "" : Mathf.CeilToInt(reading.PatienceRemaining) + "s";
        if (promptPatienceFill != null && reading != null) promptPatienceFill.fillAmount = reading.PatienceRatio;
        UpdateHands();
        int totalCustomers = game.spawner.ScheduledCount;
        int resolved = Mathf.Clamp(game.spawner.ResolvedCount, 0, totalCustomers);
        shiftClock.text = game.ShiftClock + " · " + (useIndonesian ? "Selesai " : "Done ") + resolved + "/" + totalCustomers;
        bool active = game.IsGameplayActive;
        promptCard.interactable = active && canOpenQueue;
        pauseButton.interactable = game.Phase == GamePhase.Playing && !game.IsPaused;
        if (Time.unscaledTime < messageUntil) toast.text = LocalizeText(message);
        UpdatePromptResourceStatus();
        UpdateTutorial();
    }

    CustomerController MostUrgentPendingCustomer()
    {
        CustomerController best = null;
        foreach (CustomerController candidate in game.spawner.ActiveCustomers)
        {
            if (candidate == null || !candidate.CanInteract || game.prompts.JobFor(candidate) != null) continue;
            if (best == null || candidate.PatienceRemaining < best.PatienceRemaining) best = candidate;
        }
        return best;
    }

    int ConveyorOrder(CustomerController customer)
    {
        PromptJob job = game.prompts.JobFor(customer);
        if (job == null && customer.CanInteract) return 0;
        if (job != null) return job.Stage == JobStage.ResultInHand ? 1 : job.Stage == JobStage.Ready ? 2 : 3;
        return customer.IsAtEntrance ? 4 : 5;
    }

    string ConveyorStatus(CustomerController customer)
    {
        PromptJob job = game.prompts.JobFor(customer);
        if (job == null)
        {
            if (customer.CanInteract) return customer.NeedsRetry ? (useIndonesian ? "ULANG" : "REDO") : (useIndonesian ? "BARU" : "NEW");
            if (customer.IsAtEntrance) return useIndonesian ? "DI PINTU" : "AT DOOR";
            return useIndonesian ? "BERJALAN" : "WALKING";
        }
        switch (job.Stage)
        {
            case JobStage.InHand: return useIndonesian ? "DI TANGAN" : "IN HAND";
            case JobStage.Processing: return job.Machine != null ? job.Machine.Type.ToString().ToUpperInvariant() + "..." : "...";
            case JobStage.Ready: return useIndonesian ? "SIAP!" : "READY!";
            default: return useIndonesian ? "ANTAR!" : "DELIVER!";
        }
    }

    void RefreshConveyor(CustomerController customer, PromptData[] scheduled, bool canOpenQueue)
    {
        bool showCurrent = customer != null;
        currentConveyorCustomer = showCurrent ? customer : null;
        PromptData current = showCurrent ? customer.Prompt : null;
        currentCardBackground.color = showCurrent ? (customer.NeedsRetry ? Hex("6A3C2C") : Raised) : Hex("3A3942");
        currentQueueNumber.text = showCurrent ? "#" + customer.QueueNumber + (customer.NeedsRetry ? (useIndonesian ? " · ULANG" : " · REDO") : "") : "";
        currentCustomerAvatar.gameObject.SetActive(showCurrent);
        currentCustomerAvatar.sprite = showCurrent ? customer.Portrait : null;
        request.text = showCurrent ? NamiCampaign.LocalizedPromptTitle(current, useIndonesian) :
            game.spawner.FirstCustomerAtEntrance != null
                ? (useIndonesian ? "Ketuk atau seret pelanggan ke meja kosong" : "Tap or drag the customer at the door to a desk") :
                (useIndonesian ? "Menunggu pelanggan" : "Waiting for a customer");
        RectTransform requestRect = request.rectTransform;
        requestRect.anchoredPosition = showCurrent ? new Vector2(48f, -8f) : new Vector2(7f, -6f);
        requestRect.sizeDelta = showCurrent ? new Vector2(96f, 58f) : new Vector2(138f, 76f);

        waitingQueue.Clear();
        foreach (CustomerController activeCustomer in game.spawner.ActiveCustomers)
        {
            if (activeCustomer == null || activeCustomer.IsLeaving || activeCustomer == currentConveyorCustomer) continue;
            waitingQueue.Add(activeCustomer);
        }
        waitingQueue.Sort((a, b) =>
        {
            int order = ConveyorOrder(a).CompareTo(ConveyorOrder(b));
            return order != 0 ? order : a.PatienceRemaining.CompareTo(b.PatienceRemaining);
        });

        int nextScheduled = game.spawner.NextPromptIndex;
        for (int i = 0; i < upcomingAvatars.Length; i++)
        {
            CustomerController queuedCustomer = i < waitingQueue.Count ? waitingQueue[i] : null;
            PromptData queuedPrompt = queuedCustomer != null ? queuedCustomer.Prompt : null;
            if (queuedCustomer == null && nextScheduled < scheduled.Length)
                queuedPrompt = scheduled[nextScheduled++];
            queuedCustomers[i] = queuedCustomer;
            bool visible = queuedPrompt != null;
            upcomingAvatars[i].gameObject.SetActive(visible);
            string number = visible ? "#" + (queuedCustomer != null ? queuedCustomer.QueueNumber : FindPromptNumber(scheduled, queuedPrompt)) : "";
            upcomingNumbers[i].rectTransform.sizeDelta = new Vector2(110f, 14f);
            upcomingNumbers[i].text = visible
                ? number + "  " + (queuedCustomer != null ? ConveyorStatus(queuedCustomer) : (useIndonesian ? "SEGERA" : "SOON"))
                : "";
            upcomingNumbers[i].characterSpacing = 1f;
            upcomingTitles[i].text = visible ? NamiCampaign.LocalizedPromptTitle(queuedPrompt, useIndonesian) : "";
            upcomingAvatars[i].sprite = visible ? NamiWorld.CustomerPortraitFor(queuedPrompt.customerName) : null;
            upcomingAvatars[i].color = queuedCustomer != null ? Color.white : new Color(1f, 1f, 1f, .45f);
            bool offerable = queuedCustomer != null && queuedCustomer.CanInteract && game.prompts.JobFor(queuedCustomer) == null;
            upcomingButtons[i].interactable = offerable && game.IsGameplayActive;
            bool seatedPatience = queuedCustomer != null && queuedCustomer.IsSeated;
            upcomingPatience[i].gameObject.SetActive(seatedPatience);
            if (seatedPatience)
            {
                float ratio = queuedCustomer.PatienceRatio;
                upcomingPatience[i].rectTransform.sizeDelta = new Vector2(152f * ratio, 3f);
                upcomingPatience[i].color = ratio < .25f ? Red : ratio < .5f ? Hex("F3C21F") : Green;
            }
        }
        promptCard.interactable = canOpenQueue;
    }

    void UpdateHands()
    {
        var p = game.prompts;
        int index = 0;
        foreach (PromptJob job in p.HeldJobs)
        {
            if (index >= 2) break;
            handJobs[index] = job;
            bool result = job.Stage == JobStage.ResultInHand;
            handBacks[index].color = result ? Hex("1F4B4F") : Raised;
            handIcons[index].gameObject.SetActive(true);
            handIcons[index].sprite = NamiArt.Frames != null && NamiArt.Frames.promptTicket != null ? NamiArt.Frames.promptTicket : job.Customer?.Portrait;
            handIcons[index].color = result ? new Color(.55f, 1f, .95f) : Color.white;
            string name = job.Customer != null ? job.Customer.Prompt.customerName : "?";
            string title = NamiCampaign.LocalizedPromptTitle(job.Prompt, useIndonesian);
            string style = PromptCraft.StyleName(job.Style, useIndonesian);
            handLabels[index].text = result
                ? (useIndonesian ? "<b>HASIL</b> untuk " : "<b>RESULT</b> for ") + name + "\n" + title + "\n" + (useIndonesian ? "Antar ke mejanya" : "Deliver to their desk")
                : (useIndonesian ? "<b>KARTU</b> · " : "<b>CARD</b> · ") + name + "\n" + title + "\n" + (useIndonesian ? "Prompt " : "") + style +
                  (useIndonesian ? "" : " prompt") + (job.PreferredMachine != null ? " > " + job.PreferredMachine.Type.ToString().ToUpperInvariant() : "");
            handDiscards[index].transform.parent.gameObject.SetActive(true);
            handDiscards[index].interactable = game.IsGameplayActive && !game.IsTutorialRun;
            index++;
        }
        for (int i = index; i < 2; i++)
        {
            handJobs[i] = null;
            handBacks[i].color = Hex("2F2A33");
            handIcons[i].gameObject.SetActive(false);
            handLabels[i].text = useIndonesian ? "<color=#8F8796>Tangan kosong</color>" : "<color=#8F8796>Empty hand</color>";
            handDiscards[i].transform.parent.gameObject.SetActive(false);
        }
        progress.text = (useIndonesian ? "TANGAN " : "HANDS ") + p.HeldCount + "/" + PromptManager.HandCapacity;
        instruction.text = NextStepHint();
    }

    string NextStepHint()
    {
        var p = game.prompts;
        foreach (PromptJob job in p.Jobs)
            if (job.Stage == JobStage.ResultInHand)
                return useIndonesian ? "Ketuk " + job.Customer.Prompt.customerName + " untuk mengantar hasil." : "Tap " + job.Customer.Prompt.customerName + " to deliver the result.";
        foreach (PromptJob job in p.Jobs)
            if (job.Stage == JobStage.Ready)
                return useIndonesian ? job.Machine.Type.ToString().ToUpperInvariant() + " SIAP! Ketuk mesin untuk mengambil hasil."
                    : job.Machine.Type.ToString().ToUpperInvariant() + " READY! Tap it to collect the result.";
        foreach (PromptJob job in p.Jobs)
            if (job.Stage == JobStage.InHand)
                return useIndonesian ? "Ketuk SPRING atau TIDAL untuk memasukkan kartu." : "Tap SPRING or TIDAL to load the card.";
        if (MostUrgentPendingCustomer() != null)
            return useIndonesian ? "Ketuk pelanggan (atau kartunya) untuk membaca permintaan. Kamu bisa melayani beberapa sekaligus."
                : "Tap a customer (or their card) to read the request. You can juggle several at once.";
        if (game.spawner.FirstCustomerAtEntrance != null)
            return useIndonesian ? "Ketuk atau seret pelanggan di pintu ke meja kosong." : "Tap or drag the customer at the door to an empty desk.";
        bool busy = false;
        foreach (PromptJob job in p.Jobs) if (job.Stage == JobStage.Processing) busy = true;
        if (busy) return useIndonesian ? "Mesin sedang bekerja. Siapkan langkah berikutnya." : "A machine is working. Plan your next move.";
        return useIndonesian ? "Menunggu pelanggan..." : "Waiting for customers...";
    }

    void OnDiscardHand(int index)
    {
        if (index < 0 || index >= handJobs.Length || handJobs[index] == null || game == null) return;
        if (game.prompts.DiscardHeld(handJobs[index]))
            ShowMessage(useIndonesian ? "Dibuang. Pelanggan pergi." : "Discarded. The customer leaves.");
    }

    void UpdateRiverFx()
    {
        if (riverFxAnimator == null || game == null || game.resources == null) return;
        int mode = game.resources.Water < 60 ? 1 : 0;
        if (mode == riverFxMode) return;
        riverFxMode = mode;
        Sprite[] frames = mode == 1 ? NamiArt.Frames.riverDust : NamiArt.Frames.riverShimmer;
        frames = NamiArt.Valid(frames);
        riverFx.enabled = frames != null;
        if (frames != null) riverFxAnimator.Play(frames, 4f, true);
    }

    static int FindPromptNumber(PromptData[] scheduled, PromptData prompt)
    {
        for (int i = 0; i < scheduled.Length; i++) if (scheduled[i] == prompt) return i + 1;
        return 0;
    }

    void OnTapQueuedCustomer(int index)
    {
        if (index < 0 || index >= queuedCustomers.Length) return;
        CustomerController customer = queuedCustomers[index];
        if (customer != null && customer.CanInteract && game != null && game.prompts != null)
            game.prompts.TryOffer(customer);
    }


    void Use(MachineController machine)
    {
        if (machine == null || game == null || game.prompts == null) return;
        HideMachineSelection();
        FindAnyObjectByType<PlayerInteraction>()?.QueueMachine(machine);
    }

    void ClearSheet()
    {
        if (promptSlideRoutine != null) { StopCoroutine(promptSlideRoutine); promptSlideRoutine = null; }
        if (sheet != null) { sheet.gameObject.SetActive(false); Destroy(sheet.gameObject); }
        promptPatienceText = null;
        promptPatienceFill = null;
        overlay.gameObject.SetActive(true);
        overlay.GetComponent<Image>().color = new Color(0f, 0f, 0f, .75f);
        sheet = Box(overlay, "Dialog", 0, 0, 700, 660, Panel);
        sheet.anchorMin = sheet.anchorMax = new Vector2(.5f, .5f);
        sheet.pivot = new Vector2(.5f, .5f); sheet.anchoredPosition = Vector2.zero;
        Box(sheet, "Top accent", 0, 0, 700, 5, Blue);
        StartUiRoutine(PopIn(sheet, .2f, .92f));
    }
    void StartPhaseTransition()
    {
        if (transitionRoutine != null) StopCoroutine(transitionRoutine);
        transitionRoutine = StartCoroutine(PhaseTransition());
    }

    /// <summary>Fade to dark, swap the screen, fade back in (unscaled, so it also works while paused).</summary>
    IEnumerator PhaseTransition()
    {
        faderGroup.blocksRaycasts = true;
        float start = faderGroup.alpha;
        for (float t = 0f; t < .22f; t += Time.unscaledDeltaTime)
        {
            faderGroup.alpha = Mathf.Lerp(start, 1f, NamiArt.SmoothStep01(t / .22f));
            yield return null;
        }
        faderGroup.alpha = 1f;
        DrawScreen();
        yield return null;
        for (float t = 0f; t < .32f; t += Time.unscaledDeltaTime)
        {
            faderGroup.alpha = 1f - NamiArt.SmoothStep01(t / .32f);
            yield return null;
        }
        faderGroup.alpha = 0f;
        faderGroup.blocksRaycasts = false;
        transitionRoutine = null;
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

    void Heading(string kicker, string title, string body)
    {
        Label(sheet, kicker, 44, 37, 612, 22, 12, Cyan, FontStyle.Bold);
        var heading = Label(sheet, title, 44, 86, 612, 106, 42, Cream, FontStyle.Bold);
        heading.enableAutoSizing = true; heading.fontSizeMin = 25; heading.fontSizeMax = 42;
        Label(sheet, body, 44, 216, 612, 116, 18, Muted);
    }
    void DrawScreen()
    {
        sidebar.gameObject.SetActive(game.Phase == GamePhase.Playing);
        screenBackdrop.gameObject.SetActive(game.Phase != GamePhase.Playing);
        if (game.Phase == GamePhase.Playing && !game.IsPaused) { overlay.gameObject.SetActive(false); return; }
        overlay.gameObject.SetActive(true);
        if (game.IsPaused)
        {
            ClearSheet();
            Heading(useIndonesian ? "TARIK NAPAS" : "TAKE A BREATH",
                useIndonesian ? "Shift dijeda." : "Shift paused.",
                game.IsTutorialRun
                    ? (useIndonesian ? "Tutorial dijeda. Lanjutkan atau lewati kapan saja." : "The tutorial is paused. Resume or skip it whenever you're ready.")
                    : useIndonesian ? "Pelanggan dan mesin akan menunggu.\nProgres tersimpan setelah setiap shift selesai."
                        : "Your customers and machines will wait.\nProgress is saved after each completed shift.");
            Action(sheet, useIndonesian ? "LANJUTKAN SHIFT" : "RESUME SHIFT", 44, 366, 612, 52, Blue, OnResume);
            Action(sheet, useIndonesian ? "Ulangi shift ini" : "Restart this shift", 44, 434, 612, 46, Card, OnRestartShift);
            Action(sheet, useIndonesian ? "Kembali ke menu" : "Back to menu", 44, 496, 612, 46, Card, OnBackToMenu);
            MuteButton(554);
            if (game.IsTutorialRun)
                Action(sheet, useIndonesian ? "Lewati Tutorial" : "Skip Tutorial", 44, 610, 612, 40, Red, SkipTutorial);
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
    void PrepareFullScreen(string name, Color backdrop)
    {
        if (sheet != null) Destroy(sheet.gameObject);
        overlay.GetComponent<Image>().color = backdrop;
        sheet = Box(overlay, name, 0, 0, 1400, 800, Color.clear);
        StartUiRoutine(PopIn(sheet, .35f, .985f));
    }
    void DrawMainMenu()
    {
        PrepareFullScreen("Main menu", Ink);
        var officeColumn = Box(sheet, "NAMI Core preview column", 0, 0, 560, 800, Hex("121116"));
        Label(officeColumn, "NAMI CORE", 34, 34, 492, 34, 19, Cyan, FontStyle.Bold);
        Label(officeColumn, useIndonesian ? "Pusat operasional" : "Operations center", 34, 70, 492, 28, 14, Muted);
        var officeFrame = Box(officeColumn, "NAMI Core preview frame", 24, 116, 512, 424, Color.black);
        ImageArtCover(officeFrame, "NAMI Core room", officePreview, 0, 0, 512, 424);
        ImageArt(officeFrame, "Nami preview", NamiWorld.namiPortrait, 220, 276, 72, 112);
        Label(officeColumn, useIndonesian
            ? "Setiap jawaban memiliki dampak pada pengguna dan sungai."
            : "Every answer has an impact on people and the river.", 34, 574, 492, 74, 17, Cream);

        var riverFrame = Box(sheet, "Veridian river frame", 560, 0, 230, 800, Color.black);
        ImageArtCover(riverFrame, "Veridian river", riverSnapshot, 0, 0, 230, 800);
        var menu = Box(sheet, "Main menu panel", 790, 0, 610, 800, Panel);
        Box(menu, "Panel inset", 12, 12, 586, 776, Card);
        ImageArt(menu, "Water mark", waterIcon, 32, 34, 42, 54);
        Label(menu, "NAMI API", 86, 37, 230, 52, 34, Cream, FontStyle.Bold);
        Label(menu, useIndonesian ? "Selamat datang kembali, Nami" : "Welcome back, Nami", 34, 105, 412, 27, 16, Cream);
        Button language = Action(menu, useIndonesian ? "ID / EN" : "EN / ID", 458, 34, 108, 54, Raised, ToggleLanguage);
        TMP_Text languageIcon = language.GetComponentInChildren<TMP_Text>();
        languageIcon.fontSize = 13;
        languageIcon.characterSpacing = 1f;
        languageIcon.alignment = TextAlignmentOptions.Center;
        bool hasSave = game.HasSave;
        float firstActionY = 164;
        if (hasSave)
        {
            Action(menu, useIndonesian ? "Lanjutkan" : "Continue", 30, firstActionY, 526, 68, Blue, OnContinue);
            firstActionY += 80;
        }
        Action(menu, useIndonesian ? "Permainan Baru" : "New Game", 30, firstActionY, 526, 68,
            hasSave ? Raised : Blue, OnNewRun);
        firstActionY += 80;
        Action(menu, useIndonesian ? "Cara Bermain" : "How to Play", 30, firstActionY, 526, 68, Raised, StartInteractiveTutorial);
        firstActionY += 80;
        Action(menu, useIndonesian ? "Pengaturan" : "Settings", 30, firstActionY, 526, 68, Raised, ShowSettings);
        firstActionY += 80;
        Action(menu, useIndonesian ? "Tentang" : "About", 30, firstActionY, 526, 68, Raised, ShowAbout);
    }
    void DrawVisualNovel()
    {
        PrepareFullScreen("Campaign visual novel", Ink);
        ImageArtCover(sheet, "NAMI Core story backdrop", officePreview, 0, 0, 1400, 800);

        DialogueLine line = NamiCampaign.LocalizedDialogue(game.CurrentDay, dialogueIndex, useIndonesian);
        var dialogueBox = Box(sheet, "Visual novel dialogue box", 72, 510, 1256, 250, Cream);
        Box(dialogueBox, "Dialogue border", 0, 0, 1256, 8, Blue);
        ImageArt(sheet, "Nami story portrait", NamiWorld.namiPortrait, 188, 250, 164, 260);
        ImageArt(sheet, "Boss story portrait", NamiWorld.bossPortrait, 950, 250, 164, 260);
        bool namiSpeaks = line.speaker.StartsWith("Nami");
        bool bossSpeaks = line.speaker.StartsWith("Boss");
        Color dim = new Color(.42f, .42f, .5f, 1f);
        sheet.Find("Nami story portrait").GetComponent<Image>().color = namiSpeaks || (!bossSpeaks && !namiSpeaks) ? Color.white : dim;
        sheet.Find("Boss story portrait").GetComponent<Image>().color = bossSpeaks || (!bossSpeaks && !namiSpeaks) ? Color.white : dim;
        StartUiRoutine(PopIn(namiSpeaks ? sheet.Find("Nami story portrait") as RectTransform :
            bossSpeaks ? sheet.Find("Boss story portrait") as RectTransform : dialogueBox, .25f, .96f));
        Label(dialogueBox, line.speaker, 42, 30, 760, 38, 23, Hex("237C93"), FontStyle.Bold);
        TMP_Text storyText = Label(dialogueBox, line.text, 42, 80, 1160, 90, 21, Ink);
        storyText.characterSpacing = 1f;
        storyText.enableAutoSizing = true;
        storyText.fontSizeMin = 14;
        storyText.fontSizeMax = 21;
        storyTextRef = storyText;
        if (typewriterRoutine != null) StopCoroutine(typewriterRoutine);
        typewriterRoutine = isActiveAndEnabled ? StartCoroutine(Typewriter(storyText)) : null;
        bool finalLine = dialogueIndex >= NamiCampaign.DialogueCount(game.CurrentDay, useIndonesian) - 1;
        Button nextDialogue = Action(dialogueBox, finalLine
            ? (useIndonesian ? "Lanjut ke pengantar shift  >" : "Continue to shift briefing  >")
            : (useIndonesian ? "Lanjut  >" : "Continue  >"),
            888, 174, 330, 56, Blue, AdvanceDialogue);
        TMP_Text nextDialogueLabel = nextDialogue.GetComponentInChildren<TMP_Text>();
        nextDialogueLabel.characterSpacing = 1f;
        nextDialogueLabel.enableAutoSizing = true;
        nextDialogueLabel.fontSizeMin = 11;
        nextDialogueLabel.fontSizeMax = 15;
        Label(sheet, (useIndonesian ? "HARI " : "DAY ") + game.CurrentDay.ToString("00") + " / 07",
            72, 38, 420, 34, 18, Cream, FontStyle.Bold);
    }

    void DrawBriefing()
    {
        PrepareFullScreen("Shift briefing", new Color(.055f, .045f, .065f, .82f));
        Action(sheet, "<", 54, 58, 62, 66, Raised, OnBackToMenu);
        var card = Box(sheet, "Shift briefing card", 190, 66, 1020, 668, Panel);
        Box(card, "Briefing border", 0, 0, 1020, 8, Raised);
        Label(card, useIndonesian ? "PENGANTAR SHIFT" : "SHIFT BRIEFING", 42, 38, 430, 24, 14, Cyan, FontStyle.Bold);
        Label(card, (useIndonesian ? "HARI " : "DAY ") + game.CurrentDay.ToString("00") + " / 07", 42, 74, 440, 56, 38, Cream, FontStyle.Bold);
        TMP_Text briefingText = Label(card, NamiCampaign.LocalizedBriefing(game.CurrentDay, useIndonesian), 42, 145, 430, 112, 16, Muted);
        briefingText.characterSpacing = 1f;
        var stats = game.resources.Snapshot();
        StatusLine(card, waterIcon, useIndonesian ? "Air" : "Water", stats.water, 42, 292, 430, Blue);
        StatusLine(card, happinessIcon, useIndonesian ? "Kebahagiaan Pengguna" : "User Happiness",
            stats.happiness, 42, 360, 430, Hex("F3D51F"));
        StatusLine(card, socialIcon, useIndonesian ? "Kemajuan Sosial" : "Social Progress",
            stats.social, 42, 428, 430, Hex("F3D51F"));
        TMP_Text queueLabel = Label(card, game.days.PromptsForCurrentDay().Length +
            (useIndonesian ? " pelanggan dijadwalkan hari ini" : " customers scheduled today"),
            42, 514, 430, 38, 14, Muted);
        queueLabel.characterSpacing = 1f;
        queueLabel.enableAutoSizing = true;
        queueLabel.fontSizeMin = 10;
        queueLabel.fontSizeMax = 14;
        var tipCard = Box(card, "Prompt tip", 42, 560, 430, 78, Hex("1D2A33"));
        Label(tipCard, useIndonesian ? "KIAT PROMPT HARI INI" : "PROMPT TIP OF THE DAY", 14, 8, 400, 18, 11, Cyan, FontStyle.Bold);
        TMP_Text tip = Label(tipCard, PromptCraft.TipForDay(game.CurrentDay, useIndonesian), 14, 28, 404, 46, 13, Cream);
        tip.characterSpacing = 0f;
        tip.enableAutoSizing = true;
        tip.fontSizeMin = 10;
        tip.fontSizeMax = 13;
        var imageFrame = Box(card, "River snapshot frame", 510, 34, 490, 438, Panel);
        ImageArtCover(imageFrame, "Veridian river snapshot", CurrentRiverSnapshot(), 0, 0, 490, 438);
        Action(card, useIndonesian ? "Mulai shift  >" : "Start shift  >", 510, 504, 490, 92, Blue, OnStartShift);
    }
    void DrawEnding()
    {
        PrepareFullScreen("Ending", Ink);
        Color banner = game.CurrentEnding == EndingType.Drought ? Red : Cyan;
        Box(sheet, "Ending banner", 0, 36, 1280, 78, banner);
        Label(sheet, EndingTitle(game.CurrentEnding), 38, 57, 900, 40, 28, Cream, FontStyle.Bold);
        var image = Box(sheet, "Ending river", 38, 132, 570, 460, Color.black);
        image.gameObject.AddComponent<RectMask2D>();
        ImageArtCover(image, "Ending environment", CurrentRiverSnapshot(), 0, 0, 570, 460);
        Box(image, "Narrative backing", 0, 244, 570, 216, new Color(0, 0, 0, .82f));
        TMP_Text narrative = Label(image, game.endings.GetDescription(game.CurrentEnding, useIndonesian) +
            (useIndonesian ? "\n\nPermainan berakhir." : "\n\nGame over."), 16, 258, 538, 190, 16, Cream);
        narrative.enableAutoSizing = true;
        narrative.fontSizeMin = 11;
        narrative.fontSizeMax = 16;
        narrative.characterSpacing = .5f;
        narrative.textWrappingMode = TextWrappingModes.Normal;
        narrative.overflowMode = TextOverflowModes.Overflow;
        Label(sheet, "Your final stats", 650, 145, 360, 34, 22, Cyan, FontStyle.Bold);
        StatusLine(sheet, waterIcon, "Water", game.resources.Water, 650, 195, 310, Blue);
        StatusLine(sheet, happinessIcon, "User Happiness", game.resources.Happiness, 650, 270, 310, Hex("F3D51F"));
        StatusLine(sheet, socialIcon, "Social Progress", game.resources.Social, 650, 345, 310, Hex("F3D51F"));
        var fact = Box(sheet, "Did you know", 650, 425, 590, 112, Hex("27222B"));
        Label(fact, "DID YOU KNOW?", 16, 14, 250, 22, 14, Cyan, FontStyle.Bold);
        Label(fact, useIndonesian
            ? "Pelatihan AI dapat memakai banyak air tawar untuk mendinginkan pusat data.\nSumber: Li dkk. (2023), arXiv:2304.03211"
            : "Training AI can use substantial freshwater for cooling data centers.\nSource: Li et al. (2023), arXiv:2304.03211", 16, 42, 550, 56, 13, Cream);
        Action(sheet, "Restart (Day 1)", 650, 565, 290, 68, Blue, OnNewRun);
        Action(sheet, "Main Menu", 950, 565, 290, 68, Raised, OnBackToMenu);
    }

    void DrawSummary()
    {
        PrepareFullScreen("Shift summary", Ink);
        Label(sheet, "SHIFT SUMMARY", 34, 54, 400, 22, 15, Cyan, FontStyle.Bold);
        Label(sheet, (useIndonesian ? "HARI " : "DAY ") + game.CurrentDay.ToString("00") + " / 07", 34, 82, 460, 46, 34, Cream, FontStyle.Bold);
        if (game.days.IsLastDay)
            Label(sheet, useIndonesian
                ? "[SHIFT SELESAI]: Menghitung dampak 7 hari operasional... Mengevaluasi Air, Kebahagiaan Pengguna, dan Kemajuan Sosial..."
                : "[SHIFT COMPLETE]: Calculating the impact of 7 operational days... Evaluating Water, User Happiness, and Social Progress...", 34, 124, 760, 32, 13, Cyan);
        var left = Box(sheet, "This shift panel", 34, 142, 356, 326, Card);
        var center = Box(sheet, "Stat changes panel", 406, 142, 400, 326, Card);
        var right = Box(sheet, "Environment snapshot panel", 822, 142, 424, 326, Color.black);
        Label(left, "This shift", 20, 18, 310, 32, 21, Cyan, FontStyle.Bold);
        Label(left, "Prompts accepted", 20, 68, 250, 28, 16, Cream);
        Label(left, game.ShiftAccepted.ToString(), 285, 68, 48, 28, 18, Cream, FontStyle.Bold).alignment = TextAlignmentOptions.MidlineRight;
        Label(left, "Prompts rejected", 20, 116, 250, 28, 16, Cream);
        Label(left, game.ShiftRejected.ToString(), 285, 116, 48, 28, 18, Cream, FontStyle.Bold).alignment = TextAlignmentOptions.MidlineRight;
        Label(left, "Customers timed out", 20, 164, 250, 28, 16, Cream);
        Label(left, game.ShiftTimedOut.ToString(), 285, 164, 48, 28, 18, Cream, FontStyle.Bold).alignment = TextAlignmentOptions.MidlineRight;
        Label(left, "Water used", 20, 212, 250, 28, 16, Cream);
        int waterUsed = game.resources.WaterUsedTotal - game.ShiftStartStats.waterUsedTotal;
        Label(left, waterUsed.ToString(), 285, 212, 48, 28, 18, Cream, FontStyle.Bold).alignment = TextAlignmentOptions.MidlineRight;
        Label(center, "Stat changes", 20, 18, 350, 32, 21, Cyan, FontStyle.Bold);
        var now = game.resources.Snapshot(); var start = game.ShiftStartStats;
        SummaryStatus(center, waterIcon, "Water", start.water, now.water, 60);
        SummaryStatus(center, happinessIcon, "Happiness", start.happiness, now.happiness, 138);
        SummaryStatus(center, socialIcon, "Social", start.social, now.social, 216);
        ImageArtCover(right, "Environment river", CurrentRiverSnapshot(), 0, 0, 424, 326);
        Box(right, "Snapshot caption backing", 16, 16, 242, 28, Ink);
        Label(right, "ENVIRONMENT SNAPSHOT", 25, 18, 225, 24, 12, Cream, FontStyle.Bold);

        DrawEfficiencyReport();
        Button quit = Action(sheet, "Save & quit to menu", 822, 600, 424, 44, Color.clear, OnBackToMenu);
        quit.GetComponent<Image>().color = Color.clear;
        TMP_Text quitLabel = quit.GetComponentInChildren<TMP_Text>();
        quitLabel.color = Cyan;
        quitLabel.fontSize = 13;
        quitLabel.enableAutoSizing = true;
        quitLabel.fontSizeMin = 11;
        quitLabel.fontSizeMax = 13;
        Action(sheet, game.days.IsLastDay ? "See ending  >" : "Next day  >", 822, 486, 424, 82, Blue, OnNextDay);
    }
    void DrawEfficiencyReport()
    {
        PromptEfficiencyStats stats = game.prompts.ShiftStats;
        var panel = Box(sheet, "Prompt efficiency panel", 34, 486, 772, 196, Card);
        Label(panel, useIndonesian ? "Efisiensi prompt" : "Prompt efficiency", 20, 14, 400, 30, 20, Cyan, FontStyle.Bold);
        int total = stats.TotalSent;
        float score = total == 0 ? (stats.junkDeclined > 0 ? 1f : 0f) : (float)stats.clearSent / total;
        score -= stats.redos * .15f + stats.junkProcessed * .25f;
        string grade = total == 0 && stats.junkDeclined == 0 ? "-" : score >= .85f ? "A" : score >= .6f ? "B" : score >= .35f ? "C" : "D";
        Color gradeColor = grade == "A" ? Green : grade == "B" ? Cyan : grade == "C" ? Hex("F3C21F") : Red;
        var gradeBox = Box(panel, "Grade", 684, 14, 70, 70, gradeColor);
        TMP_Text gradeText = Label(gradeBox, grade, 0, 4, 70, 62, 44, Ink, FontStyle.Bold);
        gradeText.alignment = TextAlignmentOptions.Center;
        string[] lines = useIndonesian
            ? new[]
            {
                "Prompt jelas dikirim: " + stats.clearSent + " / " + total,
                "Bertele-tele: " + stats.ramblingSent + "   ·   Samar: " + stats.vagueSent + "   ·   Diulang: " + stats.redos,
                "Air terbuang (basa-basi, berlebihan, ulang): " + stats.waterWasted,
                "Permintaan tak perlu AI yang ditolak: " + stats.junkDeclined + "   ·   tetap diproses: " + stats.junkProcessed
            }
            : new[]
            {
                "Clear prompts sent: " + stats.clearSent + " / " + total,
                "Rambling: " + stats.ramblingSent + "   ·   Vague: " + stats.vagueSent + "   ·   Redos: " + stats.redos,
                "Water wasted (filler, overkill, redos): " + stats.waterWasted,
                "Requests that didn't need AI, declined: " + stats.junkDeclined + "   ·   processed anyway: " + stats.junkProcessed
            };
        for (int i = 0; i < lines.Length; i++)
        {
            TMP_Text line = Label(panel, lines[i], 20, 52 + i * 26, 650, 24, 13, Cream);
            line.characterSpacing = 0f;
        }
        TMP_Text tip = Label(panel, (useIndonesian ? "KIAT: " : "TIP: ") + PromptCraft.TipForDay(Mathf.Min(7, game.CurrentDay + 1), useIndonesian),
            20, 160, 734, 30, 13, Hex("8BE8F0"), FontStyle.Bold);
        tip.characterSpacing = 0f;
        tip.enableAutoSizing = true;
        tip.fontSizeMin = 10;
        tip.fontSizeMax = 13;
    }

    void StatusLine(Transform parent, Sprite icon, string title, int value, float x, float y, float width, Color fillColor)
    {
        ImageArt(parent, title + " icon", icon, x, y, 38, 38);
        TMP_Text titleLabel = Label(parent, title, x + 50, y - 2, width - 150, 24, 15, Cream);
        titleLabel.enableAutoSizing = true;
        titleLabel.fontSizeMin = 10;
        titleLabel.fontSizeMax = 15;
        titleLabel.characterSpacing = 1f;
        Label(parent, value + "%", x + width - 54, y - 2, 54, 24, 14, Cream).alignment = TextAlignmentOptions.MidlineRight;
        Box(parent, title + " bar background", x + 50, y + 25, width - 105, 12, Raised);
        Box(parent, title + " bar fill", x + 50, y + 25, (width - 105) * Mathf.Clamp01(value / 100f), 12, fillColor);
    }
    void SummaryStatus(Transform parent, Sprite icon, string title, int before, int after, float y)
    {
        ImageArt(parent, title + " icon", icon, 18, y, 42, 42);
        TMP_Text titleLabel = Label(parent, title, 70, y - 1, 122, 23, 14, Cream);
        titleLabel.enableAutoSizing = true;
        titleLabel.fontSizeMin = 10;
        titleLabel.fontSizeMax = 14;
        float x = 70, barWidth = 112;
        Box(parent, title + " bar background", x, y + 26, barWidth, 13, Raised);
        Box(parent, title + " bar fill", x, y + 26, barWidth * Mathf.Clamp01(after / 100f), 13,
            title == "Water" ? Blue : Hex("F3D51F"));
        Label(parent, after + "%", 192, y + 3, 50, 24, 14, Cream);
        int delta = after - before;
        string change = (delta > 0 ? "+" : "") + delta + (useIndonesian ? " hari ini" : " today");
        Label(parent, change, 246, y + 3, 138, 24, 14, delta < 0 ? Red : Green, FontStyle.Bold);
    }
    string EndingTitle(EndingType ending)
    {
        if (!useIndonesian) return game.endings.GetTitle(ending);
        switch (ending)
        {
            case EndingType.Drought: return "AKHIR DINI — Kekeringan";
            case EndingType.ThirstyWorld: return "AKHIR — Dunia Kehausan";
            case EndingType.FrustratedUsers: return "AKHIR — Pengguna Kecewa";
            case EndingType.WastedPotential: return "AKHIR — Potensi Terbuang";
            default: return "AKHIR — Masa Depan Seimbang";
        }
    }

    Sprite CurrentRiverSnapshot()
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

    void ImageArtCover(Transform parent, string name, Sprite sprite, float x, float y, float width, float height)
    {
        ImageArt(parent, name, sprite, x, y, width, height);
        if (sprite == null || height <= 0f || width <= 0f) return;

        if (parent.GetComponent<RectMask2D>() == null) parent.gameObject.AddComponent<RectMask2D>();
        Image image = parent.Find(name).GetComponent<Image>();
        RectTransform rect = image.rectTransform;
        float aspect = sprite.rect.width / sprite.rect.height;
        float targetAspect = width / height;
        float artWidth = width;
        float artHeight = height;
        if (aspect > targetAspect) artWidth = height * aspect;
        else artHeight = width / aspect;

        image.preserveAspect = false;
        rect.sizeDelta = new Vector2(artWidth, artHeight);
        rect.anchoredPosition = new Vector2(x + (width - artWidth) * .5f,
            -y + (artHeight - height) * .5f);
    }
    void OnPlay() { if (game.HasSave) OnContinue(); else OnNewRun(); }
    void ToggleLanguage()
    {
        useIndonesian = !useIndonesian;
        FindAnyObjectByType<NamiWorld>()?.SetLanguage(useIndonesian);
        PlayerPrefs.SetInt(LanguagePreferenceKey, useIndonesian ? 1 : 0);
        PlayerPrefs.Save();
        if (!built) return;
        GameObject previous = uiRoot;
        built = false;
        uiRoot = null;
        lastPhase = (GamePhase)(-1);
        if (previous != null) { previous.SetActive(false); Destroy(previous); }
        Build(game);
    }
    void ShowSettings()
    {
        ClearSheet();
        // The menu covers the live HUD. Keep it hidden when swapping in the sound panel.
        overlay.GetComponent<Image>().color = Ink;
        Label(sheet, useIndonesian ? "PENGATURAN" : "SETTINGS", 44, 34, 612, 24, 15, Cyan, FontStyle.Bold);
        Label(sheet, useIndonesian ? "Suara" : "Sound", 44, 68, 612, 62, 38, Cream, FontStyle.Bold);
        VolumeRow(useIndonesian ? "Efek suara" : "Sound effects", 146, true);
        VolumeRow(useIndonesian ? "Suara latar" : "Ambience", 228, false);
        MuteButton(312);
        Label(sheet, useIndonesian ? "BAHASA" : "LANGUAGE", 44, 387, 280, 52, 15, Cyan, FontStyle.Bold);
        Action(sheet, useIndonesian ? "English" : "Bahasa Indonesia", 330, 387, 326, 52, Raised, ToggleLanguage);
        Action(sheet, useIndonesian ? "Mulai run baru" : "Start a new run", 44, 478, 612, 52, Raised, OnNewRun);
        Action(sheet, useIndonesian ? "Kembali" : "Back", 44, 551, 612, 60, Blue, DrawScreen);
    }

    void MuteButton(float y)
    {
        var sound = game.Sound;
        string Caption() => sound.Muted
            ? (useIndonesian ? "Aktifkan suara" : "Unmute")
            : (useIndonesian ? "Matikan suara" : "Mute all");
        TMP_Text caption = null;
        var button = Action(sheet, Caption(), 44, y, 612, 48, Raised, () =>
        {
            sound.SetLevels(sound.Effects, sound.Ambience, !sound.Muted);
            caption.text = Caption();
            sound.Tap();
        }, false);
        caption = button.GetComponentInChildren<TMP_Text>(true);
    }

    void VolumeRow(string title, float y, bool forEffects)
    {
        var sound = game.Sound;
        var row = Box(sheet, title, 44, y, 612, 68, Ink);
        Label(row, title, 16, 0, 165, 68, 17, Cream, FontStyle.Bold).alignment = TextAlignmentOptions.MidlineLeft;
        var bars = new Image[10];
        for (int i = 0; i < bars.Length; i++)
            bars[i] = Box(row, "Level", 253 + i * 20, 22, 16, 24, Raised).GetComponent<Image>();
        var value = Label(row, "", 456, 0, 76, 68, 18, Cream, FontStyle.Bold);
        value.alignment = TextAlignmentOptions.Center;
        int Level() => forEffects ? sound.Effects : sound.Ambience;
        Button down = null, up = null;
        down = Action(row, "-", 185, 6, 56, 56, Raised, () => Adjust(-10), false);
        up = Action(row, "+", 545, 6, 56, 56, Raised, () => Adjust(10), false);
        void Adjust(int delta)
        {
            sound.SetLevels(sound.Effects + (forEffects ? delta : 0),
                sound.Ambience + (forEffects ? 0 : delta), sound.Muted);
            DrawLevel();
            sound.Tap();
        }
        void DrawLevel()
        {
            int level = Level();
            value.text = level + "%";
            down.interactable = level > 0;
            up.interactable = level < 100;
            for (int i = 0; i < bars.Length; i++) bars[i].color = i * 10 < level ? Cyan : Raised;
        }
        DrawLevel();
    }

    void ShowAbout()
    {
        ClearSheet();
        Heading(useIndonesian ? "TENTANG" : "ABOUT", "NAMI API",
            useIndonesian ? "Game manajemen sumber daya bergaya pixel-art tentang jejak air di balik AI sehari-hari." :
                "A pixel-art resource management game about the water footprint behind everyday AI.");
        ImageArt(sheet, "NAMI API logo", logo, 250, 356, 200, 60);
        Action(sheet, useIndonesian ? "Kembali" : "Back", 44, 500, 612, 52, Blue, DrawScreen);
    }

    void StartInteractiveTutorial()
    {
        tutorialComplete = false;
        tutorialVisible = false;
        tutorialJobStarted = false;
        tutorialFinishing = false;
        tutorialStepInitialized = false;
        tutorialPendingStep = -1;
        tutorialSkipButton.transform.parent.gameObject.SetActive(true);
        tutorialFinishButton.transform.parent.gameObject.SetActive(false);
        tutorialSelectedMachine = null;
        tutorialStep = -1;
        tutorialPlayer = FindAnyObjectByType<PlayerMovement>();
        if (game != null) game.StartTutorialRun();
    }

    void OnTapPromptCard()
    {
        if (game == null || !game.IsGameplayActive) return;
        if (game.prompts.OfferedCustomer != null)
        {
            ShowPromptDetail(game.prompts.OfferedCustomer.Prompt);
            return;
        }
        CustomerController customer = currentConveyorCustomer;
        if (customer != null && customer.CanInteract) game.prompts.TryOffer(customer);
    }

    /// <summary>
    /// The prompt workbench: read the customer's need, pick which of three drafts to send
    /// (vague, rambling or clear), then choose the machine. Patience drains slowly while reading.
    /// </summary>
    public void ShowPromptDetail(PromptData p)
    {
        if (!built || p == null) return;
        promptOpen = true;
        game.Sound?.Play(NamiCue.Paper);
        workbenchCustomer = game.prompts.OfferedCustomer;
        selectedStyle = null;
        ClearSheet();
        sheet.sizeDelta = new Vector2(1000, 600);
        sheet.GetComponent<Image>().color = Cream;
        if (sheet.Find("Top accent") != null) sheet.Find("Top accent").gameObject.SetActive(false);
        sheet.anchorMin = sheet.anchorMax = new Vector2(.5f, .5f);
        sheet.pivot = new Vector2(.5f, .5f);
        float hiddenBelowScreen = Mathf.Max(600f, (overlay.rect.height + sheet.sizeDelta.y) * .5f);
        sheet.anchoredPosition = new Vector2(0f, -hiddenBelowScreen);
        Box(sheet, "Bottom sheet handle", 464, 8, 72, 8, Hex("A7A7A7"));
        CustomerController customer = workbenchCustomer;
        int queueNumber = customer != null ? customer.QueueNumber : 1;
        TMP_Text title = Label(sheet, "#" + queueNumber + "   " + NamiCampaign.LocalizedPromptTitle(p, useIndonesian),
            28, 22, 830, 40, 24, Ink, FontStyle.Bold);
        title.characterSpacing = 1f;
        title.enableAutoSizing = true;
        title.fontSizeMin = 16;
        title.fontSizeMax = 24;
        Action(sheet, "X", 908, 16, 64, 58, Raised, OnClosePromptDetail);

        var profile = Box(sheet, "Customer profile", 28, 70, 944, 70, Hex("D9D9D9"));
        Sprite customerPortrait = customer != null ? customer.Portrait : NamiWorld.CustomerPortraitFor(p.customerName);
        ImageArt(profile, "Customer avatar", customerPortrait, 10, 6, 58, 58);
        Label(profile, p.customerName, 80, 8, 300, 24, 17, Ink, FontStyle.Bold).characterSpacing = 1f;
        TMP_Text customerContext = Label(profile, NamiCampaign.LocalizedCustomerContext(p, useIndonesian), 80, 36, 420, 24, 13, Ink);
        customerContext.characterSpacing = 0f;
        customerContext.enableAutoSizing = true;
        customerContext.fontSizeMin = 10;
        customerContext.fontSizeMax = 13;
        if (customer != null && customer.NeedsRetry)
        {
            var retry = Box(profile, "Redo badge", 512, 10, 150, 26, Hex("E07B24"));
            TMP_Text retryText = Label(retry, useIndonesian ? "ULANGI 1/1" : "REDO 1/1", 4, 1, 142, 24, 12, Cream, FontStyle.Bold);
            retryText.alignment = TextAlignmentOptions.Center;
            Label(profile, useIndonesian ? "Hasil terakhir meleset." : "Last result missed.", 512, 40, 170, 22, 11, Ink);
        }
        Label(profile, useIndonesian ? "Kesabaran" : "Patience", 700, 8, 120, 20, 12, Ink);
        promptPatienceText = Label(profile, "", 840, 8, 92, 20, 12, Ink, FontStyle.Bold);
        promptPatienceText.alignment = TextAlignmentOptions.MidlineRight;
        promptPatienceFill = Bar(profile, "Profile patience", 700, 32, 232, 9, Green);
        var badge = Box(profile, "Reservoir badge", 700, 44, 232, 20, Raised);
        promptReservoirBadge = badge.GetComponent<Image>();
        promptReservoirText = Label(badge, "", 4, 1, 224, 18, 11, Cream, FontStyle.Bold);
        promptReservoirText.alignment = TextAlignmentOptions.Center;
        promptReservoirText.characterSpacing = 1f;

        Label(sheet, useIndonesian ? "KEBUTUHAN PELANGGAN" : "WHAT THEY NEED", 28, 148, 400, 18, 11, Hex("237C93"), FontStyle.Bold);
        TMP_Text description = Label(sheet, NamiCampaign.LocalizedPromptDescription(p, useIndonesian), 28, 166, 944, 40, 15, Ink);
        description.characterSpacing = 0f;
        description.enableAutoSizing = true;
        description.fontSizeMin = 11;
        description.fontSizeMax = 15;

        Label(sheet, useIndonesian ? "PROMPT MANA YANG AKAN KAMU KIRIM KE AI?" : "WHICH PROMPT WILL YOU SEND TO THE AI?", 28, 212, 700, 18, 11, Hex("237C93"), FontStyle.Bold);
        variantArea = Box(sheet, "Prompt drafts", 28, 232, 944, 222, Color.clear);
        variantArea.GetComponent<Image>().raycastTarget = false;
        currentVariants = PromptCraft.Variants(p, useIndonesian);
        variantButtons = new Button[currentVariants.Length];
        variantFrames = new Image[currentVariants.Length];
        for (int i = 0; i < currentVariants.Length; i++)
        {
            PromptVariant variant = currentVariants[i];
            var frame = Box(variantArea, "Draft frame " + (i + 1), 0, i * 74, 944, 68, Hex("B9B4BC"));
            variantFrames[i] = frame.GetComponent<Image>();
            var surface = Box(frame, "Draft " + (i + 1), 3, 3, 938, 62, Hex("F4F1F5"));
            var button = surface.gameObject.AddComponent<Button>();
            button.targetGraphic = surface.GetComponent<Image>();
            int choice = i;
            if (game.Sound != null) button.onClick.AddListener(game.Sound.Tap);
            button.onClick.AddListener(() => SelectPromptDraft(choice));
            variantButtons[i] = button;
            Label(surface, ((char)('A' + i)).ToString(), 10, 6, 26, 50, 22, Hex("237C93"), FontStyle.Bold).alignment = TextAlignmentOptions.Center;
            TMP_Text text = Label(surface, "“" + variant.text + "”", 44, 4, 740, 54, 13, Ink);
            text.characterSpacing = 0f;
            text.enableAutoSizing = true;
            text.fontSizeMin = 9;
            text.fontSizeMax = 13;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            TMP_Text size = Label(surface, variant.words + (useIndonesian ? " kata" : " words") + "\n~" + variant.EstimatedTokens + " tokens",
                790, 8, 140, 46, 11, Hex("6B6470"), FontStyle.Bold);
            size.alignment = TextAlignmentOptions.MidlineRight;
            size.characterSpacing = 0f;
        }

        promptSpringButton = Action(sheet, "SPRING", 28, 466, 300, 54, Blue, () => UsePromptMachine(spring));
        promptTidalButton = Action(sheet, "TIDAL", 338, 466, 300, 54, Hex("6E4FB0"), () => UsePromptMachine(tidal));
        ConfigureCompactButtonLabel(promptSpringButton);
        ConfigureCompactButtonLabel(promptTidalButton);
        promptRejectButton = Action(sheet, useIndonesian ? "Tolak" : "Decline", 648, 466, 160, 54, Red, OnRejectPrompt);
        ConfigureCompactButtonLabel(promptRejectButton);
        Button later = Action(sheet, useIndonesian ? "Nanti" : "Later", 818, 466, 154, 54, Raised, OnClosePromptDetail);
        ConfigureCompactButtonLabel(later);
        workbenchHint = Label(sheet, "", 28, 530, 944, 56, 13, Hex("3B3540"));
        workbenchHint.characterSpacing = 0f;
        workbenchHint.enableAutoSizing = true;
        workbenchHint.fontSizeMin = 10;
        workbenchHint.fontSizeMax = 13;
        UpdatePromptResourceStatus();
        promptSlideRoutine = isActiveAndEnabled ? StartCoroutine(SlidePromptSheet()) : null;
    }

    void SelectPromptDraft(int index)
    {
        if (currentVariants == null || index < 0 || index >= currentVariants.Length) return;
        selectedStyle = currentVariants[index].style;
        for (int i = 0; i < variantFrames.Length; i++)
            if (variantFrames[i] != null) variantFrames[i].color = i == index ? Cyan : Hex("B9B4BC");
        UpdatePromptResourceStatus();
    }

    void OnClosePromptDetail()
    {
        game?.prompts?.CloseOffer();
        HidePromptDetail();
    }

    IEnumerator SlidePromptSheet()
    {
        Vector2 start = sheet != null ? sheet.anchoredPosition : Vector2.zero;
        Vector2 end = Vector2.zero;
        const float duration = .32f;
        float elapsed = 0f;
        while (elapsed < duration && sheet != null)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            t = 1f - Mathf.Pow(1f - t, 3f);
            sheet.anchoredPosition = Vector2.LerpUnclamped(start, end, t);
            yield return null;
        }
        if (sheet != null) sheet.anchoredPosition = end;
        promptSlideRoutine = null;
    }

    void UsePromptMachine(MachineController machine)
    {
        if (machine == null || game == null || game.prompts == null || game.prompts.OfferedCustomer == null) return;
        if (selectedStyle == null)
        {
            ShowMessage(useIndonesian ? "Pilih dulu prompt yang akan dikirim." : "Pick which prompt to send first.");
            return;
        }
        if (game.prompts.AcceptPrompt(selectedStyle.Value, machine) == null) return;
        if (game.IsTutorialRun) tutorialSelectedMachine = machine;
        FindAnyObjectByType<PlayerInteraction>()?.QueueMachine(machine);
    }

    void UpdatePromptResourceStatus()
    {
        if (!promptOpen || game == null || game.resources == null) return;
        int availableWater = game.resources.Water;
        bool handsFull = game.prompts.HandsFull;
        bool chosen = selectedStyle != null;
        PromptStyle style = chosen ? selectedStyle.Value : PromptStyle.Clear;
        int springCost = spring != null ? spring.CostFor(style) : 8;
        int tidalCost = tidal != null ? tidal.CostFor(style) : 14;
        if (promptSpringButton != null)
        {
            promptSpringButton.interactable = chosen && !handsFull && availableWater >= springCost;
            promptSpringButton.GetComponentInChildren<TMP_Text>().text = chosen
                ? "SPRING  -" + springCost + (useIndonesian ? " air" : " water") : (useIndonesian ? "SPRING · ringan" : "SPRING · light");
        }
        if (promptTidalButton != null)
        {
            promptTidalButton.interactable = chosen && !handsFull && availableWater >= tidalCost;
            promptTidalButton.GetComponentInChildren<TMP_Text>().text = chosen
                ? "TIDAL  -" + tidalCost + (useIndonesian ? " air" : " water") : (useIndonesian ? "TIDAL · kuat" : "TIDAL · powerful");
        }
        if (promptRejectButton != null) promptRejectButton.interactable = !game.IsTutorialRun;
        if (promptReservoirBadge != null)
            promptReservoirBadge.color = availableWater < 30 ? Red : availableWater < 60 ? Hex("D99B2B") : Green;
        if (promptReservoirText != null)
            promptReservoirText.text = (useIndonesian ? "Cadangan air: " : "Reservoir: ") + availableWater + "%";
        if (workbenchHint != null)
        {
            string hint;
            if (handsFull)
                hint = useIndonesian ? "<color=#C0352B><b>Tangan penuh (2/2).</b></color> Masukkan kartu ke mesin atau antar hasil dulu. Kamu tetap bisa membaca permintaan ini."
                    : "<color=#C0352B><b>Hands full (2/2).</b></color> Load a machine or deliver a result first. You can still read this request.";
            else if (!chosen)
                hint = useIndonesian ? "Prompt yang baik = <b>tujuan jelas + konteks + format</b>, tanpa basa-basi. Setiap token memakai air pendingin. Tidak semua permintaan butuh AI."
                    : "A good prompt = <b>clear goal + context + format</b>, no filler. Every token uses cooling water. Not every request needs AI.";
            else
                hint = useIndonesian
                    ? "SPRING murah dan cukup untuk permintaan sehari-hari jika prompt-nya jelas. TIDAL untuk analisis yang benar-benar rumit."
                    : "SPRING is cheap and enough for everyday requests when the prompt is clear. TIDAL is for genuinely complex analysis.";
            workbenchHint.text = hint;
        }
    }

    public void HidePromptDetail()
    {
        if (!promptOpen) return;
        promptOpen = false;
        promptPatienceText = null;
        promptPatienceFill = null;
        promptSpringButton = null;
        promptTidalButton = null;
        promptRejectButton = null;
        promptReservoirBadge = null;
        promptReservoirText = null;
        workbenchHint = null;
        variantArea = null;
        variantButtons = null;
        variantFrames = null;
        workbenchCustomer = null;
        selectedStyle = null;
        if (built) DrawScreen();
    }
    public void HideMachineSelection() { if (built && overlay != null && overlay.gameObject.activeSelf) DrawScreen(); }
    public void ShowMessage(string text)
    {
        string localized = LocalizeText(text);
        if (localized != lastToast || Time.unscaledTime >= messageUntil) toastShownAt = Time.unscaledTime;
        lastToast = localized;
        message = localized;
        messageUntil = Time.unscaledTime + 2.6f;
    }

    public void ShowReaction(string text)
    {
        Sprite portrait = game != null && game.prompts != null && game.prompts.CurrentCustomer != null
            ? game.prompts.CurrentCustomer.Portrait : NamiWorld.CustomerPortraitFor("");
        ShowReaction(text, portrait);
    }

    public void ShowReaction(string text, Sprite customerPortrait) => ShowReaction(text, customerPortrait, 8);

    public void ShowReaction(string text, Sprite customerPortrait, int waterCost) =>
        ShowReaction(text, customerPortrait, waterCost, 8, 3, false);

    public void ShowReaction(string text, Sprite customerPortrait, int waterCost, int happinessChange,
        int socialChange, bool isJunkPrompt, PromptData prompt = null) =>
        ShowReaction(text, customerPortrait, waterCost, happinessChange, socialChange, isJunkPrompt, prompt, null);

    /// <summary>Non-blocking reaction card: the shift keeps running while it is on screen.</summary>
    public void ShowReaction(string text, Sprite customerPortrait, int waterCost, int happinessChange,
        int socialChange, bool isJunkPrompt, PromptData prompt, string lesson)
    {
        if (!built || reactionPanel == null) { ShowMessage(text); return; }
        bool satisfied = text == "Customer satisfied!";
        bool disappointed = text == "Customer disappointed with the result.";
        int variant = reactionIndex++ % 3;
        string reactionText = string.IsNullOrEmpty(text) ? "" : text.Replace("\\n", "\n");
        string topic = prompt != null
            ? NamiCampaign.LocalizedPromptTitle(prompt, useIndonesian)
            : (useIndonesian ? "permintaanmu" : "your request");
        string thanks;
        if (isJunkPrompt)
        {
            reactionText = useIndonesian
                ? "Permintaan “" + topic + "” sebenarnya tidak perlu AI."
                : "Honestly, “" + topic + "” didn't need AI.";
            thanks = useIndonesian ? "Aku akan memakai AI untuk hal yang lebih berguna." : "I'll use AI for something more useful.";
        }
        else if (satisfied)
        {
            string[] thanksEnglish = { "Thanks for your help.", "I really appreciate it.", "You made a difference today." };
            string[] thanksIndonesian = { "Terima kasih atas bantuanmu.", "Aku sangat terbantu.", "Bantuanmu berarti hari ini." };
            reactionText = useIndonesian
                ? "Hasil untuk “" + topic + "” sangat membantu."
                : "The result for “" + topic + "” is exactly what I needed.";
            thanks = useIndonesian ? thanksIndonesian[variant] : thanksEnglish[variant];
        }
        else if (disappointed)
        {
            string[] thanksEnglish = { "I'll try another approach.", "I'll keep looking for a solution.", "I hope the next attempt goes better." };
            string[] thanksIndonesian = { "Aku akan mencoba cara lain.", "Aku akan terus mencari solusi.", "Semoga percobaan berikutnya lebih baik." };
            reactionText = useIndonesian
                ? "Hasil untuk “" + topic + "” belum menyelesaikan kebutuhanku."
                : "The result for “" + topic + "” doesn't quite solve my problem.";
            thanks = useIndonesian ? thanksIndonesian[variant] : thanksEnglish[variant];
        }
        else thanks = useIndonesian ? "Terima kasih atas bantuanmu." : "Thanks for your help.";

        reactionAvatar.gameObject.SetActive(true);
        reactionAvatar.sprite = customerPortrait != null ? customerPortrait : NamiWorld.CustomerPortraitFor("");
        reactionTitle.text = (prompt != null ? prompt.customerName + " · " : "") +
            (satisfied ? (useIndonesian ? "Puas!" : "Happy!") : disappointed ? (useIndonesian ? "Kecewa" : "Disappointed") : (useIndonesian ? "Reaksi" : "Reaction"));
        reactionTitle.color = satisfied && !isJunkPrompt ? Cyan : Hex("F2A65A");
        reactionBody.text = "“" + reactionText + " " + thanks + "”";
        reactionStats.text = (useIndonesian ? "Kebahagiaan " : "Happiness ") + SignedChange(happinessChange) + "    " +
            (useIndonesian ? "Sosial " : "Social ") + SignedChange(socialChange) + "    " +
            (useIndonesian ? "Air -" : "Water -") + waterCost;
        bool goodLesson = satisfied && !isJunkPrompt && lesson != null && !lesson.Contains("+") &&
            !lesson.StartsWith("Overkill") && !lesson.StartsWith("Berlebihan") && !lesson.StartsWith("TIDAL");
        reactionLesson.text = string.IsNullOrEmpty(lesson) ? "" : (useIndonesian ? "PELAJARAN PROMPT: " : "PROMPT LESSON: ") + lesson;
        reactionLesson.color = goodLesson ? Hex("8BE8F0") : Hex("F2A65A");
        OpenReactionPanel(5.5f);
    }

    /// <summary>Lesson-only card (after declining a request or when a result needs a redo).</summary>
    public void ShowLesson(string lesson, bool positive)
    {
        if (!built || reactionPanel == null || string.IsNullOrEmpty(lesson)) return;
        reactionAvatar.gameObject.SetActive(false);
        reactionTitle.text = positive ? (useIndonesian ? "Keputusan bagus" : "Good call") : (useIndonesian ? "Kiat prompt" : "Prompt tip");
        reactionTitle.color = positive ? Cyan : Hex("F2A65A");
        reactionBody.text = "";
        reactionStats.text = "";
        reactionLesson.text = lesson;
        reactionLesson.color = positive ? Hex("8BE8F0") : Hex("F2A65A");
        OpenReactionPanel(4.5f);
    }

    void OpenReactionPanel(float seconds)
    {
        reactionShownAt = Time.unscaledTime;
        reactionUntil = reactionShownAt + seconds;
        reactionPanel.gameObject.SetActive(true);
    }

    void UpdateReactionPanel()
    {
        if (reactionPanel == null || !reactionPanel.gameObject.activeSelf) return;
        bool visibleScreen = game != null && game.Phase == GamePhase.Playing;
        float now = Time.unscaledTime;
        float inT = Mathf.Clamp01((now - reactionShownAt) / .25f);
        float outT = Mathf.Clamp01((reactionUntil - now) / .4f);
        reactionGroup.alpha = visibleScreen ? Mathf.Min(inT, outT) : 0f;
        reactionPanel.anchoredPosition = new Vector2(196f, -588f - (1f - NamiArt.SmoothStep01(inT)) * 30f);
        if (now >= reactionUntil || !visibleScreen) reactionPanel.gameObject.SetActive(false);
    }

    static string SignedChange(int change) => (change > 0 ? "+" : "") + change;

    IEnumerator Typewriter(TMP_Text text)
    {
        text.ForceMeshUpdate();
        int total = text.textInfo.characterCount;
        text.maxVisibleCharacters = 0;
        float shown = 0f;
        while (text != null && shown < total)
        {
            shown += Time.unscaledDeltaTime * 55f;
            text.maxVisibleCharacters = Mathf.Min(total, Mathf.FloorToInt(shown));
            yield return null;
        }
        if (text != null) text.maxVisibleCharacters = 99999;
        typewriterRoutine = null;
    }

    void AdvanceDialogue()
    {
        // First tap finishes the line being typed; the next tap moves on.
        if (typewriterRoutine != null && storyTextRef != null)
        {
            StopCoroutine(typewriterRoutine);
            typewriterRoutine = null;
            storyTextRef.maxVisibleCharacters = 99999;
            return;
        }
        int lineCount = NamiCampaign.DialogueCount(game.CurrentDay, useIndonesian);
        if (dialogueIndex >= lineCount - 1)
        {
            game.OpenBriefing();
            return;
        }
        dialogueIndex = Mathf.Min(dialogueIndex + 1, lineCount - 1);
        DrawScreen();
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

    void BuildTutorialLayer()
    {
        tutorialComplete = PlayerPrefs.GetInt("NamiTutorialComplete", 0) != 0;
        tutorialLayer = Box(canvas, "Gameplay tutorial layer", 0, 0, 1400, 800, Color.clear);
        tutorialLayer.GetComponent<Image>().raycastTarget = false;
        tutorialHighlight = Box(tutorialLayer, "Tutorial target highlight", 0, 0, 100, 100, Color.clear);
        tutorialHighlight.GetComponent<Image>().raycastTarget = false;
        tutorialHighlightEdges = CreateTutorialFrame(tutorialHighlight, "Primary frame");
        tutorialSecondaryHighlight = Box(tutorialLayer, "Tutorial secondary target highlight", 0, 0, 100, 100, Color.clear);
        tutorialSecondaryHighlight.GetComponent<Image>().raycastTarget = false;
        tutorialSecondaryHighlightEdges = CreateTutorialFrame(tutorialSecondaryHighlight, "Secondary frame");
        tutorialCallout = Box(tutorialLayer, "Tutorial target callout", 0, 0, 220, 34, new Color32(255, 232, 92, 248));
        tutorialCallout.GetComponent<Image>().raycastTarget = false;
        tutorialCalloutText = Label(tutorialCallout, "", 5, 3, 210, 28, 12, Ink, FontStyle.Bold);
        tutorialCalloutText.alignment = TextAlignmentOptions.Center;
        tutorialCalloutText.characterSpacing = 1f;
        tutorialCalloutText.raycastTarget = false;
        tutorialPanel = Box(tutorialLayer, "Tutorial instruction panel", 204, 12, 936, 78, Ink);
        tutorialText = Label(tutorialPanel, "", 16, 8, 900, 62, 14, Cream, FontStyle.Bold);
        tutorialText.characterSpacing = 1f;
        tutorialText.enableAutoSizing = true;
        tutorialText.fontSizeMin = 11;
        tutorialText.fontSizeMax = 14;
        tutorialSkipButton = Action(tutorialLayer, useIndonesian ? "Lewati Tutorial" : "Skip Tutorial",
            1152, 18, 220, 62, Red, SkipTutorial);
        ConfigureCompactButtonLabel(tutorialSkipButton);
        tutorialFinishButton = Action(tutorialLayer, useIndonesian ? "Selesaikan Tutorial" : "Finish Tutorial",
            1152, 18, 220, 62, Green, FinishTutorial);
        ConfigureCompactButtonLabel(tutorialFinishButton);
        tutorialFinishButton.transform.parent.gameObject.SetActive(false);
        tutorialLayer.gameObject.SetActive(false);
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

    void UpdateTutorial()
    {
        if (tutorialLayer == null || game == null) return;
        if (tutorialComplete || game.Phase != GamePhase.Playing || game.IsPaused || game.CurrentDay != 1)
        {
            if (tutorialVisible) game.spawner.SetDropHighlights(false);
            tutorialLayer.gameObject.SetActive(false);
            return;
        }
        if (!tutorialVisible)
        {
            tutorialVisible = true;
            tutorialResolvedAtStart = game.PromptsCompleted;
        }
        tutorialLayer.gameObject.SetActive(true);

        PromptState state = game.prompts.State;
        if (state != PromptState.None) tutorialJobStarted = true;
        bool requestResolved = tutorialJobStarted && state == PromptState.None &&
            game.PromptsCompleted > tutorialResolvedAtStart;
        int desiredStep;
        if (requestResolved) desiredStep = 7;
        else
        {
            switch (state)
            {
                case PromptState.Offered: desiredStep = 2; break;
                case PromptState.CarryingPrompt:
                case PromptState.Processing: desiredStep = 3; break;
                case PromptState.ReadyAtMachine: desiredStep = 4; break;
                case PromptState.CarryingResult:
                    desiredStep = tutorialPlayer != null && tutorialPlayer.IsAutoWalking ? 6 : 5;
                    break;
                default:
                    desiredStep = game.spawner.FirstCustomerAtEntrance != null ||
                        game.spawner.FirstAssignedCustomer == null ? 0 : 1;
                    break;
            }
        }

        if (!tutorialStepInitialized)
        {
            tutorialStep = desiredStep;
            tutorialStepInitialized = true;
        }
        else if (tutorialPendingStep >= 0)
        {
            if (tutorialPendingStep != desiredStep)
            {
                tutorialPendingStep = desiredStep;
                tutorialTransitionUntil = Time.unscaledTime + .42f;
            }
            if (Time.unscaledTime >= tutorialTransitionUntil)
            {
                tutorialStep = tutorialPendingStep;
                tutorialPendingStep = -1;
            }
        }
        else if (desiredStep != tutorialStep)
        {
            tutorialPendingStep = desiredStep;
            tutorialTransitionUntil = Time.unscaledTime + .42f;
        }

        bool confirming = tutorialPendingStep >= 0;
        tutorialFinishing = tutorialStep == 7 && !confirming;
        tutorialSkipButton.transform.parent.gameObject.SetActive(!tutorialFinishing);
        tutorialFinishButton.transform.parent.gameObject.SetActive(tutorialFinishing);
        tutorialText.text = confirming ? TutorialConfirmationText() : TutorialInstruction(tutorialStep);
        tutorialText.color = confirming ? new Color32(130, 255, 181, 255) : Cream;
        tutorialHighlight.gameObject.SetActive(tutorialStep != 7);
        tutorialSecondaryHighlight.gameObject.SetActive(tutorialStep == 2 && promptOpen);
        tutorialCallout.gameObject.SetActive(tutorialStep != 7);
        game.spawner.SetDropHighlights(tutorialStep == 0);

        string targetLabel = confirming ? (useIndonesian ? "BERHASIL!" : "NICE WORK!") : TutorialTargetLabel(tutorialStep);
        switch (tutorialStep)
        {
            case 0:
                HighlightWorldTarget(game.spawner.FirstCustomerAtEntrance != null
                    ? game.spawner.FirstCustomerAtEntrance.transform : null, 112, 144);
                break;
            case 1:
                if (promptCard != null)
                    PositionUIHighlight(tutorialHighlight, promptCard.GetComponent<RectTransform>(), 6f);
                else Position(tutorialHighlight, 8, 52, 164, 82);
                break;
            case 2:
                if (promptOpen && selectedStyle == null && variantArea != null)
                {
                    PositionUIHighlight(tutorialHighlight, variantArea, 5f);
                    tutorialSecondaryHighlight.gameObject.SetActive(false);
                }
                else if (promptOpen && promptSpringButton != null && promptTidalButton != null)
                {
                    PositionUIHighlight(tutorialHighlight, promptSpringButton.GetComponent<RectTransform>(), 5f);
                    PositionUIHighlight(tutorialSecondaryHighlight, promptTidalButton.GetComponent<RectTransform>(), 5f);
                }
                else if (promptCard != null)
                {
                    PositionUIHighlight(tutorialHighlight, promptCard.GetComponent<RectTransform>(), 6f);
                    targetLabel = useIndonesian ? "KETUK UNTUK BUKA LAGI" : "TAP TO REOPEN ORDER";
                }
                break;
            case 3:
            case 4:
                MachineController targetMachine = game.prompts.CurrentMachine != null
                    ? game.prompts.CurrentMachine : tutorialSelectedMachine != null ? tutorialSelectedMachine : SelectTutorialMachine();
                HighlightWorldTarget(targetMachine != null ? targetMachine.transform : null, 170, 92);
                break;
            case 5:
            case 6:
                HighlightWorldTarget(game.prompts.CurrentCustomer != null ? game.prompts.CurrentCustomer.transform : null, 150, 150);
                break;
        }
        UpdateTutorialFrame(tutorialHighlight, tutorialHighlightEdges);
        UpdateTutorialFrame(tutorialSecondaryHighlight, tutorialSecondaryHighlightEdges);
        if (tutorialStep == 7) tutorialCallout.gameObject.SetActive(false);
        else PositionTutorialCallout(tutorialHighlight, targetLabel);
    }

    string TutorialInstruction(int step)
    {
        if (useIndonesian)
        {
            switch (step)
            {
                case 0: return "LANGKAH 1/5 · Ketuk atau seret pelanggan ke meja kosong yang disorot.";
                case 1: return "LANGKAH 2/5 · Ketuk pelanggan (atau kartunya di ANTREAN) untuk membaca permintaan.";
                case 2: return "LANGKAH 3/5 · Pilih prompt yang PALING JELAS, lalu pilih mesin. Prompt jelas = SPRING cukup.";
                case 3: return "TUNGGU · Mesin sedang memproses permintaan.";
                case 4: return "LANGKAH 4/5 · Mesin siap! Ketuk mesin untuk mengambil hasil.";
                case 5: return "LANGKAH 5/5 · Ketuk pelanggan untuk mengantarkan hasil.";
                case 6: return "Nami sedang menuju pelanggan. Tunggu pengantaran selesai.";
                default: return "PERMINTAAN SELESAI · Tekan Selesaikan Tutorial untuk menutup.";
            }
        }
        switch (step)
        {
            case 0: return "STEP 1/5 · Tap or drag the customer to a highlighted empty desk.";
            case 1: return "STEP 2/5 · Tap the customer (or their card in the CONVEYOR) to read the request.";
            case 2: return "STEP 3/5 · Pick the CLEAREST prompt, then a machine. A clear prompt lets cheap SPRING do the job.";
            case 3: return "WAIT · The machine is processing the request.";
            case 4: return "STEP 4/5 · Machine ready! Tap it to collect the result.";
            case 5: return "STEP 5/5 · Tap the customer to deliver the result.";
            case 6: return "Nami is walking to the customer. Wait for delivery.";
            default: return "REQUEST COMPLETE · Press Finish Tutorial to close.";
        }
    }

    string TutorialConfirmationText() => useIndonesian
        ? "BERHASIL! Target berikutnya segera disorot."
        : "NICE WORK! Highlighting the next target...";

    string TutorialTargetLabel(int step)
    {
        if (useIndonesian)
        {
            switch (step)
            {
                case 0: return "SERET KE MEJA KOSONG";
                case 1: return "KETUK KARTU PESANAN";
                case 2: return selectedStyle == null ? "PILIH PROMPT TERJELAS" : "PILIH MESIN";
                case 3: return "TUNGGU HINGGA SIAP";
                case 4: return "KETUK UNTUK MENGAMBIL";
                case 5: return "KETUK PELANGGAN";
                default: return "PENGANTARAN BERLANGSUNG";
            }
        }
        switch (step)
        {
            case 0: return "DRAG TO AN EMPTY DESK";
            case 1: return "TAP THE ORDER CARD";
            case 2: return selectedStyle == null ? "PICK THE CLEAREST PROMPT" : "CHOOSE A MACHINE";
            case 3: return "WAIT UNTIL READY";
            case 4: return "TAP TO COLLECT";
            case 5: return "TAP THE CUSTOMER";
            default: return "DELIVERY IN PROGRESS";
        }
    }

    void PositionTutorialCallout(RectTransform frame, string text)
    {
        if (tutorialCallout == null || frame == null) return;
        tutorialCalloutText.text = text;
        float width = tutorialCallout.rect.width;
        float height = tutorialCallout.rect.height;
        float x = Mathf.Clamp(frame.anchoredPosition.x + frame.rect.width * .5f - width * .5f,
            8f, Mathf.Max(8f, tutorialLayer.rect.width - width - 8f));
        float top = -frame.anchoredPosition.y;
        float y = top - height - 8f;
        if (y < 8f) y = top + frame.rect.height + 8f;
        y = Mathf.Clamp(y, 8f, Mathf.Max(8f, tutorialLayer.rect.height - height - 8f));
        Position(tutorialCallout, x, y, width, height);
    }

    MachineController SelectTutorialMachine()
    {
        if (game == null || game.prompts == null || game.prompts.CurrentPrompt == null) return spring;
        bool needsTidal = PromptCraft.IsComplex(game.prompts.CurrentPrompt) && game.resources.Water >= 14;
        return needsTidal && tidal != null ? tidal : spring;
    }

    void HighlightWorldTarget(Transform target, float width, float height) =>
        PositionWorldHighlight(tutorialHighlight, target, width, height);

    void PositionWorldHighlight(RectTransform highlight, Transform target, float width, float height)
    {
        if (target == null || Camera.main == null)
        {
            Position(highlight, 400, 120, width, height);
            return;
        }
        Collider2D collider = target.GetComponent<Collider2D>();
        if (collider == null) collider = target.GetComponentInChildren<Collider2D>();
        if (collider != null)
        {
            PositionWorldBoundsHighlight(highlight, collider.bounds, 7f);
            return;
        }
        Vector3 screenPoint = Camera.main.WorldToScreenPoint(target.position);
        Vector2 localPoint;
        if (!TryScreenPointToLayer(highlight.parent as RectTransform, screenPoint, out localPoint))
        {
            Position(highlight, 400, 120, width, height);
            return;
        }
        Position(highlight, localPoint.x - width * .5f, -localPoint.y - height * .5f, width, height);
    }

    void PositionUIHighlight(RectTransform highlight, RectTransform target, float padding)
    {
        if (highlight == null || target == null) return;
        Vector3[] worldCorners = new Vector3[4];
        Vector3[] screenCorners = new Vector3[4];
        target.GetWorldCorners(worldCorners);
        for (int i = 0; i < worldCorners.Length; i++)
            screenCorners[i] = RectTransformUtility.WorldToScreenPoint(null, worldCorners[i]);
        PositionScreenProjectedHighlight(highlight, screenCorners, padding);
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

    static void ConfigureCompactButtonLabel(Button button)
    {
        if (button == null) return;
        TMP_Text label = button.GetComponentInChildren<TMP_Text>();
        label.characterSpacing = 1f;
        label.enableAutoSizing = true;
        label.fontSizeMin = 10;
        label.fontSizeMax = 15;
    }

    void SkipTutorial() => FinishTutorial();

    void FinishTutorial()
    {
        tutorialComplete = true;
        tutorialVisible = false;
        tutorialFinishing = false;
        tutorialLayer?.gameObject.SetActive(false);
        game?.spawner?.SetDropHighlights(false);
        PlayerPrefs.SetInt("NamiTutorialComplete", 1);
        PlayerPrefs.Save();
        if (game != null && game.IsTutorialRun) game.EndTutorialRun();
    }

    public void OnNewRun() => game.NewRun();
    public void OnContinue() => game.ContinueRun();
    public void OnStartShift() => game.StartShift();
    public void OnAcceptPrompt() => game.prompts.AcceptPrompt();
    public void OnRejectPrompt()
    {
        if (game != null && game.IsTutorialRun) return;
        game?.prompts?.RejectPrompt();
    }
    public void OnOpenMachineSelection()
    {
        ClearSheet();
        sheet.sizeDelta = new Vector2(840, 430);
        Label(sheet, useIndonesian ? "Pilih mesin" : "Choose a machine", 32, 28, 600, 38, 28, Cream, FontStyle.Bold);
        Label(sheet, useIndonesian
            ? "Cadangan air: " + game.resources.Water + " air · permintaan bermanfaat"
            : "Your reservoir: " + game.resources.Water + " water · useful prompt", 32, 76, 700, 25, 15, Cyan);
        var left = Box(sheet, "Spring card", 32, 120, 370, 268, Hex("1D1A22"));
        Label(left, "SPRING", 168, 22, 170, 28, 21, Cream, FontStyle.Bold);
        Label(left, useIndonesian ? "-8 air · cepat\nKualitas: dasar" : "-8 water · fast\nQuality: basic", 168, 68, 180, 64, 16, Cream);
        Action(left, useIndonesian ? "Gunakan SPRING (-8)" : "Use SPRING (-8)", 16, 190, 338, 58, Blue, OnUseSpring);
        var right = Box(sheet, "Tidal card", 438, 120, 370, 268, Hex("1D1A22"));
        Label(right, "TIDAL", 168, 22, 170, 28, 21, Cream, FontStyle.Bold);
        Label(right, useIndonesian ? "-14 air · lambat\nKualitas: terbaik" : "-14 water · slow\nQuality: best", 168, 68, 180, 64, 16, Cream);
        Action(right, useIndonesian ? "Gunakan TIDAL (-14)" : "Use TIDAL (-14)", 16, 190, 338, 58, Blue, OnUseTidal);
        Action(sheet, "X", 748, 24, 62, 62, Raised, OnCloseMachineSelection);
    }
    public void OnUseSpring() => SelectMachine(spring);
    public void OnUseTidal() => SelectMachine(tidal);
    void SelectMachine(MachineController machine)
    {
        HideMachineSelection();
        FindAnyObjectByType<PlayerInteraction>()?.QueueMachine(machine);
    }
    public void OnCollectResult() => Use(game.prompts.CurrentMachine);
    public void OnDeliverResult() => FindAnyObjectByType<PlayerInteraction>()?.QueueCustomer(game.prompts.CurrentCustomer);
    public void OnDiscardJob() => FindAnyObjectByType<PlayerInteraction>()?.QueueDiscard();
    public void OnPause() => game.Pause();
    public void OnResume() => game.Resume();
    public void OnNextDay() => game.NextDayOrEnding();
    public void OnRestartShift() => game.RestartShift();
    public void OnBackToMenu() => game.BackToMainMenu();
    public void OnCloseReaction() { reactionUntil = 0f; }
    public void OnCloseMachineSelection() { if (built) DrawScreen(); }

    static Color Hex(string s) { ColorUtility.TryParseHtmlString("#" + s, out var c); return c; }
    RectTransform Box(Transform parent, string name, float x, float y, float w, float h, Color color)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);
        var rect = obj.GetComponent<RectTransform>(); Position(rect, x, y, w, h);
        Image image = obj.GetComponent<Image>();
        image.color = color;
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
        label.text = LocalizeText(text);
        label.fontSize = size;
        label.fontStyle = style == FontStyle.Bold ? FontStyles.Bold : FontStyles.Normal;
        label.characterSpacing = 5f;
        label.color = color;
        label.raycastTarget = false;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.overflowMode = TextOverflowModes.Truncate;
        return label;
    }

    Image Avatar(Transform parent, string name, float x, float y, float width, float height)
    {
        Image image = Box(parent, name, x, y, width, height, Color.white).GetComponent<Image>();
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    string LocalizeText(string text)
    {
        if (!useIndonesian || string.IsNullOrEmpty(text)) return text;
        switch (text)
        {
            case "CONVEYOR": return "ANTREAN";
            case "Patience": return "Kesabaran";
            case "Water": return "Air";
            case "Happiness": return "Kebahagiaan";
            case "Social": return "Sosial";
            case "User Happiness": return "Kebahagiaan Pengguna";
            case "Social Progress": return "Kemajuan Sosial";
            case "RIVER · HEALTHY": return "SUNGAI · SEHAT";
            case "RIVER · DRYING": return "SUNGAI · MENYUSUT";
            case "RIVER · DROUGHT": return "SUNGAI · KEKERINGAN";
            case "IDLE": return "SIAGA";
            case "Tap prompt card on the conveyor to read it.": return "Ketuk kartu antrean untuk membaca permintaan.";
            case "SHIFT BRIEFING": return "PENGANTAR SHIFT";
            case "Your final stats": return "Statistik akhir";
            case "DID YOU KNOW?": return "TAHUKAH KAMU?";
            case "Restart (Day 1)": return "Ulangi (Hari 1)";
            case "Main Menu": return "Menu Utama";
            case "SHIFT SUMMARY": return "RINGKASAN SHIFT";
            case "This shift": return "Shift ini";
            case "Prompts accepted": return "Permintaan diterima";
            case "Prompts rejected": return "Permintaan ditolak";
            case "Customers timed out": return "Pelanggan kehabisan waktu";
            case "Water used": return "Air digunakan";
            case "Stat changes": return "Perubahan statistik";
            case "ENVIRONMENT SNAPSHOT": return "KONDISI LINGKUNGAN";
            case "Save & quit to menu": return "Simpan dan kembali ke menu";
            case "See ending  >": return "Lihat akhir cerita  >";
            case "Next day  >": return "Hari berikutnya  >";
            case "Customer reaction": return "Reaksi pelanggan";
            case "Drop the customer onto an available workstation.": return "Lepaskan pelanggan di meja kerja yang kosong.";
            case "No clear route to that destination.": return "Tidak ada jalur yang aman ke tujuan tersebut.";
            case "Tap a customer or machine to interact.": return "Ketuk pelanggan atau mesin untuk berinteraksi.";
            case "No valid save found.": return "Data simpanan tidak ditemukan atau tidak valid.";
            case "Office worker · asking for help": return "Pekerja kantor · meminta bantuan";
            case "Reject / Discard": return "Tolak / Buang";
            case "Accept / Process": return "Terima / Proses";
            case "Choose a machine": return "Pilih mesin";
            case "Your reservoir: ": return "Cadangan air: ";
            case "Use SPRING (-8)": return "Gunakan SPRING (-8)";
            case "Use TIDAL (-14)": return "Gunakan TIDAL (-14)";
            case "Back": return "Kembali";
            case "GOT IT": return "MENGERTI";
            case "Settings": return "Pengaturan";
            case "About": return "Tentang";
            case "How to Play": return "Cara Bermain";
            case "Play": return "Main";
            case "RESUME SHIFT": return "LANJUTKAN SHIFT";
            case "Restart this shift": return "Ulangi shift ini";
            case "Back to menu": return "Kembali ke menu";
            case "HANDS FULL": return "TANGAN PENUH";
            case "PROCESSING": return "MEMPROSES";
            case "RESULT IN HANDS": return "HASIL DI TANGAN";
            case "READY!": return "SIAP!";
            case "Waiting for a customer": return "Menunggu pelanggan";
            case "HANDS FULL. Tap SPRING -8 or TIDAL -14.": return "TANGAN PENUH. Ketuk SPRING -8 atau TIDAL -14.";
            case "You must be holding a prompt to process it.": return "Kamu harus memegang kartu permintaan untuk memprosesnya.";
            case "Still processing. Wait for READY.": return "Masih diproses. Tunggu hingga SIAP.";
            case "Not enough water! Choose another machine or reject the job.": return "Air tidak cukup! Pilih mesin lain atau tolak pekerjaan.";
            case "No finished result at this machine.": return "Belum ada hasil di mesin ini.";
            case "RESULT IN HANDS. Tap the seated customer to deliver.": return "HASIL DI TANGAN. Ketuk pelanggan yang duduk untuk mengantar.";
            case "Move closer to the customer to deliver.": return "Dekati pelanggan untuk mengantar hasil.";
            case "Collect a finished result first.": return "Ambil hasil yang selesai terlebih dahulu.";
            case "Finish your current job first.": return "Selesaikan pekerjaan saat ini terlebih dahulu.";
            case "Prompt rejected. Customer leaves.": return "Permintaan ditolak. Pelanggan pergi.";
            case "Review the request, then choose an action.": return "Tinjau permintaan, lalu pilih tindakan.";
            case "Tap the machine to collect the result.": return "Ketuk mesin untuk mengambil hasil.";
            case "Tap the seated customer to deliver.": return "Ketuk pelanggan yang duduk untuk mengantar hasil.";
            case "Customer leaves >": return "Pelanggan pergi >";
            case "The intake desk is clear.": return "Meja penerimaan kosong.";
            case "Take a breath": return "Tarik napas";
            case "Your customers and machines will wait.\nProgress is saved after each completed shift.": return "Pelanggan dan mesin akan menunggu.\nProgres tersimpan setelah setiap shift selesai.";
            case "1. Drag a customer to an empty desk.\n2. Tap their CONVEYOR card to read the request.\n3. Choose SPRING or TIDAL to process it.":
                return "1. Seret pelanggan ke meja kosong.\n2. Ketuk kartu di ANTREAN untuk membaca permintaan.\n3. Pilih SPRING atau TIDAL untuk memprosesnya.";
            default:
                if (text.StartsWith("NEW CUSTOMER · ", StringComparison.Ordinal))
                    return text.Replace("NEW CUSTOMER · ", "PELANGGAN BARU · ");
                if (text.StartsWith("Water deducted -", StringComparison.Ordinal))
                    return text.Replace("Water deducted -", "Air berkurang -").Replace("Processing with", "Memproses dengan");
                if ((text.StartsWith("SPRING READY!", StringComparison.Ordinal) || text.StartsWith("TIDAL READY!", StringComparison.Ordinal)) &&
                    text.Contains("Tap the machine to collect."))
                    return text.Replace("READY!", "SIAP!").Replace("Tap the machine to collect.", "Ketuk mesin untuk mengambil hasil.");
                if (text.StartsWith("Customer waited too long", StringComparison.Ordinal))
                    return text.Replace("Customer waited too long", "Pelanggan terlalu lama menunggu").Replace("Happiness", "Kebahagiaan");
                if (text.StartsWith("Customer", StringComparison.Ordinal) && text.EndsWith("leaves.", StringComparison.Ordinal))
                    return text.Replace("Customer", "Pelanggan").Replace("leaves.", "pergi.");
                return text;
        }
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
        var frame = Box(parent, text + " frame", x, y, w, h, Color.black);
        var box = Box(frame, text + " surface", 3, 3, w - 6, h - 6, color);
        var button = box.gameObject.AddComponent<Button>();
        var colors = button.colors; colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f); colors.pressedColor = new Color(.8f, .8f, .8f); colors.disabledColor = new Color(.45f, .45f, .45f, .55f); button.colors = colors;
        button.targetGraphic = box.GetComponent<Image>();
        if (tap && game.Sound != null) button.onClick.AddListener(game.Sound.Tap);
        button.onClick.AddListener(callback);
        var label = Label(box, text, 10, 0, w - 20, h - 6, 15, Cream, FontStyle.Bold);
        label.alignment = TextAlignmentOptions.Center;
        return button;
    }
}
