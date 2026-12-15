# Changelog

## 1.2.0

- Input System support is now built in: when the Input System package is
  present, remote touches are fed in as a virtual touchscreen
  ("HyperSonic Touchscreen"), so `Touchscreen.current`, EnhancedTouch and
  actions bound to pointer/touch see them like real touches. No setup
  needed; projects without the Input System package are unaffected.
- uGUI support is now built in: during Play, remote touches are forwarded
  to the EventSystem automatically, so buttons, toggles, sliders, scroll
  views and drag/swipe areas in any project react to the phone with no
  setup. Projects that already forward touches to uGUI themselves can opt
  out with the scripting define HYPERSONIC_NO_UGUI_BRIDGE.
- Fix a touch's Ended phase being lost when Began, Moved and Ended for one
  finger arrive in the same batch: the per-finger queue cleanup could
  discard the queued Ended, so the touch never ended (lost clicks, stuck
  drags). Every phase transition is now published, one per frame.
- New package Sample: an ORK Framework adapter that makes ORK interaction
  HUD prompts (event interactions, scene changers) react to remote taps.
  Import it from the Package Manager's Samples section if you use ORK.

## 1.1.1

- Fix touch phases being lost when several packets for one finger arrive
  within a single frame. The receiver previously kept only the latest state
  per finger, so a Began that was followed by a Moved in the same frame was
  never published, and polling readers (virtual joysticks and other controls
  that capture a finger on Began) never saw the touch start. Incoming states
  are now queued per finger and published one transition step per frame:
  Began and Ended/Canceled are each guaranteed to stay visible for a full
  frame, and consecutive Moved/Stationary updates are coalesced with their
  delta accumulated — the same semantics as Unity's built-in Input.touches.

## 1.1.0

- USB input no longer needs iproxy. A relay built into the package speaks
  the usbmux protocol directly (macOS/Linux: /var/run/usbmuxd, Windows:
  Apple Mobile Device Service on 127.0.0.1:27015) and forwards the cable
  connection to the receiver during Play mode. Just plug the iPhone in.
  If you already run iproxy yourself, the relay steps aside.
- Use DestroyImmediate for the stale-object sweep: the leftovers float
  outside any scene, where a deferred Destroy() never reaches them.
- Ship .meta files for the remaining package files (README, CHANGELOG,
  LICENSE, package.json and the docs folder), so Unity no longer warns
  that assets in the immutable package folder have no meta file.

## 1.0.3

- Correct the 1.0.2 stale-object sweep: leftovers float outside any scene
  (Scene.IsValid() is false for them), so the first sweep skipped them.
  Assets are now excluded via AssetDatabase path instead, and the sweep
  actually removes the accumulated objects.

## 1.0.2

- Fix auto-spawn accumulating one leftover receiver/streamer object per Play
  session in the Editor (the hidden auto-spawned objects survive Play mode
  and were invisible to the previous existence check). Stale auto-spawned
  objects are now destroyed and recreated fresh each Play session.
  Manually placed receivers are still respected.

## 1.0.1

- Ship .meta files for all package assets (required for immutable git
  packages; without them Unity ignores the scripts).

## 1.0.0

- First release.
- Touch receiver (Wi-Fi UDP / USB via usbmux) with automatic discovery
  (Bonjour + broadcast) and one-way latency readout.
- Optional live game view streamed in the device's aspect ratio, with
  Lightest / Standard / High presets.
- Zero scene setup: the receiver auto-starts when Play begins.
- Display/touch consistency: touches are mapped into the visible (cropped)
  area, so the point you see is the point you touch.
