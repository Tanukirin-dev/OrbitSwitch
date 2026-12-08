using UnityEngine;

namespace OrbitSwitch
{
    public enum ItemKind
    {
        Obstacle,
        Gem,
    }

    /// <summary>
    /// 軌道上に置かれる障害物・ジェム. ObjectPool で使い回す.
    /// </summary>
    public sealed class OrbitItem : MonoBehaviour
    {
        /// <summary>見た目のサイズに対する当たり判定半径の比率（45 度回した四角の内接円より少し大きめ）.</summary>
        public const float HitRadiusRatio = 0.42f;

        private const float AppearSeconds = 0.25f;          // 出現時に拡大しきるまでの時間
        private const float CollectSeconds = 0.2f;          // 取得時に消えるまでの時間

        // 障害物の回転
        private const float ObstacleMinSpin = 120f;         // 回転速度の範囲（度/秒）. 向きはランダム
        private const float ObstacleMaxSpin = 220f;
        private const float ObstacleMaxStartAngle = 90f;    // 出現時の向きのばらつき（四角なので 90 度で一周）

        // ジェムの見た目
        private const float GemAngle = 45f;                 // 四角を 45 度回してひし形にする
        private const float GemPulseAmplitude = 0.08f;      // 脈打つ大きさ（割合）
        private const float GemPulseSpeed = 10f;            // 脈打つ速さ（ラジアン/秒）

        // EaseOutBack の係数（一般的な値. 少し行き過ぎてから戻る）
        private const float EaseOutBackOvershoot = 1.70158f;

        private SpriteRenderer m_Renderer;
        private float m_Age;
        private float m_CollectTimer;
        private float m_Spin;
        private float m_Size;
        private Color m_Color;

        public ItemKind Kind { get; private set; }
        public float Angle { get; private set; }
        public bool Outer { get; private set; }
        /// <summary>取得・回避・見逃しのいずれかで判定済みか.</summary>
        public bool Resolved { get; set; }
        public bool Collecting { get; private set; }
        public Vector2 Position => transform.localPosition;
        /// <summary>当たり判定の半径.</summary>
        public float HitRadius => m_Size * HitRadiusRatio;

        /// <summary>
        /// 初期化. プールで生成されたときに 1 回だけ呼ぶ.
        /// </summary>
        public void Init()
        {
            m_Renderer = gameObject.AddComponent<SpriteRenderer>();
            m_Renderer.sprite = SpriteFactory.Square;
            m_Renderer.sortingOrder = SortingOrders.Item;
        }

        /// <summary>
        /// 出現. プールから取り出すたびに呼ぶ.
        /// </summary>
        /// <param name="kind">種類</param>
        /// <param name="angle">角度（度）</param>
        /// <param name="outer">外側の軌道か</param>
        /// <param name="radius">軌道の半径</param>
        /// <param name="size">見た目の大きさ</param>
        public void Spawn( ItemKind kind, float angle, bool outer, float radius, float size )
        {
            Kind = kind;
            Angle = angle;
            Outer = outer;
            Resolved = false;
            Collecting = false;
            m_Age = 0f;
            m_CollectTimer = 0f;

            bool obstacle = kind == ItemKind.Obstacle;
            m_Size = size;
            float spinDirection = Random.value < 0.5f ? -1f : 1f;
            m_Spin = obstacle ? Random.Range( ObstacleMinSpin, ObstacleMaxSpin ) * spinDirection : 0f;

            transform.localPosition = GameManager.Polar( angle, radius );
            transform.localRotation = Quaternion.Euler( 0f, 0f, obstacle ? Random.Range( 0f, ObstacleMaxStartAngle ) : GemAngle );
            transform.localScale = Vector3.zero;
        }

        /// <summary>
        /// 取得された. 消える演出を始める.
        /// </summary>
        public void Collect()
        {
            Resolved = true;
            Collecting = true;
            m_CollectTimer = 0f;
        }

        /// <summary>
        /// 色のセット. 消える演出中は透明度を演出側で制御するため、元の色だけ覚えておく.
        /// </summary>
        /// <param name="color">色</param>
        public void SetColor( Color color )
        {
            m_Color = color;
            if ( !Collecting ) m_Renderer.color = color;
        }

        /// <summary>
        /// 演出を進める.
        /// </summary>
        /// <param name="dt">経過時間</param>
        /// <returns>役目を終えたら false</returns>
        public bool Tick( float dt )
        {
            if ( Collecting )
            {
                m_CollectTimer += dt;
                float t = m_CollectTimer / CollectSeconds;
                transform.localScale = Vector3.one * ( m_Size * ( 1f + t ) );
                var c = m_Color;
                c.a = 1f - t;
                m_Renderer.color = c;
                return t < 1f;
            }

            m_Age += dt;
            transform.Rotate( 0f, 0f, m_Spin * dt );
            float appear = EaseOutBack( Mathf.Clamp01( m_Age / AppearSeconds ) );
            float pulse = Kind == ItemKind.Gem ? 1f + GemPulseAmplitude * Mathf.Sin( m_Age * GemPulseSpeed ) : 1f;
            transform.localScale = Vector3.one * ( m_Size * appear * pulse );
            return true;
        }

        /// <summary>
        /// 少し行き過ぎてから戻るイージング.
        /// </summary>
        /// <param name="t">0〜1</param>
        /// <returns>0〜1（途中で 1 を少し超える）</returns>
        private static float EaseOutBack( float t )
        {
            const float c1 = EaseOutBackOvershoot;
            const float c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow( t - 1f, 3f ) + c1 * Mathf.Pow( t - 1f, 2f );
        }
    }
}
