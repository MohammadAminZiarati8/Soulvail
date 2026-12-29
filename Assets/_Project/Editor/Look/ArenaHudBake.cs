using System.IO;
using System.Linq;
using Soulvail.Game.Authoring;
using UnityEditor;
using UnityEngine;

namespace Soulvail.Editor.Look;

/// <summary>Build the run-only sheet without changing the project's sprite packer or Campaign bindings.</summary>
public static class ArenaHudBake
{
    private const string Art = "Assets/_Project/Art/UI/";
    private const string Sheet = Art + "ArenaHud.png";
    private const string Map = "Assets/_Project/Data/ArenaHudAtlas.asset";

    [MenuItem("Soulvail/Art/Rebuild Arena HUD atlas")]
    public static void Bake()
    {
        var sources = Directory.GetFiles(Art + "Hud", "*.png")
            .Concat(Directory.GetFiles(Art + "Icons", "*.png"))
            .Concat(Directory.GetFiles(Art + "SoulBond", "Icon_*.png"))
            .Concat(Directory.GetFiles(Art + "Tree", "TreeBadge_*.png"))
            .Concat(Directory.GetFiles(Art + "Tree", "TreeTile_*.png"))
            .Append(Art + "Tree/TreeBlock_Panel.png")
            .Append(Art + "Popup/Popup_Panel.png")
            .Append(Art + "Popup/Popup_TitleRibbon.png")
            .Append(Art + "Popup/Card_Stone.png")
            .Append(Art + "Popup/Button_Close.png")
            .Append(Art + "Popup/Button_Green.png")
            .Append(Art + "Popup/Button_Grey.png")
            .OrderBy(p => p, System.StringComparer.Ordinal)
            .Select(p => AssetDatabase.LoadAssetAtPath<Sprite>(p.Replace('\\', '/')))
            .Concat(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/UI/Hud.prefab")
                .GetComponentsInChildren<UnityEngine.UI.Image>(true).Select(i => i.sprite)
                .Where(s => s && AssetDatabase.GetAssetPath(s) == "Resources/unity_builtin_extra"))
            .Where(s => s).Distinct().ToArray();
        // Include a solid white patch for the tree's Image fills and rank pips.
        var white = new Texture2D(32, 32, TextureFormat.RGBA32, false);
        white.SetPixels(Enumerable.Repeat(Color.white, 32 * 32).ToArray());
        white.Apply();
        var textures = sources.Select(Read).Append(white).ToArray();
        var page = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        Rect[] rects = page.PackTextures(textures, 8, 2048);
        File.WriteAllBytes(Sheet, page.EncodeToPNG());
        foreach (var texture in textures)
            Object.DestroyImmediate(texture);
        Object.DestroyImmediate(page);
        AssetDatabase.ImportAsset(Sheet);
        var importer = (TextureImporter)AssetImporter.GetAtPath(Sheet);
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.SaveAndReimport();

        var atlas = AssetDatabase.LoadAssetAtPath<ArenaHudAtlas>(Map);
        if (!atlas)
        {
            atlas = ScriptableObject.CreateInstance<ArenaHudAtlas>();
            AssetDatabase.CreateAsset(atlas, Map);
        }
        foreach (var old in AssetDatabase.LoadAllAssetsAtPath(Map).OfType<Sprite>())
            Object.DestroyImmediate(old, true);

        var sheet = AssetDatabase.LoadAssetAtPath<Texture2D>(Sheet);
        var data = new SerializedObject(atlas);
        var original = data.FindProperty("_sources");
        var packed = data.FindProperty("_packed");
        original.arraySize = packed.arraySize = sources.Length;
        var pixels = new Vector2(sheet.width, sheet.height);
        Rect patch = rects[sources.Length];
        var center = patch.center * pixels;
        var solid = Sprite.Create(sheet, new Rect(center - Vector2.one * 2, Vector2.one * 4),
            Vector2.one * 0.5f, 100, 0, SpriteMeshType.FullRect);
        solid.name = "Solid";
        AssetDatabase.AddObjectToAsset(solid, atlas);
        data.FindProperty("_solid").objectReferenceValue = solid;
        for (int i = 0; i < sources.Length; i++)
        {
            Sprite source = sources[i];
            var rect = new Rect(rects[i].position * pixels, rects[i].size * pixels);
            float scale = rect.width / source.rect.width;
            Sprite sprite = Sprite.Create(sheet, rect, source.pivot / source.rect.size,
                source.pixelsPerUnit * scale, 0, SpriteMeshType.FullRect, source.border * scale);
            sprite.name = source.name;
            AssetDatabase.AddObjectToAsset(sprite, atlas);
            original.GetArrayElementAtIndex(i).objectReferenceValue = source;
            packed.GetArrayElementAtIndex(i).objectReferenceValue = sprite;
        }
        data.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
    }

    private static Texture2D Read(Sprite source)
    {
        var image = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        string path = AssetDatabase.GetAssetPath(source);
        if (File.Exists(path))
            image.LoadImage(File.ReadAllBytes(path));
        else
        {
            var previous = RenderTexture.active;
            var rt = RenderTexture.GetTemporary(source.texture.width, source.texture.height);
            try
            {
                Graphics.Blit(source.texture, rt);
                RenderTexture.active = rt;
                Rect region = source.textureRect;
                image.Reinitialize((int)region.width, (int)region.height);
                image.ReadPixels(region, 0, 0);
                if (source.texture.format == TextureFormat.Alpha8)
                {
                    Color32[] mask = image.GetPixels32();
                    for (int i = 0; i < mask.Length; i++)
                        mask[i] = new Color32(255, 255, 255, mask[i].a);
                    image.SetPixels32(mask);
                }
                image.Apply();
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(rt);
            }
        }
        return image;
    }
}
