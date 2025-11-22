using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading;
using System.Windows.Forms;

using llm.cheat.Data;

public class EntityManager
{
    // -------------------
    // Local Player Handling
    // -------------------

    private Entity localPlayer; // Local player entity that holds all player data
    private readonly object entityLock = new object(); // Lock object used to ensure thread safety

    public Entity LocalPlayer // Thread safe getter for local player
    {
        get
        {
            lock (entityLock) // Ensure no race conditions while reading
            {
                return localPlayer; // Return current local player instance
            }
        }
    }

    public void UpdateLocalPlayer(Entity newLocalPlayer) // Update local player
    {
        lock (entityLock) // Synchronize access while updating shared variable
        {
            localPlayer = newLocalPlayer; // Replace old local player reference with new
        }
    }

    public Entity GetLocalPlayer() // Fetch local player data
    {
        lock (entityLock) // Ensure only one thread can fetch data at a time
        {
            IntPtr pawnPtr = IntPtr.Zero; // This will hold pointer to local player pawn
            for (int i = 0; i < 3; i++) // Retry up to 3 times in case memory read fails
            {
                pawnPtr = memory.ReadPointer(memory.GetModuleBase() + Offsets.dwLocalPlayerPawn);
                if (pawnPtr != IntPtr.Zero) break; // Break early if valid pointer is found
                Thread.Sleep(1); // Small delay to allow memory to update
            }

            if (pawnPtr == IntPtr.Zero) return new Entity(); // Return empty entity if no valid pawn found

            Vector3 pos = memory.ReadVec(pawnPtr, Offsets.m_vOldOrigin); // Read world position of local player
            if (float.IsNaN(pos.X) || float.IsNaN(pos.Y) || float.IsNaN(pos.Z)) return new Entity(); // Validate data

            // Build a new Entity with all basic local player data (position, view, health, etc.)
            return new Entity
            {
                PawnAssetRegistryPointer = pawnPtr,
                PawnPosition = pos,
                PawnOrigin = pos,
                view = memory.ReadVec(pawnPtr, Offsets.m_vecViewOffset),
                team = memory.ReadInt(pawnPtr, Offsets.m_iTeamNum),
                health = memory.ReadInt(pawnPtr, Offsets.m_iHealth)
            };
        }
    }

    // -------------------
    // Entities Handling
    // -------------------

    private List<Entity> entities; // List of all currently available entities (players)

    public List<Entity> Entities // Thread safe getter for entities
    {
        get
        {
            lock (entityLock) // Ensure consistency across multiple threads
            {
                return new List<Entity>(entities); // Return a copy of entity list, not reference
            }
        }
    }

    public void UpdateEntities(List<Entity> newEntities) // Update entity list
    {
        lock (entityLock) // Synchronize update process
        {
            entities = new List<Entity>(newEntities); // Replace with fresh entity list
        }
    }

