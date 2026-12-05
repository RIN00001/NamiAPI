using System;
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
    Image[] upcomingAvatars;
    TMP_Text[] upcomingNumbers, upcomingTitles;
    Button promptCard, pauseButton;
    MachineController spring, tidal;
    GamePhase lastPhase = (GamePhase)(-1);
    bool lastPaused, built, promptOpen, helpOpen;
    int dialogueIndex;
    string message = "";
    float messageUntil;
    bool useIndonesian;
    int reactionIndex;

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
        screenBackdrop.raycastTarget = false;
        var scaler = c.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = .5f;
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
        var promptCardSurface = Box(sidebar, "Conveyor prompt card", 14, 58, 152, 72, Raised);
        currentCardBackground = promptCardSurface.GetComponent<Image>();
        promptCard = promptCardSurface.gameObject.AddComponent<Button>();
        promptCard.targetGraphic = currentCardBackground;
        promptCard.onClick.AddListener(OnTapPromptCard);
        currentQueueNumber = Label(promptCardSurface, "", 7, 4, 36, 18, 11, Cyan, FontStyle.Bold);
        currentCustomerAvatar = Avatar(promptCardSurface, "Current customer avatar", 7, 25, 34, 40);
        request = Label(promptCardSurface, "Waiting for a customer", 48, 9, 96, 54, 13, Cream, FontStyle.Bold);
        request.alignment = TextAlignmentOptions.MidlineLeft;
        patience = Label(sidebar, "Patience", 14, 130, 150, 20, 12, Muted);
        patienceFill = Bar(sidebar, "Patience", 14, 151, 150, 9, Green);
        upcomingAvatars = new Image[7];
        upcomingNumbers = new TMP_Text[7];
        upcomingTitles = new TMP_Text[7];
        for (int i = 0; i < upcomingAvatars.Length; i++)
        {
            var slot = Box(sidebar, "Queue slot " + (i + 2), 14, 181 + i * 48, 152, 34, Hex("3A3942"));
            upcomingAvatars[i] = Avatar(slot, "Customer avatar", 6, 5, 24, 24);
            upcomingNumbers[i] = Label(slot, "", 36, 2, 28, 14, 10, Cyan, FontStyle.Bold);
            upcomingTitles[i] = Label(slot, "", 36, 16, 110, 15, 9, Muted);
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
#if ENABLE_INPUT_SYSTEM
        bool escape = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        bool escape = Input.GetKeyDown(KeyCode.Escape);
#endif
        if (escape && game.Phase == GamePhase.Playing) { if (game.IsPaused) OnResume(); else OnPause(); }
        UpdateHUD();
    }

    public void Refresh()
    {
        if (!built || game == null) return;
        if (game.Phase != lastPhase || game.IsPaused != lastPaused)
        {
            promptOpen = false; helpOpen = false;
            if (game.Phase == GamePhase.Briefing) dialogueIndex = 0;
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
        CustomerController customer = p.CurrentCustomer != null ? p.CurrentCustomer : game.spawner.FirstWaitingCustomer;
        bool promptOnConveyor = p.State == PromptState.None || p.State == PromptState.Offered;
        PromptData[] scheduled = game.days != null ? game.days.PromptsForCurrentDay() : new PromptData[0];
        int queueIndex = customer != null
            ? Mathf.Max(0, game.spawner.CurrentCustomerNumber - 1) : game.spawner.ResolvedCount;
        int currentNumber = queueIndex + 1;
        PromptData conveyorPrompt = customer != null ? customer.Prompt :
            promptOnConveyor && queueIndex < scheduled.Length ? scheduled[queueIndex] : null;
        if (game.spawner.IsDayComplete) conveyorPrompt = null;
        RefreshConveyor(promptOnConveyor, conveyorPrompt, currentNumber, scheduled, queueIndex);

        float patienceRatio = customer == null || customer.PatienceTotal <= 0f
            ? 0f : Mathf.Clamp01(customer.PatienceRemaining / customer.PatienceTotal);
        bool showConveyorPatience = promptOnConveyor && customer != null;
        bool conveyorQueueEmpty = customer == null && queueIndex >= scheduled.Length;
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
        int activeCustomerNumber = totalCustomers == 0 ? 0 : Mathf.Min(queueIndex + 1, totalCustomers);
        shiftClock.text = game.ShiftClock + " · " + (useIndonesian ? "Pelanggan " : "Customer ") + activeCustomerNumber + "/" + totalCustomers;
        bool active = game.IsGameplayActive;
        promptCard.interactable = active && ((p.State == PromptState.None && game.spawner.FirstWaitingCustomer != null) || p.State == PromptState.Offered);
        pauseButton.interactable = game.Phase == GamePhase.Playing && !game.IsPaused;
        bool showToast = Time.unscaledTime < messageUntil;
        toastFrame.gameObject.SetActive(showToast);
        if (showToast) toast.text = LocalizeText(message);
    }

    void RefreshConveyor(bool promptOnConveyor, PromptData current, int currentNumber,
        PromptData[] scheduled, int queueIndex)
    {
        bool showCurrent = promptOnConveyor && current != null;
        currentCardBackground.color = showCurrent ? Raised : Hex("3A3942");
        currentQueueNumber.text = showCurrent ? "#" + currentNumber : "";
        currentCustomerAvatar.gameObject.SetActive(showCurrent);
        currentCustomerAvatar.sprite = showCurrent ? NamiWorld.CustomerPortraitFor(current.customerName) : null;
        request.text = showCurrent
            ? NamiCampaign.LocalizedPromptTitle(current, useIndonesian)
            : "";
        for (int i = 0; i < upcomingAvatars.Length; i++)
        {
            int index = queueIndex + i + 1;
            bool visible = index >= 0 && index < scheduled.Length;
            upcomingAvatars[i].gameObject.SetActive(visible);
            upcomingNumbers[i].text = visible ? "#" + (index + 1) : "";
            upcomingTitles[i].text = visible ? NamiCampaign.LocalizedPromptTitle(scheduled[index], useIndonesian) : "";
            upcomingAvatars[i].sprite = visible ? NamiWorld.CustomerPortraitFor(scheduled[index].customerName) : null;
        }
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
                useIndonesian ? "Pelanggan dan mesin akan menunggu.\nProgres tersimpan setelah setiap shift selesai."
                    : "Your customers and machines will wait.\nProgress is saved after each completed shift.");
            Action(sheet, useIndonesian ? "LANJUTKAN SHIFT" : "RESUME SHIFT", 44, 366, 612, 52, Blue, OnResume);
            Action(sheet, useIndonesian ? "Ulangi shift ini" : "Restart this shift", 44, 434, 612, 46, Card, OnRestartShift);
            Action(sheet, useIndonesian ? "Kembali ke menu" : "Back to menu", 44, 496, 612, 46, Card, OnBackToMenu);
            return;
        }
        switch (game.Phase)
        {
            case GamePhase.MainMenu: DrawMainMenu(); break;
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
        var officeFrame = Box(sheet, "NAMI Core preview frame", 0, 0, 492, 800, Color.black);
        officeFrame.gameObject.AddComponent<RectMask2D>();
        ImageArtCover(officeFrame, "NAMI Core room", officePreview, 0, 0, 492, 800);
        ImageArt(officeFrame, "Nami preview", NamiWorld.namiPortrait, 210, 346, 72, 104);
        var riverFrame = Box(sheet, "Veridian river frame", 498, 0, 204, 800, Color.black);
        ImageArt(riverFrame, "Veridian river", riverSnapshot, 5, 0, 194, 800);
        riverFrame.Find("Veridian river").GetComponent<Image>().preserveAspect = false;
        var menu = Box(sheet, "Main menu panel", 708, 0, 692, 800, Panel);
        Box(menu, "Panel inset", 12, 12, 668, 776, Card);
        ImageArt(menu, "Water mark", waterIcon, 36, 34, 42, 54);
        Label(menu, "NAMI API", 92, 37, 248, 52, 34, Cream, FontStyle.Bold);
        Label(menu, useIndonesian ? "Selamat datang kembali, Nami" : "Welcome back, Nami", 38, 105, 480, 27, 16, Cream);
        Button language = Action(menu, useIndonesian ? "ID / EN" : "EN / ID", 564, 34, 108, 54, Raised, ToggleLanguage);
        TMP_Text languageIcon = language.GetComponentInChildren<TMP_Text>();
        languageIcon.fontSize = 13;
        languageIcon.characterSpacing = 1f;
        languageIcon.alignment = TextAlignmentOptions.Center;
        bool hasSave = game.HasSave;
        float firstActionY = 164;
        if (hasSave)
        {
            Action(menu, useIndonesian ? "Lanjutkan" : "Continue", 34, firstActionY, 624, 68, Blue, OnContinue);
            firstActionY += 80;
        }
        Action(menu, useIndonesian ? "Permainan Baru" : "New Game", 34, firstActionY, 624, 68,
            hasSave ? Raised : Blue, OnNewRun);
        firstActionY += 80;
        Action(menu, useIndonesian ? "Cara Bermain" : "How to Play", 34, firstActionY, 624, 68, Raised, ShowHelp);
        firstActionY += 80;
        Action(menu, useIndonesian ? "Pengaturan" : "Settings", 34, firstActionY, 624, 68, Raised, ShowSettings);
        firstActionY += 80;
        Action(menu, useIndonesian ? "Tentang" : "About", 34, firstActionY, 624, 68, Raised, ShowAbout);
    }
    void DrawBriefing()
    {
        PrepareFullScreen("Shift briefing", new Color(.055f, .045f, .065f, .82f));
        Action(sheet, "<", 54, 58, 62, 66, Raised, OnBackToMenu);
        var card = Box(sheet, "Shift briefing card", 222, 72, 836, 654, Panel);
        Box(card, "Briefing border", 0, 0, 836, 8, Raised);
        Label(card, useIndonesian ? "PENGANTAR SHIFT" : "SHIFT BRIEFING", 42, 38, 390, 24, 14, Cyan, FontStyle.Bold);
        Label(card, (useIndonesian ? "HARI " : "DAY ") + game.CurrentDay.ToString("00") + " / 07", 42, 74, 440, 56, 38, Cream, FontStyle.Bold);
        int d = Mathf.Clamp(game.CurrentDay - 1, 0, 6);
        Label(card, NamiCampaign.Briefings[d], 42, 145, 430, 74, 15, Muted);
        DialogueLine line = NamiCampaign.Dialogues[d][Mathf.Clamp(dialogueIndex, 0, NamiCampaign.Dialogues[d].Length - 1)];
        Box(card, "Dialogue panel", 42, 225, 430, 200, Card);
        Label(card, line.speaker, 62, 245, 390, 25, 17, Cyan, FontStyle.Bold);
        Label(card, line.text, 62, 280, 390, 122, 16, Cream);
        var stats = game.resources.Snapshot();
        StatusLine(card, waterIcon, useIndonesian ? "Air" : "Water", stats.water, 42, 438, 430, Blue);
        StatusLine(card, happinessIcon, useIndonesian ? "Kebahagiaan Pengguna" : "User Happiness",
            stats.happiness, 42, 500, 430, Hex("F3D51F"));
        StatusLine(card, socialIcon, useIndonesian ? "Kemajuan Sosial" : "Social Progress",
            stats.social, 42, 562, 430, Hex("F3D51F"));
        TMP_Text queueLabel = Label(card, game.days.PromptsForCurrentDay().Length +
            (useIndonesian ? " pelanggan dalam antrean hari ini" : " customers in today's queue"),
            42, 620, 430, 28, 14, Muted);
        queueLabel.characterSpacing = 1f;
        queueLabel.enableAutoSizing = true;
        queueLabel.fontSizeMin = 10;
        queueLabel.fontSizeMax = 14;
        var imageFrame = Box(card, "River snapshot frame", 500, 40, 286, 398, Color.black);
        ImageArt(imageFrame, "Veridian river snapshot", CurrentRiverSnapshot(), 5, 5, 276, 388);
        bool dialogueDone = dialogueIndex >= NamiCampaign.Dialogues[d].Length - 1;
                Action(card, dialogueDone ? "Mulai shift  →" : "Lanjut dialog  →", 500, 462, 286, 116,
                    dialogueDone ? Blue : Raised, dialogueDone ? OnStartShift : AdvanceDialogue);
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
        TMP_Text narrative = Label(image, game.endings.GetDescription(game.CurrentEnding) +
            (useIndonesian ? "\n\nPermainan berakhir." : "\n\nGame over."), 18, 260, 534, 188, 16, Cream);
        narrative.enableAutoSizing = true;
        narrative.fontSizeMin = 11;
        narrative.fontSizeMax = 16;
        narrative.characterSpacing = 1f;
        narrative.textWrappingMode = TextWrappingModes.Normal;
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
        ImageArt(right, "Environment river", CurrentRiverSnapshot(), 5, 5, 414, 316);
        right.Find("Environment river").GetComponent<Image>().preserveAspect = false;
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

    string StatsLine() => "Water  " + game.resources.Water + "    Happiness  " + game.resources.Happiness + "    Social  " + game.resources.Social;
    void ShowHelp()
    {
        helpOpen = true; ClearSheet();
        Heading(useIndonesian ? "BUKU PANDUAN OPERATOR" : "OPERATOR HANDBOOK",
            useIndonesian ? "Pastikan setiap\njawaban berarti." : "Make every\nanswer count.",
            useIndonesian
                ? "1. Ketuk kartu permintaan di ANTREAN untuk membacanya.\n2. Terima pekerjaan yang berguna; tolak permintaan yang boros.\n3. Ketuk mesin; Nami akan berjalan ke sana otomatis."
                : "1. Tap the prompt card at CONVEYOR to read it.\n2. Accept useful work; reject wasteful requests.\n3. Tap a machine; Nami walks there automatically.");
        Label(sheet, useIndonesian
            ? "4. Ketuk mesin READY untuk mengambil hasil.\n5. Ketuk pelanggan yang duduk untuk mengantar hasil.\n\nSPRING: 8 air / kualitas 65 / 1,5 detik\nTIDAL: 14 air / kualitas 95 / 1,5 detik"
            : "4. Tap the READY machine to collect.\n5. Tap the seated customer to deliver.\n\nSPRING: 8 water / quality 65 / 1.5 seconds\nTIDAL: 14 water / quality 95 / 1.5 seconds", 44, 350, 532, 130, 18, Cream);
        Action(sheet, useIndonesian ? "MENGERTI" : "GOT IT", 44, 535, 532, 52, Blue, () => { helpOpen = false; DrawScreen(); });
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
        CustomerController customer = game.spawner.FirstWaitingCustomer;
        if (customer != null) game.prompts.TryOffer(customer);
    }

    public void ShowPromptDetail(PromptData p)
    {
        if (!built || p == null) return;
        promptOpen = true; ClearSheet();
        sheet.sizeDelta = new Vector2(960, 450);
        var promptTitle = Box(sheet, "Prompt title", 28, 20, 812, 52, Color.white);
        int queueNumber = game.spawner != null ? Mathf.Max(1, game.spawner.CurrentCustomerNumber) : 1;
        Label(promptTitle, "#" + queueNumber + "   " + NamiCampaign.LocalizedPromptTitle(p, useIndonesian), 14, 8, 780, 36, 25, Hex("18161B"), FontStyle.Bold);
        Action(sheet, "X", 855, 20, 72, 72, Raised, HidePromptDetail);
        var copy = Box(sheet, "Prompt copy", 28, 82, 904, 108, Color.white);
        Label(copy, NamiCampaign.LocalizedPromptDescription(p, useIndonesian), 18, 15, 868, 78, 16, Ink);
        var profile = Box(sheet, "Customer profile", 28, 202, 904, 72, Hex("D9D9D9"));
        Sprite customerPortrait = game.prompts.CurrentCustomer != null
            ? game.prompts.CurrentCustomer.Portrait : NamiWorld.CustomerPortraitFor(p.customerName);
        ImageArt(profile, "Customer avatar", customerPortrait, 12, 8, 56, 56);
        Label(profile, p.customerName, 88, 10, 260, 25, 17, Ink, FontStyle.Bold);
        TMP_Text customerContext = Label(profile, NamiCampaign.LocalizedCustomerContext(p, useIndonesian), 88, 37, 560, 22, 13, Ink);
        customerContext.characterSpacing = 0f;
        customerContext.enableAutoSizing = true;
        customerContext.fontSizeMin = 10;
        customerContext.fontSizeMax = 13;
        Label(profile, useIndonesian ? "Kesabaran" : "Patience", 690, 10, 100, 20, 13, Ink);
        promptPatienceText = Label(profile, "", 790, 10, 50, 20, 13, Ink, FontStyle.Bold);
        promptPatienceText.alignment = TextAlignmentOptions.MidlineRight;
        promptPatienceFill = Bar(profile, "Profile patience", 690, 38, 150, 12, Green);
        Label(sheet, useIndonesian ? "SPRING · 8 air · Kualitas 65" : "SPRING · 8 water · Quality 65", 28, 300, 310, 28, 14, Ink, FontStyle.Bold);
        Label(sheet, useIndonesian ? "TIDAL · 14 air · Kualitas 95" : "TIDAL · 14 water · Quality 95", 360, 300, 310, 28, 14, Ink, FontStyle.Bold);
        Label(sheet, (useIndonesian ? "Cadangan air: " : "Reservoir: ") + game.resources.Water + "%", 728, 300, 204, 28, 14, Ink, FontStyle.Bold);
        Action(sheet, useIndonesian ? "Tolak / Buang" : "Reject / Discard", 28, 360, 278, 70, Red, OnRejectPrompt);
        Action(sheet, useIndonesian ? "Kembali" : "Back", 326, 360, 180, 70, Raised, HidePromptDetail);
        Action(sheet, useIndonesian ? "Terima / Proses" : "Accept / Process", 526, 360, 406, 70, Green, OnAcceptPrompt);
    }

    public void HidePromptDetail() { if (promptOpen) { promptOpen = false; if (built) DrawScreen(); } }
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
        int socialChange, bool isJunkPrompt)
    {
        if (!built) { ShowMessage(text); return; }
        ClearSheet();
        sheet.sizeDelta = new Vector2(720, 390);
        Label(sheet, useIndonesian ? "Reaksi pelanggan" : "Customer reaction", 34, 30, 580, 38, 27, Cream, FontStyle.Bold);
        ImageArt(sheet, "Reaction avatar", customerPortrait != null ? customerPortrait : NamiWorld.CustomerPortraitFor(""), 58, 106, 82, 118);
        Label(sheet, "☺", 178, 104, 50, 50, 34, Hex("F3D51F"), FontStyle.Bold);
        bool satisfied = text == "Customer satisfied!";
        bool disappointed = text == "Customer disappointed with the result.";
        int variant = reactionIndex++ % 3;
        string reactionText = string.IsNullOrEmpty(text) ? "" : text.Replace("\\n", "\n");
        string thanks;
        if (isJunkPrompt)
        {
            reactionText = useIndonesian
                ? "Aku tak seharusnya membantu menyesatkan pembeli."
                : "I shouldn't have helped mislead buyers.";
            thanks = useIndonesian
                ? "Seharusnya AI kupakai untuk hal yang lebih jujur."
                : "I should use AI for something more honest.";
        }
        else if (satisfied)
        {
            string[] positiveEnglish = { "That was exactly what I needed!", "This makes my next step much easier.", "I can move forward with this now." };
            string[] positiveIndonesian = { "Ini tepat seperti yang kubutuhkan!", "Langkah berikutnya jadi lebih mudah.", "Sekarang aku bisa lanjut." };
            string[] thanksEnglish = { "Thanks for your help.", "I really appreciate it.", "You made a difference today." };
            string[] thanksIndonesian = { "Terima kasih atas bantuanmu.", "Aku sangat terbantu.", "Bantuanmu berarti hari ini." };
            reactionText = useIndonesian ? positiveIndonesian[variant] : positiveEnglish[variant];
            thanks = useIndonesian ? thanksIndonesian[variant] : thanksEnglish[variant];
        }
        else if (disappointed)
        {
            string[] negativeEnglish = { "This doesn't quite solve my problem.", "I still need a more useful answer.", "That missed what I was asking for." };
            string[] negativeIndonesian = { "Ini belum menyelesaikan masalahku.", "Aku masih butuh jawaban yang lebih berguna.", "Jawaban ini belum sesuai yang kutanyakan." };
            string[] thanksEnglish = { "I'll try another approach.", "I'll keep looking for a solution.", "I hope the next attempt goes better." };
            string[] thanksIndonesian = { "Aku akan mencoba cara lain.", "Aku akan terus mencari solusi.", "Semoga percobaan berikutnya lebih baik." };
            reactionText = useIndonesian ? negativeIndonesian[variant] : negativeEnglish[variant];
            thanks = useIndonesian ? thanksIndonesian[variant] : thanksEnglish[variant];
        }
        else
        {
            if (useIndonesian)
                reactionText = reactionText == "Customer satisfied!" ? "Pelanggan puas!" :
                    reactionText == "Customer disappointed with the result." ? "Pelanggan kecewa dengan hasilnya." : reactionText;
            thanks = useIndonesian ? "Terima kasih atas bantuanmu." : "Thanks for your help.";
        }
        Label(sheet, "“" + reactionText + "\n" + thanks + "”", 250, 112, 400, 86, 19, Cream);
        Button happinessBadge = Action(sheet,
            (useIndonesian ? "Kebahagiaan " : "Happiness ") + SignedChange(happinessChange),
            245, 250, 155, 40, happinessChange < 0 ? Red : Hex("F3D51F"), () => { });
        TMP_Text happinessBadgeLabel = happinessBadge.GetComponentInChildren<TMP_Text>();
        happinessBadgeLabel.characterSpacing = 1f;
        happinessBadgeLabel.enableAutoSizing = true;
        happinessBadgeLabel.fontSizeMin = 10;
        happinessBadgeLabel.fontSizeMax = 14;
        Button socialBadge = Action(sheet,
            (useIndonesian ? "Sosial " : "Social ") + SignedChange(socialChange),
            405, 250, 130, 40, socialChange < 0 ? Red : Green, () => { });
        TMP_Text socialBadgeLabel = socialBadge.GetComponentInChildren<TMP_Text>();
        socialBadgeLabel.characterSpacing = 1f;
        socialBadgeLabel.enableAutoSizing = true;
        socialBadgeLabel.fontSizeMin = 10;
        socialBadgeLabel.fontSizeMax = 14;
        Button waterBadge = Action(sheet, useIndonesian ? "Air -" + waterCost : "Water -" + waterCost,
            540, 250, 145, 40, Blue, () => { });
        TMP_Text waterBadgeLabel = waterBadge.GetComponentInChildren<TMP_Text>();
        waterBadgeLabel.characterSpacing = 1f;
        waterBadgeLabel.enableAutoSizing = true;
        waterBadgeLabel.fontSizeMin = 10;
        waterBadgeLabel.fontSizeMax = 14;
        Action(sheet, useIndonesian ? "Pelanggan pergi →" : "Customer leaves →", 34, 310, 651, 54, Blue, OnCloseReaction);
    }
    static string SignedChange(int change) => (change > 0 ? "+" : "") + change;

    void AdvanceDialogue() { dialogueIndex = Mathf.Min(dialogueIndex + 1, NamiCampaign.Dialogues[Mathf.Clamp(game.CurrentDay - 1, 0, 6)].Length - 1); DrawScreen(); }
        public void OnNewRun() => game.NewRun();
    public void OnContinue() => game.ContinueRun();
    public void OnStartShift() => game.StartShift();
    public void OnAcceptPrompt() => game.prompts.AcceptPrompt();
    public void OnRejectPrompt() => game.prompts.RejectPrompt();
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
        obj.GetComponent<Image>().color = color;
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
            case "Tap a customer or machine to interact.": return "Ketuk pelanggan atau mesin untuk berinteraksi.";
            case "Review the request, then choose an action.": return "Tinjau permintaan, lalu pilih tindakan.";
            case "Tap the machine to collect the result.": return "Ketuk mesin untuk mengambil hasil.";
            case "Tap the seated customer to deliver.": return "Ketuk pelanggan yang duduk untuk mengantar hasil.";
            case "Customer leaves →": return "Pelanggan pergi →";
            case "The intake desk is clear.": return "Meja penerimaan kosong.";
            case "Take a breath": return "Tarik napas";
            case "Your customers and machines will wait.\nProgress is saved after each completed shift.": return "Pelanggan dan mesin akan menunggu.\nProgres tersimpan setelah setiap shift selesai.";
            case "1. Tap the prompt card at CONVEYOR to read it.\n2. Accept useful work; reject wasteful requests.\n3. Tap a machine; Nami walks there automatically.":
                return "1. Ketuk kartu permintaan di ANTREAN untuk membacanya.\n2. Terima pekerjaan yang berguna; tolak permintaan yang boros.\n3. Ketuk mesin; Nami akan berjalan ke sana otomatis.";
            default:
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
        fill.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.one * .5f);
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
