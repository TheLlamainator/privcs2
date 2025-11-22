using System;
using System.Collections.Generic;
using System.Numerics;

public class Entity
{
    public IntPtr PawnAssetRegistryPointer { get; set; }
    // Stores the memory address (pointer) to this entity's "pawn" structure in the game's memory
    // Represented by IntPtr, which is platform-sized (32-bit or 64-bit depending on process)
    // Acts as the primary reference to retrieve or update entity-specific data via memory reads
    // Analogous to a 'uintptr_t' in C++ pointing to a struct of player info
    // Without this, you cannot dereference to get positions, health, team ID, etc.
    // The game allocates these pawn structures dynamically, so this pointer changes every session
    // Helps distinguish valid entities (non-null) from garbage or dead players (null/zero pointer)
    // This is the link between external code and internal game state
    // If this pointer is invalid, all following reads will result in wrong/missing data
    // Must be validated before accessing - often via pointer chains in memory hacks

    public Vector3 PawnPosition { get; set; }
    // Represents the current world-space coordinates of the entity (x, y, z)
    // Stored as a Vector3 (three floating-point values), used for movement and physics
    // Typically read directly from the pawn's memory block at an offset like +0x138
    // In rendering, this is the basis for transforming 3D points into 2D screen coordinates
    // In C++ game engines, this would be part of the entity's transform component
    // Needed for distance calculations, collision checks, and drawing ESP boxes
    // Often updated every frame since entity positions are dynamic
    // A zero vector may indicate invalid read or entity not loaded
    // Used as the origin for hitbox, bone, and aim assist calculations
    // Important for both visuals (ESP) and functional features (aimbot)

    public Vector3 PawnOrigin { get; set; }
    // Defines the original or "spawn" position of the entity in the game world
    // Useful for calculating movement deltas, pathing, or checking respawn points
    // In some games, origin differs from live position due to animations or offsets
    // Can be used to measure how far an entity has moved since its spawn
    // Typically read from a separate memory offset in the pawn struct
    // In engine terms, this may align with root bone transform at spawn
    // Not always needed for overlay drawing but essential for deeper movement logic
    // Often helpful in trajectory prediction systems (like projectiles/aim assist)
    // In C++ you might store this as 'Vector3 origin;' within entity_t struct
    // A constant reference point compared to dynamic PawnPosition

    public Vector3 view { get; set; }
    // A 3D vector representing the direction the entity is currently looking
    // Often derived from view angles or camera orientation in the game
    // Stored as a unit vector pointing forward relative to the player's perspective
    // Essential for determining line of sight and visibility checks
    // In aim assist, comparing player's view with target's position decides adjustments
    // Typically updated every frame, as players move their mouse or controller
    // Equivalent to 'vec3 viewDir;' in a C++ entity struct
    // Used in visibility ESPs to draw "view lines" showing where enemies look
    // Crucial for backstab/behind detection in competitive cheats
    // Often stored internally in radians/angles and converted to vector format

    public Vector2 position2D { get; set; }
    // The screen-space projection of the PawnPosition (after world-to-screen transformation)
    // Represents where the entity's body/feet appear on the overlay screen
    // Computed by multiplying world coordinates with the game's view-projection matrix
    // Used to draw 2D bounding boxes and ESP overlays aligned with entity
    // In C++ terms: after calling WorldToScreen(matrix, pawnPos, screenPos)
    // Essential for placing rectangles, tracers, or text in correct place
    // Invalid if behind camera (e.g., produces NaN or negative Z values)
    // Always recomputed each frame since player's camera changes
    // Without this, overlay would not know where to draw on-screen
    // Commonly paired with head2D for top-bottom box drawing

    public Vector2 head2D { get; set; }
    // The 2D screen projection of the entity's head bone position
    // Used for precision ESP (head markers, aim targeting, bone ESP)
    // Computed the same way as position2D, but from the head bone's world coordinates
    // Helps distinguish the top of the character model for box sizing
    // In aim assist, often used as the lock-on target for headshots
    // Invalid if bone isn't resolved or projection fails (e.g., -99f sentinel values)
    // Typically combined with position2D to draw vertical lines or skeletons
    // In C++ terms, stored as screenHeadPos = WorldToScreen(boneHead)
    // Critical for headshot-only aim cheats
    // If missing, the ESP cannot properly size or locate entity's upper body

    public int team { get; set; }
    // Stores the team identifier for the entity (e.g., Terrorist = 2, CT = 3 in CS:GO)
    // Used to filter ESP/aim assist so it doesn't target teammates
    // Read from pawn's memory, often a small integer flag
    // In C++ entity_t: 'int team;' at fixed offset
    // Crucial for cheat legality (targeting teammates would expose suspicious behavior)
    // Used for coloring ESP boxes (blue for friendly, red for enemy, etc.)
    // Prevents aim assist logic from including invalid targets
    // Must be updated frequently, since some games allow team switching
    // Stored in server data but mirrored in client pawn struct
    // Incorrect reads lead to false friend/foe identification

    public int health { get; set; }
    // The entity's current health points (HP)
    // Stored as an integer, decrements as the entity takes damage
    // Used in ESP to draw health bars and show alive/dead states
    // In aimbots, often used to prioritize weak targets
    // In C++ game structs, this is typically 'int health;' near team ID
    // If zero or negative, entity is dead and excluded from targeting
    // Prevents wasteful rendering of dead players in overlays
    // May be capped at game's max health (e.g., 100 or 150)
    // Updated constantly as events happen (shots, explosions, etc.)
    // Vital for filtering and visual accuracy in cheat overlays

    public float distance { get; set; }
    // The calculated distance from the local player to this entity
    // Usually computed as Vector3.Distance(localPos, PawnPosition)
    // Stored as a float for precision
    // Used for sorting entities (nearest target first in aim assist)
    // Helps ESP draw entity info with distance labels
    // In C++ you'd calculate manually with sqrtf(dx*2+dy*2+dz*2)
    // Critical for FOV checks (closer entities prioritized)
    // Allows cheats to ignore far-away entities outside user's engagement zone
    // Helps limit aim assist so it doesn't snap unrealistically far
    // Essential metric in nearly all cheat modules

    public List<Vector3> bones { get; set; }
    // A list of 3D coordinates representing the entity's skeletal bones
    // Each Vector3 corresponds to a joint or bone in the character rig (head, arms, spine, etc.)
    // Extracted from memory via bone matrix array in the pawn struct
    // Needed for skeleton ESP that draws connected lines between bones
    // Used by hitbox aimbots to precisely target specific areas (head, chest, etc.)
    // In C++ cheats: stored as std::vector<Vector3> bones;
    // Can vary in count depending on game model (18+ bones typical for humanoid rigs)
    // Must be recomputed each frame due to character animation
    // Provides exact world-space position for any body part
    // Essential for "bone ESP" overlays and advanced targeting systems

    public List<Vector2> bones2D { get; set; }
    // The 2D screen projection of the bones list
    // Used for drawing bone ESP overlays (skeletons on enemies)
    // Each bone 3D point is converted into screen-space with WorldToScreen
    // If invalid, values often set to (-99, -99) as sentinel values
    // Allows cheats to render human-like wireframes on top of models
    // In aim assist, can refine target points beyond just head/feet
    // In C++: std::vector<Vector2> bonesScreen;
    // Used in combination with a predefined bone connection array
    // Crucial for accurate skeleton ESP rendering
}