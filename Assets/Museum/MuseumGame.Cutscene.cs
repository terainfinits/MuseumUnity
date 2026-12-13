using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed partial class MuseumGame
{
    [Header("Intro Cutscene (Agen Rahasia & Voiceover)")]
    [Tooltip("Putar cutscene briefing agen otomatis saat permainan dimulai")]
    public bool playIntroCutscene = true;
    [Tooltip("Isi hingga 5 file audio voiceover Bos Agen (1 per adegan). Durasi adegan otomatis mengikuti panjang audio.")]
    public AudioClip[] cutsceneVoiceovers = new AudioClip[5];
    [Tooltip("Volume voiceover relatif terhadap Master Volume")]
    [Range(0f, 1.5f)] public float voiceoverVolume = 1.05f;
    [Tooltip("Jeda singkat (detik) setelah voiceover selesai sebelum pindah ke adegan berikutnya")]
    [Range(0.1f, 2f)] public float voiceoverTailPause = 0.65f;

    readonly struct CutsceneShot
    {
        public readonly Vector3 startPos, endPos, startLook, endLook;
        public readonly float defaultDuration;
        public readonly float startFov, endFov;
        public readonly bool showAvatar, triggerNightPreview;
        public readonly string tag, title, caption;

        public CutsceneShot(
            Vector3 startPos, Vector3 endPos,
            Vector3 startLook, Vector3 endLook,
            float defaultDuration, float startFov, float endFov,
            bool showAvatar, bool triggerNightPreview,
            string tag, string title, string caption)
        {
            this.startPos = startPos;
            this.endPos = endPos;
            this.startLook = startLook;
            this.endLook = endLook;
            this.defaultDuration = defaultDuration;
            this.startFov = startFov;
            this.endFov = endFov;
            this.showAvatar = showAvatar;
            this.triggerNightPreview = triggerNightPreview;
            this.tag = tag;
            this.title = title;
            this.caption = caption;
        }
    }

    // 5 adegan briefing agen rahasia — tiap slot sinkron 1:1 dengan cutsceneVoiceovers[0..4]
    static readonly CutsceneShot[] IntroShots =
    {
        // Shot 1: Halaman depan + siluet karakter Agen menghadap gerbang museum
        new CutsceneShot(
            new Vector3(-2.5f, 1.68f, -22.9f), new Vector3(2.3f, 2.35f, -15.8f),
            new Vector3(0.0f, 1.28f, -19.8f),  new Vector3(0.0f, 2.15f, -7.1f),
            6.5f, 52f, 56f, true, false,
            "BOS AGEN  ·  SALURAN TERENKRIPSI  ·  01",
            "Operasi Kurator · Tiga Artefak Palsu",
            "Agen, intelijen mendeteksi sindikat telah menyusupkan tiga artefak palsu ke Museum Nusantara. Menyamarlah sebagai pengunjung dan temukan bukti ketiganya."
        ),
        // Shot 2: Ruang Pusaka (remang) — sorot Keris & Mandau untuk metode pemeriksaan
        new CutsceneShot(
            new Vector3(-2.45f, 1.78f, 25.35f), new Vector3(1.75f, 1.72f, 25.55f),
            new Vector3(0.00f, 1.12f, 28.40f),  new Vector3(2.35f, 1.12f, 28.48f),
            7.5f, 54f, 50f, false, false,
            "BOS AGEN  ·  PROSEDUR FORENSIK  ·  02",
            "Tiga Cara Mengenali Kepalsuan",
            "Dekati koleksi lalu tekan E untuk memeriksa. Nyalakan Pemindai UV (F) untuk cek bahan sintetis, putar objek 360° untuk mencari keanehan fisik, dan baca keterangannya dengan jeli."
        ),
        // Shot 3: Ruang Wastra — sorot Ulos & Songket untuk Berkas Petunjuk & Pelaporan
        new CutsceneShot(
            new Vector3(-12.2f, 2.02f, -1.6f),  new Vector3(-13.6f, 1.92f, 3.6f),
            new Vector3(-18.2f, 1.05f, 2.0f),   new Vector3(-15.1f, 0.88f, 6.6f),
            7.0f, 55f, 52f, false, false,
            "BOS AGEN  ·  BERKAS INTELIJEN  ·  03",
            "Panduan Kandidat & Pelaporan",
            "Buka Berkas Misi (Tab) kapan saja untuk membaca petunjuk kandidat dari markas. Tandai artefak yang kamu curigai palsu beserta alasannya, lalu kirim laporan saat sudah yakin."
        ),
        // Shot 4: Lobi — sorot langsung CCTV_Lobi_NE di dinding atas lalu sapu ke ruangan
        new CutsceneShot(
            new Vector3(3.35f, 3.35f, -3.55f),  new Vector3(-2.35f, 2.25f, -5.15f),
            new Vector3(6.85f, 4.42f, -0.55f),  new Vector3(0.00f, 1.55f, -1.60f),
            7.5f, 48f, 58f, false, false,
            "BOS AGEN  ·  PERINGATAN KEAMANAN  ·  04",
            "Waspadai CCTV, Penjaga & Batas Waktu",
            "Waktumu terbatas. Jangan berlari saat terlihat penjaga patroli, dan jangan menginspeksi satu koleksi terlalu lama karena CCTV akan memicu kecurigaan. Kecurigaan penuh berarti misi gagal."
        ),
        // Shot 5: Halaman depan simetris (bebas tiang lampu) + live transisi Mode Malam lalu turun ke belakang Agen
        new CutsceneShot(
            new Vector3(0.0f, 4.30f, -27.6f),  new Vector3(0.0f, 2.05f, -22.6f),
            new Vector3(0.0f, 2.55f, -9.5f),   new Vector3(0.0f, 1.45f, -16.5f),
            7.5f, 58f, 54f, true, true,
            "BOS AGEN  ·  PERANGKAT GERHANA  ·  05",
            "Mode Malam (L) · Siap Bertugas",
            "Jika terdesak, aktifkan Mode Malam (L) dengan daya terbatas agar sementara kebal dari penjaga dan CCTV. Gunakan WASD, Shift, E, F, Tab, dan Esc untuk menyelesaikan misimu."
        )
    };

    const float CutsceneFadeDuration = 0.50f;
    const string CutsceneControlsHint = "WASD Jalan  ·  Shift Lari  ·  E Periksa  ·  F Scan UV  ·  Tab Berkas  ·  L Malam  ·  V Kamera  ·  Esc Jeda";

    RectTransform cutsceneRoot, cutsceneProgressFill;
    Image cutsceneFade;
    Text cutsceneTag, cutsceneTitle, cutsceneBody, cutsceneCounter;
    int cutsceneIndex;
    float cutsceneTime;
    float cutsceneShotDuration;
    float cutscenePostFade = -1f;
    float cutsceneSavedFov = 62f;
    bool cutsceneStartedAtNight;
    bool cutsceneNightPreviewTriggered;
    MuseumLightingModes cutsceneLighting;

    void StartIntroCutscene()
    {
        cutsceneIndex = 0;
        cutsceneTime = 0f;
        cutscenePostFade = -1f;
        cutsceneNightPreviewTriggered = false;
        cutsceneSavedFov = eyes ? eyes.fieldOfView : 62f;
        cutsceneLighting = FindAnyObjectByType<MuseumLightingModes>();
        cutsceneStartedAtNight = cutsceneLighting && cutsceneLighting.IsNight;

        ShowMode(Mode.Cutscene);
        StartMusic();
        BuildCutsceneUI();
        BeginCutsceneShot(0);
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

        // Top cinematic letterbox bar with operation header + compact controls strip
        var topBar = Box(cutsceneRoot, "LetterboxAtas", new Vector2(.5f, 1f), new Vector2(0f, 58f), Vector2.zero, new Color32(10, 12, 18, 232), false, false);
        topBar.anchorMin = new Vector2(0f, 1f);
        topBar.anchorMax = new Vector2(1f, 1f);
        topBar.pivot = new Vector2(.5f, 1f);
        topBar.anchoredPosition = Vector2.zero;
        var topLabel = Label(topBar, "<color=#E8C97A><b>BRIEFING AGEN</b></color>   ·   Museum Nusantara", 14, MutedPaper, TextAnchor.MiddleLeft, false);
        topLabel.rectTransform.offsetMin = new Vector2(36f, 0f);
        var controlsStrip = Label(topBar, $"<color=#A9B2C2>{CutsceneControlsHint}</color>", 12, MutedPaper, TextAnchor.MiddleCenter, false);
        controlsStrip.rectTransform.offsetMin = new Vector2(280f, 0f);
        controlsStrip.rectTransform.offsetMax = new Vector2(-110f, 0f);
        cutsceneCounter = Label(topBar, $"1 / {IntroShots.Length}", 14, Gold, TextAnchor.MiddleRight, false);
        cutsceneCounter.rectTransform.offsetMax = new Vector2(-36f, 0f);

        // Bottom cinematic caption bar
        var botBar = Box(cutsceneRoot, "LetterboxBawah", new Vector2(.5f, 0f), new Vector2(0f, 174f), Vector2.zero, new Color32(11, 14, 21, 240), true, false);
        botBar.anchorMin = new Vector2(0f, 0f);
        botBar.anchorMax = new Vector2(1f, 0f);
        botBar.pivot = new Vector2(.5f, 0f);
        botBar.anchoredPosition = Vector2.zero;

        // Gold accent divider at top edge of bottom bar
        var divider = Box(botBar, "GarisEmas", new Vector2(.5f, 1f), new Vector2(0f, 1.5f), Vector2.zero, GoldBorder, false, false);
        divider.anchorMin = new Vector2(0f, 1f);
        divider.anchorMax = new Vector2(1f, 1f);
        divider.pivot = new Vector2(.5f, 1f);

        // Overall progress bar right below divider
        var progressTrack = Box(botBar, "ProgresLatar", new Vector2(.5f, 1f), new Vector2(0f, 3f), new Vector2(0f, -1.5f), new Color32(45, 50, 62, 180), false, false);
        progressTrack.anchorMin = new Vector2(0f, 1f);
        progressTrack.anchorMax = new Vector2(1f, 1f);
        progressTrack.pivot = new Vector2(.5f, 1f);
        cutsceneProgressFill = Box(progressTrack, "ProgresIsi", new Vector2(0f, .5f), Vector2.zero, Vector2.zero, Gold, false, false);
        cutsceneProgressFill.anchorMin = Vector2.zero;
        cutsceneProgressFill.anchorMax = new Vector2(0f, 1f);
        cutsceneProgressFill.offsetMin = Vector2.zero;
        cutsceneProgressFill.offsetMax = Vector2.zero;

        // Speaker tag, title & subtitle block (leaving room for Next & Skip buttons on right)
        var textBox = Rect(botBar, "Narasi", new Vector2(0f, .5f), Vector2.zero, Vector2.zero);
        textBox.anchorMin = new Vector2(0f, 0f);
        textBox.anchorMax = new Vector2(1f, 1f);
        textBox.offsetMin = new Vector2(44f, 14f);
        textBox.offsetMax = new Vector2(-240f, -14f);

        var tagRect = Rect(textBox, "TagPembicara", new Vector2(.5f, 1f), new Vector2(0f, 20f), Vector2.zero);
        tagRect.anchorMin = new Vector2(0f, 1f);
        tagRect.anchorMax = new Vector2(1f, 1f);
        tagRect.pivot = new Vector2(.5f, 1f);
        cutsceneTag = Label(tagRect, "", 11, MutedPaper, TextAnchor.MiddleLeft, false);
        cutsceneTag.rectTransform.offsetMin = Vector2.zero;
        cutsceneTag.rectTransform.offsetMax = Vector2.zero;

        var titleRect = Rect(textBox, "JudulAdegan", new Vector2(.5f, 1f), new Vector2(0f, 36f), new Vector2(0f, -20f));
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.pivot = new Vector2(.5f, 1f);
        cutsceneTitle = Label(titleRect, "", 22, Gold, TextAnchor.MiddleLeft, true);
        cutsceneTitle.rectTransform.offsetMin = Vector2.zero;
        cutsceneTitle.rectTransform.offsetMax = Vector2.zero;

        var bodyRect = Rect(textBox, "IsiNarasi", new Vector2(.5f, 0f), Vector2.zero, Vector2.zero);
        bodyRect.anchorMin = new Vector2(0f, 0f);
        bodyRect.anchorMax = new Vector2(1f, 1f);
        bodyRect.offsetMin = new Vector2(0f, 0f);
        bodyRect.offsetMax = new Vector2(0f, -60f);
        cutsceneBody = Label(bodyRect, "", 16, Paper, TextAnchor.UpperLeft, false);
        cutsceneBody.lineSpacing = 1.28f;
        cutsceneBody.rectTransform.offsetMin = Vector2.zero;
        cutsceneBody.rectTransform.offsetMax = Vector2.zero;

        // Next & Skip buttons stacked neatly on bottom-right
        var nextBtn = MakeButton("Lanjut · →", Vector2.zero, 174f, NextCutsceneShot, botBar);
        var nextRect = nextBtn.GetComponent<RectTransform>();
        nextRect.anchorMin = nextRect.anchorMax = new Vector2(1f, 0.5f);
        nextRect.pivot = new Vector2(0.5f, 0.5f);
        nextRect.anchoredPosition = new Vector2(-124f, 25f);

        var skipBtn = MakeButton("Lewati · Esc", Vector2.zero, 174f, SkipIntroCutscene, botBar);
        var skipRect = skipBtn.GetComponent<RectTransform>();
        skipRect.anchorMin = skipRect.anchorMax = new Vector2(1f, 0.5f);
        skipRect.pivot = new Vector2(0.5f, 0.5f);
        skipRect.anchoredPosition = new Vector2(-124f, -25f);
    }

    void BeginCutsceneShot(int index)
    {
        cutsceneIndex = index;
        cutsceneTime = 0f;
        cutsceneNightPreviewTriggered = false;

        var shot = IntroShots[index];
        cutsceneShotDuration = shot.defaultDuration;

        if (avatar) avatar.SetVisible(shot.showAvatar);

        // Play voiceover clip for this shot if provided in Inspector
        StopVoiceover();
        if (cutsceneVoiceovers != null && index < cutsceneVoiceovers.Length && cutsceneVoiceovers[index])
        {
            var clip = cutsceneVoiceovers[index];
            cutsceneShotDuration = Mathf.Max(2.5f, clip.length + voiceoverTailPause);
            PlayVoiceover(clip);
        }

        ApplyCutsceneShot(index, 0f);
    }

    void ApplyCutsceneShot(int index, float timeInShot)
    {
        var shot = IntroShots[index];
        float duration = Mathf.Max(0.1f, cutsceneShotDuration);
        float u = Mathf.Clamp01(timeInShot / duration);
        float ease = Mathf.Lerp(u, Mathf.SmoothStep(0f, 1f, u), 0.55f);

        Vector3 pos = Vector3.Lerp(shot.startPos, shot.endPos, ease);
        Vector3 look = Vector3.Lerp(shot.startLook, shot.endLook, ease);
        transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos, Vector3.up));
        if (eyes) eyes.fieldOfView = Mathf.Lerp(shot.startFov, shot.endFov, ease);

        // Live "Perangkat Gerhana" night mode showcase during Shot 5
        if (shot.triggerNightPreview && !cutsceneNightPreviewTriggered && timeInShot >= 0.85f && cutsceneLighting)
        {
            cutsceneNightPreviewTriggered = true;
            cutsceneLighting.SetNight(true);
        }

        if (cutsceneTag) cutsceneTag.text = shot.tag;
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
            float fadeOut = Mathf.Clamp01((timeInShot - (duration - CutsceneFadeDuration)) / CutsceneFadeDuration);
            float alpha = Mathf.Max(fadeIn, fadeOut);
            cutsceneFade.color = new Color(0f, 0f, 0f, alpha);
        }
    }

    void UpdateCutscene(float dt)
    {
        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.spaceKey.wasPressedThisFrame)
            {
                SkipIntroCutscene();
                return;
            }
            if (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame)
            {
                NextCutsceneShot();
                return;
            }
        }

        cutsceneTime += dt;
        if (cutsceneTime >= cutsceneShotDuration)
        {
            if (cutsceneIndex + 1 >= IntroShots.Length)
            {
                EndIntroCutscene();
                return;
            }
            BeginCutsceneShot(cutsceneIndex + 1);
            return;
        }
        ApplyCutsceneShot(cutsceneIndex, cutsceneTime);
    }

    void NextCutsceneShot()
    {
        if (mode != Mode.Cutscene) return;
        if (cutsceneIndex + 1 >= IntroShots.Length)
        {
            EndIntroCutscene();
            return;
        }
        BeginCutsceneShot(cutsceneIndex + 1);
    }

    void SkipIntroCutscene()
    {
        if (mode != Mode.Cutscene) return;
        EndIntroCutscene();
    }

    void EndIntroCutscene()
    {
        StopVoiceover();

        if (eyes) eyes.fieldOfView = cutsceneSavedFov;
        if (cutsceneLighting && cutsceneNightPreviewTriggered)
            cutsceneLighting.SetNight(cutsceneStartedAtNight);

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
        cutsceneTag = cutsceneTitle = cutsceneBody = cutsceneCounter = null;
        cutsceneProgressFill = null;

        ApplyWalkCamera(0f);
        ShowMode(Mode.Walk);
        Notice("Briefing selesai · Masuki museum untuk memulai investigasi", 4.5f);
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
