using NUnit.Framework;
using UnityEngine;

namespace OrbitSwitch.Tests
{
    /// <summary>
    /// レベルデザインのデータが「避けようのない配置」を含まないことを保証するテスト。
    /// バランス調整で数値を変えたときの事故を CI / テスト実行で検出する。
    /// </summary>
    public sealed class GameConfigTests
    {
        [Test]
        public void ShippedConfigHasNoUnfairPatterns()
        {
            var config = Resources.Load<GameConfig>( GameConfig.ResourcePath );
            Assert.IsNotNull( config, "Resources/GameConfig.asset が見つからない" );
            CollectionAssert.IsEmpty( config.Validate() );
        }

        [Test]
        public void DetectsObstaclesBlockingBothOrbits()
        {
            var config = ScriptableObject.CreateInstance<GameConfig>();
            config.Patterns = new[]
            {
                new SpawnPattern( "Wall", 1f, 0f,
                    new SpawnEntry( ItemKind.Obstacle, 0f, false ),
                    new SpawnEntry( ItemKind.Obstacle, 5f, true ) ),
            };

            Assert.IsNotEmpty( config.Validate() );
            Object.DestroyImmediate( config );
        }

        [Test]
        public void DetectsSpawnIntervalTooShortForSpeed()
        {
            var config = ScriptableObject.CreateInstance<GameConfig>();
            config.SpawnIntervalRange = new Vector2( 0.8f, 0.15f );

            Assert.IsNotEmpty( config.Validate() );
            Object.DestroyImmediate( config );
        }

        [Test]
        public void LockedPatternIsNotPickedBeforeItsDifficulty()
        {
            var config = ScriptableObject.CreateInstance<GameConfig>();
            var early = new SpawnPattern( "Early", 1f, 0f, new SpawnEntry( ItemKind.Gem, 0f, false ) );
            var late = new SpawnPattern( "Late", 1000f, 0.5f, new SpawnEntry( ItemKind.Obstacle, 0f, false ) );
            config.Patterns = new[] { early, late };

            for ( int i = 0; i < 50; i++ ) Assert.AreSame( early, config.PickPattern( 0.2f ) );
            Object.DestroyImmediate( config );
        }
    }
}
