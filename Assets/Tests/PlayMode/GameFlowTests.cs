using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrbitSwitch.Tests
{
    /// <summary>
    /// タイトル → プレイ → ゲームオーバー → リトライ の一連の流れが
    /// 例外なく回ることを確認するスモークテスト。
    /// </summary>
    public sealed class GameFlowTests
    {
        private GameManager m_Game;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            PlayerPrefs.DeleteKey( "OrbitSwitch.BestScore" );
            m_Game = Object.FindAnyObjectByType<GameManager>();
            if ( m_Game == null ) m_Game = new GameObject( "Game" ).AddComponent<GameManager>();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            Object.Destroy( m_Game.gameObject );
            yield return null;
        }

        [UnityTest]
        public IEnumerator StartsAtTitleAndTapStartsGame()
        {
            Assert.AreEqual( GameState.Title, m_Game.State );

            yield return Tap();
            Assert.AreEqual( GameState.Playing, m_Game.State );
            Assert.AreEqual( 0, m_Game.Score );
        }

        [UnityTest]
        public IEnumerator IdlePlayerEventuallyHitsObstacleAndCanRetry()
        {
            yield return Tap();

            // 一切操作しなければ、いずれ内側軌道の障害物に当たるはず
            float timeout = Time.realtimeSinceStartup + 60f;
            Time.timeScale = 4f;
            yield return new WaitUntil( () => m_Game.State == GameState.GameOver || Time.realtimeSinceStartup > timeout );
            Assert.AreEqual( GameState.GameOver, m_Game.State, "60 秒以内にゲームオーバーにならなかった" );

            // 誤タップ防止のロック時間を過ぎてからリトライ
            yield return new WaitForSecondsRealtime( 0.7f );
            yield return Tap();
            Assert.AreEqual( GameState.Playing, m_Game.State );
            Assert.AreEqual( 0, m_Game.Score );
        }

        [Test]
        public void PolarConvertsDegreesToPosition()
        {
            var p = GameManager.Polar( 90f, 2f );
            Assert.AreEqual( 0f, p.x, 1e-4f );
            Assert.AreEqual( 2f, p.y, 1e-4f );
        }

        private static IEnumerator Tap()
        {
            // 不感時間（デバウンス）を確実に過ぎてからタップする
            yield return new WaitForSecondsRealtime( 0.1f );
            TapInput.Simulate();
            yield return null;
        }
    }
}
