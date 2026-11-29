using UnityEngine;
using UnityEngine.EventSystems;

namespace LexiconNoir.V01
{
    // New-room interaction motor; existing four rooms keep their existing SceneProp behaviour.
    public sealed class ExpandedRoomMotionProp : MonoBehaviour, IPointerClickHandler, IPointerDownHandler
    {
        DossierShell owner;
        RoomGesture gesture;
        ExpandedRoomMotionDefinition definition;
        RectTransform moving;
        GameObject cleanPatch;
        ExpandedRoomMotionGraphic[] graphics;
        Vector3 restPosition;
        Quaternion restRotation;
        float elapsed, startValue, value, targetValue;
        bool active, lightOn = true;
        public System.Func<ExpandedRoomMotionProp,bool> ActivationOverride;
        public System.Func<int> InputGeneration;
        bool pointerStamped;int pointerGeneration;
        public string Id => definition.id;
        public string Label => definition.label;
        public string Kind => definition.kind;
        public int Taps { get; private set; }
        public float CurrentProgress => value;
        public float TimelineProgress => active ? Mathf.Clamp01(elapsed / definition.duration) : 1;
        public bool IsActive => active;
        public bool LightOn => lightOn;
        public bool IsLightOn => lightOn;
        public bool IsAtRest => !active && (definition.kind == "Light" ? Mathf.Approximately(value, 0) : value == 0);
        public RectTransform Moving => moving;
        public System.Collections.Generic.IReadOnlyList<ExpandedRoomMotionGraphic> Graphics => graphics;
        public GameObject CleanPatch => cleanPatch;
        public Vector3 RestPosition => restPosition;
        public Quaternion RestRotation => restRotation;
        public ExpandedRoomMotionDefinition Definition => definition;

        public void Initialize(DossierShell dossier, ExpandedRoomMotionDefinition data, RectTransform target,
            GameObject patch, ExpandedRoomMotionGraphic[] pieces)
        {
            owner = dossier; definition = data; moving = target; cleanPatch = patch; graphics = pieces;
            gesture = GetComponentInParent<RoomGesture>(true);
            restPosition = moving.anchoredPosition3D; restRotation = moving.localRotation;
            ResetToRest();
        }
        public void OnPointerDown(PointerEventData e){pointerGeneration=InputGeneration?.Invoke()??0;pointerStamped=true;}
        public void OnPointerClick(PointerEventData e)
        {
            if(!gameObject.activeInHierarchy||InputGeneration!=null&&(!pointerStamped||pointerGeneration!=InputGeneration()))return;
            if (!gesture) gesture = GetComponentInParent<RoomGesture>(true);
            if (!owner || owner.ModalOpen || owner.FrontEndOpen || e.dragging ||
                gesture && (gesture.IsDragging || Time.unscaledTime < gesture.BlockClickUntil) || Input.touchCount > 1) return;
            pointerStamped=false;Activate();
        }
        public void Activate()
        {
            if (definition == null) return;
            if(ActivationOverride!=null&&ActivationOverride(this))return;
            Taps++; startValue = value; elapsed = 0; active = true;
            if (definition.kind == "Light") { lightOn = !lightOn; targetValue = lightOn ? 0 : 1; }
            else targetValue = (Taps % 2 == 0 ? -1 : 1);
            // Existing pose remains untouched on a rapid retap, including UVs and brightness.
            SetVisibility();
            GetComponentInParent<RoomApplication>(true)?.PropActivated?.Invoke(definition.id);
        }
        void Update() => Advance(Time.unscaledDeltaTime);
        public void Advance(float deltaTime)
        {
            if (!active || deltaTime <= 0 || !float.IsFinite(deltaTime)) return;
            elapsed = Mathf.Min(definition.duration, elapsed + deltaTime);
            float t = Mathf.Clamp01(elapsed / definition.duration);
            float eased = t * t * (3 - 2 * t);
            if (definition.kind == "Light") value = Mathf.Lerp(startValue, targetValue, eased);
            else
            {
                // The previous pose decays smoothly while a new small impulse rises and returns.
                value = startValue * (1 - eased) + targetValue * Mathf.Sin(t * Mathf.PI) * (1 - t);
            }
            if (t >= 1) { active = false; value = definition.kind == "Light" ? targetValue : 0; }
            Apply();
        }
        public void ResetToRest()
        {
            active = false; elapsed = 0; value = startValue = targetValue = 0; lightOn = true;
            if (moving) Apply();
        }
        public void SetTarget(bool target,bool instant,bool countActivation=false)
        {
            if(definition==null||definition.kind!="Light")return;
            if(countActivation)Taps++;startValue=value;lightOn=target;targetValue=target?0:1;elapsed=0;active=!instant&&!Mathf.Approximately(value,targetValue);
            if(instant){value=startValue=targetValue;active=false;Apply();}else SetVisibility();
        }
        void Apply()
        {
            moving.anchoredPosition3D = restPosition;
            moving.localRotation = restRotation;
            if (definition.kind == "ReturnRotate") moving.localRotation = restRotation * Quaternion.Euler(0, 0, definition.angle * value);
            if (definition.kind == "ReturnShift") moving.anchoredPosition3D = restPosition +
                new Vector3(definition.axis.x, -definition.axis.y, 0) * (definition.distance * value);
            foreach (var graphic in graphics)
            {
                // A small warm reduction preserves the painted glass and flame colors.
                // Heavy neutral dimming makes baked highlights look like gray stains.
                graphic.color = definition.kind == "Light" ? new Color(1 - .10f * value, 1 - .18f * value, 1 - .30f * value, 1) : Color.white;
                if (definition.kind == "Spin") graphic.SetSpin(definition.angle * value, definition.ellipse);
            }
            SetVisibility();
        }
        void SetVisibility()
        {
            bool displaced = active && (definition.kind == "ReturnRotate" || definition.kind == "ReturnShift");
            if (cleanPatch) cleanPatch.SetActive(displaced);
            // Keep a transparent raycastable silhouette at rest; the approved room supplies all visible pixels.
            bool overlay = active || definition.kind == "Light" && value > 0;
            foreach (var graphic in graphics)
            {
                var tint = graphic.color; tint.a = overlay ? 1 : 0; graphic.color = tint;
            }
        }
    }
}
