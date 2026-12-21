<p align="center">
  <img src="assets/icon.png" alt="HuanYi" width="84" height="84">
</p>
<h1 align="center">HuanYi（划词翻译）</h1>
<p align="center">Windows で選択したテキストを簡体字中国語に翻訳。画面上の文字認識やスクリーンショットへの書き込みも、すべて PC 内で行います。</p>
<p align="center"><strong>データはこの PC 内だけで処理されます。文字の選択、画面の取り込み、OCR、翻訳はオフラインで動作し、HuanYi が原文・画像・訳文をアップロードすることはありません。</strong></p>
<p align="center">
  <img src="assets/version.svg" alt="v1.9.2">
  <img src="assets/platform.svg" alt="Windows x64">
  <img src="assets/license.svg" alt="Source available · MIT + Commons Clause 1.0">
</p>
<p align="center"><a href="../README.md">简体中文</a> · <a href="README.en.md">English</a> · <a href="README.ar.md">العربية</a> · <a href="README.ja.md">日本語</a> · <a href="README.es.md">Español</a> · <a href="README.pt-BR.md">Português (Brasil)</a></p>

**[単体版 EXE](https://github.com/JackLumo/huanyi-translator/releases/download/v1.9.2/HuanYi-1.9.2-win-x64.exe)** ・ [一式 ZIP](https://github.com/JackLumo/huanyi-translator/releases/download/v1.9.2/HuanYi-1.9.2-win-x64.zip) ・ [ソース ZIP](https://github.com/JackLumo/huanyi-translator/releases/download/v1.9.2/HuanYi-1.9.2-source.zip) ・ [SHA-256](https://github.com/JackLumo/huanyi-translator/releases/download/v1.9.2/SHA256SUMS.txt) ・ [リリースノート](../CHANGELOG.md)

ブラウザーやチャット、文書で文字を選択してマウスのボタンを離すと、検出した言語と中国語訳が小さなウィンドウに表示されます。画像やスキャン文書の場合は画面上で範囲を指定します。認識と翻訳には PC の CPU を使います。アカウントもクラウド API も不要です。

<p align="center">
  <img src="assets/selection.png" width="47%" alt="中国語の文に含まれる英語と韓国語の対訳">
  <img src="assets/ocr.png" width="47%" alt="文字認識の結果とコピー・翻訳ボタン">
</p>
<p align="center">
  <img src="assets/annotation.png" width="94%" alt="矢印、枠、文字を追加したスクリーンショット">
</p>

画面は架空の例です。アプリの表示言語と翻訳先は簡体字中国語です。ページ上部のリンクで切り替わるのは説明書の言語です。

## 基本操作

操作例には架空のデータと中国語の画面を使用しています。各アニメーションはクリックすると拡大できます。

<table>
  <tr>
    <td width="50%" align="center" valign="top">
      <strong>選択した文字を翻訳</strong><br>
      <a href="assets/select.gif"><img src="assets/select.gif" alt="文字をドラッグし、マウスボタンを離して言語と訳文を確認します。" width="100%"></a><br>
      文字をドラッグし、マウスボタンを離して言語と訳文を確認します。
    </td>
    <td width="50%" align="center" valign="top">
      <strong>画面に書き込む · <kbd>Alt + A</kbd></strong><br>
      <a href="assets/capture.gif"><img src="assets/capture.gif" alt="サムネイルをクリックして矢印を描き、Esc でコピーして閉じます。" width="100%"></a><br>
      サムネイルをクリックして矢印を描き、Esc でコピーして閉じます。
    </td>
  </tr>
  <tr>
    <td width="50%" align="center" valign="top">
      <strong>画面の文字を認識 · <kbd>Alt + Q</kbd></strong><br>
      <a href="assets/ocr.gif"><img src="assets/ocr.gif" alt="文字を囲んで結果を確認し、「复制文字」でコピーします。" width="100%"></a><br>
      文字を囲んで結果を確認し、「复制文字」でコピーします。
    </td>
    <td width="50%" align="center" valign="top">
      <strong>画面を翻訳 · <kbd>Alt + Z</kbd></strong><br>
      <a href="assets/translate.gif"><img src="assets/translate.gif" alt="範囲を指定し、原文と簡体字中国語の訳文を見比べます。" width="100%"></a><br>
      範囲を指定し、原文と簡体字中国語の訳文を見比べます。
    </td>
  </tr>
</table>

| 操作 | 機能 | クリップボード |
| --- | --- | --- |
| ドラッグで選択、または単語をダブルクリック | ポインターの近くか固定位置に訳文を表示。原文も展開できます | 自動コピーなし |
| **Alt + A** | プレビューから矢印、枠、文字、マスキングを追加し、PNG として保存できます | 通常は元画像をすぐにコピーし、編集のたびに更新します |
| **Alt + Q** | 範囲内の文字を認識。「复制文字」でコピー、「翻译为中文」で翻訳 | コピー操作時のみ |
| **Alt + Z** | 範囲内の文字を読み取って翻訳 | 自動コピーなし |

中国語の中に外国語が少しだけ含まれる場合は、周りの中国語や URL、識別番号をできるだけ保ちます。たとえば `Pending` は「待处理」、`1시간 전` は「1 小时前」と表示されます。

### スクリーンショットの編集

通常の撮影では、範囲確定時に元画像がコピーされます。右下のサムネイルに約 0.3 秒マウスを置くと等倍で表示されます。大きな画像はマウスを動かして見たい部分を確認できます。クリックすると編集画面が開きます。

編集画面で **Esc** を押すと、入力中の文字や注釈を含む現在の画像をコピーして閉じます。先にコピーした OCR のテキストも画像で上書きされます。テキストを残すには「完成」をクリックしてください。

- ドラッグして矢印や枠を描きます。Shift を押しながら描くと正方形になり、矢印は 45 度刻みで方向を固定できます。描いた矢印の両端は後から動かせます。
- 「文字」を選んで画像をクリックし、文字を入力します。緑のハンドルで移動とサイズ変更ができます。Enter で確定、Shift + Enter で改行します。確定後も文字をドラッグして移動し、四隅をドラッグして拡大縮小できます。ダブルクリックで再編集します。
- 方向キーで微調整、Delete で削除、Ctrl + Z で元に戻し、Ctrl + Y でやり直します。画像は縦横比を保って表示されます。ホイールで拡大縮小し、スペースを押しながらドラッグして表示範囲を移動します。Ctrl + 1 で等倍、Ctrl + 0 で全体表示、Ctrl + S で元の解像度の PNG を保存します。
- [編集画面で文字を認識](assets/editor-ocr.png) · 「识别文字」をクリックするか Ctrl + Shift + O を押します。矢印や注釈を無視し、マスクを残して認識します。全文は「复制文字」、選択した部分だけなら「复制选中」でコピーします。

### Shift でコピー前に個人情報を隠す

ドラッグ中に **Shift** を押し続け、「隐私截图」と表示されてからマウスボタンを離します。右下のカードには元画像が表示されません。カードをクリックし、「马赛克」または **M** で隠したい範囲を少し広めに囲みます。すべて確認して **Esc** または「完成」でコピーします。このモードではマスクを付けるまで出力できません。破棄するには × を押します。

モザイクには原画像と無関係な不透明のタイルを使い、出力時に対象の画素を置き換えます。編集画面の OCR もその範囲を除外します。編集を取り消せるよう、元画像はメモリ内に残ります。

<details>
<summary>コピー前にマスクを付ける手順を見る</summary>

<img src="assets/redact.gif" width="960" alt="コピー前にマスクを付ける手順を見る">

</details>

> 通常の Alt + A では先に元画像がコピーされます。ほかのアプリが読み取った内容は後から取り消せません。Windows の履歴と端末間同期からコピーを除外するよう要求しますが、ほかのアプリがクリップボードを読み取ることはできます。 [安全性とプライバシー](../SECURITY.md)

### ショートカットの変更

通知領域の「译」をクリックし、該当するカードの「更改」を選びます。マウスでキーを選ぶか希望の組み合わせを押し、「保存」をクリックします。Ctrl と Alt の少なくとも一方に、英字、数字、F1～F11 のいずれかを組み合わせます。Shift も追加できます。競合時はマウスで選ぶと別のアプリを誤って起動せずに済みます。設定は即時に反映され、再起動後も保持されます。登録失敗時は元の設定のままです。初期値に戻すには「恢复默认」を押してから保存します。

<details>
<summary>ショートカットの変更</summary>

<img src="assets/shortcuts.png" width="488" alt="ショートカットの変更">

</details>

## インストール

Windows 10 バージョン 1809 以降または Windows 11 の x64 環境で、.NET Framework 4.8 と互換性のある [Visual C++ x64 ランタイム](https://learn.microsoft.com/ja-jp/cpp/windows/latest-supported-vc-redist)が必要です。モデルの容量は約 1.47 GB です。ダウンロードと展開に合わせて 4 GB 以上の空き容量を推奨します。

1. [リリース一覧](https://github.com/JackLumo/huanyi-translator/releases)からどちらか一方を選びます。**実行ファイルにはデジタル署名がありません。** PowerShell で `Get-FileHash .\HuanYi-1.9.2-win-x64.exe -Algorithm SHA256` を実行し、SHA256SUMS.txt の値と照合してください。ZIP の場合はファイル名を変更します。
2. 単体版 EXE は初回起動時に `%LOCALAPPDATA%\HuanYi\1.9.2` に展開されます。ZIP 版は書き込み可能な新しいフォルダーにすべて展開し、`离线组件` と同じ階層の `HuanYi.exe` を起動します。
3. 読み込みが終わったら、通知領域の「译」をクリックして例文を試せます。右クリックで一時停止、再開、画面の切り取り、終了ができます。訳文ウィンドウはタイトル部分をドラッグすると位置が固定され、ピンをクリックすると再びポインターに追従します。
4. 通知領域の「译」を右クリックし、「登录时自动启动」にチェックを入れると、現在の Windows アカウントでサインインしたときに自動で起動します。浮動ウィンドウや編集画面を閉じても常駐します。「退出」を選ぶと、次に手動で開くか再度サインインするまで終了します。

<p align="center"><img src="assets/trial.png" width="435" alt="通知領域から開けるサンプルとショートカット"></p>

## 更新とアンインストール

自動起動を有効にしている場合は、移動、更新、削除の前にチェックを外してください。更新後は新しいバージョンで再度有効にできます。

通知領域からアプリを終了し、新しいバージョンは別のフォルダーに展開します。設定を引き継ぐ場合は、以前の `离线组件` にある `常用短语.txt`、`专名对照.tsv`、`快捷键.ini` と `位置与选项.ini` だけをコピーします。削除するときは必要なデータをバックアップし、該当バージョンのフォルダー、ダウンロードファイル、単体版の展開先を削除します。別途保存した PNG は残ります。

## よくある質問

**選択しても反応しないことがあります。**

Chrome、AdsPower、Ego などでは、ページや部品によって選択範囲を取得できない場合があります。通知領域のメニューでハイライト部分の文字認識を有効にしてください。保護された画面や、すでに消えたツールチップは認識できないことがあります。まだ見えている文字には Alt + Z が使えます。

**誤認識や誤訳を減らすには？**

元の画面を拡大し、余計な背景を避けて一行全体を囲みます。漢字だけの短い日本語は中国語と判定される場合があります。金額、日時、否定表現は原文と照らし合わせてください。翻訳は 1 回につき UTF-16 で 4,000 コード単位までです。

**ショートカットが使えません。**

カードの見出しや通知領域のメニューからも起動できます。「已占用」が表示されたら「更改」で別のキーに変更してください。

**用語を登録できますか？**

終了後に[記入例](phrases.example.txt)を参考に `离线组件\常用短语.txt` を UTF-8 で保存し、再起動します。画面表示の定型句には独自の規則があり、文脈によって登録した訳語が使われない場合もあります。

**地名や固有名詞の訳語を固定できますか？**

アプリを終了し、`离线组件` フォルダーに UTF-8 の `专名对照.tsv` を作成します。1 行ごとに原語、中国語訳、言語名（省略可）をタブで区切って入力します。たとえば `North Station`、`北站`、`英语` を 3 列に分けます。再起動後は途中で改行された名前でも全体が一致すれば登録した訳語が使われます。部分一致には適用されません。リストはこのパソコン内にのみ保存されます。

## ソースからのビルド

Windows x64 の PowerShell でプロジェクトのルートから `.\tools\Build.ps1 -Test` を実行します。基本テストはオフラインで実行できます。[ビルドと配布手順](BUILD.md)、[ファイル構成](ARCHITECTURE.md)、[依存関係](DEPENDENCIES.md)もご覧ください。

## 連絡先と不具合報告

一般的な不具合は架空の例を使って [GitHub Issues](https://github.com/JackLumo/huanyi-translator/issues) にご報告ください。セキュリティやプライバシーに関する問題は [SECURITY.md](../SECURITY.md) を確認し、Telegram の [@YingYingUu](https://t.me/YingYingUu) に非公開でご連絡ください。

## ライセンスと商用利用

独自コードには [MIT + Commons Clause 1.0](../LICENSE) を適用し、**ソースを公開しています**。社内での業務利用は可能です。ソフトウェアの販売や、その機能が価値の全部または大部分を占める有償の製品・サービスの提供には別途許諾が必要です。第三者の構成要素には各自のライセンスが適用されます。商用ライセンスについては Telegram の [@YingYingUu](https://t.me/YingYingUu) にお問い合わせください。
