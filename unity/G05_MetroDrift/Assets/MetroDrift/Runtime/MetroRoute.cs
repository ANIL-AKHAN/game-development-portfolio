using System;
using System.Collections.Generic;
using UnityEngine;

namespace MetroDrift
{
    public enum RunPhase { Ready, Running, Paused, Countdown, Result, PowerChoice }
    public enum ItemKind { Platform, Coin, Barrier, Block, Power, Tunnel, Overhead, LuggageCart, GrindRail, MovingTrain, TimedGate, MovingCart, BranchDivider, WallRide }
    public enum PowerKind { Magnet, Double, Shield }
    [Serializable] public class RouteItem
    {
        public ItemKind kind;
        public PowerKind power;
        [Range(-1,1)] public int lane;
        public float z, y, height, length, ramp = 8;
        [NonSerialized] public bool collected, passed, hit;
        [NonSerialized] public bool grindUsed, wallRideUsed;
        [NonSerialized] public long instanceId;
        [NonSerialized] public long transferPairId;
        [NonSerialized] public float transferLaunchStart, transferLaunchEnd;
        [NonSerialized] public int templateIndex = -1;
        public RouteItem Copy() => (RouteItem)MemberwiseClone();
    }

    [CreateAssetMenu(menuName="Metro Drift/Route", fileName="StationRoute")]
    public class MetroRoute : ScriptableObject
    {
        public float finish = 360, firstSpeed = 12, secondSpeed = 15, accelerationAt = 180;
        public float jumpSpeed = 7.4f, gravity = 20, laneSeconds = .18f;
        public float magnetSeconds = 8, doubleSeconds = 8, shieldSeconds = 12;
        public float[] powerDistances = Array.Empty<float>();
        public float stationLength=90;
        public string[] stations={"Kadıköy","Ayrılık Çeşmesi","Acıbadem","Ünalan"};
        public List<RouteItem> items = new List<RouteItem>();
        public void SetPrototypeRoute()
        {
            items.Clear();
            Platform(0,30,32,1.05f);Platform(1,94,28,1.2f);Platform(-1,158,28,.9f);Platform(0,226,30,1.15f);Platform(1,294,30,1.2f);
            Coins(0,0,12,16,20,24);Coins(0,1.05f,42,46,50,54,58);Coins(-1,0,68,71,74);Coins(1,1.2f,104,108,112,116);
            Coins(0,0,136,140,144);Coins(-1,.9f,169,173,177,181);Coins(1,0,204,208,212);Coins(0,1.15f,238,242,246,250);
            Coins(-1,0,274,278,282);Coins(1,1.2f,306,310,314,318);Coins(-1,0,334,338,342);
            Hazard(-1,90,false);Hazard(0,132,true);Hazard(-1,202,false);Hazard(1,272,true);Hazard(0,350,false);
            AddStationChallenges();
        }
        public void AddStationChallenges()
        {
            // Migrate the original route without rebuilding the user's station/platform layout.
            foreach (var item in items)
            {
                if (item.kind != ItemKind.Barrier) continue;
                if (item.lane == -1 && Mathf.Abs(item.z - 78) < .01f) item.z = 90;
                if (item.lane == 0 && Mathf.Abs(item.z - 342) < .01f) item.z = 350;
            }
            items.RemoveAll(item => item.kind == ItemKind.Power || item.kind == ItemKind.Tunnel ||
                                    item.kind == ItemKind.Overhead || item.kind == ItemKind.LuggageCart);
            powerDistances = new[] { 105f, 235f };
            items.Add(new RouteItem { kind = ItemKind.Tunnel, lane = -1, z = 70, y = .84f, height = .24f, length = 5 });
            items.Add(new RouteItem { kind = ItemKind.Tunnel, lane = 1, z = 208, y = .84f, height = .24f, length = 5 });
            items.Add(new RouteItem { kind = ItemKind.Overhead, lane = 0, z = 147, y = .84f, height = .24f, length = 1.2f });
            items.Add(new RouteItem { kind = ItemKind.Overhead, lane = 1, z = 330, y = .84f, height = .24f, length = 1.2f });
            items.Add(new RouteItem { kind = ItemKind.LuggageCart, lane = 1, z = 90, height = .60f, length = 1.4f });
            items.Add(new RouteItem { kind = ItemKind.LuggageCart, lane = 0, z = 196, height = .60f, length = 1.4f });
            items.Add(new RouteItem { kind = ItemKind.LuggageCart, lane = 1, z = 254, height = .60f, length = 1.4f });
        }
        void Platform(int lane,float z,float length,float height) => items.Add(new RouteItem{kind=ItemKind.Platform,lane=lane,z=z,length=length,height=height,ramp=8});
        void Coins(int lane,float y,params float[] zs){foreach(float z in zs)items.Add(new RouteItem{kind=ItemKind.Coin,lane=lane,z=z,y=y});}
        void Hazard(int lane,float z,bool tall) => items.Add(new RouteItem{kind=tall?ItemKind.Block:ItemKind.Barrier,lane=lane,z=z,height=tall?2.5f:.65f});
    }
}
