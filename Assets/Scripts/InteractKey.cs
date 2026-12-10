using UnityEngine;
using UnityEngine.InputSystem;

// The interact key (E). Works like EscapeKey: one press does one thing.
// Whatever uses the press (moving a conversation on, using the closest
// thing) marks it as handled, so nothing else reacts to the same press.
public static class InteractKey
{
    private static int handledFrame = -1;

    // E was pressed this frame and nothing has used it yet.
    public static bool WasPressed =>
        Keyboard.current != null &&
        Keyboard.current.eKey.wasPressedThisFrame &&
        handledFrame != Time.frameCount;

    public static bool IsHeld =>
        Keyboard.current != null &&
        Keyboard.current.eKey.isPressed;

    public static void MarkHandled()
    {
        handledFrame = Time.frameCount;
    }
}
