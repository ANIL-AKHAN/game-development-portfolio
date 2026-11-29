using System;
using System.Collections.Generic;
using UnityEngine;

namespace LexiconNoir.V01
{
    public sealed partial class DossierShell
    {
        [Serializable] sealed class EvidenceArtManifest
        {
            public EvidenceCaseArt[] cases;
        }

        [Serializable] sealed class EvidenceCaseArt
        {
            public string id;
            public EvidenceItemArt[] items;
        }

        [Serializable] sealed class EvidenceItemArt
        {
            public string id, title, detail;
            public int page, x, y, w, h;
        }

        // These points are in the painting's coordinates and lie on visible shelves,
        // tables, ledges, and floor areas. Maintain spacing between touch targets.
        static readonly Vector2[] StudyEvidenceAnchors = {
            new Vector2(588, 503), new Vector2(1118, 418), new Vector2(1490, 350),
            new Vector2(238, 423), new Vector2(399, 306), new Vector2(1157, 687),
            new Vector2(420, 497), new Vector2(1320, 700)
        };

        static readonly Vector2[] NotaryEvidenceAnchors = {
            new Vector2(453, 418), new Vector2(162, 303), new Vector2(796, 252),
            new Vector2(1367, 435), new Vector2(1237, 284), new Vector2(907, 596),
            new Vector2(620, 390), new Vector2(1147, 604)
        };

        static readonly Vector2[] TheatreEvidenceAnchors = {
            new Vector2(700, 347), new Vector2(213, 387), new Vector2(944, 342),
            new Vector2(879, 624), new Vector2(1274, 367), new Vector2(1101, 594),
            new Vector2(1455, 552), new Vector2(279, 530)
        };

        static readonly Vector2[] CinemaEvidenceAnchors = {
            new Vector2(272, 481), new Vector2(718, 387), new Vector2(922, 291),
            new Vector2(1211, 309), new Vector2(1317, 542), new Vector2(1141, 445),
            new Vector2(423, 539), new Vector2(1403, 434)
        };

        readonly Dictionary<string, EvidenceItemArt[]> evidenceArtByCase = new Dictionary<string, EvidenceItemArt[]>(StringComparer.Ordinal);
        RectTransform caseEvidenceLayer;
        RectTransform evidenceUvMark;
        EvidenceItemArt[] currentEvidenceArt;

        public static Vector2[] EvidencePositionsForCase(CaseDefinition definition)
        {
            var expanded = ExpandedRoomCatalog.Find(definition.id);
            if (expanded != null) return (Vector2[])expanded.evidenceAnchors.Clone();
            switch (definition.id)
            {
                case "LN-01-A": return new[] { new Vector2(590, 512), new Vector2(1107, 415), new Vector2(1547, 347) };
                case "LN-05-A": return new[] { new Vector2(1458, 344), new Vector2(407, 307), new Vector2(563, 510) };
                case "LN-09-A": return new[] { new Vector2(1145, 414), new Vector2(1549, 351), new Vector2(212, 401) };
                case "LN-02-A": return new[] { new Vector2(434, 414), new Vector2(605, 404), new Vector2(1360, 295), new Vector2(367, 607) };
                case "LN-03-A": return new[] { new Vector2(1004, 349), new Vector2(1144, 339), new Vector2(1408, 292), new Vector2(1001, 453) };
                case "LN-01-B": return new[] { new Vector2(821, 290), new Vector2(1137, 319), new Vector2(1200, 197), new Vector2(1446, 485) };
            }

            string room = RoomKeyForCase(definition);
            var anchors = room == "Study" ? StudyEvidenceAnchors : room == "Notary" ? NotaryEvidenceAnchors : room == "Theatre" ? TheatreEvidenceAnchors : CinemaEvidenceAnchors;
            // Within each four-level block, a room occurs once in each case series.
            // Their two offsets remain in the same order in every block.
            int mainOffset = Array.IndexOf(MainRoomCycle, room);
            int alternateOffset = Array.IndexOf(AlternateRoomCycle, room);
            bool alternate = definition.id.EndsWith("-B", StringComparison.Ordinal);
            int ordinal = (definition.level - 1) / MainRoomCycle.Length * 2;
            if (alternate ? alternateOffset > mainOffset : mainOffset > alternateOffset)
                ordinal++;

            var result = new Vector2[definition.evidence.Length];
            int first = ordinal % anchors.Length;
            int spacing = ordinal / anchors.Length + 1;
            result[0] = anchors[first];
            for (int index = 1; index < result.Length; index++)
                result[index] = anchors[(first + spacing + index) % anchors.Length];
            return result;
        }

