using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace MetroDrift.Editor
{
    // OFF-ASSETS S6 acceptance draft; root promotes after S5 gate.
    public static partial class MetroStreetChecks
    {
        public static void WardrobeRules(MetroRoute route)
        {
            var entries=Enumerable.Range(0,MetroWardrobeCatalog.Count).Select(MetroWardrobeCatalog.At).ToArray();
            Require(entries.Length==17&&entries.Select(item=>item.Id).Distinct().Count()==17,"Wardrobe catalog must contain seventeen stable unique IDs");
            string[] oldIds={"jacket-original","jacket-carbon","jacket-ice","shoes-coral","shoes-ivory","shoes-carbon","head-cap","head-helmet","neon-original","neon-cyan","neon-gold"};
            Require(entries.Take(11).Select(item=>item.Id).SequenceEqual(oldIds),"P5 changed original eleven wardrobe IDs or ordering");
            int[] expected={5,5,3,4};
            foreach(MetroWardrobeSlot slot in Enum.GetValues(typeof(MetroWardrobeSlot)))
            {
                Require(entries.Count(item=>item.Slot==slot)==expected[(int)slot],"Wardrobe slot catalog count changed: "+slot);
                Require(MetroWardrobeCatalog.TryGet(MetroWardrobeCatalog.DefaultId(slot),out var item)&&item.Slot==slot&&item.Price==0,
                    "Wardrobe slot default is not a free canonical item");
                string wrong=entries.First(entry=>entry.Slot!=slot).Id;
                Require(MetroWardrobeCatalog.Resolve(wrong,slot).Id==MetroWardrobeCatalog.DefaultId(slot)&&
                    MetroWardrobeCatalog.Resolve("bogus",slot).Id==MetroWardrobeCatalog.DefaultId(slot),"Wrong-slot/unknown cosmetic did not resolve safely");
            }
            Require(entries.All(item=>item.Price>=0)&&entries.Where(item=>item.Price>0).Sum(item=>item.Price)==1980,
                "Wardrobe prices unexpectedly changed or contain negative currency");
            Check(true,"Original eleven IDs/prices remain stable; seventeen unique choices have5 jackets/5 shoes/3 headwear/4 neon, four defaults and six unlock-only rewards");

            var old=MetroProfileV2.FromJson("{\"Version\":2,\"Wallet\":73,\"LegacyBest\":11,\"IssuedSequence\":0,\"SettledSequence\":0,\"Levels\":[{\"LevelId\":\"kadikoy-01\",\"Completed\":true,\"Unlocked\":true,\"Stars\":2}],\"RewardClaims\":[\"first-clear:kadikoy-01\"]}",null);
            old.OwnedBoards.Add(MetroBoardCatalog.Id(1));old.EquippedBoardId=MetroBoardCatalog.Id(1);
            var migrated=MetroProfileV2.FromJson(old.ToJson(),null);
            Require(migrated.Wallet==73&&migrated.LegacyBest==11&&migrated.Level(0).Completed&&migrated.Level(0).Stars==2&&
                migrated.OwnedBoards.Contains(MetroBoardCatalog.Id(1))&&migrated.EquippedBoardId==MetroBoardCatalog.Id(1)&&
                migrated.OwnedWardrobe.Count==4&&migrated.WardrobeRevision==1,"Optional wardrobe migration reset old wallet/progress/board identity");
            foreach(MetroWardrobeSlot slot in Enum.GetValues(typeof(MetroWardrobeSlot)))
                Require(migrated.OwnedWardrobe.Contains(MetroWardrobeCatalog.DefaultId(slot))&&migrated.EquippedWardrobe(slot)==MetroWardrobeCatalog.DefaultId(slot),"Old v2 migration omitted a default slot");
            Check(true,"Old v2 gains only four free wardrobe defaults while preserving wallet, stars, unlocks and owned/equipped board");

            string paid=entries.First(item=>item.Price>0).Id;int balance=migrated.Wallet;
            Require(!migrated.BuyWardrobe(paid)&&!migrated.EquipWardrobe(paid)&&!migrated.BuyWardrobe("bogus")&&
                !migrated.EquipWardrobe("bogus")&&!migrated.BuyWardrobe(null)&&migrated.Wallet==balance&&migrated.OwnedWardrobe.Count==4,
                "Insufficient/unknown/unowned wardrobe action changed wallet or ownership");
            foreach(MetroWardrobeSlot slot in Enum.GetValues(typeof(MetroWardrobeSlot)))
                Require(!migrated.BuyWardrobe(MetroWardrobeCatalog.DefaultId(slot))&&!migrated.EquipWardrobe(MetroWardrobeCatalog.DefaultId(slot)),
                    "Already-owned/equipped default accepted duplicate transaction");
            Check(true,"Insufficient balance, unknown/null IDs, unowned equip and duplicate defaults are rejected without currency mutation");

            var shopper=MetroProfileV2.FromJson(null,"{\"wallet\":5000,\"best\":11}");
            foreach(var item in entries.Where(item=>MetroCityRewards.UnlockOnly(item.Id)))
            {
                string unchanged=shopper.ToJson();
                Require(!shopper.BuyWardrobe(item.Id)&&!shopper.EquipWardrobe(item.Id)&&shopper.ToJson()==unchanged,
                    "P5 unearned unlock-only reward can be bought or equipped: "+item.Id);
            }
            foreach(var item in entries.Where(item=>item.Price>0))
            {
                int before=shopper.Wallet;Require(shopper.BuyWardrobe(item.Id)&&shopper.Wallet==before-item.Price&&shopper.OwnedWardrobe.Count(id=>id==item.Id)==1,
                    "Actual wardrobe purchase did not charge price exactly once: "+item.Id);
                int charged=shopper.Wallet;Require(!shopper.BuyWardrobe(item.Id)&&shopper.Wallet==charged,"Duplicate cosmetic purchase charged currency");
                string[] prior=Enum.GetValues(typeof(MetroWardrobeSlot)).Cast<MetroWardrobeSlot>().Select(shopper.EquippedWardrobe).ToArray();
                Require(shopper.EquipWardrobe(item.Id)&&shopper.EquippedWardrobe(item.Slot)==item.Id&&!shopper.EquipWardrobe(item.Id),"Owned cosmetic equip/same-equip behavior failed");
                foreach(MetroWardrobeSlot slot in Enum.GetValues(typeof(MetroWardrobeSlot)))if(slot!=item.Slot)
                    Require(shopper.EquippedWardrobe(slot)==prior[(int)slot],"Equipping one slot changed another slot");
            }
            Require(shopper.Wallet==3020&&shopper.OwnedWardrobe.Count==11,"Buying all paid wardrobe items produced wrong final balance/ownership");
            string directory=Path.Combine(Path.GetTempPath(),"MetroDrift-Wardrobe-QA-"+Guid.NewGuid().ToString("N"));
            var store=new MetroProfileStore(directory);store.Save(shopper);var restored=new MetroProfileStore(directory).Load();
            Require(restored.Wallet==3020&&restored.OwnedWardrobe.Count==11&&
                Enum.GetValues(typeof(MetroWardrobeSlot)).Cast<MetroWardrobeSlot>().All(slot=>restored.EquippedWardrobe(slot)==shopper.EquippedWardrobe(slot)),
                "Wardrobe ownership/equipped slots failed real file reload");
            Check(true,"All seven real purchases charge once, equip only their own slot and persist eleven owned items/four equipped slots through disk reload");

            var malformed=MetroProfileV2.FromJson(null,null);malformed.Wallet=91;malformed.WardrobeRevision=int.MaxValue;
            malformed.OwnedWardrobe=new List<string>(Enumerable.Repeat("head-helmet",1000));malformed.OwnedWardrobe.Add("bogus");malformed.OwnedWardrobe.Add(null);
            malformed.EquippedJacket="head-helmet";malformed.EquippedShoes="shoes-carbon";malformed.EquippedHead="head-helmet";malformed.EquippedNeon="bogus";
            malformed.NormalizeWardrobe();
            Require(malformed.Wallet==91&&malformed.WardrobeRevision==1&&malformed.OwnedWardrobe.Count==5&&malformed.OwnedWardrobe.Distinct().Count()==5&&
                malformed.EquippedJacket=="jacket-original"&&malformed.EquippedShoes=="shoes-coral"&&malformed.EquippedHead=="head-helmet"&&malformed.EquippedNeon=="neon-original",
                "Malformed optional wardrobe fields escaped bounded normalization/ownership/slot validation");
            malformed.OwnedWardrobe=null;malformed.NormalizeWardrobe();Require(malformed.OwnedWardrobe.Count==4&&malformed.EquippedHead=="head-cap","Null wardrobe state failed defaults");
            Check(true,"Duplicate/unknown/null ownership, wrong-slot/unowned equipment and future optional revision normalize to bounded safe defaults without touching balance");

            var definition=MetroProductCatalog.Career(route,0);
            var control=new MetroRun(route,definition){Phase=RunPhase.Running};var dressed=new MetroRun(route,definition){Phase=RunPhase.Running};
            for(int i=0;i<120;i++)
            {
                shopper.EquipWardrobe(entries[i%entries.Length].Id);
                control.Step(1f/120);dressed.Step(1f/120);
                Require(control.Distance==dressed.Distance&&control.CurrentSpeed==dressed.CurrentSpeed&&control.Y==dressed.Y&&control.Score==dressed.Score&&
                    control.Effects.SequenceEqual(dressed.Effects)&&control.Phase==dressed.Phase,"Cosmetic profile actions changed active rule state");
            }
            Check(true,"Repeated profile cosmetic equips do not change concurrent simulation speed, position, score, powers or phase");
        }
    }
}
