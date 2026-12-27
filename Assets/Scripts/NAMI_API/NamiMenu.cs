using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.Events;

public partial class UIManager
{
    const string MotionKey = "Nami.Menu.Still";
    static readonly Color Amber = Hex("FFD28A"), Mist = Hex("A6E0D4");
    Image landscape;
    CanvasGroup duskTint;
    NamiDusk dusk;
    TMP_FontAsset menuFont;
    bool stillMenu;
    RectTransform titleMark;
    float entryTime;
    sealed class TitleChoice
    {
        public Button button;
        public TMP_Text name, hint;
        public RectTransform star;
        public Image shine;
        public float level;
    }
    readonly System.Collections.Generic.List<TitleChoice> choices = new System.Collections.Generic.List<TitleChoice>();
    TitleChoice selectedChoice;

    TMP_Text MenuText(Transform parent, string value, float x, float y, float w, float h, int size, Color tint, bool bold = false)
    {
        var label = Label(parent, value, x,y,w,h,size,tint);
        if (menuFont == null) menuFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        if (menuFont != null) label.font = menuFont;
        label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        label.enableAutoSizing = true;
        label.fontSizeMin = 16;
        label.fontSizeMax = size;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        return label;
    }

    void BuildLandscape()
    {
        stillMenu = PlayerPrefs.GetInt(MotionKey,0) != 0;
        landscape = Box(overlay, "Evening at Veridian", 0, 0, 1400, 800, Color.white).GetComponent<Image>();
        landscape.sprite = StoryArt("Veridian") ?? StoryArt("Title") ?? riverSnapshot;
        var rect = landscape.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.SetAsFirstSibling();
        var fit = landscape.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fit.aspectRatio = landscape.sprite.rect.width / landscape.sprite.rect.height;
        var effects = new GameObject("River, leaves and sky", typeof(RectTransform), typeof(CanvasRenderer), typeof(NamiDusk));
        RectTransform stretch = (RectTransform)effects.transform;
        stretch.SetParent(rect,false);
        stretch.anchorMin = Vector2.zero; stretch.anchorMax = Vector2.one;
        stretch.offsetMin = stretch.offsetMax = Vector2.zero;
        dusk = effects.GetComponent<NamiDusk>();
        dusk.raycastTarget = false;
        dusk.still = stillMenu;
        duskTint = landscape.gameObject.AddComponent<CanvasGroup>();
    }

    void DrawMainMenu()
    {
        PrepareFullScreen("Main menu", Color.clear);
        if (landscape == null) BuildLandscape();
        landscape.gameObject.SetActive(true);
        landscape.color = Color.white;
        duskTint.alpha = 1;
        choices.Clear();
        selectedChoice = null;
        entryTime = Time.unscaledTime;
        titleMark = Box(sheet, "Wordmark", 69, 71, 444, 200, Color.clear);
        ImageArt(titleMark, "Nami API", StoryArt("Wordmark") ?? logo, 0, 0, 444, 200);
        bool saved = game.saves.TryLoad(out SaveManager.SaveData save);
        if (saved)
        {
            MenuOption("Continue", L("Continue","Lanjutkan"), L("Day ","Hari ")+save.nextDay + L(" of 7"," dari 7"), 304, OnContinue);
            MenuOption("Practice", L("Learn to play","Cara bermain"), L("One guided order","Satu pesanan terpandu"), 393, StartPractice);
            MenuOption("New Game", L("New story","Cerita baru"), L("Start from day one","Mulai dari hari pertama"), 482, ConfirmNewGame);
        }
        else
        {
            MenuOption("Practice", L("Learn to play","Cara bermain"), L("One guided order","Satu pesanan terpandu"), 339, StartPractice);
            MenuOption("New Game", L("Start story","Mulai cerita"), L("Seven days by the river","Tujuh hari di tepi sungai"), 428, ConfirmNewGame);
        }
        MenuOption("Settings", L("Settings","Pengaturan"), L("Sound, language and motion","Suara, bahasa, dan animasi"), saved ? 571 : 517, ShowSettings);

        var language=FlatButton("Language", sheet, 81, 709, 174, 56, ToggleLanguage);
        MenuText(language.transform, useIndonesian ? "<color=#FFD28A>ID</color>    /    EN" : "<color=#FFD28A>EN</color>    /    ID", 6,0,160,56,21,Cream,true).alignment=TextAlignmentOptions.Center;
        Box(sheet,"Divider",254,725,2,24, new Color(.92f,.97f,.96f,.45f));
        var about=FlatButton("About",sheet,266,709,166,56,ShowAbout);
        MenuText(about.transform,L("About","Tentang"),15,0,143,56,21,Cream,true).alignment=TextAlignmentOptions.Center;
        FocusFirst(choices[0].button);
        TickMenu();
#if ENABLE_INPUT_SYSTEM
        if(UnityEngine.InputSystem.Keyboard.current==null) return;
#endif
        var help=Box(sheet,"Navigation hint",949,723,407,48,new Color(.025f,.083f,.13f,.71f));
        MenuText(help, L("Arrows to move     /     Enter to select","Panah untuk pilih     /     Enter untuk buka"),
            12,0,383,48,19,Cream).alignment=TextAlignmentOptions.Center;
    }

