using System;
using UnityEngine;

namespace OrbitSwitch
{
    /// <summary>
    /// サウンド管理クラス.
    /// 効果音は波形を計算して実行時に生成する（音声ファイル不要）.
    /// </summary>
    public sealed class SoundManager : MonoBehaviour
    {
        private const int SampleRate = 44100;
        private const int Channels = 1;                     // モノラル
        private const float TailFadeSeconds = 0.01f;        // 末尾のプチノイズを防ぐフェードアウト時間

        // タップ音: 短いサイン波の「ポッ」
        private const string TapClipName = "Tap";
        private const float TapSeconds = 0.07f;
        private const float TapFrequency = 520f;            // Hz
        private const float TapDecay = 45f;                 // 減衰の速さ（大きいほど短く切れる）
        private const float TapVolume = 0.25f;

        // ジェム音: 880Hz から上昇するチャイム
        private const string GemClipName = "Gem";
        private const float GemSeconds = 0.16f;
        private const float GemStartFrequency = 880f;       // Hz
        private const float GemFrequencySweep = 3000f;      // 周波数の上昇量（Hz/秒）
        private const float GemDecay = 16f;
        private const float GemVolume = 0.3f;
        private const int GemMaxPitchCombo = 12;            // 音程が上がり続ける連続取得数の上限
        private const float GemPitchStepPerCombo = 0.06f;   // 連続取得 1 回あたりの音程の上昇

        // 被弾音: ノイズ + 下降する音
        private const string DeathClipName = "Death";
        private const float DeathSeconds = 0.5f;
        private const int DeathNoiseSeed = 7;               // 毎回同じ音になるよう乱数を固定
        private const float DeathNoiseDecay = 9f;
        private const float DeathNoiseVolume = 0.35f;
        private const float DeathStartFrequency = 240f;     // Hz
        private const float DeathFrequencySweep = -360f;    // 周波数の下降量（Hz/秒）
        private const float DeathDropDecay = 4f;
        private const float DeathDropVolume = 0.3f;

        private AudioSource m_Source;
        private AudioSource m_PitchedSource;
        private AudioClip m_Tap;
        private AudioClip m_Gem;
        private AudioClip m_Death;

        /// <summary>
        /// 初期化. AudioSource の追加と効果音の生成を行う.
        /// </summary>
        public void Init()
        {
            m_Source = gameObject.AddComponent<AudioSource>();
            m_Source.playOnAwake = false;
            m_PitchedSource = gameObject.AddComponent<AudioSource>();
            m_PitchedSource.playOnAwake = false;

            m_Tap = Make( TapClipName, TapSeconds, t =>
                Sine( TapFrequency, 0f, t ) * Mathf.Exp( -t * TapDecay ) * TapVolume );

            m_Gem = Make( GemClipName, GemSeconds, t =>
                Sine( GemStartFrequency, GemFrequencySweep, t ) * Mathf.Exp( -t * GemDecay ) * GemVolume );

            var random = new System.Random( DeathNoiseSeed );
            m_Death = Make( DeathClipName, DeathSeconds, t =>
            {
                float noise = ( float )( random.NextDouble() * 2.0 - 1.0 ) * Mathf.Exp( -t * DeathNoiseDecay ) * DeathNoiseVolume;
                float drop = Sine( DeathStartFrequency, DeathFrequencySweep, t ) * Mathf.Exp( -t * DeathDropDecay ) * DeathDropVolume;
                return noise + drop;
            } );
        }

        /// <summary>
        /// タップ音の再生.
        /// </summary>
        public void Tap() => m_Source.PlayOneShot( m_Tap );

        /// <summary>
        /// ジェム取得音の再生. 連続取得数に応じて音程を上げ、気持ちよさを演出する.
        /// </summary>
        /// <param name="combo">連続取得数</param>
        public void Gem( int combo )
        {
            m_PitchedSource.pitch = 1f + Mathf.Min( combo, GemMaxPitchCombo ) * GemPitchStepPerCombo;
            m_PitchedSource.PlayOneShot( m_Gem );
        }

        /// <summary>
        /// 被弾音の再生.
        /// </summary>
        public void Death() => m_Source.PlayOneShot( m_Death );

        /// <summary>
        /// 周波数が時間とともに一定の速さで変わるサイン波.
        /// </summary>
        /// <param name="startFrequency">開始時の周波数（Hz）</param>
        /// <param name="sweep">周波数の変化量（Hz/秒）. 0 なら一定の高さ</param>
        /// <param name="t">時刻（秒）</param>
        /// <returns>-1〜1 の値</returns>
        private static float Sine( float startFrequency, float sweep, float t )
        {
            // 周波数 f(t) = start + sweep * t を積分した位相
            float phase = startFrequency * t + 0.5f * sweep * t * t;
            return Mathf.Sin( 2f * Mathf.PI * phase );
        }

        /// <summary>
        /// 波形の関数から AudioClip を生成する.
        /// </summary>
        /// <param name="name">クリップ名</param>
        /// <param name="seconds">長さ（秒）</param>
        /// <param name="wave">時刻（秒）→ 振幅 の関数</param>
        /// <returns>生成したクリップ</returns>
        private static AudioClip Make( string name, float seconds, Func<float, float> wave )
        {
            int length = Mathf.CeilToInt( SampleRate * seconds );
            var data = new float[ length ];
            for ( int i = 0; i < length; i++ )
            {
                float t = ( float )i / SampleRate;
                float fade = Mathf.Clamp01( ( length - i ) / ( SampleRate * TailFadeSeconds ) );
                data[ i ] = wave( t ) * fade;
            }

            var clip = AudioClip.Create( name, length, Channels, SampleRate, false );
            clip.SetData( data, 0 );
            return clip;
        }
    }
}
