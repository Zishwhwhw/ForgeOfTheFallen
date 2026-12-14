using UnityEditor;
using UnityEngine;

namespace FotF.EditorTools.Art
{
    /// <summary>
    /// Настройки импорта из art bible §7 для всего, что лежит в Assets/_Project/Art.
    /// Применяются при каждом импорте, вручную их не меняют.
    /// </summary>
    public sealed class PixelArtImportPostprocessor : AssetPostprocessor
    {
        public const string ArtRoot = "Assets/_Project/Art/";
        public const int PixelsPerUnit = 32;

        /// <summary>Поднять при смене правил ниже — Unity переимпортирует арт.</summary>
        public override uint GetVersion() => 2;

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtRoot)) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            // одиночная картинка (не лента кадров *_side/_east/_south/_north): Single. Проект по умолчанию ставит Multiple с авто-нарезкой,
            // и после смены размера файла старый прямоугольник выходит за текстуру — спрайт пропадает. Только для новых файлов и Refuge,
            // чтобы не сменить fileID спрайтов, на которые уже ссылаются префабы.
            var file = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            bool strip = file.EndsWith("_side") || file.EndsWith("_east") || file.EndsWith("_south") || file.EndsWith("_north")
                         || assetPath.Contains("/Sprites/VFX/fx_");                                       // ленты эффектов режет ArtWiring.SliceFx
            if (!strip && (importer.importSettingsMissing || assetPath.Contains("/Sprites/Refuge/") || assetPath.Contains("/Sprites/Dungeon/")))
                importer.spriteImportMode = SpriteImportMode.Single;
            if (assetPath.Contains("/Sprites/Env/") || assetPath.EndsWith("_water.png") || file.StartsWith("dg_bars") || file.StartsWith("dg_carpet"))
            {   // плитки окружения рисуются SpriteRenderer в режиме Tiled — нужен прямоугольный меш
                var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect; importer.SetTextureSettings(settings);
            }
        }
    }
}
