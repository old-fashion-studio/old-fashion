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
            // 画面の枠は、1ピクセルを画面の3倍の大きさで出す。角がつぶれないよう、のびない部分（border）も決める
            if (assetPath.Contains("/UI/"))
            {
                importer.spritePixelsPerUnit = 100f / 3f;
                int border = assetPath.EndsWith("frame_window.png") ? 16 : assetPath.Contains("/frame_") ? 5 : 0;
                importer.spriteBorder = Vector4.one * border;
                var s = new TextureImporterSettings();
                importer.ReadTextureSettings(s);
                s.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(s);
            }
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            // タイルはゲーム開始時に1枚の大きな地面へ貼り合わせるので、ピクセルを読めるようにする
            importer.isReadable = assetPath.Contains("/Tiles/");
        }

        /// <summary>BGMは圧縮して、ゲームの容量を小さくする</summary>
        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/Kagosuki/Resources/Audio/bgm_")) return;
            var importer = (AudioImporter)assetImporter;
            var s = importer.defaultSampleSettings;
            s.loadType = AudioClipLoadType.CompressedInMemory;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.6f;
            importer.defaultSampleSettings = s;
        }

        /// <summary>絵の設定がおかしいときに、Art フォルダをまとめて読み込み直す</summary>
        [MenuItem("Kagosuki/Reimport Art")]
        public static void ReimportArt()
        {
            AssetDatabase.ImportAsset(ArtFolder.TrimEnd('/'), ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
        }
    }
}
