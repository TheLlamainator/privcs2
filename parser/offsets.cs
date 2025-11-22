using System; // Base system namespace
using System.Collections.Generic; // For Dictionary, List
using System.Net.Http; // For HttpClient
using System.Reflection; // For reflection to access class fields dynamically
using System.Text.RegularExpressions; // For Regex parsing
using System.Threading.Tasks; // For async/await tasks

namespace llm.cheat.Data
{
    /// <summary>
    /// Fetches, parses, and applies game offsets dynamically.
    /// </summary>
    internal static class DynamicOffsetFetcher
    {
        // ----------------
        // Static fields
        // ----------------

        // Dictionary to temporarily hold offsets fetched from remote files
        private static readonly Dictionary<string, int> offsets = new Dictionary<string, int>();

        // HttpClient instance for downloading remote files
        private static readonly HttpClient httpClient = new HttpClient();

        // URL constants pointing to remote files containing offsets
        private const string OffsetsUrl = "https://raw.githubusercontent.com/a2x/cs2-dumper/main/output/offsets.cs"; // offsets.cs file
        private const string ClientDllUrl = "https://raw.githubusercontent.com/a2x/cs2-dumper/main/output/client_dll.cs"; // client_dll.cs file
        private const string ButtonsUrl = "https://raw.githubusercontent.com/a2x/cs2-dumper/main/output/buttons.cs"; // buttons.cs file

        // Dictionary mapping internal field names to possible names in the downloaded files
        private static readonly Dictionary<string, List<string>> _fieldNameMapping = new Dictionary<string, List<string>>
        {
            { "dwViewMatrix", new List<string> { "dwViewMatrix" } }, // View matrix
            { "dwEntityList", new List<string> { "dwEntityList" } }, // Entity list pointer
            { "dwLocalPlayerPawn", new List<string> { "dwLocalPlayerPawn" } }, // Local player pawn
            { "dwViewAngles", new List<string> { "dwViewAngles" } }, // Player view angles
            { "m_iHealth", new List<string> { "m_iHealth" } }, // Player health
            { "m_vecViewOffset", new List<string> { "m_vecViewOffset", "m_vViewOffset" } }, // View offset
            { "m_vOldOrigin", new List<string> { "m_vOldOrigin" } }, // Old origin
            { "m_iTeamNum", new List<string> { "m_iTeamNum" } }, // Team number
            { "m_hPlayerPawn", new List<string> { "m_hPlayerPawn" } }, // Player pawn handle
            { "m_modelState", new List<string> { "m_modelState" } }, // Model state
            { "m_pGameSceneNode", new List<string> { "m_pGameSceneNode" } }, // Game scene node pointer
        };

        // ----------------
        // Public async method to fetch and apply offsets
        // ----------------

        public static async Task FetchAndApplyOffsets()
        {
            try
            {
                offsets.Clear(); // Clear previous offsets before fetching new ones
                await DownloadAndParse(OffsetsUrl, ParseOffsetsFile); // Fetch and parse offsets.cs
                await DownloadAndParse(ClientDllUrl, ParseClientDllFile); // Fetch and parse client_dll.cs
                await DownloadAndParse(ButtonsUrl, ParseButtonsFile); // Fetch and parse buttons.cs
                ApplyOffsetsToClass(); // Apply fetched offsets to the Offsets class
            }
            catch (Exception ex) // Catch any exception during fetch/apply
            {
                // Log error (currently empty)
            }
        }

        // ----------------
        // Helper: download and parse file
        // ----------------

        private static async Task DownloadAndParse(string url, Action<string> parseMethod)
        {
            try
            {
                var response = await httpClient.GetStringAsync(url); // Download content as string
                parseMethod(response); // Parse the content using provided method
            }
            catch (Exception ex) // Catch network or parsing errors
            {
                // Log error (currently empty)
            }
        }

        // ----------------
        // Parse offsets.cs
        // ----------------

        private static void ParseOffsetsFile(string content)
        {
            // Regex to find public static or const nint fields and their hex values
            var matches = Regex.Matches(content, @"public (?:const|static) nint (\w+) = (0x[0-9A-Fa-f]+);");

            foreach (Match match in matches) // Loop through all regex matches
            {
                string name = match.Groups[1].Value; // Extract field name
                int value = Convert.ToInt32(match.Groups[2].Value, 16); // Convert hex string to int
                offsets[name] = value; // Store in offsets dictionary
            }
        }

        // ----------------
        // Parse client_dll.cs
        // ----------------

        private static void ParseClientDllFile(string content)
        {
            // Regex identical to offsets parsing
            var matches = Regex.Matches(content, @"public (?:const|static) nint (\w+) = (0x[0-9A-Fa-f]+);");

            foreach (Match match in matches) // Loop through matches
            {
                string name = match.Groups[1].Value; // Field name
                int value = Convert.ToInt32(match.Groups[2].Value, 16); // Convert hex string
                offsets[name] = value; // Store value
            }
        }

        // ----------------
        // Parse buttons.cs
        // ----------------

        private static void ParseButtonsFile(string content)
        {
            // Regex for button names (can include '+')
            var matches = Regex.Matches(content, @"public const nint ([\w\+]+) = (0x[0-9A-Fa-f]+);");

            foreach (Match match in matches) // Loop through matches
            {
                string name = match.Groups[1].Value; // Field name
                int value = Convert.ToInt32(match.Groups[2].Value, 16); // Convert to int
                offsets[name] = value; // Save to dictionary
            }
        }

        // ----------------
        // Apply parsed offsets to Offsets class
        // ----------------

        private static void ApplyOffsetsToClass()
        {
            Type offsetsType = typeof(llm.cheat.Data.Offsets); // Get type info for Offsets class
            FieldInfo[] fields = offsetsType.GetFields(BindingFlags.Public | BindingFlags.Static); // Get all public static fields
            int updatedCount = 0; // Counter for how many offsets were applied

            foreach (FieldInfo field in fields) // Loop through all fields
            {
                string fieldName = field.Name; // Get the field's name

                if (_fieldNameMapping.TryGetValue(fieldName, out List<string> possibleNames)) // Check if mapping exists
                {
                    bool found = false; // Track if offset was found
                    foreach (string dumperName in possibleNames) // Loop through possible names
                    {
                        if (offsets.TryGetValue(dumperName, out int value)) // Check if offset exists
                        {
                            int currentValue = (int)field.GetValue(null); // Get current value
                            field.SetValue(null, value); // Set new value
                            updatedCount++; // Increment updated counter
                            found = true; // Mark as found
                            break; // Stop looping once applied
                        }
                    }
                }
            }
        }
    }
}