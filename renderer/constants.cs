using System;
// Base system namespace providing fundamental types like int, etc.
// Necessary to define our static integer constants in a managed environment.
// In C++, this would roughly correspond to #include <cstdint> or <windows.h> for integer types.
// Provides interoperability with Win32 APIs that expect int values.
// Required even if this file only contains constants.

using System.Collections.Generic;
// Provides collection types like List<T>, Dictionary<TKey, TValue>, etc.
// Not used in this class, but often included by default for consistency.
// In C++, this would be analogous to including <vector> or <map> from STL.
// CLR ensures the namespace is available in the assembly metadata.
// Has no runtime overhead if not used.

using System.Linq;
// LINQ extension methods namespace (Where, Select, etc.).
// Not used in this file but allows future operations on collections.
// In C++, similar to including <algorithm> for range-based algorithms.
// Provides managed query operations if needed.
// No runtime cost unless methods are called.

using System.Text;
// Provides StringBuilder and text encoding classes.
// Not used directly here.
// In C++, roughly equivalent to <sstream> or std::string manipulation.
// Useful for logging or formatting constant names dynamically.
// Has no effect unless actually used.

using System.Threading.Tasks;
// Provides Task and async/await support.
// Not used in this file.
// In C++, analogous to <future> or <thread> for asynchronous operations.
// Included for consistency with other project files.
// No impact on runtime if unused.

namespace llm.cheat.input
{
    /// <summary>
    /// Contains Win32 window-related constants for layered and transparent windows.
    /// </summary>
    
    public static class RConstants
    {
        // ---------------------------------------------------------
        // Window styles and extended styles
        // ---------------------------------------------------------

        /// <summary>
        /// GWL_EXSTYLE (-20) - Index for GetWindowLongPtr to access extended window styles.
        /// </summary>
        public static int GWL_EXSTYLE = -20;
        // CLR stores this as a static 32-bit signed integer.
        // Used in P/Invoke calls like GetWindowLong or SetWindowLong to read/write extended styles.
        // In C++: #define GWL_EXSTYLE (-20) or static const int.
        // Negative values are allowed in C# because signed int is 32-bit.
        // Provides a pointer-friendly index for window style operations.

        /// <summary>
        /// WS_EX_LAYERED (524288) - Extended window style for Layered windows.
        /// </summary>
        public static int WS_EX_LAYERED = 524288;
        // 0x00080000 in hexadecimal (common Win32 definition).
        // Used with SetWindowLong to make a window layered, allowing transparency and alpha blending.
        // CLR stores as static int in type memory shared across the AppDomain.
        // In C++: #define WS_EX_LAYERED 0x00080000
        // Can be combined with other extended styles using bitwise OR.

        /// <summary>
        /// WS_EX_TRANSPARENT (32) - Extended window style for mouse click transparency.
        /// </summary>
        public static int WS_EX_TRANSPARENT = 32;
        // 0x20 in hexadecimal, allows clicks to pass through the window.
        // Stored as static int in CLR type memory.
        // In C++: #define WS_EX_TRANSPARENT 0x20
        // Often used for overlay windows or visual effects where input should pass through.
        // Can be combined with WS_EX_LAYERED to create fully transparent overlays.
    }
}