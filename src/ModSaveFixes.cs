using System;
using System.IO;
using HarmonyLib;
using ModSave = crecheng.DSPModSave.DSPModSavePlugin;

namespace ModsPatch
{
    // DSP Mod Save 1.2.2 (Thunderstore).
    // OnSave opened <save>.moddsv with FileMode.Create and wrote into it: an exception while the mods export (for example
    // when memory runs out) left the file cut short, and every mod's data for that save (GenesisBook, TCFV, Astral ...)
    // was gone, the previous good file included. It is now written to <save>.moddsv.tmp and swapped in only when complete.
    public static class ModSaveFixes
    {
        public const string Target = "crecheng.DSPModSave";

        public static bool AlreadyFixed() => false;  // no release with this fix exists

        [HarmonyPrefix, HarmonyPatch(typeof(ModSave), nameof(ModSave.OnSave))]
        static bool SaveSafely(string saveName)
        {
            // No game or no mod data: the original only logs or returns.
            if (DSPGame.Game == null || ModSave.allModData.Count == 0) return true;
            string path = GameConfig.gameSaveFolder + CommonUtils.ValidFileName(saveName) + ".moddsv";
            WriteThenSwap(path, stream => ModSave.SaveData(stream), e => ModSave.logger.LogError("Mod save data not written, the previous file is kept: " + e));
            return false;
        }

        // Returns true when the new file is in place; on failure the old file is untouched and the temporary file removed.
        public static bool WriteThenSwap(string path, Action<FileStream> write, Action<Exception> onError)
        {
            string tmp = path + ".tmp";
            try
            {
                // DSPModSave's SaveData closes the stream itself (its BinaryWriter is disposed), so nothing may touch the
                // stream after write; closing has already handed every byte to the file.
                using (var stream = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
                    write(stream);
                if (File.Exists(path)) File.Replace(tmp, path, null);
                else File.Move(tmp, path);
                return true;
            }
            catch (Exception e)
            {
                try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
                onError(e);
                return false;
            }
        }
    }
}