    public List<Entity> GetEntities() // Fetch all entities
    {
        lock (entityLock) // Lock to avoid concurrent modifications
        {
            cachedViewMatrix = memory.ReadMatrix(memory.GetModuleBase() + Offsets.dwViewMatrix); // Cache view matrix
            List<Entity> entityList = new List<Entity>(); // Temporary List to store results
            IntPtr moduleBase = memory.GetModuleBase(); // Base address of game module
            IntPtr entityListPtr = IntPtr.Zero; // Pointer to entity list in memory

            for (int i = 0; i < 3; i++) // Retry up to 3 times to avoid bad reads
            {
                entityListPtr = memory.ReadPointer(moduleBase + Offsets.dwEntityList);
                if (entityListPtr != IntPtr.Zero) break; // Exit if valid pointer found
                Thread.Sleep(1);
            }

            if (entityListPtr == IntPtr.Zero)
            {
                entities.Clear(); // Clear entities if invalid pointer
                return entityList; // Return empty list
            }

            IntPtr listEntry = memory.ReadPointer(entityListPtr + 16); // Get first entry in entity list
            if (listEntry == IntPtr.Zero)
            {
                entities.Clear();
                return entityList;
            }

            Entity local = GetLocalPlayer(); // Fetch local player reference for filtering
            for (int j = 0; j < 64; j++) // Iterate through possible 64 player slots
            {
                IntPtr controller = memory.ReadPointer(listEntry, j * 120); // Read controller pointer
                if (controller == IntPtr.Zero) continue; // Skip invalid entries

                int pawnHandle = memory.ReadInt(controller, Offsets.m_hPlayerPawn); // Read pawn handle
                if (pawnHandle == 0) continue; // Skip if invalid

                IntPtr listEntry2 = memory.ReadPointer(entityListPtr, 8 * ((pawnHandle & 0x7FFF) >> 9) + 16);
                if (listEntry2 == IntPtr.Zero) continue; // Skip invalid second-level entry

                IntPtr pawn = IntPtr.Zero;
                for (int k = 0; k < 3; k++) // Try multiple times to fetch pawn
                {
                    pawn = memory.ReadPointer(listEntry2, 120 * (pawnHandle & 0x1FF));
                    if (pawn != IntPtr.Zero) break;
                    Thread.Sleep(1);
                }

                if (pawn == IntPtr.Zero || pawn == local.PawnAssetRegistryPointer || memory.ReadInt(pawn, Offsets.m_iHealth) <= 0) continue; // Validate pawn

                Entity ent = PopulateEntity(pawn, local); // Convert raw pawn data to entity object
                if (ent != null) entityList.Add(ent); // Add valid entity to list
            }

            entities = entityList; // Save latest list
            return new List<Entity>(entities); // Return copy of updated entity list
        }
    }

    private Entity PopulateEntity(IntPtr pawnAddress, Entity localPlayer) // Fill entity data
    {
        Vector3 pos = memory.ReadVec(pawnAddress, Offsets.m_vOldOrigin); // Get origin (feet position)
        Vector3 viewOffset = memory.ReadVec(pawnAddress, Offsets.m_vecViewOffset); // Read view offset (head height)
        if (float.IsNaN(pos.X) || float.IsNaN(pos.Y) || float.IsNaN(pos.Z) ||
            float.IsNaN(viewOffset.X) || float.IsNaN(viewOffset.Y) || float.IsNaN(viewOffset.Z))
            return null; // Return null if data is corrupted

        Vector2 screenSize = new Vector2(Screen.PrimaryScreen.Bounds.Width, Screen.PrimaryScreen.Bounds.Height); // Get screen size
        Vector2 pos2D = WorldToScreen(cachedViewMatrix, pos, screenSize); // Convert 3D pos to 2D
        Vector2 head2D = WorldToScreen(cachedViewMatrix, Vector3.Add(pos, viewOffset), screenSize); // Convert head pos
        if (pos2D.X == -99f || head2D.X == -99f) return null; // Return null if offscreen

        IntPtr sceneNode = memory.ReadPointer(pawnAddress, Offsets.m_pGameSceneNode); // Get scene node pointer
        if (sceneNode == IntPtr.Zero) return null; // Validate pointer

        IntPtr boneArray = memory.ReadPointer(sceneNode, Offsets.m_modelState + 128); // Get bone array
        if (boneArray == IntPtr.Zero) return null; // Validate bone array pointer

        List<Vector3> bones = ReadBones(boneArray); // Read 3D bone positions
        if (bones == null || bones.Count == 0) return null; // Validate bones

        List<Vector2> bones2D = ReadBones2D(bones, cachedViewMatrix, screenSize); // Project bones to 2D
        if (bones2D == null || bones2D.Count == 0) return null; // Validate conversion

        // Return fully populated entity with team, health, positions, bones, etc.
        return new Entity
        {
            PawnAssetRegistryPointer = pawnAddress,
            team = memory.ReadInt(pawnAddress, Offsets.m_iTeamNum),
            health = memory.ReadInt(pawnAddress, Offsets.m_iHealth),
            PawnPosition = pos,
            PawnOrigin = pos,
            view = viewOffset,
            position2D = pos2D,
            head2D = head2D,
            distance = Vector3.Distance(memory.ReadVec(localPlayer.PawnAssetRegistryPointer, Offsets.m_vOldOrigin), pos),
            bones = bones,
            bones2D = bones2D
        };
    }

