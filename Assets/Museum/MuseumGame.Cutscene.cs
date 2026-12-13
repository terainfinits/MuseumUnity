using UnityEngine;
using UnityEngine.UI;

public sealed partial class MuseumGame
{
    [Header("Intro Cutscene")]
    [Tooltip("Putar cutscene tur museum otomatis saat permainan dimulai")]
    public bool playIntroCutscene = true;

    readonly struct CutsceneShot
    {
        public readonly Vector3 startPos, endPos, startLook, endLook;
        public readonly float duration;
        public readonly string title, caption;

        public CutsceneShot(Vector3 startPos, Vector3 endPos, Vector3 startLook, Vector3 endLook, float duration, string title, string caption)
        {
            this.startPos = startPos;
            this.endPos = endPos;
            this.startLook = startLook;
            this.endLook = endLook;
            this.duration = duration;
            this.title = title;
            this.caption = caption;
        }
    }

    static readonly CutsceneShot[] IntroShots =
    {
        new CutsceneShot(
            new Vector3(-8.5f, 4.2f, -28.0f), new Vector3(2.5f, 2.5f, -16.5f),
            new Vector3(0.0f, 2.0f, -7.0f),   new Vector3(0.0f, 2.0f, -7.0f),
            6.0f,
            "Selamat Datang di Museum Interaktif 3D",
            "Pintu museum sudah terbuka lebar. Gunakan WASD untuk berjalan, tahan Shift berlari, Spasi melompat, dan gerakkan mouse untuk menoleh."
        ),
        new CutsceneShot(
            new Vector3(-4.2f, 2.3f, -5.8f),  new Vector3(3.8f, 2.1f, -5.2f),
            new Vector3(0.0f, 1.5f, -2.6f),   new Vector3(0.0f, 1.5f, -2.6f),
            6.0f,
            "Periksa Koleksi Budaya Nusantara",
            "Arahkan titik tengah layar ke koleksi bertanda berlian hingga bercahaya. Tekan E atau klik kiri, lalu amati 3 detik sampai koleksinya tercatat."
        ),
        new CutsceneShot(
            new Vector3(-11.8f, 2.1f, -2.2f), new Vector3(-13.8f, 2.0f, 4.2f),
            new Vector3(-16.8f, 1.1f, 2.2f),  new Vector3(-15.5f, 1.0f, 6.0f),
            6.0f,
            "Jelajahi 8 Ruang & Kuis Tebak Asal",
            "Temukan delapan ruangan bertema Nusantara. Beberapa koleksi memiliki kuis menebak daerah asalnya di peta Indonesia sambil mengamati bendanya."
        ),
        new CutsceneShot(
            new Vector3(4.6f, 2.8f, 2.2f),    new Vector3(0.8f, 2.3f, 10.2f),
            new Vector3(-3.8f, 0.7f, 6.2f),   new Vector3(-4.5f, 0.7f, 7.6f),
            6.0f,
            "Kamera, Suasana Sore / Malam & Interaksi",
            "Tekan V untuk mengganti kamera Orang Pertama/Ketiga, L untuk mengubah suasana Sore dan Malam, serta E di dekat lampu taman untuk sakelar lampu."
        ),
        new CutsceneShot(
            new Vector3(-6.0f, 3.3f, 14.2f),  new Vector3(5.5f, 2.8f, 15.0f),
            new Vector3(0.0f, 1.0f, 18.2f),   new Vector3(0.0f, 1.5f, 23.0f),
            6.0f,
            "Aula Utama, Ruang Pusaka & Menu (Esc)",
            "Temukan artefak unggulan di Aula dan Ruang Pusaka di bagian terdalam. Tekan Esc kapan saja untuk membuka menu progres, audio, dan kontrol."
        )
    };

    const float CutsceneFadeDuration = 0.55f;

    RectTransform cutsceneRoot, cutsceneProgressFill;
    Image cutsceneFade;
    Text cutsceneTitle, cutsceneBody, cutsceneCounter;
    int cutsceneIndex;
    float cutsceneTime;
    float cutscenePostFade = -1f;

    void StartIntroCutscene()
    {
        cutsceneIndex = 0;
        cutsceneTime = 0f;
        cutscenePostFade = -1f;
        ShowMode(Mode.Cutscene);
        StartMusic();
        BuildCutsceneUI();
        ApplyCutsceneShot(0, 0f);
    }

