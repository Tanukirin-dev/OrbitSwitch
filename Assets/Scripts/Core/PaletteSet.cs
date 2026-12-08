using UnityEngine;

namespace OrbitSwitch
{
    /// <summary>
    /// 配色の一覧データ. スコアの進行に合わせて先頭から順に切り替わる.
    /// </summary>
    [CreateAssetMenu( fileName = "PaletteSet", menuName = "Orbit Switch/Palette Set" )]
    public sealed class PaletteSet : ScriptableObject
    {
        public const string ResourcePath = "PaletteSet";
        private const string EmptyWarning = "[PaletteSet] 配色が 1 つもありません.";

        [Tooltip( "スコアが GameConfig.PaletteStepScore 増えるごとに次の配色へ切り替わる（最後まで行くと先頭に戻る）" )]
        [SerializeField] private Palette[] m_Palettes = CreateDefaultPalettes();

        /// <summary>
        /// 配色の数.
        /// </summary>
        public int Count => m_Palettes != null ? m_Palettes.Length : 0;

        /// <summary>
        /// 配色の取得. 範囲外の番号は先頭に戻って数える.
        /// </summary>
        /// <param name="index">配色の番号</param>
        /// <returns>配色. 1 つも無い場合は白黒の配色</returns>
        public Palette Get( int index )
        {
            if ( Count == 0 ) return Palette.Fallback;
            return m_Palettes[ ( index % Count + Count ) % Count ];
        }

        /// <summary>
        /// シーンに割り当てが無い場合は Resources から読み、それも無ければ既定値で作る.
        /// </summary>
        /// <returns>配色データ</returns>
        public static PaletteSet LoadDefault()
        {
            var paletteSet = Resources.Load<PaletteSet>( ResourcePath );
            return paletteSet != null ? paletteSet : CreateInstance<PaletteSet>();
        }

        private void OnValidate()
        {
            if ( Count == 0 ) Debug.LogWarning( EmptyWarning, this );
        }

        /// <summary>
        /// アセットを新規作成したときの初期値.
        /// </summary>
        /// <returns>既定の配色一覧</returns>
        private static Palette[] CreateDefaultPalettes() => new[]
        {
            new Palette( 0x1B1F3B, 0x3A4175, 0xF2F4FF, 0x5CE1E6, 0xFF4D6D, 0xFFD23F, 0xFFFFFF ),
            new Palette( 0x0F2E2B, 0x1F5C55, 0xF3FFF9, 0xFFE066, 0xFF6B6B, 0x9BF6FF, 0xFFFFFF ),
            new Palette( 0x2D1B3D, 0x5A3A78, 0xFFF4FB, 0xB8F2E6, 0xFF5D8F, 0xFFD166, 0xFFFFFF ),
            new Palette( 0xF4F1EA, 0xD8D2C4, 0x2B2D42, 0x2B2D42, 0xEF233C, 0x3A86FF, 0x2B2D42 ),
            new Palette( 0x101010, 0x2E2E2E, 0xFAFAFA, 0xFF9F1C, 0xE71D36, 0x2EC4B6, 0xFFFFFF ),
        };
    }
}
