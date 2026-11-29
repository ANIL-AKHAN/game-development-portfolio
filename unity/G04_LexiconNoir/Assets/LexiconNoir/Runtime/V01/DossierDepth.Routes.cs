using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LexiconNoir.V01
{
    public sealed partial class DossierShell
    {
        readonly Dictionary<string, UnityEngine.UI.Button> depthRouteButtons = new Dictionary<string, UnityEngine.UI.Button>();
        public UnityEngine.UI.Button ReturnDepthPrimaryButton { get; private set; }
        public UnityEngine.UI.Button GetDepthRouteButton(string id) => id != null && depthRouteButtons.TryGetValue(id, out var button) ? button : null;
        public bool DepthRouteAvailable(string id)
        {
            var route = DepthDefinition?.routes?.FirstOrDefault(r => r.id == id);
            return route != null && route.sourceEvidenceIds.All(found.Contains) && route.interactionIds.All(DepthCompletedInteractions.Contains);
        }
        void AppendDepthRoutes(Transform parent)
        {
            depthRouteButtons.Clear(); ReturnDepthPrimaryButton = null;
            if(!LinkedPrimaryAreaActive)return;
            foreach (var route in DepthDefinition?.routes ?? Array.Empty<DepthRoute>())
            {
                if (!DepthRouteAvailable(route.id)) continue;
                string id = route.id;
                ReadingText(parent, route.description);
                var button = ReadingAction(parent, (DepthVisitedRoutes.Contains(id) ? "✓ " : "") + route.title, () => VisitDepthRoute(id));
                depthRouteButtons[id] = button;
            }
            if (!string.IsNullOrEmpty(DepthZoneId) && DepthZoneId != "primary")
                ReturnDepthPrimaryButton = ReadingAction(parent, "Odanın ana görünümüne dön", ReturnDepthPrimary);
        }
        public bool VisitDepthRoute(string id)
        {
            if(!LinkedPrimaryAreaActive)return false;
            if (!DepthInputReady || !DepthRouteAvailable(id)) return false;
            var route = DepthDefinition.routes.First(r => r.id == id);
            int index = Array.FindIndex(Case.evidence, e => e.id == route.focusEvidenceId);
            if (index < 0 || !GetEvidenceTarget(index)) return false;
            bool firstVisit = !DepthVisitedRoutes.Contains(id);
            depthProgress.visitedRoutes = DepthAdd(depthProgress.visitedRoutes, id);
            depthProgress.zoneId = id;
            CloseNotebook(); CloseModal(); Navigate(DossierPage.CrimeScene, false);
            RestoreDepthRoomFocus(); Save();
            Notify("Aynı odadaki ikinci inceleme bölgesi açıldı. Deliller kendiliğinden kaydedilmez.");
            return firstVisit;
        }
        public void ReturnDepthPrimary()
        {
            if(!LinkedPrimaryAreaActive)return;
            if (!DepthInputReady || depthProgress == null) return;
            depthProgress.zoneId = "primary";
            CloseNotebook(); CloseModal(); Navigate(DossierPage.CrimeScene, false);
            app.gesture.ResetView(); Save();
        }
        // Called after the existing scene targets and default room view are ready.
        // Replay only camera presentation; never revisit the route or collect a clue.
        public void RestoreDepthRoomFocus()
        {
            if(!LinkedPrimaryAreaActive)return;
            if (app == null || app.gesture == null || depthProgress == null) return;
            if (DepthZoneId == "primary") { app.gesture.ResetView(); return; }
            if (string.IsNullOrEmpty(DepthZoneId) || !DepthVisitedRoutes.Contains(DepthZoneId) || !DepthRouteAvailable(DepthZoneId)) return;
            var route = DepthDefinition.routes.First(r => r.id == DepthZoneId);
            int index = Array.FindIndex(Case.evidence, e => e.id == route.focusEvidenceId);
            var target = GetEvidenceTarget(index);
            if (!target) return;
            app.gesture.SetZoom(1.7f); app.gesture.Focus(target);
        }
    }
}
