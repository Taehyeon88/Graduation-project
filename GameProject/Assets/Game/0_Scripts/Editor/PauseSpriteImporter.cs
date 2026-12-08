using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

//UI/Pause 이미지를 임포트할 때 2x 규칙(PPU 200, 9-slice, 점선은 반복)을 적용
public class PauseSpriteImporter : AssetPostprocessor
{
    private const string Folder = "Assets/Game/4_Medias/UI/Pause/";

    //이미 2x로 만든 이미지의 9-slice (왼쪽, 아래, 오른쪽, 위) — Unity spriteBorder 순서 그대로
    private static readonly Dictionary<string, Vector4> Borders = new()
    {
        ["btn_primary_teal"] = new Vector4(30, 52, 30, 30),   //SystemPopup 버튼과 같은 규칙 (아래쪽이 그림자 포함)
        ["slider_track"] = new Vector4(23, 0, 23, 0),
        ["slider_fill"] = new Vector4(14, 0, 14, 0),
    };

    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Folder)) return;

        string name = Path.GetFileNameWithoutExtension(assetPath);
        TextureImporter importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 200f;
        importer.filterMode = FilterMode.Bilinear;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.wrapMode = name.EndsWith("_dashed_tile") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;

        TextureImporterSettings settings = new();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);

        importer.spriteBorder = Borders.TryGetValue(name, out Vector4 border) ? border : Vector4.zero;
    }
}
