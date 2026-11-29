using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.UI;
#endif

namespace G02
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class WheelSpinInput : Selectable, ICanvasRaycastFilter, IBeginDragHandler,
        IDragHandler, IEndDragHandler, ISubmitHandler, ICancelHandler
    {
        private const float DragDistance = 12f;

        private Action spin;
        private Action<float> releaseGesture, previewAngle;
        private Action cancelGesture;
        private RectTransform gestureFrame;
        private Vector2 gestureCenter;
        private Vector2 lastRadial;
        private float deadRadius, lastAngle, totalAngle;
        private bool hasAngle;
        private readonly Queue<AngularSample> samples = new Queue<AngularSample>();
        private struct AngularSample
        {
            public float Time, Angle;
            public AngularSample(float time,float angle) { Time=time;Angle=angle; }
        }
        private bool hasPointer;
        private int pointerId;
        private Vector2 pressPosition;
        private bool reachedDragDistance;
#if ENABLE_INPUT_SYSTEM
        private TouchControl pressedTouch;
        private int pressedTouchId;
#endif

        public void Configure(Action onSpin, bool canSpin)
        {
            CancelPress();
            spin = onSpin;
            interactable = canSpin;
        }

        // Degrees and degrees/second, counterclockwise positive. The wheel may rotate during preview.
        public void ConfigureGesture(Action<float> onRelease, Action<float> onDragAngle, Action onCancel)
        {
            CancelPress();
            releaseGesture=onRelease;previewAngle=onDragAngle;cancelGesture=onCancel;
        }

        public bool IsRaycastLocationValid(Vector2 screenPosition, Camera eventCamera)
        {
            return TryGetDiskPosition(screenPosition, eventCamera, out Vector2 localPosition)
                && IsInsideDisk(localPosition);
        }

        public override void OnPointerDown(PointerEventData eventData)
        {
            if (hasPointer || !CanSpin() || eventData.button != PointerEventData.InputButton.Left ||
                !TryGetDiskPosition(eventData.position, eventData.pressEventCamera, out Vector2 localPosition) ||
                !IsInsideDisk(localPosition)) return;

            hasPointer = true;
            pointerId = eventData.pointerId;
            gestureFrame=transform.parent as RectTransform;
            var disk=(RectTransform)transform;
            gestureCenter=gestureFrame!=null?(Vector2)gestureFrame.InverseTransformPoint(disk.TransformPoint(disk.rect.center)):disk.rect.center;
            float radius=Mathf.Min(disk.rect.width,disk.rect.height)*.5f;
            deadRadius=gestureFrame!=null?Vector2.Distance(gestureCenter,(Vector2)gestureFrame.InverseTransformPoint(disk.TransformPoint(disk.rect.center+Vector2.right*radius)))*.18f:radius*.18f;
            if(!TryGetGesturePosition(eventData,out pressPosition))pressPosition=localPosition;
            totalAngle=0;hasAngle=false;samples.Clear();
            TrackAngle(pressPosition);
#if ENABLE_INPUT_SYSTEM
            if (eventData is ExtendedPointerEventData extended && extended.device is Touchscreen screen && extended.touchId != 0)
            {
                foreach (TouchControl touch in screen.touches)
                {
                    if (touch.touchId.ReadValue() != extended.touchId) continue;
                    pressedTouch = touch;
                    pressedTouchId = extended.touchId;
                    break;
                }
            }
#endif
            base.OnPointerDown(eventData);
        }

        public void OnBeginDrag(PointerEventData eventData) { OnDrag(eventData); }

        public void OnDrag(PointerEventData eventData)
        {
            if (!Owns(eventData)) return;
            if (!CanSpin() || WasTouchCanceled())
            {
                CancelPress();
                return;
            }
            if (TryGetGesturePosition(eventData,out Vector2 localPosition))
            { TrackDragDistance(localPosition);TrackAngle(localPosition); }
        }

        public override void OnPointerUp(PointerEventData eventData)
        {
            if (!Owns(eventData)) return;
            if (!CanSpin() || WasTouchCanceled())
            {
                CancelPress();
                return;
            }

            bool releasedOnDisk = false;
            if (TryGetDiskPosition(eventData.position, eventData.pressEventCamera, out Vector2 localPosition))
            {
                releasedOnDisk = IsInsideDisk(localPosition);
            }

            if(TryGetGesturePosition(eventData,out Vector2 gesturePosition))
            { TrackDragDistance(gesturePosition);TrackAngle(gesturePosition); }

            bool commit = releasedOnDisk || reachedDragDistance;
            float speed=reachedDragDistance?ReleaseSpeed():540f;
            ClearPress();
            base.OnPointerUp(eventData);
            if (commit && CanSpin()) Commit(speed);
            else cancelGesture?.Invoke();
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            // uGUI delivers PointerUp first. If that release was lost, clear the unfinished gesture.
            if (Owns(eventData)) CancelPress();
        }

        public void OnSubmit(BaseEventData eventData)
        {
            if (!hasPointer && CanSpin()) Commit(540f);
        }

        public void OnCancel(BaseEventData eventData) { CancelPress(); }

        protected override void OnDisable()
        {
            CancelPress();
            base.OnDisable();
        }

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            if (state == SelectionState.Disabled && hasPointer)
            {
                CancelPress();
            }
            base.DoStateTransition(state, instant);
        }

        private void OnApplicationPause(bool paused) { if (paused) CancelPress(); }
        private void OnApplicationFocus(bool focused) { if (!focused) CancelPress(); }

        private void LateUpdate()
        {
            if (!hasPointer) return;
            if (!CanSpin() || WasTouchCanceled()) CancelPress();
        }

        private bool CanSpin() { return (spin != null || releaseGesture != null) && IsActive() && IsInteractable(); }

        private void Commit(float speed)
        {
            if(releaseGesture!=null)releaseGesture(speed);
            else spin?.Invoke();
        }

        private bool TryGetGesturePosition(PointerEventData data,out Vector2 position)
        {
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(gestureFrame!=null?gestureFrame:(RectTransform)transform,data.position,data.pressEventCamera,out position);
        }

        private void TrackAngle(Vector2 position)
        {
            Vector2 radial=position-gestureCenter;
            float now=Time.unscaledTime;
            if(radial.sqrMagnitude<deadRadius*deadRadius)
            { hasAngle=false;samples.Clear();return; }
            float angle=Mathf.Atan2(radial.y,radial.x)*Mathf.Rad2Deg;
            if(hasAngle)
            {
                Vector2 segment=radial-lastRadial;
                float projection=segment.sqrMagnitude>0?Mathf.Clamp01(-Vector2.Dot(lastRadial,segment)/segment.sqrMagnitude):0;
                // A swipe through the hub has no reliable angular direction.
                if((lastRadial+segment*projection).sqrMagnitude<deadRadius*deadRadius)samples.Clear();
                else
                {
                    float delta=Mathf.DeltaAngle(lastAngle,angle);
                    totalAngle+=delta;
                    if(reachedDragDistance && Mathf.Abs(delta)>.001f)previewAngle?.Invoke(delta);
                }
            }
            lastAngle=angle;lastRadial=radial;hasAngle=true;
            // Keep a short release window. Holding still after a drag produces zero speed.
            while(samples.Count>0 && samples.Peek().Time<now-.12f)samples.Dequeue();
            samples.Enqueue(new AngularSample(now,totalAngle));
        }

        private float ReleaseSpeed()
        {
            if(samples.Count<2)return 0;
            var first=samples.Peek();
            float elapsed=Time.unscaledTime-first.Time;
            return elapsed>.001f?Mathf.Clamp((totalAngle-first.Angle)/elapsed,-1800f,1800f):0;
        }

        private bool Owns(PointerEventData eventData)
        {
            return hasPointer && eventData.pointerId == pointerId && eventData.button == PointerEventData.InputButton.Left;
        }

        private bool TryGetDiskPosition(Vector2 screenPosition, Camera eventCamera, out Vector2 localPosition)
        {
            return RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, screenPosition, eventCamera, out localPosition);
        }

        private bool IsInsideDisk(Vector2 localPosition)
        {
            Rect rect = ((RectTransform)transform).rect;
            float radius = Mathf.Min(rect.width, rect.height) * .5f;
            return radius > 0f && (localPosition - rect.center).sqrMagnitude <= radius * radius;
        }

        private void TrackDragDistance(Vector2 localPosition)
        {
            if ((localPosition - pressPosition).sqrMagnitude >= DragDistance * DragDistance)
                reachedDragDistance = true;
        }

        private bool WasTouchCanceled()
        {
#if ENABLE_INPUT_SYSTEM
            if (pressedTouch != null)
            {
                var phase = pressedTouch.phase.ReadValue();
                return pressedTouch.touchId.ReadValue() != pressedTouchId ||
                    phase == UnityEngine.InputSystem.TouchPhase.Canceled || phase == UnityEngine.InputSystem.TouchPhase.None;
            }
#endif
            return false;
        }

        private void CancelPress()
        {
            if (!hasPointer) return;
            ClearPress();
            InstantClearState();
            cancelGesture?.Invoke();
        }

        private void ClearPress()
        {
            hasPointer = false;
            reachedDragDistance = false;
            hasAngle=false;samples.Clear();
#if ENABLE_INPUT_SYSTEM
            pressedTouch = null;
            pressedTouchId = 0;
#endif
        }
    }
}
