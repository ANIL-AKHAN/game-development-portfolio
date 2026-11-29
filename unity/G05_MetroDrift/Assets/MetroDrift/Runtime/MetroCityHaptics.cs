using System.Threading;
using UnityEngine;

namespace MetroDrift
{
    public enum MetroCityTouch { Contact, Selection, Completion }

    // Atomic queue policy; no Unity or Java access is required to invalidate a token.
    public sealed class MetroHapticQueue
    {
        int epoch, allowed, queued;
        public void Allow(bool value)
        {if(value)Volatile.Write(ref allowed,1);else Cancel();}
        public void Cancel()
        {if(Interlocked.Exchange(ref allowed,0)!=0)Interlocked.Increment(ref epoch);}
        public bool Current(int token)=>Volatile.Read(ref allowed)==1&&Volatile.Read(ref epoch)==token;
        public bool TryQueue(out int token)
        {
            token=Volatile.Read(ref epoch);
            if(!Current(token)||Interlocked.CompareExchange(ref queued,1,0)!=0)return false;
            if(Current(token))return true;
            Release();return false;
        }
        public void Release()=>Volatile.Write(ref queued,0);
    }

    // No vibrator permission, no system-setting override and no Java objects cached.
    public sealed class MetroCityHaptics
    {
        readonly MetroHapticQueue queue=new MetroHapticQueue();
        public void Allow(bool allowed)=>queue.Allow(allowed);
        public void Cancel()=>queue.Cancel();
        public bool Request(MetroCityTouch kind)
        {
            // Batch never constructs AndroidJavaClass, even in Android-target QA.
            if(Application.isBatchMode)return false;
#if UNITY_ANDROID && !UNITY_EDITOR
            if(!queue.TryQueue(out int epoch))return false;
            try
            {
                using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using(var activity=player.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    if(activity==null){queue.Release();return false;}
                    activity.Call("runOnUiThread",new AndroidJavaRunnable(()=>
                    {
                        try
                        {
                            // Only atomic data and fresh Java wrappers on the UI thread.
                            if(!queue.Current(epoch))return;
                            using(var livePlayer=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                            using(var liveActivity=livePlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                            {
                                if(liveActivity==null)return;
                                using(var window=liveActivity.Call<AndroidJavaObject>("getWindow"))
                                {
                                    if(window==null)return;
                                    using(var decor=window.Call<AndroidJavaObject>("getDecorView"))
                                    using(var version=new AndroidJavaClass("android.os.Build$VERSION"))
                                    {
                                        if(decor==null||!queue.Current(epoch))return;
                                        int api=version.GetStatic<int>("SDK_INT");
                                        int effect=kind==MetroCityTouch.Contact?4:kind==MetroCityTouch.Selection?3:api>=30?16:0;
                                        // One-argument API respects view/global haptic preferences.
                                        decor.Call<bool>("performHapticFeedback",effect);
                                    }
                                }
                            }
                        }
                        catch(AndroidJavaException){ /* Unsupported/disabled hardware is a valid no-op. */ }
                        finally{queue.Release();}
                    }));
                }
                return true;
            }
            catch(AndroidJavaException){queue.Release();return false;}
#else
            return false;
#endif
        }
    }
}
