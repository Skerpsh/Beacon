using System;
using System.IO;
using UnityEditor;

namespace Beacon.EditorTools
{
    /// <summary>
    /// Imports edits made to project files outside Unity. The editor normally looks for changes when its
    /// window regains focus, which does not fire reliably under Wayland (XWayland).
    /// </summary>
    [InitializeOnLoad]
    static class ExternalEditWatcher
    {
        const string Folder = "Assets/_Project";
        const string SeenKey = "Beacon.ExternalEditWatcher.Seen";
        static double nextCheck;

        static ExternalEditWatcher() => EditorApplication.update += Poll;

        static void Poll()
        {
            if (EditorApplication.timeSinceStartup < nextCheck) return;
            nextCheck = EditorApplication.timeSinceStartup + 1.0;
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;

            // Kept in SessionState so edits landing during a compile are still seen after the domain reload.
            string latest = LatestWrite().Ticks.ToString();
            string seen = SessionState.GetString(SeenKey, null);
            SessionState.SetString(SeenKey, latest);
            if (seen != null && seen != latest) AssetDatabase.Refresh();
        }

        static DateTime LatestWrite()
        {
            var root = new DirectoryInfo(Folder);
            var latest = root.LastWriteTimeUtc;
            foreach (var entry in root.EnumerateFileSystemInfos("*", SearchOption.AllDirectories))
                if (entry.LastWriteTimeUtc > latest) latest = entry.LastWriteTimeUtc;
            return latest;
        }
    }
}
