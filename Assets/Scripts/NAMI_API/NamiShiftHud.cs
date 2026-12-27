using TMPro;
using UnityEngine;
using UnityEngine.UI;

public partial class UIManager
{
    // These are shortcuts to the same queued walks and actions as touching the world.
    sealed class GuestSlot
    {
        public CustomerController guest;
        public Button button;
        public TMP_Text number, verb;
        public Image portrait, patience;
    }
    sealed class StationSlot
    {
        public MachineController machine;
        public TMP_Text title, status;
        public Image progress;
        public Button button;
    }

    readonly GuestSlot[] guests = new GuestSlot[3];
    readonly StationSlot[] stations = new StationSlot[2];
    TMP_Text dayClock, reserve, mapLabel, messageLabel, practiceText, discardLabel;
    RectTransform notice, practice, discard, cueArrow, cueShadow;
    CanvasGroup cuePulse;
    float cueCenter;
    bool cueActive;
    Button cueTarget;
    float messageUntil, nextHudTick;
    Image dayProgress, riverLevel;
    bool finishingPractice;
    int savedOnFrame = -1;

    Button HudButton(string name, float x, float y, float w, float h, UnityEngine.Events.UnityAction callback)
    {
        // Raised edges distinguish usable controls from the clock and waiting gauges.
        var root = Box(hud, name, x, y, w, h, Card);
        Box(root, "Foot", 0, h, w, 4, new Color32(5, 13, 30, 214));
        Box(root, "Edge", 0, 0, w, 3, new Color32(172, 209, 247, 80));
        var button = root.gameObject.AddComponent<Button>();
        button.targetGraphic = root.GetComponent<Image>();
        button.targetGraphic.raycastTarget = true;
        button.onClick.AddListener(game.Sound.Tap);
        button.onClick.AddListener(callback);
        var colors = button.colors;
        colors.highlightedColor = new Color(1.38f, 1.38f, 1.38f, 1);
        colors.pressedColor = new Color(.7f, .7f, .7f, 1);
        colors.disabledColor = new Color(.42f, .48f, .56f, .95f);
        button.colors = colors;
        return button;
    }

    static void HudAvailable(Button button, bool usable)
    {
        if (button.interactable == usable) return;
        button.interactable = usable;
        button.transform.Find("Foot").gameObject.SetActive(usable);
        button.transform.Find("Edge").gameObject.SetActive(usable);
    }

    TMP_Text HudText(Transform parent, float x, float y, float w, float h, int size, Color tint)
    {
        var label = Label(parent, "", x, y, w, h, size, tint, FontStyle.Bold);
        label.alignment = TextAlignmentOptions.Center;
        label.enableAutoSizing = true;
        label.fontSizeMin = 16;
        label.fontSizeMax = size;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        return label;
    }

