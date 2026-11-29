using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using UnityEngine;
namespace G02
{
    [Serializable] public sealed class RoomRequest {public string code,token,round,text,letter;public int action,turn;public long sequence;public bool join,start,ping;}
    // Only public presentation data crosses the wire. Never serialize MatchController/Snapshot.
    [Serializable] public sealed class RoomState
    {
        public string token,code,round,board,category,used,notice;public int seat,actor,turn,number,phase,slice,occupied;
        public bool playing,canSpin,canBuy,complete,accepted;public long[] banks,points;public float spin;
    }
    internal sealed class RoomPeer:IDisposable
    {
        public TcpClient socket;public StreamWriter writer;public int seat=-1;public string token;public volatile bool connected=true;
        public void Dispose(){connected=false;try{socket.Close();}catch(IOException){}}
        public void Send(RoomState state){try{writer.WriteLine(JsonUtility.ToJson(state));}catch(Exception e)when(e is IOException||e is ObjectDisposedException){Dispose();}}
    }
    public sealed class FriendRoomServer:IDisposable
    {
        private readonly TcpListener listener;private readonly ConcurrentQueue<Tuple<RoomPeer,RoomRequest>> requests=new ConcurrentQueue<Tuple<RoomPeer,RoomRequest>>();
        private readonly List<RoomPeer> all=new List<RoomPeer>();private readonly RoomPeer[] seats=new RoomPeer[3];private volatile bool closed;private int connections;
        private MatchController match;private float publishClock;private string notice="Oda hazır. Arkadaşını bekle.";
        public readonly string Code;public int Port{get{return ((IPEndPoint)listener.LocalEndpoint).Port;}}
        public MatchController Authority{get{return match;}}
        public FriendRoomServer(int port=47702,bool localOnly=false)
        {
            Code=Secret().Substring(0,6).ToUpperInvariant();listener=new TcpListener(localOnly?IPAddress.Loopback:IPAddress.Any,port);listener.Start(3);
            new Thread(Accept){IsBackground=true,Name="G02 room accept"}.Start();
        }
        private static string Secret(){var data=new byte[24];using(var rng=RandomNumberGenerator.Create())rng.GetBytes(data);return BitConverter.ToString(data).Replace("-","");}
        internal static string ReadLine(StreamReader reader){var b=new StringBuilder();for(int i=0;i<8192;i++){int c=reader.Read();if(c<0)return null;if(c=='\n')return b.ToString();if(c!='\r')b.Append((char)c);}throw new IOException("Paket sınırı aşıldı.");}
        private void Accept()
        {
            while(!closed){try{var socket=listener.AcceptTcpClient();if(Interlocked.Increment(ref connections)>6){Interlocked.Decrement(ref connections);socket.Close();continue;}socket.NoDelay=true;socket.ReceiveTimeout=30000;socket.SendTimeout=200;var p=new RoomPeer{socket=socket,writer=new StreamWriter(socket.GetStream(),new UTF8Encoding(false)){AutoFlush=true}};lock(all)all.Add(p);new Thread(()=>Receive(p)){IsBackground=true,Name="G02 room receive"}.Start();}catch(SocketException){if(!closed)Thread.Sleep(50);}catch(ObjectDisposedException){break;}}
        }
        private void Receive(RoomPeer peer)
        {
            try{using(var reader=new StreamReader(peer.socket.GetStream(),Encoding.UTF8)){while(!closed&&peer.connected){string line=ReadLine(reader);if(line==null)break;RoomRequest request;try{request=JsonUtility.FromJson<RoomRequest>(line);}catch(ArgumentException){break;}if(request==null)break;if(requests.Count>=96)throw new IOException("Çok fazla bekleyen hamle.");requests.Enqueue(Tuple.Create(peer,request));}}}
            catch(Exception e)when(e is IOException||e is ObjectDisposedException){}finally{peer.Dispose();Interlocked.Decrement(ref connections);}
        }
        public void Tick(float dt)
        {
            if(closed)return;
            Tuple<RoomPeer,RoomRequest> item;int budget=48;
            while(budget-->0&&requests.TryDequeue(out item))Handle(item.Item1,item.Item2);
            if(match!=null){bool disconnected=false;foreach(var p in seats)if(p!=null&&!p.connected)disconnected=true;match.SetPaused(disconnected);if(disconnected)notice="Bağlantı kesildi. Oyuncu yeniden bağlanana kadar maç durdu.";else{notice=match.Session.Message;match.Advance(dt);}}
            publishClock+=dt;if(publishClock<.1f)return;publishClock=0;foreach(var p in seats)if(p!=null&&p.connected)p.Send(PublicState(p,true));
        }
        private void Handle(RoomPeer p,RoomRequest r)
        {
            if(!p.connected)return;
            if (match == null)
            {
                // A guest who leaves the lobby frees their seat. During a match, the seat
                // remains reserved for the same player to reconnect.
                for (int seat = 1; seat < seats.Length; seat++)
                    if (seats[seat] != null && !seats[seat].connected)
                        seats[seat] = null;
            }
            if(r.join){
                if(r.code!=Code){p.Send(new RoomState{notice="Oda kodu yanlış.",seat=-1});p.Dispose();return;}
                if(p.seat>=0)return;
                int seat=-1;
                if(!String.IsNullOrEmpty(r.token))for(int i=0;i<3;i++)if(seats[i]!=null&&seats[i].token==r.token){seat=i;seats[i].Dispose();break;}
                if(seat<0&&match==null)for(int i=0;i<3;i++)if(seats[i]==null){seat=i;break;}
                if(seat<0){p.Send(new RoomState{notice="Oda dolu veya maç başladı.",seat=-1});p.Dispose();return;}
                p.seat=seat;p.token=seats[seat]==null?Secret():seats[seat].token;seats[seat]=p;p.Send(PublicState(p,true));return;
            }
            if(p.seat<0||p.token!=r.token)return;
            if(r.ping)return;
            if(r.start&&p.seat==0&&match==null){int seed=Environment.TickCount;match=new MatchController(PuzzlePack.CreateMatch(seed),seed:seed);for(int i=0;i<3;i++)match.HumanSeats[i]=seats[i]!=null;notice="Maç başladı.";return;}
            bool accepted=false;Guid round;
            if(match!=null&&!match.Paused&&Guid.TryParse(r.round,out round)&&Enum.IsDefined(typeof(MatchAction),r.action)){
                var action=(MatchAction)r.action;
                // Restart is a new room. Next puzzle and wheel always come from authority.
                if(action!=MatchAction.RestartMatch){
                    if(action==MatchAction.NextRound&&p.seat==0&&r.sequence>lastHostSequence&&round==match.Session.RoundId&&r.turn==match.Session.TurnId){accepted=match.Human(action);if(accepted)lastHostSequence=r.sequence;}
                    else if(action!=MatchAction.NextRound)accepted=match.Apply(new MatchCommand{Round=round,Turn=r.turn,Actor=p.seat,Sequence=r.sequence,Action=action,Letter=String.IsNullOrEmpty(r.letter)?'\0':r.letter[0],Text=r.text});
                }
            }
            var state=PublicState(p,accepted);if(!accepted)state.notice="Hamle reddedildi: güncel sıra ve bağlantıyı kontrol et.";p.Send(state);
        }
        private long lastHostSequence;
        private RoomState PublicState(RoomPeer p,bool accepted)
        {
            int occupied=0;foreach(var peer in seats)if(peer!=null&&peer.connected)occupied++;
            var s=new RoomState{seat=p.seat,token=p.token,code=Code,occupied=occupied,notice=notice,playing=match!=null,accepted=accepted};if(match==null)return s;
            var r=match.Session;var view=r.Observe();s.round=r.RoundId.ToString();s.actor=r.CurrentPlayer;s.turn=r.TurnId;s.number=r.RoundNumber;s.phase=(int)r.State;s.slice=r.Slice;s.spin=match.SpinProgress;s.board=r.Board;s.category=r.Puzzle.Category;s.used=view.Used;s.canSpin=r.CanSpin;s.canBuy=r.CanBuyVowel;s.complete=r.MatchComplete;s.banks=new[]{r.PlayerBank(0),r.PlayerBank(1),r.PlayerBank(2)};s.points=new[]{r.PlayerPoints(0),r.PlayerPoints(1),r.PlayerPoints(2)};return s;
        }
        public void Dispose(){if(closed)return;closed=true;listener.Stop();lock(all)foreach(var p in all)p.Dispose();if(match!=null)match.Stop();}
    }
    public sealed class FriendRoomClient:IDisposable
    {
        private TcpClient socket;private StreamWriter writer;private volatile bool closed;
        public readonly ConcurrentQueue<RoomState> States=new ConcurrentQueue<RoomState>();public string Token;public string Error;public bool Connected{get{return socket!=null&&!closed&&socket.Connected;}}
        public void Connect(string host,int port,string code)
        {
            new Thread(()=>{
                try{socket=new TcpClient();var connect=socket.BeginConnect(host,port,null,null);if(!connect.AsyncWaitHandle.WaitOne(4000)){socket.Close();throw new IOException("Bağlantı zaman aşımı.");}socket.EndConnect(connect);if(closed){socket.Close();return;}socket.NoDelay=true;socket.SendTimeout=200;writer=new StreamWriter(socket.GetStream(),new UTF8Encoding(false)){AutoFlush=true};Send(new RoomRequest{join=true,code=code,token=Token});using(var reader=new StreamReader(socket.GetStream(),Encoding.UTF8)){while(!closed){string line=FriendRoomServer.ReadLine(reader);if(line==null)break;var state=JsonUtility.FromJson<RoomState>(line);if(state!=null){Token=state.token??Token;States.Enqueue(state);}}}if(!closed)Error="Bağlantı kapandı.";}
                catch(Exception e)when(e is SocketException||e is IOException||e is ObjectDisposedException||e is ArgumentException){if(!closed)Error="Bağlantı kurulamadı / kesildi.";}
            }){IsBackground=true,Name="G02 room client"}.Start();
        }
        public void Send(RoomRequest r){r.token=Token;try{lock(this){if(writer!=null)writer.WriteLine(JsonUtility.ToJson(r));}}catch(Exception e)when(e is IOException||e is ObjectDisposedException){Error="Gönderilemedi.";}}
        public void Dispose(){closed=true;if(socket!=null)socket.Close();}
    }
}
