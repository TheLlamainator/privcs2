using System; // Importing the System namespace which contains fundamental classes for base operations (e.g., Console, DateTime, Environment).
using System.Collections.Generic; // Provides access to generic collections such as Dictionary, List, etc.
using System.Diagnostics; // Provides classes that allow interaction with system processes, event logs, and performance counters.
using System.Linq; // Provides LINQ (Language-Integrated Query) functionalities for querying collections like arrays, lists, etc.
using System.Numerics; // Provides access to numeric types like Vector3, which are useful for 3D math operations.
using System.Runtime.InteropServices; // Enables interaction with unmanaged code, such as calling Windows API functions.
using System.Threading; // Provides classes and methods for working with threads, sleeping execution, etc.

// Define a public class named 'Memory' that will handle reading memory from another process (e.g., CS2 game process).
public class MemoryHandler
{
    // Private field to store a reference to the process we want to interact with (the CS2 game process).
    private Process gameProcess;

    // A dictionary that caches previously read pointers. Key = memory address requested, Value = the resolved pointer value.
    private readonly Dictionary<IntPtr, IntPtr> cachedPointer = new Dictionary<IntPtr, IntPtr>();

    // A TimeSpan that determines how long cached pointers remain valid before they are re-read.
    private readonly TimeSpan cachedDurationTimeStamp = TimeSpan.FromMilliseconds(100.0);

    // A dictionary that keeps track of the last time each cached pointer was updated, to know when to invalidate.
    private readonly Dictionary<IntPtr, DateTime> cacheTimestamps = new Dictionary<IntPtr, DateTime>();

    // Import ReadProcessMemory from Kernel32.dll. This Windows API reads memory from another process.
    [DllImport("kernel32.dll")]
    private static extern bool ReadProcessMemory(IntPtr hProcess, IntPtr lpBaseAddress, [Out] byte[] lpBuffer, int nSize, IntPtr lpNumberOfBytesRead);

    // Import CreateFile from kernel32.dll. Allows opening files or devices. (Not really used here but defined.)
    [DllImport("kernel32.dll")]
    private static extern IntPtr CreateFile(string lpFileName, uint dwDesiredAccess, uint dwShareMode, IntPtr lpSecurityAttributes, uint dwCreationDisposition, uint dwFlagsAndAttributes, IntPtr hTemplateFile);

    // Import CloseHandle from kernel32.dll. Used to release system resources like file or process handles.
    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(IntPtr hObject);

    // Constructor for the Memory class. When an instance is created, it automatically sets the gameProcess field.
    public MemoryHandler()
    {
        gameProcess = SetProcess(); // Call SetProcess() to find and assign the CS2 process.
    }

    // Public method to return the current process object (CS2 process).
    public Process GetProcess()
    {
        return gameProcess; // Simply return the stored process reference.
    }

    // Public method that attempts to find the CS2 process by name and set it as the active process.
    public Process SetProcess()
    {
        // Search all running processes by the name "cs2" and return the first match.
        gameProcess = Process.GetProcessesByName("cs2").FirstOrDefault();

        // If the process wasn't found, wait 2 seconds and then exit the application.
        if (gameProcess == null)
        {
            Thread.Sleep(2000); // Pause for 2000 milliseconds (2 seconds).
            Environment.Exit(0); // Exit the program with code 0 (normal termination).
        }

        return gameProcess; // Return the found process.
    }

    // Retrieves the base memory address of the module "client.dll" within the CS2 process.
    public IntPtr GetModuleBase()
    {
        // If we don't currently have a process, wait and then exit the program.
        if (gameProcess == null)
        {
            Thread.Sleep(3000); // Pause for 3 seconds.
            Environment.Exit(0); // Exit the program.
        }

        try
        {
            // Iterate through all loaded modules (DLLs) of the game process.
            foreach (ProcessModule module in gameProcess.Modules)
            {
                // If we find the module named "client.dll", return its base address in memory.
                if (module.ModuleName == "client.dll")
                {
                    return module.BaseAddress;
                }
            }
        }
        catch (Exception)
        {
            // If an exception occurs (like access denied), pause and exit.
            Thread.Sleep(3000);
            Environment.Exit(0);
        }

        return IntPtr.Zero; // If not found, return zero (null pointer).
    }