    Button FlatButton(string name, Transform parent, float x,float y,float width,float height,UnityAction click)
    {
        var rect = Box(parent, name,x,y,width,height, Color.clear);
        var b = rect.gameObject.AddComponent<Button>();
        b.targetGraphic=rect.GetComponent<Image>();
        b.targetGraphic.raycastTarget=true;
        if(name=="Language" || name=="About")
        {
            b.targetGraphic.color=Amber;
            var colors=b.colors;
            colors.normalColor=colors.selectedColor=Color.clear;
            colors.highlightedColor=new Color(1,1,1,.15f);
            colors.pressedColor=new Color(1,1,1,.28f);
            b.colors=colors;
            var hover=rect.gameObject.AddComponent<EventTrigger>();
            var enter=new EventTrigger.Entry { eventID=EventTriggerType.PointerEnter };
            enter.callback.AddListener(_=>{ selectedChoice=null; current=b; });
            hover.triggers.Add(enter);
        }
        b.onClick.AddListener(game.Sound.Tap);
        b.onClick.AddListener(click);
        return b;
    }

    void MenuOption(string key,string title,string hint,float y,UnityAction click)
    {
        var choice=new TitleChoice();
        choices.Add(choice);
        var entry=choice.button=FlatButton(key,sheet,73,y,440,84,click);
        choice.shine=Box(entry.transform,"Sunbeam",0,0,440,84,Color.clear).GetComponent<Image>();
        choice.shine.sprite = NamiArt.SoftGlow;
        choice.shine.preserveAspect=false;
        choice.star=Box(entry.transform,"Guiding star",0,27,20,20,Color.clear);
        for(int i=0;i<7;i++)
        {
            int length=20 - 6*Mathf.Abs(i-3);
            Box(choice.star,"Spark",i*3,10-length*.5f,3,length,Amber);
        }
        choice.name=MenuText(entry.transform,title,43,3,376,45,34,Cream,true);
        choice.hint=MenuText(entry.transform,hint,45,47,378,30,21,Mist);
        void Pick()
        {
            if (selectedChoice==choice) return;
            selectedChoice=choice;
        }
        var trigger=entry.gameObject.AddComponent<EventTrigger>();
        foreach(var kind in new[]{EventTriggerType.PointerEnter, EventTriggerType.Select})
        {
            var ev=new EventTrigger.Entry{eventID=kind};
            ev.callback.AddListener(_=>Pick());
            trigger.triggers.Add(ev);
        }
        if(selectedChoice==null) { Pick(); choice.level = 1; }
    }

    void TickMenu()
    {
        if(titleMark == null) return;
        float age=Time.unscaledTime-entryTime;
        float intro=stillMenu ? 1 : Mathf.SmoothStep(0,1,age*1.8f);
        titleMark.anchoredPosition=new Vector2(69,-71-(1-intro)*16);
        for(int i=0;i<choices.Count;i++)
        {
            var choice=choices[i];
            bool selected=selectedChoice==choice;
            float k=choice.level=stillMenu ? (selected ? 1 : 0) :
                Mathf.MoveTowards(choice.level,selected ? 1 : 0,Time.unscaledDeltaTime*7.4f);
            float sway=stillMenu ? 0 : Mathf.Sin(age*3f)*3f;
            choice.star.gameObject.SetActive(k>.05f);
            choice.star.anchoredPosition=new Vector2(14+sway,-28);
            choice.star.localScale=Vector3.one*k;
            choice.shine.color=new Color(.87f,.78f,.44f,.125f*k);
            float dx=11*k-(1-intro)*12;
            choice.name.rectTransform.anchoredPosition=new Vector2(43+dx,-3);
            choice.hint.rectTransform.anchoredPosition=new Vector2(45+dx,-47);
            choice.name.color=Color.Lerp(Cream,Amber,k);
            choice.hint.color=Color.Lerp(new Color(.76f,.84f,.86f),Mist,k);
        }
    }

