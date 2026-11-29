using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MetroDrift.Editor
{
    public static class MetroChallengeChecks
    {
        public static IEnumerable<string> Rules(MetroRoute route)
        {
            Require(route.items.All(item => item.kind != ItemKind.Power), "There are no power pickups on the station route");
            yield return "Road chips remain; powers only come from checkpoint cards";
            foreach (int hz in new[] { 30, 60, 120 })
            {
                var upright = At(route, 68, -1);
                var ducking = At(route, 68, -1);
                Require(ducking.Duck() && !ducking.Duck() && !ducking.Jump(), "A crouch starts once and blocks jump");
                Until(upright, 76, hz);
                Until(ducking, 76, hz);
                Require(upright.Phase == RunPhase.Result && ducking.Phase == RunPhase.Running,
                        "Tunnel collision distinguishes full rider and ducked rider");
                var early = At(route, 60, -1);
                early.Duck();
                Until(early, 76, hz);
                Require(early.Phase == RunPhase.Result, "Crouch expires before the opening if triggered too early");
                yield return "Tunnel requires a timed duck at " + hz + " Hz";
            }
            var cart = At(route, 87, 1);
            var jumping = At(route, 87, 1);
            jumping.Jump();
            Until(cart, 92, 120);
            Until(jumping, 92, 120);
            Require(cart.Phase == RunPhase.Result && jumping.Phase == RunPhase.Running, "Cart collides upright and clears when jumped");
            yield return "Luggage cart can be jumped";

            var side = At(route, 68, -1);
            side.Duck();
            Until(side, 72, 120);
            side.Move(1);
            Until(side, 75, 120);
            Require(side.Phase == RunPhase.Result && side.Reason.Contains("yan duvar"), "Tunnel side cladding blocks lateral movement");
            yield return "Tunnel side cannot be crossed from inside even while crouched";

            foreach (var kind in new[] { ItemKind.Tunnel, ItemKind.Overhead })
            {
                foreach (bool shielded in new[] { true, false })
                {
                    var protectedRun = At(route, 0, 0);
                    protectedRun.Items.Clear();
                    var opening = route.items.First(item => item.kind == kind).Copy();
                    opening.lane = 0;
                    opening.z = 4;
                    protectedRun.Items.Add(opening);
                    if (shielded) protectedRun.Effects[(int)PowerKind.Shield] = route.shieldSeconds;
                    else protectedRun.Invulnerable = 1;
                    Until(protectedRun, 6, 120);
                    Require(protectedRun.Phase == RunPhase.Result && !protectedRun.Won &&
                            protectedRun.ShieldBlocks == 0 && (shielded ? protectedRun.Shield : protectedRun.Invulnerable > 0),
                            kind + " must end the run even with " + (shielded ? "shield" : "impact invulnerability"));
                }
                yield return kind + " collision remains fatal with shield or impact invulnerability";
            }

            Require(route.powerDistances.SequenceEqual(new[] { 105f, 235f }),
                    "Power checkpoints are spaced 130m apart at 105m and 235m");
            var gate = At(route, 104, 0);
            gate.Items.Clear();
            Require(!gate.SelectPower(PowerKind.Magnet), "Power choice outside checkpoint is rejected");
            Until(gate, 106, 30);
            Require(gate.Phase == RunPhase.PowerChoice && gate.Distance == 105, "Checkpoint stops exactly at 105m");
            float time = gate.Time;
            gate.Step(20);
            Require(gate.Time == time && gate.Distance == 105 && gate.Effects.All(value => value == 0), "Checkpoint freezes time");
            Require(gate.SelectPower(PowerKind.Double) && !gate.SelectPower(PowerKind.Shield) &&
                    gate.ChoicesMade == 1 && gate.Effects[1] == route.doubleSeconds && gate.Effects[2] == 0,
                    "Checkpoint accepts only one chosen effect");
            yield return "Checkpoint freezes and grants exactly one selected power";
            Until(gate, 236, 60);
            Require(gate.Phase == RunPhase.PowerChoice && gate.Distance == 235 &&
                    gate.SelectPower(PowerKind.Magnet) && gate.ChoicesMade == 2,
                    "Second power can be chosen exactly at 235m");
            Until(gate, route.finish, 60);
            Require(gate.Won && gate.ChoicesMade == 2, "There is no third power checkpoint");
            yield return "Both scheduled checkpoints open and no extra choice interrupts the route";
        }

        public static IEnumerable<string> Scene(MetroGame game, Action<string> capture)
        {
            game.StartRun();
            game.Run.Distance = 66;
            game.Run.X = game.Run.Target = -1;
            capture("art04-tunnel-approach.png");
            game.StartRun();
            game.Run.Distance = 68;
            game.Run.X = game.Run.Target = -1;
            game.presentation.Sync(game.Run);
            float standing = game.presentation.body.localPosition.y;
            game.Duck();
            for (int i = 0; i < 52; i++)
            {
                game.Advance(1f / 120);
                game.presentation.Sync(game.Run);
            }
            float top = game.presentation.body.GetComponentsInChildren<SkinnedMeshRenderer>()
                            .SelectMany(MetroChecks.SkinnedWorldVertices).Max(vertex => vertex.y);
            Require(game.Run.Phase == RunPhase.Running && game.presentation.Motion.Crouch > .95f &&
                    standing - game.presentation.body.localPosition.y > .42f && game.presentation.MaxFootError() < .025f &&
                    top <= .84f * game.presentation.heightScale + .035f,
                    $"Skinned crouch stays below the opening with planted feet (mesh top {top:F2})");
            capture("art04-tunnel-crouch.png");
            int tunnelIndex = game.Run.Items.FindIndex(item => item.kind == ItemKind.Tunnel);
            var tunnel = game.presentation.courseObjects[tunnelIndex];
            var roof = tunnel.GetComponentsInChildren<MeshRenderer>()
                             .First(renderer => renderer.name.StartsWith("Tunnel roof panel"));
            float expectedOpening = game.Run.Items[tunnelIndex].y * game.presentation.heightScale;
            Require(Mathf.Abs(roof.bounds.min.y - expectedOpening) < .08f,
                    "Rendered tunnel underside matches collision clearance above the platform");
            yield return "Rendered tunnel underside matches collision clearance above the platform";
            Require(tunnel.GetComponentsInChildren<Renderer>()
                    .Where(renderer => renderer.name.StartsWith("Tunnel roof panel"))
                    .All(renderer => !renderer.enabled),
                    "Tunnel ceiling cutaway keeps the rider and the route in view");
            yield return "3D crouch fits the actual tunnel while feet remain attached and camera sees the rider";

            foreach (PowerKind power in Enum.GetValues(typeof(PowerKind)))
            {
                game.StartRun();
                game.Run.Distance = 104.9f;
                game.Advance(1f / 30);
                Require(game.powerChoice.activeInHierarchy && game.powerButtons.Length == 3 && game.powerChoiceDistance.text == "105 m",
                        "Three cards are shown at the checkpoint");
                if (power == PowerKind.Shield) capture("art04-power-choice.png");
                game.powerButtons[(int)power].onClick.Invoke();
                Require(game.Run.Phase == RunPhase.Running && !game.powerChoice.activeSelf &&
                        game.Run.Pickups[(int)power] == 1 && game.Run.Effects.Count(effect => effect > 0) == 1 &&
                        game.Run.Effects[(int)power] > 0,
                        "Actual card button activates only " + power + " and resumes");
                yield return power + " checkpoint button activates its power and resumes play";
            }
            game.StartRun();
        }

        static MetroRun At(MetroRoute route, float distance, int lane)
        {
            return new MetroRun(route) { Phase = RunPhase.Running, Distance = distance, X = lane, Target = lane };
        }

        static void Until(MetroRun run, float distance, int hz)
        {
            for (int frame = 0; frame < 2000 && run.Phase == RunPhase.Running && run.Distance < distance; frame++)
                run.Step(1f / hz);
        }

        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
