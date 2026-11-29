using System;
using System.Collections.Generic;
using UnityEngine;

namespace MetroDrift
{
    // Contact-preserving artistic wallride poses. Simulation, points, collision,
    // input and the canonical wall lane/height are never modified here.
    public partial class MetroPresentation
    {
        Vector3 wallStyleNoseSupport;
        bool wallStyleInitialized;
        string wallStyleRunId;
        long wallStyleContactId;
        float wallStyleEndDistance;
        public string SelectedMoveStyleId=MetroMoveStyleCatalog.Automatic;
        string runMoveStyle=MetroMoveStyleCatalog.Automatic;
        public Vector3 WallStyleNoseSupportLocal=>wallStyleNoseSupport;

        // 0=tail press, 1=nose press, 2=restrained slash/revert; -1=no contact.
        public int WallStyleVariant { get; private set; } = -1;
        public bool WallStyleActive { get; private set; }
        public float WallStyleEnvelope { get; private set; }
        public Vector3 WallStyleEuler { get; private set; }
        public Vector3 WallStyleSupportBefore { get; private set; }
        public Vector3 WallStyleSupportAfter { get; private set; }
        public Vector3 WallStyleSupportLocal { get; private set; }
        public float WallStyleSupportError => Vector3.Distance(WallStyleSupportBefore, WallStyleSupportAfter);
        public int WallStyleSourceVertexCount { get; private set; }

        // Once in Awake, after InitializeStreetMotion has found the actual rear
        // support. The front anchor is also measured from the approved PULSE C
        // mesh rather than guessed from a hidden legacy wheel transform.
        void InitializeWallStyle()
        {
            if (wallStyleInitialized) return;
            var points = new List<Vector3>();
            foreach (var filter in board.GetComponentsInChildren<MeshFilter>(true))
            {
                var renderer = filter.GetComponent<Renderer>();
                if (!MetroGhostController.VisibleSourceRenderer(renderer, board)) continue;
                bool approved = false;
                foreach (var material in renderer.sharedMaterials)
                    if (material && material.name.StartsWith("PULSE_", StringComparison.Ordinal)) approved = true;
                if (!approved) continue;
                var mesh = filter.sharedMesh;
                if (!mesh || !mesh.isReadable)
                    throw new InvalidOperationException("Wall style requires readable approved PULSE C mesh");
                var matrix = board.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                var vertices = mesh.vertices;
                for (int i = 0; i < vertices.Length; i++) points.Add(matrix.MultiplyPoint3x4(vertices[i]));
            }
            if (points.Count == 0) throw new InvalidOperationException("PULSE C wall-style support mesh is missing");
            WallStyleSourceVertexCount = points.Count;
            float minZ = float.PositiveInfinity, maxZ = float.NegativeInfinity;
            float minY = float.PositiveInfinity, maxY = float.NegativeInfinity;
            foreach (var point in points)
            {
                minZ = Mathf.Min(minZ, point.z); maxZ = Mathf.Max(maxZ, point.z);
                minY = Mathf.Min(minY, point.y); maxY = Mathf.Max(maxY, point.y);
            }
            if (maxZ - minZ < .1f) throw new InvalidOperationException("PULSE C nose/tail extent is invalid");
            float frontLimit = maxZ - (maxZ - minZ) * .25f;
            float bottom = float.PositiveInfinity;
            foreach (var point in points) if (point.z >= frontLimit) bottom = Mathf.Min(bottom, point.y);
            float band = Mathf.Max(.001f, (maxY - minY) * .01f);
            Vector3 total = Vector3.zero; int count = 0;
            foreach (var point in points)
                if (point.z >= frontLimit && point.y <= bottom + band) { total += point; count++; }
            if (count == 0) throw new InvalidOperationException("PULSE C nose support vertices are missing");
            wallStyleNoseSupport = total / count;
            wallStyleInitialized = true;
            ResetWallStyle();
        }

        void ResetWallStyle()
        {
            wallStyleRunId = null; wallStyleContactId = 0; wallStyleEndDistance = 0;
            ClearWallStylePose();
        }

        void ClearWallStylePose()
        {
            WallStyleVariant = -1; WallStyleActive = false; WallStyleEnvelope = 0;
            WallStyleEuler = Vector3.zero;
            WallStyleSupportBefore = WallStyleSupportAfter = WallStyleSupportLocal = Vector3.zero;
        }

