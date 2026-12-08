# Orbit Switch

**ワンタップで軌道を切り替えて障害物を避ける、ハイパーカジュアルゲーム**（Unity / C#）

<!-- 公開後に URL を差し替える -->
▶ **プレイする（ブラウザ / スマホ対応）**: https://&lt;tanukirin-dev&gt;.github.io/OrbitSwitch/

<!-- プレイ動画の GIF を docs/media/demo.gif に置くと表示される -->
<!-- ![demo](docs/media/demo.gif) -->

## ゲーム概要

| 項目 | 内容 |
| --- | --- |
| ジャンル | ハイパーカジュアル（ワンタップ・反射系） |
| 操作 | タップ（クリック / スペースキー）のみ |
| 1プレイ | 約 20〜60 秒 |
| 対応 | WebGL（PC・スマホブラウザ）、縦画面 |
| エンジン | Unity 6（6000.3.11f1） |

中心の周りを回り続ける玉を、タップで**内側 ⇄ 外側の軌道**に切り替えます。
赤いブロックに当たるとゲームオーバー、ジェムを取る・ブロックをかわすとスコアが加算されます。
時間とともにスピードと出現頻度が上がり、15 点ごとに配色が変わります。

## ハイパーカジュアルとして意識した点

- **3 秒で理解できるルール**：操作はタップのみ。タイトル画面では自動デモで遊び方を見せる
- **即リトライ**：ゲームオーバーからワンタップで再開。誤タップ防止に 0.6 秒だけ入力をロック
- **手触り（ジュース）**：切り替え時の伸縮、残像、被弾時のスローモーション＋画面揺れ＋破片、ジェム連続取得で上がっていく効果音の音程、スコアのパンチ表示
- **理不尽さの排除**：1 回の出現で障害物は最大 1 つに制限し、両方の軌道が同時に塞がる「避けられない配置」を作らない
- **難易度カーブ**：60 秒かけて回転速度（110→230 度/秒）と出現間隔（0.8→0.4 秒）を上げる

## バランス調整・レベルデザイン

数値と出現パターンはすべて ScriptableObject（[GameConfig.cs](Assets/Scripts/Game/GameConfig.cs) / `Assets/Resources/GameConfig.asset`）に分離しており、コードを触らずに Inspector から調整できます。再生中に変更するとその場で反映されます。

- **配色も別アセットに分離**（[PaletteSet.cs](Assets/Scripts/Core/PaletteSet.cs) / `Assets/Resources/PaletteSet.asset`）：数値調整（プランナー）と配色（デザイナー）を別ファイルにし、同時に編集しても衝突しないようにしている
- **難易度カーブ**：経過時間 → 難易度を `AnimationCurve` で描き、速度・出現間隔はその難易度で補間
- **出現パターンをデータで定義**：パターンごとに重み・解禁される難易度・アイテムの並び（種類／角度オフセット／反対側の軌道か）を設定
- **理不尽な配置の自動検出**：軌道の異なる障害物どうしの角度差から「切り替えのタップが間に合う時間」を計算し、基準（0.05 秒）を下回る設定は Inspector 上で警告。パターン内だけでなく、連続する出現の最悪ケースも全難易度で検証する。同じ検証を自動テストでも実行し、調整ミスによる事故を防ぐ

## 技術的なポイント

- **アセットレス**：スプライト（円・角丸四角・リング・グロー）も効果音も実行時にコードで生成。用意した画像・音声ファイルは 0 で、使っているアセットは TextMeshPro の既定フォントのみ（[SpriteFactory.cs](Assets/Scripts/Core/SpriteFactory.cs) / [SoundManager.cs](Assets/Scripts/Core/SoundManager.cs)）
- **軽量な WebGL ビルド**：Gzip 圧縮＋ブラウザ側での展開（GitHub Pages でもそのまま動作）、コードの強いストリッピング、IL2CPP のサイズ優先設定で、配信サイズ約 9MB
- **シーンはコンポーネント 1 つだけ**：ワールド・UI・演出はすべて `GameManager` が組み立てる。シーン・プレハブのマージ衝突が起きない構成
- **GC を出さないプレイ中処理**：障害物・ジェムは `UnityEngine.Pool.ObjectPool`、パーティクルは自前のプールで使い回す
- **物理エンジン不使用**：円軌道上の当たり判定は距離の二乗比較だけで行い、通過判定は角度差（`Mathf.DeltaAngle`）で行う
- **入力**：Input System でタッチ・マウス・キーボードを共通のタップとして扱い、ブラウザがタッチ後に発行する疑似マウスイベントによる二重入力を防ぐ（[TapInput.cs](Assets/Scripts/Core/TapInput.cs)）
- **UI**：TextMeshPro で描画し、スコアのパンチ演出で拡大してもボケない。スコア更新は `SetText` で GC を出さない
- **設定データは読み取り専用**：ScriptableObject の値は `[SerializeField] private` ＋ getter で公開し、コードから書き換えられないようにしている（エディタ上でアセット自体が書き換わる事故を防ぐ）
- **コード規約**：`.editorconfig` で書式を統一。メンバ変数は `m_` 接頭辞、アクセス修飾子は省略しない、文字列や調整用の数値はメソッド内に直接書かずに名前付きの定数にする。描画順は [SortingOrders.cs](Assets/Scripts/Core/SortingOrders.cs) に集約
- **自動テスト**：Unity Test Framework で「タイトル → プレイ → ゲームオーバー → リトライ」の流れと、レベルデザインデータの公平性を検証（[Tests/PlayMode](Assets/Tests/PlayMode)）
- **ワンコマンドビルド**：メニュー `Orbit Switch > Build WebGL (docs)` または CLI で、GitHub Pages 用の WebGL を `docs/` に出力（[ProjectTools.cs](Assets/Editor/ProjectTools.cs)）

## ディレクトリ構成

```
Assets/
├─ Scripts/
│  ├─ Core/   … 汎用部品（スプライト生成・効果音・入力・演出・配色・描画順）
│  └─ Game/   … ゲーム固有（進行管理・プレイヤー・障害物/ジェム・UI）
├─ Editor/    … シーン生成・WebGL ビルドのエディタ拡張
├─ Resources/GameConfig.asset … バランス・出現パターンのデータ
├─ Resources/PaletteSet.asset … 配色のデータ
├─ Tests/     … PlayMode テスト
└─ Scenes/Main.unity
docs/         … WebGL ビルド出力（GitHub Pages の公開元）
```

## ビルド・実行

Unity 6000.3.11f1 で開き、`Assets/Scenes/Main.unity` を再生すると遊べます。

```bash
# テスト
Unity.exe -batchmode -projectPath . -runTests -testPlatform PlayMode -testResults results.xml

# WebGL ビルド（Unity Hub で「Web Build Support」モジュールの追加が必要）
Unity.exe -batchmode -quit -projectPath . -executeMethod OrbitSwitch.EditorTools.ProjectTools.BuildWebGL
```
