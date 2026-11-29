using UnityEngine;

namespace MetroDrift
{
    [DisallowMultipleComponent]
    public sealed class MetroAccessibility : MonoBehaviour
    {
        MetroGame game;
        MetroImageFinish finish;
        int previousFrameRate,previousVSync;
        bool initialized;
        public int CurrentTargetFrameRate { get; private set; }=60;
        public bool ReducedMotion { get; private set; }
        public bool ReducedEffects { get; private set; }
        public float BaselineBloom { get; private set; }

        public void Apply(MetroGame target,MetroProfileV2 profile)
        {
            if(!target||profile==null)return;
            game=target;
            if(!initialized)
            {
                previousFrameRate=Application.targetFrameRate;previousVSync=QualitySettings.vSyncCount;
                finish=target.presentation.followCamera.GetComponent<MetroImageFinish>();
                BaselineBloom=finish?finish.bloom:0;initialized=true;
            }
            CurrentTargetFrameRate=profile.TargetFrameRate==30?30:60;ReducedMotion=profile.ReducedMotion;ReducedEffects=profile.ReducedEffects;
            ApplyPresentation();
        }
        void ApplyPresentation()
        {
            if(!game||!game.presentation)return;
            Application.targetFrameRate=CurrentTargetFrameRate;QualitySettings.vSyncCount=0;
            game.presentation.ReducedCameraMotion=ReducedMotion;
            if(game.presentation.PowerVisuals)game.presentation.PowerVisuals.ReducedEffects=ReducedEffects;
            if(game.presentation.SkateEffects)game.presentation.SkateEffects.ReducedEffects=ReducedEffects;
            if(finish)finish.bloom=ReducedEffects?BaselineBloom*.30f:BaselineBloom;
        }
        void LateUpdate()
        {
            if(!initialized)return;
            // Covers components initialized after Game.Awake without modifying any run state.
            if(game&&game.presentation&&game.presentation.PowerVisuals&&game.presentation.PowerVisuals.ReducedEffects!=ReducedEffects)
                game.presentation.PowerVisuals.ReducedEffects=ReducedEffects;
            if(game&&game.presentation&&game.presentation.SkateEffects&&game.presentation.SkateEffects.ReducedEffects!=ReducedEffects)
                game.presentation.SkateEffects.ReducedEffects=ReducedEffects;
        }
        void OnDestroy()
        {
            if(!initialized)return;
            Application.targetFrameRate=previousFrameRate;QualitySettings.vSyncCount=previousVSync;
            if(finish)finish.bloom=BaselineBloom;
            if(game&&game.presentation){game.presentation.ReducedCameraMotion=false;if(game.presentation.PowerVisuals)game.presentation.PowerVisuals.ReducedEffects=false;if(game.presentation.SkateEffects)game.presentation.SkateEffects.ReducedEffects=false;}
        }
    }
}
