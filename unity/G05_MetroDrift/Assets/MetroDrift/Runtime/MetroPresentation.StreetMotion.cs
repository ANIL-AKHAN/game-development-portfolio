// OFF-ASSETS S9 DRAFT. Root promotes after S8 and makes MetroPresentation partial.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MetroDrift
{
    public partial class MetroPresentation
    {
        float wallBankProgress, manualProgress;
        int lastStreetWallLane;
        Vector3 rearSupportLocal;
        bool streetMotionInitialized;
        public float WallBankBlend => Mathf.SmoothStep(0, 1, wallBankProgress);
        public float ManualBlend => Mathf.SmoothStep(0, 1, manualProgress);
        public Vector3 RearSupportWorld => board.TransformPoint(rearSupportLocal);
        public Vector3 RearSupportLocal => rearSupportLocal;
        public int RearSupportSourceVertexCount { get; private set; }
        public Vector3 ManualWeightOffset => new Vector3(0, 0, -.045f * ManualBlend);

        // One initialization scan. The approved FBX is one joined mesh, so hidden
        // legacy Wheel transforms/material names cannot identify its rear contact.
        void InitializeStreetMotion()
        {
            if (streetMotionInitialized) return;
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
                    throw new InvalidOperationException("Street motion requires the visible PULSE C source mesh Read/Write enabled");
                var matrix = board.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                var vertices = mesh.vertices; // Copied exactly once per visible approved mesh.
                for (int i = 0; i < vertices.Length; i++) points.Add(matrix.MultiplyPoint3x4(vertices[i]));
            }
            if (points.Count == 0) throw new InvalidOperationException("No visible approved PULSE C board mesh for rear support");
            RearSupportSourceVertexCount = points.Count;
            float minZ = float.PositiveInfinity, maxZ = float.NegativeInfinity;
            float minY = float.PositiveInfinity, maxY = float.NegativeInfinity;
            foreach (var point in points)
            { minZ = Mathf.Min(minZ, point.z); maxZ = Mathf.Max(maxZ, point.z); minY = Mathf.Min(minY, point.y); maxY = Mathf.Max(maxY, point.y); }
            if (maxZ - minZ < .1f) throw new InvalidOperationException("PULSE C board forward/rear extent is invalid");
            float rearLimit = minZ + (maxZ - minZ) * .25f;
            float rearBottom = float.PositiveInfinity;
            foreach (var point in points) if (point.z <= rearLimit) rearBottom = Mathf.Min(rearBottom, point.y);
            float band = Mathf.Max(.001f, (maxY - minY) * .01f);
            Vector3 total = Vector3.zero; int count = 0;
            foreach (var point in points)
                if (point.z <= rearLimit && point.y <= rearBottom + band) { total += point; count++; }
            if (count == 0) throw new InvalidOperationException("PULSE C rear-quarter support vertices are missing");
            rearSupportLocal = total / count;
            streetMotionInitialized = true;
        }

        // Invoke after the normal canonical rider root position/rotation. No camera
        // rotation or collision coordinate is ever written by these presentation methods.
        void ApplyStreetRootPose(MetroRun run, float dt, bool snap)
        {
            if (!streetMotionInitialized) throw new InvalidOperationException("InitializeStreetMotion must run once in Awake");
            if (run.WallRiding) lastStreetWallLane = run.WallRideLane;
            if (snap)
            {
                wallBankProgress = run.WallRiding ? 1 : 0;
                manualProgress = run.Manualing ? 1 : 0;
                if (!run.WallRiding) lastStreetWallLane = 0;
            }
            else
            {
                dt = Mathf.Max(0, dt);
                wallBankProgress = Mathf.MoveTowards(wallBankProgress, run.WallRiding ? 1 : 0, dt / (run.WallRiding ? .10f : .14f));
                manualProgress = Mathf.MoveTowards(manualProgress, run.Manualing ? 1 : 0, dt / (run.Manualing ? .12f : .18f));
            }
            float wall = WallBankBlend;
            if (wall > 0)
            {
                rider.position += Vector3.right * (lastStreetWallLane * .32f * wall);
                rider.rotation = Quaternion.Slerp(rider.rotation, Quaternion.Euler(0, 0, lastStreetWallLane * 65), wall);
            }
        }

        // Invoke after the original normal/trick board pose and BEFORE the leg IK.
        // No fixed +.038 lift: the actual rear-wheel support determines translation.
        void ApplyStreetBoardPose(MetroRun run)
        {
            float manual = ManualBlend;
            if (manual <= 0) return;
            float ordinarySupportY = RearSupportWorld.y;
            board.localRotation = Quaternion.Slerp(board.localRotation, Quaternion.Euler(-10, 0, 0), manual);
            float targetY = Mathf.Lerp(ordinarySupportY, run.Y * heightScale + .006f, manual);
            board.position += Vector3.up * (targetY - RearSupportWorld.y);
        }
        void ApplyStreetSpinePose(Transform spine)
        {
            if (!spine) return;
            spine.localRotation *= Quaternion.Euler(ManualBlend * 6, 0, -lastStreetWallLane * WallBankBlend * 10);
        }
    }
}
