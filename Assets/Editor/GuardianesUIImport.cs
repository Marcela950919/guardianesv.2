using UnityEditor;
using UnityEngine;

/// <summary>
/// The glass pieces in Assets/Resources/UI are imported as Sprites with 9-slice borders
/// (so the rounded corners do not stretch) and without compression (so gradients look smooth).
/// </summary>
public class GuardianesUIImport : AssetPostprocessor
{
    const string Folder = "Assets/Resources/UI/";

    static int Border(string fileName)
    {
        switch (fileName)
        {
            case "panel_vidrio": return 44;
            case "boton_principal":
            case "boton_secundario":
            case "boton_fucsia": return 26;
            case "barra_fondo":
            case "barra_relleno": return 16;
            default: return 0;
        }
    }

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Folder)) return;
        var ti = (TextureImporter)assetImporter;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.alphaIsTransparency = true;
        ti.mipmapEnabled = false;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.filterMode = FilterMode.Bilinear;
        ti.npotScale = TextureImporterNPOTScale.None;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.spritePixelsPerUnit = 100;
        int b = Border(System.IO.Path.GetFileNameWithoutExtension(assetPath));
        ti.spriteBorder = new Vector4(b, b, b, b);
    }
}
