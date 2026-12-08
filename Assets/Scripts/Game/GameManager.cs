using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.Serialization;

namespace OrbitSwitch
{
    public enum GameState
    {
        Title,
        Playing,
        GameOver,
    }

    /// <summary>
    /// ゲーム全体の進行（状態遷移・難易度・出現・当たり判定・スコア）を管理する.
    /// </summary>
    public sealed class GameManager : MonoBehaviour
    {
        // 判定・演出の内部パラメータ（バランスではなく挙動の仕組みに関わるもの）
        // ゲームバランスに関するものはGameConfig.assetに外だし済.
        private const float PassJudgeAngle = 12f;    // この角度だけ後ろに過ぎたら「通過」と判定.
        private const float DespawnAngle = 60f;      // この角度だけ後ろに過ぎたら片付ける.
        private const string BestScoreKey = "OrbitSwitch.BestScore";
        private const int TargetFrameRate = 60;

        // エディタ拡張からシーンに設定を割り当てるときに使うフィールド名（リネームに追従させるため nameof を使う）
        public const string ConfigFieldName = nameof( m_Config );
        public const string PaletteSetFieldName = nameof( m_PaletteSet );

        // 生成するオブジェクト名
        private const string GameObjectName = "Game";
        private const string MainCameraName = "Main Camera";
        private const string MainCameraTag = "MainCamera";
        private const string InnerOrbitName = "InnerOrbit";
        private const string OuterOrbitName = "OuterOrbit";
        private const string CoreGlowName = "CoreGlow";
        private const string CoreName = "Core";
        private const string PlayerName = "Player";
        private const string EffectManagerName = "EffectManager";
        private const string HudName = "Hud";
        private const string ItemRootName = "Items";
        private const string ItemName = "Item";

        // プール
        private const int ItemPoolCapacity = 32;
        private const int ParticlePrewarmCount = 96;

        // 軌道・コアの見た目（ワールド座標の大きさ）
        private const float OrbitLineWidth = 0.06f;
        private const float CoreSize = 1f;
        private const float CoreGlowSize = 2.6f;

        // 被弾演出
        private const int DeathBurstCount = 36;
        private const float DeathBurstSpeed = 9f;
        private const float DeathBurstSize = 0.3f;
        private const float DeathShakeAmplitude = 0.35f;
        private const float DeathShakeDuration = 0.45f;
        private const float DeathTimeScale = 0.25f;           // 一瞬のスローモーションで「やられた」瞬間を見せる
        private const float TimeScaleRecoverSpeed = 1.5f;     // スローから通常速度へ戻る速さ（1/秒）

        // ジェム取得演出
        private const int GemBurstCount = 10;
        private const float GemBurstSpeed = 4f;
        private const float GemBurstSize = 0.16f;

        // 残像
        private const float GhostInterval = 0.02f;
        private const float GhostAlpha = 0.35f;
        private const float GhostSizeRatio = 0.85f;           // プレイヤーの直径に対する大きさ

        // カメラ
        private const float CameraMargin = 0.9f;              // 外側の軌道の外に確保する余白
        private const float CameraExtraHalfHeight = 1.6f;     // 上下に確保する UI 用のスペース

        // 配色・コアの鼓動
        private const float PaletteBlendSpeed = 4f;           // 次の配色へ近づく速さ（大きいほど速い）
        private const float CorePulseDecaySpeed = 4f;         // ジェム取得時の脈動が収まる速さ（1/秒）
        private const float CorePulseScale = 0.25f;           // 脈動で最大何割大きくなるか
        private const float CoreGlowBaseAlpha = 0.18f;
        private const float CoreGlowPulseAlpha = 0.25f;       // 脈動時に加算する光の不透明度
        private const float CoreBreatheAmplitude = 0.04f;     // 呼吸の大きさ（割合）
        private const float CoreBreatheSpeed = 3f;            // 呼吸の速さ（ラジアン/秒）

        [SerializeField, FormerlySerializedAs( "config" )] private GameConfig m_Config;
        [SerializeField] private PaletteSet m_PaletteSet;

