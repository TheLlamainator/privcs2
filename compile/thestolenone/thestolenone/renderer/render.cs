// This is the overlay form that draws ESP and handles aim assist.
// It's a transparent topmost window using GDI for drawing.
// I have a custom keyboard hook for toggle detection and used mouse_event for aim movement.
// Note: ESP is super laggy in online matches and kills FPS but fine in private matches, will optimize asap.. im working on it!
using llm.cheat; // Access Memory and Utility classes
using llm.cheat.input; // Input constants and handler
using System;
using System.Collections.Generic; // Needed for List<T> and Dictionary<K,V> usage
using System.ComponentModel; // For IContainer (designer support)
using System.Diagnostics; // For Process and ProcessModule
using System.Drawing; // For Pen, Color, Graphics, etc.
using System.Drawing.Drawing2D; // For SmoothingMode
using System.Numerics; // For Vector2 usage (aim math)
using System.Runtime.InteropServices; // For DllImport, PInvoke
using System.Threading; // For Thread.Sleep
using System.Windows.Forms; // For Form, Timer, Control, Keys, etc.

public class PerceptionEnhancer : Form // Main overlay window class
{
    // ---------------------------------------------------------
    // Core fields
    // ---------------------------------------------------------
    private readonly MemoryHandler quantumMemory; // Reference to memory reader, cannot be null
    private readonly EntityManager sentientEntityManager; // Manages all in-game entities
    private readonly System.Windows.Forms.Timer chronoRenderTimer; // Timer controlling render refresh rate
    private Pen luminousEspPen; // GDI Pen object used to draw ESP boxes
    private static Vector2 previousDelta = Vector2.Zero; // Stores previous frame delta for smoothing calculations
    private static Vector2 currentVelocity = Vector2.Zero; // Current aiming velocity vector for humanized aim
    private static readonly Random stochasticRandomizer = new Random(); // Random number generator for humanization
    private static DateTime timestampLastShot = DateTime.Now; // Tracks last fired shot (currently unused)
    private static Entity entityLastTarget = null; // Previously locked aim target
    private static DateTime timestampTargetLockStart = DateTime.Now; // When target lock started for smooth aim
    private IContainer designerComponents; // Windows Form designer container for controls/components

    // ---------------------------------------------------------
    // DLL Imports / PInvoke
    // ---------------------------------------------------------
    [DllImport("user32.dll")] // PInvoke to get extended window styles
    private static extern int GetWindowLong(IntPtr windowHandle, int index);

    [DllImport("user32.dll")] // PInvoke to set extended window styles
    private static extern int SetWindowLong(IntPtr windowHandle, int index, int newValue);

    [DllImport("user32.dll")] // PInvoke to simulate mouse input events
    private static extern void mouse_event(uint flags, uint deltaX, uint deltaY, uint data, int extraInfo);

