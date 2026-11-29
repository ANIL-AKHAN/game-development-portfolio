using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MetroDrift
{
    public partial class MetroGame : MonoBehaviour
    {
        public MetroRoute route;
        public MetroPresentation presentation;
        public RectTransform safeArea;
        public Text scoreText, chipsText, journeyText, powerText, titleText, messageText, actionText;
        public Text stationText,pickupText;
        public GameObject menu;
        public Button actionButton, pauseButton;
        public GameObject powerChoice;
        public Text powerChoiceDistance;
        public Button[] powerButtons = Array.Empty<Button>();
        public Slider progress;
        public MetroRun Run { get; private set; }
        public int Best { get; private set; }
        public int Wallet { get; private set; }
        public bool QaMode { get; set; }
        const float Step = 1f/120;
        const string SaveKey = "MetroDrift.Unity.v1";
        float accumulator, countdown;
        Vector2 pointerStart;
        int finger = -1;
        bool consumed;
        Rect lastSafe;
        CanvasScaler uiScaler;
        int uiWidth,uiHeight;
        string pickupNotice="";
        float pickupUntil;
        [Serializable] class SaveData { public int best, wallet; public string lastRun; }
        SaveData save = new SaveData();
        void Awake()
        {
            uiScaler=safeArea.GetComponentInParent<CanvasScaler>();UpdateCanvasScale();
            if(PlayerPrefs.HasKey(SaveKey))try{var data=JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(SaveKey));if(data!=null&&data.best>=0&&data.wallet>=0)save=data;}catch(Exception){Debug.LogWarning("Metro Drift: geçersiz kayıt; yeni yerel profil kullanılıyor.");}
            Best=save.best;Wallet=save.wallet;Run=new MetroRun(route);
            actionButton.onClick.AddListener(Action);pauseButton.onClick.AddListener(Pause);UpdateUI();
            for (int i = 0; i < powerButtons.Length; i++)
            {
                var power = (PowerKind)i;
                powerButtons[i].onClick.AddListener(() => ChoosePower(power));
                if (Application.isMobilePlatform)
                {
                    var key = powerButtons[i].transform.Find("Keyboard shortcut area");
                    if (key) key.gameObject.SetActive(false);
                }
            }
            InitializeProduct();
        }
        public void StartRun(){CancelCityFeedback();HoldManualEnd(true);if(Product)Product.LegacyStarted();Run=new MetroRun(route);Run.Phase=RunPhase.Running;accumulator=0;finger=-1;consumed=false;pickupUntil=0;pickupNotice="";SnapshotMoveStyle();presentation.ResetRun();BeginGhost();UpdateUI();}
        public void Pause(){if(Run.Phase!=RunPhase.Running&&Run.Phase!=RunPhase.Countdown)return;CancelCityFeedback();HoldManualEnd(true);Run.Phase=RunPhase.Paused;finger=-1;accumulator=0;UpdateUI();}
        public void Action()
        {
            if(Run.Mode==MetroMode.Training&&Run.Phase==RunPhase.Result)
            {if(Product)Product.StartTraining(Product.SelectedTrainingLesson);UpdateUI();return;}
            if(Run.Phase==RunPhase.Paused){countdown=3;Run.Phase=RunPhase.Countdown;}
            else if(Run.Phase!=RunPhase.Countdown&&Run.Phase!=RunPhase.PowerChoice)StartRun();
            UpdateUI();
        }
        public void Move(int direction)=>Run.Move(direction);
        public void Jump(){if(!Run.Jump())Run.TryCity180();}
        public void Duck()=>Run.Duck();
        public void ChoosePower(PowerKind power)
        {
            if (!Run.SelectPower(power)) return;
            pickupNotice = new[] { "MIKNATIS · Yakın çipleri çeker", "×2 ÇİP · Her çip iki değerinde", "KALKAN · Bir darbeyi karşılar" }[(int)power];
            pickupUntil = Run.Time + 2;
            finger = -1;
            accumulator = 0;
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            UpdateUI();
        }
        void OnApplicationFocus(bool focus){if(!focus&&Run!=null)Pause();}
        void OnApplicationPause(bool paused){if(paused&&Run!=null)Pause();}
        void Update()
        {
            UpdateCanvasScale();
            if(!QaMode){ReadInput();accumulator+=Mathf.Min(Time.unscaledDeltaTime,.1f);while(accumulator>=Step){accumulator-=Step;Advance(Step);}}
            if(Screen.safeArea!=lastSafe){lastSafe=Screen.safeArea;safeArea.anchorMin=lastSafe.min/new Vector2(Screen.width,Screen.height);safeArea.anchorMax=lastSafe.max/new Vector2(Screen.width,Screen.height);safeArea.offsetMin=safeArea.offsetMax=Vector2.zero;}
            presentation.Sync(Run);SyncGhostAfterPresentation();UpdateUI();
        }
        void UpdateCanvasScale()
        {
            if(!uiScaler||uiWidth==Screen.width&&uiHeight==Screen.height)return;
            uiWidth=Screen.width;uiHeight=Screen.height;
            // Keep touch height when a resizable desktop window becomes landscape.
            // Portrait mobile retains the original width-based layout.
            uiScaler.matchWidthOrHeight=uiWidth>uiHeight||uiWidth/(float)Mathf.Max(1,uiHeight)>.52f?1:0;
        }
        public void Advance(float dt)
        {
            if(Run.Phase==RunPhase.Countdown){countdown-=dt;if(countdown<=0)Run.Phase=RunPhase.Running;return;}
            int before=Run.Chips,magnet=Run.Pickups[0],doublePower=Run.Pickups[1],shieldPower=Run.Pickups[2],blocks=Run.ShieldBlocks;
            var previousPhase = Run.Phase;
            Run.Step(dt);
            if(previousPhase!=Run.Phase&&(Run.Phase==RunPhase.PowerChoice||Run.Phase==RunPhase.Result))CancelCityFeedback();
            if (previousPhase == RunPhase.Running && Run.Phase == RunPhase.PowerChoice)
            {
                HoldManualEnd(true);
                finger = -1;
                UpdateUI();
            }
            if(Run.Chips>before){pickupNotice=$"+{Run.Chips-before} ÇİP"+(Run.Effects[1]>0?"  ×2":"");pickupUntil=Run.Time+.65f;}
            if(Run.Pickups[0]>magnet){pickupNotice="MIKNATIS · Yakın çipleri çeker";pickupUntil=Run.Time+2;}
            if(Run.Pickups[1]>doublePower){pickupNotice="×2 ÇİP · Her çip iki değerinde";pickupUntil=Run.Time+2;}
            if(Run.Pickups[2]>shieldPower){pickupNotice="KALKAN · Bir darbeyi karşılar";pickupUntil=Run.Time+2;}
            if(Run.ShieldBlocks>blocks){pickupNotice="KALKAN DARBEYİ KARŞILADI";pickupUntil=Run.Time+1.5f;}
            if(Run.Phase==RunPhase.Result&&!Run.Paid)Settle();
        }
        void Settle()
        {
            if(SettleProduct())return;
            Run.Paid=true;if(QaMode)return;if(save.lastRun==Run.Id)return;
            save.best=Mathf.Max(save.best,Run.Score);save.wallet+=Run.Chips;save.lastRun=Run.Id;Best=save.best;Wallet=save.wallet;
            PlayerPrefs.SetString(SaveKey,JsonUtility.ToJson(save));PlayerPrefs.Save();
        }
        void ReadInput()
        {
            if(Run.Mode==MetroMode.Training&&Run.Phase==RunPhase.Result&&Product&&Product.CurrentPage=="TrainingResult")
            {
                if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.Space))Action();
                return;
            }
            if (Run.Phase == RunPhase.PowerChoice)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) ChoosePower(PowerKind.Magnet);
                else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) ChoosePower(PowerKind.Double);
                else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) ChoosePower(PowerKind.Shield);
                return;
            }
            if(Input.GetKeyDown(KeyCode.Escape))Pause();if(Run.Phase!=RunPhase.Running)return;
            if(Input.GetKeyDown(KeyCode.LeftArrow)||Input.GetKeyDown(KeyCode.A))Move(-1);
            if(Input.GetKeyDown(KeyCode.RightArrow)||Input.GetKeyDown(KeyCode.D))Move(1);
            if(Input.GetKeyDown(KeyCode.UpArrow)||Input.GetKeyDown(KeyCode.W)||Input.GetKeyDown(KeyCode.Space))Jump();
            if(Input.GetKeyDown(KeyCode.DownArrow)||Input.GetKeyDown(KeyCode.S))Duck();
            ReadManualKey();
            if(Input.touchCount>0){foreach(var t in Input.touches){
                if(t.phase==TouchPhase.Began&&finger==-1&&!EventSystem.current.IsPointerOverGameObject(t.fingerId)){finger=t.fingerId;pointerStart=t.position;consumed=false;HoldManualBegin(t.position,false);}
                if(t.fingerId!=finger)continue;
                if(t.phase==TouchPhase.Moved||t.phase==TouchPhase.Stationary){HoldManualUpdate(t.position);if(t.phase==TouchPhase.Moved)Swipe(t.position);}
                if(t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled){HoldManualEnd(t.phase==TouchPhase.Canceled);finger=-1;}
            }}else{
                if(Input.GetMouseButtonDown(0)&&!EventSystem.current.IsPointerOverGameObject()){finger=-2;pointerStart=Input.mousePosition;consumed=false;HoldManualBegin(Input.mousePosition,false);}
                if(finger==-2&&Input.GetMouseButton(0)){HoldManualUpdate(Input.mousePosition);Swipe(Input.mousePosition);}if(Input.GetMouseButtonUp(0)){HoldManualEnd();finger=-1;}
            }
        }
        void Swipe(Vector2 position){if(consumed)return;Vector2 d=position-pointerStart;float threshold=Screen.width*.065f;if(Mathf.Max(Mathf.Abs(d.x),Mathf.Abs(d.y))<threshold)return;
            if(Mathf.Abs(d.x)>Mathf.Abs(d.y)*1.2f){consumed=true;Move(d.x<0?-1:1);}else if(Mathf.Abs(d.y)>Mathf.Abs(d.x)*1.2f){consumed=true;if(d.y>0)Jump();else Duck();}}
        void UpdateUI()
        {
            scoreText.text=Run.Score.ToString();
            chipsText.text=Run.Chips.ToString();
            bool nextChoice = Run.ChoicesMade < route.powerDistances.Length;
            if (presentation.neonTheme && nextChoice)
            {
                float checkpoint = route.powerDistances[Run.ChoicesMade];
                float previous = Run.ChoicesMade > 0 ? route.powerDistances[Run.ChoicesMade - 1] : 0;
                journeyText.text = $"GÜÇ SEÇİMİNE\n{Mathf.CeilToInt(checkpoint-Run.Distance)} m";
                progress.value = Mathf.InverseLerp(previous, checkpoint, Run.Distance);
            }
            else
            {
                journeyText.text=$"BİTİŞE {Mathf.CeilToInt(route.finish-Run.Distance)} m";
                progress.value=Run.Distance/route.finish;
            }
            string[] names={"MIKNATIS","×2 ÇİP","KALKAN · 1 DARBE"},colors={"#F17EB9","#FFE184","#6FE9EF"};string powers="";for(int i=0;i<3;i++)if(Run.Effects[i]>0)powers+=$"<color={colors[i]}>{names[i]}  {Mathf.CeilToInt(Run.Effects[i])} sn</color>   ";powerText.supportRichText=true;powerText.text=powers;powerText.transform.parent.gameObject.SetActive(powers.Length>0);
            if(stationText&&presentation.stationFlow){int current=presentation.stationFlow.CurrentStation(Run.Distance);stationText.text=route.stations[current].ToUpper()+"  /  "+(current+1<route.stations.Length?$"{route.stations[current+1]} · {Mathf.CeilToInt((current+1)*route.stationLength-Run.Distance)} m":"SON PERON");}
            if(pickupText)pickupText.text=Run.Time<pickupUntil?pickupNotice:"";
            bool choosing = Run.Phase == RunPhase.PowerChoice;
            if (powerChoice)
            {
                powerChoice.SetActive(choosing);
                if (choosing) powerChoiceDistance.text = $"{Mathf.RoundToInt(Run.Distance)} m";
            }
            menu.SetActive(Run.Phase!=RunPhase.Running && !choosing);pauseButton.gameObject.SetActive(Run.Phase==RunPhase.Running);
            actionButton.gameObject.SetActive(Run.Phase!=RunPhase.Countdown);
            switch(Run.Phase){
                case RunPhase.Ready:
                    titleText.text="METRO\nDRIFT.";
                    string controls = Application.isMobilePlatform
                        ? "Yana kaydır  ·  Şerit değiştir\nYukarı kaydır  ·  Zıpla\nAşağı kaydır  ·  Eğil"
                        : "← → / A D  ·  Şerit değiştir\n↑ / W / Boşluk  ·  Zıpla\n↓ / S  ·  Eğil";
                    string routeLabel = presentation.neonTheme ? "NEON TÜNEL / 360 METRE" : "M4 / DÖRT DURAKLIK OYUN ROTASI";
                    messageText.text=routeLabel+"\n\n"+controls+"\n\nKontrol noktalarında bir güç seç.\nYerel rekor: "+Best;
                    actionText.text="KOŞUYA BAŞLA →";
                    break;
                case RunPhase.Paused:titleText.text="AKIŞ BEKLEYEBİLİR";messageText.text="Koşu duraklatıldı.\nDevam etmeden önce üç saniyen var.";actionText.text="DEVAM ET →";break;
                case RunPhase.Countdown:titleText.text=Mathf.Max(1,Mathf.CeilToInt(countdown)).ToString();messageText.text="HAZIR OL";break;
                case RunPhase.Result:titleText.text=Run.Won?"AKIŞI YAKALADIN.":"BİR KOŞU DAHA?";messageText.text=$"{Run.Reason}\n\nSkor {Run.Score}  /  {Mathf.FloorToInt(Run.Distance)} m\n+{Run.Chips} çip\nYerel rekor {Best} · Cüzdan {Wallet}";actionText.text="YENİDEN KOŞ →";break;
            }
            if(Product)Product.Render();
        }
    }
}