        // After ApplyStreetBoardPose, before torso and leg IK. Every Sync first
        // rebuilds the canonical board pose, so this layer cannot compound on
        // repeated rendering at the same simulation timestamp.
        void ApplyWallStyleBoardPose(MetroRun run)
        {
            if (!wallStyleInitialized) throw new InvalidOperationException("InitializeWallStyle must run in Awake");
            if (wallStyleRunId != run.Id)
            {
                ResetWallStyle(); wallStyleRunId = run.Id;
                runMoveStyle=MetroMoveStyleCatalog.Sanitize(SelectedMoveStyleId);
            }
            if (!run.WallRiding || run.WallRideId <= 0 || run.Grounded ||
                run.City180Active || run.Boardsliding || run.Manualing ||
                run.Phase == RunPhase.Ready || run.Phase == RunPhase.Result)
            {
                wallStyleContactId = 0;
                ClearWallStylePose();
                return;
            }
            if (wallStyleContactId != run.WallRideId)
            {
                wallStyleContactId = run.WallRideId;
                WallStyleVariant = MetroMoveStyleCatalog.Variant(runMoveStyle,(int)((run.WallRideId % 3 + run.WallRideEntries % 3) % 3));
                wallStyleEndDistance = run.Distance;
                // A contact change happens once, never a per-frame route query.
                foreach (var item in run.Items)
                    if (item.kind == ItemKind.WallRide && item.instanceId == run.WallRideId)
                    { wallStyleEndDistance = item.z + item.length; break; }
            }
            float travel = Mathf.Max(0, run.CurrentWallRideDistance);
            float remaining = Mathf.Max(0, wallStyleEndDistance - run.Distance);
            float enter = Mathf.SmoothStep(0, 1, Mathf.Clamp01(travel / 1.3f));
            float leave = Mathf.SmoothStep(0, 1, Mathf.Clamp01(remaining / 1.8f));
            float rhythm = .88f + .12f * Mathf.Sin(travel * .65f);
            WallStyleEnvelope = enter * leave * rhythm * (ReducedCameraMotion ? .30f : 1f);
            WallStyleActive = true;
            float side = run.WallRideLane;
            switch (WallStyleVariant)
            {
                case 0: // tail press: nose lifted, shoulder counters into the wall
                    WallStyleEuler = new Vector3(-7f, side * 3f, side * 1.5f) * WallStyleEnvelope;
                    WallStyleSupportLocal = rearSupportLocal;
                    break;
                case 1: // nose press: rear lifted around the actual nose contact
                    WallStyleEuler = new Vector3(7f, -side * 3f, -side * 1.5f) * WallStyleEnvelope;
                    WallStyleSupportLocal = wallStyleNoseSupport;
                    break;
                default: // shallow slash/revert, with no attached full spin
                    float slash = Mathf.Sin(travel * .35f);
                    WallStyleEuler = new Vector3(-2f, side * 12f * slash, side * 2f) * WallStyleEnvelope;
                    WallStyleSupportLocal = rearSupportLocal;
                    break;
            }
            WallStyleSupportBefore = board.TransformPoint(WallStyleSupportLocal);
            board.localRotation *= Quaternion.Euler(WallStyleEuler);
            board.position += WallStyleSupportBefore - board.TransformPoint(WallStyleSupportLocal);
            WallStyleSupportAfter = board.TransformPoint(WallStyleSupportLocal);
            // The attached pose is never carried into the existing uncaught air
            // pose. WallEnd is already ramped to neutral; jump/lane/impact exits
            // recover through the established street root and foot launch blend.
        }

        // After ApplyCitySecondaryPose, before Solve: hands and torso balance
        // against the board press, while both feet use the rotated deck targets.
        void ApplyWallStyleUpperPose(MetroRun run)
        {
            if (!WallStyleActive || !run.WallRiding) return;
            float amount = WallStyleEnvelope;
            float press = WallStyleVariant == 0 ? -1 : WallStyleVariant == 1 ? 1 : 0;
            float side = run.WallRideLane;
            if (bones.TryGetValue("Spine", out var spine))
                spine.localRotation *= Quaternion.Euler(press * 5f * amount,
                    -WallStyleEuler.y * .35f, -side * 4f * amount);
            if (bones.TryGetValue("Head", out var head))
                head.localRotation *= Quaternion.Euler(-press * 2f * amount,
                    side * 4f * amount, side * 2f * amount);
            if (bones.TryGetValue("UpperArmL", out var left))
                left.localRotation *= Quaternion.Euler((4f - press * 5f) * amount, 0, -7f * amount);
            if (bones.TryGetValue("UpperArmR", out var right))
                right.localRotation *= Quaternion.Euler((4f + press * 5f) * amount, 0, 7f * amount);
        }
    }
}
