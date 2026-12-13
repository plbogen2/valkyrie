using System.Collections.Generic;
using System.Text;
using System.IO;

class ObbExtract
{
    public static string GetAssets(string obb)
    {
        string extractRoot = Path.Combine(Path.GetTempPath(), "Valkyrie", "Obb");
        string basePath = Path.GetFullPath(extractRoot);
        if (!basePath.EndsWith(Path.DirectorySeparatorChar.ToString()))
            basePath += Path.DirectorySeparatorChar;

        using (ZipFile zip = ZipFile.Read(obb))
        {
            foreach (ZipEntry entry in zip.Entries)
            {
                if (string.IsNullOrEmpty(entry.FileName) || Path.IsPathRooted(entry.FileName))
                    continue;
                string destPath = Path.GetFullPath(Path.Combine(basePath, entry.FileName));
                if (!destPath.StartsWith(basePath, System.StringComparison.OrdinalIgnoreCase))
                    continue;
                entry.Extract(extractRoot, ExtractExistingFileAction.OverwriteSilently);
            }
        }

        Dictionary<string, int> splitFiles = new Dictionary<string, int>();
        foreach (string s in Directory.GetFiles(Path.GetTempPath() + "/Valkyrie/Obb", "*.split*", SearchOption.AllDirectories))
        {
            string key = Path.GetDirectoryName(s) + "/" + Path.GetFileNameWithoutExtension(s);

            int count = 0;
            int.TryParse(Path.GetExtension(s).Substring(6), out count);

            if (splitFiles.ContainsKey(key))
            {
                if (splitFiles[key] < count)
                {
                    splitFiles[key] = count;
                }
            }
            else
            {
                splitFiles.Add(key, count);
            }
        }

        foreach (KeyValuePair<string, int> kv in splitFiles)
        {
            List<byte> data = new List<byte>();
            for (int i = 0; i <= kv.Value; i++)
            {
                data.AddRange(File.ReadAllBytes(kv.Key + ".Split" + i));
                File.Delete(kv.Key + ".Split" + i);
            }
            File.WriteAllBytes(kv.Key, data.ToArray());
        }

        return Path.GetTempPath() + "/Valkyrie/Obb";
    }

    public static void CleanTemp()
    {
        Directory.Delete(Path.GetTempPath() + "/Valkyrie/Obb", true);
    }
}