        private readonly List<OrbitItem> m_Items = new List<OrbitItem>( ItemPoolCapacity );
        private ObjectPool<OrbitItem> m_ItemPool;

        private Camera m_Camera;
        private CameraShake m_Shake;
        private PlayerOrbit m_Player;
        private Transform m_Core;
        private SpriteRenderer m_CoreRenderer;
        private SpriteRenderer m_CoreGlow;
        private SpriteRenderer m_InnerRing;
        private SpriteRenderer m_OuterRing;
        private Hud m_Hud;
        private EffectManager m_Effect;
        private SoundManager m_Sound;

        private GameState m_State;
        private int m_Score;
        private int m_Best;
        private int m_Combo;
        private float m_Elapsed;
        private float m_SpawnTimer;
        private float m_TitleSwitchTimer;
        private float m_GhostTimer;
        private float m_GameOverTime;
        private float m_CorePulse;
        private Palette m_Palette;
        private int m_PaletteIndex;

        public GameState State => m_State;
        public int Score => m_Score;
        public GameConfig Config => m_Config;

        /// <summary>角度（度）と半径から、中心を原点とした座標を求める.</summary>
        public static Vector3 Polar( float angleDegrees, float radius )
        {
            float rad = angleDegrees * Mathf.Deg2Rad;
            return new Vector3( Mathf.Cos( rad ) * radius, Mathf.Sin( rad ) * radius, 0f );
        }

        /// <summary>空のシーンで再生しても遊べるよう、GameManager が無ければ自動生成する.</summary>
        [RuntimeInitializeOnLoadMethod( RuntimeInitializeLoadType.AfterSceneLoad )]
        private static void Bootstrap()
        {
            if ( FindAnyObjectByType<GameManager>() == null )
            {
                new GameObject( GameObjectName ).AddComponent<GameManager>();
            }
        }

        private void Awake()
        {
            if ( m_Config == null ) m_Config = GameConfig.LoadDefault();
            if ( m_PaletteSet == null ) m_PaletteSet = PaletteSet.LoadDefault();

            Application.targetFrameRate = TargetFrameRate;
            m_Best = PlayerPrefs.GetInt( BestScoreKey, 0 );
            m_Palette = m_PaletteSet.Get( 0 );

            BuildWorld();
            EnterTitle();
        }

        /// <summary>
        /// 初期化処理.
        /// </summary>
        private void BuildWorld()
        {
            m_Camera = Camera.main;
            if ( m_Camera == null )
            {
                var camGo = new GameObject( MainCameraName, typeof( Camera ), typeof( AudioListener ) ) { tag = MainCameraTag };
                m_Camera = camGo.GetComponent<Camera>();
            }
            m_Camera.orthographic = true;
            m_Camera.clearFlags = CameraClearFlags.SolidColor;
            if ( !m_Camera.TryGetComponent( out m_Shake ) ) m_Shake = m_Camera.gameObject.AddComponent<CameraShake>();

            // リングのスプライトは直径 1 で作るので、線の太さは半径に対する割合で渡す
            m_InnerRing = CreateSprite( InnerOrbitName, SpriteFactory.Ring( OrbitLineWidth / m_Config.InnerRadius ), m_Config.InnerRadius * 2f, SortingOrders.Orbit );
            m_OuterRing = CreateSprite( OuterOrbitName, SpriteFactory.Ring( OrbitLineWidth / m_Config.OuterRadius ), m_Config.OuterRadius * 2f, SortingOrders.Orbit );
            m_CoreGlow = CreateSprite( CoreGlowName, SpriteFactory.Glow, CoreGlowSize, SortingOrders.Orbit );
            m_CoreRenderer = CreateSprite( CoreName, SpriteFactory.Circle, CoreSize, SortingOrders.Core );
            m_Core = m_CoreRenderer.transform;

            m_Player = new GameObject( PlayerName ).AddComponent<PlayerOrbit>();
            m_Player.transform.SetParent( transform, false );
            m_Player.Init( m_Config );

            m_Effect = new GameObject( EffectManagerName ).AddComponent<EffectManager>();
            m_Effect.transform.SetParent( transform, false );
            m_Effect.Init( SpriteFactory.Circle, ParticlePrewarmCount );

            m_Sound = gameObject.AddComponent<SoundManager>();
            m_Sound.Init();

            m_Hud = new GameObject( HudName ).AddComponent<Hud>();
            m_Hud.transform.SetParent( transform, false );
            m_Hud.Build();

            var itemRoot = new GameObject( ItemRootName ).transform;
            itemRoot.SetParent( transform, false );
            m_ItemPool = new ObjectPool<OrbitItem>(
                createFunc: () =>
                {
                    var item = new GameObject( ItemName ).AddComponent<OrbitItem>();
                    item.transform.SetParent( itemRoot, false );
                    item.Init();
                    return item;
                },
                actionOnGet: item => item.gameObject.SetActive( true ),
                actionOnRelease: item => item.gameObject.SetActive( false ),
                defaultCapacity: ItemPoolCapacity );
        }

