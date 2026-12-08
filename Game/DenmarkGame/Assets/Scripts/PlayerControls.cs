using UnityEngine;
using UnityEngine.InputSystem;

// First connected gamepad belongs to P1. P2 keeps their keyboard controls.
public static class PlayerControls
{
    private static Gamepad Pad => Gamepad.all.Count > 0 ? Gamepad.all[0] : null;
    private static Keyboard Keys => Keyboard.current;
    public static bool Left(int player) => (player == 0 ? Keys?.aKey.wasPressedThisFrame : Keys?.leftArrowKey.wasPressedThisFrame) == true ||
        (player == 0 && Pad != null && (Pad.dpad.left.wasPressedThisFrame || Pad.leftStick.left.wasPressedThisFrame));
    public static bool Right(int player) => (player == 0 ? Keys?.dKey.wasPressedThisFrame : Keys?.rightArrowKey.wasPressedThisFrame) == true ||
        (player == 0 && Pad != null && (Pad.dpad.right.wasPressedThisFrame || Pad.leftStick.right.wasPressedThisFrame));
    public static bool Confirm(int player) => (player == 0 ? Keys?.digit1Key.wasPressedThisFrame : Keys?.digit2Key.wasPressedThisFrame) == true ||
        (player == 0 && Pad != null && Pad.buttonSouth.wasPressedThisFrame);
    public static bool Cancel(int player) => (player == 0 ? Keys?.wKey.wasPressedThisFrame : Keys?.upArrowKey.wasPressedThisFrame) == true ||
        (player == 0 && Pad != null && Pad.buttonEast.wasPressedThisFrame);
    public static bool Random(int player) => (player == 0 ? Keys?.sKey.wasPressedThisFrame : Keys?.downArrowKey.wasPressedThisFrame) == true ||
        (player == 0 && Pad != null && Pad.dpad.down.wasPressedThisFrame);
    public static bool Escape => Keys?.escapeKey.wasPressedThisFrame == true;
    public static bool Up(int player) => (player == 0 ? Keys?.wKey.wasPressedThisFrame : Keys?.upArrowKey.wasPressedThisFrame) == true ||
        (player == 0 && Pad != null && (Pad.dpad.up.wasPressedThisFrame || Pad.leftStick.up.wasPressedThisFrame));
    public static bool Down(int player) => (player == 0 ? Keys?.sKey.wasPressedThisFrame : Keys?.downArrowKey.wasPressedThisFrame) == true ||
        (player == 0 && Pad != null && (Pad.dpad.down.wasPressedThisFrame || Pad.leftStick.down.wasPressedThisFrame));
    public static bool MenuUp => Keys?.wKey.wasPressedThisFrame == true ||
        (Pad != null && (Pad.dpad.up.wasPressedThisFrame || Pad.leftStick.up.wasPressedThisFrame));
    public static bool MenuDown => Keys?.sKey.wasPressedThisFrame == true ||
        (Pad != null && (Pad.dpad.down.wasPressedThisFrame || Pad.leftStick.down.wasPressedThisFrame));
    public static bool ControllerBack => Pad != null && Pad.buttonEast.wasPressedThisFrame;
    public static bool Continue => Confirm(0) || Confirm(1) || (Pad != null && Pad.startButton.wasPressedThisFrame);
    public static bool ControllerStart => Pad != null && (Pad.buttonSouth.wasPressedThisFrame || Pad.buttonEast.wasPressedThisFrame ||
        Pad.buttonWest.wasPressedThisFrame || Pad.buttonNorth.wasPressedThisFrame || Pad.startButton.wasPressedThisFrame);

    public static float Move(int player)
    {
        bool left = (player == 0 ? Keys?.aKey.isPressed : Keys?.leftArrowKey.isPressed) == true;
        bool right = (player == 0 ? Keys?.dKey.isPressed : Keys?.rightArrowKey.isPressed) == true;
        float keyboard = (right ? 1 : 0) - (left ? 1 : 0);
        if (keyboard != 0 || player != 0 || Pad == null) return keyboard;
        float dpad = Pad.dpad.ReadValue().x;
        return dpad != 0 ? dpad : Pad.leftStick.ReadValue().x;
    }
    public static bool Jump(int player) => (player == 0 ? Keys?.wKey.wasPressedThisFrame : Keys?.upArrowKey.wasPressedThisFrame) == true ||
        (player == 0 && Pad != null && Pad.buttonSouth.wasPressedThisFrame);
    public static bool Crouch(int player) => (player == 0 ? Keys?.sKey.isPressed : Keys?.downArrowKey.isPressed) == true ||
        (player == 0 && Pad != null && (Pad.dpad.down.isPressed || Pad.leftStick.ReadValue().y < -0.5f));
    public static bool Attack(int player) => (player == 0 ? Keys?.digit1Key.wasPressedThisFrame : Keys?.digit2Key.wasPressedThisFrame) == true ||
        (player == 0 && Pad != null && Pad.buttonWest.wasPressedThisFrame);
}
