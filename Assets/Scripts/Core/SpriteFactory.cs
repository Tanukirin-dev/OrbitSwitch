using System;
using UnityEngine;

namespace OrbitSwitch
{
    /// <summary>
    /// 画像アセットを使わず、実行時にスプライトを生成するクラス.
    /// </summary>
    public static class SpriteFactory
    {
        // テクスチャの解像度（ピクセル）. 画面上で大きく表示するものほど高くする
        private const int CircleResolution = 128;
        private const int SquareResolution = 64;
        private const int GlowResolution = 128;
        private const int RingResolution = 512;             // 軌道のリングは画面いっぱいに表示されるため高解像度

        private const float SquareCornerRadius = 0.25f;     // 角丸の半径（四角の半分の大きさに対する割合）

        private const string CircleName = "Circle";
        private const string SquareName = "Square";
        private const string GlowName = "Glow";
        private const string RingName = "Ring";

        private static readonly Vector2 CenterPivot = new Vector2( 0.5f, 0.5f );

        private static Sprite m_Circle;
        private static Sprite m_Square;
        private static Sprite m_Glow;

        /// <summary>
        /// 直径 1 ユニットの円.
        /// </summary>
        public static Sprite Circle => m_Circle ??= Create( CircleName, CircleResolution, ( d, _, px ) => Mathf.Clamp01( ( 1f - d ) / px ) );

        /// <summary>
        /// 1 ユニット四方の角丸四角形.
        /// </summary>
        public static Sprite Square => m_Square ??= Create( SquareName, SquareResolution, ( _, uv, px ) =>
        {
            // 角丸四角形の符号付き距離（内側が負）
            var q = new Vector2( Mathf.Abs( uv.x ), Mathf.Abs( uv.y ) ) - Vector2.one * ( 1f - SquareCornerRadius );
            float dist = Vector2.Max( q, Vector2.zero ).magnitude + Mathf.Min( Mathf.Max( q.x, q.y ), 0f ) - SquareCornerRadius;
            return Mathf.Clamp01( -dist / px );
        } );

        /// <summary>
        /// 中心から外へ柔らかく減衰する光.
        /// </summary>
        public static Sprite Glow => m_Glow ??= Create( GlowName, GlowResolution, ( d, _, _ ) =>
        {
            float t = Mathf.Clamp01( 1f - d );
            return t * t;
        } );

        /// <summary>
        /// リング。thickness は半径に対する太さの比率（0〜1）.
        /// </summary>
        public static Sprite Ring( float thickness ) => Create( RingName, RingResolution, ( d, _, px ) =>
            Mathf.Clamp01( ( 1f - d ) / px ) * Mathf.Clamp01( ( d - ( 1f - thickness ) ) / px ) );

        /// <summary>
        /// (中心からの距離 0..1, 正規化座標 -1..1, 1px あたりの正規化距離) → alpha.
        /// </summary>
        /// <param name="name"></param>
        /// <param name="size"></param>
        /// <param name="alpha"></param>
        /// <returns></returns>
        private static Sprite Create( string name, int size, Func<float, Vector2, float, float> alpha )
        {
            var tex = new Texture2D( size, size, TextureFormat.RGBA32, false )
            {
                name = name,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };

            var pixels = new Color32[ size * size ];
            float px = 2f / size;
            for ( int y = 0; y < size; y++ )
            {
                for ( int x = 0; x < size; x++ )
                {
                    var uv = new Vector2( ( x + 0.5f ) / size * 2f - 1f, ( y + 0.5f ) / size * 2f - 1f );
                    byte a = ( byte )( Mathf.Clamp01( alpha( uv.magnitude, uv, px ) ) * byte.MaxValue );
                    // 色は白で作り、実際の色は SpriteRenderer.color で付ける
                    pixels[ y * size + x ] = new Color32( byte.MaxValue, byte.MaxValue, byte.MaxValue, a );
                }
            }

            tex.SetPixels32( pixels );
            tex.Apply( false, true );
            var sprite = Sprite.Create( tex, new Rect( 0, 0, size, size ), CenterPivot, size );
            sprite.name = name;
            return sprite;
        }
    }
}
