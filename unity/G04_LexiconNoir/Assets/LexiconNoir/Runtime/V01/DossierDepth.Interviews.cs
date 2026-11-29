using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LexiconNoir.V01
{
    public sealed partial class DossierShell
    {
        readonly List<UnityEngine.UI.Button> depthQuestionButtons = new List<UnityEngine.UI.Button>();
        readonly Dictionary<string, UnityEngine.UI.Button> depthQuestionById = new Dictionary<string, UnityEngine.UI.Button>();
        public IReadOnlyList<UnityEngine.UI.Button> DepthQuestionButtons => depthQuestionButtons;
        public UnityEngine.UI.Button GetDepthQuestionButton(string id) => id != null && depthQuestionById.TryGetValue(id, out var button) ? button : null;
        public bool DepthContradictionAvailable(string id)
        {
            var question = DepthDefinition?.contradictions?.FirstOrDefault(q => q.id == id);
            return question != null && notes.Contains(question.suspectId + "|time") && question.sourceEvidenceIds.All(found.Contains) &&
                (string.IsNullOrEmpty(question.requiredComparisonId) || DepthSolvedComparisons.Contains(question.requiredComparisonId) || MechanicSupportsComparison(question.requiredComparisonId));
        }
        public void AppendDepthQuestionPicker()
        {
            depthQuestionButtons.Clear();
            depthQuestionById.Clear();
            if (Case == null) return;
            string suspectId = Case.suspects[Selected].id;
            foreach (var question in DepthDefinition?.contradictions ?? Array.Empty<DepthContradiction>())
            {
                if (question.suspectId != suspectId || !DepthContradictionAvailable(question.id)) continue;
                string id = question.id;
                var button = RoomApplication.Action(modalBody, "İfadeyi kayıtla karşılaştır", () => AskDepthContradiction(id));
                depthQuestionButtons.Add(button);
                depthQuestionById[id] = button;
            }
        }
        public bool AskDepthContradiction(string id)
        {
            if (!DepthInputReady || !DepthContradictionAvailable(id)) return false;
            var question = DepthDefinition.contradictions.First(q => q.id == id);
            int person = Array.FindIndex(Case.suspects, s => s.id == question.suspectId);
            if (person < 0) return false;
            // Reading another person's file never changes selection; asking explicitly does.
            if (Selected != person) SelectSuspect(person);
            CloseNotebook(); CloseModal();
            Navigate(DossierPage.Interrogation, false);
            bool first = !DepthRecordedContradictions.Contains(id);
            if (first) depthProgress.recordedContradictions = DepthAdd(depthProgress.recordedContradictions, id);
            Save();
            ShowInterviewResponse(question.question, question.revisedAnswer);
            return first;
        }
        public void AppendDepthInterview(Transform parent, string suspectId)
        {
            foreach (var question in DepthDefinition?.contradictions ?? Array.Empty<DepthContradiction>())
            {
                if (question.suspectId != suspectId) continue;
                if (DepthRecordedContradictions.Contains(question.id))
                {
                    ReadingText(parent, question.question, true);
                    ReadingText(parent, question.opening);
                    ReadingText(parent, question.revisedAnswer);
                    ReadingText(parent, question.interpretation);
                }
                else if (DepthContradictionAvailable(question.id))
                {
                    string id = question.id;
                    ReadingAction(parent, "İfadeyi kayıtla karşılaştır", () => AskDepthContradiction(id));
                }
            }
        }
    }
}
