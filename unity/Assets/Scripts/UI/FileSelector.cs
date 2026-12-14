using UnityEngine;
using System;

namespace Assets.Scripts.UI
{
    public static class FileSelector
    {
        /// <summary>
        /// Opens a file picker to select a ZIP or OBB file.
        /// Handles platform differences between Android and Desktop.
        /// </summary>
        /// <param name="onFileSelected">Callback invoked with the selected file path.</param>
        public static void PickZipFile(Action<string> onFileSelected)
        {
            if (Application.platform == RuntimePlatform.Android)
            {
                NativeFilePicker.PickFile(delegate (string path)
                {
                    if (string.IsNullOrEmpty(path)) return;
                    onFileSelected?.Invoke(path);
                }, NativeFilePicker.ConvertExtensionToFileType("zip"));
            }
            else
            {
                PickDesktopFile("Select Import File (ZIP)", null, "ZIP Archives", "zip", onFileSelected, false);
            }
        }

        public static void PickDesktopFile(
            string title,
            string initialPath,
            string filterLabel,
            string extension,
            Action<string> onFileSelected,
            bool allowFolders = false)
        {
            if (!string.IsNullOrEmpty(extension))
            {
                string ext = extension.StartsWith(".") ? extension : "." + extension;
                SimpleFileBrowser.FileBrowser.SetFilters(true, new SimpleFileBrowser.FileBrowser.Filter(filterLabel, ext));
            }
            else
            {
                SimpleFileBrowser.FileBrowser.SetFilters(true);
            }

            SimpleFileBrowser.FileBrowser.PickMode mode = allowFolders
                ? SimpleFileBrowser.FileBrowser.PickMode.FilesAndFolders
                : SimpleFileBrowser.FileBrowser.PickMode.Files;

            SimpleFileBrowser.FileBrowser.ShowLoadDialog(
                (string[] paths) =>
                {
                    if (paths != null && paths.Length > 0 && !string.IsNullOrEmpty(paths[0]))
                    {
                        onFileSelected?.Invoke(paths[0]);
                    }
                },
                null,
                mode,
                false,
                string.IsNullOrEmpty(initialPath) ? null : initialPath,
                null,
                title,
                "Select");
        }
    }
}
