using NUnit.Framework;
using UnityEngine;

namespace OrbitSwitch.Tests
{
    /// <summary>
    /// 配色データのテスト.
    /// </summary>
    public sealed class PaletteSetTests
    {
        [Test]
        public void ShippedPaletteSetIsNotEmpty()
        {
            var paletteSet = Resources.Load<PaletteSet>( PaletteSet.ResourcePath );
            Assert.IsNotNull( paletteSet, "Resources/PaletteSet.asset が見つからない" );
            Assert.Greater( paletteSet.Count, 0 );
        }

        [Test]
        public void IndexWrapsAroundToFirstPalette()
        {
            var paletteSet = ScriptableObject.CreateInstance<PaletteSet>();
            Assert.AreEqual( paletteSet.Get( 0 ).Background, paletteSet.Get( paletteSet.Count ).Background );
            Object.DestroyImmediate( paletteSet );
        }

        [Test]
        public void HexCodeIsConvertedToColor()
        {
            var palette = new Palette( 0xFF8000, 0, 0, 0, 0, 0, 0 );
            Assert.AreEqual( ( Color )new Color32( 255, 128, 0, 255 ), palette.Background );
        }
    }
}
