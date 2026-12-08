using System;
using UnityEngine;

namespace OrbitSwitch
{
    /// <summary>
    /// 1 セット分の配色.
    /// </summary>
    [Serializable]
    public struct Palette
    {
        public Color Background;
        public Color Orbit;
        public Color Core;
        public Color Player;
        public Color Obstacle;
        public Color Gem;
        public Color Text;

        /// <summary>
        /// 配色データが無い場合に使う白黒の配色.
        /// </summary>
        public static Palette Fallback => new Palette( 0x000000, 0x444444, 0xFFFFFF, 0xFFFFFF, 0xFF0000, 0xFFFF00, 0xFFFFFF );

        /// <summary>
        /// 7 色分のカラーコード（0xRRGGBB）から配色を作成.
        /// </summary>
        /// <param name="background">背景</param>
        /// <param name="orbit">軌道</param>
        /// <param name="core">コア</param>
        /// <param name="player">プレイヤー</param>
        /// <param name="obstacle">障害物</param>
        /// <param name="gem">ジェム</param>
        /// <param name="text">テキスト</param>
        public Palette( int background, int orbit, int core, int player, int obstacle, int gem, int text )
        {
            Background = FromRgb( background );
            Orbit = FromRgb( orbit );
            Core = FromRgb( core );
            Player = FromRgb( player );
            Obstacle = FromRgb( obstacle );
            Gem = FromRgb( gem );
            Text = FromRgb( text );
        }

        /// <summary>
        /// 補間.
        /// </summary>
        /// <param name="a">補間元</param>
        /// <param name="b">補間先</param>
        /// <param name="t">補間率（0〜1）</param>
        /// <returns>補間した配色</returns>
        public static Palette Lerp( in Palette a, in Palette b, float t ) => new Palette
        {
            Background = Color.Lerp( a.Background, b.Background, t ),
            Orbit = Color.Lerp( a.Orbit, b.Orbit, t ),
            Core = Color.Lerp( a.Core, b.Core, t ),
            Player = Color.Lerp( a.Player, b.Player, t ),
            Obstacle = Color.Lerp( a.Obstacle, b.Obstacle, t ),
            Gem = Color.Lerp( a.Gem, b.Gem, t ),
            Text = Color.Lerp( a.Text, b.Text, t ),
        };

        /// <summary>
        /// 0xRRGGBB 形式の数値を Color へ変換.
        /// </summary>
        /// <param name="rgb">カラーコード</param>
        /// <returns>不透明の色</returns>
        private static Color FromRgb( int rgb ) => new Color32( ( byte )( rgb >> 16 ), ( byte )( rgb >> 8 ), ( byte )rgb, byte.MaxValue );
    }
}
