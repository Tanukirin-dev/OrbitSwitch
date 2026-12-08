using UnityEngine;
using UnityEngine.InputSystem;

namespace OrbitSwitch
{
    /// <summary>
    /// タップ（タッチ・クリック・スペースキー）の検出. Input System を使う.
    /// </summary>
    public static class TapInput
    {
        private const float DebounceSeconds = 0.08f;
        private static float m_LastTapTime = -1f;
        private static bool m_Simulated;

        /// <summary>
        /// テスト用: 次の Down() 呼び出しでタップがあったことにする.
        /// </summary>
        internal static void Simulate() => m_Simulated = true;

        /// <summary>
        /// このフレームでタップされたか.
        /// </summary>
        /// <returns></returns>
        public static bool Down()
        {
            if ( m_Simulated )
            {
                m_Simulated = false;
                return true;
            }
            if ( !RawDown() ) return false;
            if ( Time.unscaledTime - m_LastTapTime < DebounceSeconds ) return false;
            m_LastTapTime = Time.unscaledTime;
            return true;
        }

        /// <summary>
        /// 接続されているデバイスのいずれかで、このフレームに押されたか.
        /// </summary>
        private static bool RawDown()
        {
            var touch = Touchscreen.current;
            if ( touch != null && touch.primaryTouch.press.wasPressedThisFrame ) return true;

            var mouse = Mouse.current;
            if ( mouse != null && mouse.leftButton.wasPressedThisFrame ) return true;

            var keyboard = Keyboard.current;
            return keyboard != null && keyboard.spaceKey.wasPressedThisFrame;
        }
    }
}
