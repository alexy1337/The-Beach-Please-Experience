# Wristband On Spawn

`Assets/Scripts/Wristband/WristbandOnSpawn.cs` is a Unity runtime script that puts a
wristband/bracelet on a wrist when the player/spawned object starts, with a short
travel-and-snap animation. It has no external dependencies and does not require an
Animator controller.

## Quick start

1. Create an empty at the wrist. Name it something like `LeftWrist` or
   `RightWrist`, and parent it to the hand/avatar/controller. For a humanoid
   avatar, use the wrist bone; for an XR rig, the hand/controller transform is
   the easiest target.
2. Add `WristbandOnSpawn` to the player root (or the object that spawns).
3. Assign the wrist empty to **Wrist Target**. If you leave it blank, the script
   auto-detects a direct/child object named `LeftWrist`, `RightWrist`,
   `LeftHand`, `RightHand`, `wrist`, or `hand`, preferring the side selected in
   **Wrist Side**.
4. Assign a wristband/bracelet prefab to **Wristband Prefab**. If you leave both
   the prefab and **Wristband Instance** empty, the script creates a simple
   procedural cylinder band at runtime.
5. Press Play. The band starts above/forward of the wrist, moves to the wrist,
   and pulses slightly as it snaps. `onWristbandPutOn` is invoked when it lands.

If your spawn code creates the player later, keep **Animate On Start** off and
call `PutOnWristband()` from the spawn code, or use
`InstantPutOnWristband()` for a snap with no animation.

## Tuning

- **Animation Duration** — travel time, default `0.6s`.
- **Start Height / Start Forward** — where the band starts relative to the wrist
  pivot. Increase these to start it farther away.
- **Start Tilt Degrees** — initial twist around the wrist's local Z axis.
- **Wristband Local Offset / Rotation** — use these if the band prefab's pivot is
  not centered on the wrist or its axis does not line up with the wrist bone.
  End offset/rotation are the final local values; the start is offset/tilted from
  them.
- **Ease** — animation curve. The default is ease-in-out.
- **Snap Scale Pulse** — temporary scale pop on arrival. Set it off if the band
  should not change size.

## Notes

- The band is parented to the wrist, so it follows wrist/avatar/controller
  movement after placement.
- The band is instantiated or parented at runtime. If you use a prefab, prefer
  **Wristband Prefab**; use **Wristband Instance** for a scene object.
- If the wrist target is a bone that is not initialized at `Start`, the band may
  appear in a temporary pose until the rig updates. In that case, enable a short
  delay in your spawn flow and call `PutOnWristband()` after the first frame, or
  use a hand/controller transform that is stable.
- The script does not add a collider or physics. Add a collider/physics to the
  band prefab if the wristband should interact with the world.