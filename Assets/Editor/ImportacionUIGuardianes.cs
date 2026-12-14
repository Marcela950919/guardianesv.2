using UnityEditor;
using UnityEngine;

/// <summary>
/// Las piezas de vidrio de Assets/Resources/UI se importan como Sprite con sus bordes de 9 partes
/// (así las esquinas redondeadas no se estiran) y sin compresión (para que los degradados se vean suaves).
/// </summary>
public class ImportacionUIGuardianes : AssetPostprocessor
{
    const string Carpeta = "Assets/Resources/UI/";

    static int Borde(string nombre)
    {
        switch (nombre)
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
        if (!assetPath.StartsWith(Carpeta)) return;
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
        int b = Borde(System.IO.Path.GetFileNameWithoutExtension(assetPath));
        ti.spriteBorder = new Vector4(b, b, b, b);
    }
}
