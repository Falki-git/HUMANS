using System.IO;
using System.Reflection;
using ReduxLib.Logging;
using UnityEngine;

namespace Kerbalkind
{
    /// <summary>
    /// Loads the mod's shipped image assets (nation flags, culture pictures, icon) from disk.
    /// Legacy H.U.M.A.N.S. pulled these through SpaceWarp 1.x's AssetManager/bundle by key; under
    /// Redux/SW2 (Addressables) we instead ship the PNGs verbatim via the mod's Copied/ folder and
    /// decode them from raw bytes, which keeps the mod self-contained and avoids the addressables
    /// build pipeline for loose images.
    /// </summary>
    public static class ModAssets
    {
        private static readonly ReduxLib.Logging.ILogger _logger = ReduxLib.ReduxLib.GetLogger($"kerbalkind|{nameof(ModAssets)}");

        /// <summary>Folder the mod assembly (and its Copied/ payload) lives in at runtime.</summary>
        public static string ModFolder => Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);

        /// <summary>
        /// Loads a Texture2D from a PNG/JPG file relative to the mod folder (e.g. "images/icon.png").
        /// Returns null (and logs) if the file is missing or can't be decoded.
        /// </summary>
        public static Texture2D LoadTexture(string relativePath)
        {
            var fullPath = Path.Combine(ModFolder, relativePath);

            if (!File.Exists(fullPath))
            {
                _logger.LogError($"Texture not found at \"{fullPath}\".");
                return null;
            }

            try
            {
                var bytes = File.ReadAllBytes(fullPath);
                var texture = new Texture2D(2, 2);
                if (!texture.LoadImage(bytes))
                {
                    _logger.LogError($"Failed to decode texture at \"{fullPath}\".");
                    return null;
                }
                return texture;
            }
            catch (System.Exception ex)
            {
                _logger.LogError($"Error loading texture at \"{fullPath}\".\n" + ex);
                return null;
            }
        }
    }
}