        void InitializeCaseEvidenceArt()
        {
            var asset = Resources.Load<TextAsset>("CaseEvidence/layouts");
            var manifest = asset ? JsonUtility.FromJson<EvidenceArtManifest>(asset.text) : null;
            if (manifest?.cases == null || manifest.cases.Length != catalog.cases.Length)
                throw new InvalidOperationException("Delil görsel listesi 100 vakayı kapsamalı.");

            foreach (var entry in manifest.cases)
            {
                if (entry == null || string.IsNullOrWhiteSpace(entry.id) || entry.items == null || !evidenceArtByCase.TryAdd(entry.id, entry.items))
                    throw new InvalidOperationException("Tekil ve geçerli vaka delil listesi gerekli.");
            }

            foreach (var definition in catalog.cases)
            {
                if (!evidenceArtByCase.TryGetValue(definition.id, out var items) || items.Length != definition.evidence.Length)
                    throw new InvalidOperationException("Vaka delil görselleri eksik: " + definition.id);

                int ultravioletDetails = 0;
                for (int index = 0; index < items.Length; index++)
                {
                    var item = items[index];
                    if (item == null || item.id != definition.evidence[index].id || string.IsNullOrWhiteSpace(item.title) ||
                        item.page < 0 || item.x < 0 || item.y < 0 || item.w <= 0 || item.h <= 0)
                        throw new InvalidOperationException("Delil görsel eşlemesi geçersiz: " + definition.evidence[index].id);
                    if (!string.IsNullOrWhiteSpace(item.detail))
                        ultravioletDetails++;
                }
                if (ultravioletDetails != 1)
                    throw new InvalidOperationException("Her vakada bir mor ışık ayrıntısı gerekli: " + definition.id);
            }

            // Presentation titles travel through the existing diary, dossier and
            // interrogation UI without changing clue IDs, deductions or saved state.
            foreach (var definition in catalog.cases)
            {
                var items = evidenceArtByCase[definition.id];
                for (int index = 0; index < items.Length; index++)
                    definition.evidence[index].title = items[index].title;
            }
        }

        public string GetEvidenceTitle(int index) =>
            Case != null && index >= 0 && index < Case.evidence.Length ? Case.evidence[index].title : string.Empty;

        public string GetEvidenceUvDetail(int index) =>
            currentEvidenceArt != null && index >= 0 && index < currentEvidenceArt.Length ? currentEvidenceArt[index].detail ?? string.Empty : string.Empty;

        public bool IsEvidenceUvVisible(int index) =>
            !string.IsNullOrEmpty(GetEvidenceUvDetail(index)) && evidenceUvMark && evidenceUvMark.gameObject.activeInHierarchy;

        void ClearCaseEvidence()
        {
            if (caseEvidenceLayer)
            {
                caseEvidenceLayer.gameObject.SetActive(false);
                Destroy(caseEvidenceLayer.gameObject);
            }
            caseEvidenceLayer = null;
            evidenceUvMark = null;
            foreach (var sprite in sceneSprites)
                if (sprite) Destroy(sprite);
            sceneSprites.Clear();
            sceneTargets.Clear();
        }

