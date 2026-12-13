using System;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed partial class MuseumGame
{
    static readonly Color Paper = new Color32(236,232,223,255);
    static readonly Color MutedPaper = new Color32(194,186,170,255);
    static readonly Color Gold = new Color32(232,201,122,255);
    static readonly Color GoldBorder = new Color32(214,182,108,110);
    static readonly Color PanelColor = new Color32(18,22,30,242);
    static readonly Color CardSurface = new Color32(24,29,39,245);
    static readonly Color ButtonNormal = new Color32(46,50,60,255);
    static readonly Color ButtonHover = new Color32(68,72,82,255);
    static readonly Color ButtonPress = new Color32(36,40,48,255);
    Font titleFont, bodyFont;
    static readonly string[] Guide =
    {
        "Selamat datang di Museum Interaktif 3D! Pintu museum sudah terbuka dan kamu bisa langsung masuk untuk menjelajahi seluruh ruangan.",
        "Kontrol: WASD berjalan, tahan Shift berlari, Spasi melompat, V mengganti kamera (Orang Pertama/Ketiga), L mengganti suasana sore/malam. Gerakkan mouse langsung untuk melihat sekeliling.",
        "Ada delapan ruang yang bisa ditemukan, mulai dari kain tradisional, alat musik, sampai senjata pusaka. Ruang Pusaka ada di bagian paling dalam, di balik Aula.",
        "Arahkan titik tengah layar ke koleksi hingga bercahaya. Tekan E atau klik kiri, lalu amati beberapa detik sampai koleksinya tercatat.",
        "Beberapa koleksi punya kuis tebak asal di peta. Kunjunganmu selesai setelah semua ruang dijelajahi dan semua koleksi utama diperiksa. Tekan Esc kapan saja untuk membuka menu."
    };
    Canvas canvas;
    RectTransform modal, toast, roomCard, prompt, overlay, menuHint, mapArea, crosshairRoot;
    RawImage mapImage;
    Image crosshairDot, crosshairShadow, crosshairRing;
    float crosshairFocus;
    Text toastText, roomText, promptText, overlayText, inspectionProgress, quizStatus, answerLabel;
    RectTransform guessPin, truthPin, pinLine;
    Button answerButton;
    RectTransform[] mapLabels;
    float toastUntil, roomUntil, mapZoom = 1;
    Vector2 mapCenter, mapPress, mapDragStart;
    Vector2? mapGuess;
    bool mapDragging, showOverlay, restartArmed;
    string[] dialogPages;
    int dialogIndex;
    Action dialogNext, dialogClose;
    string activeQuest = "Masuki museum";

    void BuildUI()
    {
        if (!EventSystem.current) new GameObject("Museum EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
        canvas = new GameObject("Museum UI",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster)).GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600,900);
        scaler.matchWidthOrHeight = .5f;
        if (!uiFont) uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        ResolveMuseumFonts();
        var root = (RectTransform)canvas.transform;
        toast = Box(root,"Pencapaian",new Vector2(.5f,.915f),new Vector2(760,54),Vector2.zero,PanelColor,false,true);
        toastText = Label(toast,"",18,Gold,TextAnchor.MiddleCenter,false);
        toast.gameObject.SetActive(false);
        roomCard = Box(root,"Ruang",new Vector2(.5f,.80f),new Vector2(760,126),Vector2.zero,PanelColor,false,true);
        roomText = Label(roomCard,"",16,Paper,TextAnchor.MiddleCenter,false);
        roomText.lineSpacing = 1.24f;
        roomText.rectTransform.offsetMin = new Vector2(24,10);
        roomText.rectTransform.offsetMax = new Vector2(-24,-10);
        roomCard.gameObject.SetActive(false);
        prompt = Box(root,"Interaksi",new Vector2(.5f,.095f),new Vector2(620,46),Vector2.zero,PanelColor,false,true);
        promptText = Label(prompt,"",17,Paper,TextAnchor.MiddleCenter,false);
        prompt.gameObject.SetActive(false);
        overlay = Box(root,"Performa",new Vector2(0,1),new Vector2(370,42),new Vector2(195,-32),PanelColor,false,true);
        overlayText = Label(overlay,"",14,MutedPaper,TextAnchor.MiddleCenter,false);
        overlay.gameObject.SetActive(false);
        menuHint = Box(root,"PetunjukMenu",new Vector2(0,1),new Vector2(156,36),new Vector2(96,-30),PanelColor,false,true);
        Label(menuHint,"<color=#E8C97A><b>Esc</b></color>  Menu",15,Paper,TextAnchor.MiddleCenter,false);
        BuildCrosshair(root);
    }

    void ResolveMuseumFonts()
    {
        try
        {
            var installed = Font.GetOSInstalledFontNames();
            if (installed != null && installed.Length > 0)
            {
                string[] serifPref = { "Georgia", "Palatino", "Cambria", "Times New Roman" };
                string[] sansPref = { "Inter", "Avenir Next", "Segoe UI", "Helvetica Neue", "Arial" };
                var serifAvail = serifPref.Where(f => Array.IndexOf(installed, f) >= 0).ToArray();
                var sansAvail = sansPref.Where(f => Array.IndexOf(installed, f) >= 0).ToArray();
                if (serifAvail.Length > 0) titleFont = Font.CreateDynamicFontFromOSFont(serifAvail, 24);
                if (sansAvail.Length > 0) bodyFont = Font.CreateDynamicFontFromOSFont(sansAvail, 18);
            }
        }
        catch { }
        if (!titleFont) titleFont = uiFont;
        if (!bodyFont) bodyFont = uiFont;
    }

    void BuildCrosshair(RectTransform root)
    {
        crosshairRoot = Rect(root,"Crosshair",new Vector2(.5f,.5f),new Vector2(36,36),Vector2.zero);
        var dotSprite = CircleSprite(32,0f,.84f);
        var ringSprite = CircleSprite(64,.75f,.94f);

        var shadowRect = Rect(crosshairRoot,"Shadow",new Vector2(.5f,.5f),new Vector2(12,12),Vector2.zero);
        crosshairShadow = shadowRect.gameObject.AddComponent<Image>();
        crosshairShadow.sprite = dotSprite;
        crosshairShadow.color = new Color(0f,0f,0f,.52f);
        crosshairShadow.raycastTarget = false;

        var dotRect = Rect(crosshairRoot,"Dot",new Vector2(.5f,.5f),new Vector2(7,7),Vector2.zero);
        crosshairDot = dotRect.gameObject.AddComponent<Image>();
        crosshairDot.sprite = dotSprite;
        crosshairDot.color = new Color(.96f,.95f,.92f,.9f);
        crosshairDot.raycastTarget = false;

        var ringRect = Rect(crosshairRoot,"Ring",new Vector2(.5f,.5f),new Vector2(26,26),Vector2.zero);
        crosshairRing = ringRect.gameObject.AddComponent<Image>();
        crosshairRing.sprite = ringSprite;
        crosshairRing.color = new Color(Gold.r,Gold.g,Gold.b,0f);
        crosshairRing.raycastTarget = false;
    }

    static Sprite CircleSprite(int size,float innerRadius,float outerRadius)
    {
        var tex = new Texture2D(size,size,TextureFormat.RGBA32,false);
        tex.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color[size*size];
        float feather = 2.2f/size;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = (x+.5f)/size*2f-1f;
            float dy = (y+.5f)/size*2f-1f;
            float r = Mathf.Sqrt(dx*dx+dy*dy);
            float outer = 1f-Mathf.SmoothStep(outerRadius-feather,outerRadius+feather,r);
            float inner = innerRadius > 0f ? Mathf.SmoothStep(innerRadius-feather,innerRadius+feather,r) : 1f;
            pixels[y*size+x] = new Color(1f,1f,1f,outer*inner);
        }
        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex,new Rect(0,0,size,size),new Vector2(.5f,.5f),size);
    }

    void UpdateCrosshairVisibility()
    {
        if (!crosshairRoot) return;
        bool visible = mode == Mode.Walk && Cursor.lockState == CursorLockMode.Locked;
        if (crosshairRoot.gameObject.activeSelf != visible)
            crosshairRoot.gameObject.SetActive(visible);
        if (!visible) crosshairFocus = 0f;
    }

    void UpdateCrosshair(bool interactive,float dt)
    {
        UpdateCrosshairVisibility();
        if (!crosshairRoot || !crosshairRoot.gameObject.activeSelf) return;
        float target = interactive ? 1f : 0f;
        crosshairFocus = dt > 0f ? Mathf.Lerp(crosshairFocus,target,Mathf.Min(1f,dt*12f)) : target;

        float dotScale = Mathf.Lerp(1f,1.28f,crosshairFocus);
        crosshairDot.rectTransform.localScale = Vector3.one*dotScale;
        crosshairShadow.rectTransform.localScale = Vector3.one*dotScale;
        var dotColor = Color.Lerp(Paper,Gold,crosshairFocus);
        dotColor.a = Mathf.Lerp(.78f,.98f,crosshairFocus);
        crosshairDot.color = dotColor;

        crosshairRing.rectTransform.localScale = Vector3.one*Mathf.Lerp(.76f,1f,crosshairFocus);
        crosshairRing.color = new Color(Gold.r,Gold.g,Gold.b,crosshairFocus*.8f);
    }

    RectTransform Rect(Transform parent,string objectName,Vector2 anchor,Vector2 size,Vector2 offset)
    {
        var rect = new GameObject(objectName,typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent,false);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.sizeDelta = size;
        rect.anchoredPosition = offset;
        return rect;
    }

    RectTransform Box(Transform parent,string objectName,Vector2 anchor,Vector2 size,Vector2 offset,Color color,bool blocks = true,bool bordered = false)
    {
        var rect = Rect(parent,objectName,anchor,size,offset);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = blocks;
        if (bordered)
        {
            var outline = rect.gameObject.AddComponent<Outline>();
            outline.effectColor = GoldBorder;
            outline.effectDistance = new Vector2(1.2f,-1.2f);
        }
        return rect;
    }

    Text Label(RectTransform parent,string text,int size,Color color,TextAnchor alignment = TextAnchor.UpperLeft,bool useTitleFont = false)
    {
        var rect = Rect(parent,"Teks",new Vector2(.5f,.5f),Vector2.zero,Vector2.zero);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(16,6);
        rect.offsetMax = new Vector2(-16,-6);
        var label = rect.gameObject.AddComponent<Text>();
        label.font = useTitleFont ? (titleFont ? titleFont : uiFont) : (bodyFont ? bodyFont : uiFont);
        label.fontSize = size;
        label.color = color;
        label.text = text;
        label.alignment = alignment;
        label.supportRichText = true;
        label.lineSpacing = 1.22f;
        label.raycastTarget = false;
        return label;
    }

    Text Line(string text,float y,float height,int size,Color color,bool useTitleFont = false)
    {
        return Label(Rect(modal,"Baris",new Vector2(.5f,1),new Vector2(modal.sizeDelta.x-32,height),new Vector2(0,-y-height/2)),text,size,color,TextAnchor.UpperLeft,useTitleFont);
    }

    Button MakeButton(string title,Vector2 offset,float width,Action callback,Transform parent = null)
    {
        var rect = Box(parent?parent:modal,title,new Vector2(.5f,0),new Vector2(width,43),offset,ButtonNormal,true,true);
        var button = rect.gameObject.AddComponent<Button>();
        var cb = button.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.28f,1.24f,1.15f,1f);
        cb.pressedColor = new Color(.82f,.82f,.82f,1f);
        cb.selectedColor = cb.highlightedColor;
        cb.disabledColor = new Color(.55f,.55f,.55f,.55f);
        button.colors = cb;
        button.onClick.AddListener(() => { if (callback != null) callback(); });
        Label(rect,title,16,Paper,TextAnchor.MiddleCenter);
        return button;
    }

    void Prompt(string message)
    {
        promptText.text = message;
        prompt.gameObject.SetActive(message.Length > 0);
    }

    void Notice(string message,float seconds)
    {
        toastText.text = message;
        toastUntil = Time.unscaledTime+seconds;
        toast.gameObject.SetActive(true);
    }

    void RoomBanner(MuseumData.RoomInfo room)
    {
        roomText.text = $"<size=23><color=#E8C97A><b>{room.title}</b></color></size>   <size=14><color=#BFA97A>{room.subtitle}</color></size>\n<size=15>{room.description}</size>";
        roomUntil = Time.unscaledTime+5.8f;
        roomCard.gameObject.SetActive(true);
    }

    void ClearPanel()
    {
        if (modal) { modal.gameObject.SetActive(false); Destroy(modal.gameObject); }
        modal = null;
    }

    void Panel(string title,float width,float height,bool side = false)
    {
        ClearPanel();
        modal = Box(canvas.transform,title,side?new Vector2(.80f,.5f):new Vector2(.5f,.5f),
            new Vector2(width,height),Vector2.zero,PanelColor,true,true);
        var titleLabel = Line(title,14,44,24,Gold,true);
        titleLabel.alignment = TextAnchor.MiddleLeft;
        Box(modal,"GarisJudul",new Vector2(.5f,1),new Vector2(width-48,1.5f),new Vector2(0,-62),GoldBorder,false);
    }

    void CheckQuest()
    {
        string next = rooms.Count == 0 ? "Masuki museum" :
            rooms.Count < 8 ? "Jelajahi semua ruang" : inspected.Count < 17 ? "Periksa koleksi" :
            scores.Count < 3 ? "Ikuti kuis tebak asal koleksi" : paintings.Count < 18 ? "Temukan semua lukisan" : "";
        if (next == activeQuest) return;
        activeQuest = next;
        if (next.Length > 0) Notice("Quest baru: " + next,4);
    }

    void ShowWelcomeTutorial()
    {
        OpenDialog(Guide,
            new[] { ("Mulai Menjelajah", (Action)CloseDialog) },
            onClose: () =>
            {
                StartMusic();
                Notice("Quest: Masuki museum", 4);
            });
    }

    void Talk()
    {
        if (!ticket)
            OpenDialog(Guide.Concat(new[] {"Tiket masuknya Rp10.000 per orang. Mau beli sekarang?"}).ToArray(),
                new[] { ("Beli tiket", (Action)Buy), ("Nanti dulu", (Action)CloseDialog) });
        else
            OpenDialog(new[] {"Tiketmu sudah ada. Silakan masuk lewat pintu di bawah papan Pintu Masuk, ya. Selamat menikmati!"},
                new[] { ("Tutup", (Action)CloseDialog), ("Ulangi panduan", (Action)(() => OpenDialog(Guide))) });
    }

    void OpenDialog(string[] pages,(string label,Action action)[] choices = null,Action onClose = null)
    {
        ShowMode(Mode.Dialog);
        dialogPages = pages;
        dialogIndex = 0;
        dialogClose = onClose;
        dialogActions.Clear();
        if (choices != null) dialogActions.AddRange(choices.Select(choice => choice.action));
        dialogNext = () => RenderDialog(choices);
        dialogNext();
    }

    void RenderDialog((string label,Action action)[] choices)
    {
        Panel($"Panduan Kunjungan  ({dialogIndex + 1}/{dialogPages.Length})",740,276);
        var body = Line(dialogPages[dialogIndex],72,126,18,Paper);
        body.lineSpacing = 1.3f;
        if (dialogIndex == dialogPages.Length-1 && choices != null)
        {
            if (choices.Length == 1)
                MakeButton(choices[0].label,new Vector2(0,40),220,choices[0].action);
            else
                for (int index = 0; index < choices.Length; index++)
                    MakeButton(choices[index].label,new Vector2(index == 0 ? -103 : 103,40),188,choices[index].action);
        }
        else if (dialogIndex < dialogPages.Length-1)
        {
            MakeButton("Lewati",new Vector2(-103,40),175,CloseDialog);
            MakeButton("Lanjut",new Vector2(103,40),175,AdvanceDialog);
        }
        else MakeButton("Tutup",new Vector2(0,40),175,AdvanceDialog);
        PlaySound("blip",.5f);
    }

    void AdvanceDialog()
    {
        if (dialogIndex < dialogPages.Length-1) { dialogIndex++; dialogNext(); }
        else if (dialogActions.Count > 0) dialogActions[0]();
        else CloseDialog();
    }

    void CloseDialog()
    {
        var onClose = dialogClose;
        dialogClose = null;
        ReturnToWalk();
        onClose?.Invoke();
    }

    void Buy()
    {
        PlaySound("coin",.7f);
        doorOpen = true;
        StartMusic();
        OpenDialog(new[] {"Terima kasih! Ini tiketnya. Pintunya sudah saya bukakan. Selamat menjelajah, semoga betah!"},
            onClose: () => { ticket = true; CheckQuest(); });
    }

    void ReturnToWalk()
    {
        ClearPanel();
        ShowMode(Mode.Walk);
    }

    void ShowInspection()
    {
        quizOpen = false;
        Panel(item.nama,560,670,true);
        var meta = new System.Collections.Generic.List<string>();
        if (!string.IsNullOrWhiteSpace(item.asal)) meta.Add($"<color=#C6B180>Asal</color>  {item.asal}");
        if (!string.IsNullOrWhiteSpace(item.periode) && item.periode != "—") meta.Add($"<color=#C6B180>Periode</color>  {item.periode}");
        if (!string.IsNullOrWhiteSpace(item.bahan)) meta.Add($"<color=#C6B180>Bahan</color>  {item.bahan}");
        if (!string.IsNullOrWhiteSpace(item.seniman)) meta.Add($"<color=#C6B180>Seniman</color>  {item.seniman}");
        var contents = (meta.Count > 0 ? string.Join("\n", meta) + "\n\n" : "") + item.deskripsi;
        if (item.sumber?.Length > 0) contents += "\n\n<size=13><color=#9E9688>Sumber\n" + string.Join("\n",item.sumber) + "</color></size>";
        ScrollText(contents,74,458);
        inspectionProgress = Line(item.sekunder ? "Koleksi pendukung" :
            inspected.Contains(item.id) ? "Koleksi tercatat" : "Mengamati · 0%",542,38,16,Gold);
        MakeButton("Kembali · Esc",new Vector2(0,38),220,ExitInspect);
        roomCard.gameObject.SetActive(false);
    }

    void ScrollText(string contents,float top,float height)
    {
        var scroll = Box(modal,"Informasi",new Vector2(.5f,1),new Vector2(modal.sizeDelta.x-40,height),
            new Vector2(0,-top-height/2),CardSurface,true,false);
        scroll.gameObject.AddComponent<RectMask2D>();
        var bounds = Rect(scroll,"Isi",new Vector2(.5f,1),new Vector2(scroll.sizeDelta.x, height),Vector2.zero);
        bounds.pivot = new Vector2(.5f,1);
        var info = Label(bounds,contents,16,Paper);
        info.lineSpacing = 1.32f;
        info.rectTransform.offsetMin = new Vector2(18,14);
        info.rectTransform.offsetMax = new Vector2(-18,-14);
        Canvas.ForceUpdateCanvases();
        bounds.sizeDelta = new Vector2(scroll.sizeDelta.x,Mathf.Max(height,info.preferredHeight+40));
        var component = scroll.gameObject.AddComponent<ScrollRect>();
        component.viewport = scroll;
        component.content = bounds;
        component.horizontal = false;
        component.movementType = ScrollRect.MovementType.Clamped;
        component.scrollSensitivity = 28;
    }

    void ShowQuiz()
    {
        quizOpen = true;
        quizAnswered = false;
        mapZoom = 1;
        mapCenter = new Vector2(.5f,.5f);
        mapGuess = null;
        mapDragging = false;
        Panel("Tebak asal · " + item.nama,565,590,true);
        Line("Letakkan pin di peta. Seret untuk menggeser dan gunakan roda mouse untuk memperbesar.",67,78,18,Paper);
        mapArea = Rect(modal,"Peta",new Vector2(.5f,1),new Vector2(520,213),new Vector2(0,-256));
        mapImage = mapArea.gameObject.AddComponent<RawImage>();
        mapImage.texture = quizMap;
        mapArea.gameObject.AddComponent<RectMask2D>();
        mapLabels = data.mapLabels.Select(source =>
        {
            var area = Rect(mapArea,source.name,new Vector2(.5f,.5f),new Vector2(165,24),Vector2.zero);
            var label = Label(area,source.name+(source.city?"\n•":""),source.minZoom==1?13:11,
                source.minZoom==1?Gold:Paper,TextAnchor.MiddleCenter);
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
            label.gameObject.AddComponent<Outline>().effectColor = new Color32(20,24,32,220);
            return area;
        }).ToArray();
        guessPin = MapPin("Tebakan",new Color32(224,90,79,255));
        truthPin = MapPin("Asal",Gold);
        pinLine = Box(mapArea,"Jarak",new Vector2(.5f,.5f),new Vector2(0,2),Vector2.zero,Paper,false);
        pinLine.SetAsFirstSibling();
        quizStatus = Line("",387,82,18,Paper);
        answerButton = MakeButton("Kunci tebakan",new Vector2(111,39),206,AnswerQuiz);
        answerLabel = answerButton.GetComponentInChildren<Text>();
        MakeButton("Batal · Esc",new Vector2(-111,39),206,ExitInspect);
        DrawMap();
        roomCard.gameObject.SetActive(false);
    }

    RectTransform MapPin(string title,Color color)
    {
        var pin = Rect(mapArea,title,new Vector2(.5f,.5f),new Vector2(31,31),Vector2.zero);
        var label = Label(pin,"●",20,color,TextAnchor.MiddleCenter);
        label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
        return pin;
    }

    void UpdateMap()
    {
        var mouse = Mouse.current;
        if (mouse == null || !mapArea) return;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(mapArea,pointer,null,out var point);
        var size = mapArea.rect.size;
        var normalized = new Vector2(point.x/size.x+.5f,point.y/size.y+.5f);
        bool inside = mapArea.rect.Contains(point);
        if (inside && mouse.leftButton.wasPressedThisFrame)
        {
            mapDragging = true;
            mapPress = pointer;
            mapDragStart = mapCenter;
        }
        if (mapDragging && mouse.leftButton.isPressed)
        {
            var delta = (pointer-mapPress)/canvas.scaleFactor;
            mapCenter = mapDragStart - new Vector2(delta.x/size.x,delta.y/size.y)/mapZoom;
            DrawMap();
        }
        if (mapDragging && mouse.leftButton.wasReleasedThisFrame)
        {
            mapDragging = false;
            if (!quizAnswered && inside && Vector2.Distance(pointer,mapPress) < 5)
                mapGuess = MapCoordinate(normalized);
            DrawMap();
        }
        var wheel = mouse.scroll.ReadValue().y;
        if (inside && wheel != 0)
        {
            var anchor = MapCoordinate(normalized);
            mapZoom = Mathf.Clamp(mapZoom*Mathf.Exp(wheel*.0015f),1,8);
            mapCenter = anchor - (normalized-Vector2.one*.5f)/mapZoom;
            DrawMap();
        }
    }

    Vector2 MapCoordinate(Vector2 normalized) => mapCenter+(normalized-Vector2.one*.5f)/mapZoom;
    void DrawMap()
    {
        float half = .5f/mapZoom;
        mapCenter.x = Mathf.Clamp(mapCenter.x,half,1-half);
        mapCenter.y = Mathf.Clamp(mapCenter.y,half,1-half);
        mapImage.uvRect = new Rect(mapCenter.x-half,mapCenter.y-half,2*half,2*half);
        for (var index=0; index<mapLabels.Length; index++)
        {
            var label = data.mapLabels[index];
            var point = new Vector2((label.longitude-93)/50,(label.latitude+12.5f)/20.5f);
            mapLabels[index].gameObject.SetActive(mapZoom>=label.minZoom);
            mapLabels[index].anchoredPosition = Vector2.Scale((point-mapCenter)*mapZoom,mapArea.rect.size) +
                (label.city?Vector2.up*6:Vector2.zero);
        }
        Vector2? truth = quizAnswered ? new Vector2((item.koordinat[1]-93)/50,(item.koordinat[0]+12.5f)/20.5f) : null;
        SetPin(guessPin,mapGuess);
        SetPin(truthPin,truth);
        pinLine.gameObject.SetActive(truth.HasValue && mapGuess.HasValue);
        if (pinLine.gameObject.activeSelf)
        {
            var delta = truthPin.anchoredPosition-guessPin.anchoredPosition;
            pinLine.anchoredPosition = (truthPin.anchoredPosition+guessPin.anchoredPosition)/2;
            pinLine.sizeDelta = new Vector2(delta.magnitude,2);
            pinLine.localRotation = Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
        }
        answerButton.interactable = mapGuess.HasValue;
    }

    void SetPin(RectTransform pin,Vector2? coordinate)
    {
        pin.gameObject.SetActive(coordinate.HasValue);
        if (coordinate.HasValue)
            pin.anchoredPosition = Vector2.Scale((coordinate.Value-mapCenter)*mapZoom,mapArea.rect.size);
    }

    void AnswerQuiz()
    {
        if (!mapGuess.HasValue) return;
        var guess = mapGuess.Value;
        var score = Score(guess.y*20.5f-12.5f,guess.x*50+93,item.koordinat,out var km);
        if (!quizAnswered)
        {
            quizAnswered = true;
            quizStatus.text = $"Jarak tebakan {km:N0} km · Skor {score:N0} / 5.000";
            answerLabel.text = "Lihat koleksi";
            PlaySound("quiz-answer",.7f);
            DrawMap();
            return;
        }
        scores.TryAdd(item.id,score);
        ShowInspection();
        Notice("Kuis dijawab · " + item.nama + " · " + score.ToString("N0"),4);
        CheckQuest();
    }

    Slider MakeSlider(string objectName,float bottomY,float width,float min,float max,float value,Action<float> onChanged)
    {
        var track = Box(modal,objectName,new Vector2(.5f,0),new Vector2(width,10),new Vector2(0,bottomY),new Color32(79,75,69,255));
        var fillArea = Rect(track,"IsiArea",new Vector2(.5f,.5f),Vector2.zero,Vector2.zero);
        fillArea.anchorMin = Vector2.zero;
        fillArea.anchorMax = Vector2.one;
        var fill = Box(fillArea,"Isi",new Vector2(0,.5f),Vector2.zero,Vector2.zero,new Color32(186,156,88,255),false);
        var handle = Box(track,"Penggeser",new Vector2(.5f,.5f),new Vector2(22,26),Vector2.zero,Gold);
        var slider = track.gameObject.AddComponent<Slider>();
        slider.fillRect = fill;
        slider.handleRect = handle;
        slider.targetGraphic = handle.GetComponent<Image>();
        slider.minValue = min;
        slider.maxValue = max;
        slider.value = value;
        slider.onValueChanged.AddListener(v => onChanged?.Invoke(v));
        return slider;
    }

    void ShowPause()
    {
        ShowMode(Mode.Pause);
        restartArmed = false;
        Panel("Museum dijeda",860,820);
        var status = $"<color=#E8C97A><b>Progres Kunjungan</b></color>\n{(rooms.Count>0?"✓":"○")} Masuki museum     " +
            $"Ruang {rooms.Count}/8     Koleksi {inspected.Count}/17     Kuis {scores.Count}/3     Lukisan {paintings.Count}/18\n" +
            string.Join("   ·   ",data.rooms.Select(room => (rooms.Contains(room.info.id)?"<color=#E8C97A>✓</color> ":"○ ")+room.info.title)) +
            "\n\n<color=#E8C97A><b>Kontrol</b></color>\nWASD / Panah  Jalan    ·    Shift  Lari    ·    Spasi  Lompat    ·    V  Kamera\n" +
            "Gerak mouse  Menoleh    ·    E / Klik kiri  Interaksi    ·    L  Sore/Malam    ·    Esc  Jeda\n" +
            "Inspeksi: seret untuk orbit, roda mouse untuk zoom";
        var statusLabel = Line(status,70,235,15,Paper);
        statusLabel.lineSpacing = 1.3f;

        Line("Audio · " + (musicSource.isPlaying ? data.tracks[musicIndex].judul : "Belum diputar"),310,36,17,Gold,true);
        Line(data.musicCredit,342,32,13,MutedPaper);
        var volumeLabel = Line($"Volume · {Mathf.RoundToInt(volume*100)}%",368,36,15,Paper);
        MakeSlider("Volume",400,585,0f,1f,volume,value =>
        {
            volume = value;
            volumeLabel.text = $"Volume · {Mathf.RoundToInt(value*100)}%";
            PlayerPrefs.SetFloat("Museum.Volume",value);
        });
        var musicToggle = MakeButton(musicMuted?"Musik: mati":"Musik: aktif",new Vector2(-139,346),220,null);
        musicToggle.onClick.AddListener(() =>
        {
            musicMuted = !musicMuted;
            musicToggle.GetComponentInChildren<Text>().text = musicMuted?"Musik: mati":"Musik: aktif";
            PlayerPrefs.SetInt("Museum.MusicMuted",musicMuted?1:0);
        });
        var effectToggle = MakeButton(sfxMuted?"Efek: mati":"Efek: aktif",new Vector2(139,346),220,null);
        effectToggle.onClick.AddListener(() =>
        {
            sfxMuted = !sfxMuted;
            effectToggle.GetComponentInChildren<Text>().text = sfxMuted?"Efek: mati":"Efek: aktif";
            PlayerPrefs.SetInt("Museum.SfxMuted",sfxMuted?1:0);
        });

        Line("Kontrol Kamera",510,38,17,Gold,true);
        var sensLabel = Line($"Sensitivitas mouse · {mouseSensitivity:0.00}×",544,36,15,Paper);
        MakeSlider("Sensitivitas",224,585,0.25f,2.5f,mouseSensitivity,value =>
        {
            mouseSensitivity = value;
            sensLabel.text = $"Sensitivitas mouse · {value:0.00}×";
            PlayerPrefs.SetFloat("Museum.MouseSensitivity",value);
        });
        var invertToggle = MakeButton(invertY?"Invert Y: aktif":"Invert Y: mati",new Vector2(-139,170),220,null);
        invertToggle.onClick.AddListener(() =>
        {
            invertY = !invertY;
            invertToggle.GetComponentInChildren<Text>().text = invertY?"Invert Y: aktif":"Invert Y: mati";
            PlayerPrefs.SetInt("Museum.InvertY",invertY?1:0);
        });
        var bobToggle = MakeButton(headBobEnabled?"Head bob: aktif":"Head bob: mati",new Vector2(139,170),220,null);
        bobToggle.onClick.AddListener(() =>
        {
            headBobEnabled = !headBobEnabled;
            bobToggle.GetComponentInChildren<Text>().text = headBobEnabled?"Head bob: aktif":"Head bob: mati";
            PlayerPrefs.SetInt("Museum.HeadBob",headBobEnabled?1:0);
        });

        var restart = MakeButton("Mulai ulang",new Vector2(-236,56),212,null);
        restart.onClick.AddListener(() =>
        {
            if (restartArmed) Restart();
            else { restartArmed = true; restart.GetComponentInChildren<Text>().text = "Ya, mulai ulang"; }
        });
        MakeButton("Putar briefing",new Vector2(0,56),212,() => { ClearPanel(); StartIntroCutscene(); });
        MakeButton("Lanjut",new Vector2(236,56),212,ReturnToWalk);
    }

    void Complete()
    {
        ShowMode(Mode.Complete);
        Panel("Kunjungan selesai",685,475);
        var elapsed = TimeSpan.FromSeconds(finished-started);
        Line($"Ruang dijelajahi        {rooms.Count}/8\nKoleksi diperiksa       {inspected.Count}/17\n" +
            $"Lama kunjungan          {(int)elapsed.TotalMinutes}m {elapsed.Seconds}s" +
            (scores.Count > 0 ? $"\nSkor kuis               {scores.Values.Sum():N0}/15.000" : ""),77,240,23,Paper);
        MakeButton("Mulai ulang",new Vector2(-137,63),230,Restart);
        MakeButton("Lanjut menjelajah",new Vector2(137,63),230,ReturnToWalk);
        PlaySound("completion",.8f);
        BurstPetals();
    }

    void OpenSecret()
    {
        ShowMode(Mode.Secret);
        Panel("Asal-usul museum",850,785);
        float ratio = (float)secretImage.width/secretImage.height;
        float width = Mathf.Min(765,615*ratio);
        var picture = Rect(modal,"Dokumen",new Vector2(.5f,.54f),new Vector2(width,width/ratio),Vector2.zero);
        var image = picture.gameObject.AddComponent<RawImage>();
        image.texture = secretImage;
        MakeButton("Tutup",new Vector2(0,42),230,ReturnToWalk);
        PlaySound("easter-egg",.8f);
        if (!secretSeen)
        {
            secretSeen = true;
            Notice("Pencari Asal-usul · Kamu menemukan alasan museum ini ada",4);
        }
    }

    void Restart()
    {
        PlayerPrefs.Save();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    void UpdateOverlay()
    {
        UpdateCrosshairVisibility();
        if (menuHint) menuHint.gameObject.SetActive(mode == Mode.Walk && !showOverlay);
        if (toast.gameObject.activeSelf && Time.unscaledTime >= toastUntil) toast.gameObject.SetActive(false);
        if (roomCard.gameObject.activeSelf && Time.unscaledTime >= roomUntil) roomCard.gameObject.SetActive(false);
        if (quizOpen) UpdateMap();
#if UNITY_EDITOR
        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.backquoteKey.wasPressedThisFrame)
        {
            showOverlay = !showOverlay;
            overlay.gameObject.SetActive(showOverlay);
            if (showOverlay) Notice("Mode uji Editor · F6 koleksi terakhir · F7 semua · F8 lukisan terakhir",4);
        }
        if (showOverlay)
        {
            overlayText.text = $"Performa · {1/Mathf.Max(.001f,Time.smoothDeltaTime):F0} FPS · {UnityEditor.UnityStats.drawCalls} draw";
            if (keyboard != null && keyboard.f6Key.wasPressedThisFrame) DebugProgress(1);
            if (keyboard != null && keyboard.f7Key.wasPressedThisFrame) DebugProgress(0);
            if (keyboard != null && keyboard.f8Key.wasPressedThisFrame) DebugProgress(2);
        }
#endif
    }

#if UNITY_EDITOR
    void DebugProgress(int mode)
    {
        doorOpen = ticket = true;
        StartMusic();
        if (mode != 2)
        {
            foreach (var room in data.rooms) rooms.Add(room.info.id);
            foreach (var exhibit in data.items.Where(entry=>!entry.sekunder && (mode != 1 || entry.id != "pinisi")))
                inspected.Add(exhibit.id);
        }
        if (mode != 1)
        {
            foreach (var exhibit in data.items.Where(entry=>entry.sekunder && (mode != 2 || entry.id != "lukisan-diponegoro")))
                paintings.Add(exhibit.id);
        }
        if (mode == 0)
            foreach (var exhibit in data.items.Where(entry=>entry.kuis)) scores.TryAdd(exhibit.id,5000);
        CheckQuest();
    }
#endif
}

