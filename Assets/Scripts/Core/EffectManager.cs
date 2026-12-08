using System.Collections.Generic;
using UnityEngine;

namespace OrbitSwitch
{
    /// <summary>
    /// エフェクト管理クラス.
    /// </summary>
    public sealed class EffectManager : MonoBehaviour
    {
        /// <summary>
        /// パーティクルのクラス.
        /// </summary>
        private sealed class Particle
        {
            public SpriteRenderer Renderer;
            public Vector2 Velocity;
            public float Life;
            public float MaxLife;
            public float Size;
            public Color Color;
        }

        private const int InitialCapacity = 128;
        private const string ParticleName = "Particle";

        // 破片
        private const float BurstMinSpeedRatio = 0.35f;     // 指定速度に対する最小の割合（ばらつき）
        private const float BurstMinLife = 0.35f;           // 寿命（秒）の範囲
        private const float BurstMaxLife = 0.75f;
        private const float BurstMinSizeRatio = 0.5f;       // 指定サイズに対する最小の割合（ばらつき）
        private const float Drag = 3f;                      // 空気抵抗（1/秒）. 大きいほど早く減速する

        // 残像
        private const float GhostLife = 0.22f;

        private readonly List<Particle> m_Alive = new List<Particle>( InitialCapacity );
        private readonly Stack<Particle> m_Free = new Stack<Particle>( InitialCapacity );
        private Sprite m_Sprite;

        /// <summary>
        /// 初期化.
        /// </summary>
        /// <param name="sprite"></param>
        /// <param name="prewarm"></param>
        public void Init( Sprite sprite, int prewarm )
        {
            m_Sprite = sprite;
            for ( int i = 0; i < prewarm; i++ ) Release( CreateParticle() );
        }

        /// <summary>
        /// 中心から放射状に飛び散る処理.
        /// </summary>
        /// <param name="position"></param>
        /// <param name="color"></param>
        /// <param name="count"></param>
        /// <param name="speed"></param>
        /// <param name="size"></param>
        public void Burst( Vector2 position, Color color, int count, float speed, float size )
        {
            for ( int i = 0; i < count; i++ )
            {
                var p = Get();
                p.Velocity = Random.insideUnitCircle.normalized * ( speed * Random.Range( BurstMinSpeedRatio, 1f ) );
                p.MaxLife = p.Life = Random.Range( BurstMinLife, BurstMaxLife );
                p.Size = size * Random.Range( BurstMinSizeRatio, 1f );
                p.Color = color;
                p.Renderer.transform.localPosition = position;
            }
        }

        /// <summary>
        /// プレイヤーの軌道上に出す残像効果.
        /// </summary>
        /// <param name="position"></param>
        /// <param name="color"></param>
        /// <param name="size"></param>
        public void Ghost( Vector2 position, Color color, float size )
        {
            var p = Get();
            p.Velocity = Vector2.zero;
            p.MaxLife = p.Life = GhostLife;
            p.Size = size;
            p.Color = color;
            p.Renderer.transform.localPosition = position;
        }

        /// <summary>
        /// エフェクトのクリア.
        /// </summary>
        public void Clear()
        {
            for ( int i = m_Alive.Count - 1; i >= 0; i-- ) Release( m_Alive[ i ] );
            m_Alive.Clear();
        }

        /// <summary>
        /// 更新処理.
        /// </summary>
        private void Update()
        {
            float dt = Time.deltaTime;
            float drag = Mathf.Clamp01( 1f - Drag * dt );
            for ( int i = m_Alive.Count - 1; i >= 0; i-- )
            {
                var p = m_Alive[ i ];
                p.Life -= dt;
                if ( p.Life <= 0f )
                {
                    m_Alive.RemoveAt( i );
                    Release( p );
                    continue;
                }

                float t = p.Life / p.MaxLife;
                var tr = p.Renderer.transform;
                tr.localPosition += ( Vector3 )( p.Velocity * dt );
                tr.localScale = Vector3.one * ( p.Size * t );
                p.Velocity *= drag;
                var c = p.Color;
                c.a *= t;
                p.Renderer.color = c;
            }
        }

        /// <summary>
        /// パーティクルの取得.
        /// </summary>
        /// <returns></returns>
        private Particle Get()
        {
            var p = m_Free.Count > 0 ? m_Free.Pop() : CreateParticle();
            p.Renderer.gameObject.SetActive( true );
            m_Alive.Add( p );
            return p;
        }

        /// <summary>
        /// パーティクルの解放.
        /// </summary>
        /// <param name="p"></param>
        private void Release( Particle p )
        {
            p.Renderer.gameObject.SetActive( false );
            m_Free.Push( p );
        }

        /// <summary>
        /// パーティクルの作成.
        /// </summary>
        /// <returns></returns>
        private Particle CreateParticle()
        {
            var go = new GameObject( ParticleName );
            go.transform.SetParent( transform, false );
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = m_Sprite;
            sr.sortingOrder = SortingOrders.Effect;
            return new Particle { Renderer = sr };
        }
    }
}
