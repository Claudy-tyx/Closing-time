using UnityEngine;
using UnityEngine.InputSystem;

// One Escape press closes one thing. Whatever handles the press (a shop,
// the map, the pause menu...) marks it as handled, so nothing else reacts
// to the same press. Things closed with Escape check it in Update; the
// pause menu checks in LateUpdate, so an open shop or map always gets it
// first.
public static class EscapeKey
{
    private static int handledFrame = -1;

    // Escape was pressed this frame and nothing has used it yet.
    public static bool WasPressed =>
        Keyboard.current != null &&
        Keyboard.current.escapeKey.wasPressedThisFrame &&
        handledFrame != Time.frameCount;

    public static void MarkHandled()
    {
        handledFrame = Time.frameCount;
    }
}
