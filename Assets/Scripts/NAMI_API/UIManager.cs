using System;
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
    static readonly Color Ink = Hex("131923"), Card = Hex("202A38"), Muted = Hex("9CACBC"),
        Cream = Hex("F2E6D2"), Blue = Hex("7AB8DA"), Green = Hex("98C5A2"), Red = Hex("DC8B7E");
    GameManager game;
    RectTransform canvas, sidebar, overlay, sheet;
    Font font;
    Text day, water, happiness, social, request, instruction, patience, springText, tidalText, toast, progress;
    Image waterFill, happinessFill, socialFill, patienceFill;
    Button springButton, tidalButton, primary, discard, pauseButton;
    Text primaryLabel;
    MachineController spring, tidal;
    GamePhase lastPhase = (GamePhase)(-1);
    bool lastPaused, built, promptOpen, helpOpen;
    string message = "Welcome to your workstation.";
    float messageUntil;

    public void Build(GameManager manager)
    {
        if (built) return;
        game = manager;
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var c = new GameObject("NAMI Interface", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas = c.GetComponent<RectTransform>();
        c.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = c.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 800);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        scaler.matchWidthOrHeight = 1;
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

        var header = Box(canvas, "World heading", 24, 19, 490, 52, Ink);
        Label(header, "N A M I  /  A P I", 18, 7, 250, 22, 19, Cream, FontStyle.Bold);
        Label(header, "EVERY ANSWER HAS A COST", 18, 30, 350, 15, 10, Muted);
        var controls = Box(canvas, "Controls", 24, 748, 600, 33, Ink);
        Label(controls, "W A S D  /  ARROWS   Move       E   Interact       ESC   Pause", 12, 7, 580, 22, 13, Cream);
        sidebar = Box(canvas, "Operations panel", 0, 0, 410, 800, Ink);
        sidebar.anchorMin = new Vector2(.68f, 0); sidebar.anchorMax = Vector2.one;
        sidebar.offsetMin = Vector2.zero; sidebar.offsetMax = Vector2.zero;
        Box(sidebar, "Edge", 0, 0, 2, 800, Blue);
        Label(sidebar, "OPERATIONS / NAMI", 26, 26, 350, 19, 12, Blue, FontStyle.Bold);
        day = Label(sidebar, "DAY 01 / 07", 26, 53, 340, 32, 28, Cream, FontStyle.Bold);
        progress = Label(sidebar, "0 / 4 requests resolved", 26, 91, 340, 21, 14, Muted);
        water = Stat("WATER RESERVE", 133, Blue, out waterFill);
        happiness = Stat("HAPPINESS", 190, Green, out happinessFill);
        social = Stat("SOCIAL VALUE", 247, Cream, out socialFill);
        Box(sidebar, "Divider", 26, 309, 352, 1, Hex("384354"));
        Label(sidebar, "CURRENT REQUEST", 26, 329, 352, 19, 11, Blue, FontStyle.Bold);
        request = Label(sidebar, "Waiting for a customer", 26, 356, 352, 51, 20, Cream, FontStyle.Bold);
        patience = Label(sidebar, "The next request will arrive shortly.", 26, 414, 352, 20, 13, Muted);
        patienceFill = Bar(sidebar, "Patience", 26, 441, 352, 4, Green);
        instruction = Label(sidebar, "Read the request at the intake desk.", 26, 461, 352, 47, 14, Muted);
        springButton = Action(sidebar, "SPRING", 26, 524, 169, 72, Card, () => Use(spring));
        springText = springButton.GetComponentInChildren<Text>(); springText.fontSize = 14;
        tidalButton = Action(sidebar, "TIDAL", 208, 524, 170, 72, Card, () => Use(tidal));
        tidalText = tidalButton.GetComponentInChildren<Text>(); tidalText.fontSize = 14;
        primary = Action(sidebar, "READ REQUEST", 26, 611, 352, 47, Blue, Primary);
        primaryLabel = primary.GetComponentInChildren<Text>();
        discard = Action(sidebar, "Discard", 26, 671, 169, 34, Card, () => game.prompts.DiscardJob());
        pauseButton = Action(sidebar, "Pause / Esc", 208, 671, 170, 34, Card, OnPause);
        toast = Label(sidebar, "", 26, 724, 352, 56, 13, Muted);
        overlay = Box(canvas, "Screen overlay", 0, 0, 1280, 800, new Color(.035f, .055f, .09f, .86f));
        overlay.anchorMin = Vector2.zero; overlay.anchorMax = Vector2.one;
        overlay.offsetMin = overlay.offsetMax = Vector2.zero;
        built = true;
        Refresh();
    }

    Text Stat(string title, float y, Color color, out Image fill)
    {
        Label(sidebar, title, 26, y, 250, 18, 11, Muted, FontStyle.Bold);
        var value = Label(sidebar, "100", 292, y - 3, 86, 24, 20, color, FontStyle.Bold);
        value.alignment = TextAnchor.MiddleRight;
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
            lastPhase = game.Phase; lastPaused = game.IsPaused;
            DrawScreen();
        }
        UpdateHUD();
    }

    void UpdateHUD()
    {
        if (game.resources == null) return;
        var r = game.resources;
        day.text = "DAY " + game.CurrentDay.ToString("00") + " / 07";
        progress.text = game.spawner.ResolvedCount + " / " + game.spawner.ScheduledCount + " requests resolved";
        water.text = r.Water.ToString(); happiness.text = r.Happiness.ToString(); social.text = r.Social.ToString();
        waterFill.fillAmount = r.Water / 100f; happinessFill.fillAmount = r.Happiness / 100f; socialFill.fillAmount = r.Social / 100f;
        waterFill.color = r.Water < 30 ? Red : Blue;
        var p = game.prompts;
        var customer = p.CurrentCustomer != null ? p.CurrentCustomer : game.spawner.FirstWaitingCustomer;
        request.text = customer != null && customer.Prompt != null ? customer.Prompt.title : "Waiting for a customer";
        patience.text = customer == null ? "The intake desk is clear." : customer.Prompt.customerName + "  /  " + Mathf.CeilToInt(customer.PatienceRemaining) + "s patience";
        patienceFill.fillAmount = customer == null ? 0 : customer.PatienceRemaining / customer.PatienceTotal;
        patienceFill.color = customer != null && customer.PatienceRemaining < 20 ? Red : Green;
        switch (p.State)
        {
            case PromptState.None: instruction.text = "Walk to INTAKE and press E to read a request."; primaryLabel.text = "READ REQUEST"; break;
            case PromptState.Offered: instruction.text = "Read the request. Is it worth the water?"; primaryLabel.text = "VIEW REQUEST"; break;
            case PromptState.CarryingPrompt: instruction.text = "Carry the prompt to SPRING or TIDAL. Press E to process."; primaryLabel.text = "CHOOSE A MACHINE"; break;
            case PromptState.Processing: instruction.text = "Processing with " + p.CurrentMachine.Type.ToString().ToUpperInvariant() + "... " + Mathf.CeilToInt(p.CurrentMachine.SecondsRemaining) + "s remaining."; primaryLabel.text = "PROCESSING..."; break;
            case PromptState.ReadyAtMachine: instruction.text = "Result ready. Return to the active machine and press E."; primaryLabel.text = "COLLECT RESULT"; break;
            default: instruction.text = "Carry the result to DISPATCH. Press E or Deliver."; primaryLabel.text = "DELIVER RESULT"; break;
        }
        bool active = game.IsGameplayActive;
        primary.interactable = active && p.State != PromptState.Processing && (customer != null || p.State != PromptState.None);
        springButton.interactable = tidalButton.interactable = active && (p.State == PromptState.CarryingPrompt || p.State == PromptState.ReadyAtMachine);
        discard.interactable = active && (p.State == PromptState.CarryingPrompt || p.State == PromptState.CarryingResult);
        springText.text = MachineLabel(spring); tidalText.text = MachineLabel(tidal);
        toast.text = Time.unscaledTime < messageUntil ? message : "Water is spent when processing begins.\nChoose carefully. Every answer has a cost.";
    }

    string MachineLabel(MachineController m)
    {
        if (m == null) return "OFFLINE";
        return m.Type.ToString().ToUpperInvariant() + "\n" + (m.State == MachineState.Processing ? Mathf.RoundToInt(m.Progress * 100) + "% complete" : m.State == MachineState.Ready ? "READY TO COLLECT" : m.WaterCost + " water  /  Q" + m.OutputQuality);
    }

    bool Near(Transform target, float range = 1.65f)
    {
        if (game.prompts.player != null && target != null && Vector2.Distance(game.prompts.player.position, target.position) <= range) return true;
        ShowMessage("Move closer to " + (target == null ? "the workstation" : target.name) + " first."); return false;
    }
    void Use(MachineController machine) { if (machine != null && Near(machine.transform)) machine.Interact(); }
    void Primary()
    {
        var p = game.prompts;
        switch (p.State)
        {
            case PromptState.None:
                var c = game.spawner.FirstWaitingCustomer;
                if (c != null && Near(c.transform)) p.TryOffer(c); break;
            case PromptState.Offered: ShowPromptDetail(p.CurrentPrompt); break;
            case PromptState.CarryingPrompt: ShowMessage("Walk to SPRING (upper station) or TIDAL (lower station), then press E."); break;
            case PromptState.ReadyAtMachine: Use(p.CurrentMachine); break;
            case PromptState.CarryingResult: p.TryDeliver(); break;
        }
    }

    void ClearSheet()
    {
        if (sheet != null) { sheet.gameObject.SetActive(false); Destroy(sheet.gameObject); }
        overlay.gameObject.SetActive(true);
        sheet = Box(overlay, "Dialog", 0, 0, 620, 650, Ink);
        sheet.anchorMin = sheet.anchorMax = new Vector2(.5f, .5f);
        sheet.pivot = new Vector2(.5f, .5f); sheet.anchoredPosition = Vector2.zero;
        Box(sheet, "Top accent", 0, 0, 620, 4, Blue);
    }
    void Heading(string kicker, string title, string body)
    {
        Label(sheet, kicker, 44, 37, 532, 22, 12, Blue, FontStyle.Bold);
        var heading = Label(sheet, title, 44, 86, 532, 106, 42, Cream, FontStyle.Bold);
        heading.resizeTextForBestFit = true; heading.resizeTextMinSize = 25; heading.resizeTextMaxSize = 42;
        Label(sheet, body, 44, 216, 532, 116, 18, Muted);
    }
    void DrawScreen()
    {
        sidebar.gameObject.SetActive(game.Phase == GamePhase.Playing);
        if (game.Phase == GamePhase.Playing && !game.IsPaused) { overlay.gameObject.SetActive(false); return; }
        ClearSheet();
        if (game.IsPaused)
        {
            Heading("TAKE A BREATH", "Shift paused.", "Your customers and machines will wait.\nProgress is saved after each completed shift.");
            Action(sheet, "RESUME SHIFT", 44, 366, 532, 52, Blue, OnResume);
            Action(sheet, "Restart this shift", 44, 434, 532, 46, Card, OnRestartShift);
            Action(sheet, "Back to menu", 44, 496, 532, 46, Card, OnBackToMenu);
            return;
        }
        switch (game.Phase)
        {
            case GamePhase.MainMenu:
                Heading("A RESOURCE MANAGEMENT GAME", "NAMI / API", "Run a small AI service. Help your community.\nProtect the water that makes it all possible.");
                Label(sheet, "SEVEN DAYS. ONE RESERVOIR. YOUR CHOICES.", 44, 190, 532, 18, 11, Green, FontStyle.Bold);
                Action(sheet, "NEW RUN", 44, 365, 532, 54, Blue, OnNewRun);
                var cont = Action(sheet, "CONTINUE", 44, 435, 257, 46, Card, OnContinue); cont.interactable = game.HasSave;
                Action(sheet, "How to play", 319, 435, 257, 46, Card, ShowHelp);
                Label(sheet, "WASD / Arrows  Move     E  Interact     Esc  Pause", 44, 518, 532, 23, 14, Cream);
                Label(sheet, "A simulation of the choices behind AI. No live API required.", 44, 566, 532, 44, 12, Muted);
                break;
            case GamePhase.Briefing:
                int d = Mathf.Clamp(game.CurrentDay - 1, 0, 6);
                Heading("SHIFT BRIEFING  /  DAY " + game.CurrentDay.ToString("00"), NamiCampaign.Headlines[d], NamiCampaign.Briefings[d]);
                var info = Box(sheet, "Shift resources", 44, 365, 532, 80, Card);
                Label(info, "TODAY'S QUEUE", 18, 13, 230, 20, 11, Blue, FontStyle.Bold);
                Label(info, game.days.PromptsForCurrentDay().Length + " requests   /   " + (game.CurrentDay == 1 ? "Fresh reservoir" : "+28 water at shift start"), 18, 40, 490, 24, 18, Cream);
                Action(sheet, "START SHIFT  >", 44, 475, 532, 54, Blue, OnStartShift);
                Action(sheet, "Back to menu", 44, 552, 532, 38, Card, OnBackToMenu);
                break;
            case GamePhase.ShiftSummary:
                Heading("SHIFT COMPLETE  /  DAY " + game.CurrentDay.ToString("00"), "The day's impact.", "Delivered " + game.ShiftCompleted + "   /   Declined " + game.ShiftRejected + "   /   Timed out " + game.ShiftTimedOut + "\n\nWater used this shift: " + (game.resources.WaterUsedTotal - game.ShiftStartStats.waterUsedTotal));
                Label(sheet, StatsLine(), 44, 365, 532, 62, 19, Cream);
                Action(sheet, game.days.IsLastDay ? "SEE YOUR ENDING  >" : "NEXT DAY  >", 44, 468, 532, 54, Blue, OnNextDay);
                Action(sheet, "Back to menu", 44, 540, 532, 40, Card, OnBackToMenu);
                Label(sheet, game.days.IsLastDay ? "Your choices have shaped the city's future." : "Checkpoint saved. Continue resumes at the next day's briefing.", 44, 601, 532, 30, 11, Muted);
                break;
            case GamePhase.Ending:
                Heading("YOUR SEVEN-DAY STORY", game.endings.GetTitle(game.CurrentEnding).Replace("EARLY ENDING — ", "").Replace("ENDING — ", ""), game.endings.GetDescription(game.CurrentEnding));
                Label(sheet, StatsLine() + "\n\n" + game.PromptsCompleted + " requests delivered  /  " + game.resources.WaterUsedTotal + " water used", 44, 350, 532, 100, 18, Cream);
                Action(sheet, "TRY A DIFFERENT FUTURE", 44, 484, 532, 54, Blue, OnNewRun);
                Action(sheet, "Back to menu", 44, 556, 532, 40, Card, OnBackToMenu);
                break;
        }
    }

    string StatsLine() => "Water  " + game.resources.Water + "    Happiness  " + game.resources.Happiness + "    Social  " + game.resources.Social;
    void ShowHelp()
    {
        helpOpen = true; ClearSheet();
        Heading("OPERATOR HANDBOOK", "Make every\nanswer count.", "1. Walk to INTAKE and press E. Read the request.\n2. Accept useful work; reject wasteful requests.\n3. Walk to a machine and press E to process.");
        Label(sheet, "4. Press E at the ready machine to collect.\n5. Return to DISPATCH and press E to deliver.\n\nSPRING: 8 water / quality 65 / 4 seconds\nTIDAL: 14 water / quality 95 / 7 seconds", 44, 350, 532, 130, 18, Cream);
        Action(sheet, "GOT IT", 44, 535, 532, 52, Blue, () => { helpOpen = false; DrawScreen(); });
    }
    public void ShowPromptDetail(PromptData p)
    {
        if (!built || p == null) return;
        promptOpen = true; ClearSheet();
        Heading("INCOMING REQUEST  /  " + p.customerName.ToUpperInvariant(), p.title, p.description);
        Label(sheet, "REQUIRED QUALITY  " + p.requiredQuality + " / 100", 44, 359, 532, 25, 17, Blue, FontStyle.Bold);
        Label(sheet, "On success: happiness " + Signed(p.successHappiness) + " / social " + Signed(p.successSocial) + "\nIf declined: happiness " + Signed(p.rejectHappiness) + " / social " + Signed(p.rejectSocial), 44, 404, 532, 65, 16, Muted);
        Action(sheet, "DECLINE", 44, 509, 251, 54, Red, OnRejectPrompt);
        Action(sheet, "ACCEPT PROMPT", 312, 509, 264, 54, Green, OnAcceptPrompt);
        Label(sheet, "Patience keeps counting while you decide.", 44, 595, 532, 23, 12, Muted);
    }
    static string Signed(int n) => n >= 0 ? "+" + n : n.ToString();
    public void HidePromptDetail() { if (promptOpen) { promptOpen = false; if (built) DrawScreen(); } }
    public void HideMachineSelection() { }
    public void ShowMessage(string text) { message = text; messageUntil = Time.unscaledTime + 6; }
    public void ShowReaction(string text) { ShowMessage(text); }
    public void OnNewRun() => game.NewRun();
    public void OnContinue() => game.ContinueRun();
    public void OnStartShift() => game.StartShift();
    public void OnAcceptPrompt() => game.prompts.AcceptPrompt();
    public void OnRejectPrompt() => game.prompts.RejectPrompt();
    public void OnOpenMachineSelection() => ShowMessage("Walk to a machine and press E. SPRING saves water; TIDAL delivers higher quality.");
    public void OnUseSpring() => Use(spring);
    public void OnUseTidal() => Use(tidal);
    public void OnCollectResult() => Use(game.prompts.CurrentMachine);
    public void OnDeliverResult() => game.prompts.TryDeliver();
    public void OnDiscardJob() => game.prompts.DiscardJob();
    public void OnPause() => game.Pause();
    public void OnResume() => game.Resume();
    public void OnNextDay() => game.NextDayOrEnding();
    public void OnRestartShift() => game.RestartShift();
    public void OnBackToMenu() => game.BackToMainMenu();
    public void OnCloseReaction() { messageUntil = 0; }
    public void OnCloseMachineSelection() { }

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
    Text Label(Transform parent, string text, float x, float y, float w, float h, int size, Color color, FontStyle style = FontStyle.Normal)
    {
        var obj = new GameObject("Text", typeof(RectTransform), typeof(Text)); obj.transform.SetParent(parent, false);
        Position(obj.GetComponent<RectTransform>(), x, y, w, h);
        var label = obj.GetComponent<Text>(); label.font = font; label.text = text; label.fontSize = size;
        label.fontStyle = style; label.color = color; label.raycastTarget = false;
        label.horizontalOverflow = HorizontalWrapMode.Wrap; label.verticalOverflow = VerticalWrapMode.Truncate;
        return label;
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
        var box = Box(parent, text, x, y, w, h, color); var button = box.gameObject.AddComponent<Button>();
        var colors = button.colors; colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f); colors.pressedColor = new Color(.8f, .8f, .8f); colors.disabledColor = new Color(.45f, .45f, .45f, .55f); button.colors = colors;
        button.targetGraphic = box.GetComponent<Image>(); button.onClick.AddListener(callback);
        var label = Label(box, text, 10, 0, w - 20, h, 15, color == Card ? Cream : Ink, FontStyle.Bold);
        label.alignment = TextAnchor.MiddleCenter;
        return button;
    }
}
