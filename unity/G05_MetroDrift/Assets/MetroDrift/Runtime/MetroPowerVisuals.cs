using UnityEngine;
using UnityEngine.Rendering;

namespace MetroDrift
{
    // Visuals consume the simulation clock: pause, countdown and card selection freeze them.
    // The small fixed line pool is built once; no particle simulation or per-frame allocation.
    public sealed class MetroPowerVisuals : MonoBehaviour
    {
        const int RingPoints = 64;
        const int StreakPoints = 24;
        readonly LineRenderer[] magnetRings = new LineRenderer[3];
        readonly LineRenderer[] magnetStreaks = new LineRenderer[4];
        readonly LineRenderer[] doubleTrails = new LineRenderer[2];
        readonly Vector3[] ringBuffer = new Vector3[RingPoints];
        readonly Vector3[] streakBuffer = new Vector3[StreakPoints];
        LineRenderer doublePulse;
        Transform root;
        Material material;
        string runId;
        int magnetPickups, doublePickups;
        float magnetStartedAt, doubleStartedAt;
        bool wasMagnet, wasDouble;

        public bool MagnetVisible { get; private set; }
        public bool DoubleVisible { get; private set; }
        public bool ReducedEffects;
        public float VisualTime { get; private set; }
        public float MagnetActivationAge => Mathf.Max(0, VisualTime - magnetStartedAt);
        public float DoubleActivationAge => Mathf.Max(0, VisualTime - doubleStartedAt);
        public int RendererCount => root ? 10 : 0;

        public void Sync(MetroRun run, Transform rider, Transform board)
        {
            EnsureCreated();
            if (runId != run.Id)
            {
                Clear();
                runId = run.Id;
                magnetPickups = doublePickups = 0;
                magnetStartedAt = doubleStartedAt = run.Time;
            }
            VisualTime = run.Time;
            bool magnet = run.Effects[(int)PowerKind.Magnet] > 0;
            bool doubled = run.Effects[(int)PowerKind.Double] > 0;
            if (magnet && (!wasMagnet || magnetPickups != run.Pickups[(int)PowerKind.Magnet])) magnetStartedAt = run.Time;
            if (doubled && (!wasDouble || doublePickups != run.Pickups[(int)PowerKind.Double])) doubleStartedAt = run.Time;
            magnetPickups = run.Pickups[(int)PowerKind.Magnet];
            doublePickups = run.Pickups[(int)PowerKind.Double];
            wasMagnet = magnet;
            wasDouble = doubled;
            bool inSession = run.Phase != RunPhase.Ready && run.Phase != RunPhase.Result;
            MagnetVisible = magnet && inSession;
            DoubleVisible = doubled && inSession;

            // Follow board translation/slope without inheriting kickflip roll or shove-it spin.
            root.position = board.position;
            root.rotation = rider.rotation;
            root.localScale = Vector3.one;
            for (int i = 0; i < magnetRings.Length; i++) magnetRings[i].enabled = MagnetVisible&&(!ReducedEffects||i==0);
            for (int i = 0; i < magnetStreaks.Length; i++) magnetStreaks[i].enabled = MagnetVisible&&!ReducedEffects;
            for (int i = 0; i < doubleTrails.Length; i++) doubleTrails[i].enabled = DoubleVisible&&!ReducedEffects;
            doublePulse.enabled = DoubleVisible;
            if (MagnetVisible) DrawMagnet(run);
            if (DoubleVisible) DrawDouble(run);
        }

        void EnsureCreated()
        {
            if (root) return;
            var shader = Resources.Load<Shader>("MetroPowerField");
            if (!shader) throw new System.InvalidOperationException("MetroPowerField shader is missing from Resources.");
            material = new Material(shader) { name = "Runtime neon power field", hideFlags = HideFlags.DontSave };
            root = new GameObject("Board power fields").transform;
            root.SetParent(transform, false);
            for (int i = 0; i < magnetRings.Length; i++) magnetRings[i] = CreateLine("Magnet attraction wave " + i, RingPoints, true, .075f);
            for (int i = 0; i < magnetStreaks.Length; i++) magnetStreaks[i] = CreateLine("Magnet inward energy " + i, StreakPoints, false, .045f);
            for (int i = 0; i < doubleTrails.Length; i++) doubleTrails[i] = CreateLine("Double gold energy trail " + i, StreakPoints, false, .095f);
            doublePulse = CreateLine("Double activation halo", RingPoints, true, .065f);
        }

        LineRenderer CreateLine(string name, int points, bool loop, float width)
        {
            var line = new GameObject(name).AddComponent<LineRenderer>();
            line.transform.SetParent(root, false);
            line.sharedMaterial = material;
            line.useWorldSpace = false;
            line.positionCount = points;
            line.loop = loop;
            line.widthMultiplier = width;
            line.alignment = LineAlignment.View;
            line.numCornerVertices = 2;
            line.numCapVertices = loop ? 0 : 2;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.lightProbeUsage = LightProbeUsage.Off;
            line.reflectionProbeUsage = ReflectionProbeUsage.Off;
            line.enabled = false;
            return line;
        }