        /// <summary>
        /// Spriteの作成.
        /// </summary>
        /// <param name="name">オブジェクト名</param>
        /// <param name="sprite">スプライト</param>
        /// <param name="size">大きさ（ワールド座標）</param>
        /// <param name="order">描画順</param>
        /// <returns>作成した SpriteRenderer</returns>
        private SpriteRenderer CreateSprite( string name, Sprite sprite, float size, int order )
        {
            var go = new GameObject( name );
            go.transform.SetParent( transform, false );
            go.transform.localScale = Vector3.one * size;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            return sr;
        }

        // ================================================================
        // 状態遷移
        // ================================================================

        /// <summary>
        /// タイトルへ遷移.
        /// </summary>
        private void EnterTitle()
        {
            m_State = GameState.Title;
            m_Player.ResetState();
            m_Player.Visible = true;
            m_Hud.ShowTitle( m_Best );
        }

        /// <summary>
        /// インゲームへ遷移.
        /// </summary>
        private void StartGame()
        {
            m_State = GameState.Playing;
            Time.timeScale = 1f;
            ClearItems();
            m_Effect.Clear();
            m_Score = 0;
            m_Combo = 0;
            m_Elapsed = 0f;
            m_SpawnTimer = m_Config.FirstSpawnDelay;
            m_PaletteIndex = 0;
            m_Player.ResetState();
            m_Player.Visible = true;
            m_Hud.ShowPlaying();
        }

        /// <summary>
        /// ゲームオーバーへ遷移.
        /// </summary>
        private void GameOver()
        {
            m_State = GameState.GameOver;
            m_GameOverTime = Time.unscaledTime;

            m_Player.Visible = false;
            m_Effect.Burst( m_Player.Position, m_Palette.Player, DeathBurstCount, DeathBurstSpeed, DeathBurstSize );
            m_Shake.Shake( DeathShakeAmplitude, DeathShakeDuration );
            m_Sound.Death();
            Time.timeScale = DeathTimeScale;

            bool newBest = m_Score > m_Best;
            if ( newBest )
            {
                m_Best = m_Score;
                PlayerPrefs.SetInt( BestScoreKey, m_Best );
                PlayerPrefs.Save();
            }
            m_Hud.ShowGameOver( m_Best, newBest );
        }

        // ================================================================
        // 毎フレーム
        // ================================================================

        /// <summary>
        /// 更新処理.
        /// </summary>
        private void Update()
        {
            float dt = Time.deltaTime;
            bool tap = TapInput.Down();

            switch ( m_State )
            {
                case GameState.Title:
                    TickTitle( dt );
                    if ( tap ) StartGame();
                    break;

                case GameState.Playing:
                    if ( tap )
                    {
                        m_Player.Switch();
                        m_Sound.Tap();
                    }
                    TickPlaying( dt );
                    break;

                case GameState.GameOver:
                    Time.timeScale = Mathf.MoveTowards( Time.timeScale, 1f, Time.unscaledDeltaTime * TimeScaleRecoverSpeed );
                    if ( tap && Time.unscaledTime - m_GameOverTime > m_Config.RetryLockSeconds ) StartGame();
                    break;
            }

            TickItems( dt );
            TickVisuals( dt );
        }

