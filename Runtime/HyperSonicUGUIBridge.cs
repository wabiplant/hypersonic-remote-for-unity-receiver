#if HYPERSONIC_UGUI
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HyperSonic
{
    /// <summary>
    /// Forwards HyperSonic remote touches to the uGUI EventSystem, so buttons,
    /// toggles, sliders, scroll views and drag/swipe areas in any project react
    /// to the phone exactly as they do to a local touch or mouse click.
    ///
    /// Spawned automatically next to the receiver by the editor bootstrap —
    /// there is nothing to set up. If your project already forwards the
    /// receiver's touches to uGUI itself, add the scripting define
    /// HYPERSONIC_NO_UGUI_BRIDGE to your project to disable this component
    /// and avoid double input.
    /// </summary>
    public sealed class HyperSonicUGUIBridge : MonoBehaviour
    {
        private sealed class PointerState
        {
            public PointerEventData Data;
            public GameObject Target;
            public GameObject DragTarget;
        }

        private readonly Dictionary<int, PointerState> m_Pointers = new Dictionary<int, PointerState>();
        private readonly List<RaycastResult> m_RaycastResults = new List<RaycastResult>();

        private void Update()
        {
            var touches = HyperSonicReceiver.Touches;
            if (touches.Length == 0 && m_Pointers.Count == 0) return;
            var es = EventSystem.current;
            if (es == null) return;

            var seen = new HashSet<int>();
            foreach (var t in touches)
            {
                seen.Add(t.fingerId);
                // A finger we have not seen yet starts with a Begin, even when
                // its first published phase is already Moved/Stationary.
                if (!m_Pointers.ContainsKey(t.fingerId) && t.phase != TouchPhase.Ended && t.phase != TouchPhase.Canceled)
                    Begin(es, t);
                switch (t.phase)
                {
                    case TouchPhase.Began: break;
                    case TouchPhase.Moved:
                    case TouchPhase.Stationary: Move(t); break;
                    case TouchPhase.Ended:
                    case TouchPhase.Canceled: End(t, t.phase == TouchPhase.Canceled); break;
                }
            }
            // Fingers that vanished without an Ended get a forced release.
            if (m_Pointers.Count > 0)
            {
                var orphaned = new List<int>();
                foreach (var id in m_Pointers.Keys) if (!seen.Contains(id)) orphaned.Add(id);
                foreach (var id in orphaned) EndById(id, true);
            }
        }

        private void Begin(EventSystem es, RemoteTouch t)
        {
            EndById(t.fingerId, true);
            var data = new PointerEventData(es)
            {
                pointerId = t.fingerId,
                position = t.position,
                button = PointerEventData.InputButton.Left,
                clickCount = 1,
                eligibleForClick = true
            };
            m_RaycastResults.Clear();
            es.RaycastAll(data, m_RaycastResults);
            GameObject target = m_RaycastResults.Count > 0 ? m_RaycastResults[0].gameObject : null;
            var state = new PointerState { Data = data, Target = target };
            m_Pointers[t.fingerId] = state;
            if (target == null) return;

            data.pointerPressRaycast = m_RaycastResults[0];
            data.pointerCurrentRaycast = m_RaycastResults[0];
            var press = ExecuteEvents.ExecuteHierarchy(target, data, ExecuteEvents.pointerDownHandler);
            data.pointerPress = press;
            data.rawPointerPress = target;
            var drag = ExecuteEvents.GetEventHandler<IDragHandler>(target);
            if (drag != null)
            {
                state.DragTarget = drag;
                data.pointerDrag = drag;
                ExecuteEvents.Execute(drag, data, ExecuteEvents.beginDragHandler);
            }
        }

        private void Move(RemoteTouch t)
        {
            if (!m_Pointers.TryGetValue(t.fingerId, out var state)) return;
            var data = state.Data;
            data.delta = t.position - data.position;
            data.position = t.position;
            if (state.DragTarget != null)
                ExecuteEvents.Execute(state.DragTarget, data, ExecuteEvents.dragHandler);
        }

        private void End(RemoteTouch t, bool canceled)
        {
            if (!m_Pointers.TryGetValue(t.fingerId, out var state)) return;
            var data = state.Data;
            data.position = t.position;
            if (state.Target != null)
                ExecuteEvents.ExecuteHierarchy(state.Target, data, ExecuteEvents.pointerUpHandler);
            if (state.DragTarget != null)
                ExecuteEvents.Execute(state.DragTarget, data, ExecuteEvents.endDragHandler);
            if (!canceled && state.Target != null && data.pointerPress != null)
                ExecuteEvents.ExecuteHierarchy(state.Target, data, ExecuteEvents.pointerClickHandler);
            m_Pointers.Remove(t.fingerId);
        }

        private void EndById(int fingerId, bool canceled)
        {
            if (!m_Pointers.TryGetValue(fingerId, out var state)) return;
            var data = state.Data;
            if (state.Target != null)
                ExecuteEvents.ExecuteHierarchy(state.Target, data, ExecuteEvents.pointerUpHandler);
            if (state.DragTarget != null)
                ExecuteEvents.Execute(state.DragTarget, data, ExecuteEvents.endDragHandler);
            m_Pointers.Remove(fingerId);
        }
    }
}
#endif