    void StartPractice() => game.StartTutorialRun();

    void ConfirmNewGame()
    {
        if (!game.HasSave) { game.NewRun(); return; }
        secondary = true;
        ClearSheet();
        sheet.sizeDelta = new Vector2(700, 336);
        StoryText(sheet, L("Replace your checkpoint?", "Ganti progres tersimpan?"), 42, 25, 615, 60, 34, Cream, true);
        StoryText(sheet, L("Starting a new story erases your saved shift.", "Cerita baru akan menghapus shift tersimpan."), 42, 90, 615, 90, 24, Muted);
        FocusFirst(Action(sheet, L("Cancel", "Batal"), 42, 222, 296, 65, Raised, DrawScreen));
        Action(sheet, L("New story", "Cerita baru"), 350, 222, 305, 65, Hex("903747"), OnNewRun);
    }

    void ToggleLanguage()
    {
        useIndonesian = !useIndonesian;
        NamiWorld.Instance?.SetLanguage(useIndonesian);
        PlayerPrefs.SetInt(LanguagePreferenceKey, useIndonesian ? 1 : 0);
        PlayerPrefs.Save();
        DrawScreen();
    }

    void ShowSettings()
    {
        secondary = true;
        ClearSheet();
        StoryText(sheet, L("Settings", "Pengaturan"), 44, 25, 612, 65, 39, Cream, true);
        VolumeRow(L("Sound effects", "Efek suara"), 111, true);
        VolumeRow(L("Ambience", "Suara latar"), 193, false);
        MuteButton(285);
        TMP_Text motion=null;
        string TextForMotion() => stillMenu ? L("Title animation    Off", "Animasi judul    Mati") : L("Title animation    On", "Animasi judul    Aktif");
        var toggle=Action(sheet,TextForMotion(),44,357,612,60,Raised,() =>
        {
            stillMenu=!stillMenu;
            if(dusk!=null){dusk.still=stillMenu;dusk.SetVerticesDirty();}
            PlayerPrefs.SetInt(MotionKey,stillMenu?1:0);
            PlayerPrefs.Save();
            motion.text=TextForMotion();
        });
        motion=toggle.GetComponentInChildren<TMP_Text>(true);
        Action(sheet, L("Language   /   Bahasa Indonesia", "Bahasa   /   English"), 44, 435, 612, 64, Raised, ToggleLanguage);
        FocusFirst(Action(sheet, L("Back", "Kembali"), 44, 544, 612, 68, Blue, DrawScreen));
    }

    void ShowAbout()
    {
        secondary = true;
        ClearSheet();
        sheet.sizeDelta = new Vector2(700, 475);
        ImageArt(sheet, "Logo", StoryArt("Wordmark") ?? logo, 192, 28, 316, 132);
        StoryText(sheet, L("Serve your guests over seven shifts. Every answer uses river water. Choose which orders to take and how much water to spend.",
            "Layani pelanggan selama tujuh shift. Setiap jawaban memakai air sungai. Pilih pesanan yang mau dilayani dan hemat air."),
            55, 173, 590, 165, 24, Cream).alignment = TextAlignmentOptions.Center;
        Action(sheet, L("Back", "Kembali"), 48, 360, 248, 66, Raised, DrawScreen);
        FocusFirst(Action(sheet,L("Learn to play","Cara bermain"),308,360,344,66,Blue,StartPractice));
    }

    void DrawPause()
    {
        ClearSheet();
        StoryText(sheet, L("Paused", "Jeda"), 44, 20, 612, 72, 44, Cream, true);
        StoryText(sheet, game.IsTutorialRun ? L("Practice leaves your save untouched.", "Latihan tidak mengubah progres tersimpan.")
            : L("Progress is saved after each shift.", "Progres tersimpan setiap selesai shift."), 44, 85, 612, 62, 23, Muted);
        FocusFirst(Action(sheet, L("Resume", "Lanjutkan"), 44, 163, 612, 72, Blue, OnResume));
        Action(sheet, L("How to play", "Cara bermain"), 44, 247, 612, 64, Raised, DrawGuide);
        Action(sheet, L("River", "Sungai"), 44, 323, 298, 66, Raised, DrawRiverView);
        Action(sheet, L("Settings", "Pengaturan"), 355, 323, 301, 66, Raised, ShowSettings);
        Action(sheet, L("Restart shift", "Ulangi shift"), 44, 418, 612, 64, Card, () => ConfirmLeave(true));
        Action(sheet, L("Main menu", "Menu utama"), 44, 506, 612, 64, Card, () => ConfirmLeave(false));
        StoryText(sheet,L("Tab   Map       Esc   Resume", "Tab   Peta       Esc   Lanjutkan"),44,580,612,58,18,Muted).alignment=TextAlignmentOptions.Center;
    }

