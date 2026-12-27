using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public partial class UIManager
{
    // A closed ticket can be picked up where it was left. Keep only the draft,
    // never scene UI objects, and deal a fresh hand after a returned result.
    sealed class TicketDraft
    {
        public CustomerController owner;
        public int attempt;
        public readonly int[] order = { 0, 1, 2, 3 };
        public readonly bool[] picked = new bool[4];
        public int count;
        public PromptStyle Style => !picked[0] || !picked[1] ? PromptStyle.Vague
            : count == 2 ? PromptStyle.Clear : PromptStyle.Rambling;
    }

    sealed class OrderTile
    {
        public RectTransform frame;
        public Button button;
        public Image face, edge, mark;
        public TMP_Text caption;
        public float lift, speed;
    }

    sealed class Ticket
    {
        public TicketDraft draft;
        public CustomerController owner => draft.owner;
        public readonly OrderTile[] tiles = new OrderTile[4];
        public Image patience, badge, stamp, guide;
        public TMP_Text reserve, hint, progress;
        public Button light, heavy, next;
        public TMP_Text lightCaption, heavyCaption, lightCost, heavyCost;
        public int previousWater = -1;
        public MachineState previousLight, previousHeavy;
        public bool previousFull;
    }

    const float TileTop = 245f;
    readonly List<TicketDraft> ticketDrafts = new List<TicketDraft>();
    readonly System.Random tileShuffle = new System.Random();
    Ticket ticket;
    static bool IsClinic(PromptData p) => PromptCraft.TryGetIndex(p, out int day, out int slot) && day == 5 && slot == 3;
    string OrderTitle(PromptData p) => NamiOrder.For(p).Title(useIndonesian);
    string SayOrder(string en, string id) => useIndonesian ? id : en;

    TicketDraft OpenDraft(CustomerController owner)
    {
        ticketDrafts.RemoveAll(d => d.owner == null || d.owner.IsLeaving || d.owner.Attempts != d.attempt);
        foreach (var draft in ticketDrafts)
            if (draft.owner == owner) return draft;

        var next = new TicketDraft { owner = owner, attempt = owner.Attempts };
        for (int i = next.order.Length - 1; i > 0; --i)
        {
            int j = tileShuffle.Next(i + 1);
            int k = next.order[i]; next.order[i] = next.order[j]; next.order[j] = k;
        }
        ticketDrafts.Add(next);
        return next;
    }

    // Use the same targets for keyboard entry and the practice cue. Never
    // replace the buttons on a pick, so focus and pointer capture stay valid.
    Button WorkbenchFocus()
    {
        if (ticket == null) return null;
        return ticket.next != null ? ticket.next : ticket.tiles[ticket.draft.order[0]].button;
    }

    TMP_Text TicketText(Transform parent, string text, float x, float y, float w, float h,
        int size, Color color, TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft)
    {
        var label = Label(parent, text, x, y, w, h, size, color, FontStyle.Bold);
        label.alignment = alignment;
        label.characterSpacing = 0;
        label.enableAutoSizing = true;
        label.fontSizeMin = 19;
        label.fontSizeMax = size;
        return label;
    }

    public void ShowPromptDetail(PromptData p)
    {
        var owner = game?.prompts?.OfferedCustomer;
        if (owner == null || p == null || !game.IsGameplayActive) return;
        promptOpen = true;
        ticket = new Ticket { draft = OpenDraft(owner) };
        var order = NamiOrder.For(p);
        game.Sound?.Play(NamiCue.Paper);
        ClearSheet();
        sheet.sizeDelta = new Vector2(1000, 550);
        sheet.GetComponent<Image>().color = Hex("FFF3D9");
        Box(sheet, "Ticket binding", 0, 0, 1000, 10, IsClinic(p) ? StoryGold : Cyan);
        Box(sheet, "Ticket edge", 0, 542, 1000, 8, Hex("C7AE88"));

        var avatar = Box(sheet, "Guest", 32, 29, 98, 98, Ink);
        Box(avatar, "Inset", 4, 4, 90, 90, Hex("A4DBD4"));
        avatar.gameObject.AddComponent<RectMask2D>();
        ImageArt(avatar, "Guest portrait", GuestArt(owner), -45, -51, 186, 186);
        var details = avatar.gameObject.AddComponent<Button>();
        details.targetGraphic = avatar.GetComponent<Image>();
        details.targetGraphic.raycastTarget = true;
        var mark = Box(avatar, "Details mark", 66, 66, 32, 32, Ink).GetComponent<Image>();
        TicketText(avatar, "i", 66, 65, 32, 32, 23, Cream, TextAlignmentOptions.Center);
        ticket.patience = Bar(sheet, "Patience", 32, 133, 98, 8, Green);
        string heading = "#" + owner.QueueNumber + "  " + p.customerName + "   /   " + OrderTitle(p);
        if (IsClinic(p)) heading += "   /   " + SayOrder("PRIORITY", "PRIORITAS");
        if (owner.NeedsRetry) heading += "   /   " + SayOrder("TRY AGAIN", "ULANGI");
        TicketText(sheet, heading, 153, 24, 548, 36, 22, owner.NeedsRetry ? Hex("AD4728") : Hex("23706E"));
        var request = TicketText(sheet, order.Line(useIndonesian), 153, 62, 740, 84, 27, Ink);
        bool reading = false;
        details.onClick.AddListener(() =>
        {
            game.Sound?.Play(NamiCue.Paper);
            reading = !reading;
            mark.color = reading ? Blue : Ink;
            request.text = reading ? NamiCampaign.LocalizedPromptDescription(p, useIndonesian) : order.Line(useIndonesian);
        });

        TicketText(sheet, SayOrder("Water", "Air"), 710, 22, 84, 38, 21, Hex("365471"), TextAlignmentOptions.MidlineRight);
        ImageArt(sheet, "Reserve", waterIcon, 800, 23, 30, 36);
        ticket.reserve = TicketText(sheet, "", 834, 22, 68, 38, 25, Ink);
        var close = Action(sheet, "X", 908, 28, 60, 60, Raised, OnClosePromptDetail);
        close.GetComponentInChildren<TMP_Text>(true).fontSize = 24;

        for (int x = 32; x < 961; x += 24)
            Box(sheet, "Perforation", x, 157, 14, 3, Hex("C7BDA9"));
        Box(sheet, "Left notch", 0, 150, 13, 17, Ink);
        Box(sheet, "Right notch", 987, 150, 13, 17, Ink);

        var badge = Box(sheet, "Prompt status", 32, 176, 179, 44, Ink);
        ticket.badge = badge.GetComponent<Image>();
        ImageArt(badge, "Feedback", NamiStamps.Get(NamiStamps.Icon.List), 10, 6, 32, 32);
        ticket.stamp = badge.Find("Feedback").GetComponent<Image>();
        ticket.progress = TicketText(badge, "", 44, 0, 125, 44, 22, Cream, TextAlignmentOptions.Center);
        ticket.hint = TicketText(sheet, "", 232, 173, 736, 50, 23, Ink);

        for (int i = 0; i < ticket.draft.order.Length; i++)
        {
            int index = ticket.draft.order[i];
            MakeTile(order.chips[index], index, 32 + i * 238);
        }

        Box(sheet, "Ticket footer", 0, 414, 1000, 128, Ink);
        if (!game.IsTutorialRun)
        {
            var decline = Action(sheet, SayOrder("Decline", "Tolak"), 28, 437, 201, 82, Hex("943F4F"), () =>
            {
                if (ticket != null && game.prompts.OfferedCustomer == ticket.owner)
                    game.prompts.RejectPrompt();
            });
            decline.GetComponentInChildren<TMP_Text>(true).fontSize = 24;
        }
        else
        {
            ImageArt(sheet, "Machine step", NamiStamps.Get(NamiStamps.Icon.Bolt), 34, 458, 40, 40);
            TicketText(sheet, SayOrder("Send to", "Kirim ke"), 85, 441, 140, 74, 25, Cream);
            ticket.guide = Box(sheet, "Practice target", 0, 0, 0, 0, StoryGold).GetComponent<Image>();
        }

        var routes = Box(sheet, "Send to machine", 252, 432, 716, 92, Color.clear);
        ticket.light = MachineButton(routes, spring, 0, out ticket.lightCaption, out ticket.lightCost);
        ticket.heavy = MachineButton(routes, tidal, 366, out ticket.heavyCaption, out ticket.heavyCost);
        UpdateTicket();
    }

    void MakeTile(NamiOrder.Chip chip, int index, float x)
    {
        var tile = ticket.tiles[index] = new OrderTile();
        tile.lift = ticket.draft.picked[index] ? 12 : 0;
        var frame = Box(sheet, "Prompt tile", x, TileTop - tile.lift, 222, 145, Ink);
        tile.frame = frame;
        tile.edge = frame.GetComponent<Image>();
        var face = Box(frame, "Tile face", 4, 4, 214, 132, Color.white);
        tile.face = face.GetComponent<Image>();
        tile.button = face.gameObject.AddComponent<Button>();
        tile.button.targetGraphic = tile.face;
        tile.face.raycastTarget = true;
        tile.button.onClick.AddListener(() => ToggleOrderTile(index));

        ImageArt(face, "Stamp", NamiStamps.Get(chip.icon), 75, 9, 64, 64);
        tile.caption = TicketText(face, chip.Text(useIndonesian), 5, 74, 204, 53, 23, Ink, TextAlignmentOptions.Center);
        var slot = Box(face, "Pick box", 176, 10, 28, 28, Hex("75828B"));
        Box(slot, "Paper", 3, 3, 22, 22, Cream);
        ImageArt(face, "Selected", NamiStamps.Get(NamiStamps.Icon.Check), 171, 4, 38, 38);
        tile.mark = face.Find("Selected").GetComponent<Image>();
    }

    Button MachineButton(Transform parent, MachineController machine, int x,
        out TMP_Text caption, out TMP_Text price)
    {
        string name = machine == spring ? "SPRING" : "TIDAL";
        var button = Action(parent, name, x, 0, 350, 92, Raised, () => SendTicket(machine));
        var title = button.GetComponentInChildren<TMP_Text>(true);
        Position(title.rectTransform, 23, 7, 197, 37);
        title.alignment = TextAlignmentOptions.MidlineLeft;
        title.fontSize = 26;
        caption = TicketText(button.transform, "", 23, 43, 197, 33, 20, Cream);
        var cost = Box(button.transform, "Water cost", 228, 16, 99, 54, Ink);
        ImageArt(cost, "Cost drop", waterIcon, 8, 9, 30, 36);
        price = TicketText(cost, "", 42, 0, 54, 54, 25, Cream);
        return button;
    }

    void ToggleOrderTile(int index)
    {
        if (ticket == null || !game.IsGameplayActive || game.prompts.OfferedCustomer != ticket.owner) return;
        var draft = ticket.draft;
        bool picked = draft.picked[index] = !draft.picked[index];
        draft.count += picked ? 1 : -1;
        ticket.tiles[index].speed = picked ? 250f : -180f;
        game.Sound?.Play(picked ? NamiCue.Tap : NamiCue.Paper);
        UpdateTicket();
    }

    // Training stays on the practice request until the player can send a
    // focused card. In the campaign all three prompt styles remain playable.
    bool CanSend(MachineController machine)
    {
        if (ticket == null || ticket.draft.count < 2 || game.prompts.HandsFull ||
            game.resources.Water < machine.CostFor(ticket.draft.Style)) return false;
        if (!game.IsTutorialRun) return true;
        var target = PromptCraft.IsComplex(ticket.owner.Prompt) ? tidal : spring;
        return ticket.draft.Style == PromptStyle.Clear && machine == target;
    }

    void UpdateTicket()
    {
        var draft = ticket.draft;
        int water = ticket.previousWater = game.resources.Water;
        bool full = ticket.previousFull = game.prompts.HandsFull;
        ticket.reserve.text = water.ToString();
        ticket.previousLight = spring.State;
        ticket.previousHeavy = tidal.State;
        bool ready = draft.count >= 2;
        bool clear = draft.Style == PromptStyle.Clear;
        bool practice = game.IsTutorialRun;

        for (int i = 0; i < ticket.tiles.Length; i++)
        {
            var tile = ticket.tiles[i];
            bool selected = draft.picked[i];
            bool extra = selected && i >= 2 && (practice || ready);
            tile.mark.gameObject.SetActive(selected);
            tile.mark.sprite = NamiStamps.Get(extra ? NamiStamps.Icon.Warning : NamiStamps.Icon.Check);
            tile.face.color = !selected ? Hex("FFFFF6") : extra ? Hex("FFE0AE") : Hex("086C6D");
            tile.edge.color = !selected ? Hex("48576A") : extra ? Hex("A44823") : Hex("073F4C");
            tile.caption.color = selected && !extra ? Color.white : Ink;
        }

        void SetButton(Button button, TMP_Text caption, TMP_Text price, MachineController machine)
        {
            bool light = machine == spring;
            int cost = machine.CostFor(draft.Style);
            bool enabled = CanSend(machine);
            button.interactable = enabled;
            button.targetGraphic.color = enabled ? (light ? Hex("086F74") : Hex("514991")) : Raised;
            price.text = cost.ToString();
            price.color = water >= cost ? Cream : Hex("FF9981");
            caption.color = enabled ? (light ? Cyan : Hex("F0D8FF")) : Muted;
            if (water < cost) caption.text = SayOrder("Low water", "Air kurang");
            else if (full) caption.text = SayOrder("Hands full", "Tangan penuh");
            else if (machine.State != MachineState.Idle) caption.text = SayOrder("Hold card", "Simpan kartu");
            else caption.text = light ? SayOrder("Everyday", "Sederhana") : SayOrder("Complex", "Rumit");
        }
        SetButton(ticket.light, ticket.lightCaption, ticket.lightCost, spring);
        SetButton(ticket.heavy, ticket.heavyCaption, ticket.heavyCost, tidal);

        bool deep = PromptCraft.IsComplex(ticket.owner.Prompt);
        int extraIndex = draft.picked[2] ? 2 : draft.picked[3] ? 3 : -1;
        bool fix = extraIndex >= 0 && (practice || ready);
        ticket.stamp.sprite = NamiStamps.Get(clear ? NamiStamps.Icon.Check :
            fix ? NamiStamps.Icon.Warning : NamiStamps.Icon.List);
        ticket.badge.color = clear ? Hex("086766") : fix ? Hex("903C22") : Ink;
        ticket.progress.text = clear ? SayOrder("Clear", "Jelas") :
            !fix ? draft.count + " / 2" : draft.Style == PromptStyle.Rambling ?
            SayOrder("Extra", "Berlebih") : SayOrder("Vague", "Samar");

        string hint;
        Button target = null;
        if (full)
            hint = SayOrder("Hands full. Close this ticket and free a hand.", "Tangan penuh. Tutup dulu dan kosongkan satu tangan.");
        else if (water < Mathf.Min(spring.WaterCost, tidal.WaterCost))
            hint = SayOrder("Too little water. Decline to save what remains.", "Air kurang. Tolak untuk menghemat sisa air.");
        else if (practice)
        {
            if (fix)
            {
                target = ticket.tiles[extraIndex].button;
                string extra = ticket.tiles[extraIndex].caption.text;
                int penalty = PromptCraft.ExtraWater(draft.Style);
                hint = penalty > 0
                    ? SayOrder($"Extras cost +{penalty} water. Select '{extra}' again to remove it.",
                        $"Tambahan boros {penalty} air. Pilih lagi '{extra}' untuk menghapus.")
                    : SayOrder($"Off topic! Select '{extra}' again to remove it.",
                        $"Di luar topik! Pilih lagi '{extra}' untuk menghapus.");
            }
            else if (!clear)
            {
                int next = draft.picked[0] ? 1 : 0;
                target = ticket.tiles[next].button;
                string detail = ticket.tiles[next].caption.text;
                hint = next == 0
                    ? SayOrder($"What goes on the study sheet? Pick '{detail}'.",
                        $"Apa isi rangkumannya? Pilih '{detail}'.")
                    : SayOrder($"How long should it be? Pick '{detail}'.",
                        $"Berapa panjangnya? Pilih '{detail}'.");
            }
            else
            {
                target = deep ? ticket.heavy : ticket.light;
                int saved = tidal.CostFor(draft.Style) - spring.CostFor(draft.Style);
                hint = deep ? SayOrder("Send this complex job to TIDAL.", "Kirim tugas rumit ini ke TIDAL.")
                    : SayOrder($"Choose SPRING. It saves {saved} water on this simple job.",
                        $"Pilih SPRING. Hemat {saved} air untuk tugas sederhana ini.");
            }
        }
        else if (!ready)
            hint = draft.count == 0
                ? SayOrder("Pick the two details the customer asked for.", "Pilih dua detail yang diminta pelanggan.")
                : SayOrder("Pick one more detail. Select again to undo.", "Pilih satu detail lagi. Pilih lagi untuk membatalkan.");
        else if (ticket.owner.Prompt.isJunkPrompt)
            hint = SayOrder("Does this need AI? Decline to save water.", "Perlu AI untuk ini? Tolak untuk menghemat air.");
        else if (draft.Style == PromptStyle.Vague)
            hint = SayOrder("A detail is missing. Swap a marked tile.", "Ada detail yang kurang. Ganti pilihan bertanda seru.");
        else if (draft.Style == PromptStyle.Rambling)
        {
            int penalty = PromptCraft.ExtraWater(draft.Style);
            hint = SayOrder($"Extras cost +{penalty} water. Select them again to trim.",
                $"Tambahan boros {penalty} air. Pilih lagi untuk menghapus.");
        }
        else if (game.CurrentDay == 1 || ticket.owner.NeedsRetry)
            hint = deep ? SayOrder("Complex job. Send to TIDAL.", "Tugas rumit. Kirim ke TIDAL.")
                : SayOrder("Everyday job. SPRING saves water.", "Tugas sederhana. SPRING lebih hemat.");
        else
            hint = deep ? SayOrder("Choose a machine for a complex job.", "Pilih mesin untuk tugas rumit.")
                : SayOrder("Choose a machine for an everyday job.", "Pilih mesin untuk tugas sederhana.");

        ticket.hint.color = fix ? Hex("86351B") : clear ? Hex("075E5B") : Ink;
        ticket.hint.text = hint;
        if (practice) GuideTicket(target);
    }

    void GuideTicket(Button target)
    {
        ticket.next = target != null && target.interactable ? target : null;
        ticket.guide.gameObject.SetActive(ticket.next != null);
        if (ticket.next == null) return;
        // Draw behind the actual button frame, never on top of the hit area.
        var frame = (RectTransform)target.transform.parent;
        var glow = ticket.guide.rectTransform;
        glow.SetParent(frame.parent, false);
        glow.SetAsFirstSibling();
        Position(glow, frame.anchoredPosition.x - 7, -frame.anchoredPosition.y - 7,
            frame.sizeDelta.x + 14, frame.sizeDelta.y + 14);
    }

    internal void TickWorkbench()
    {
        if (!promptOpen || ticket == null) return;
        if (ticket.owner == null || ticket.owner != game.prompts.OfferedCustomer || ticket.owner.IsLeaving)
        {
            HidePromptDetail();
            return;
        }
        if (ticket.previousWater != game.resources.Water || ticket.previousFull != game.prompts.HandsFull ||
            ticket.previousLight != spring.State || ticket.previousHeavy != tidal.State) UpdateTicket();

        float ratio = ticket.owner.PatienceRatio;
        ticket.patience.fillAmount = ratio;
        ticket.patience.color = ratio < .25f ? Red : Green;
        for (int i = 0; i < ticket.tiles.Length; i++)
        {
            var tile = ticket.tiles[i];
            float goal = ticket.draft.picked[i] ? 12 : 0;
            if (Mathf.Abs(tile.lift - goal) < .01f) continue;
            tile.lift = Mathf.SmoothDamp(tile.lift, goal, ref tile.speed, .075f, 1000f, Time.unscaledDeltaTime);
            tile.frame.anchoredPosition = new Vector2(tile.frame.anchoredPosition.x, -TileTop + tile.lift);
        }
        if (ticket.next != null && ticket.guide != null)
        {
            var frame = (RectTransform)ticket.next.transform.parent;
            ticket.guide.rectTransform.anchoredPosition = frame.anchoredPosition + new Vector2(-7f, 7f);
            ticket.guide.color = Color.Lerp(new Color32(241, 137, 27, 255), StoryGold,
                .5f + .5f * Mathf.Sin(Time.unscaledTime * 5f));
        }
    }

    void SendTicket(MachineController machine)
    {
        if (!CanSend(machine) || game.prompts.OfferedCustomer != ticket.owner) return;
        if (game.prompts.AcceptPrompt(ticket.draft.Style, machine) == null) return;
        if (machine.State == MachineState.Idle)
            controls.QueueMachine(machine);
        else
            ShowMessage(SayOrder("Card in hand. Tap the free machine when ready.", "Kartu di tangan. Ketuk mesin saat sudah kosong."));
    }

    void OnClosePromptDetail()
    {
        game?.prompts?.CloseOffer();
        HidePromptDetail();
    }

    public void HidePromptDetail()
    {
        if (!promptOpen) return;
        promptOpen = false;
        ticket = null;
        DrawScreen();
    }
}