    // Reads a pointer (8 bytes) from the specified memory address.
    public IntPtr ReadPointer(IntPtr addy)
    {
        byte[] array = new byte[8]; // Allocate a byte array of size 8 (for a 64-bit pointer).
        if (ReadProcessMemory(gameProcess.Handle, addy, array, array.Length, IntPtr.Zero)) // Try reading memory
        {
            return (IntPtr)BitConverter.ToInt64(array, 0); // Convert the 8 bytes into a long (64-bit integer) and cast to IntPtr.
        }

        return IntPtr.Zero; // If reading fails, return zero.
    }

    // Same as ReadPointer but uses caching to avoid re-reading too often.
    public IntPtr ReadPointerCached(IntPtr addy)
    {
        lock (cachedPointer) // Lock dictionary to ensure thread safety if multiple threads access.
        {
            // Check if the address is cached AND if the timestamp is still valid.
            if (cachedPointer.TryGetValue(addy, out var value) && cacheTimestamps.TryGetValue(addy, out var value2) && DateTime.Now - value2 < cachedDurationTimeStamp)
            {
                return value; // Return cached value if still fresh.
            }

            // Otherwise, re-read pointer from memory.
            IntPtr intPtr = ReadPointer(addy);
            cachedPointer[addy] = intPtr; // Store in cache.
            cacheTimestamps[addy] = DateTime.Now; // Update timestamp.
            return intPtr; // Return newly read pointer.
        }
    }

    // Reads a pointer at a base address plus a single offset.
    public IntPtr ReadPointer(IntPtr addy, int offset)
    {
        byte[] array = new byte[8]; // Allocate buffer for 8 bytes.
        if (ReadProcessMemory(gameProcess.Handle, addy + offset, array, array.Length, IntPtr.Zero)) // Read memory.
        {
            return (IntPtr)BitConverter.ToInt64(array, 0); // Convert bytes to IntPtr.
        }

        return IntPtr.Zero; // If fails, return zero.
    }

    // Cached version of ReadPointer with offset.
    public IntPtr ReadPointerCached(IntPtr addy, int offset)
    {
        IntPtr key = (IntPtr)((long)addy + offset); // Create a unique key by adding offset to base.
        lock (cachedPointer) // Lock to ensure thread safety.
        {
            if (cachedPointer.TryGetValue(key, out var value) && cacheTimestamps.TryGetValue(key, out var value2) && DateTime.Now - value2 < cachedDurationTimeStamp)
            {
                return value; // Return cached pointer if valid.
            }

            IntPtr intPtr = ReadPointer(addy, offset); // Read pointer.
            cachedPointer[key] = intPtr; // Store in cache.
            cacheTimestamps[key] = DateTime.Now; // Update timestamp.
            return intPtr; // Return.
        }
    }

    // Reads a pointer following a chain of multiple offsets (multilevel pointer resolution).
    public IntPtr ReadPointer(IntPtr addy, int[] offsets)
    {
        IntPtr intPtr = addy; // Start at base address.
        foreach (int offset in offsets) // Iterate through offsets.
        {
            intPtr = ReadPointerCached(intPtr, offset); // Move down one level in pointer chain.
            if (intPtr == IntPtr.Zero) // If invalid pointer encountered, return zero.
            {
                return IntPtr.Zero;
            }
        }
        return intPtr; // Return final resolved pointer.
    }

    // Overloaded methods to call ReadPointer with specific fixed offset counts.

    public IntPtr ReadPointer(IntPtr addy, int offset1, int offset2)
    {
        return ReadPointer(addy, new int[2] { offset1, offset2 });
    }

    public IntPtr ReadPointer(IntPtr addy, int offset1, int offset2, int offset3)
    {
        return ReadPointer(addy, new int[3] { offset1, offset2, offset3 });
    }

    public IntPtr ReadPointer(IntPtr addy, int offset1, int offset2, int offset3, int offset4)
    {
        return ReadPointer(addy, new int[4] { offset1, offset2, offset3, offset4 });
    }

    public IntPtr ReadPointer(IntPtr addy, int offset1, int offset2, int offset3, int offset4, int offset5)
    {
        return ReadPointer(addy, new int[5] { offset1, offset2, offset3, offset4, offset5 });
    }

    public IntPtr ReadPointer(IntPtr addy, int offset1, int offset2, int offset3, int offset4, int offset5, int offset6)
    {
        return ReadPointer(addy, new int[6] { offset1, offset2, offset3, offset4, offset5, offset6 });
    }

