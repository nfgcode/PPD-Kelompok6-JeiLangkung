using System.Collections;
using JeiLangkung.Audio;
using JeiLangkung.Figma;
using JeiLangkung.Pixel;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace JeiLangkung.Opening
{
    /// <summary>Menu judul (gambar piksel) dan Scene 1 (gambar dan UI dari Figma tim); aturan urutan ada di OpeningFlow.</summary>
    public sealed class OpeningController : MonoBehaviour
    {
        public const string MenuScene = "FirstScreen";
        public const string StoryScene = "Scene1_Kilo15";
        public const string RitualScene = "Scene2_Ritual";
        public const string VolumeKey = "JeiLangkung.Volume";
        public const string FlickerKey = "JeiLangkung.ReducedFlicker";
        [SerializeField] private OpeningConfig config;
        [SerializeField] private bool menuScreen;
        private PixelUi ui;
        private FigmaHud hud;
        private RectTransform popup, scene, highlight, phone, paper;
        private RawImage roomRak, roomRakLit, brick, windowArt, study;
        private Image darkness;
        private Button up;
        private Texture2D blank;
        private RectTransform menuEyes;
        private int hovered = -1, shownHighlight = -1;
        private string searchText;
        private AudioSource ambience;
        private AudioSource effects;
        private AudioClip humClip;
        private AudioClip clickClip;
        private AudioClip notificationClip;
        private Coroutine blackout;
        private bool paused;
        private bool loading;
        private string popupKind;
        private bool reducedFlicker;
        private float volume;
        private float lamp = 1;
        private float time;
        public OpeningFlow Flow { get; private set; }
        public bool IsPaused => paused;

        private void Awake()
        {
            if (config == null || !config.IsValid)
            {
                Debug.LogError("Konfigurasi pembuka belum lengkap. Jalankan JeiLangkung/Siapkan pembuka di Editor.");
                enabled = false;
                return;
            }
            Application.targetFrameRate = 60;
            // Musik peralihan hanya menjembatani Scene 1 ke Scene 2; menu dan main ulang Scene 1 memudarkannya.
            BridgeMusic.FadeOut(1.2f);
            volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, .55f));
            reducedFlicker = PlayerPrefs.GetInt(FlickerKey, 0) == 1;
            ui = new PixelUi(config.PixelFont);
            BuildAudio();
            blank = new Texture2D(1, 1);
            blank.SetPixel(0, 0, Color.black);
            blank.Apply();
            if (menuScreen)
            {
                ui.BuildStage(transform, blank, "Menu");
                DrawMenu();
            }
            else
            {
                ui.BuildStage(transform, blank, "Kos");
                Flow = new OpeningFlow(config.Intro.Length, config.Window.Length, config.Aftermath.Length, config.PaperSlot);
                BuildStory();
                ambience.Play();
                RefreshHud();
            }
        }

        /// <summary>Menu utama Figma tim: boneka bayi di alas berbintik, judul di kiri, tiga tombol abu tua.</summary>
        private void DrawMenu()
        {
            RectTransform root = ui.Root;
            FigmaHud.Picture(root, "menu-latar", 0, 0, 640, 360);
            // Pupil boneka sesekali menyala merah, lalu padam lagi.
            menuEyes = PixelUi.Group("Mata boneka", root);
            PixelUi.Box(menuEyes, 1300, 1080 - 400, 22, 18, PixelPalette.EyeRed);
            PixelUi.Box(menuEyes, 1490, 1080 - 400, 22, 18, PixelPalette.EyeRed);
            menuEyes.gameObject.SetActive(false);
            Rect title = FigmaHud.D(68, 55, 260, 29), name = FigmaHud.D(63, 77, 300, 58);
            ui.Text(root, "Bonekaku namanya", title.x, title.y, title.width, title.height, 66, Color.white);
            ui.Text(root, "Jeilangkung", name.x, name.y, name.width, name.height, 180, Color.white);
            PixelButton start = MenuButton(root, "Open", "Ayo Main ...", 163, () => LoadScene(StoryScene));
            MenuButton(root, "Settings", "Options", 206, ShowSettings);
            MenuButton(root, "Quit", "Quit", 249, Quit);
            EventSystem.current.SetSelectedGameObject(start.gameObject);
        }

        private PixelButton MenuButton(RectTransform root, string id, string caption, float y, System.Action action)
        {
            Rect r = FigmaHud.D(63, y, 218, 32);
            PixelButton button = ui.Button(root, id, "", r.x, r.y, r.width, r.height, action, 50);
            button.FigmaStyle = true;
            button.SetCaption(caption);
            return button;
        }

        /// <summary>Lapisan adegan Scene 1 dari gambar Figma; HUD Figma di atasnya.</summary>
        private void BuildStory()
        {
            RectTransform root = ui.Root;
            scene = PixelUi.Group("Adegan", root);
            roomRak = FigmaHud.Picture(scene, "kamar-rak", 0, 0, 640, 360);
            roomRakLit = FigmaHud.Picture(scene, "kamar-rak-terang", 0, 0, 640, 360);
            brick = FigmaHud.Picture(scene, "dinding-bata", 0, 0, 640, 360);
            windowArt = FigmaHud.Picture(scene, "jendela-luar", 199, 26, 246, 311);
            study = FigmaHud.Picture(scene, "kamar-belajar", 0, 0, 478, 297);
            darkness = PixelUi.Box(scene, 0, 0, 1920, 1080, Color.black);
            highlight = PixelUi.Group("Sorotan rak", scene);
            hud = new FigmaHud(ui, root);
            phone = BuildPhone(root);
            paper = BuildPaper(root);
            up = FigmaHud.ImageButton(root, "Up", "tombol-panah", 427, 247, 47, 46, ToRitual);
        }

        /// <summary>HP Raka tanpa merek: pengirim dan pesan fiktif, seperti layar HP di Figma.</summary>
        private RectTransform BuildPhone(RectTransform root)
        {
            RectTransform group = PixelUi.Group("HP", root);
            FigmaHud.Box(group, 66, 10, 180, 252, new Color32(24, 24, 28, 255));
            FigmaHud.Box(group, 74, 24, 164, 230, new Color32(236, 236, 232, 255));
            FigmaHud.Box(group, 74, 24, 164, 32, new Color32(64, 66, 70, 255));
            FigmaHud.Box(group, 140, 15, 32, 5, new Color32(60, 60, 64, 255));
            hud.Text(group, config.NoticeSender, 82, 24, 150, 32, 32, Color.white);
            FigmaHud.Box(group, 82, 66, 148, 14, new Color32(210, 210, 204, 255));
            hud.Text(group, "HARI INI", 82, 66, 148, 14, 24, new Color32(70, 70, 70, 255), TextAlignmentOptions.Center);
            FigmaHud.Box(group, 82, 88, 148, 150, Color.white);
            hud.Text(group, config.NoticeText, 88, 90, 136, 130, 32, new Color32(30, 30, 30, 255), TextAlignmentOptions.TopLeft);
            hud.Text(group, "20.00", 180, 222, 48, 12, 24, new Color32(120, 120, 120, 255), TextAlignmentOptions.MidlineRight);
            group.gameObject.SetActive(false);
            return group;
        }

        /// <summary>Kertas lusuh yang ditemukan di balik mainan: isi tata cara ritual.</summary>
        private RectTransform BuildPaper(RectTransform root)
        {
            RectTransform group = PixelUi.Group("Kertas", root);
            FigmaHud.Box(group, 0, 0, 478, 297, new Color(0, 0, 0, .55f));
            FigmaHud.Box(group, 84, 16, 310, 268, new Color32(92, 80, 60, 255));
            FigmaHud.Box(group, 88, 20, 302, 260, new Color32(222, 212, 186, 255));
            hud.Text(group, config.PaperText, 100, 28, 278, 244, 36, new Color32(48, 40, 30, 255), TextAlignmentOptions.TopLeft);
            group.gameObject.SetActive(false);
            return group;
        }

        private void Update()
        {
            if (loading || ui == null) return;
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                if (popup != null) ClosePopup();
                else if (menuScreen) ShowSettings();
                else ShowPause();
            }
            else if (!menuScreen && !paused && popup == null)
            {
                if (keyboard != null)
                {
                    if (keyboard.spaceKey.wasPressedThisFrame) Advance();
                    if (keyboard.eKey.wasPressedThisFrame) Interact();
                    if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame && Flow.Stage == OpeningStage.Complete) ToRitual();
                }
                hovered = Flow.Stage == OpeningStage.Search && mouse != null ? ShelfUnder(mouse.position.ReadValue()) : -1;
                if (mouse != null && mouse.leftButton.wasPressedThisFrame && !ui.PointerOverButton(mouse.position.ReadValue())) ClickPicture();
            }
            if (!paused) time += Time.deltaTime;
            if (menuScreen) menuEyes.gameObject.SetActive(Mathf.Repeat(time, 6.5f) > 5.7f);
            else UpdateStory();
        }

        /// <summary>Gambar yang tampil per tahap, gelap saat padam, dan sorotan mainan yang ditunjuk saat mencari.</summary>
        private void UpdateStory()
        {
            OpeningStage stage = Flow.Stage;
            bool rak = stage <= OpeningStage.FindLight, outside = stage == OpeningStage.Window, inside = stage >= OpeningStage.Aftermath;
            roomRak.gameObject.SetActive(rak);
            roomRakLit.gameObject.SetActive(false);
            brick.gameObject.SetActive(outside);
            windowArt.gameObject.SetActive(outside);
            study.gameObject.SetActive(inside);
            float flicker = reducedFlicker ? 0 : .04f * Mathf.PerlinNoise(time * 5, 1.3f);
            float dark = stage == OpeningStage.Blackout || stage == OpeningStage.FindLight ? (1 - lamp) * .94f : 0;
            // Setelah padam, cahaya lilin bergoyang halus di seluruh adegan.
            if (stage >= OpeningStage.Window) dark = flicker;
            darkness.color = new Color(0, 0, 0, dark);
            phone.gameObject.SetActive(stage == OpeningStage.Notification && Flow.MessageOpened);
            paper.gameObject.SetActive(stage == OpeningStage.Paper);
            up.gameObject.SetActive(stage == OpeningStage.Complete);
            DrawHighlight();
        }

        /// <summary>Sudut putih di sekeliling mainan yang ditunjuk mouse.</summary>
        private void DrawHighlight()
        {
            if (hovered == shownHighlight) return;
            shownHighlight = hovered;
            foreach (Transform child in highlight) Destroy(child.gameObject);
            if (hovered < 0) return;
            Rect z = Shelf.Zone(hovered);
            const float t = 1.5f, l = 9;
            foreach (Vector2 c in new[] { new Vector2(z.xMin, z.yMin), new Vector2(z.xMax - l, z.yMin), new Vector2(z.xMin, z.yMax - t), new Vector2(z.xMax - l, z.yMax - t) })
                FigmaHud.Box(highlight, c.x, c.y, l, t, Color.white);
            foreach (Vector2 c in new[] { new Vector2(z.xMin, z.yMin), new Vector2(z.xMax - t, z.yMin), new Vector2(z.xMin, z.yMax - l), new Vector2(z.xMax - t, z.yMax - l) })
                FigmaHud.Box(highlight, c.x, c.y, t, l, Color.white);
        }

        /// <summary>Mainan di bawah pointer, dalam satuan desain gambar kamar; -1 bila tidak ada.</summary>
        private int ShelfUnder(Vector2 screen)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(ui.Root, screen, null, out Vector2 local)) return -1;
            var point = new Vector2(local.x / FigmaHud.Scale, (1080 - local.y) / FigmaHud.Scale);
            return point.x < FigmaHud.SceneWidth && point.y < FigmaHud.SceneHeight ? Shelf.At(point) : -1;
        }

        private FigmaLine Line()
        {
            OpeningConfig.DialogueLine line = Flow.Stage switch
            {
                OpeningStage.Intro => config.Intro[Flow.LineIndex],
                OpeningStage.Window => config.Window[Flow.LineIndex],
                OpeningStage.Aftermath => config.Aftermath[Flow.LineIndex],
                _ => default
            };
            return new FigmaLine(DisplayName(line.speaker), line.text, line.mood);
        }

        private readonly struct FigmaLine
        {
            public readonly string Speaker, Text, Mood;
            public FigmaLine(string speaker, string text, string mood) { Speaker = speaker; Text = text; Mood = mood; }
        }

        private static string DisplayName(string speaker) =>
            string.IsNullOrEmpty(speaker) ? "" : char.ToUpperInvariant(speaker[0]) + speaker.Substring(1).ToLowerInvariant();

        /// <summary>Klik di gambar: memeriksa mainan saat mencari, selain itu menjadi tindakan utama tahap ini.</summary>
        private void ClickPicture()
        {
            switch (Flow.Stage)
            {
                case OpeningStage.Search:
                    if (hovered >= 0) Search(hovered);
                    break;
                case OpeningStage.Notification:
                case OpeningStage.FindLight:
                    Interact();
                    break;
                default:
                    Advance();
                    break;
            }
        }

        private void Interact()
        {
            if (Flow.Stage == OpeningStage.Notification && Flow.MessageOpened) ReadMessage();
            else if (Flow.Stage == OpeningStage.Notification) ShowPhone();
            else if (Flow.Stage == OpeningStage.FindLight) LightCandle();
        }

        /// <summary>Dialog, potret, dan pilihan di HUD Figma sesuai tahap.</summary>
        private void RefreshHud()
        {
            OpeningStage stage = Flow.Stage;
            (string, string, System.Action) pause = ("Pause", "Jeda (Esc)", ShowPause);
            switch (stage)
            {
                case OpeningStage.Intro:
                case OpeningStage.Window:
                case OpeningStage.Aftermath:
                    FigmaLine line = Line();
                    hud.Say(line.Speaker, line.Text, "Spasi atau klik: lanjut");
                    hud.Face(line.Speaker, line.Mood);
                    hud.Options(("Next", "Lanjut", Advance), pause);
                    break;
                case OpeningStage.Notification:
                    hud.Face("Raka", Flow.MessageOpened ? "bingung" : "biasa");
                    if (Flow.MessageOpened)
                    {
                        hud.Say("HP", "Pesan dari " + config.NoticeSender + ".", "E atau Spasi: simpan HP");
                        hud.Options(("ReadMessage", "Simpan HP", ReadMessage), pause);
                    }
                    else
                    {
                        hud.Say("HP", "HP Raka bergetar. Ada pesan masuk.", "E atau klik: buka HP");
                        hud.Options(("Phone", "Buka HP (E)", ShowPhone), pause);
                    }
                    break;
                case OpeningStage.Blackout:
                    hud.Say("", "Lampu meredup. Dengung listrik berhenti.");
                    hud.Face("Raka", "kaget");
                    hud.Options(pause);
                    break;
                case OpeningStage.FindLight:
                    hud.Say("Raka", "Gelap sekali. Nyalakan lilin di meja.", "E atau klik: nyalakan lilin");
                    hud.Face("Raka", "kaget");
                    hud.Options(("Light", "Nyalakan Lilin (E)", LightCandle), pause);
                    break;
                case OpeningStage.Search:
                    hud.Say("Raka", searchText ?? "Kertas itu terselip di salah satu mainan di rak.", "Arahkan mouse ke mainan di rak lalu klik");
                    hud.Face("Raka", "bingung");
                    hud.Options(pause);
                    break;
                case OpeningStage.Paper:
                    hud.Say("Kertas", "Terselip di balik " + Shelf.Name(config.PaperSlot).ToLowerInvariant() + ".", "Spasi atau klik: simpan kertas");
                    hud.Face("Raka", "kaget");
                    hud.Options(("Next", "Simpan kertas", Advance), pause);
                    break;
                case OpeningStage.Complete:
                    hud.Say("Bersambung", config.CompleteText, "Panah atas atau Enter: ke meja ritual");
                    hud.Face("Raka", "sedih");
                    BridgeMusic.Play(config.BridgeMusic, volume * config.BridgeVolume);
                    hud.Options(("ToRitual", "Ke meja ritual", ToRitual), ("Replay", "Main ulang", () => LoadScene(StoryScene)),
                        ("BackToMenu", "Menu judul", () => LoadScene(MenuScene)));
                    // Akhir babak: fokus diberikan supaya pemain keyboard bisa memilih.
                    StartCoroutine(SelectSoon(hud.FirstOption));
                    break;
            }
        }

        /// <summary>Ditunda sedikit supaya tekanan Spasi yang menutup dialog terakhir tidak ikut memilih tombol.</summary>
        private IEnumerator SelectSoon(GameObject target)
        {
            yield return new WaitForSecondsRealtime(.35f);
            if (target != null && popup == null) EventSystem.current.SetSelectedGameObject(target);
        }

        public void Advance()
        {
            if (paused || loading || popup != null || Flow == null) return;
            if (Flow.Stage == OpeningStage.Notification && Flow.MessageOpened) { ReadMessage(); return; }
            if (!Flow.Advance()) return;
            Click();
            if (Flow.Stage == OpeningStage.Notification) effects.PlayOneShot(notificationClip);
            RefreshHud();
        }

        /// <summary>Memeriksa satu mainan di rak.</summary>
        public void Search(int slot)
        {
            if (paused || loading || popup != null || Flow == null || Flow.Stage != OpeningStage.Search) return;
            Click();
            if (!Flow.Search(slot)) searchText = Shelf.Nothing(slot);
            RefreshHud();
        }

        public void ShowPhone()
        {
            if (paused || loading || Flow == null || !Flow.OpenMessage()) return;
            Click();
            RefreshHud();
        }

        public void ReadMessage()
        {
            if (loading || paused || Flow == null || !Flow.ReadMessage()) return;
            Click();
            RefreshHud();
            blackout = StartCoroutine(BlackoutSequence());
        }

        private IEnumerator BlackoutSequence()
        {
            float elapsed = 0;
            while (elapsed < config.BlackoutSeconds)
            {
                if (!paused)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float progress = Mathf.Clamp01(elapsed / config.BlackoutSeconds);
                    // Lampu turun, menyala sebentar, lalu padam; redup halus menghapus lonjakan itu.
                    float darkness = reducedFlicker ? progress : (progress < .48f ? Mathf.Lerp(0, .65f, progress / .48f) : Mathf.Lerp(.76f, 1, (progress - .48f) / .52f));
                    lamp = 1 - darkness;
                    ambience.volume = volume * (1 - progress);
                }
                yield return null;
            }
            ambience.Stop();
            lamp = 0;
            Flow.FinishBlackout();
            blackout = null;
            RefreshHud();
        }

        public void LightCandle()
        {
            if (paused || loading || popup != null || Flow == null || !Flow.LightCandle()) return;
            Click();
            RefreshHud();
        }

        /// <summary>Tombol panah atas: naik ke meja ritual.</summary>
        public void ToRitual()
        {
            if (paused || loading || popup != null || Flow == null || Flow.Stage != OpeningStage.Complete) return;
            LoadScene(RitualScene);
        }

        /// <summary>Jendela di atas adegan; adegan di belakangnya tetap terlihat.</summary>
        private RectTransform BeginPopup(string kind)
        {
            ClearGroup(ref popup);
            popupKind = kind;
            paused = true;
            popup = PixelUi.Group(kind, ui.Root);
            Image blocker = PixelUi.Box(popup, 0, 0, 1920, 1080, new Color(0, 0, 0, .55f));
            blocker.raycastTarget = true;
            return popup;
        }

        private RectTransform Panel(string kind, float x, float y, float w, float h)
        {
            RectTransform panel = BeginPopup(kind);
            PixelUi.Box(panel, x - 4, y - 4, w + 8, h + 8, PixelPalette.Light);
            PixelUi.Box(panel, x, y, w, h, PixelPalette.Black);
            return panel;
        }

        public void ShowPause()
        {
            if (loading || menuScreen || popup != null) return;
            Click();
            RectTransform panel = Panel("Pause", 560, 290, 800, 500);
            ui.Text(panel, "Jeda", 608, 690, 704, 72, 68, PixelPalette.White);
            ui.Text(panel, "Tarik napas. Mereka masih di sana.", 608, 630, 704, 48, 34, PixelPalette.Light);
            PixelButton resume = ui.Button(panel, "Resume", "Lanjut", 608, 530, 704, 64, ClosePopup);
            ui.Button(panel, "PauseSettings", "Pengaturan", 608, 450, 704, 64, ShowSettings);
            ui.Button(panel, "PauseMenu", "Menu judul", 608, 370, 704, 64, () => LoadScene(MenuScene));
            ui.Text(panel, "Esc: kembali bermain", 608, 310, 704, 40, 30, PixelPalette.Light);
            EventSystem.current.SetSelectedGameObject(resume.gameObject);
        }

        public void ShowSettings()
        {
            if (loading) return;
            Click();
            RectTransform panel = Panel("Settings", 490, 190, 940, 700);
            ui.Text(panel, "Pengaturan", 550, 770, 820, 72, 68, PixelPalette.White);
            ui.Text(panel, "Volume suara", 550, 680, 600, 52, 38, PixelPalette.White);
            TMP_Text percent = ui.Text(panel, $"{Mathf.RoundToInt(volume * 100)}%", 1170, 680, 200, 52, 38, PixelPalette.Light, TextAlignmentOptions.MidlineRight);
            Slider slider = ui.Slider(panel, "Volume", 550, 610, 820, 48, volume, value =>
            {
                volume = value;
                effects.volume = value;
                ambience.volume = value * (Flow != null && Flow.Stage >= OpeningStage.Blackout ? 0 : 1);
                BridgeMusic.SetVolume(value * config.BridgeVolume);
                PlayerPrefs.SetFloat(VolumeKey, value);
                percent.text = $"{Mathf.RoundToInt(value * 100)}%";
            });
            ui.Button(panel, "ReduceFlicker", reducedFlicker ? "Redup halus: aktif" : "Redup halus: nonaktif", 550, 500, 820, 64, () =>
            {
                reducedFlicker = !reducedFlicker;
                PlayerPrefs.SetInt(FlickerKey, reducedFlicker ? 1 : 0);
                ShowSettings();
            });
            ui.Text(panel, "Spasi: dialog   E: HP / lilin   Panah atas: ke meja ritual   Esc: jeda\nKlik mainan di rak untuk memeriksanya.", 550, 340, 820, 120, 32, PixelPalette.Light, TextAlignmentOptions.TopLeft);
            ui.Button(panel, "CloseSettings", "Kembali", 550, 230, 820, 64, ClosePopup);
            EventSystem.current.SetSelectedGameObject(slider.gameObject);
        }

        public void ClosePopup()
        {
            string previous = popupKind;
            ClearGroup(ref popup);
            popupKind = null;
            paused = false;
            PlayerPrefs.Save();
            if (!menuScreen && previous == "Settings") ShowPause();
            else if (menuScreen) EventSystem.current.SetSelectedGameObject(ui.Root.Find("Open").gameObject);
            else EventSystem.current.SetSelectedGameObject(null);
        }

        public void LoadScene(string scene)
        {
            if (loading) return;
            loading = true;
            paused = false;
            if (blackout != null) StopCoroutine(blackout);
            PlayerPrefs.Save();
            SceneManager.LoadScene(scene);
        }

        private static void ClearGroup(ref RectTransform group)
        {
            if (group == null) return;
            group.gameObject.SetActive(false);
            Destroy(group.gameObject);
            group = null;
        }

        private void BuildAudio()
        {
            ambience = gameObject.AddComponent<AudioSource>();
            effects = gameObject.AddComponent<AudioSource>();
            ambience.playOnAwake = effects.playOnAwake = false;
            ambience.loop = true;
            ambience.volume = effects.volume = volume;
            humClip = Tone("Dengung kamar", 2, 60, .045f, true);
            clickClip = Tone("Klik", .06f, 480, .12f, false);
            notificationClip = Tone("Notifikasi", .55f, 880, .14f, false);
            ambience.clip = humClip;
        }

        private static AudioClip Tone(string name, float duration, float frequency, float amplitude, bool loop)
        {
            const int rate = 22050;
            var samples = new float[Mathf.CeilToInt(rate * duration)];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / rate;
                float envelope = loop ? 1 : Mathf.Min(1, t * 100) * Mathf.Clamp01((duration - t) * 12);
                if (name == "Notifikasi" && t > .16f && t < .27f) envelope = 0;
                samples[i] = Mathf.Sin(t * frequency * 2 * Mathf.PI) * amplitude * envelope;
            }
            AudioClip clip = AudioClip.Create(name, samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void Click() { effects.PlayOneShot(clickClip); }
        private static void Quit()
        {
            PlayerPrefs.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OnDestroy()
        {
            if (blackout != null) StopCoroutine(blackout);
            if (blank != null) Destroy(blank);
            if (humClip != null) Destroy(humClip);
            if (clickClip != null) Destroy(clickClip);
            if (notificationClip != null) Destroy(notificationClip);
        }
    }
}