    void BuildCutsceneUI()
    {
        if (cutsceneRoot) Destroy(cutsceneRoot.gameObject);

        var root = (RectTransform)canvas.transform;
        cutsceneRoot = Rect(root, "CutsceneOverlay", new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
        cutsceneRoot.anchorMin = Vector2.zero;
        cutsceneRoot.anchorMax = Vector2.one;
        cutsceneRoot.offsetMin = Vector2.zero;
        cutsceneRoot.offsetMax = Vector2.zero;

        // Full-screen black fade layer behind bars/caption for smooth room transitions
        var fadeRect = Rect(cutsceneRoot, "CutsceneFade", new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
        fadeRect.anchorMin = Vector2.zero;
        fadeRect.anchorMax = Vector2.one;
        fadeRect.offsetMin = Vector2.zero;
        fadeRect.offsetMax = Vector2.zero;
        cutsceneFade = fadeRect.gameObject.AddComponent<Image>();
        cutsceneFade.color = new Color(0f, 0f, 0f, 1f);
        cutsceneFade.raycastTarget = false;

        // Top cinematic letterbox bar
        var topBar = Box(cutsceneRoot, "LetterboxAtas", new Vector2(.5f, 1f), new Vector2(0f, 56f), Vector2.zero, new Color32(10, 12, 18, 228), false, false);
        topBar.anchorMin = new Vector2(0f, 1f);
        topBar.anchorMax = new Vector2(1f, 1f);
        topBar.pivot = new Vector2(.5f, 1f);
        topBar.anchoredPosition = Vector2.zero;
        var topLabel = Label(topBar, "<color=#E8C97A>TUR PENGENALAN</color>   ·   Museum Interaktif 3D Nusantara", 14, MutedPaper, TextAnchor.MiddleLeft, false);
        topLabel.rectTransform.offsetMin = new Vector2(36f, 0f);
        cutsceneCounter = Label(topBar, $"1 / {IntroShots.Length}", 14, Gold, TextAnchor.MiddleRight, false);
        cutsceneCounter.rectTransform.offsetMax = new Vector2(-36f, 0f);

        // Bottom cinematic caption bar
        var botBar = Box(cutsceneRoot, "LetterboxBawah", new Vector2(.5f, 0f), new Vector2(0f, 156f), Vector2.zero, new Color32(12, 15, 22, 238), true, false);
        botBar.anchorMin = new Vector2(0f, 0f);
        botBar.anchorMax = new Vector2(1f, 0f);
        botBar.pivot = new Vector2(.5f, 0f);
        botBar.anchoredPosition = Vector2.zero;

        // Gold accent divider at top edge of bottom bar
        var divider = Box(botBar, "GarisEmas", new Vector2(.5f, 1f), new Vector2(0f, 1.5f), Vector2.zero, GoldBorder, false, false);
        divider.anchorMin = new Vector2(0f, 1f);
        divider.anchorMax = new Vector2(1f, 1f);
        divider.pivot = new Vector2(.5f, 1f);

        // Auto progress bar right below divider
        var progressTrack = Box(botBar, "ProgresLatar", new Vector2(.5f, 1f), new Vector2(0f, 3f), new Vector2(0f, -1.5f), new Color32(45, 50, 62, 180), false, false);
        progressTrack.anchorMin = new Vector2(0f, 1f);
        progressTrack.anchorMax = new Vector2(1f, 1f);
        progressTrack.pivot = new Vector2(.5f, 1f);
        cutsceneProgressFill = Box(progressTrack, "ProgresIsi", new Vector2(0f, .5f), Vector2.zero, Vector2.zero, Gold, false, false);
        cutsceneProgressFill.anchorMin = Vector2.zero;
        cutsceneProgressFill.anchorMax = new Vector2(0f, 1f);
        cutsceneProgressFill.offsetMin = Vector2.zero;
        cutsceneProgressFill.offsetMax = Vector2.zero;

        // Title & tutorial text block (left/center, leaving room for Skip button on right)
        var textBox = Rect(botBar, "Narasi", new Vector2(0f, .5f), Vector2.zero, Vector2.zero);
        textBox.anchorMin = new Vector2(0f, 0f);
        textBox.anchorMax = new Vector2(1f, 1f);
        textBox.offsetMin = new Vector2(44f, 16f);
        textBox.offsetMax = new Vector2(-240f, -16f);

        var titleRect = Rect(textBox, "JudulAdegan", new Vector2(.5f, 1f), new Vector2(0f, 38f), Vector2.zero);
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.pivot = new Vector2(.5f, 1f);
        cutsceneTitle = Label(titleRect, "", 23, Gold, TextAnchor.MiddleLeft, true);
        cutsceneTitle.rectTransform.offsetMin = Vector2.zero;
        cutsceneTitle.rectTransform.offsetMax = Vector2.zero;

        var bodyRect = Rect(textBox, "IsiTutorial", new Vector2(.5f, 0f), Vector2.zero, Vector2.zero);
        bodyRect.anchorMin = new Vector2(0f, 0f);
        bodyRect.anchorMax = new Vector2(1f, 1f);
        bodyRect.offsetMin = new Vector2(0f, 0f);
        bodyRect.offsetMax = new Vector2(0f, -42f);
        cutsceneBody = Label(bodyRect, "", 17, Paper, TextAnchor.UpperLeft, false);
        cutsceneBody.lineSpacing = 1.28f;
        cutsceneBody.rectTransform.offsetMin = Vector2.zero;
        cutsceneBody.rectTransform.offsetMax = Vector2.zero;

        // Skip button pinned on bottom-right
        var skipBtn = MakeButton("Lewati · Esc", Vector2.zero, 174f, SkipIntroCutscene, botBar);
        var skipRect = skipBtn.GetComponent<RectTransform>();
        skipRect.anchorMin = skipRect.anchorMax = new Vector2(1f, 0.5f);
        skipRect.pivot = new Vector2(0.5f, 0.5f);
        skipRect.anchoredPosition = new Vector2(-124f, 0f);
    }

    void ApplyCutsceneShot(int index, float timeInShot)
    {
        var shot = IntroShots[index];
        float u = Mathf.Clamp01(timeInShot / Mathf.Max(0.01f, shot.duration));
        float ease = Mathf.Lerp(u, Mathf.SmoothStep(0f, 1f, u), 0.4f);

        Vector3 pos = Vector3.Lerp(shot.startPos, shot.endPos, ease);
        Vector3 look = Vector3.Lerp(shot.startLook, shot.endLook, ease);
        transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos, Vector3.up));

        if (cutsceneTitle) cutsceneTitle.text = shot.title;
        if (cutsceneBody) cutsceneBody.text = shot.caption;
        if (cutsceneCounter) cutsceneCounter.text = $"{index + 1} / {IntroShots.Length}";

        if (cutsceneProgressFill)
        {
            float overall = (index + u) / IntroShots.Length;
            cutsceneProgressFill.anchorMax = new Vector2(Mathf.Clamp01(overall), 1f);
        }

        if (cutsceneFade)
        {
            float fadeIn = 1f - Mathf.Clamp01(timeInShot / CutsceneFadeDuration);
            float fadeOut = Mathf.Clamp01((timeInShot - (shot.duration - CutsceneFadeDuration)) / CutsceneFadeDuration);
            float alpha = Mathf.Max(fadeIn, fadeOut);
            cutsceneFade.color = new Color(0f, 0f, 0f, alpha);
        }
    }

