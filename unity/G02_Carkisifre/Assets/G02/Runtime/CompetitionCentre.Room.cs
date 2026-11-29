using System;
using System.Net;
using System.Net.Sockets;
using UnityEngine;
using UnityEngine.UI;
namespace G02
{
    public sealed partial class CompetitionCentre
    {
        private FriendRoomServer roomServer;private FriendRoomClient roomClient;private RoomState roomState;
        private string roomHost="127.0.0.1",roomCode="",roomDraft="",roomNotice="Aynı Wi-Fi / yerel ağ · Port 47702";
        private long roomSequence;private float heartbeat;private string roomDrawKey="";private bool roomBackground,previousBackground;
        private RectTransform roomWheel;private float roomSpinShown;
        private void CloseRoom(){if(roomClient!=null)roomClient.Dispose();if(roomServer!=null)roomServer.Dispose();roomClient=null;roomServer=null;roomState=null;roomSequence=0;if(roomBackground){Application.runInBackground=previousBackground;roomBackground=false;}}
        private void KeepRoomActive(){if(roomBackground)return;previousBackground=Application.runInBackground;Application.runInBackground=true;roomBackground=true;}
        private void HostRoom()
        {
            CloseRoom();try{roomServer=new FriendRoomServer();roomCode=roomServer.Code;roomHost="127.0.0.1";JoinRoom(false);}catch(SocketException){roomNotice="Oda açılamadı. Port kullanımda olabilir.";}Draw();
        }
        private void JoinRoom(bool close=true)
        {
            if(close){CloseRoom();roomSequence=0;}
            if(String.IsNullOrWhiteSpace(roomHost)||roomCode.Length!=6){roomNotice="IP adresi ve 6 karakterli oda kodu gerekli.";Draw();return;}
            KeepRoomActive();roomClient=new FriendRoomClient();roomClient.Connect(roomHost,47702,roomCode.Trim().ToUpperInvariant());roomNotice="Bağlanıyor…";Draw();
        }
        private void ReconnectRoom()
        {
            if(roomClient==null)return;string token=roomClient.Token;roomClient.Dispose();roomClient=new FriendRoomClient{Token=token};roomClient.Connect(roomHost,47702,roomCode);roomNotice="Yeniden bağlanıyor…";
        }
        private void UpdateRoom()
        {
            if(roomServer!=null)roomServer.Tick(Time.unscaledDeltaTime);
            if(roomClient==null)return;
            heartbeat+=Time.unscaledDeltaTime;if(heartbeat>5){heartbeat=0;roomClient.Send(new RoomRequest{ping=true});}
            RoomState state;while(roomClient.States.TryDequeue(out state)){roomState=state;roomNotice=state.notice;roomSpinShown=state.spin;}
            if(roomClient.Error!=null)roomNotice=roomClient.Error;
            if(ScreenState!=CentreScreen.Room)return;
            string key=roomNotice+"|"+(roomState==null?"":roomState.playing+"|"+roomState.phase+"|"+roomState.board+"|"+roomState.actor+"|"+roomState.occupied+"|"+roomState.round);
            if(key!=roomDrawKey){roomDrawKey=key;Draw();}
            if(roomWheel!=null&&roomState!=null&&roomState.phase==(int)Phase.Spinning){roomSpinShown=Mathf.Min(1,roomSpinShown+Time.unscaledDeltaTime/GamePacing.SpinSeconds);roomWheel.localRotation=Quaternion.Euler(0,0,(1-Mathf.Pow(1-roomSpinShown,3))*(GamePacing.SpinDegrees+Wheel.CenterAngle(roomState.slice)));}
        }
        private void RoomCommand(MatchAction action,char letter='\0')
        {
            if(roomClient==null||roomState==null)return;
            roomClient.Send(new RoomRequest{round=roomState.round,turn=roomState.turn,sequence=++roomSequence,action=(int)action,letter=letter=='\0'?null:letter.ToString(),text=roomDraft});if(action==MatchAction.Submit)roomDraft="";
        }
        private void RoomInput(string label,string value,float y,Action<string> changed)
        {
            var box=Box(label,24,y,lastWidth-48,52,MatchTheme.Surface,MatchTheme.Background,MatchTheme.Edge,12);
            var input=box.gameObject.AddComponent<UnityEngine.UI.InputField>();var target=box.GetComponent<StudioPanel>();target.raycastTarget=true;input.targetGraphic=target;input.textComponent=TextAt(box,"",12,0,lastWidth-72,52,20,MatchTheme.Text,false,TextAnchor.MiddleLeft);input.text=value;input.characterLimit=180;input.onValueChanged.AddListener(v=>changed(v));
            var placeholder=TextAt(box,label,12,0,lastWidth-72,52,18,MatchTheme.Muted,false,TextAnchor.MiddleLeft);input.placeholder=placeholder;input.ForceLabelUpdate();
        }
        private void DrawRoomWheel(float width)
        {
            const float diameter = 200f;
            const float top = 520f;
            float center = width * .5f;
            roomWheel = Node("Room Live Wheel", content);
            Place(roomWheel, center, top + diameter * .5f, diameter, diameter);
            roomWheel.pivot = Vector2.one * .5f;
            var wheel = roomWheel.gameObject.AddComponent<WheelGraphic>();
            wheel.CasinoStyle = true;
            wheel.raycastTarget = false;

            roomWheel.gameObject.AddComponent<HorizontalWheelLabels>().Configure(bold);

            float hubSize = diameter * (SapphireWheelArtwork.Hub!=null?SapphireWheelArtwork.HubDiameter:.38f);
            var hub = Node("Room Wheel Hub", content);
            Place(hub, center - hubSize * .5f, top + (diameter - hubSize) * .5f, hubSize, hubSize);
            hub.gameObject.AddComponent<WheelHubGraphic>().raycastTarget = false;

            var pointer = Node("Room Wheel Pointer", content);
            Place(pointer, center - 12, top - 6, 24, 30);
            var symbol = pointer.gameObject.AddComponent<StudioSymbol>();
            symbol.Kind = StudioSymbol.Shape.Pointer;
            symbol.color = StudioTheme.Hex("D7E3EF");
            symbol.raycastTarget = false;
            if(SapphireWheelArtwork.AddPointer(content,center-diameter*.5f,top,diameter))symbol.enabled=false;
        }
        private void DrawRoom(float w,float h)
        {
            Header(w,false);TextAt(content,"ARKADAŞ ODASI · DENEME",24,128,w-48,36,19,MatchTheme.Lavender,true);
            var outer=content;var viewport=Node("Room Scroll View",outer);Place(viewport,0,170,w,h-280);viewport.gameObject.AddComponent<RectMask2D>();var hit=viewport.gameObject.AddComponent<Image>();hit.color=Color.clear;
            var body=Node("Room Scroll Content",viewport);Place(body,0,0,w,660);var scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.viewport=viewport;scroll.content=body;scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;
            content=body;
            if(roomState==null||!roomState.playing){
                TextAt(content,"Aynı ağdaki arkadaşınla 3 tur yarış.\nBoş koltukları botlar doldurur.",24,180,w-48,64,18,MatchTheme.Text);
                if(roomClient==null){RoomInput("Bilgisayarın yerel IP adresi",roomHost,264,v=>roomHost=v);RoomInput("6 karakterli oda kodu",roomCode,330,v=>roomCode=v);ActionButton("ODA OLUŞTUR",24,412,w-48,58,HostRoom,true,23);ActionButton("ODAYA KATIL",24,488,w-48,58,()=>JoinRoom(),false,23);}
                else{
                    string ip="";if(roomServer!=null)try{foreach(var address in Dns.GetHostAddresses(Dns.GetHostName()))if(address.AddressFamily==AddressFamily.InterNetwork)ip+=address+"  ";}catch(SocketException){}
                    TextAt(content,"Oda kodu: "+roomCode+"\n"+(roomServer!=null?"Ev sahibi IP: "+ip:"Adres: "+roomHost)+"\nOyuncu: "+(roomState==null?0:roomState.occupied)+" / 3",24,270,w-48,132,22,MatchTheme.Text,true);
                    if(roomState!=null&&roomState.seat==0)ActionButton("MAÇI BAŞLAT",24,438,w-48,62,()=>roomClient.Send(new RoomRequest{start=true}),true,23);
                    else TextAt(content,"Ev sahibinin başlatması bekleniyor.",24,440,w-48,50,18,MatchTheme.Muted);
                    ActionButton("Yeniden bağlan",24,510,w-48,52,ReconnectRoom,false,18);
                }
                TextAt(content,roomNotice,24,586,w-48,64,17,MatchTheme.Muted);
            }else{
                var s=roomState;bool mine=s.seat==s.actor;var phase=(Phase)s.phase;
                TextAt(content,"Sen: Oyuncu "+(s.seat+1)+" · Tur "+s.number+" / 3\nSıra: Oyuncu "+(s.actor+1),24,175,w-48,60,19,MatchTheme.Text,true);
                TextAt(content,"Kasa:  "+s.banks[0]+"   /   "+s.banks[1]+"   /   "+s.banks[2]+"\nTur puanı: "+s.points[s.actor],24,240,w-48,54,18,MatchTheme.Mint,true);
                var board=Box("Room Board",24,306,w-48,128,MatchTheme.Raised,MatchTheme.Stage,MatchTheme.Edge,18);TextAt(board,s.category+"\n"+s.board,12,8,w-72,112,22,MatchTheme.Text,true);
                TextAt(content,roomNotice,24,442,w-48,60,16,MatchTheme.Muted);
                if(phase==Phase.Result){ActionButton(s.complete?"YARIŞMA BİTTİ":"YENİ TUR",24,530,w-48,62,()=>{if(!s.complete&&s.seat==0)RoomCommand(MatchAction.NextRound);},true,23);TextAt(content,s.complete?"Kasalar yukarıda. Yeni yarışma için yeni oda aç.":"Yeni turu ev sahibi başlatır.",24,610,w-48,70,18,MatchTheme.Text);}
                else if(mine&&phase==Phase.Decision){ActionButton("Çarkı çevir",24,520,w-48,58,()=>RoomCommand(MatchAction.Spin),true,23).interactable=s.canSpin;ActionButton("Sesli al · 250",24,592,w-48,52,()=>RoomCommand(MatchAction.BuyVowel),false,20).interactable=s.canBuy;ActionButton("Çöz",24,658,(w-60)/2,52,()=>RoomCommand(MatchAction.OpenSolution),false,20);ActionButton("Pas",w/2+6,658,(w-60)/2,52,()=>RoomCommand(MatchAction.Pass),false,20);}
                else if(mine&&phase==Phase.Solution){RoomInput("Çözümünü yaz",roomDraft,526,v=>roomDraft=v);ActionButton("Gönder",24,602,w-48,56,()=>RoomCommand(MatchAction.Submit),true,23);ActionButton("İptal",24,672,w-48,52,()=>RoomCommand(MatchAction.CancelSolution),false,20);}
                else if(mine&&(phase==Phase.Consonant||phase==Phase.Vowel||phase==Phase.Joker)){
                    int n=0;foreach(char c in Turkish.Alphabet){if(phase==Phase.Consonant&&Turkish.IsVowel(c)||phase==Phase.Vowel&&!Turkish.IsVowel(c))continue;char selected=c;float cw=(w-98)/6;var button=ActionButton(c.ToString(),24+(n%6)*(cw+10),520+(n/6)*56,cw,48,()=>RoomCommand(MatchAction.Guess,selected),false,21);button.interactable=s.used.IndexOf(c)<0;n++;}
                }else if(phase==Phase.Spinning)DrawRoomWheel(w);
                else TextAt(content,"Rakibin oynuyor…",24,540,w-48,80,26,MatchTheme.Lavender,true);
                if(roomClient.Error!=null)ActionButton("Yeniden bağlan",24,754,w-48,50,ReconnectRoom,true,18);
            }
            foreach(Transform child in body)((RectTransform)child).anchoredPosition+=new Vector2(0,170);
            content=outer;
            ActionButton("Odadan çık",24,h-90,w-48,54,()=>{CloseRoom();Show(CentreScreen.Lobby);},false,21);
        }
    }
}