        /// <summary>
        /// タイトルの更新処理.
        /// </summary>
        /// <param name="dt">経過時間</param>
        private void TickTitle( float dt )
        {
            // タイトル画面ではデモとして自動で軌道を切り替える
            m_TitleSwitchTimer -= dt;
            if ( m_TitleSwitchTimer <= 0f )
            {
                m_TitleSwitchTimer = m_Config.TitleAutoSwitchInterval;
                m_Player.Switch();
            }
            m_Player.Tick( dt, m_Config.TitleSpeed );
            EmitGhost( dt );
        }

        /// <summary>
        /// インゲームの更新処理.
        /// </summary>
        /// <param name="dt">経過時間</param>
        private void TickPlaying( float dt )
        {
            m_Elapsed += dt;
            float difficulty = m_Config.DifficultyAt( m_Elapsed );

            m_Player.Tick( dt, m_Config.SpeedAt( difficulty ) );
            EmitGhost( dt );

            m_SpawnTimer -= dt;
            if ( m_SpawnTimer <= 0f )
            {
                float jitter = m_Config.SpawnIntervalJitter;
                m_SpawnTimer = m_Config.SpawnIntervalAt( difficulty ) * Random.Range( 1f - jitter, 1f + jitter );
                SpawnPattern( difficulty );
            }

            CheckItems();
        }

        /// <summary>
        /// 現在の難易度で解禁されている出現パターンを1つ選びプレイヤーの前方に配置.
        /// </summary>
        private void SpawnPattern( float difficulty )
        {
            var pattern = m_Config.PickPattern( difficulty );
            if ( pattern == null ) return;

            float baseAngle = m_Player.Angle + m_Config.SpawnAheadAngle + Random.Range( -m_Config.SpawnAngleJitter, m_Config.SpawnAngleJitter );
            bool baseOuter = Random.value < 0.5f;

            // IReadOnlyList を foreach で回すと列挙子の確保（GC）が起きるため、インデックスで回す
            var entries = pattern.Entries;
            for ( int i = 0; i < entries.Count; i++ )
            {
                var entry = entries[ i ];
                SpawnItem( entry.Kind, baseAngle + entry.AngleOffset, baseOuter != entry.OppositeOrbit );
            }
        }

        /// <summary>
        /// アイテムの出現.
        /// </summary>
        /// <param name="kind">種類</param>
        /// <param name="angle">角度（度）</param>
        /// <param name="outer">外側の軌道に置くか</param>
        private void SpawnItem( ItemKind kind, float angle, bool outer )
        {
            var item = m_ItemPool.Get();
            float radius = outer ? m_Config.OuterRadius : m_Config.InnerRadius;
            float size = kind == ItemKind.Obstacle ? m_Config.ObstacleSize : m_Config.GemSize;
            item.Spawn( kind, Mathf.Repeat( angle, 360f ), outer, radius, size );
            m_Items.Add( item );
        }

        /// <summary>
        /// 当たり判定と、通過済みアイテムの判定（回避・見逃し）.
        /// </summary>
        private void CheckItems()
        {
            var playerPos = m_Player.Position;

            for ( int i = 0; i < m_Items.Count; i++ )
            {
                var item = m_Items[ i ];
                if ( item.Resolved ) continue;

                float hitDistance = m_Player.Radius + item.HitRadius;
                if ( ( item.Position - playerPos ).sqrMagnitude < hitDistance * hitDistance )
                {
                    if ( item.Kind == ItemKind.Obstacle )
                    {
                        GameOver();
                        return;
                    }
                    CollectGem( item );
                    continue;
                }

                // 正 = プレイヤーより前方。十分後ろに過ぎたら判定済みにする
                float relative = Mathf.DeltaAngle( m_Player.Angle, item.Angle );
                if ( relative < -PassJudgeAngle )
                {
                    item.Resolved = true;
                    if ( item.Kind == ItemKind.Obstacle ) AddScore( m_Config.DodgeScore );
                    else m_Combo = 0;
                }
            }
        }

