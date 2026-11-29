using System;

namespace G03.Modern
{
    public enum RivalStyle { LineKeeper, AngleCloser, Presser }

    [Serializable]
    public sealed class ScenarioFixture
    {
        public string Id = "open-play";
        public int Version = 1, Seed, AwayGoals = 1;
        public WeatherKind Weather;
        public bool SingleOpportunity = true;
    }

    // Versioned content is immutable. Change a definition by publishing a new version,
    // never by changing what a previously saved ID/version resolves to.
    public sealed class ModernScenario
    {
        public readonly string Id, Name, Objective, FailureHint;
        public readonly int Index, Version, Minute, AwayGoals;
        public readonly double ReceiveX, ReceiveZ, IncomingX, IncomingZ, IncomingHeight;
        public readonly double TeammateX, TeammateZ, Defender1X, Defender1Z, Defender2X, Defender2Z;
        public readonly RivalStyle Style;
        public readonly bool IsDefense, AllowRebound, IsWall;
        internal ModernScenario(int index, string id, string name, double rx, double rz, double ix, double iz,
            double ih, double tx, double tz, double d1x, double d1z, double d2x, double d2z, int minute,
            int away, RivalStyle style, string objective, string failureHint, bool rebound, bool defense=false, int version=1)
        {
            Index=index;Id=id;Name=name;ReceiveX=rx;ReceiveZ=rz;IncomingX=ix;IncomingZ=iz;IncomingHeight=ih;
            TeammateX=tx;TeammateZ=tz;Defender1X=d1x;Defender1Z=d1z;Defender2X=d2x;Defender2Z=d2z;
            Minute=minute;AwayGoals=away;Style=style;Objective=objective;FailureHint=failureHint;
            AllowRebound=rebound;IsDefense=defense;Version=version;IsWall=id=="free-kick" || id=="legacy-2" || id=="set-free-kick";
        }
    }

