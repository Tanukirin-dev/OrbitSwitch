﻿using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OrbitSwitch
{
    /// <summary>
    /// スコア・タイトル・ゲームオーバー表示.
    /// 文字は TextMeshPro（SDF フォント）で描画するため、拡大演出をしてもボケない.
    /// </summary>
    public sealed class Hud : MonoBehaviour
    {
        /// <summary>
        /// テキスト 1 つ分の配置.
        /// </summary>
        private readonly struct TextLayout
        {
            public readonly Vector2 Anchor;     // 画面上の基準点（0〜1）
            public readonly Vector2 Position;   // 基準点からの位置（基準解像度でのピクセル）
            public readonly float FontSize;
            public readonly FontStyles Style;

            public TextLayout( Vector2 anchor, Vector2 position, float fontSize, FontStyles style )
            {
                Anchor = anchor;
                Position = position;
                FontSize = fontSize;
                Style = style;
            }
        }

        // 画面の基準点
        private static readonly Vector2 TopCenter = new Vector2( 0.5f, 1f );
        private static readonly Vector2 BottomCenter = new Vector2( 0.5f, 0f );

        // 各テキストの配置（基準解像度 1080x1920 で指定）
        // スコアと見出しは縦に並ぶため、どちらも画面上端を基準に
        private static readonly TextLayout ScoreLayout = new TextLayout( TopCenter, new Vector2( 0f, -170f ), 150f, FontStyles.Bold );
        private static readonly TextLayout HeadlineLayout = new TextLayout( TopCenter, new Vector2( 0f, -320f ), 110f, FontStyles.Bold );
        private static readonly Vector2 TitleHeadlinePosition = new Vector2( 0f, -250f );   // タイトル（2 行）はスコアが出ないので上に寄せる
        private static readonly TextLayout PromptLayout = new TextLayout( BottomCenter, new Vector2( 0f, 330f ), 70f, FontStyles.Bold );
        private static readonly TextLayout HintLayout = new TextLayout( BottomCenter, new Vector2( 0f, 250f ), 44f, FontStyles.Normal );
        private static readonly TextLayout BestLayout = new TextLayout( BottomCenter, new Vector2( 0f, 160f ), 56f, FontStyles.Normal );

        // Canvas
        private static readonly Vector2 ReferenceResolution = new Vector2( 1080f, 1920f );
        private const float MatchWidthOrHeight = 0.5f;          // 0 = 幅基準、1 = 高さ基準

        // テキスト共通
        private static readonly Vector2 TextPivot = new Vector2( 0.5f, 0.5f );
        private const float TextWidth = 1000f;
        private const float TextHeightPerFontSize = 2.6f;       // 2 行分 + 余白が収まる高さ
        private const float LineSpacing = -10f;

        // 演出
        private const float ScorePunchScale = 0.25f;            // スコア加算時に最大で何割大きくするか
        private const float ScorePunchDecaySpeed = 5f;          // 拡大が元に戻る速さ（1/秒）
        private const float SubTextAlpha = 0.7f;                // ヒント・ベスト表示の不透明度
        private const float PromptBlinkMinAlpha = 0.1f;         // 「TAP TO ...」点滅の最小不透明度
        private const float PromptBlinkSpeed = 5f;              // 点滅の速さ（ラジアン/秒）

        // 表示する文言
        private const string TitleText = "ORBIT\nSWITCH";
        private const string StartPromptText = "TAP TO START";
        private const string HowToPlayText = "Tap to switch orbit.  Dodge the blocks, grab the gems.";
        private const string GameOverText = "GAME OVER";
        private const string NewBestText = "NEW BEST!";
        private const string RetryPromptText = "TAP TO RETRY";

        // 数値を埋め込む書式（TMP_Text.SetText 用. {0} に値が入る）
        private const string ScoreFormat = "{0}";
        private const string BestFormat = "BEST  {0}";

        // 生成するオブジェクト名
        private const string CanvasName = "Canvas";
        private const string ScoreName = "Score";
        private const string HeadlineName = "Headline";
        private const string PromptName = "Prompt";
        private const string HintName = "Hint";
        private const string BestName = "Best";

        private const string MissingFontError = "[Hud] TextMeshPro の既定フォントがありません. Window > TextMeshPro > Import TMP Essential Resources を実行してください.";

        private TextMeshProUGUI m_Score;
        private TextMeshProUGUI m_Headline;
        private TextMeshProUGUI m_Prompt;
        private TextMeshProUGUI m_Hint;
        private TextMeshProUGUI m_Best;
        private float m_ScorePunch;
        private Color m_Color = Color.white;

        /// <summary>
        /// UI表示の作成.
        /// </summary>
        public void Build()
        {
            if ( TMP_Settings.defaultFontAsset == null )
            {
                Debug.LogError( MissingFontError );
            }

            var canvasGo = new GameObject( CanvasName, typeof( Canvas ), typeof( CanvasScaler ) );
            canvasGo.transform.SetParent( transform, false );
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.matchWidthOrHeight = MatchWidthOrHeight;

            var root = canvasGo.transform;
            m_Score = MakeText( root, ScoreName, ScoreLayout );
            m_Headline = MakeText( root, HeadlineName, HeadlineLayout );
            m_Prompt = MakeText( root, PromptName, PromptLayout );
            m_Hint = MakeText( root, HintName, HintLayout );
            m_Best = MakeText( root, BestName, BestLayout );
        }

        /// <summary>
        /// タイトル表示.
        /// </summary>
        public void ShowTitle( int best )
        {
            m_Score.enabled = false;
            m_Headline.rectTransform.anchoredPosition = TitleHeadlinePosition;
            Show( m_Headline, TitleText );
            Show( m_Prompt, StartPromptText );
            Show( m_Hint, HowToPlayText );
            // 初回プレイ前（ベスト 0）はベストを表示しない
            m_Best.enabled = best > 0;
            if ( m_Best.enabled ) m_Best.SetText( BestFormat, best );
        }

        /// <summary>
        /// インゲーム表示.
        /// </summary>
        public void ShowPlaying()
        {
            m_Headline.enabled = m_Prompt.enabled = m_Hint.enabled = m_Best.enabled = false;
            SetScore( 0, false );
            m_Score.enabled = true;
        }

        /// <summary>
        /// ゲームオーバー表示.
        /// </summary>
        public void ShowGameOver( int best, bool newBest )
        {
            m_Headline.rectTransform.anchoredPosition = HeadlineLayout.Position;
            Show( m_Headline, newBest ? NewBestText : GameOverText );
            Show( m_Prompt, RetryPromptText );
            m_Hint.enabled = false;
            m_Best.enabled = true;
            m_Best.SetText( BestFormat, best );
        }

        /// <summary>
        /// スコアのセット.
        /// </summary>
        public void SetScore( int score, bool punch = true )
        {
            m_Score.SetText( ScoreFormat, score );
            if ( punch ) m_ScorePunch = 1f;
        }

        /// <summary>
        /// 色のセット.
        /// </summary>
        public void SetColor( Color color ) => m_Color = color;

        /// <summary>
        /// 遅延更新処理.
        /// </summary>
        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            m_ScorePunch = Mathf.MoveTowards( m_ScorePunch, 0f, dt * ScorePunchDecaySpeed );
            m_Score.transform.localScale = Vector3.one * ( 1f + ScorePunchScale * m_ScorePunch );

            m_Score.color = m_Headline.color = m_Color;
            m_Hint.color = m_Best.color = WithAlpha( m_Color, SubTextAlpha );
            // 「TAP TO ...」を点滅させて操作を促す（sin を 0〜1 に変換して最小〜1 の不透明度にする）
            float blink = 0.5f + 0.5f * Mathf.Sin( Time.unscaledTime * PromptBlinkSpeed );
            m_Prompt.color = WithAlpha( m_Color, Mathf.Lerp( PromptBlinkMinAlpha, 1f, blink ) );
        }

        private static Color WithAlpha( Color c, float a ) => new Color( c.r, c.g, c.b, a );

        private static void Show( TMP_Text text, string value )
        {
            text.enabled = !string.IsNullOrEmpty( value );
            if ( text.enabled ) text.text = value;
        }

        /// <summary>
        /// テキストの作成. フォントは TMP Settings の既定フォントが使われる.
        /// </summary>
        private static TextMeshProUGUI MakeText( Transform parent, string name, in TextLayout layout )
        {
            var go = new GameObject( name, typeof( RectTransform ), typeof( TextMeshProUGUI ) );
            go.transform.SetParent( parent, false );
            var rt = ( RectTransform )go.transform;
            rt.anchorMin = rt.anchorMax = layout.Anchor;
            rt.pivot = TextPivot;
            rt.anchoredPosition = layout.Position;
            rt.sizeDelta = new Vector2( TextWidth, layout.FontSize * TextHeightPerFontSize );

            var text = go.GetComponent<TextMeshProUGUI>();
            text.fontSize = layout.FontSize;
            text.fontStyle = layout.Style;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Overflow;
            text.lineSpacing = LineSpacing;
            text.raycastTarget = false;
            return text;
        }
    }
}
