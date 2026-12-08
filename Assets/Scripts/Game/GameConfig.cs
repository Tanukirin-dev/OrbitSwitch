using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace OrbitSwitch
{
    /// <summary>
    /// ゲームバランスとレベルデザインのデータ.
    /// </summary>
    [CreateAssetMenu( fileName = "GameConfig", menuName = "Orbit Switch/Game Config" )]
    public sealed class GameConfig : ScriptableObject
    {
        public const string ResourcePath = "GameConfig";

        // 検証メッセージ
        private const string InvalidRadiusError = "軌道の半径は 0 < 内側 < 外側 にしてください.";
        private const string InvalidSpeedError = "回転速度は正の値にしてください.";
        private const string InvalidSpawnIntervalError = "出現間隔は正の値にしてください.";
        private const string InvalidMaxDifficultySecondsError = "最大難易度までの秒数は正の値にしてください.";
        private const string NoPatternError = "出現パターンが 1 つもありません.";
        private const string NoInitialPatternError = "難易度 0 で出現できるパターンがありません.";
        private const string PatternTooTightFormat = "パターン「{0}」: 両方の軌道の障害物が近すぎます（タップ猶予 {1:F3} 秒）.";                          // {0} = パターン名, {1} = タップ猶予
        private const string SpawnTooTightFormat = "難易度 {0:F2}: 連続する出現の障害物が近すぎます（タップ猶予 {1:F3} 秒）. 出現間隔を広げるか速度を下げてください.";   // {0} = 難易度, {1} = タップ猶予
        private const string WarningLogFormat = "[GameConfig] {0}";

        // 検証の計算
        private const float SwitchClearTimeRatio = 1.5f;     // 当たり判定から抜けるのにかかる時間（追従時間に対する倍率. 1.5 倍で約 8 割移動する）
        private const int ValidationDifficultySteps = 20;    // 難易度 0〜1 を何分割して調べるか

        [Header( "軌道（再生中の変更は次回起動時に反映）" )]
        [Tooltip( "内側の軌道の半径" )]
        [SerializeField, FormerlySerializedAs( "innerRadius" )] private float m_InnerRadius = 1.7f;
        [Tooltip( "外側の軌道の半径" )]
        [SerializeField, FormerlySerializedAs( "outerRadius" )] private float m_OuterRadius = 2.9f;

        [Header( "プレイヤー" )]
        [SerializeField, FormerlySerializedAs( "playerDiameter" )] private float m_PlayerDiameter = 0.44f;
        [Tooltip( "軌道切り替えの追従時間（秒）. 小さいほどキビキビ動く" )]
        [SerializeField, FormerlySerializedAs( "switchSmoothTime" )] private float m_SwitchSmoothTime = 0.05f;

        [Header( "アイテム" )]
        [SerializeField, FormerlySerializedAs( "obstacleSize" )] private float m_ObstacleSize = 0.46f;
        [SerializeField, FormerlySerializedAs( "gemSize" )] private float m_GemSize = 0.34f;

        [Header( "難易度" )]
        [Tooltip( "この秒数で難易度が最大（1）になる" )]
        [SerializeField, FormerlySerializedAs( "maxDifficultySeconds" )] private float m_MaxDifficultySeconds = 60f;
        [Tooltip( "経過時間の割合（0〜1）→ 難易度（0〜1）" )]
        [SerializeField, FormerlySerializedAs( "difficultyCurve" )] private AnimationCurve m_DifficultyCurve = AnimationCurve.Linear( 0f, 0f, 1f, 1f );
        [Tooltip( "回転速度（度/秒）. x = 難易度 0、y = 難易度 1" )]
        [SerializeField, FormerlySerializedAs( "speedRange" )] private Vector2 m_SpeedRange = new Vector2( 110f, 230f );
        [Tooltip( "出現間隔（秒）. x = 難易度 0、y = 難易度 1" )]
        [SerializeField, FormerlySerializedAs( "spawnIntervalRange" )] private Vector2 m_SpawnIntervalRange = new Vector2( 0.8f, 0.4f );
        [Tooltip( "出現間隔のランダム幅（割合）" )]
        [Range( 0f, 0.5f )]
        [SerializeField, FormerlySerializedAs( "spawnIntervalJitter" )] private float m_SpawnIntervalJitter = 0.15f;
        [Tooltip( "プレイヤーの何度先に出現させるか" )]
        [SerializeField, FormerlySerializedAs( "spawnAheadAngle" )] private float m_SpawnAheadAngle = 150f;
        [Tooltip( "出現角度のランダム幅（±度）" )]
        [SerializeField, FormerlySerializedAs( "spawnAngleJitter" )] private float m_SpawnAngleJitter = 8f;
        [SerializeField, FormerlySerializedAs( "firstSpawnDelay" )] private float m_FirstSpawnDelay = 0.6f;

        [Header( "出現パターン（レベルデザイン）" )]
        [SerializeField, FormerlySerializedAs( "patterns" )] private SpawnPattern[] m_Patterns =
        {
            new SpawnPattern( "Single Obstacle", 45f, 0f, new SpawnEntry( ItemKind.Obstacle, 0f, false ) ),
            new SpawnPattern( "Single Gem", 23f, 0f, new SpawnEntry( ItemKind.Gem, 0f, false ) ),
            new SpawnPattern( "Choice", 20f, 0f,
                new SpawnEntry( ItemKind.Obstacle, 0f, false ),
                new SpawnEntry( ItemKind.Gem, 0f, true ) ),
            new SpawnPattern( "Gem Row", 12f, 0f,
                new SpawnEntry( ItemKind.Gem, 0f, false ),
                new SpawnEntry( ItemKind.Gem, 11f, false ),
                new SpawnEntry( ItemKind.Gem, 22f, false ) ),
        };

        [Header( "スコア" )]
        [SerializeField, FormerlySerializedAs( "dodgeScore" )] private int m_DodgeScore = 1;
        [SerializeField, FormerlySerializedAs( "gemScore" )] private int m_GemScore = 1;
        [Tooltip( "この点数ごとに配色が変わる" )]
        [SerializeField, FormerlySerializedAs( "paletteStepScore" )] private int m_PaletteStepScore = 15;

        [Header( "タイトル・リトライ" )]
        [SerializeField, FormerlySerializedAs( "titleSpeed" )] private float m_TitleSpeed = 80f;
        [SerializeField, FormerlySerializedAs( "titleAutoSwitchInterval" )] private float m_TitleAutoSwitchInterval = 0.9f;
        [Tooltip( "ゲームオーバー直後の誤タップを防ぐ入力ロック（秒）" )]
        [SerializeField, FormerlySerializedAs( "retryLockSeconds" )] private float m_RetryLockSeconds = 0.6f;

        [Header( "公平性チェック" )]
        [Tooltip( "軌道の異なる障害物の間で、タップが間に合う時間の最小値（秒）. これを下回る配置があると警告する" )]
        [SerializeField, FormerlySerializedAs( "minTapWindowSeconds" )] private float m_MinTapWindowSeconds = 0.05f;

        // ================================================================
        // 読み取り専用プロパティ
        // ================================================================

        public float InnerRadius => m_InnerRadius;
        public float OuterRadius => m_OuterRadius;
        public float PlayerDiameter => m_PlayerDiameter;
        public float SwitchSmoothTime => m_SwitchSmoothTime;
        public float ObstacleSize => m_ObstacleSize;
        public float GemSize => m_GemSize;
        public float MaxDifficultySeconds => m_MaxDifficultySeconds;
        public Vector2 SpeedRange => m_SpeedRange;
        public float SpawnIntervalJitter => m_SpawnIntervalJitter;
        public float SpawnAheadAngle => m_SpawnAheadAngle;
        public float SpawnAngleJitter => m_SpawnAngleJitter;
        public float FirstSpawnDelay => m_FirstSpawnDelay;
        public int DodgeScore => m_DodgeScore;
        public int GemScore => m_GemScore;
        public int PaletteStepScore => m_PaletteStepScore;
        public float TitleSpeed => m_TitleSpeed;
        public float TitleAutoSwitchInterval => m_TitleAutoSwitchInterval;
        public float RetryLockSeconds => m_RetryLockSeconds;
        public float MinTapWindowSeconds => m_MinTapWindowSeconds;

        /// <summary>
        /// 出現間隔の範囲. 書き込みはテスト用（internal）.
        /// </summary>
        public Vector2 SpawnIntervalRange
        {
            get => m_SpawnIntervalRange;
            internal set => m_SpawnIntervalRange = value;
        }

        /// <summary>
        /// 出現パターンの一覧. 書き込みはテスト用（internal）.
        /// </summary>
        public IReadOnlyList<SpawnPattern> Patterns
        {
            get => m_Patterns ?? Array.Empty<SpawnPattern>();
            internal set => m_Patterns = value != null ? new List<SpawnPattern>( value ).ToArray() : null;
        }

        // ================================================================
        // 実行時に使う計算
        // ================================================================

        /// <summary>
        /// 経過時間から難易度（0〜1）を求める.
        /// </summary>
        /// <param name="elapsedSeconds">プレイ開始からの経過秒数</param>
        /// <returns>難易度</returns>
        public float DifficultyAt( float elapsedSeconds ) =>
            Mathf.Clamp01( m_DifficultyCurve.Evaluate( Mathf.Clamp01( elapsedSeconds / m_MaxDifficultySeconds ) ) );

        /// <summary>
        /// 難易度に応じた回転速度（度/秒）.
        /// </summary>
        public float SpeedAt( float difficulty ) => Mathf.Lerp( m_SpeedRange.x, m_SpeedRange.y, difficulty );

        /// <summary>
        /// 難易度に応じた出現間隔（秒）.
        /// </summary>
        public float SpawnIntervalAt( float difficulty ) => Mathf.Lerp( m_SpawnIntervalRange.x, m_SpawnIntervalRange.y, difficulty );

        /// <summary>
        /// 現在の難易度で解禁されているパターンから、重みに従って 1 つ選ぶ.
        /// </summary>
        /// <param name="difficulty">難易度</param>
        /// <returns>選ばれたパターン. 選べるものが無ければ null</returns>
        public SpawnPattern PickPattern( float difficulty )
        {
            var patterns = Patterns;
            float total = 0f;
            for ( int i = 0; i < patterns.Count; i++ )
            {
                if ( patterns[ i ].IsAvailable( difficulty ) ) total += patterns[ i ].Weight;
            }
            if ( total <= 0f ) return null;

            float roll = UnityEngine.Random.value * total;
            for ( int i = 0; i < patterns.Count; i++ )
            {
                if ( !patterns[ i ].IsAvailable( difficulty ) ) continue;
                roll -= patterns[ i ].Weight;
                if ( roll <= 0f ) return patterns[ i ];
            }
            return null;
        }

        // ================================================================
        // 検証（避けられない配置が無いか）
        // ================================================================

        /// <summary>
        /// 設定値の矛盾と「避けようのない配置」を検出する.
        /// 異なる軌道の障害物どうしの角度差から、プレイヤーが切り替えのタップを入れられる
        /// 時間の幅（タップ猶予）を求め、MinTapWindowSeconds を下回ればエラーとする.
        /// </summary>
        /// <returns>見つかった問題の一覧. 問題が無ければ空</returns>
        public List<string> Validate()
        {
            var errors = new List<string>();
            if ( m_InnerRadius <= 0f || m_OuterRadius <= m_InnerRadius ) errors.Add( InvalidRadiusError );
            if ( m_SpeedRange.x <= 0f || m_SpeedRange.y <= 0f ) errors.Add( InvalidSpeedError );
            if ( m_SpawnIntervalRange.x <= 0f || m_SpawnIntervalRange.y <= 0f ) errors.Add( InvalidSpawnIntervalError );
            if ( m_MaxDifficultySeconds <= 0f ) errors.Add( InvalidMaxDifficultySecondsError );

            var patterns = Patterns;
            if ( patterns.Count == 0 )
            {
                errors.Add( NoPatternError );
                return errors;
            }
            if ( PickableAt( 0f ) == 0 ) errors.Add( NoInitialPatternError );
            if ( errors.Count > 0 ) return errors;

            // 障害物どうしが重ならないための角度（内側軌道が最も厳しい）
            float hitAngle = ( m_PlayerDiameter * 0.5f + m_ObstacleSize * OrbitItem.HitRadiusRatio ) / m_InnerRadius * Mathf.Rad2Deg;
            // 当たり判定から抜けるのに必要な移動は軌道間の 3〜4 割程度. 追従時間の 1.5 倍で約 8 割に達するので十分な見積もり
            float switchSeconds = m_SwitchSmoothTime * SwitchClearTimeRatio;

            float TapWindow( float gapDegrees, float speed ) => ( gapDegrees - hitAngle * 2f ) / speed - switchSeconds;

            float minObstacleOffset = float.MaxValue;
            float maxObstacleOffset = float.MinValue;

            // パターン内の配置は、最も厳しい最高速（難易度 1）で評価する
            float maxSpeed = SpeedAt( 1f );
            for ( int p = 0; p < patterns.Count; p++ )
            {
                var entries = patterns[ p ].Entries;
                for ( int i = 0; i < entries.Count; i++ )
                {
                    var a = entries[ i ];
                    if ( a.Kind != ItemKind.Obstacle ) continue;
                    minObstacleOffset = Mathf.Min( minObstacleOffset, a.AngleOffset );
                    maxObstacleOffset = Mathf.Max( maxObstacleOffset, a.AngleOffset );

                    for ( int j = i + 1; j < entries.Count; j++ )
                    {
                        var b = entries[ j ];
                        if ( b.Kind != ItemKind.Obstacle || a.OppositeOrbit == b.OppositeOrbit ) continue;
                        float window = TapWindow( Mathf.Abs( a.AngleOffset - b.AngleOffset ), maxSpeed );
                        if ( window < m_MinTapWindowSeconds )
                        {
                            errors.Add( string.Format( PatternTooTightFormat, patterns[ p ].Name, window ) );
                        }
                    }
                }
            }

            // 連続する 2 回の出現の間でも、最悪ケース（間隔が最短・角度のズレが最大）を難易度ごとに確認
            if ( minObstacleOffset <= maxObstacleOffset )
            {
                // 浮動小数を足し続けると誤差がたまるため、整数で回して難易度に変換する
                for ( int step = 0; step <= ValidationDifficultySteps; step++ )
                {
                    float d = ( float )step / ValidationDifficultySteps;
                    float speed = SpeedAt( d );
                    float gap = speed * SpawnIntervalAt( d ) * ( 1f - m_SpawnIntervalJitter )
                                - m_SpawnAngleJitter * 2f
                                - ( maxObstacleOffset - minObstacleOffset );
                    float window = TapWindow( gap, speed );
                    if ( window < m_MinTapWindowSeconds )
                    {
                        errors.Add( string.Format( SpawnTooTightFormat, d, window ) );
                        break;
                    }
                }
            }

            return errors;
        }

        /// <summary>
        /// 指定した難易度で出現できるパターンの数.
        /// </summary>
        private int PickableAt( float difficulty )
        {
            int count = 0;
            var patterns = Patterns;
            for ( int i = 0; i < patterns.Count; i++ )
            {
                if ( patterns[ i ].IsAvailable( difficulty ) ) count++;
            }
            return count;
        }

        private void OnValidate()
        {
            foreach ( var error in Validate() ) Debug.LogWarning( string.Format( WarningLogFormat, error ), this );
        }

        /// <summary>
        /// シーンに割り当てが無い場合は Resources から読み、それも無ければ既定値で作る.
        /// </summary>
        /// <returns>設定データ</returns>
        public static GameConfig LoadDefault()
        {
            var config = Resources.Load<GameConfig>( ResourcePath );
            return config != null ? config : CreateInstance<GameConfig>();
        }
    }

    /// <summary>
    /// 1 回の出現で置くアイテムの組み合わせ.
    /// </summary>
    [Serializable]
    public sealed class SpawnPattern
    {
        [SerializeField, FormerlySerializedAs( "name" )] private string m_Name;
        [Tooltip( "選ばれやすさ（他のパターンとの相対値）" )]
        [Min( 0f )]
        [SerializeField, FormerlySerializedAs( "weight" )] private float m_Weight = 1f;
        [Tooltip( "この難易度以上で出現するようになる" )]
        [Range( 0f, 1f )]
        [SerializeField, FormerlySerializedAs( "minDifficulty" )] private float m_MinDifficulty;
        [SerializeField, FormerlySerializedAs( "entries" )] private SpawnEntry[] m_Entries;

        public string Name => m_Name;
        public float Weight => m_Weight;
        public float MinDifficulty => m_MinDifficulty;
        public IReadOnlyList<SpawnEntry> Entries => m_Entries ?? Array.Empty<SpawnEntry>();

        public SpawnPattern( string name, float weight, float minDifficulty, params SpawnEntry[] entries )
        {
            m_Name = name;
            m_Weight = weight;
            m_MinDifficulty = minDifficulty;
            m_Entries = entries;
        }

        /// <summary>
        /// 指定した難易度で出現できるか.
        /// </summary>
        public bool IsAvailable( float difficulty ) => m_Weight > 0f && difficulty >= m_MinDifficulty && m_Entries is { Length: > 0 };
    }

    /// <summary>
    /// パターン内の 1 アイテム分の配置.
    /// </summary>
    [Serializable]
    public struct SpawnEntry
    {
        [SerializeField, FormerlySerializedAs( "kind" )] private ItemKind m_Kind;
        [Tooltip( "パターンの基準角度からのずれ（度、プラスが前方）" )]
        [SerializeField, FormerlySerializedAs( "angleOffset" )] private float m_AngleOffset;
        [Tooltip( "基準の軌道とは反対側に置く" )]
        [SerializeField, FormerlySerializedAs( "oppositeOrbit" )] private bool m_OppositeOrbit;

        public ItemKind Kind => m_Kind;
        public float AngleOffset => m_AngleOffset;
        public bool OppositeOrbit => m_OppositeOrbit;

        public SpawnEntry( ItemKind kind, float angleOffset, bool oppositeOrbit )
        {
            m_Kind = kind;
            m_AngleOffset = angleOffset;
            m_OppositeOrbit = oppositeOrbit;
        }
    }
}