    void ConfirmLeave(bool restart)
    {
        if(game.IsTutorialRun) { if(restart) game.RestartShift(); else FinishTutorial(); return; }
        secondary=true;
        ClearSheet();
        sheet.sizeDelta=new Vector2(700,348);
        string verb=restart ? L("Restart shift","Ulangi shift") : L("Main menu","Menu utama");
        StoryText(sheet,verb,44,24,612,65,36,Cream,true);
        StoryText(sheet,L("You'll lose this shift's progress.", "Progres shift ini akan hilang."),44,98,612,82,25,Muted);
        FocusFirst(Action(sheet,L("Cancel","Batal"),44,224,292,70,Raised,DrawScreen));
        Action(sheet,verb,350,224,306,70,Blue,()=>{if(restart) game.RestartShift();else game.BackToMainMenu();});
    }

    void DrawGuide()
    {
        secondary=true;
        ClearSheet();
        sheet.sizeDelta=new Vector2(836,674);
        StoryText(sheet,L("How to play","Cara bermain"),45,24,730,66,38,Cream,true);
        void Row(int index,NamiStamps.Icon icon,string en,string id)
        {
            int y=107+index*89;
            ImageArt(sheet,en,NamiStamps.Get(icon),48,y+9,58,58);
            StoryText(sheet,L(en,id),133,y,656,76,23,Cream);
        }
        Row(0,NamiStamps.Icon.Home,"Tap Seat or drag a guest to an empty desk.","Ketuk Duduk atau seret pelanggan ke meja kosong.");
        Row(1,NamiStamps.Icon.Book,"Open Order. Choose two details that match the request.","Buka Pesanan. Pilih dua detail yang sesuai.");
        Row(2,NamiStamps.Icon.Drop,"SPRING saves water. Use TIDAL for complex work. Decline wasteful orders.","SPRING hemat air. Pakai TIDAL untuk tugas rumit. Tolak pesanan yang boros.");
        Row(3,NamiStamps.Icon.Check,"Collect the result, then tap Serve on the guest. You can carry two items.","Ambil hasil, lalu ketuk Antar pada pelanggan. Kamu bisa membawa dua barang.");
        Row(4,NamiStamps.Icon.Map,"Map shows all desks. River pauses the shift to check water and community stats.","Peta menampilkan semua meja. Sungai menjeda shift untuk melihat air dan statistik warga.");
        FocusFirst(Action(sheet,L("Back","Kembali"),44,575,748,65,Blue,DrawScreen));
    }

    void DrawRiverView()
    {
        if (!game.IsPaused) game.Pause();
        PrepareFullScreen("Veridian River", StoryNight);
        // Display the complete, uncropped portrait artwork alongside the current readings.
        float width = 800 * riverSnapshot.rect.width / riverSnapshot.rect.height;
        StoryRiver(0, 0, width, 800);
        int water = game.resources.Water;
        string condition = water < 30 ? L("Drought", "Kekeringan") : water < 60 ? L("Drying", "Mengering") : L("Healthy", "Sehat");
        StoryText(sheet, L("Veridian River", "Sungai Veridian"), 560, 90, 740, 84, 54, Cream, true);
        StoryText(sheet, condition, 562, 180, 700, 46, 30, water < 30 ? Red : water < 60 ? StoryGold : Green, true);
        void Meter(int y, Sprite icon, string caption, int value, Color color)
        {
            ImageArt(sheet, caption, icon, 563, y, 56, 54);
            StoryText(sheet, caption, 645, y, 418, 53, 26, Cream);
            StoryText(sheet, value + " / 100", 1060, y, 216, 53, 26, color, true).alignment = TextAlignmentOptions.MidlineRight;
            Bar(sheet, caption, 645, y+57, 632, 12, color).fillAmount = value / 100f;
        }
        Meter(278, waterIcon, L("Water", "Air"), water, Cyan);
        Meter(385, happinessIcon, L("Happiness", "Kebahagiaan"), game.resources.Happiness, StoryGold);
        Meter(492, socialIcon, L("Community", "Sosial"), game.resources.Social, Green);
        StoryButton(L("Back to shift", "Lanjutkan shift"), 561, 650, 323, OnResume, true);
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

}

