using System;
using UnityEngine;

namespace LexiconNoir.V01
{
    /// <summary>Build-time access policy, deliberately separate from saved earned progress.</summary>
    public static class DemoCaseAccess
    {
        [Serializable]sealed class Settings {public int version;public bool allLevelsOpen;}
        static bool loaded,allLevelsOpen;
        public static bool AllLevelsOpen
        {
            get
            {
                if(!loaded)Reload();
                return allLevelsOpen;
            }
        }

        public static void Reload()
        {
            loaded=true;allLevelsOpen=false;
            var resource=Resources.Load<TextAsset>("Cases/demo-case-access");
            if(!resource){Debug.LogWarning("Bölüm erişim ayarı bulunamadı; kazanılmış ilerleme kullanılıyor.");return;}
            try
            {
                var settings=JsonUtility.FromJson<Settings>(resource.text);
                if(settings==null||settings.version!=1)throw new FormatException("Bölüm erişim ayarı sürümü geçersiz.");
                allLevelsOpen=settings.allLevelsOpen;
            }
            catch(Exception error)
            {
                Debug.LogWarning("Bölüm erişim ayarı okunamadı; kazanılmış ilerleme kullanılıyor: "+error.Message);
            }
        }
    }
}
