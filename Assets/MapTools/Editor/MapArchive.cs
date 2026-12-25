using System;
using System.IO;
using System.Linq;
using System.Xml;
using Unity.SharpZipLib.Zip;
using UnityEditor;
using UnityEngine;

internal static class MapArchive
{
    internal static void Validate(MapConfiguration map)
    {
        var required = new[] { map.MapTitleEn, map.MapTitleRu, map.DescriptionEn, map.DescriptionRu,
            map.Author, map.MapVersion, map.MinimalGameVersion };
        if (required.Any(string.IsNullOrWhiteSpace))
            throw new InvalidOperationException("Fill in both titles, both descriptions, author and version fields.");
        if (map.MapTitleEn.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
            map.MapTitleEn.Contains("/") || map.MapTitleEn.Contains("\\"))
            throw new InvalidOperationException("The English title must be valid in an archive filename.");
    }

    internal static string Write(MapConfiguration map, BuildTarget target, string bundleFolder, string outputFolder)
    {
        var screenshot = map.ScreenshotPath;
        if (!string.IsNullOrEmpty(screenshot) && !File.Exists(screenshot))
        {
            Debug.LogWarning($"Preview file was not found: {screenshot}. Building without a preview.");
            screenshot = null;
        }
        string previewEntry = string.IsNullOrEmpty(screenshot) ? "" : "Screenshot" + Path.GetExtension(screenshot);
        string xmlPath = Path.Combine(bundleFolder, "map.xml");
        WriteMetadata(map, target, xmlPath, previewEntry);

        Directory.CreateDirectory(outputFolder);
        string platform = target == BuildTarget.iOS ? "iOS" : "Android";
        string path = Path.GetFullPath(Path.Combine(outputFolder, $"{platform}_Map({map.MapTitleEn.Replace(" ", "")}).zip"));
        string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var zip = new ZipOutputStream(File.Create(temporary)))
            {
                AddEntry(zip, xmlPath, "map.xml", CompressionMethod.Deflated);
                // Unity already compressed these bundles with LZMA.
                AddEntry(zip, Path.Combine(bundleFolder, "resource"), "Resource", CompressionMethod.Stored);
                AddEntry(zip, Path.Combine(bundleFolder, "scene"), "Scene", CompressionMethod.Stored);
                if (previewEntry.Length > 0)
                    AddEntry(zip, screenshot, previewEntry, CompressionMethod.Deflated);
            }
            if (File.Exists(path))
                File.Replace(temporary, path, null);
            else
                File.Move(temporary, path);
            return path;
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    private static void AddEntry(ZipOutputStream zip, string path, string name, CompressionMethod method)
    {
        using (var input = File.OpenRead(path))
        {
            var entry = new ZipEntry(name) { Size = input.Length, CompressionMethod = method, DateTime = DateTime.Now };
            zip.PutNextEntry(entry);
            input.CopyTo(zip);
            zip.CloseEntry();
        }
    }

    private static void WriteMetadata(MapConfiguration map, BuildTarget target, string path, string preview)
    {
        var template = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/MapTools/Editor/Resources/map.xml");
        if (template == null)
            throw new FileNotFoundException("MapTools map.xml template is missing.");
        var xml = new XmlDocument();
        xml.LoadXml(template.text.TrimStart('\uFEFF'));
        void Set(string name, string value)
        {
            var node = xml.DocumentElement?[name];
            if (node == null)
                throw new InvalidDataException($"Missing {name} in MapTools map.xml.");
            if (string.IsNullOrEmpty(value))
                node.IsEmpty = true;
            else
                node.InnerText = value;
        }
        Set("NameMapRu", map.MapTitleRu);
        Set("NameMapEn", map.MapTitleEn);
        Set("DescriptionRu", map.DescriptionRu);
        Set("DescriptionEn", map.DescriptionEn);
        Set("Author", map.Author);
        Set("FileScreenshotName", preview);
        Set("MapForPowerfulPhone", map.IsForPowerfulPhone ? "1" : "0");
        Set("MinimalVersionGame", map.MinimalGameVersion);
        Set("MapVersion", map.MapVersion);
        Set("IsSupportIos", target == BuildTarget.iOS ? "1" : "0");
        xml.Save(path);
    }
}