        void BuildCaseEvidence()
        {
            currentEvidenceArt = evidenceArtByCase[Case.id];
            var anchors = EvidencePositionsForCase(Case);
            caseEvidenceLayer = Rect(ActiveRoomRoot, "Case evidence");
            Stretch(caseEvidenceLayer);
            for (int index = 0; index < currentEvidenceArt.Length; index++)
            {
                var item = currentEvidenceArt[index];
                var atlas = Resources.Load<Texture2D>("CaseEvidence/atlas-" + item.page);
                if (!atlas || item.x + item.w > atlas.width || item.y + item.h > atlas.height)
                    throw new InvalidOperationException("Delil görsel bölgesi bulunamadı: " + item.id);
                var crop = new Rect(item.x, atlas.height - item.y - item.h, item.w, item.h);
                var art = Sprite.Create(atlas, crop, new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
                art.name = item.id;
                sceneSprites.Add(art);
                AddCaseEvidenceTarget(index, anchors[index], art);
            }
        }

        void AddCaseEvidenceTarget(int index, Vector2 anchor, Sprite art)
        {
            var style = EvidenceScenePresentation.For(Case.evidence[index].id);
            string room = RoomKeyForCase(Case);
            float artWidth = style.width * .78f;
            float artHeight = artWidth * (style.flat
                ? EvidenceScenePresentation.SurfaceScale(room, index, anchor.y, ActiveRoomRoot.rect.height) : .91f);
            var target = Rect(caseEvidenceLayer, "Evidence " + Case.evidence[index].id,
                Mathf.Max(64, artWidth + 16), Mathf.Max(54, artHeight + 18));
            target.anchorMin = target.anchorMax = new Vector2(0, 1);
            target.anchoredPosition = new Vector2(anchor.x, -anchor.y);
            var hit = target.gameObject.AddComponent<UnityEngine.UI.Image>();
            hit.color = Color.clear;
            var tap = target.gameObject.AddComponent<SceneEvidenceTarget>();
            tap.owner = this;
            tap.index = index;

            var picture = Rect(target, "Evidence object", artWidth, artHeight).gameObject.AddComponent<UnityEngine.UI.Image>();
            picture.sprite = art;
            // Flat paper follows the support plane; the full-size source sprite is
            // still returned by GetEvidenceArt for the inventory and dossier closeups.
            picture.preserveAspect = false;
            picture.rectTransform.localRotation = Quaternion.Euler(0, 0, style.angle);
            picture.color = EvidenceScenePresentation.IncidentLight(room, style.flat);
            picture.raycastTarget = false;
            var picking = target.gameObject.AddComponent<EvidenceSilhouetteRaycast>();
            picking.picture = picture.rectTransform;
            picking.style = style;
            sceneTargets.Add(target);

            if (string.IsNullOrWhiteSpace(GetEvidenceUvDetail(index)))
                return;

            evidenceUvMark = Rect(target, "UV detail contour", artWidth * .65f, 20);
            evidenceUvMark.anchoredPosition = new Vector2(0, -artHeight * .30f);
            var mark = evidenceUvMark.gameObject.AddComponent<EvidenceUvContour>();
            mark.color = new Color32(230, 172, 255, 255);
            mark.raycastTarget = false;
            evidenceUvMark.gameObject.SetActive(false);
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class EvidenceUvContour : UnityEngine.UI.MaskableGraphic
    {
        protected override void OnPopulateMesh(UnityEngine.UI.VertexHelper vertices)
        {
            vertices.Clear();
            var bounds = rectTransform.rect;
            // Broken contour follows the base of the object and reads as a shape.
            for (int mark = 0; mark < 5; mark++)
            {
                float start = Mathf.PI * (1.08f + mark * .19f);
                float end = start + Mathf.PI * .12f;
                Vector2 a = bounds.center + new Vector2(Mathf.Cos(start) * bounds.width * .48f, Mathf.Sin(start) * bounds.height * .46f);
                Vector2 b = bounds.center + new Vector2(Mathf.Cos(end) * bounds.width * .48f, Mathf.Sin(end) * bounds.height * .46f);
                Vector2 delta = (b - a).normalized;
                var normal = new Vector2(-delta.y, delta.x) * 1.55f;
                int first = vertices.currentVertCount;
                vertices.AddVert(a - normal, color, Vector2.zero);
                vertices.AddVert(a + normal, color, Vector2.zero);
                vertices.AddVert(b + normal, color, Vector2.zero);
                vertices.AddVert(b - normal, color, Vector2.zero);
                vertices.AddTriangle(first, first + 1, first + 2);
                vertices.AddTriangle(first, first + 2, first + 3);
            }
        }
    }
}
