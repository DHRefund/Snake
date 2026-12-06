using NUnit.Framework;
using SnakeApple.Presentation.Cosmetics;
using SnakeApple.Presentation.Snake;
using UnityEditor;

namespace SnakeApple.Tests.EditMode.Blocks
{
    public sealed class ThemeCatalogTests
    {
        private const string CatalogPath = "Assets/Game/Resources/Themes/ThemeCatalog.asset";

        [Test]
        public void EveryBlockTheme_LoadsAConfiguredSkin_AndHasAPreview()
        {
            var catalog = ThemeCatalog.Load();
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.BlockCount, Is.GreaterThan(0));
            for (var index = 0; index < catalog.BlockCount; index++)
            {
                var theme = catalog.FindBlock(index);
                var skin = theme.LoadSkin();
                Assert.That(skin, Is.Not.Null, $"{theme.id}: no skin at '{theme.skinResource}'.");
                Assert.That(skin.IsConfigured, Is.True, $"{theme.id}: skin is missing masks.");
                Assert.That(theme.preview, Is.Not.Null, $"{theme.id}: no shop preview.");
            }
        }

        [Test]
        public void Catalog_DoesNotPullBlockTilesIntoMemory()
        {
            foreach (var dependency in AssetDatabase.GetDependencies(CatalogPath, true))
            {
                Assert.That(dependency, Does.Not.Contain("/Runtime/block_"),
                    "The catalog must reference thumbnails only; skins are loaded one at a time.");
            }
        }

        [Test]
        public void EveryBackdrop_LoadsItsPainting_AndHasAPreviewAndMusic()
        {
            var catalog = ThemeCatalog.Load();
            Assert.That(catalog.BackgroundCount, Is.GreaterThan(0));
            for (var index = 0; index < catalog.BackgroundCount; index++)
            {
                var backdrop = catalog.FindBackground(index);
                Assert.That(backdrop.LoadArt(), Is.Not.Null, $"{backdrop.id}: no painting at '{backdrop.artResource}'.");
                Assert.That(backdrop.preview, Is.Not.Null, $"{backdrop.id}: no shop preview.");
                Assert.That(backdrop.music, Is.Not.Null, $"{backdrop.id}: no music.");
            }
        }

        [Test]
        public void Catalog_DoesNotPullFullSizeBackdropsIntoMemory()
        {
            foreach (var dependency in AssetDatabase.GetDependencies(CatalogPath, true))
            {
                if (!dependency.Contains("/UI/Backgrounds/")) continue;
                Assert.That(dependency, Does.Contain("/Previews/"));
            }
        }

        [Test]
        public void EverySnakeSkin_LoadsOnDemand_AndTheCatalogHoldsPreviewsOnly()
        {
            var catalog = SnakeSkinCatalog.Load();
            for (var index = 0; index < catalog.Count; index++)
            {
                Assert.That(catalog.SkinAt(index), Is.Not.Null, $"{catalog[index].id}: skin does not load.");
                Assert.That(catalog[index].preview, Is.Not.Null, $"{catalog[index].id}: no shop preview.");
            }

            foreach (var dependency in AssetDatabase.GetDependencies("Assets/Game/Resources/SnakeSkins/SnakeSkinCatalog.asset", true))
            {
                Assert.That(dependency, Does.Not.Contain("/body_"), "The snake catalog must not reference skin sprites.");
            }
        }

        [Test]
        public void GameplayScene_DoesNotReferenceABlockSkin()
        {
            foreach (var dependency in AssetDatabase.GetDependencies("Assets/Game/Scenes/Gameplay.unity", true))
            {
                Assert.That(dependency, Does.Not.Contain("/Runtime/block_"));
            }
        }
    }
}
