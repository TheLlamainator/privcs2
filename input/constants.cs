namespace llm.cheat.input
{
    /// <summary>
    /// Contains Windows API constants for keyboard and mouse hooks and input simulation.
    /// </summary>
    public static class IConstants
    {
        // --------------------------
        // Keyboard hook constants
        // --------------------------

        /// <summary>WH_KEYBOARD_LL (13) - Low-level keyboard hook ID for SetWindowsHookEx.</summary>
        public static int WH_KEYBOARD_LL = 13;

        /// <summary>WH_MOUSE_LL (14) - Low-level mouse hook ID.</summary>
        public static int WH_MOUSE_LL = 14;

        /// <summary>WM_KEYDOWN (256) - Windows message for key press.</summary>
        public static int WM_KEYDOWN = 0x0100;

        /// <summary>WM_KEYUP (257) - Windows message for key release.</summary>
        public static int WM_KEYUP = 0x0101;

        /// <summary>WM_SYSKEYDOWN (260) - Windows message for ALT key press.</summary>
        public static int WM_SYSKEYDOWN = 0x0104;

        /// <summary>WM_SYSKEYUP (261) - Windows message for ALT key release.</summary>
        public static int WM_SYSKEYUP = 0x0105;

        // --------------------------
        // Virtual-key codes
        // --------------------------

        /// <summary>VK_LSHIFT (160) - Left Shift key.</summary>
        public static int VK_LSHIFT = 0xA0;

        /// <summary>VK_RSHIFT (161) - Right Shift key.</summary>
        public static int VK_RSHIFT = 0xA1;

        /// <summary>VK_LCONTROL (162) - Left Ctrl key.</summary>
        public static int VK_LCONTROL = 0xA2;

        /// <summary>VK_RCONTROL (163) - Right Ctrl key.</summary>
        public static int VK_RCONTROL = 0xA3;

        /// <summary>VK_LMENU (164) - Left Alt key.</summary>
        public static int VK_LMENU = 0xA4;

        /// <summary>VK_RMENU (165) - Right Alt key.</summary>
        public static int VK_RMENU = 0xA5;

        /// <summary>VK_ESCAPE (27) - Escape key.</summary>
        public static int VK_ESCAPE = 0x1B;

        /// <summary>VK_SPACE (32) - Spacebar.</summary>
        public static int VK_SPACE = 0x20;

        /// <summary>VK_RETURN (13) - Enter key.</summary>
        public static int VK_RETURN = 0x0D;

        /// <summary>VK_TAB (9) - Tab key.</summary>
        public static int VK_TAB = 0x09;

        /// <summary>VK_BACK (8) - Backspace key.</summary>
        public static int VK_BACK = 0x08;

        /// <summary>VK_DELETE (46) - Delete key.</summary>
        public static int VK_DELETE = 0x2E;

        /// <summary>VK_INSERT (45) - Insert key.</summary>
        public static int VK_INSERT = 0x2D;

        /// <summary>VK_HOME (36) - Home key.</summary>
        public static int VK_HOME = 0x24;

        /// <summary>VK_END (35) - End key.</summary>
        public static int VK_END = 0x23;

        /// <summary>VK_PRIOR (33) - Page Up key.</summary>
        public static int VK_PRIOR = 0x21;

        /// <summary>VK_NEXT (34) - Page Down key.</summary>
        public static int VK_NEXT = 0x22;

        /// <summary>VK_LEFT (37) - Left arrow key.</summary>
        public static int VK_LEFT = 0x25;

        /// <summary>VK_UP (38) - Up arrow key.</summary>
        public static int VK_UP = 0x26;

        /// <summary>VK_RIGHT (39) - Right arrow key.</summary>
        public static int VK_RIGHT = 0x27;

        /// <summary>VK_DOWN (40) - Down arrow key.</summary>
        public static int VK_DOWN = 0x28;

        /// <summary>VK_F1 (112) - F1 key.</summary>
        public static int VK_F1 = 0x70;

        /// <summary>VK_F12 (123) - F12 key.</summary>
        public static int VK_F12 = 0x7B;

        // --------------------------
        // Mouse simulation constants
        // --------------------------

        /// <summary>MOUSEEVENTF_MOVE (0x0001) - Flag for mouse move in SendInput.</summary>
        public static uint MOUSEEVENTF_MOVE = 0x0001;

        /// <summary>MOUSEEVENTF_LEFTDOWN (0x0002) - Left button down.</summary>
        public static uint MOUSEEVENTF_LEFTDOWN = 0x0002;

        /// <summary>MOUSEEVENTF_LEFTUP (0x0004) - Left button up.</summary>
        public static uint MOUSEEVENTF_LEFTUP = 0x0004;

        /// <summary>MOUSEEVENTF_RIGHTDOWN (0x0008) - Right button down.</summary>
        public static uint MOUSEEVENTF_RIGHTDOWN = 0x0008;

        /// <summary>MOUSEEVENTF_RIGHTUP (0x0010) - Right button up.</summary>
        public static uint MOUSEEVENTF_RIGHTUP = 0x0010;

        /// <summary>MOUSEEVENTF_MIDDLEDOWN (0x0020) - Middle button down.</summary>
        public static uint MOUSEEVENTF_MIDDLEDOWN = 0x0020;

        /// <summary>MOUSEEVENTF_MIDDLEUP (0x0040) - Middle button up.</summary>
        public static uint MOUSEEVENTF_MIDDLEUP = 0x0040;

        /// <summary>MOUSEEVENTF_WHEEL (0x0800) - Vertical wheel scroll.</summary>
        public static uint MOUSEEVENTF_WHEEL = 0x0800;

        /// <summary>MOUSEEVENTF_HWHEEL (0x01000) - Horizontal wheel scroll.</summary>
        public static uint MOUSEEVENTF_HWHEEL = 0x01000;

        /// <summary>MOUSEEVENTF_ABSOLUTE (0x8000) - Absolute move (used with SendInput).</summary>
        public static uint MOUSEEVENTF_ABSOLUTE = 0x8000;
    }
}