        void DrawMagnet(MetroRun run)
        {
            float remaining = run.Effects[(int)PowerKind.Magnet];
            float fade = Mathf.Clamp01(remaining / .6f);
            float burst = ReducedEffects ? 0 : 1 - Mathf.Clamp01(MagnetActivationAge / .65f);
            for (int i = 0; i < magnetRings.Length; i++)
            {
                float phase = ReducedEffects ? .55f : Mathf.Repeat(MagnetActivationAge * .85f + i / 3f, 1);
                float radius = Mathf.Lerp(1.12f, .34f, phase) + burst * .12f;
                for (int j = 0; j < RingPoints; j++)
                {
                    float angle = j * Mathf.PI * 2 / RingPoints;
                    ringBuffer[j] = new Vector3(Mathf.Cos(angle) * radius, -.035f + .10f * (1-phase), Mathf.Sin(angle) * radius * 1.28f);
                }
                magnetRings[i].SetPositions(ringBuffer);
                var tint = i == 1 ? new Color(.95f, .09f, .75f, 1) : new Color(.08f, .88f, 1, 1);
                tint.a = fade * .85f * Mathf.Sin(phase * Mathf.PI);
                SetTint(magnetRings[i], tint, tint);
            }
            if(ReducedEffects)return;
            for (int i = 0; i < magnetStreaks.Length; i++)
            {
                float orbit = VisualTime * 1.7f + i * Mathf.PI * .5f;
                for (int j = 0; j < StreakPoints; j++)
                {
                    float p = j / (float)(StreakPoints - 1);
                    float radius = Mathf.Lerp(1.10f, .35f, p);
                    float angle = orbit + p * .65f;
                    streakBuffer[j] = new Vector3(Mathf.Cos(angle) * radius, .025f + .09f * Mathf.Sin(p*Mathf.PI), Mathf.Sin(angle) * radius * 1.28f);
                }
                magnetStreaks[i].SetPositions(streakBuffer);
                SetTint(magnetStreaks[i], new Color(.04f, .75f, 1, fade*.04f), new Color(.12f, .95f, 1, fade*.85f));
            }
        }

        void DrawDouble(MetroRun run)
        {
            float fade = Mathf.Clamp01(run.Effects[(int)PowerKind.Double] / .6f);
            float burst = ReducedEffects ? 0 : 1 - Mathf.Clamp01(DoubleActivationAge / .65f);
            for (int side = 0; !ReducedEffects&&side < doubleTrails.Length; side++)
            {
                float sign = side == 0 ? -1 : 1;
                for (int j = 0; j < StreakPoints; j++)
                {
                    float p = j / (float)(StreakPoints - 1);
                    streakBuffer[j] = new Vector3(sign * (.24f + p*.11f) + Mathf.Sin(VisualTime*8-p*7)*.028f*p,
                        -.015f + .025f*Mathf.Sin(VisualTime*6-p*5), -.27f - p*(1.7f+burst*.4f));
                }
                doubleTrails[side].SetPositions(streakBuffer);
                SetTint(doubleTrails[side], new Color(1, .74f, .10f, fade*.95f), new Color(1, .30f, .04f, 0));
            }
            float pulse = ReducedEffects ? .5f : .5f+.5f*Mathf.Sin(DoubleActivationAge*5);
            float radius = .46f + pulse*.10f + burst*.55f;
            for (int j = 0; j < RingPoints; j++)
            {
                float angle = j*Mathf.PI*2/RingPoints;
                ringBuffer[j] = new Vector3(Mathf.Cos(angle)*radius, -.03f, Mathf.Sin(angle)*radius*1.3f);
            }
            doublePulse.SetPositions(ringBuffer);
            var gold = new Color(1, .73f, .08f, fade*(.32f+pulse*.18f+burst*.35f));
            SetTint(doublePulse, gold, gold);
        }

        static void SetTint(LineRenderer line, Color start, Color end)
        {
            line.startColor = start;
            line.endColor = end;
        }

        public void Clear()
        {
            runId = null;
            wasMagnet = wasDouble = MagnetVisible = DoubleVisible = false;
            VisualTime = 0;
            if (!root) return;
            for (int i = 0; i < magnetRings.Length; i++) magnetRings[i].enabled = false;
            for (int i = 0; i < magnetStreaks.Length; i++) magnetStreaks[i].enabled = false;
            for (int i = 0; i < doubleTrails.Length; i++) doubleTrails[i].enabled = false;
            doublePulse.enabled = false;
        }

        void OnDestroy()
        {
            if (material) Destroy(material);
            if (root) Destroy(root.gameObject);
        }
    }
}