    void BuildShiftHud()
    {
        hud = Box(canvas, "Shift HUD", 0, 0, 1400, 800, Color.clear);
        var clock = Box(hud, "Shift clock", 22, 20, 228, 62, Ink);
        ImageArt(clock, "Sun", NamiStamps.Get(NamiStamps.Icon.Sun), 10, 8, 42, 42);
        dayClock = HudText(clock, 54, 0, 164, 56, 22, Cream);
        dayProgress = Bar(clock, "Guests served", 0, 56, 228, 6, StoryGold);

        var river = HudButton("Veridian River", 969, 20, 188, 62, DrawRiverView);
        ImageArt(river.transform, "Water", waterIcon, 12, 8, 32, 40);
        reserve = HudText(river.transform, 46, 0, 134, 56, 23, Cyan);
        riverLevel = Bar(river.transform, "Water level", 0, 56, 188, 6, Cyan);
        var map = HudButton("Room overview", 1166, 20, 140, 62, () => scene.Overview = !scene.Overview);
        ImageArt(map.transform, "Map", NamiStamps.Get(NamiStamps.Icon.Map), 6, 9, 45, 45);
        mapLabel = HudText(map.transform, 49, 0, 85, 62, 21, Cream);
        var pause = HudButton("Pause", 1316, 20, 62, 62, OnPause);
        Box(pause.transform, "Pause", 19, 17, 8, 28, Cream);
        Box(pause.transform, "Pause", 35, 17, 8, 28, Cream);

        for (int i=0; i<guests.Length; i++)
        {
            var g = guests[i] = new GuestSlot();
            g.button = HudButton("Guest " + (i+1), 22 + i*192, 703, 182, 77, () => Serve(g.guest));
            Transform slot = g.button.transform;
            var crop = Box(slot, "Guest portrait", 7, 5, 53, 60, Card);
            crop.gameObject.AddComponent<RectMask2D>();
            var portrait = Box(crop, "Portrait", -35, -30, 122, 122, Color.white);
            g.portrait = portrait.GetComponent<Image>();
            g.number = HudText(slot, 65, 4, 108, 27, 19, Muted);
            g.verb = HudText(slot, 62, 28, 114, 37, 23, Cream);
            g.patience = Bar(slot, "Patience", 0, 71, 182, 6, Green);
            g.button.gameObject.SetActive(false);
        }
        BuildStation(0, spring, 994, Cyan);
        BuildStation(1, tidal, 1191, Hex("DDB4FF"));
        discard = (RectTransform)HudButton("Discard latest", 806, 712, 171, 62, () => controls.QueueDiscard()).transform;
        discardLabel = HudText(discard, 5, 0, 161, 62, 20, Hex("FFBDAC"));
        discard.gameObject.SetActive(false);
        notice = Box(hud, "Feedback", 310, 21, 578, 56, Ink);
        messageLabel = HudText(notice, 14, 0, 550, 56, 22, Cream);
        notice.gameObject.SetActive(false);
        // The tip lives next to the relevant control. None of its art receives input.
        practice = Box(hud, "Practice tip", 0, 0, 0, 0, Cream);
        cueShadow = Box(practice, "Shadow", 0, 46, 0, 4, Ink);
        practiceText = HudText(practice, 15, 0, 0, 46, 22, Ink);
        cueArrow = Box(practice, "Next action", 0, 52, 24, 6, StoryGold);
        cuePulse = cueArrow.gameObject.AddComponent<CanvasGroup>();
        cuePulse.blocksRaycasts = false;
        Box(cueArrow, "Tip", 4, 6, 16, 5, StoryGold);
        Box(cueArrow, "Point", 8, 11, 8, 5, StoryGold);
        practice.gameObject.SetActive(false);
    }

    void BuildStation(int index, MachineController machine, int x, Color tint)
    {
        var s = stations[index] = new StationSlot { machine = machine };
        s.button = HudButton(machine.Type.ToString(), x, 703, 187, 77, () => controls.QueueMachine(machine));
        s.title = HudText(s.button.transform, 4, 3, 179, 34, 22, tint);
        s.title.text = machine.Type.ToString().ToUpperInvariant();
        s.status = HudText(s.button.transform, 4, 32, 179, 34, 21, Cream);
        s.progress = Bar(s.button.transform, "Machine progress", 0, 71, 187, 6, tint);
    }

    void Serve(CustomerController customer)
    {
        if (customer == null || customer.IsLeaving) return;
        var job = game.prompts.JobFor(customer);
        if (job != null && job.Stage == JobStage.Ready) controls.QueueMachine(job.Machine);
        else if (job != null && job.Stage == JobStage.InHand && job.PreferredMachine != null)
            controls.QueueMachine(job.PreferredMachine);
        else controls.QueueCustomer(customer);
    }

    void TickShiftHud()
    {
        // Keep the small pointer smooth without rebuilding the text every frame.
        if (practice.gameObject.activeSelf && (promptOpen || BlocksWorldInput))
            practice.gameObject.SetActive(false);
        if (practice.gameObject.activeSelf && cueActive)
        {
            float pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * 4.4f);
            cueArrow.anchoredPosition = new Vector2(cueCenter - 12, -52 - 4f * pulse);
            cuePulse.alpha = .76f + .24f * pulse;
        }
        if (Time.unscaledTime < nextHudTick) return;
        nextHudTick = Time.unscaledTime + .08f;
        var guestsToday = game.spawner;
        dayClock.text = game.IsTutorialRun ? L("Practice", "Latihan") :
            L("Day ", "Hari ") + game.CurrentDay + "   " + game.ShiftClock;
        dayProgress.fillAmount = (float)guestsToday.ResolvedCount / Mathf.Max(1, guestsToday.ScheduledCount);
        int water = game.resources.Water;
        reserve.text = water + L("  River", "  Sungai");
        riverLevel.fillAmount = water * .01f;
        reserve.color = riverLevel.color = water < 30 ? Hex("FF9780") : water < 60 ? StoryGold : Cyan;
        mapLabel.text = scene.Overview ? "Nami" : L("Map", "Peta");

