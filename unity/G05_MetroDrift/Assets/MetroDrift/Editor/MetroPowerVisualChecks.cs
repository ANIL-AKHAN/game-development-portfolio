using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MetroDrift.Editor
{
    public static class MetroPowerVisualChecks
    {
        public static IEnumerable<string> Scene(MetroGame game, Action<string> capture)
        {
            var checks = new List<string>();
            void Expect(bool condition, string name) { if (!condition) throw new Exception(name); checks.Add(name); }
            game.StartRun();
            game.presentation.Sync(game.Run);
            var visual = game.presentation.PowerVisuals;
            Expect(visual && !visual.MagnetVisible && !visual.DoubleVisible, "Power VFX hidden in a fresh run");
            game.Run.Distance = 105;
            game.Run.Phase = RunPhase.PowerChoice;
            game.powerButtons[(int)PowerKind.Magnet].onClick.Invoke();
            game.presentation.Sync(game.Run);
            Expect(game.Run.Phase == RunPhase.Running && visual.MagnetVisible && !visual.DoubleVisible,
                   "Actual magnet card starts board attraction waves only");
            var before = Snapshot(visual);
            for (int i = 0; i < 30; i++) { game.Advance(1f/120); game.presentation.Sync(game.Run); }
            Expect(!before.SequenceEqual(Snapshot(visual)), "Magnet board wave geometry animates during running");
            capture("power-vfx-magnet.png");
            foreach (var phase in new[] { RunPhase.Paused, RunPhase.Countdown, RunPhase.PowerChoice })
            {
                if (phase == RunPhase.Countdown) { game.Run.Phase = RunPhase.Paused; game.Action(); }
                else game.Run.Phase = phase;
                float time = visual.VisualTime;
                before = Snapshot(visual);
                for (int i = 0; i < 3; i++) { game.Advance(1f/120); game.presentation.Sync(game.Run); }
                Expect(time == visual.VisualTime && before.SequenceEqual(Snapshot(visual)), "Power waves freeze during " + phase);
            }
            game.Run.Phase = RunPhase.PowerChoice;
            game.powerButtons[(int)PowerKind.Double].onClick.Invoke();
            game.presentation.Sync(game.Run);
            Expect(visual.MagnetVisible && visual.DoubleVisible, "Magnet and double chip VFX coexist after actual card selections");
            capture("power-vfx-combined.png");
            game.Run.Effects[(int)PowerKind.Magnet] = .001f;
            game.Advance(1f/120); game.presentation.Sync(game.Run);
            Expect(!visual.MagnetVisible && visual.DoubleVisible, "Expired magnet hides while double chip energy remains");
            before = Snapshot(visual);
            for (int i = 0; i < 20; i++) { game.Advance(1f/120); game.presentation.Sync(game.Run); }
            Expect(!before.SequenceEqual(Snapshot(visual)), "Double chip energy trails animate independently");
            capture("power-vfx-double.png");
            game.Run.Phase = RunPhase.Result; game.presentation.Sync(game.Run);
            Expect(!visual.MagnetVisible && !visual.DoubleVisible, "Result hides remaining power visuals");
            game.StartRun(); game.presentation.Sync(game.Run);
            Expect(!visual.MagnetVisible && !visual.DoubleVisible, "Restart clears both power visuals");
            return checks;
        }
        static Vector3[] Snapshot(MetroPowerVisuals visual)
        {
            var points = new List<Vector3>();
            foreach (var line in visual.transform.Find("Board power fields").GetComponentsInChildren<LineRenderer>())
            {
                if (!line.enabled || !line.gameObject.activeInHierarchy) continue;
                for (int i = 0; i < line.positionCount; i++) points.Add(line.GetPosition(i));
            }
            return points.ToArray();
        }
    }
}
