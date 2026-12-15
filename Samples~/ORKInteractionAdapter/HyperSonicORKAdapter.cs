#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using HyperSonic;

/// <summary>
/// Optional adapter for projects using ORK Framework (Gaming Is Love).
///
/// ORK interactions (event interactions, scene changers, shops, …) are not
/// driven by uGUI pointer events: ORK polls real mouse/touch input itself and
/// shows an interaction HUD ("tap here" prompts). On a device, touches reach
/// that polling, but HyperSonic remote touches do not — so the prompts never
/// react in the editor.
///
/// This adapter closes the gap: when a remote tap lands on an open ORK
/// interaction HUD, it hands the tap to the HUD and starts the interaction,
/// exactly like a local tap would. Import it from the package's Samples in
/// the Package Manager; it activates itself during editor play and does
/// nothing in builds or when no remote touch is present.
/// </summary>
public sealed class HyperSonicORKAdapter : MonoBehaviour
{
    private static readonly System.Reflection.FieldInfo s_HudInteractionField =
        typeof(ORKFramework.InteractionHUDContent).GetField("lastInteraction",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

    private readonly HashSet<int> m_ActiveFingers = new HashSet<int>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        // Editor-only tool: clean up leftovers from previous play sessions
        // (hidden objects can survive play mode) and spawn a fresh instance.
        foreach (var old in Resources.FindObjectsOfTypeAll<HyperSonicORKAdapter>())
            if (old != null) Destroy(old.gameObject);
        var go = new GameObject("[HyperSonic] ORK Adapter");
        DontDestroyOnLoad(go);
        go.hideFlags = HideFlags.HideAndDontSave;
        go.AddComponent<HyperSonicORKAdapter>();
    }

    private void Update()
    {
        var touches = HyperSonicReceiver.Touches;
        var seen = new HashSet<int>();
        foreach (var t in touches)
        {
            seen.Add(t.fingerId);
            if (t.phase == TouchPhase.Began && m_ActiveFingers.Add(t.fingerId))
                OfferClickToOrkInteractionHuds(t.position);
            if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                m_ActiveFingers.Remove(t.fingerId);
        }
        m_ActiveFingers.IntersectWith(seen);
    }

    private static void OfferClickToOrkInteractionHuds(Vector2 screenPosition)
    {
        var boxes = Resources.FindObjectsOfTypeAll<ORKFramework.Behaviours.GUIBoxComponent>();
        foreach (var box in boxes)
        {
            if (box == null || !box.isActiveAndEnabled || box.GUIBox == null || !box.GUIBox.IsOpened)
                continue;
            if (box.GUIBox.Content is ORKFramework.InteractionHUDContent interactionHud)
            {
                var clickConsumed = false;
                var toForeground = false;
                if (!interactionHud.CheckClick(screenPosition, 0.05f, ref clickConsumed, ref toForeground))
                    continue;
                // CheckClick only reports that the HUD was tapped; starting the
                // interaction is the input polling's job, so do it here.
                var interaction = s_HudInteractionField != null
                    ? s_HudInteractionField.GetValue(interactionHud) as ORKFramework.Behaviours.BaseInteraction
                    : null;
                if (interaction != null && interaction.Interact())
                    return;
                var controller = Object.FindFirstObjectByType<ORKFramework.Behaviours.InteractionController>();
                if (controller != null)
                    controller.Interact();
                return;
            }
        }
    }
}
#endif