        // Keep a guest's shortcut in the same slot until they leave.
        foreach (var g in guests)
            if (g.guest == null || g.guest.IsLeaving || !IsActiveGuest(g.guest))
            { g.guest = null; g.button.gameObject.SetActive(false); }
        for (int i = 0; i < guestsToday.ActiveCount; ++i)
        {
            CustomerController guest = guestsToday.ActiveCustomers[i];
            if (guest == null || guest.IsLeaving) continue;
            GuestSlot free = null;
            foreach (var slot in guests)
            {
                if (slot.guest == guest) { free = slot; break; }
                if (slot.guest == null && free == null) free = slot;
            }
            if (free != null) RefreshGuest(free, guest);
        }
        int held = game.prompts.HeldCount;
        discard.gameObject.SetActive(held > 0 && !game.IsTutorialRun);
        if (held > 0) discardLabel.text = L("Discard", "Buang") + "    " + held + "/2";
        foreach (var station in stations)
        {
            var m = station.machine;
            var job = game.prompts.JobAt(m);
            bool ready = m.State == MachineState.Ready;
            // During a walk even a busy station can be a useful queued step.
            bool usable = scene.Player.IsAutoWalking || game.prompts.CanUseMachine(m, out _);
            HudAvailable(station.button, usable);
            station.status.color = ready ? StoryGold : usable ? Cream : Muted;
            station.progress.fillAmount = m.Progress;
            string id = job?.Customer != null ? "#" + job.Customer.QueueNumber + "  " : "";
            station.status.text = ready ? id + L("Collect", "Ambil") :
                m.State == MachineState.Processing ? id + Mathf.CeilToInt(m.SecondsRemaining) + L("s", " dtk") :
                m.WaterCost + L(" water", " air");
        }
        notice.gameObject.SetActive(!promptOpen && Time.unscaledTime < messageUntil);
        if (game.IsTutorialRun && !promptOpen && guestsToday.IsDayComplete && !finishingPractice)
        {
            PracticeResult();
            return;
        }
        bool firstOrder = game.CurrentDay == 1 && game.ShiftCompleted == 0 && guestsToday.ResolvedCount < 2;
        bool guide = (game.IsTutorialRun || firstOrder) && !promptOpen && !BlocksWorldInput &&
            !notice.gameObject.activeSelf && !guestsToday.IsDayComplete;
        if (!guide || !GuideNextAction()) practice.gameObject.SetActive(false);
    }

    bool IsActiveGuest(CustomerController customer)
    {
        var list = game.spawner.ActiveCustomers;
        for (int i=0; i<list.Count; ++i) if (list[i] == customer) return true;
        return false;
    }

    void RefreshGuest(GuestSlot slot, CustomerController guest)
    {
        slot.guest = guest;
        slot.button.gameObject.SetActive(true);
        slot.portrait.sprite = GuestArt(guest);
        bool priority = IsClinic(guest.Prompt);
        slot.number.color = priority ? StoryGold : Muted;
        slot.number.text = "#" + guest.QueueNumber + " " + (priority ? L("Clinic", "Klinik") : guest.Prompt.customerName);
        slot.patience.fillAmount = guest.PatienceRatio;
        slot.patience.color = guest.PatienceRatio < .25f ? Red : guest.PatienceRatio < .5f ? StoryGold : Green;
        var job = game.prompts.JobFor(guest);
        bool usable = job == null ? guest.IsAtEntrance || guest.CanInteract : job.Stage != JobStage.Processing;
        HudAvailable(slot.button, usable);
        slot.verb.color = usable ? Cream : Muted;
        if (job == null)
        {
            slot.verb.text = guest.IsAtEntrance ? L("Seat", "Duduk") : !guest.CanInteract ? L("Walking", "Berjalan") :
                guest.NeedsRetry ? L("Retry", "Ulangi") : L("Order", "Pesanan");
            if (guest.IsAtEntrance || guest.CanInteract) slot.verb.color = Cyan;
            return;
        }
        switch (job.Stage)
        {
            case JobStage.InHand: slot.verb.text = L("Load", "Proses"); break;
            case JobStage.Processing: slot.verb.text = Mathf.CeilToInt(job.Machine.SecondsRemaining) + L("s", " dtk"); break;
            case JobStage.Ready: slot.verb.text = L("Collect", "Ambil"); slot.verb.color = StoryGold; break;
            case JobStage.ResultInHand: slot.verb.text = L("Serve", "Antar"); slot.verb.color = Green; break;
        }
    }

    // Teach one step at a time, even when the relevant person is outside the follow camera.
    bool GuideNextAction()
    {
        var prompts = game.prompts;
        var customer = prompts.CurrentCustomer ?? game.spawner.FirstWaitingCustomer ??
            game.spawner.FirstCustomerAtEntrance;
        if (customer == null || customer.IsLeaving) return false;
        GuestSlot slot = null;
        foreach (var g in guests)
            if (g.guest == customer) { slot = g; break; }
        if (slot == null) return false;

        var job = prompts.JobFor(customer);
        if (job == null)
        {
            if (customer.IsAtEntrance)
                return PointTo(slot.button, L("Seat your guest at a desk", "Pilih Duduk untuk mencari meja"));
            if (!customer.CanInteract) return false;
            return PointTo(slot.button, customer.NeedsRetry
                ? L("Retry with two matching details", "Ulangi dengan dua detail yang tepat")
                : L("Open the guest's order", "Buka pesanan pelanggan"));
        }

        // The ticket automatically sends Nami to a free machine. A second command
        // would enqueue a duplicate walk, so let that trip play out without a nudge.
        if (scene.Player.IsAutoWalking) return false;
        if (job.Stage == JobStage.ResultInHand)
            return PointTo(slot.button, L("Serve the result to ", "Antar hasil ke ") + customer.Prompt.customerName);

        var machine = job.Machine ?? job.PreferredMachine;
        if (machine == null) return false;
        Button station = machine == spring ? stations[0].button : stations[1].button;
        if (job.Stage == JobStage.Ready)
            return PointTo(station, L("Collect the result", "Ambil hasilnya"));
        if (job.Stage == JobStage.InHand && machine.State == MachineState.Idle)
            return PointTo(station, L("Load the order here", "Proses pesanan di sini"));
        if (job.Stage == JobStage.Processing)
            return PointTo(station, L("Water used", "Air terpakai") + "  " + job.WaterSpent, false);
        return false;
    }

    bool PointTo(Button button, string line, bool actionable = true)
    {
        if (!button.isActiveAndEnabled || (actionable && !button.interactable)) return false;
        var target = (RectTransform)button.transform;
        float center = target.anchoredPosition.x + target.rect.width * .5f;
        if (practiceText.text != line)
        {
            practiceText.text = line;
            float width = Mathf.Clamp(Mathf.Ceil(practiceText.GetPreferredValues(line, 960, 46).x) + 32, 188, 442);
            practice.sizeDelta = new Vector2(width, 46);
            cueShadow.sizeDelta = new Vector2(width, 4);
            practiceText.rectTransform.sizeDelta = new Vector2(width - 30, 46);
        }
        float left = Mathf.Clamp(center - practice.rect.width * .5f, 22, 1378 - practice.rect.width);
        practice.anchoredPosition = new Vector2(left, target.anchoredPosition.y + (actionable ? 81 : 60));
        if (actionable && (!practice.gameObject.activeSelf || !cueActive || !Mathf.Approximately(cueCenter, center - left)))
            cueArrow.anchoredPosition = new Vector2(center - left - 12, -54);
        cueCenter = center - left;
        cueActive = actionable;
        cueTarget = button;
        cueArrow.gameObject.SetActive(actionable);
        practice.gameObject.SetActive(true);
        return true;
    }

    void PracticeResult()
    {
        finishingPractice = true;
        messageUntil = 0;
        notice.gameObject.SetActive(false);
        practice.gameObject.SetActive(false);
        game.Pause();
        ClearSheet();
        sheet.sizeDelta = new Vector2(790, 350);
        int spent = game.resources.WaterUsedTotal - game.ShiftStartStats.waterUsedTotal;
        bool delivered = game.ShiftCompleted > 0;
        bool happy = delivered && game.resources.Happiness >= game.ShiftStartStats.happiness;
        string headline = !delivered ? L("Time ran out", "Waktu habis") : happy
            ? L("Order delivered!", "Pesanan terkirim!") : L("Almost there!", "Hampir berhasil!");
        string note = happy
            ? L("Water used", "Air terpakai") + "  " + spent + "     /     " +
                L("Happiness", "Kebahagiaan") + "  +" + (game.resources.Happiness - game.ShiftStartStats.happiness)
            : L("Try matching two details, then choose SPRING.", "Cocokkan dua detail, lalu pilih SPRING.");
        Box(sheet, "Trim", 0, 0, 790, 7, happy ? Cyan : StoryGold);
        ImageArt(sheet, "Practice stamp", NamiStamps.Get(happy ? NamiStamps.Icon.Check : NamiStamps.Icon.Book),
            363, 25, 64, 64);
        StoryText(sheet, headline, 32, 91, 726, 58, 40, Cream, true).alignment = TextAlignmentOptions.Center;
        StoryText(sheet, note, 32, 154, 726, 48, 23, happy ? Cyan : Muted).alignment = TextAlignmentOptions.Center;
        Action(sheet, L("Main menu", "Menu utama"), 34, 237, 220, 74, Card, FinishTutorial);
        Action(sheet, L("Try again", "Ulangi"), 264, 237, 220, 74, Raised, OnRestartShift);
        Action(sheet, L("Start story", "Mulai cerita"), 494, 237, 262, 74, Blue, () =>
        {
            // Restore title-screen navigation before opening the checkpoint confirmation.
            FinishTutorial();
            ConfirmNewGame();
        });
    }

    void NotifyPlayer(string line, Color color, float seconds = 2f)
    {
        if (!built || messageLabel == null) return;
        messageLabel.text = line;
        messageLabel.color = color;
        messageUntil = Time.unscaledTime + seconds;
    }

    public void ShowBanner(string title, string subtitle)
    {
        // The clock already names day one. Give the first guest priority.
        if (game.CurrentDay != 1) NotifyPlayer(title, StoryGold, 1.35f);
    }
    public void ShowLesson(string lesson, bool positive)
    {
        if (!positive) return;
        savedOnFrame = Time.frameCount;
        NotifyPlayer(L("Water saved!", "Air dihemat!"), Green);
    }

    public void ShowMessage(string line)
    {
        if (string.IsNullOrEmpty(line)) return;
        if (game.Phase == GamePhase.MainMenu)
        {
            secondary = true;
            ClearSheet();
            sheet.sizeDelta = new Vector2(700, 264);
            StoryText(sheet, L("Cannot read this save.", "Progres tidak dapat dibaca."), 44, 40, 612, 80, 30, Cream);
            Action(sheet, L("Back", "Kembali"), 44, 153, 612, 65, Blue, DrawScreen);
            return;
        }
        // Machine progress, guest state and costs are already visible at the edge of the screen.
        if (line.StartsWith("NEW CUSTOMER") || line.StartsWith("Water deducted") || line.StartsWith("RESULT IN") || line.Contains("READY!") ||
            line.Contains(" is busy ") || line.StartsWith("Take ")) return;
        if (line.StartsWith("Hands full")) line = L("Hands full. Load or serve first.", "Tangan penuh. Proses atau antar dulu.");
        else if (line.StartsWith("You must be")) line = L("Take an order first.", "Ambil pesanan dulu.");
        else if (line.StartsWith("Not enough water")) line = L("Not enough water.", "Air tidak cukup.");
        else if (line.StartsWith("Prompt rejected"))
        {
            if (savedOnFrame == Time.frameCount) return;
            line = L("Request declined", "Permintaan ditolak");
        }
        else if (line.StartsWith("Customer waited")) line = L("A guest left.", "Pelanggan pergi.");
        else if (line.StartsWith("Nami can plan")) line = L("Three moves queued.", "Tiga langkah dalam antrean.");
        else if (line.StartsWith("No clear")) line = L("Path blocked", "Jalan terhalang");
        else if (line.StartsWith("Follow the highlighted")) line = L("Keep this practice order.", "Simpan pesanan latihan ini.");
        else if (line.StartsWith("No finished result")) line = L("Still processing.", "Masih diproses.");
        else if (line.StartsWith("Still processing")) line = L("Still processing.", "Masih diproses.");
        else if (line.StartsWith("Collect a finished")) line = L("Collect the result first.", "Ambil hasil dulu.");
        else if (line.StartsWith("Move closer")) line = L("Move closer to serve.", "Dekati pelanggan dulu.");
        else if (line.StartsWith("Nothing in")) line = L("Hands empty", "Tangan kosong");
        NotifyPlayer(line, Cream);
    }

    public void ShowReaction(string text, Sprite portrait, int waterCost, int happinessChange,
        int socialChange, bool isJunkPrompt, PromptData prompt, string lesson)
    {
        if (isJunkPrompt)
        {
            NotifyPlayer(L("Water wasted   ", "Air terbuang   ") + waterCost, StoryGold);
            return;
        }
        if (IsClinic(prompt) && socialChange > 0)
        {
            NotifyPlayer(L("Clinic   /   Community +", "Klinik   /   Sosial +") + socialChange, Green);
            return;
        }
        bool happy = text == "Customer satisfied!";
        string result = happy ? L("Delivered!", "Terkirim!") : L("Missed the mark", "Kurang sesuai");
        string delta = happinessChange > 0 ? "+" + happinessChange : happinessChange.ToString();
        NotifyPlayer(result + L("   Happiness ", "   Kebahagiaan ") + delta, happy ? Green : StoryGold);
    }
}

