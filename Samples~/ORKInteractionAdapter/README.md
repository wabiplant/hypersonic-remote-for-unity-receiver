# ORK Framework interaction adapter

For projects using ORK Framework. ORK's interaction HUD prompts
("tap here" signs for event interactions, scene changers, shops, …) are
driven by ORK's own input polling, not by uGUI pointer events, so
HyperSonic remote taps do not reach them by default.

Import this sample from the Package Manager (HyperSonic Remote for Unity
Receiver → Samples) and the adapter activates itself during editor play.
No scene setup is needed. It does nothing in player builds.
