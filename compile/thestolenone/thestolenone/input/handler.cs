using llm.cheat.input; // Import our input constants class (IConstants).
// Provides access to virtual key codes, message constants, and mouse flags.
// In C++ this would be roughly a #include "IConstants.h" or using namespace.
// Enables us to reference IConstants.VK_LSHIFT etc. directly.

using System; // Base system namespace for primitive types, delegates, IntPtr, and runtime helpers.
// Required for IntPtr, short, bool, and delegate types.
// In C++ would be roughly #include <cstdint> or <windows.h> for Win32 types.

using System.Runtime.InteropServices; // Provides DllImport and marshaling functionality.
// Used to call unmanaged Win32 functions like GetAsyncKeyState, GetKeyState, and CallNextHookEx.
// In C++ this is native, so no import is needed; the functions are linked directly.
// Ensures interop between managed C# and unmanaged user32.dll.

using System.Windows.Forms; // Provides access to Keys enum and Control.IsKeyLocked.
// Used for checking CapsLock state in IsToggleKeyPressedFallback.
// In C++ you'd use GetKeyState(VK_CAPITAL) directly.
// Provides convenient managed abstractions for keyboard states.


public class InputHandler
{
    // ---------------------------------------------------------
    // Win32 API Imports
    // ---------------------------------------------------------

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int vKey);
    // Declares external Win32 function to get asynchronous key state.
    // Returns a 16-bit short where high bit (0x8000) is key down.
    // CLR marshals int to native int and short to SHORT in Win32.
    // In C++: short GetAsyncKeyState(int vKey);

    [DllImport("user32.dll")]
    private static extern short GetKeyState(int vKey);
    // Declares external Win32 function to get synchronous key state (toggles).
    // High bit indicates key is down, low bit indicates toggle state (CapsLock, NumLock).
    // CLR handles conversion between managed int and unmanaged int.
    // In C++: short GetKeyState(int vKey);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
    // Used in hook callbacks to pass control to next hook in chain.
    // IntPtr represents a pointer in managed code (32/64-bit aware).
    // nCode: hook code, wParam/lParam: hook-specific data.
    // In C++: LRESULT CallNextHookEx(HHOOK, int, WPARAM, LPARAM);

    // ---------------------------------------------------------
    // Delegate for keyboard hook
    // ---------------------------------------------------------

    public delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);
    // Delegate type matching the Win32 LowLevelKeyboardProc signature.
    // In memory, CLR stores a function pointer to a managed method.
    // Allows hooking into SetWindowsHookEx(WH_KEYBOARD_LL, ...).
    // In C++: typedef LRESULT(CALLBACK* LowLevelKeyboardProc)(int, WPARAM, LPARAM);

    // ---------------------------------------------------------
    // Static fields for hook state
    // ---------------------------------------------------------

    public static IntPtr keyboardHookId = IntPtr.Zero; // Stores the handle returned by SetWindowsHookEx.
    // Zero indicates no hook installed.
    // CLR IntPtr adapts to 32-bit or 64-bit pointer size.
    // Used when uninstalling or chaining hooks.

    public static bool toggleKeyPressed; // Stores the current toggle state of the aim assist key.
    // True if the key is pressed, false otherwise.
    // CLR stores in type memory since static.
    // In C++, this would be a static bool shared across translation unit.

    public static LowLevelKeyboardProc keyboardProcDelegate; // Stores the managed delegate instance.
    // Prevents garbage collection of delegate while hook is active.
    // Must be kept alive, otherwise hook may crash.
    // In C++, you'd just pass a function pointer.

    // ---------------------------------------------------------
    // Get key code based on user setting
    // ---------------------------------------------------------

    public static int GetToggleKeyCode()
    {
        string mysticalKey = Functions.AimAssistToggleKey; // Fetch current toggle key from settings.
        // CLR stores a reference to a managed string.
        // In C++, you'd typically use std::string or const char*.

        if (mysticalKey == "Right_Shift") return IConstants.VK_RSHIFT;
        // If user configured right shift, return its virtual key code.
        // VK_RSHIFT = 161, corresponds to Windows VK constant.
        // CLR compiler generates IL to compare strings and return int.

        if (mysticalKey == "Left_Shift") return IConstants.VK_LSHIFT;
        // Left shift fallback, VK_LSHIFT = 160.

        return IConstants.VK_LSHIFT; // Default to left shift if nothing matches.
        // Ensures always returns a valid virtual key code.
    }

    // ---------------------------------------------------------
    // Fallback check for toggle key
    // ---------------------------------------------------------

    public static bool IsToggleKeyPressedFallback()
    {
        int ephemeralToggleKey = GetToggleKeyCode(); // Determine which key to check.
        short asyncStateMagic = GetAsyncKeyState(ephemeralToggleKey);
        // Gets high bit for key down, low bit for toggle.
        // CLR converts int -> int, short -> SHORT in native call.

        short keyStateMagic = GetKeyState(ephemeralToggleKey);
        // Retrieves synchronous key state.
        // Important for caps lock or toggled keys.

        bool capsLockActive = Control.IsKeyLocked(Keys.CapsLock) && Functions.AimAssistToggleKey == "Caps_Lock";
        // Checks if caps lock is on AND user configured Caps_Lock as toggle key.
        // CLR calls managed property, which internally calls GetKeyState(VK_CAPITAL).

        return ((asyncStateMagic & 0x8000) != 0) || ((keyStateMagic & 0x8000) != 0) || capsLockActive;
        // Combines async key down, sync key down, and caps lock.
        // Returns true if any indicate pressed.
        // In C++, you'd bitwise AND and compare to 0x8000.
    }

    // ---------------------------------------------------------
    // Hook callback
    // ---------------------------------------------------------

    public static IntPtr KeyboardProc(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && Functions.AimAssistEnabled)
        {
            int arcaneVK = Marshal.ReadInt32(lParam);
            // Reads the virtual key code from unmanaged lParam pointer.
            // CLR marshals the 32-bit integer correctly.
            // In C++, you'd dereference a pointer casted to int*.

            int ephemeralToggleKey = InputHandler.GetToggleKeyCode();
            // Determine the currently configured toggle key code.

            bool isDownState = wParam == (IntPtr)IConstants.WM_KEYDOWN;
            // Determine if key is being pressed (WM_KEYDOWN) or released (WM_KEYUP).
            // IntPtr comparison; CLR converts to native pointer-sized integer.
            // In C++, WPARAM cast to int would suffice.

            if (arcaneVK == ephemeralToggleKey)
                toggleKeyPressed = isDownState;
            // Update static toggle key state if current key matches configured key.
            // Static field ensures global access.
        }

        return CallNextHookEx(keyboardHookId, nCode, wParam, lParam);
        // Always pass the hook to the next hook in the chain.
        // Prevents breaking other hooks installed by the system or other programs.
        // In C++, you'd return the result of CallNextHookEx.
    }
}