    public IntPtr ReadPointer(IntPtr addy, int offset1, int offset2, int offset3, int offset4, int offset5, int offset6, int offset7)
    {
        return ReadPointer(addy, new int[7] { offset1, offset2, offset3, offset4, offset5, offset6, offset7 });
    }

    // Reads raw bytes from memory.
    public byte[] ReadBytes(IntPtr addy, int bytes)
    {
        byte[] array = new byte[bytes]; // Allocate buffer.
        ReadProcessMemory(gameProcess.Handle, addy, array, array.Length, IntPtr.Zero); // Read bytes.
        return array; // Return raw data.
    }

    // Reads raw bytes from memory at address plus offset.
    public byte[] ReadBytes(IntPtr addy, int offset, int bytes)
    {
        byte[] array = new byte[bytes]; // Allocate buffer.
        ReadProcessMemory(gameProcess.Handle, addy + offset, array, array.Length, IntPtr.Zero); // Read.
        return array; // Return.
    }

    // Reads a 4-byte integer.
    public int ReadInt(IntPtr address)
    {
        try
        {
            return BitConverter.ToInt32(ReadBytes(address, 4), 0); // Read 4 bytes, convert to int.
        }
        catch
        {
            return 0; // On failure, return 0.
        }
    }

    // Reads a 4-byte integer from address + offset.
    public int ReadInt(IntPtr address, int offset)
    {
        try
        {
            return BitConverter.ToInt32(ReadBytes(address + offset, 4), 0); // Read + convert.
        }
        catch
        {
            return 0;
        }
    }

    // Reads an 8-byte long integer (used as pointer).
    public IntPtr ReadLong(IntPtr address)
    {
        try
        {
            return (IntPtr)BitConverter.ToInt64(ReadBytes(address, 8), 0); // Convert 8 bytes to long pointer.
        }
        catch
        {
            return IntPtr.Zero;
        }
    }

    // Reads long with offset.
    public IntPtr ReadLong(IntPtr address, int offset)
    {
        try
        {
            return (IntPtr)BitConverter.ToInt64(ReadBytes(address + offset, 8), 0);
        }
        catch
        {
            return IntPtr.Zero;
        }
    }

    // Reads a floating-point number (4 bytes).
    public float ReadFloat(IntPtr address)
    {
        try
        {
            return BitConverter.ToSingle(ReadBytes(address, 4), 0); // Convert 4 bytes to float.
        }
        catch
        {
            return 0f;
        }
    }

    // Reads float with offset.
    public float ReadFloat(IntPtr address, int offset)
    {
        try
        {
            return BitConverter.ToSingle(ReadBytes(address + offset, 4), 0);
        }
        catch
        {
            return 0f;
        }
    }

    // Reads a 3D vector (Vector3) consisting of three floats (x, y, z).
    public Vector3 ReadVec(IntPtr address)
    {
        try
        {
            byte[] value = ReadBytes(address, 12); // 12 bytes (3 floats)
            return new Vector3(
                BitConverter.ToSingle(value, 0), // X coordinate.
                BitConverter.ToSingle(value, 4), // Y coordinate.
                BitConverter.ToSingle(value, 8)  // Z coordinate.
            );
        }
        catch
        {
            return new Vector3(float.NaN, float.NaN, float.NaN); // Return invalid vector.
        }
    }

    // Reads a Vector3 at address + offset.
    public Vector3 ReadVec(IntPtr address, int offset)
    {
        try
        {
            byte[] value = ReadBytes(address + offset, 12);
            return new Vector3(
                BitConverter.ToSingle(value, 0),
                BitConverter.ToSingle(value, 4),
                BitConverter.ToSingle(value, 8)
            );
        }
        catch
        {
            return new Vector3(float.NaN, float.NaN, float.NaN);
        }
    }

    // Reads a 4x4 transformation matrix (16 floats).
    public float[] ReadMatrix(IntPtr address)
    {
        try
        {
            byte[] value = ReadBytes(address, 64); // 64 bytes total (16 floats).
            float[] array = new float[16]; // Allocate float array.
            for (int i = 0; i < 16; i++)
            {
                array[i] = BitConverter.ToSingle(value, i * 4); // Convert every 4 bytes into a float.
            }
            return array;
        }
        catch
        {
            return new float[16]; // Return default empty matrix.
        }
    }

    // Utility function to clamp a float value between a min and max.
    public static float Clamp(float value, float min, float max)
    {
        if (value < min) return min; // If below min, return min.
        if (value > max) return max; // If above max, return max.
        return value; // Otherwise, return the value unchanged.
    }
}