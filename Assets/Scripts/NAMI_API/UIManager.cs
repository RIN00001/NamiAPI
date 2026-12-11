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
        if (FindFirstObjectByType<EventSystem>() == null)
        {
            var events = new GameObject("UI Event System", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            events.AddComponent<InputSystemUIInputModule>();
#else
            events.AddComponent<StandaloneInputModule>();
#endif
        }
        foreach (var machine in FindObjectsByType<MachineController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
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
        for (int i = 0; i < upcomingAvatars.Length; i++)
        {
            var slot = Box(sidebar, "Queue slot " + (i + 2), 14, 199 + i * 48, 152, 34, Hex("3A3942"));
            upcomingAvatars[i] = Avatar(slot, "Customer avatar", 6, 5, 24, 24);
            upcomingNumbers[i] = Label(slot, "", 36, 2, 28, 14, 10, Cyan, FontStyle.Bold);
            upcomingTitles[i] = Label(slot, "", 36, 16, 110, 15, 9, Muted);
            upcomingButtons[i] = slot.gameObject.AddComponent<Button>();
            upcomingButtons[i].targetGraphic = slot.GetComponent<Image>();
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
        Box(ops, "Action status", 8, 282, 262, 172, Card);
        progress = Label(ops, "IDLE", 22, 300, 230, 30, 20, Cream, FontStyle.Bold);
        instruction = Label(ops, "Tap prompt card on the conveyor to read it.", 22, 342, 230, 70, 14, Muted);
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
        BuildWorkstationHighlightLayer();
        BuildTutorialLayer();
        built = true;
        Refresh();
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
            lastPhase = game.Phase; lastPaused = game.IsPaused;
            DrawScreen();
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
        waterFill.fillAmount = r.Water / 100f; happinessFill.fillAmount = r.Happiness / 100f; socialFill.fillAmount = r.Social / 100f;
        waterFill.color = r.Water < 30 ? Red : Blue;

        var p = game.prompts;
        CustomerController customer = p.CurrentCustomer != null ? p.CurrentCustomer : game.spawner.FirstAssignedCustomer;
        bool promptOnConveyor = p.State == PromptState.None || p.State == PromptState.Offered;
        PromptData[] scheduled = game.days != null ? game.days.PromptsForCurrentDay() : new PromptData[0];
        CustomerController conveyorCustomer = p.State == PromptState.Offered
            ? p.CurrentCustomer : game.spawner.FirstAssignedCustomer;
        if (game.spawner.IsDayComplete) conveyorCustomer = null;
        int currentNumber = conveyorCustomer != null ? conveyorCustomer.QueueNumber : 0;
        bool canOpenQueue = game.IsGameplayActive && promptOnConveyor && conveyorCustomer != null &&
            conveyorCustomer.Status == CustomerStatus.Waiting;
        RefreshConveyor(promptOnConveyor, conveyorCustomer, currentNumber, scheduled, canOpenQueue);

        float patienceRatio = customer == null || customer.PatienceTotal <= 0f
            ? 0f : Mathf.Clamp01(customer.PatienceRemaining / customer.PatienceTotal);
        bool showConveyorPatience = promptOnConveyor && customer != null;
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
        patienceFill.color = customer != null && patienceRatio < .25f ? Red : Green;
        if (promptPatienceText != null)
            promptPatienceText.text = customer == null ? "" : Mathf.CeilToInt(customer.PatienceRemaining) + "s";
        if (promptPatienceFill != null) promptPatienceFill.fillAmount = patienceRatio;
        switch (p.State)
        {
            case PromptState.None:
                progress.text = useIndonesian ? "SIAGA" : "IDLE";
                instruction.text = useIndonesian ? "Ketuk kartu antrean untuk membaca permintaan." : "Tap the prompt card on the conveyor to read it.";
                break;
            case PromptState.Offered:
                progress.text = useIndonesian ? "SIAGA" : "IDLE";
                instruction.text = useIndonesian ? "Tinjau permintaan, lalu pilih tindakan." : "Review the request, then choose an action.";
                break;
            case PromptState.CarryingPrompt:
                progress.text = useIndonesian ? "TANGAN PENUH" : "HANDS FULL";
                instruction.text = useIndonesian ? "Ketuk SPRING -8 atau TIDAL -14 untuk memproses." : "Tap SPRING -8 or TIDAL -14 to process.";
                break;
            case PromptState.Processing:
                progress.text = useIndonesian ? "MEMPROSES" : "PROCESSING";
                instruction.text = useIndonesian
                    ? "Sedang diproses dengan " + p.CurrentMachine.Type.ToString().ToUpperInvariant() + "..."
                    : "Processing with " + p.CurrentMachine.Type.ToString().ToUpperInvariant() + "...";
                break;
            case PromptState.ReadyAtMachine:
                progress.text = useIndonesian ? "SIAP!" : "READY!";
                instruction.text = useIndonesian ? "Ketuk mesin untuk mengambil hasil." : "Tap the machine to collect the result.";
                break;
            default:
                progress.text = useIndonesian ? "HASIL DI TANGAN" : "RESULT IN HANDS";
                instruction.text = useIndonesian ? "Ketuk pelanggan yang duduk untuk mengantar hasil." : "Tap the seated customer to deliver.";
                break;
        }
        int totalCustomers = game.spawner.ScheduledCount;
        int activeCustomerNumber = totalCustomers == 0 ? 0 : customer != null
            ? customer.QueueNumber : Mathf.Min(Mathf.Max(1, game.spawner.NextPromptIndex), totalCustomers);
        shiftClock.text = game.ShiftClock + " · " + (useIndonesian ? "Pelanggan " : "Customer ") + activeCustomerNumber + "/" + totalCustomers;
        bool active = game.IsGameplayActive;
        promptCard.interactable = active && canOpenQueue;
        pauseButton.interactable = game.Phase == GamePhase.Playing && !game.IsPaused;
        bool showToast = Time.unscaledTime < messageUntil;
        toastFrame.gameObject.SetActive(showToast);
        if (showToast) toast.text = LocalizeText(message);
        UpdatePromptResourceStatus();
        UpdateTutorial();
    }

    void RefreshConveyor(bool promptOnConveyor, CustomerController customer, int currentNumber,
        PromptData[] scheduled, bool canOpenQueue)
    {
        bool showCurrent = promptOnConveyor && customer != null;
        currentConveyorCustomer = showCurrent ? customer : null;
        PromptData current = currentConveyorCustomer != null ? currentConveyorCustomer.Prompt : null;
        currentCardBackground.color = showCurrent ? Raised : Hex("3A3942");
        currentQueueNumber.text = showCurrent ? "#" + currentNumber : "";
        currentCustomerAvatar.gameObject.SetActive(showCurrent);
        currentCustomerAvatar.sprite = showCurrent ? currentConveyorCustomer.Portrait : null;
        request.text = showCurrent ? NamiCampaign.LocalizedPromptTitle(current, useIndonesian) :
            game.spawner.FirstCustomerAtEntrance != null
                ? (useIndonesian ? "Seret pelanggan ke meja kosong" : "Drag a customer to an empty desk") :
                (useIndonesian ? "Menunggu pelanggan" : "Waiting for a customer");
        RectTransform requestRect = request.rectTransform;
        requestRect.anchoredPosition = showCurrent ? new Vector2(48f, -8f) : new Vector2(7f, -6f);
        requestRect.sizeDelta = showCurrent ? new Vector2(96f, 58f) : new Vector2(138f, 76f);

        waitingQueue.Clear();
        foreach (CustomerController activeCustomer in game.spawner.ActiveCustomers)
        {
            if (activeCustomer == null || (activeCustomer.Status != CustomerStatus.Waiting &&
                activeCustomer.Status != CustomerStatus.Arriving)) continue;
            if (showCurrent && activeCustomer.Prompt == current) continue;
            waitingQueue.Add(activeCustomer);
        }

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
            upcomingNumbers[i].text = visible
                ? "#" + (queuedCustomer != null ? queuedCustomer.QueueNumber : FindPromptNumber(scheduled, queuedPrompt)) : "";
            upcomingTitles[i].text = visible ? NamiCampaign.LocalizedPromptTitle(queuedPrompt, useIndonesian) : "";
            upcomingAvatars[i].sprite = visible ? NamiWorld.CustomerPortraitFor(queuedPrompt.customerName) : null;
            upcomingButtons[i].interactable = queuedCustomer != null && queuedCustomer.CanInteract &&
                game.IsGameplayActive && game.prompts.State == PromptState.None && !game.IsTutorialRun;
        }
        promptCard.interactable = canOpenQueue;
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
        if (game.prompts.State == PromptState.CarryingPrompt)
            game.prompts.TryStartProcessing(machine);
        else if (game.prompts.State == PromptState.ReadyAtMachine && game.prompts.CurrentMachine == machine)
            game.prompts.TryCollectResult(machine);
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
            if (game.IsTutorialRun)
                Action(sheet, useIndonesian ? "Lewati Tutorial" : "Skip Tutorial", 44, 558, 612, 46, Red, SkipTutorial);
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
        Label(dialogueBox, line.speaker, 42, 30, 760, 38, 23, Hex("237C93"), FontStyle.Bold);
        TMP_Text storyText = Label(dialogueBox, line.text, 42, 80, 1160, 90, 21, Ink);
        storyText.characterSpacing = 1f;
        storyText.enableAutoSizing = true;
        storyText.fontSizeMin = 14;
        storyText.fontSizeMax = 21;
        bool finalLine = dialogueIndex >= NamiCampaign.DialogueCount(game.CurrentDay, useIndonesian) - 1;
        Button nextDialogue = Action(dialogueBox, finalLine
            ? (useIndonesian ? "Lanjut ke pengantar shift  →" : "Continue to shift briefing  →")
            : (useIndonesian ? "Lanjut  →" : "Continue  →"),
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
        var imageFrame = Box(card, "River snapshot frame", 510, 34, 490, 438, Panel);
        ImageArtCover(imageFrame, "Veridian river snapshot", CurrentRiverSnapshot(), 0, 0, 490, 438);
        Action(card, useIndonesian ? "Mulai shift  →" : "Start shift  →", 510, 504, 490, 92, Blue, OnStartShift);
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

        Button quit = Action(sheet, "Save & quit to menu", 52, 546, 320, 48, Color.clear, OnBackToMenu);
        quit.GetComponent<Image>().color = Color.clear;
        TMP_Text quitLabel = quit.GetComponentInChildren<TMP_Text>();
        quitLabel.color = Cyan;
        quitLabel.fontSize = 13;
        quitLabel.enableAutoSizing = true;
        quitLabel.fontSizeMin = 11;
        quitLabel.fontSizeMax = 13;
        Action(sheet, game.days.IsLastDay ? "See ending  →" : "Next day  →", 822, 486, 424, 82, Blue, OnNextDay);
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
        string change = before + " → " + after + " (" + (delta > 0 ? "+" : "") + delta + ")";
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
        Heading(useIndonesian ? "PENGATURAN" : "SETTINGS", useIndonesian ? "Bahasa" : "Language",
            useIndonesian ? "Pilih bahasa antarmuka." : "Choose the interface language.");
        Action(sheet, useIndonesian ? "English" : "Bahasa Indonesia", 44, 390, 612, 52, Raised, ToggleLanguage);
        Action(sheet, useIndonesian ? "Mulai run baru" : "Start a new run", 44, 460, 612, 52, Raised, OnNewRun);
        Action(sheet, useIndonesian ? "Kembali" : "Back", 44, 530, 612, 52, Blue, DrawScreen);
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
        if (game.prompts.State == PromptState.Offered)
        {
            ShowPromptDetail(game.prompts.CurrentPrompt);
            return;
        }
        if (game.prompts.State != PromptState.None) return;
        CustomerController customer = currentConveyorCustomer;
        if (customer != null && customer.Status == CustomerStatus.Waiting)
            game.prompts.TryOffer(customer);
    }

    public void ShowPromptDetail(PromptData p)
    {
        if (!built || p == null) return;
        promptOpen = true;
        ClearSheet();
        sheet.sizeDelta = new Vector2(960, 450);
        sheet.GetComponent<Image>().color = Cream;
        if (sheet.Find("Top accent") != null) sheet.Find("Top accent").gameObject.SetActive(false);
        sheet.anchorMin = sheet.anchorMax = new Vector2(.5f, .5f);
        sheet.pivot = new Vector2(.5f, .5f);
        float hiddenBelowScreen = Mathf.Max(450f, (overlay.rect.height + sheet.sizeDelta.y) * .5f);
        sheet.anchoredPosition = new Vector2(0f, -hiddenBelowScreen);
        Box(sheet, "Bottom sheet handle", 444, 8, 72, 8, Hex("A7A7A7"));
        int queueNumber = game.prompts.CurrentCustomer != null ? game.prompts.CurrentCustomer.QueueNumber : 1;
        TMP_Text title = Label(sheet, "#" + queueNumber + "   " + NamiCampaign.LocalizedPromptTitle(p, useIndonesian),
            28, 24, 790, 44, 26, Ink, FontStyle.Bold);
        title.characterSpacing = 1f;
        Action(sheet, "X", 855, 18, 72, 72, Raised, HidePromptDetail);
        var copy = Box(sheet, "Prompt copy", 28, 82, 904, 84, Hex("F0EEF0"));
        TMP_Text description = Label(copy, NamiCampaign.LocalizedPromptDescription(p, useIndonesian),
            18, 10, 868, 64, 16, Ink);
        description.characterSpacing = 1f;
        description.enableAutoSizing = true;
        description.fontSizeMin = 12;
        description.fontSizeMax = 16;
        var profile = Box(sheet, "Customer profile", 28, 180, 904, 82, Hex("D9D9D9"));
        Sprite customerPortrait = game.prompts.CurrentCustomer != null
            ? game.prompts.CurrentCustomer.Portrait : NamiWorld.CustomerPortraitFor(p.customerName);
        ImageArt(profile, "Customer avatar", customerPortrait, 12, 12, 58, 58);
        Label(profile, p.customerName, 88, 10, 450, 26, 18, Ink, FontStyle.Bold).characterSpacing = 1f;
        TMP_Text customerContext = Label(profile, NamiCampaign.LocalizedCustomerContext(p, useIndonesian),
            88, 40, 560, 26, 14, Ink);
        customerContext.characterSpacing = 0f;
        customerContext.enableAutoSizing = true;
        customerContext.fontSizeMin = 11;
        customerContext.fontSizeMax = 14;
        Label(profile, useIndonesian ? "Kesabaran" : "Patience", 690, 10, 100, 20, 13, Ink);
        promptPatienceText = Label(profile, "", 800, 10, 78, 20, 13, Ink, FontStyle.Bold);
        promptPatienceText.alignment = TextAlignmentOptions.MidlineRight;
        promptPatienceFill = Bar(profile, "Profile patience", 690, 40, 188, 9, Green);
        var badge = Box(profile, "Reservoir badge", 690, 54, 188, 22, Raised);
        promptReservoirBadge = badge.GetComponent<Image>();
        promptReservoirText = Label(badge, "", 4, 1, 180, 20, 11, Cream, FontStyle.Bold);
        promptReservoirText.alignment = TextAlignmentOptions.Center;
        promptReservoirText.characterSpacing = 1f;
        promptReservoirText.enableAutoSizing = true;
        promptReservoirText.fontSizeMin = 9;
        promptReservoirText.fontSizeMax = 11;

        promptSpringButton = Action(sheet, useIndonesian ? "SPRING -8 air" : "SPRING -8 water",
            28, 282, 272, 48, Blue, () => UsePromptMachine(spring));
        promptTidalButton = Action(sheet, useIndonesian ? "TIDAL -14 air" : "TIDAL -14 water",
            310, 282, 272, 48, Blue, () => UsePromptMachine(tidal));
        ConfigureCompactButtonLabel(promptSpringButton);
        ConfigureCompactButtonLabel(promptTidalButton);

        promptRejectButton = Action(sheet, useIndonesian ? "Tolak / Buang" : "Reject / Discard", 28, 360, 442, 70, Red, OnRejectPrompt);
        Action(sheet, useIndonesian ? "Kembali" : "Back", 490, 360, 442, 70, Raised, HidePromptDetail);
        UpdatePromptResourceStatus();
        promptSlideRoutine = StartCoroutine(SlidePromptSheet());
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
        if (machine == null || game == null || game.prompts == null || game.prompts.State != PromptState.Offered)
            return;
        if (!game.prompts.AcceptPrompt()) return;
        if (game.IsTutorialRun) tutorialSelectedMachine = machine;
        FindAnyObjectByType<PlayerInteraction>()?.QueueMachine(machine);
    }

    void UpdatePromptResourceStatus()
    {
        if (!promptOpen || game == null || game.resources == null) return;
        int availableWater = game.resources.Water;
        bool springAvailable = availableWater >= 8;
        bool tidalAvailable = availableWater >= 14;
        if (promptSpringButton != null) promptSpringButton.interactable = springAvailable;
        if (promptTidalButton != null) promptTidalButton.interactable = tidalAvailable;
        if (promptRejectButton != null) promptRejectButton.interactable = !game.IsTutorialRun;
        if (promptReservoirBadge != null)
            promptReservoirBadge.color = availableWater < 30 ? Red : availableWater < 60 ? Hex("D99B2B") : Green;
        if (promptReservoirText != null)
            promptReservoirText.text = (useIndonesian ? "Cadangan air: " : "Reservoir: ") + availableWater + "%";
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
        if (built) DrawScreen();
    }
    public void HideMachineSelection() { if (built && overlay != null && overlay.gameObject.activeSelf) DrawScreen(); }
    public void ShowMessage(string text)
    {
        message = LocalizeText(text);
        messageUntil = Time.unscaledTime + 2.5f;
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
        int socialChange, bool isJunkPrompt, PromptData prompt = null)
    {
        if (!built) { ShowMessage(text); return; }
        ClearSheet();
        sheet.sizeDelta = new Vector2(720, 420);
        Label(sheet, useIndonesian ? "Reaksi pelanggan" : "Customer reaction", 34, 30, 580, 38, 27, Cream, FontStyle.Bold);
        ImageArt(sheet, "Reaction avatar", customerPortrait != null ? customerPortrait : NamiWorld.CustomerPortraitFor(""), 58, 106, 82, 118);
        Label(sheet, "☺", 178, 104, 50, 50, 34, Hex("F3D51F"), FontStyle.Bold);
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
                ? "Permintaan “" + topic + "” tidak seharusnya menyesatkan orang."
                : "I shouldn't help mislead people with “" + topic + ".”";
            thanks = useIndonesian
                ? "Aku akan memakai AI untuk hal yang lebih jujur."
                : "I'll use AI for something more honest.";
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
        else
        {
            if (useIndonesian)
                reactionText = reactionText == "Customer satisfied!" ? "Pelanggan puas!" :
                    reactionText == "Customer disappointed with the result." ? "Pelanggan kecewa dengan hasilnya." : reactionText;
            thanks = useIndonesian ? "Terima kasih atas bantuanmu." : "Thanks for your help.";
        }
        TMP_Text reactionDialogue = Label(sheet, "“" + reactionText + "\n" + thanks + "”", 220, 100, 450, 124, 18, Cream);
        reactionDialogue.characterSpacing = 0f;
        reactionDialogue.enableAutoSizing = true;
        reactionDialogue.fontSizeMin = 13;
        reactionDialogue.fontSizeMax = 18;
        reactionDialogue.textWrappingMode = TextWrappingModes.Normal;
        reactionDialogue.overflowMode = TextOverflowModes.Overflow;
        reactionDialogue.alignment = TextAlignmentOptions.MidlineLeft;
        Button happinessBadge = Action(sheet,
            (useIndonesian ? "Kebahagiaan " : "Happiness ") + SignedChange(happinessChange),
            225, 258, 170, 40, happinessChange < 0 ? Red : Hex("F3D51F"), () => { });
        TMP_Text happinessBadgeLabel = happinessBadge.GetComponentInChildren<TMP_Text>();
        happinessBadgeLabel.characterSpacing = 1f;
        happinessBadgeLabel.enableAutoSizing = true;
        happinessBadgeLabel.fontSizeMin = 10;
        happinessBadgeLabel.fontSizeMax = 14;
        Button socialBadge = Action(sheet,
            (useIndonesian ? "Sosial " : "Social ") + SignedChange(socialChange),
            400, 258, 130, 40, socialChange < 0 ? Red : Green, () => { });
        TMP_Text socialBadgeLabel = socialBadge.GetComponentInChildren<TMP_Text>();
        socialBadgeLabel.characterSpacing = 1f;
        socialBadgeLabel.enableAutoSizing = true;
        socialBadgeLabel.fontSizeMin = 10;
        socialBadgeLabel.fontSizeMax = 14;
        Button waterBadge = Action(sheet, useIndonesian ? "Air -" + waterCost : "Water -" + waterCost,
            535, 258, 150, 40, Blue, () => { });
        TMP_Text waterBadgeLabel = waterBadge.GetComponentInChildren<TMP_Text>();
        waterBadgeLabel.characterSpacing = 1f;
        waterBadgeLabel.enableAutoSizing = true;
        waterBadgeLabel.fontSizeMin = 10;
        waterBadgeLabel.fontSizeMax = 14;
        Action(sheet, useIndonesian ? "Pelanggan pergi →" : "Customer leaves →", 34, 342, 651, 54, Blue, OnCloseReaction);
    }
    static string SignedChange(int change) => (change > 0 ? "+" : "") + change;

    void AdvanceDialogue()
    {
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

        string targetLabel = confirming ? (useIndonesian ? "✓ BERHASIL!" : "✓ NICE WORK!") : TutorialTargetLabel(tutorialStep);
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
                if (promptOpen && promptSpringButton != null && promptTidalButton != null)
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
                case 0: return "LANGKAH 1/5 · Seret pelanggan ke kursi dan meja kosong yang disorot.";
                case 1: return "LANGKAH 2/5 · Ketuk kartu pesanan pelanggan di panel CONVEYOR.";
                case 2: return "LANGKAH 3/5 · Pilih mesin SPRING atau TIDAL.";
                case 3: return "TUNGGU · Mesin sedang memproses permintaan.";
                case 4: return "LANGKAH 4/5 · Mesin siap! Ketuk mesin untuk mengambil hasil.";
                case 5: return "LANGKAH 5/5 · Ketuk pelanggan untuk mengantarkan hasil.";
                case 6: return "Nami sedang menuju pelanggan. Tunggu pengantaran selesai.";
                default: return "PERMINTAAN SELESAI · Tekan Selesaikan Tutorial untuk menutup.";
            }
        }
        switch (step)
        {
            case 0: return "STEP 1/5 · Drag the customer to a highlighted empty desk and chair.";
            case 1: return "STEP 2/5 · Tap the customer's order card in the CONVEYOR.";
            case 2: return "STEP 3/5 · Choose the SPRING or TIDAL machine.";
            case 3: return "WAIT · The machine is processing the request.";
            case 4: return "STEP 4/5 · Machine ready! Tap it to collect the result.";
            case 5: return "STEP 5/5 · Tap the customer to deliver the result.";
            case 6: return "Nami is walking to the customer. Wait for delivery.";
            default: return "REQUEST COMPLETE · Press Finish Tutorial to close.";
        }
    }

    string TutorialConfirmationText() => useIndonesian
        ? "✓ BERHASIL! Target berikutnya segera disorot."
        : "✓ NICE WORK! Highlighting the next target...";

    string TutorialTargetLabel(int step)
    {
        if (useIndonesian)
        {
            switch (step)
            {
                case 0: return "▼ SERET KE MEJA KOSONG";
                case 1: return "▼ KETUK KARTU PESANAN";
                case 2: return "▼ PILIH SALAH SATU MESIN";
                case 3: return "▼ TUNGGU HINGGA SIAP";
                case 4: return "▼ KETUK UNTUK MENGAMBIL";
                case 5: return "▼ KETUK PELANGGAN";
                default: return "▼ PENGANTARAN BERLANGSUNG";
            }
        }
        switch (step)
        {
            case 0: return "▼ DRAG TO AN EMPTY DESK";
            case 1: return "▼ TAP THE ORDER CARD";
            case 2: return "▼ CHOOSE A MACHINE";
            case 3: return "▼ WAIT UNTIL READY";
            case 4: return "▼ TAP TO COLLECT";
            case 5: return "▼ TAP THE CUSTOMER";
            default: return "▼ DELIVERY IN PROGRESS";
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
        bool needsTidal = game.prompts.CurrentPrompt.requiredQuality > 65 && game.resources.Water >= 14;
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
        Label(left, useIndonesian ? "-8 air · cepat\nKualitas: ★★☆ dasar" : "-8 water · fast\nQuality: ★★☆ basic", 168, 68, 180, 64, 16, Cream);
        Action(left, useIndonesian ? "Gunakan SPRING (-8)" : "Use SPRING (-8)", 16, 190, 338, 58, Blue, OnUseSpring);
        var right = Box(sheet, "Tidal card", 438, 120, 370, 268, Hex("1D1A22"));
        Label(right, "TIDAL", 168, 22, 170, 28, 21, Cream, FontStyle.Bold);
        Label(right, useIndonesian ? "-14 air · lambat\nKualitas: ★★★ terbaik" : "-14 water · slow\nQuality: ★★★ best", 168, 68, 180, 64, 16, Cream);
        Action(right, useIndonesian ? "Gunakan TIDAL (-14)" : "Use TIDAL (-14)", 16, 190, 338, 58, Blue, OnUseTidal);
        Action(sheet, "X", 748, 24, 62, 62, Raised, OnCloseMachineSelection);
    }
    public void OnUseSpring() => SelectMachine(spring);
    public void OnUseTidal() => SelectMachine(tidal);
    void SelectMachine(MachineController machine)
    {
        HideMachineSelection();
        FindFirstObjectByType<PlayerInteraction>()?.QueueMachine(machine);
    }
    public void OnCollectResult() => Use(game.prompts.CurrentMachine);
    public void OnDeliverResult() => FindFirstObjectByType<PlayerInteraction>()?.QueueCustomer(game.prompts.CurrentCustomer);
    public void OnDiscardJob() => FindFirstObjectByType<PlayerInteraction>()?.QueueDiscard();
    public void OnPause() => game.Pause();
    public void OnResume() => game.Resume();
    public void OnNextDay() => game.NextDayOrEnding();
    public void OnRestartShift() => game.RestartShift();
    public void OnBackToMenu() => game.BackToMainMenu();
    public void OnCloseReaction() { messageUntil = 0; if (built) DrawScreen(); }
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
            case "See ending  →": return "Lihat akhir cerita  →";
            case "Next day  →": return "Hari berikutnya  →";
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
            case "Customer leaves →": return "Pelanggan pergi →";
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
    Button Action(Transform parent, string text, float x, float y, float w, float h, Color color, UnityEngine.Events.UnityAction callback)
    {
        var frame = Box(parent, text + " frame", x, y, w, h, Color.black);
        var box = Box(frame, text + " surface", 3, 3, w - 6, h - 6, color);
        var button = box.gameObject.AddComponent<Button>();
        var colors = button.colors; colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f); colors.pressedColor = new Color(.8f, .8f, .8f); colors.disabledColor = new Color(.45f, .45f, .45f, .55f); button.colors = colors;
        button.targetGraphic = box.GetComponent<Image>(); button.onClick.AddListener(callback);
        var label = Label(box, text, 10, 0, w - 20, h - 6, 15, Cream, FontStyle.Bold);
        label.alignment = TextAlignmentOptions.Center;
        return button;
    }
}
