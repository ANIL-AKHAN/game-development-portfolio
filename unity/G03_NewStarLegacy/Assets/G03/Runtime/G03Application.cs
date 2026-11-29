using System;
using G03.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace G03.Runtime
{
    public sealed class G03Application : MonoBehaviour
    {
        private CareerSession session;
        private SaveStore saves;
        private RectTransform safeRoot, page;
        private Rect lastSafe;
        private int lastWidth, lastHeight;
        private PitchGraphic pitch;
        private Text instruction, powerLabel, timeLabel;
        private Image powerFill;
        private RectTransform overlay;
        private bool suspended;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Launch()
        {
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "G03ModernDemo") return;
            if (FindAnyObjectByType<G03Application>() != null) return;
            new GameObject("G03 Application").AddComponent<G03Application>();
        }

        private void Awake()
        {
            saves = new SaveStore(Application.persistentDataPath);
            session = saves.Load();
            Application.targetFrameRate = 60;
            // The UI is an overlay, but the Editor Game view still needs a camera.
            if (FindAnyObjectByType<Camera>() == null)
            {
                var cameraObject = new GameObject("G03 Camera", typeof(Camera));
                cameraObject.transform.SetParent(transform, false);
                var gameCamera = cameraObject.GetComponent<Camera>();
                gameCamera.clearFlags = CameraClearFlags.SolidColor;
                gameCamera.backgroundColor = Color.black;
                gameCamera.cullingMask = 0;
                gameCamera.orthographic = true;
            }
#if !UNITY_WEBGL || UNITY_EDITOR
            Screen.orientation = ScreenOrientation.Portrait;
#endif
            var canvasObject = new GameObject("G03 Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(430, 860);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = .5f;
            RetroUI.Panel(canvas.transform, "Background", 0, 0, 1, 1, RetroUI.Background);
            safeRoot = RetroUI.Rect("Safe area", canvas.transform, 0, 0, 1, 1);
            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var events = new GameObject("G03 EventSystem", typeof(EventSystem));
                events.transform.SetParent(transform, false);
#if ENABLE_INPUT_SYSTEM
                // OnEnable assigns the package's default UI actions automatically.
                events.AddComponent<InputSystemUIInputModule>();
#else
                events.AddComponent<StandaloneInputModule>();
#endif
            }
            ApplySafeArea();
            Render();
            if (!String.IsNullOrEmpty(saves.Notice)) ShowInfo("KAYIT", saves.Notice);
            Debug.Log("G03 ready: " + session.Phase + " / " + SystemInfo.graphicsDeviceType);
        }

        private void ApplySafeArea()
        {
            lastSafe = Screen.safeArea;
            lastWidth = Screen.width; lastHeight = Screen.height;
            if (lastWidth <= 0 || lastHeight <= 0) return;
            safeRoot.anchorMin = new Vector2(lastSafe.xMin / lastWidth, lastSafe.yMin / lastHeight);
            safeRoot.anchorMax = new Vector2(lastSafe.xMax / lastWidth, lastSafe.yMax / lastHeight);
            safeRoot.offsetMin = safeRoot.offsetMax = Vector2.zero;
        }

        private void Update()
        {
            if (Screen.safeArea != lastSafe || Screen.width != lastWidth || Screen.height != lastHeight) ApplySafeArea();
            if (!suspended)
            {
                MatchPhase before = session.Phase;
                session.Advance(Time.unscaledDeltaTime);
                if (before != session.Phase)
                {
                    Save();
                    Render();
                }
            }
            if (pitch)
            {
                pitch.SetVerticesDirty();
                if (instruction && session.Phase == MatchPhase.Flight && session.Shot != null)
                    instruction.text = session.Shot.ShotElapsed < ShotSimulation.StrikeDelay ? "Vuruşa hazırlanıyor..." : "Top oyunda...";
                double power = pitch.Dragging ? ShotSimulation.PowerFromPull(pitch.Pull) : session.Shot != null ? session.Shot.Power : 0;
                if (powerLabel) powerLabel.text = "GÜÇ " + Math.Round(power * 100) + "%";
                if (powerFill) powerFill.rectTransform.anchorMax = new Vector2((float)power, 1);
                if (timeLabel && session.Shot != null)
                    timeLabel.text = session.Phase == MatchPhase.Aiming ? Math.Max(0, Math.Ceiling(ShotSimulation.AimSeconds - session.Shot.Time)) + " sn" : "ŞUT";
            }
        }

        private void Render()
        {
            if (page) { page.gameObject.SetActive(false); Destroy(page.gameObject); }
            page = RetroUI.Rect("Screen", safeRoot, 0, 0, 1, 1);
            pitch = null; instruction = null; powerLabel = null; timeLabel = null; powerFill = null;
            if (session.Phase == MatchPhase.Career) CareerScreen();
            else if (session.Phase == MatchPhase.Summary) SummaryScreen();
            else if (session.Phase == MatchPhase.Interview) InterviewScreen();
            else MatchScreen();
            if (overlay) overlay.SetAsLastSibling();
        }

        private void Title(string text)
        {
            RetroUI.Bevel(page, "Header", .025f, .015f, .95f, .072f, RetroUI.Surface);
            RetroUI.Label(page, text, .06f, .02f, .88f, .06f, 23);
        }

        private void CareerScreen()
        {
            RetroUI.Panel(page, "Career background", 0, .09f, 1, .91f, RetroUI.Pitch);
            Title("NEW STAR LEGACY");
            RetroUI.Bevel(page, "Profile", .035f, .11f, .93f, .15f, RetroUI.Surface);
            RetroUI.Label(page, "10", .055f, .13f, .16f, .10f, 44, RetroUI.Action);
            RetroUI.Label(page, "DENİZ YILMAZ\n18 YAŞ · FORVET", .24f, .125f, .68f, .105f, 23);
            RetroUI.Label(page, "MARTI SK", .24f, .225f, .68f, .025f, 15, RetroUI.Muted);
            RetroUI.Meter(page, "GÜVEN " + session.Career.trust + "%", .035f, .28f, .93f, session.Career.trust / 100f);
            RetroUI.Bevel(page, "Next match", .035f, .37f, .93f, .225f, RetroUI.Surface);
            RetroUI.Label(page, "SIRADAKİ MAÇ", .06f, .385f, .88f, .045f, 20, RetroUI.Action);
            RetroUI.Label(page, "MARTI SK - ATLAS FK", .06f, .45f, .88f, .07f, 23);
            RetroUI.Label(page, "HAFTA " + (session.Career.matches + 1), .06f, .53f, .88f, .04f, 17, RetroUI.Muted);
            RetroUI.Button(page, "MAÇA BAŞLA  >", .035f, .62f, .93f, .085f, () => {
                if (session.StartMatch()) { Save(); Render(); }
            }, true, 25);
            RetroUI.Button(page, "ŞUT REHBERİ", .035f, .735f, .45f, .08f, () => ShowInfo("ŞUT REHBERİ",
                "Topun çevresine dokun.\n\nVurmak istediğin yönün tersine çek. Çekiş uzadıkça güç artar. Parmağını bırakınca şut atılır.\n\nİki pozisyondan sonra maç özeti ve röportaj gelir."), false, 17);
            RetroUI.Button(page, "İSTATİSTİK", .515f, .735f, .45f, .08f, () => ShowInfo("KARİYER İSTATİSTİĞİ",
                "Maç: " + session.Career.matches + "\nGol: " + session.Career.goals + "\nKazanç: " + session.Career.coins +
                "\nTakım güveni: %" + session.Career.trust), false, 17);
            RetroUI.Bevel(page, "Career line", .035f, .85f, .93f, .08f, RetroUI.Surface);
            RetroUI.Label(page, "MAÇ " + session.Career.matches + "    GOL " + session.Career.goals + "    KASA " + session.Career.coins,
                .055f, .86f, .89f, .06f, 17);
            RetroUI.Label(page, "2 POZİSYON · TEK FORVET", .035f, .95f, .93f, .025f, 14, RetroUI.Muted);
        }

        private void MatchScreen()
        {
            RetroUI.Bevel(page, "Score", .025f, .015f, .95f, .072f, RetroUI.Surface);
            RetroUI.Panel(page, "Home", .035f, .025f, .28f, .052f, RetroUI.Home);
            RetroUI.Label(page, "MARTI", .035f, .025f, .28f, .052f, 21);
            RetroUI.Label(page, session.Goals + " - 0", .32f, .025f, .21f, .052f, 24);
            RetroUI.Panel(page, "Away", .54f, .025f, .28f, .052f, RetroUI.Away);
            RetroUI.Label(page, "ATLAS", .54f, .025f, .28f, .052f, 21);
            RetroUI.Button(page, "II", .84f, .018f, .125f, .066f, Pause);
            RetroUI.Label(page, "POZİSYON " + (session.PositionIndex + 1) + " / 2", .035f, .092f, .60f, .045f, 17,
                RetroUI.Ink, TextAnchor.MiddleLeft);
            timeLabel = RetroUI.Label(page, "", .66f, .092f, .30f, .045f, 17, RetroUI.Action);
            var rect = RetroUI.Rect("Pitch", page, .025f, .145f, .95f, .70f);
            rect.gameObject.AddComponent<RectMask2D>();
            var art = RetroUI.Rect("Retro pitch art", rect, 0, 0, 1, 1);
            pitch = art.gameObject.AddComponent<PitchGraphic>();
            pitch.Session = session;
            pitch.CanAim = () => !suspended && session.Phase == MatchPhase.Aiming;
            pitch.AnimationPaused = () => suspended;
            pitch.Shoot = pull => {
                if (session.Fire(pull)) { Save(); Render(); }
                else if (instruction && session.Shot != null) instruction.text = session.Shot.Reason;
            };
            RetroUI.Bevel(page, "Control strip", .025f, .86f, .95f, .125f, RetroUI.Surface);
            if (session.Phase == MatchPhase.ShotResult)
            {
                instruction = RetroUI.Label(page, ResultText(), .05f, .865f, .90f, .05f, 16);
                RetroUI.Button(page, session.PositionIndex == 0 ? "SONRAKİ POZİSYON" : "MAÇ ÖZETİ", .06f, .917f, .88f, .062f,
                    () => { if (session.ContinuePosition()) { Save(); Render(); } }, true, 18);
            }
            else
            {
                instruction = RetroUI.Label(page, session.Phase == MatchPhase.Aiming ? "Çek, nişan al, bırak" : "Top oyunda...",
                    .04f, .865f, .92f, .055f, 21);
                powerLabel = RetroUI.Label(page, "GÜÇ 0%", .05f, .925f, .31f, .04f, 15, RetroUI.Action);
                var track = RetroUI.Panel(page, "Power track", .40f, .933f, .50f, .022f, RetroUI.Background);
                powerFill = RetroUI.Panel(track.transform, "Power fill", 0, 0, 0, 1, RetroUI.Action);
            }
        }

        private string ResultText()
        {
            if (session.Shot != null) return session.Shot.Reason;
            switch (session.LastOutcome)
            {
                case ShotOutcome.Goal: return "Gol!";
                case ShotOutcome.Saved: return "Kaleci kurtardı.";
                case ShotOutcome.Wide: return "Top dışarı çıktı: aut.";
                default: return "Pozisyon süresi doldu.";
            }
        }

        private void SummaryScreen()
        {
            Title("MAÇ ÖZETİ");
            RetroUI.Bevel(page, "Result", .04f, .15f, .92f, .25f, RetroUI.Surface);
            RetroUI.Label(page, "MARTI " + session.Goals + " - 0 ATLAS", .07f, .18f, .86f, .10f, 30, RetroUI.Action);
            RetroUI.Label(page, "2 POZİSYON · " + session.Goals + " GOL", .07f, .30f, .86f, .06f, 22);
            RetroUI.Label(page, session.Goals > 0 ? "Takımını öne taşıdın!" : "Maç golsüz bitti. Bir sonraki şutta köşeleri dene.",
                .07f, .46f, .86f, .12f, 23);
            RetroUI.Label(page, "Maç kazancı: " + session.MatchReward + "\nRöportajdan sonra kasaya eklenir.",
                .07f, .61f, .86f, .12f, 21, RetroUI.Muted);
            RetroUI.Button(page, "RÖPORTAJA GEÇ", .05f, .82f, .90f, .10f, () => {
                if (session.OpenInterview()) { Save(); Render(); }
            }, true, 23);
        }

        private void InterviewScreen()
        {
            Title("MAÇ SONU RÖPORTAJI");
            RetroUI.Bevel(page, "Question", .04f, .15f, .92f, .25f, RetroUI.Surface);
            RetroUI.Label(page, session.Goals > 0 ? session.Goals + " gol attın. Bu performansı nasıl değerlendiriyorsun?" :
                "Bugün gol gelmedi. Bir sonraki maç için ne söylemek istersin?", .08f, .18f, .84f, .18f, 25);
            RetroUI.Button(page, session.Goals > 0 ? "Takım arkadaşlarımın payı büyük.\nTakım güveni +4" :
                "Takım olarak çalışmaya devam.\nTakım güveni +4", .05f, .48f, .90f, .16f, () => Finish(true), true, 21);
            RetroUI.Button(page, "Sponsor desteği için teşekkürler.\nEk kazanç +75", .05f, .69f, .90f, .16f,
                () => Finish(false), false, 21);
        }

        private void Finish(bool team)
        {
            if (!session.FinishInterview(team)) return;
            Save(); Render();
        }

        private void Pause()
        {
            if (suspended) return;
            suspended = true;
            if (pitch) pitch.CancelAim();
            Save();
            ShowInfo("DURAKLATILDI", "Hazır olduğunda devam et.\n\nOyun kapanırsa tamamlanmayan şut başlangıcından açılır.", true);
        }

        private void ShowInfo(string title, string body, bool resume = false)
        {
            if (session != null && (session.Phase == MatchPhase.Aiming || session.Phase == MatchPhase.Flight))
            {
                suspended = true;
                resume = true;
                if (pitch) pitch.CancelAim();
            }
            if (overlay) Destroy(overlay.gameObject);
            overlay = RetroUI.Rect("Dialog", safeRoot, 0, 0, 1, 1);
            RetroUI.Panel(overlay, "Shield", 0, 0, 1, 1, new Color(0, 0, 0, .82f));
            RetroUI.Bevel(overlay, "Dialog panel", .04f, .14f, .92f, .72f, RetroUI.Surface);
            RetroUI.Label(overlay, title, .08f, .18f, .84f, .09f, 25, RetroUI.Action);
            RetroUI.Label(overlay, body, .10f, .30f, .80f, .37f, 21);
            RetroUI.Button(overlay, resume ? "DEVAM ET" : "TAMAM", .12f, .73f, .76f, .085f, () => {
                Destroy(overlay.gameObject); overlay = null;
                if (resume) suspended = false;
            }, true);
        }

        private void Save()
        {
            if (!saves.Save(session)) ShowInfo("KAYIT", saves.Notice, suspended);
        }

        private void OnApplicationPause(bool pause) { if (pause) Suspend(); }
        private void OnApplicationFocus(bool focus) { if (!focus) Suspend(); }
        private void Suspend()
        {
            if (session == null || saves == null) return;
            if (session.Phase == MatchPhase.Aiming || session.Phase == MatchPhase.Flight) Pause();
            else Save();
        }
        private void OnApplicationQuit() { if (session != null && saves != null) saves.Save(session); }
    }
}
