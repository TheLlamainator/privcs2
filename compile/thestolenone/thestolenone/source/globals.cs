using System; // Provides base .NET functionality, though not strictly needed here (kept for consistency with project)

namespace llm.cheat.Data // Namespace grouping all cheat-related data definitions
{
    public static class Offsets // Static class: container for memory offsets (global constants for external process memory)
    {
        public static int dwViewMatrix = 0x00;      // 1. Offset of the 4x4 view matrix in client memory
                                                    // 2. Used in world-to-screen (W2S) projection
                                                    // 3. Essential for converting 3D game coords to 2D overlay coords
                                                    // 4. Must be updated when game updates (patch changes this frequently)
                                                    // 5. Typically located in client.dll or rendering module
                                                    // 6. Incorrect value here + ESP will not align with players
                                                    // 7. Often reversed using pattern scans
                                                    // 8. Value stored in contiguous memory (16 floats = 64 bytes)
                                                    // 9. Requires read-only access - no need to write
                                                    // 10. Shared by entity drawing, aim assist, and bone ESP

        public static int dwEntityList = 0x00;      // 1. Offset for pointer to global entity list
                                                    // 2. Holds references to all players, NPCs, projectiles, etc.
                                                    // 3. Root structure used in iteration loops (for ESP)
                                                    // 4. Each entry is a pointer + must be dereferenced multiple times
                                                    // 5. A wrong offset results in reading garbage entities
                                                    // 6. Updated by engine updates (patch sensitive)
                                                    // 7. Often requires dynamic scanning with masks
                                                    // 8. Used with indexes (0-64 for players usually)
                                                    // 9. Must be validated per entity (null/health checks)
                                                    // 10. Backbone of the cheat - almost every feature depends on this

        public static int dwLocalPlayerPawn = 0x00; // 1. Pointer to the local player's pawn structure
                                                    // 2. Used for reading your position, team, health, etc.
                                                    // 3. Critical for filtering out "self" from ESP/Aim assist
                                                    // 4. Often a multi-level pointer chain
                                                    // 5. Value is null until fully spawned
                                                    // 6. Wrong offset breaks aim-assist entirely
                                                    // 7. Memory region is dynamic; requires updates every patch
                                                    // 8. Reading too early causes crashes/null refs
                                                    // 9. Tied to controller/player object
                                                    // 10. Must be validated before use in loops

        public static int dwViewAngles = 0x00;      // 1. Pointer to view angle (pitch/yaw) memory
                                                    // 2. Writing here allows instant aimbot (snap aim)
                                                    // 3. Reading gives current look direction
                                                    // 4. Sensitive: anti-cheat may hook writes
                                                    // 5. Stored as float[2] usually
                                                    // 6. Overwrites can trigger VAC if not humanized
                                                    // 7. Needs clamping (pitch limited -89 to +89 usually)
                                                    // 8. Wrong offset causes recoil-like snapping
                                                    // 9. Useful for anti-recoil calculations
                                                    // 10. Highly watched by memory integrity scans

        public static int m_iHealth = 0x00;         // 1. Player health integer field
                                                    // 2. 0 = dead, >0 = alive
                                                    // 3. Max usually 100
                                                    // 4. Needed to skip corpses in ESP
                                                    // 5. Useful for health-based ESP coloring
                                                    // 6. Writing possible but dangerous (godmode detection)
                                                    // 7. Wrong offset = all players read as dead
                                                    // 8. Integer stored in pawn object
                                                    // 9. Frequently used offset, stable across patches
                                                    // 10. Critical for all gameplay-related overlays

        public static int m_vecViewOffset = 0x00;   // 1. Vector3 defining eye-level offset
                                                    // 2. Added to origin to get camera/head position
                                                    // 3. Needed for drawing head ESP boxes
                                                    // 4. Used in aim-assist to target head vs body
                                                    // 5. Float[3] array (x,y,z)
                                                    // 6. Incorrect offset misplaces head above/below model
                                                    // 7. Stable but patch-sensitive
                                                    // 8. Derived from model data
                                                    // 9. Combined with m_vOldOrigin for absolute head coords
                                                    // 10. Vital for accurate aimbot targeting

        public static int m_vOldOrigin = 0x00;      // 1. Player's base world position (feet)
                                                    // 2. Vector3 (x,y,z float triplet)
                                                    // 3. Used for ESP box bottoms
                                                    // 4. Needed in distance calculations
                                                    // 5. Origin + ViewOffset = eye position
                                                    // 6. Usually stable offset
                                                    // 7. Misaligned offset = players drawn in wrong spots
                                                    // 8. Critical for projecting onto screen
                                                    // 9. Cannot be safely written (teleport detection)
                                                    // 10. Must always be validated (NaN checks)

        public static int m_iTeamNum = 0x00;        // 1. Integer ID of team
                                                    // 2. Used to color ESP boxes (red enemy / blue ally)
                                                    // 3. Critical for filtering aim-assist targets
                                                    // 4. Teams vary per game (T/CT, Radiant/Dire, etc.)
                                                    // 5. Wrong offset = friendly fire aim
                                                    // 6. Value often small int (1,2 or 2,3)
                                                    // 7. Stable but patch sensitive
                                                    // 8. Combined with entity index
                                                    // 9. Useful for team-based overlays
                                                    // 10. Used in triggerbots as condition filter

        public static int m_hPlayerPawn = 0x00;     // 1. Handle linking controller to pawn
                                                    // 2. Indirect reference: must resolve through list
                                                    // 3. Needed to connect controllers to entities
                                                    // 4. Without this you can't find real pawn pointer
                                                    // 5. Wrong offset = null pawn refs
                                                    // 6. Value is an int with bitmask data
                                                    // 7. Requires shifting to index properly
                                                    // 8. Known for breaking often between patches
                                                    // 9. Used in both ESP and local player lookup
                                                    // 10. One of trickier offsets to maintain

        public static int m_modelState = 0x00;      // 1. Structure holding model state data
                                                    // 2. Includes animation, bone arrays, poses
                                                    // 3. Needed to access bones for Bone ESP
                                                    // 4. Offset points into scene node usually
                                                    // 5. Wrong offset + bones list empty
                                                    // 6. 3D skeleton depends on this
                                                    // 7. Commonly patched offset
                                                    // 8. Large structure - read carefully
                                                    // 9. Sensitive to version changes
                                                    // 10. Key to drawing accurate skeletons

        public static int m_pGameSceneNode = 0x00;  // 1. Pointer to game scene node
                                                    // 2. Scene node links pawn + rendering engine
                                                    // 3. Needed for bone access and world transforms
                                                    // 4. Wrong offset + no skeleton/ESP
                                                    // 5. Large memory structure
                                                    // 6. Must be dereferenced before use
                                                    // 7. Patch sensitive - often updated
                                                    // 8. Usually offset of pawn object
                                                    // 9. Not useful for simple ESP boxes
                                                    // 10. Critical for bone-based aim/ESP
    }
}