    public static class ModernScenarioCatalog
    {
        private static readonly ModernScenario[] definitions = {
            new ModernScenario(0,"open-play","AÇIK OYUN",0,.08,-.64,.66,.025,-.66,.45,-.56,.62,.64,.76,62,1,RivalStyle.LineKeeper,
                "İlk kontrolü boşluğa al; çerçeveyi bul.","Yönü seç, ardından topun temas noktasına dokun.",false),
            new ModernScenario(1,"narrow-angle","DAR AÇI",.48,.20,-.63,.58,.025,-.52,.51,.30,.52,-.47,.78,74,0,RivalStyle.AngleCloser,
                "Dar açıyı Efe'nin koşusuyla genişlet.","Kaleci yakın köşeyi kapatır; pas veya uzak köşe dene.",true),
            new ModernScenario(2,"split-pass","İKİ BOŞLUK",-.08,.12,.66,.61,.025,-.65,.46,.20,.34,-.48,.68,67,1,RivalStyle.Presser,
                "Baskının tersine kontrol et, pas yolunu aç.","Yakın savunmacıya doğru ilk kontrol seni baskıya sokar.",true),
            new ModernScenario(3,"wall-one-two","DUVAR PASI",-.20,.17,.66,.66,.025,-.66,.45,.05,.40,.60,.76,78,1,RivalStyle.AngleCloser,
                "Efe'ye bırak, dönüş pasıyla boşluğa koş.","Pas topunu Efe'nin koşu yoluna gönder.",true),
            new ModernScenario(4,"free-kick","SERBEST VURUŞ",.06,.02,-.64,.66,.025,-.66,.45,-.13,.59,.14,.59,81,1,RivalStyle.LineKeeper,
                "Duvarın çevresini falsoyla veya üstünü aşarak bul.","Merkezden alçak şut duvara çarpar; temasını değiştir.",true),
            new ModernScenario(5,"wing-cross","KANAT ORTASI",-.32,.28,.70,.66,.18,-.66,.54,-.06,.62,.52,.76,56,0,RivalStyle.AngleCloser,
                "Ortayı yumuşat ve uzak köşeyi değerlendir.","Top yaklaşmadan yapılan ilk dokunuş kabul edilmez.",true),
            new ModernScenario(6,"aerial-control","HAVADAN KONTROL",.22,.22,-.70,.78,.25,-.60,.52,.42,.43,-.30,.70,69,1,RivalStyle.Presser,
                "Yüksek pası boş alana yumuşat.","Top yere inerken savunmacıdan uzak tarafı seç.",true),
            new ModernScenario(7,"run-through","KOŞU YOLU",-.43,.16,.58,.74,.035,.45,.50,-.27,.48,.52,.72,72,0,RivalStyle.AngleCloser,
                "Efe'nin sağdaki koşusuna yönel; açılan alanı kullan.","Bu pozisyonda Efe sağ kanatta koşuyor.",true),
            new ModernScenario(8,"close-pressure","YAKIN BASKI",0,.10,-.62,.58,.025,-.62,.48,.19,.28,-.43,.66,84,1,RivalStyle.Presser,
                "Sol boşluğa kontrol et; baskı kapanmadan karar ver.","Sağdaki rakip ilk dokunuş alanını daraltır.",true),
            new ModernScenario(9,"comeback-final","SON FIRSAT",.12,.30,-.68,.71,.06,-.55,.57,.43,.67,-.49,.78,89,1,RivalStyle.LineKeeper,
                "Son fırsatı değerlendir; seken topu takip et.","Yakaladığı top biter; sert kurtarışta ikinci topu izle.",true),
            new ModernScenario(10,"intercept-lane","PAS ARASI",.07,.43,-.70,.48,0,-.66,.55,-.45,.64,.45,.74,88,1,RivalStyle.Presser,
                "Halkalar buluşurken gösterilen yöne kaydır.","Zaman kadar müdahale açısı da doğru olmalı.",false,true),
            new ModernScenario(11,"cutback-clearance","GERİ PASI KES",.07,.43,.70,.48,0,.62,.55,-.50,.64,.40,.75,90,0,RivalStyle.AngleCloser,
                "Geri çıkarılan pasın yönünü okuyup araya gir.","Rastgele dokunmak yerine ok yönüne kaydır.",false,true)
        };
        // Additive v1 content. Original twelve definitions and their career schedule remain immutable.
        private static readonly ModernScenario[] depthDefinitions = {
            new ModernScenario(12,"through-run","ARA PASINA KOŞU",-.20,.22,.66,.65,.025,.33,.49,-.35,.64,.58,.76,64,1,RivalStyle.Presser,
                "Efe öne koşarken pası önüne bırak; dönüş yoluna hareketlen.","Ayaklarına değil, ilerleyen koşu yoluna pas at.",true),
            new ModernScenario(13,"first-time-volley","GELİŞİNE VOLE",-.15,.38,.70,.72,.22,-.57,.58,.37,.67,-.47,.80,71,0,RivalStyle.LineKeeper,
                "Top yaklaşırken çek ve bırak; temas ekranıyla gelişine vur. Kontrol de edebilirsin.","Gelişine vuruş penceresini bekle veya ilk kontrolle güvene al.",true),
            new ModernScenario(14,"high-cross-header","YÜKSEK ORTA · KAFA",.14,.53,-.72,.81,.34,-.56,.59,-.39,.72,.52,.82,79,1,RivalStyle.AngleCloser,
                "Yüksek ortayı zamanında kafayla köşeye gönder; istersen göğsünle kontrol et.","Kafa temasında merkez topu alçaltır, alt temas yükseltir.",true),
            new ModernScenario(15,"keeper-chip","AŞIRTMA FIRSATI",.05,.39,-.66,.67,.025,-.53,.59,-.48,.66,.49,.80,76,0,RivalStyle.AngleCloser,
                "Öndeki kaleciyi gör; topun altına dokunarak aşır veya düz vuruş seç.","Aşırtmada güç ve alt temas dengesi gerekir; fazla yükseltme üstten auta gider.",true),
            new ModernScenario(16,"keeper-rush","KALECİYLE KARŞI KARŞIYA",-.12,.43,.65,.70,.025,.53,.58,-.49,.72,.52,.83,85,1,RivalStyle.Presser,
                "Kaleci çıkarken karar ver: yanından geç veya aşır.","Kaleci fiziksel olarak topa çıkar; geç karar kurtarışa dönüşebilir.",true),
            new ModernScenario(17,"screened-pass","KAPANAN PAS KORİDORU",-.25,.19,.68,.66,.025,.47,.59,.17,.43,-.50,.76,83,1,RivalStyle.Presser,
                "Savunma pas yolunu kapatıyor; ilk kontrolle koridoru değiştir.","Savunmacının gölgesine değil, açık koşu yoluna pas ver.",true)
        };
        private static readonly ModernScenario[] expansionDefinitions = {
            new ModernScenario(18,"chain-attack","AKAN HÜCUM",-.26,.16,.68,.66,.025,.26,.44,-.51,.66,.60,.80,68,1,RivalStyle.AngleCloser,
                "Efe'ye pas ver, dönüşte boşa koş; tekrar pas veya bitiriş seç.","Pas sonrası hücum bitmez. İkinci boşluğu gör ve karar ver.",true),
            new ModernScenario(19,"duel-dribble","BİRE BİR",0,.24,-.66,.64,.025,-.53,.57,.09,.39,.57,.79,75,0,RivalStyle.Presser,
                "Rakibin ağırlık verdiği tarafın tersine çalım at veya pasla çık.","Rakibin duruşunu oku; kapattığı tarafa sürmek top kaybıdır.",true),
            new ModernScenario(20,"set-free-kick","HAREKETLİ BARAJ",.04,.10,.04,.10,0,-.60,.49,-.11,.59,.13,.59,82,1,RivalStyle.LineKeeper,
                "Hareket eden barajın çevresine falso ver veya üstünü aş.","Baraj vuruştan sonra sıçrar. Topun altına veya yanına temas et.",false),
            new ModernScenario(21,"set-penalty","PENALTI",0,.55,0,.55,0,-.60,.49,-.70,.73,.70,.73,90,1,RivalStyle.LineKeeper,
                "Kalecinin ayak oyununu izle; dengeli güçle köşeyi seç.","Çok güçlü ve alttan temas üstten auta gider; kaleci şuttan sonra tepki verir.",false),
            new ModernScenario(22,"set-corner","KORNER KOŞUSU",.12,.56,-.78,.96,.36,-.52,.62,-.33,.76,.50,.85,88,1,RivalStyle.AngleCloser,
                "Koşuyla gelen ortayı 1,6 saniye civarında kafayla tamamla veya kontrol et.","Erken veya geç kafada isabet azalır; ilk kontrol her zaman alternatif.",true)
        };
        public static ModernScenario[] ExpansionScenarios { get { return (ModernScenario[])expansionDefinitions.Clone(); } }
        public static bool IsExpansion(string id)
        { for(int i=0;i<expansionDefinitions.Length;i++)if(expansionDefinitions[i].Id==id)return true;return false; }
        public static ModernScenario[] DepthScenarios { get { return (ModernScenario[])depthDefinitions.Clone(); } }
        public static ModernScenario DepthForMatch(int match)
        { return depthDefinitions[(Math.Max(0,match)/3)%depthDefinitions.Length]; }
        public static bool IsDepth(string id)
        { for(int i=0;i<depthDefinitions.Length;i++)if(depthDefinitions[i].Id==id)return true;return false; }
        public static ModernScenario[] All { get { return (ModernScenario[])definitions.Clone(); } }
        public static ModernScenario AttackForMatch(int match, int slot)
        { return definitions[((Math.Max(0,match)%10)*3+(slot==0?0:4))%10]; }
        public static ModernScenario DefenseForMatch(int match) { return definitions[10+Math.Max(0,match)%2]; }
        public static ModernScenario Find(string id,int version)
        {
            if(version==1)for(int i=0;i<definitions.Length;i++)if(definitions[i].Id==id)return definitions[i];
            if(version==1)for(int i=0;i<depthDefinitions.Length;i++)if(depthDefinitions[i].Id==id)return depthDefinitions[i];
            if(version==1)for(int i=0;i<expansionDefinitions.Length;i++)if(expansionDefinitions[i].Id==id)return expansionDefinitions[i];
            if(version==0 && id!=null && id.StartsWith("legacy-"))
            {int n;if(Int32.TryParse(id.Substring(7),out n)&&n>=0&&n<5)return Legacy(n);}
            return null;
        }
        public static ModernScenario Legacy(int n)
        {
            n=Math.Max(0,n)%5;
            double[] rx={0,-.20,.06,.43,-.32},rz={.08,.17,.02,.16,.28};
            double[] d1={-.56,.05,-.13,.27,-.06},d2={.64,.60,.14,-.49,.52};
            string[] name={"AÇIK OYUN","ARA PAS","SERBEST VURUŞ","DAR AÇI","KANAT ORTASI"};
            return new ModernScenario(n,"legacy-"+n,name[n],rx[n],rz[n],n==4?.70:n%2==0?-.64:.66,.66,n==4?.18:.025,
                rx[n]>.20?-.56:-.66,Math.Max(.45,rz[n]+.26),d1[n],n==2?.59:n==1?.40:.62,d2[n],n==2?.59:.76,
                62,1,RivalStyle.LineKeeper,"Kaydedilmiş pozisyonu tamamla.","Yön ve temas noktasını yeniden seç.",false,false,0);
        }
        public static bool ValidFixture(ScenarioFixture f)
        {return f!=null&&Find(f.Id,f.Version)!=null&&f.Seed>=0&&f.Seed<=1000000&&(int)f.Weather>=0&&(int)f.Weather<4&&f.AwayGoals>=0&&f.AwayGoals<=1;}
    }
}