    // -------------------
    // Bone Reading
    // -------------------

    public List<Vector3> ReadBones(IntPtr boneArray) // Read bone positions from array (Not perfect)
    {
        try
        {
            byte[] buffer = memory.ReadBytes(boneArray, 896); // Read raw bytes representing bone data
            List<Vector3> boneList = new List<Vector3>(); // Container for parsed bone vectors
            int[] boneIndices = { 0, 5, 6, 7, 8, 9, 13, 14, 15, 16, 17, 18, 19, 20, 23, 24, 26, 27 }; // Indices of bones of interest

            foreach (int idx in boneIndices) // Loop over relevant bone indices
            {
                if (idx * 32 + 12 <= buffer.Length) // Ensure we don't read beyond buffer
                {
                    float x = BitConverter.ToSingle(buffer, idx * 32); // Extract X coordinate
                    float y = BitConverter.ToSingle(buffer, idx * 32 + 4); // Extract Y coordinate
                    float z = BitConverter.ToSingle(buffer, idx * 32 + 8); // Extract Z coordinate
                    if (!float.IsNaN(x) && !float.IsNaN(y) && !float.IsNaN(z)) // Validate values
                    {
                        boneList.Add(new Vector3(x, y, z)); // Add valid bone position to list
                    }
                }
            }

            return boneList; // Return completed bone list
        }
        catch
        {
            return new List<Vector3>(); // Return empty list on error
        }
    }

    public static List<Vector2> ReadBones2D(List<Vector3> bones, float[] viewMatrix, Vector2 screenSize) // Convert bones to 2D
    {
        List<Vector2> bone2DList = new List<Vector2>(); // Container for converted 2D points
        foreach (Vector3 bone in bones) // Loop through each 3D bone position
        {
            Vector2 pos2D = WorldToScreen(viewMatrix, bone, screenSize); // Convert to screen coords
            bone2DList.Add(pos2D); // Add result to list
        }
        return bone2DList; // Return final list of 2D bone positions
    }

    // -------------------
    // World to Screen
    // -------------------

    private float[] cachedViewMatrix; // Cached view matrix used for rendering calculations

    public static Vector2 WorldToScreen(float[] matrix, Vector3 pos, Vector2 windowSize) // World to screen conversion
    {
        float w = matrix[12] * pos.X + matrix[13] * pos.Y + matrix[14] * pos.Z + matrix[15]; // Perspective divide
        if (w > 0.001f) // Ensure valid projection
        {
            float x = matrix[0] * pos.X + matrix[1] * pos.Y + matrix[2] * pos.Z + matrix[3]; // Calculate X in clip space
            float y = matrix[4] * pos.X + matrix[5] * pos.Y + matrix[6] * pos.Z + matrix[7]; // Calculate Y in clip space
            float screenX = windowSize.X / 2f + windowSize.X / 2f * x / w; // Convert to screen coordinates X
            float screenY = windowSize.Y / 2f - windowSize.Y / 2f * y / w; // Convert to screen coordinates Y
            return new Vector2(screenX, screenY); // Return projected screen vector
        }

        return new Vector2(-99f, -99f); // Return invalid position if offscreen
    }

    // -------------------
    // Constructor and Memory Dependency
    // -------------------

    private readonly MemoryHandler memory; // Memory reader instance to interact with game process

    public EntityManager(MemoryHandler memory) // Constructor
    {
        this.memory = memory; // Save reference to memory handler
        localPlayer = new Entity(); // Initialize empty local player entity
        entities = new List<Entity>(); // Initialize empty entity list
        cachedViewMatrix = new float[16]; // Allocate space for view matrix
    }
}