        /// <summary>
        /// ジェムの回収.
        /// </summary>
        /// <param name="item">回収したジェム</param>
        private void CollectGem( OrbitItem item )
        {
            item.Collect();
            m_Combo++;
            AddScore( m_Config.GemScore );
            m_Sound.Gem( m_Combo );
            m_Effect.Burst( item.Position, m_Palette.Gem, GemBurstCount, GemBurstSpeed, GemBurstSize );
            m_CorePulse = 1f;
        }

        /// <summary>
        /// スコアに加算.
        /// </summary>
        /// <param name="amount">加算する点数</param>
        private void AddScore( int amount )
        {
            m_Score += amount;
            m_Hud.SetScore( m_Score );
            m_PaletteIndex = m_Score / Mathf.Max( 1, m_Config.PaletteStepScore );
        }

        /// <summary>
        /// アイテムの更新処理.
        /// </summary>
        /// <param name="dt">経過時間</param>
        private void TickItems( float dt )
        {
            for ( int i = m_Items.Count - 1; i >= 0; i-- )
            {
                var item = m_Items[ i ];
                bool alive = item.Tick( dt );
                // 後方に過ぎたものは片付ける（角度が一周して前方扱いになるのを防ぐ）
                bool passed = !item.Collecting && Mathf.DeltaAngle( m_Player.Angle, item.Angle ) < -DespawnAngle;
                if ( alive && !passed ) continue;

                m_Items.RemoveAt( i );
                m_ItemPool.Release( item );
            }
        }

        /// <summary>
        /// アイテムの削除.
        /// </summary>
        private void ClearItems()
        {
            foreach ( var item in m_Items ) m_ItemPool.Release( item );
            m_Items.Clear();
        }

        /// <summary>
        /// 残像の表示.
        /// </summary>
        /// <param name="dt">経過時間</param>
        private void EmitGhost( float dt )
        {
            m_GhostTimer -= dt;
            if ( m_GhostTimer > 0f ) return;
            m_GhostTimer = GhostInterval;
            var c = m_Palette.Player;
            c.a = GhostAlpha;
            m_Effect.Ghost( m_Player.Position, c, m_Config.PlayerDiameter * GhostSizeRatio );
        }

        // ================================================================
        // 見た目（配色・カメラ・コアの鼓動）
        // ================================================================

        /// <summary>
        /// 見た目の更新.
        /// </summary>
        /// <param name="dt">経過時間</param>
        private void TickVisuals( float dt )
        {
            float unscaledDt = Time.unscaledDeltaTime;

            // 縦長・横長どちらの画面でも外側の軌道が収まるようにカメラサイズを調整
            float requiredHalfSize = m_Config.OuterRadius + CameraMargin;
            m_Camera.orthographicSize = Mathf.Max( requiredHalfSize + CameraExtraHalfHeight, requiredHalfSize / m_Camera.aspect );

            // 配色の切替え（フレームレートに依存しない指数補間）
            m_Palette = Palette.Lerp( m_Palette, m_PaletteSet.Get( m_PaletteIndex ), 1f - Mathf.Exp( -unscaledDt * PaletteBlendSpeed ) );
            m_Camera.backgroundColor = m_Palette.Background;
            m_InnerRing.color = m_OuterRing.color = m_Palette.Orbit;
            m_CoreRenderer.color = m_Palette.Core;
            var glow = m_Palette.Core;
            glow.a = CoreGlowBaseAlpha + CoreGlowPulseAlpha * m_CorePulse;
            m_CoreGlow.color = glow;
            m_Player.Color = m_Palette.Player;
            m_Hud.SetColor( m_Palette.Text );
            foreach ( var item in m_Items )
            {
                item.SetColor( item.Kind == ItemKind.Obstacle ? m_Palette.Obstacle : m_Palette.Gem );
            }

            // コアの鼓動
            m_CorePulse = Mathf.MoveTowards( m_CorePulse, 0f, dt * CorePulseDecaySpeed );
            float breathe = 1f + CoreBreatheAmplitude * Mathf.Sin( Time.unscaledTime * CoreBreatheSpeed );
            m_Core.localScale = Vector3.one * ( breathe + CorePulseScale * m_CorePulse );
        }
    }
}
