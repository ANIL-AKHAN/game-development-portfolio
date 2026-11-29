using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace LexiconNoir.V01
{
    // Cosmetic response only: it never collects evidence or spends a guess.
    public sealed class RoomDecorProp : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IPointerClickHandler, ICancelHandler
    {
        struct Press { public int generation, releasedFrame; }
        readonly Dictionary<int, Press> presses = new Dictionary<int, Press>();
        readonly List<int> expired = new List<int>();
        RoomDecorMotion module;
        RoomDecorDefinition definition;
        RoomDecorGraphic foreground, clean;
        RectTransform moving;
        Vector3 restPosition;
        Quaternion restRotation;
        Vector2 direction;
        float angle, distance, omega, value, velocity;
        bool animating, lightOn = true;
        int taps;

        public RoomDecorDefinition Definition => definition;
        public int Taps => taps;
        public bool IsAnimating => animating;
        public bool LightOn => lightOn;
        public float Phase => value;
        public RectTransform Moving => moving;

        internal void Initialize(RoomDecorMotion room, RoomDecorDefinition data,
            RoomDecorGraphic face, RoomDecorGraphic background, Vector2 worldSize)
        {
            module = room; definition = data; foreground = face; clean = background;
            moving = (RectTransform)transform; restPosition = moving.anchoredPosition3D; restRotation = moving.localRotation;
            direction = data.axis.sqrMagnitude > .0001f ? data.axis.normalized : data.kind == "Press" ? Vector2.up : Vector2.right;
            distance = Mathf.Clamp(Mathf.Abs(data.distance), 0, 2.25f);
            float radius = 0;
            foreach (var polygon in RoomDecorCatalog.Shapes(data))
                foreach (var p in polygon.points) radius = Mathf.Max(radius, Vector2.Scale(p - data.pivot, worldSize).magnitude);
            float cap = data.kind == "Turn" ? 8 : .6f;
            angle = Mathf.Min(Mathf.Abs(data.angle), cap, 2.25f / Mathf.Max(1, radius) * Mathf.Rad2Deg);
            omega = 12 / Mathf.Clamp(data.duration, .15f, 2);
            ResetToRest();
        }
        internal void ResetContext() { presses.Clear(); ResetToRest(); }
        bool Ready => module && module.InputReady && isActiveAndEnabled;
        public void OnPointerDown(PointerEventData e)
        {
            if (!Ready || e.button != PointerEventData.InputButton.Left) { presses.Remove(e.pointerId); return; }
            presses[e.pointerId] = new Press { generation = module.Generation, releasedFrame = -1 };
        }
        public void OnPointerUp(PointerEventData e)
        {
            if (!Ready || !presses.TryGetValue(e.pointerId, out var press) || press.generation != module.Generation)
            { presses.Remove(e.pointerId); return; }
            press.releasedFrame = Time.frameCount; presses[e.pointerId] = press;
        }
        public void OnPointerClick(PointerEventData e)
        {
            if (!presses.TryGetValue(e.pointerId, out var press)) return;
            presses.Remove(e.pointerId);
            if (!Ready || e.button != PointerEventData.InputButton.Left || press.generation != module.Generation ||
                press.releasedFrame != Time.frameCount || e.dragging ||
                !foreground.IsRaycastLocationValid(e.position, e.pressEventCamera ? e.pressEventCamera : module.EventCamera)) return;
            Activate();
        }
        public void OnCancel(BaseEventData e) => ResetContext();
        void OnDisable() => ResetContext();
        void OnApplicationPause(bool paused) { if (paused) ResetContext(); }
        void OnApplicationFocus(bool focused) { if (!focused) ResetContext(); }
        void LateUpdate()
        {
            if (presses.Count == 0) return;
            expired.Clear();
            foreach (var pair in presses)
                if (pair.Value.releasedFrame >= 0 && pair.Value.releasedFrame < Time.frameCount) expired.Add(pair.Key);
            foreach (var id in expired) presses.Remove(id);
        }
        public void Activate()
        {
            if (!Ready || definition == null) return;
            taps++;
            if (definition.kind == "Light") lightOn = !lightOn;
            else velocity = Mathf.Clamp(velocity + (taps % 2 == 1 ? 1 : -1) * omega * 1.85f, -omega * 2, omega * 2);
            animating = true;
            // Applying the current pose preserves continuity on rapid repeat taps.
            ApplyPose();
        }
        void Update()
        {
            if (presses.Count > 0 && !Ready) presses.Clear();
            Advance(Time.unscaledDeltaTime);
        }
        public void Advance(float seconds)
        {
            if (!animating || seconds <= 0 || !float.IsFinite(seconds)) return;
            float dt = Mathf.Min(seconds, 10);
            if (definition.kind == "Light")
            {
                float target = lightOn ? 0 : 1;
                float x = value - target, a = velocity + omega * x, decay = Mathf.Exp(-omega * dt);
                value = target + (x + a * dt) * decay;
                velocity = (velocity - omega * a * dt) * decay;
                if (Mathf.Abs(value - target) < .0002f && Mathf.Abs(velocity) < .005f)
                { value = target; velocity = 0; animating = false; }
            }
            else
            {
                const float damping = .72f;
                float decayRate = damping * omega, frequency = omega * Mathf.Sqrt(1 - damping * damping);
                float decay = Mathf.Exp(-decayRate * dt), cosine = Mathf.Cos(frequency * dt), sine = Mathf.Sin(frequency * dt);
                float old = value, speed = velocity;
                value = decay * (old * cosine + (speed + decayRate * old) / frequency * sine);
                velocity = decay * (speed * cosine - (decayRate * speed + omega * omega * old) / frequency * sine);
                value = Mathf.Clamp(value, -1, 1);
                if (Mathf.Abs(value) < .0002f && Mathf.Abs(velocity) < .005f) { value = velocity = 0; animating = false; }
            }
            ApplyPose();
        }
        public void ResetToRest()
        {
            value = velocity = 0; animating = false; lightOn = true;
            if (moving && foreground) ApplyPose();
        }
        void ApplyPose()
        {
            moving.anchoredPosition3D = restPosition; moving.localRotation = restRotation;
            bool light = definition.kind == "Light";
            if (!light)
            {
                if (definition.kind == "Slide" || definition.kind == "Press")
                    moving.anchoredPosition3D = restPosition + new Vector3(direction.x, -direction.y, 0) * (distance * value);
                else moving.localRotation = restRotation * Quaternion.Euler(0, 0, angle * value);
            }
            float opacity = light ? Mathf.Clamp01(value) : animating || Mathf.Abs(value) > .00001f ? 1 : 0;
            foreground.color = light ? new Color(.87f, .82f, .70f, opacity) : new Color(1, 1, 1, opacity);
            if (clean) clean.color = new Color(1, 1, 1, light ? 0 : opacity);
        }
    }
}
