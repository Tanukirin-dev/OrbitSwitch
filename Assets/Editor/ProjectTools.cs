using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace OrbitSwitch.EditorTools
{
    /// <summary>
    /// シーン生成と WebGL ビルドをワンクリック / CLI で行うためのエディタ拡張.
    /// CLI 例:
    ///   Unity.exe -batchmode -quit -projectPath . -executeMethod OrbitSwitch.EditorTools.ProjectTools.BuildWebGL
    /// </summary>
    public static class ProjectTools
    {
        // パス
        private const string ScenePath = "Assets/Scenes/Main.unity";
        private const string ResourcesFolder = "Assets/Resources/";
        private const string AssetExtension = ".asset";
        private const string ConfigPath = ResourcesFolder + GameConfig.ResourcePath + AssetExtension;
        private const string PaletteSetPath = ResourcesFolder + PaletteSet.ResourcePath + AssetExtension;
        private const string WebGLOutput = "docs";          // GitHub Pages の公開元（main ブランチの /docs）

        // メニュー
        private const string MenuRoot = "Orbit Switch/";
        private const string SetupSceneMenu = MenuRoot + "Setup Main Scene";
        private const string BuildWebGLMenu = MenuRoot + "Build WebGL (docs)";
        private const string ValidateConfigMenu = MenuRoot + "Validate Game Config";

        // シーンに置くオブジェクト
        private const string MainCameraName = "Main Camera";
        private const string MainCameraTag = "MainCamera";
        private const string GameObjectName = "Game";
        private static readonly Vector3 CameraPosition = new Vector3( 0f, 0f, -10f );

        // プレイヤー設定
        private const string ProductName = "Orbit Switch";
        private const int WebScreenWidth = 540;             // WebGL のキャンバスサイズ（縦画面）
        private const int WebScreenHeight = 960;

        // ログ
        private const string SceneCreatedLog = "[OrbitSwitch] Scene created: {0}";                     // {0} = シーンのパス
        private const string BuildResultLog = "[OrbitSwitch] WebGL build {0}: {1:F1} MB, {2}";         // {0} = 結果, {1} = サイズ, {2} = 時間
        private const string ConfigValidLog = "[OrbitSwitch] GameConfig: 問題ありません.";
        private const string ConfigErrorLog = "[OrbitSwitch] GameConfig: {0}";                         // {0} = エラー内容
        private const float BytesPerMegabyte = 1024f * 1024f;

        /// <summary>
        /// メインシーンを作り直し、設定データを割り当ててビルド設定に登録する.
        /// </summary>
        [MenuItem( SetupSceneMenu )]
        public static void SetupScene()
        {
            var scene = EditorSceneManager.NewScene( NewSceneSetup.EmptyScene, NewSceneMode.Single );

            var cameraGo = new GameObject( MainCameraName, typeof( Camera ), typeof( AudioListener ) ) { tag = MainCameraTag };
            var camera = cameraGo.GetComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.transform.position = CameraPosition;

            var game = new GameObject( GameObjectName, typeof( GameManager ) ).GetComponent<GameManager>();
            var serialized = new SerializedObject( game );
            // フィールド名は GameManager 側の nameof 定数を使い、リネームしても壊れないようにする
            serialized.FindProperty( GameManager.ConfigFieldName ).objectReferenceValue = GetOrCreateConfig();
            serialized.FindProperty( GameManager.PaletteSetFieldName ).objectReferenceValue = GetOrCreateAsset<PaletteSet>( PaletteSetPath );
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Directory.CreateDirectory( Path.GetDirectoryName( ScenePath )! );
            EditorSceneManager.SaveScene( scene, ScenePath );
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene( ScenePath, true ) };
            ApplyPlayerSettings();
            Debug.Log( string.Format( SceneCreatedLog, ScenePath ) );
        }

        /// <summary>
        /// GitHub Pages 用の WebGL を docs/ にビルドする.
        /// </summary>
        [MenuItem( BuildWebGLMenu )]
        public static void BuildWebGL()
        {
            if ( !File.Exists( ScenePath ) ) SetupScene();
            ApplyPlayerSettings();

            // GitHub Pages は Content-Encoding ヘッダを付けられないため、
            // Gzip 圧縮＋ローダー側での展開（decompression fallback）で配信サイズを抑える
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;

            // ハイパーカジュアルは初回ロードの速さが命なので、コードサイズを最優先で削る
            PlayerSettings.SetManagedStrippingLevel( NamedBuildTarget.WebGL, ManagedStrippingLevel.High );
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.SetIl2CppCodeGeneration( NamedBuildTarget.WebGL, Il2CppCodeGeneration.OptimizeSize );
            PlayerSettings.SetIl2CppCompilerConfiguration( NamedBuildTarget.WebGL, Il2CppCompilerConfiguration.Master );
            PlayerSettings.defaultWebScreenWidth = WebScreenWidth;
            PlayerSettings.defaultWebScreenHeight = WebScreenHeight;

            var report = BuildPipeline.BuildPlayer( new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = WebGLOutput,
                target = BuildTarget.WebGL,
                options = BuildOptions.None,
            } );

            var summary = report.summary;
            Debug.Log( string.Format( BuildResultLog, summary.result, summary.totalSize / BytesPerMegabyte, summary.totalTime ) );
            if ( Application.isBatchMode && summary.result != BuildResult.Succeeded ) EditorApplication.Exit( 1 );
        }

        /// <summary>
        /// GameConfig の検証結果を Console に出す.
        /// </summary>
        [MenuItem( ValidateConfigMenu )]
        public static void ValidateConfig()
        {
            var errors = GetOrCreateConfig().Validate();
            if ( errors.Count == 0 ) Debug.Log( ConfigValidLog );
            foreach ( var error in errors ) Debug.LogError( string.Format( ConfigErrorLog, error ) );
        }

        private static GameConfig GetOrCreateConfig() => GetOrCreateAsset<GameConfig>( ConfigPath );

        /// <summary>
        /// 既定値のデータアセットを用意する（既にあればそれを返す）.
        /// </summary>
        /// <typeparam name="T">ScriptableObject の型</typeparam>
        /// <param name="path">アセットのパス</param>
        /// <returns>アセット</returns>
        private static T GetOrCreateAsset<T>( string path ) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>( path );
            if ( asset != null ) return asset;

            Directory.CreateDirectory( Path.GetDirectoryName( path )! );
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset( asset, path );
            AssetDatabase.SaveAssets();
            return asset;
        }

        /// <summary>
        /// 製品名・画面の向きなどのプレイヤー設定.
        /// </summary>
        private static void ApplyPlayerSettings()
        {
            PlayerSettings.productName = ProductName;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.runInBackground = false;
        }
    }
}
