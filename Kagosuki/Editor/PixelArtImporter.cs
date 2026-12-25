using UnityEditor;
using UnityEngine;

namespace Kagosuki.EditorTools
{
    /// <summary>
    /// Assets/Kagosuki/Resources/Art/ に入れた画像を、自動でドット絵用の設定にする。
    /// （Sprite、Point フィルタ、圧縮なし、64px = 1マス）
    /// </summary>
    public class PixelArtImporter : AssetPostprocessor
    {
        const string ArtFolder = "Assets/Kagosuki/Resources/Art/";

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtFolder)) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            // 建物などは 64px = 1マス。背景は 400×224px が画面いっぱい（20×11.2マス）になるよう 20px = 1マス。
            // マップのタイル（32px）と飾り（木・橋など）は 32px = 1マス（マップのタイル1枚ぶん）
            bool mapArt = assetPath.Contains("/Tiles/") || assetPath.Contains("/Decor/");
            importer.spritePixelsPerUnit = assetPath.Contains("/Backgrounds/") ? 20 : mapArt ? 32 : 64;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            // タイルはゲーム開始時に1枚の大きな地面へ貼り合わせるので、ピクセルを読めるようにする
            importer.isReadable = assetPath.Contains("/Tiles/");
        }

        /// <summary>絵の設定がおかしいときに、Art フォルダをまとめて読み込み直す</summary>
        [MenuItem("Kagosuki/Reimport Art")]
        public static void ReimportArt()
        {
            AssetDatabase.ImportAsset(ArtFolder.TrimEnd('/'), ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
        }
    }
}
