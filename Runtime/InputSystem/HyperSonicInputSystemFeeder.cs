#if HYPERSONIC_INPUTSYSTEM
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using ISTouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace HyperSonic
{
    /// <summary>
    /// Feeds HyperSonic remote touches into the Unity Input System as a
    /// virtual touchscreen device ("HyperSonic Touchscreen"), the same way
    /// the Input System's own TouchSimulation feeds mouse input. Projects
    /// using the Input System — Touchscreen.current, EnhancedTouch, or
    /// actions bound to pointer/touch — see remote touches as real ones.
    ///
    /// Spawned automatically next to the receiver by the editor bootstrap
    /// when the Input System package is present. There is nothing to set up.
    /// </summary>
    public sealed class HyperSonicInputSystemFeeder : MonoBehaviour
    {
        private Touchscreen m_Device;
        private readonly Dictionary<int, Vector2> m_StartPositions = new Dictionary<int, Vector2>();
        private readonly Dictionary<int, double> m_StartTimes = new Dictionary<int, double>();
        private readonly Dictionary<int, Vector2> m_LastPositions = new Dictionary<int, Vector2>();

        private void OnEnable()
        {
            if (m_Device == null)
                m_Device = InputSystem.AddDevice<Touchscreen>("HyperSonic Touchscreen");
        }

        private void OnDisable()
        {
            if (m_Device != null)
            {
                InputSystem.RemoveDevice(m_Device);
                m_Device = null;
            }
            m_StartPositions.Clear();
            m_StartTimes.Clear();
            m_LastPositions.Clear();
        }

        private void Update()
        {
            if (m_Device == null) return;
            var touches = HyperSonicReceiver.Touches;
            var seen = new HashSet<int>();
            foreach (var t in touches)
            {
                seen.Add(t.fingerId);
                var phase = MapPhase(t.phase);
                if (phase == ISTouchPhase.Began || !m_StartPositions.ContainsKey(t.fingerId))
                {
                    m_StartPositions[t.fingerId] = t.rawPosition;
                    m_StartTimes[t.fingerId] = InputState.currentTime;
                    if (phase != ISTouchPhase.Began) phase = ISTouchPhase.Began;
                }
                // Touchscreen.OnStateEvent derives delta, tap state and the
                // primary touch from these fields, like for a native device.
                InputSystem.QueueStateEvent(m_Device, new TouchState
                {
                    touchId = t.fingerId,
                    phase = phase,
                    position = t.position,
                    startPosition = m_StartPositions[t.fingerId],
                    startTime = m_StartTimes[t.fingerId],
                    pressure = t.pressure
                });
                m_LastPositions[t.fingerId] = t.position;
                if (phase == ISTouchPhase.Ended || phase == ISTouchPhase.Canceled)
                {
                    m_StartPositions.Remove(t.fingerId);
                    m_StartTimes.Remove(t.fingerId);
                    m_LastPositions.Remove(t.fingerId);
                }
            }
            // Fingers that vanished without an Ended get a synthesized Ended
            // so no touch can stick down in the Input System.
            if (m_LastPositions.Count > 0)
            {
                var stale = new List<int>();
                foreach (var id in m_LastPositions.Keys) if (!seen.Contains(id)) stale.Add(id);
                foreach (var id in stale)
                {
                    InputSystem.QueueStateEvent(m_Device, new TouchState
                    {
                        touchId = id,
                        phase = ISTouchPhase.Ended,
                        position = m_LastPositions[id],
                        startPosition = m_StartPositions.TryGetValue(id, out var sp) ? sp : m_LastPositions[id],
                        startTime = m_StartTimes.TryGetValue(id, out var st) ? st : InputState.currentTime
                    });
                    m_StartPositions.Remove(id);
                    m_StartTimes.Remove(id);
                    m_LastPositions.Remove(id);
                }
            }
        }

        private static ISTouchPhase MapPhase(UnityEngine.TouchPhase phase)
        {
            switch (phase)
            {
                case UnityEngine.TouchPhase.Began: return ISTouchPhase.Began;
                case UnityEngine.TouchPhase.Moved: return ISTouchPhase.Moved;
                case UnityEngine.TouchPhase.Stationary: return ISTouchPhase.Stationary;
                case UnityEngine.TouchPhase.Ended: return ISTouchPhase.Ended;
                case UnityEngine.TouchPhase.Canceled: return ISTouchPhase.Canceled;
                default: return ISTouchPhase.None;
            }
        }
    }
}
#endif
