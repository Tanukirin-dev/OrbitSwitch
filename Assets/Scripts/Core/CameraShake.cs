using UnityEngine;

namespace OrbitSwitch
{
    /// <summary>
    /// 被弾時の画面揺れ。スローモーション中も一定の速さで減衰させるため unscaled 時間で動かす.
    /// </summary>
    public sealed class CameraShake : MonoBehaviour
    {
        private static readonly Vector3 BasePosition = new Vector3( 0f, 0f, -10f );

        private float m_Amplitude;
        private float m_Duration;
        private float m_Remaining;

        /// <summary>
        /// 振動.
        /// </summary>
        /// <param name="amplitude"></param>
        /// <param name="duration"></param>
        public void Shake( float amplitude, float duration )
        {
            m_Amplitude = amplitude;
            m_Duration = duration;
            m_Remaining = duration;
        }

        /// <summary>
        /// 遅延更新.
        /// </summary>
        private void LateUpdate()
        {
            if ( m_Remaining <= 0f )
            {
                transform.localPosition = BasePosition;
                return;
            }

            m_Remaining -= Time.unscaledDeltaTime;
            float strength = m_Amplitude * Mathf.Clamp01( m_Remaining / m_Duration );
            transform.localPosition = BasePosition + ( Vector3 )( Random.insideUnitCircle * strength );
        }
    }
}
