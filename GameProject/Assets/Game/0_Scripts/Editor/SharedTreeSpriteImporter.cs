using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

//Art/SharedTree 2x PNG를 임포트할 때 README 2장 규칙(PPU 200, 9-slice, 점선은 반복)을 적용
public class SharedTreeSpriteImporter : AssetPostprocessor
{
    private const string Folder = "Assets/Game/4_Medias/UI/SharedTree/";

    //README 표의 1x 9-slice (왼쪽, 위, 오른쪽, 아래) — 2x 이미지라 두 배로 넣는다
    private static readonly Dictionary<string, Vector4> Borders1x = new()
    {
        ["panel_info"] = new Vector4(21, 63, 21, 26),
        ["tag_info_header"] = new Vector4(16, 16, 16, 19),
        ["panel_legend"] = new Vector4(21, 21, 21, 26),
        ["tag_branch"] = new Vector4(20, 19, 20, 22),
        ["tag_dark"] = new Vector4(16, 16, 17, 17),
        ["pill_topbar_tree"] = new Vector4(29, 29, 30, 33),
        ["badge_count"] = new Vector4(16, 17, 16, 19),
        ["tag_free"] = new Vector4(15, 15, 14, 18),
        ["btn_take"] = new Vector4(23, 23, 23, 28),
        ["btn_reset"] = new Vector4(25, 25, 25, 30),
        ["line_taken"] = new Vector4(4, 0, 4, 0),
        ["line_available"] = new Vector4(3, 0, 3, 0),
        ["line_locked"] = new Vector4(3, 0, 3, 0),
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

        //README는 (왼쪽, 위, 오른쪽, 아래), Unity spriteBorder는 (왼쪽, 아래, 오른쪽, 위)
        importer.spriteBorder = Borders1x.TryGetValue(name, out Vector4 b) ? new Vector4(b.x, b.w, b.z, b.y) * 2f : Vector4.zero;
    }
}
