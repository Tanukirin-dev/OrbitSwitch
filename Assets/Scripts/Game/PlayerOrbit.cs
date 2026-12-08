using UnityEngine;

namespace OrbitSwitch
{
    /// <summary>
    /// 中心の周りを反時計回りに回り続けるプレイヤー. タップで内側と外側の軌道を切り替える.
    /// </summary>
    public sealed class PlayerOrbit : MonoBehaviour
    {
        private const float StartAngle = -90f;              // 開始位置（真下）
        private const float StretchAmount = 0.4f;           // 切り替え直後に進行方向へ伸びる量（割合）
        private const float StretchRecoverSpeed = 6f;       // 伸びが元に戻る速さ（1/秒）

        private GameConfig m_Config;
        private SpriteRenderer m_Renderer;
        private float m_Radius;
        private float m_RadiusVelocity;
        private float m_Squash;

        /// <summary>現在の角度（度）.</summary>
        public float Angle { get; private set; }
        public bool OnOuter { get; private set; }
        public Vector2 Position => transform.localPosition;
        public float Radius => m_Config.PlayerDiameter * 0.5f;
        public bool Visible { set => m_Renderer.enabled = value; }
        public Color Color { set => m_Renderer.color = value; }

        /// <summary>
        /// 初期化.
        /// </summary>
        /// <param name="config">設定データ</param>
        public void Init( GameConfig config )
        {
            m_Config = config;
            m_Renderer = gameObject.AddComponent<SpriteRenderer>();
            m_Renderer.sprite = SpriteFactory.Circle;
            m_Renderer.sortingOrder = SortingOrders.Player;
            ResetState();
        }

        /// <summary>
        /// 開始位置（内側の軌道の真下）に戻す.
        /// </summary>
        public void ResetState()
        {
            Angle = StartAngle;
            OnOuter = false;
            m_Radius = m_Config.InnerRadius;
            m_RadiusVelocity = 0f;
            m_Squash = 0f;
            Apply();
        }

        /// <summary>
        /// 軌道の切り替え.
        /// </summary>
        public void Switch()
        {
            OnOuter = !OnOuter;
            m_Squash = 1f;
        }

        /// <summary>
        /// 移動.
        /// </summary>
        /// <param name="dt">経過時間</param>
        /// <param name="degreesPerSecond">回転速度（度/秒）</param>
        public void Tick( float dt, float degreesPerSecond )
        {
            Angle = Mathf.Repeat( Angle + degreesPerSecond * dt, 360f );
            float target = OnOuter ? m_Config.OuterRadius : m_Config.InnerRadius;
            m_Radius = Mathf.SmoothDamp( m_Radius, target, ref m_RadiusVelocity, m_Config.SwitchSmoothTime, Mathf.Infinity, dt );
            m_Squash = Mathf.MoveTowards( m_Squash, 0f, dt * StretchRecoverSpeed );
            Apply();
        }

        /// <summary>
        /// 位置・向き・伸び縮みを Transform に反映する.
        /// </summary>
        private void Apply()
        {
            transform.localPosition = GameManager.Polar( Angle, m_Radius );
            // 切り替え直後は進行方向に伸びて弾むように見せる
            transform.localRotation = Quaternion.Euler( 0f, 0f, Angle );
            float stretch = 1f + StretchAmount * m_Squash;
            float diameter = m_Config.PlayerDiameter;
            transform.localScale = new Vector3( diameter / stretch, diameter * stretch, 1f );
        }
    }
}