    [DllImport("user32.dll", SetLastError = true)] // PInvoke to install low-level keyboard hook
    private static extern IntPtr SetWindowsHookEx(int hookId, InputHandler.LowLevelKeyboardProc callbackProc, IntPtr moduleHandle, uint threadId);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)] // Marshals C-style BOOL into C# bool
    private static extern bool UnhookWindowsHookEx(IntPtr hookHandle); // Uninstalls keyboard hook

    [DllImport("kernel32.dll", CharSet = CharSet.Auto)] // Retrieves module handle for PInvoke
    private static extern IntPtr GetModuleHandle(string moduleName);

    [DllImport("user32.dll")] // Returns handle to the foreground window
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")] // Gets process ID from window handle
    private static extern uint GetWindowThreadProcessId(IntPtr windowHandle, out uint processId);

    public PerceptionEnhancer(MemoryHandler quantumMemoryRef, EntityManager sentientEntityManagerRef) // Overlay constructor
    {
        // Initialize the Windows Form components created by the designer
        InitializeComponent(); // Calls designer-generated code to set up controls, form size, etc.

        // Assign passed-in references to class fields for memory reading and entity management
        this.quantumMemory = quantumMemoryRef; // Stores the memory reader instance
        this.sentientEntityManager = sentientEntityManagerRef; // Stores entity manager reference

        // Enable double buffering for GDI rendering, reduces flicker
        DoubleBuffered = true; // Prevents flicker by rendering offscreen first
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        // ControlStyles.UserPaint: tells system we're handling painting manually
        // ControlStyles.AllPaintingInWmPaint: bypasses background erase for faster drawing
        // ControlStyles.OptimizedDoubleBuffer: combines the above into a single off-screen buffer

        // Initialize the timer controlling rendering updates
        chronoRenderTimer = new System.Windows.Forms.Timer { Interval = 16 };
        // Interval = 16ms corresponds roughly to ~60 FPS refresh rate (1000ms / 16ms = 62.5)
        chronoRenderTimer.Tick += (quarkSender, quarkEvent) => Invalidate();
        // On every Tick event, call Invalidate() to schedule OnPaint redraw
        // Lambda avoids creating a separate method; quarkSender/quarkEvent are arbitrary exotic names

        // Automatically start the timer if either ESP or Aim Assist is enabled
        if (Functions.BoneESPEnabled || Functions.AimAssistEnabled)
            chronoRenderTimer.Start();
        // Start() enables timer events; in C++ terms this would be like registering a periodic callback function

        // Subscribe to setting change events for dynamic toggle handling
        Functions.BoneESPEnabledChanged += OnFeatureEnabledChanges;
        Functions.AimAssistEnabledChanged += OnFeatureEnabledChanges;
        // Whenever the user toggles Bone ESP or Aim Assist, OnFeatureEnabledChanges will be triggered

        // Set up the global low-level keyboard hook
        InputHandler.keyboardProcDelegate = InputHandler.KeyboardProc;
        // Assign the delegate (function pointer in C++ terms) to our static field

        Process currentProcess = Process.GetCurrentProcess(); // Retrieve the current process object
        ProcessModule mainModule = currentProcess.MainModule; // Get the main executable module info
        InputHandler.keyboardHookId = SetWindowsHookEx(
            IConstants.WH_KEYBOARD_LL, // Low-level keyboard hook ID
            InputHandler.keyboardProcDelegate, // Delegate callback
            GetModuleHandle(mainModule.ModuleName), // Module handle as HINSTANCE in Win32
            0u // Thread ID 0 = attach to all threads in this process
        );
        // Stores the hook ID so it can later be unhooked
        // Equivalent C++: HHOOK = SetWindowsHookEx(WH_KEYBOARD_LL, KeyboardProc, hModule, 0);
    }

    // ---------------------------------------------------------
    // Event handler for toggling features
    // ---------------------------------------------------------

    private void OnFeatureEnabledChanges(object exoticSender, EventArgs exoticArgs) // Triggered when a feature is toggled
    {
        // Check if either Bone ESP or Aim Assist is currently enabled
        if (Functions.BoneESPEnabled || Functions.AimAssistEnabled)
        {
            chronoRenderTimer.Start(); // Ensure timer is running for rendering
            Invalidate(); // Force immediate repaint to reflect changes
        }
        else
        {
            chronoRenderTimer.Stop(); // Stop rendering when all features are disabled
            Invalidate(); // Force repaint to clear any leftover drawings
        }
        // Note: In a C++ Win32 app, this would be equivalent to enabling/disabling a WM_TIMER callback
    }

    private void Overlay_Load(object quarkSender, EventArgs quarkEvent) // Form load event, triggered when the overlay is first shown
    {
        // Remove the window border to make the form a frameless overlay
        FormBorderStyle = FormBorderStyle.None;
        // In Win32 terms, this sets WS_BORDER and WS_CAPTION styles off

        // Make sure the overlay stays on top of all other windows
        TopMost = true;
        // Equivalent to setting HWND_TOPMOST in C++ using SetWindowPos

        // Set the background color to white; this will later be used for transparency
        BackColor = Color.White;
        // GDI will fill the window's background with this color during painting

        // Make white pixels fully transparent
        TransparencyKey = Color.White;
        // Any pixel rendered with this color will not be drawn, creating a see-through effect
        // Equivalent in Win32: SetLayeredWindowAttributes(hWnd, RGB(255,255,255), 0, LWA_COLORKEY);

        // Make the overlay cover the entire primary screen
        Bounds = Screen.PrimaryScreen.Bounds;
        // Assigns the rectangle (0,0,ScreenWidth,ScreenHeight) to the form
        // In C++: MoveWindow(hWnd, 0, 0, GetSystemMetrics(SM_CXSCREEN), GetSystemMetrics(SM_CYSCREEN), TRUE);

        // Retrieve the current extended window style (EXSTYLE) flags
        int exoticExStyle = GetWindowLong(Handle, RConstants.GWL_EXSTYLE);
        // In Win32, GetWindowLong(hWnd, GWL_EXSTYLE) returns current extended style bitmask

        // Apply layered and transparent extended window styles to allow click-through
        SetWindowLong(
            Handle, // Handle to this overlay form
            RConstants.GWL_EXSTYLE, // We're modifying the extended style
            exoticExStyle | RConstants.WS_EX_LAYERED | RConstants.WS_EX_TRANSPARENT
        );
        // WS_EX_LAYERED allows transparency and alpha blending
        // WS_EX_TRANSPARENT makes mouse events pass through this window
        // In C++: SetWindowLong(hWnd, GWL_EXSTYLE, existingExStyle | WS_EX_LAYERED | WS_EX_TRANSPARENT);
    }

    protected override void OnPaint(PaintEventArgs quarkPaintArgs) // Main drawing routine for overlay, invoked automatically by Windows
    {
        // Always call the base Form OnPaint to ensure standard painting behavior happens first
        base.OnPaint(quarkPaintArgs);

        // Get the GDI+ graphics object from the PaintEventArgs for drawing on the overlay surface
        Graphics etherealGraphics = quarkPaintArgs.Graphics;

        // Disable anti-aliasing and smoothing for pixel-perfect ESP boxes (faster rendering)
        etherealGraphics.SmoothingMode = SmoothingMode.None;

        // Ensure our ESP pen is initialized or updated if color/width changed
        if (luminousEspPen == null || luminousEspPen.Color != Color.Orange || luminousEspPen.Width != 1)
            luminousEspPen = new Pen(Color.Orange, 1);

        // Get the process associated with our memory reader for foreground checks
        Process quasarProc = quantumMemory.GetProcess();
        bool isOverlayForeground = false; // Flag to indicate if the game is currently in focus
        IntPtr foregroundWindowHandle = GetForegroundWindow(); // Win32 call to get current active window handle

        if (foregroundWindowHandle != IntPtr.Zero) // Ensure a window is actually active
        {
            GetWindowThreadProcessId(foregroundWindowHandle, out uint windowPID); // Get PID from handle
            isOverlayForeground = windowPID == (uint)quasarProc.Id; // Compare with our target process
        }

        if (!isOverlayForeground) return; // If the game is not active, skip all drawing to save performance

        // Fetch local player and all entities from the entity manager
        Entity localSentientEntity = sentientEntityManager.LocalPlayer;
        List<Entity> cosmicEntityArray = sentientEntityManager.Entities;

        if (localSentientEntity.PawnAssetRegistryPointer == IntPtr.Zero) return; // Local player not initialized

        // Calculate screen center for FOV/aim assist calculations
        Vector2 screenEpicenter = new Vector2(Width / 2f, Height / 2f);

        // Determine if aim assist toggle is active via key press or fallback
        bool aimAssistToggleActive = InputHandler.ToggleKeyPressed || InputHandler.IsToggleKeyPressedFallback();

        Entity chosenTarget = null; // Will store the closest entity within FOV
        float minDistanceToCenter = float.MaxValue; // Initialize with maximum possible distance

        // Iterate over all entities to process ESP and aim assist
        foreach (Entity sentientEntity in cosmicEntityArray)
        {
            // Skip if entity is invalid, dead, or same team as local player
            if (sentientEntity.PawnAssetRegistryPointer == IntPtr.Zero || sentientEntity.health <= 0 || sentientEntity.team == localSentientEntity.team) continue;

            // Calculate box height for ESP based on head-to-feet distance
            float espHeight = Math.Abs(sentientEntity.position2D.Y - sentientEntity.head2D.Y);
            espHeight = Math.Max(espHeight, 30f); // Clamp minimum height to 30 pixels

            float espWidth = espHeight / 1.2f; // Width proportional to height
            float halfESPWidth = espWidth * 0.5f; // Half width for positioning

            float espX = sentientEntity.head2D.X - halfESPWidth / 2f; // X-coordinate for rectangle
            float espY = sentientEntity.head2D.Y - (espWidth - espHeight); // Y-coordinate for rectangle

            // Skip drawing if rectangle would be off-screen or contains invalid values
            if (espX < 0 || espY < 0 || espX + halfESPWidth > Width || espY + espWidth > Height || float.IsNaN(espX) || float.IsNaN(espY)) continue;

            // Draw the ESP rectangle around the entity
            etherealGraphics.DrawRectangle(luminousEspPen, espX, espY, halfESPWidth, espWidth);

            // Draw bones if enabled and entity has enough bone points
            if (Functions.BoneESPEnabled && sentientEntity.bones2D != null && sentientEntity.bones2D.Count >= 18)
            {
                (int, int)[] boneConnections = new (int, int)[]
                {
                    (0, 1), (1, 2), (2, 3), (3, 4), (4, 5), (4, 6), (6, 7), (7, 8), (8, 9),
                    (4, 10), (10, 11), (11, 12), (12, 13), (8, 14), (14, 15), (8, 16), (16, 17)
                };

                for (int i = 0; i < boneConnections.Length; i++)
                {
                    var (boneA, boneB) = boneConnections[i];

                    // Ensure bones exist within array bounds
                    if (boneA < sentientEntity.bones2D.Count && boneB < sentientEntity.bones2D.Count)
                    {
                        Vector2 pointA = sentientEntity.bones2D[boneA];
                        Vector2 pointB = sentientEntity.bones2D[boneB];

                        // Skip invalid bone points (-99 or NaN)
                        if (pointA.X != -99f && pointA.Y != -99f && pointB.X != -99f && pointB.Y != -99f &&
                            !float.IsNaN(pointA.X) && !float.IsNaN(pointA.Y) && !float.IsNaN(pointB.X) && !float.IsNaN(pointB.Y))
                        {
                            // Draw a line connecting the bones
                            etherealGraphics.DrawLine(luminousEspPen, pointA.X, pointA.Y, pointB.X, pointB.Y);
                        }
                    }
                }
            }

            // Skip aim assist calculations if disabled, toggle not pressed, or head coordinates invalid
            if (!Functions.AimAssistEnabled || !aimAssistToggleActive || sentientEntity.head2D.X == -99f || sentientEntity.head2D.Y == -99f ||
                float.IsNaN(sentientEntity.head2D.X) || float.IsNaN(sentientEntity.head2D.Y)) continue;

            // Distance from center for FOV calculations
            float distanceToScreenCenter = Vector2.Distance(screenEpicenter, sentientEntity.head2D);
            float fovRadius = Functions.AimAssistFOVSize * 20f;

            // Check if this entity is the closest within FOV
            if (distanceToScreenCenter <= fovRadius && distanceToScreenCenter < minDistanceToCenter)
            {
                minDistanceToCenter = distanceToScreenCenter;
                chosenTarget = sentientEntity;
            }
        }

        // Draw FOV circle around screen center if aim assist is active
        if (Functions.AimAssistEnabled && aimAssistToggleActive)
        {
            float fovRadius = Functions.AimAssistFOVSize * 20f;
            Pen fovVisualPen = new Pen(Color.FromArgb(75, 0, 0, 0), 1f); // Semi-transparent black pen
            etherealGraphics.DrawEllipse(fovVisualPen, screenEpicenter.X - fovRadius, screenEpicenter.Y - fovRadius, fovRadius * 2f, fovRadius * 2f);
        }

        // Apply aim assist movement if target exists
        if (Functions.AimAssistEnabled && aimAssistToggleActive && chosenTarget != null)
        {
            Vector2 targetHead = chosenTarget.head2D;
            targetHead.Y -= 4f + (float)stochasticRandomizer.NextDouble() * 2f; // Randomize Y for human-like aim

            Vector2 deltaVector = targetHead - screenEpicenter; // Direction vector from center to target
            float deltaLength = deltaVector.Length(); // Magnitude of vector
            float angleRadians = (float)Math.Atan2(deltaVector.Y, deltaVector.X); // Angle in radians

            // Lock factor based on how long we've been locked on
            double lockElapsedMs = (DateTime.Now - timestampTargetLockStart).TotalMilliseconds;
            float lockFactor = (lockElapsedMs < 150.0) ? MemoryHandler.Clamp((float)(1.5 - lockElapsedMs / 100.0), 0.3f, 1f) : 1f;
            deltaVector *= lockFactor;

            Vector2 aimDelta = new Vector2((float)(Math.Cos(angleRadians) * deltaLength), (float)(Math.Sin(angleRadians) * deltaLength));

            float smoothFactor = Functions.AimAssistSmoothing / 100f;
            smoothFactor = MemoryHandler.Clamp(smoothFactor, 0.05f, 0.95f);
            float accelFactor = 1f - (float)Math.Pow(smoothFactor, 2.3);

            // Update current velocity with smoothing and acceleration
            currentVelocity = currentVelocity * 0.85f + aimDelta * accelFactor * 0.15f;
            Vector2 moveDelta = currentVelocity;

            // Clamp maximum speed to avoid overly fast mouse movement
            float maxMouseSpeed = 13f;
            moveDelta.X = MemoryHandler.Clamp(moveDelta.X, -maxMouseSpeed, maxMouseSpeed);
            moveDelta.Y = MemoryHandler.Clamp(moveDelta.Y, -maxMouseSpeed, maxMouseSpeed);

            // Apply the movement via mouse_event Win32 call
            mouse_event(IConstants.MOUSEEVENTF_MOVE, (uint)moveDelta.X, (uint)moveDelta.Y, 0u, 0);

            // Small random delay to simulate human-like movement
            Thread.Sleep(stochasticRandomizer.Next(1, 4));
        }
    }

    protected override void Dispose(bool disposing) // Cleanup
    {
        if (disposing)
        {
            if (InputHandler.keyboardHookId != IntPtr.Zero)
            {
                UnhookWindowsHookEx(InputHandler.keyboardHookId);
            }

            chronoRenderTimer.Stop();
            chronoRenderTimer.Dispose();
            luminousEspPen?.Dispose();
            Functions.BoneESPEnabledChanged -= OnFeatureEnabledChanges;
            Functions.AimAssistEnabledChanged -= OnFeatureEnabledChanges;
            designerComponents?.Dispose();
        }
        base.Dispose(disposing);
    }

    private void InitializeComponent() // Designer generated
    {
        this.SuspendLayout();
        this.AutoScaleDimensions = new SizeF(7F, 15F);
        this.AutoScaleMode = AutoScaleMode.Font;
        this.ClientSize = new Size(1920, 1080);
        this.FormBorderStyle = FormBorderStyle.None;
        this.Name = "Overlay";
        this.Text = "llm.cheat";
        this.TopMost = true;
        this.Load += new EventHandler(this.Overlay_Load);
        this.ResumeLayout(false);
    }
}