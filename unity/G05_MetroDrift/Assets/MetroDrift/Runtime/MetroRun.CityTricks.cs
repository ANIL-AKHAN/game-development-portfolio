using System;
using UnityEngine;

namespace MetroDrift
{
    // Contextual trick rules. Bonus commits only after the entire step's collision sweeps.
    public sealed partial class MetroRun
    {
        public const float City180Seconds = .36f, City180MinimumLaunchHeight = .80f;
        public const float MinimumBoardslideDistance = 3f;
        public const int CleanCity180Score = 35, CleanBoardslideScore = 30;
        public bool City180Active { get; private set; }
        public bool CitySwitchStance { get; private set; }
        public bool Boardsliding { get; private set; }
        public int City180Entries { get; private set; }
        public int CleanCity180s { get; private set; }
        public int BoardslideEntries { get; private set; }
        public int CleanBoardslides { get; private set; }
        public int CityTrickBonusScore { get; private set; }
        public float BoardslideDistance { get; private set; }
        public float CurrentBoardslideDistance { get; private set; }
        public float City180Progress => City180Active ? Mathf.Clamp01((Time-city180Started)/City180Seconds) : 0;
        bool cityRampDeparture, city180Landed, citySlideLanded;
        long cityDeparturePlatform, citySlideRail;
        float city180Started, citySlideStartDistance;

        // Explicit second upward input. It does not perform a second jump or add height.
        public bool TryCity180()
        {
            if (Mode == MetroMode.Legacy || TransferActive || Phase != RunPhase.Running || Grounded ||
                Grinding || WallRiding || !TrickActive || !cityRampDeparture || City180Active ||
                JumpElapsed < .10f || JumpElapsed > .34f || VelocityY <= 0) return false;
            SurfaceAt(X,Distance,out float floor,out _,out _);
            float remaining=(VelocityY+Mathf.Sqrt(Mathf.Max(0,VelocityY*VelocityY+2*Route.gravity*(Y-floor))))/Route.gravity;
            if (remaining < City180Seconds + .08f) return false;
            cityRampDeparture=false; City180Active=true; city180Landed=false;
            city180Started=Time; City180Entries++;
            Emit(MetroRunEventKind.City180Started,1,cityDeparturePlatform);
            return true;
        }

        // Called by the existing 220ms hold adapter, only when already grinding.
        public bool BeginBoardslide()
        {
            if (Mode == MetroMode.Legacy || TransferActive || Phase != RunPhase.Running || !Grinding ||
                !Grounded || Boardsliding || citySlideRail!=0 || DuckRemaining>0 ||
                Mathf.Abs(X-Target)>.001f || CurrentGrindDistance<.10f) return false;
            Boardsliding=true; citySlideRail=GrindRailId;
            citySlideStartDistance=CurrentGrindDistance;
            CurrentBoardslideDistance=0; BoardslideEntries++;
            Emit(MetroRunEventKind.BoardslideStarted,1,citySlideRail);
            return true;
        }
        void SampleBoardslideDistance()
        {
            if (!Boardsliding) return;
            float next=Mathf.Max(CurrentBoardslideDistance,CurrentGrindDistance-citySlideStartDistance);
            BoardslideDistance+=Mathf.Max(0,next-CurrentBoardslideDistance);
            CurrentBoardslideDistance=next;
        }

        // Release/focus loss/cancel/escape invalidates the held slide's pending award.
        public void CancelBoardslide()
        { Boardsliding=false; citySlideRail=0; citySlideLanded=false; }

        public void CancelCityTricks()=>InterruptCityTricks();

        void ObserveCityTrickEvent(MetroRunEventKind kind,long itemId)
        {
            if (kind==MetroRunEventKind.Jump)
            {
                city180Landed=false; City180Active=false;
                SurfaceAt(X,Distance,out float h,out _,out int index);
                cityDeparturePlatform=index>=0&&index<Items.Count?Items[index].instanceId:0;
                cityRampDeparture=Mode!=MetroMode.Legacy && index>=0 && Surface==index &&
                    Mathf.Abs(Y-h)<=.025f && h>=City180MinimumLaunchHeight &&
                    Items[index].kind==ItemKind.Platform && Items[index].ramp>0;
            }
            else if (kind==MetroRunEventKind.Land)
            {
                // Land is emitted during movement; the award waits for all collision sweeps.
                if (City180Active)
                    city180Landed=City180Progress>=.999f && Mathf.Abs(X-Target)<=.12f &&
                        VelocityY>=-Route.jumpSpeed*1.4f;
            }
            else if (kind==MetroRunEventKind.GrindEnded)
            {
                SampleBoardslideDistance(); Boardsliding=false;
                if (LastGrindExit!=MetroGrindExit.RailEnd ||
                    CurrentBoardslideDistance+.0001f<MinimumBoardslideDistance ||
                    !GrindLandingPending) CancelBoardslide();
            }
            else if (kind==MetroRunEventKind.GrindLanded)
                citySlideLanded=citySlideRail!=0 && citySlideRail==itemId;
            else if (kind==MetroRunEventKind.WallRideStarted || kind==MetroRunEventKind.GrindStarted)
            { cityRampDeparture=false; City180Active=false; city180Landed=false; CancelBoardslide(); }
        }

        void AdvanceCityTricks()
        { SampleBoardslideDistance(); }

        // Must be called after all static/dynamic/divider sweeps, after ConfirmGrindLanding.
        void ConfirmCityTrickAwards()
        {
            if (Phase!=RunPhase.Running || pulseInterruptedThisStep)
            { InterruptCityTricks(); return; }
            if (City180Active && Grounded)
            {
                City180Active=false;
                if (city180Landed)
                {
                    CitySwitchStance=!CitySwitchStance; CleanCity180s++;
                    AddCityBonus(CleanCity180Score);
                    Emit(MetroRunEventKind.City180Landed,CleanCity180Score,cityDeparturePlatform);
                }
                city180Landed=false;
            }
            if (citySlideLanded)
            {
                long rail=citySlideRail; CancelBoardslide(); CleanBoardslides++;
                AddCityBonus(CleanBoardslideScore);
                Emit(MetroRunEventKind.BoardslideLanded,CleanBoardslideScore,rail);
            }
        }
        void AddCityBonus(int score)
        { CityTrickBonusScore=(int)Math.Min(int.MaxValue,(long)CityTrickBonusScore+score); }
        void InterruptCityTricks()
        {
            City180Active=city180Landed=cityRampDeparture=false;
            CancelBoardslide();
        }
    }
}