    void UpdateCutscene(float dt)
    {
        cutsceneTime += dt;
        var shot = IntroShots[cutsceneIndex];
        if (cutsceneTime >= shot.duration)
        {
            cutsceneIndex++;
            cutsceneTime = 0f;
            if (cutsceneIndex >= IntroShots.Length)
            {
                EndIntroCutscene();
                return;
            }
        }
        ApplyCutsceneShot(cutsceneIndex, cutsceneTime);
    }

    void SkipIntroCutscene()
    {
        if (mode != Mode.Cutscene) return;
        EndIntroCutscene();
    }

    void EndIntroCutscene()
    {
        if (cutsceneRoot)
        {
            // Keep only the full-screen fade image briefly so transition back to spawn is smooth
            var fade = cutsceneFade;
            if (fade)
            {
                fade.transform.SetParent(canvas.transform, false);
                fade.transform.SetAsLastSibling();
                fade.color = new Color(0f, 0f, 0f, 1f);
                cutscenePostFade = 0f;
            }
            Destroy(cutsceneRoot.gameObject);
            cutsceneRoot = null;
        }
        cutsceneTitle = cutsceneBody = cutsceneCounter = null;
        cutsceneProgressFill = null;

        ApplyWalkCamera(0f);
        ShowMode(Mode.Walk);
        Notice("Quest: Masuki museum", 4f);
    }

    void UpdatePostCutsceneFade(float dt)
    {
        if (cutscenePostFade < 0f || !cutsceneFade) return;
        cutscenePostFade += dt;
        float a = 1f - Mathf.Clamp01(cutscenePostFade / 0.45f);
        cutsceneFade.color = new Color(0f, 0f, 0f, a);
        if (a <= 0.001f)
        {
            Destroy(cutsceneFade.gameObject);
            cutsceneFade = null;
            cutscenePostFade = -1f;
        }
    }
}
