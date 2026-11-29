using System;
using System.Collections.Generic;
namespace G02
{
    [Serializable] public sealed class CareerRecord
    {
        public string matchId,completedUtc;public int result,roundsSolved,finalBonus,newBadges;
        public long bank,xpBefore,xpAfter;public int Award{get{return (int)(xpAfter-xpBefore);}}
    }
    [Serializable] public sealed class CareerData
    {
        public int schema=1,avatar,completed,wins,ties,roundsSolved,finalsWon;
        public string name="YARIŞMACI";public long xp,bestBank;
        public List<CareerRecord> records=new List<CareerRecord>();
    }
    public sealed class CareerProgress
    {
        public static readonly string[] Titles={"Çaylak","Yarışmacı","Stüdyo Yıldızı","Finalist","Şampiyon"};
        public static readonly string[] Badges={"İlk Zafer","Tur Ustası","Final Ustası","10 Galibiyet","Rekor Kasa","Şampiyon"};
        public static readonly string[] BadgeGoals={"İlk maçını kazan.","10 turu doğru çöz.","İlk finalini kazan.","10 maç kazan.","Ana maç kasanda 10.000 puana ulaş.","5. seviyeye ulaş."};
        public CareerData Data{get;private set;}
        private readonly HashSet<string> processed=new HashSet<string>();
        public CareerProgress():this(new CareerData()){}
        public CareerProgress(CareerData data)
        {
            string normalized;
            if(data==null||data.schema!=1||!ValidName(data.name,out normalized)||data.avatar<0||data.avatar>3||data.xp<0||data.bestBank<0||data.completed<0||data.wins<0||data.ties<0||data.wins+data.ties>data.completed||data.roundsSolved<0||data.finalsWon<0||data.finalsWon>data.completed||data.records==null||data.records.Count!=data.completed)throw new ArgumentException("Profil kaydı geçersiz.");
            Data=new CareerData{name=normalized,avatar=data.avatar,xp=data.xp,bestBank=data.bestBank,completed=data.completed,wins=data.wins,ties=data.ties,roundsSolved=data.roundsSolved,finalsWon=data.finalsWon};
            long totalXp=0,best=0;int wins=0,ties=0,rounds=0,finals=0;
            foreach(var r in data.records){Guid id;if(r==null||!Guid.TryParse(r.matchId,out id)||id==Guid.Empty||!processed.Add(id.ToString())||r.bank<0||r.roundsSolved<0||r.roundsSolved>3||r.result<0||r.result>2||r.finalBonus!=0&&r.finalBonus!=500||r.xpBefore!=totalXp||r.xpAfter-r.xpBefore!=30+(r.result==1?50:0)+(r.finalBonus>0?20:0)||r.newBadges<0||r.newBadges>63)throw new ArgumentException("Kariyer geçmişi geçersiz.");
                Data.records.Add(new CareerRecord{matchId=id.ToString(),completedUtc=r.completedUtc,result=r.result,roundsSolved=r.roundsSolved,finalBonus=r.finalBonus,bank=r.bank,xpBefore=r.xpBefore,xpAfter=r.xpAfter,newBadges=r.newBadges});totalXp=r.xpAfter;best=Math.Max(best,r.bank);if(r.result==1)wins++;if(r.result==2)ties++;rounds+=r.roundsSolved;if(r.finalBonus>0)finals++;
            }
            if(totalXp!=data.xp||best!=data.bestBank||wins!=data.wins||ties!=data.ties||rounds!=data.roundsSolved||finals!=data.finalsWon)throw new ArgumentException("Kariyer toplamları uyuşmuyor.");
        }
        public CareerProgress Copy(){return new CareerProgress(Data);}
        public static bool ValidName(string value,out string normalized)
        {try{normalized=Turkish.Normalize(value);}catch(ArgumentException){normalized="";return false;}if(normalized.Length<2||normalized.Length>16)return false;foreach(char c in normalized)if(!Turkish.IsLetter(c)&&(c<'0'||c>'9')&&c!=' ')return false;return true;}
        public bool Edit(string name,int avatar){string normalized;if(!ValidName(name,out normalized)||avatar<0||avatar>3)return false;Data.name=normalized;Data.avatar=avatar;return true;}
        public int Level{get{return LevelAt(Data.xp);}}
        public static int LevelAt(long xp){return (int)Math.Min(5,xp/500+1);}
        public int BadgeMask{get{int m=0;if(Data.wins>=1)m|=1;if(Data.roundsSolved>=10)m|=2;if(Data.finalsWon>=1)m|=4;if(Data.wins>=10)m|=8;if(Data.bestBank>=10000)m|=16;if(Level==5)m|=32;return m;}}
        public CareerRecord Find(Guid id){return Data.records.Find(r=>r.matchId==id.ToString());}
        public CareerRecord Complete(MatchController match,string completedUtc)
        {
            if(match==null||match.Stopped||!match.Session.MatchComplete)return null;
            match.PrepareFinal();if(match.Final!=null&&match.Final.State!=FinalPhase.Result)return null;
            var previous=Find(match.MatchId);if(previous!=null)return previous;
            int before=BadgeMask;long bank=match.Session.PlayerBank(0),best=match.Session.PlayerBank(match.Ranking()[0]);
            bool tied=bank==best&&(match.Session.PlayerBank(1)==bank||match.Session.PlayerBank(2)==bank);
            int result=bank<best?0:tied?2:1;int bonus=match.Final!=null&&match.Final.Finalist==0?match.Final.Bonus:0;
            var receipt=new CareerRecord{matchId=match.MatchId.ToString(),completedUtc=completedUtc,result=result,roundsSolved=match.HumanSolvedRounds,bank=bank,finalBonus=bonus,xpBefore=Data.xp};
            checked{Data.xp+=30+(result==1?50:0)+(bonus>0?20:0);Data.completed++;Data.roundsSolved+=receipt.roundsSolved;if(result==1)Data.wins++;if(result==2)Data.ties++;if(bonus>0)Data.finalsWon++;}
            Data.bestBank=Math.Max(Data.bestBank,bank);receipt.xpAfter=Data.xp;receipt.newBadges=BadgeMask&~before;Data.records.Add(receipt);processed.Add(receipt.matchId);return receipt;
        }
    }
    public sealed partial class MatchController
    {
        private int humanRoundWinMask;
        private void ObserveRoundResult(){if(Session.State==Phase.Result&&Session.Won&&Session.CurrentPlayer==0)humanRoundWinMask|=1<<(Session.RoundNumber-1);}
        public int HumanSolvedRounds{get{ObserveRoundResult();int n=0;for(int i=0;i<3;i++)if((humanRoundWinMask&(1<<i))!=0)n++;return n;}}
    }
}
