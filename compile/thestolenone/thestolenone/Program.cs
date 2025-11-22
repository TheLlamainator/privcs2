using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

using llm.cheat.Data;

internal static class Program
{
    // Import user32.dll function to get current foreground window handle.
    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    // Import user32.dll function to retrieve process ID of a given window handle.
    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    [STAThread] // Marks Main as single-threaded apartment (needed for Windows Forms).
    private static async Task Main()
    {
        Console.Title = "llm.cheat"; // Change console title for clarity.

        try
        {
            // Initialize memory reader for CS2 process.
            MemoryHandler memory = new MemoryHandler();

            // Entity manager handles all entity-related logic.
            EntityManager entityManager = new EntityManager(memory);

            // Dynamically fetch game offsets before running anything else.
            await DynamicOffsetFetcher.FetchAndApplyOffsets();

            // Start background entity update loop in a separate task.
            Task.Run(() => EntityUpdateLoop(memory, entityManager));

            // Initialize WinForms application settings for the overlay.
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Start overlay form which uses memory + entity manager.
            Application.Run(new PerceptionEnhancer(memory, entityManager));
        }
        catch (Exception ex) // Catch initialization errors.
        {
            Console.WriteLine($"[i]: {ex.Message}"); // Log error message.
            Thread.Sleep(5000); // Pause for readability.
            Environment.Exit(1); // Exit with error code.
        }
    }

    // --- Background Entity Update Loop ---

    private static void EntityUpdateLoop(MemoryHandler memory, EntityManager entityManager)
    {
        Stopwatch stopwatch = Stopwatch.StartNew(); // Tracks elapsed time for throttling.

        while (true)
        {
            Process proc = memory.GetProcess(); // Fetch CS2 process reference.

            // Check if CS2 is in the foreground.
            bool cs2IsForeground = IsProcessForeground(proc);

            // Run updates only if features are enabled and CS2 is in focus.
            if (FeaturesEnabled() && cs2IsForeground)
            {
                long startMs = stopwatch.ElapsedTicks / 10000; // Record start time in ms.

                // Fetch latest entity and local player data.
                List<Entity> entities = entityManager.GetEntities();
                Entity local = entityManager.GetLocalPlayer();

                // Update the manager with fresh data.
                entityManager.UpdateLocalPlayer(local);
                entityManager.UpdateEntities(entities);

                // Calculate elapsed time for this cycle.
                long elapsedMs = (stopwatch.ElapsedTicks / 10000) - startMs;

                // Target update rate (approx 60 updates/sec).
                const int targetMs = 16;

                // Sleep only if processing finished early.
                if (elapsedMs < targetMs)
                {
                    Thread.Sleep(targetMs - (int)elapsedMs);
                }
            }
            else
            {
                // If features are off or CS2 is not in focus, reduce CPU load.
                Thread.Sleep(1000);
            }
        }
    }

    // --- Utility Methods ---

    private static bool IsProcessForeground(Process proc)
    {
        IntPtr fgWindow = GetForegroundWindow(); // Get currently focused window.
        if (fgWindow == IntPtr.Zero) return false; // If none, return false.

        GetWindowThreadProcessId(fgWindow, out uint pid); // Get process ID for window.
        return pid == (uint)proc.Id; // Return true if it matches CS2 process.
    }

    private static bool FeaturesEnabled()
    {
        // Helper method to check if any overlay feature is active.
        return Functions.BoxESPEnabled || Functions.BoneESPEnabled || Functions.AimAssistEnabled;
    }
}