<p align="center">
  <img src="../banner.jpg" alt="TslGameTrim" width="100%">
</p>

<p align="center">
  <a href="../../README.md">English</a> ·
  <a href="../../README.ru.md">Русский</a> ·
  <a href="uk.md">Українська</a> ·
  <a href="es.md">Español</a> ·
  <a href="pt.md">Português (Brasil)</a> ·
  <a href="de.md">Deutsch</a> ·
  <a href="fr.md">Français</a> ·
  <a href="pl.md">Polski</a> ·
  <a href="tr.md">Türkçe</a> ·
  <a href="ko.md">한국어</a> ·
  <a href="zh.md">简体中文</a> ·
  <b>日本語</b> ·
  <a href="vi.md">Tiếng Việt</a>
</p>

# TslGameTrim: PUBG 最適化

Windows 10 / 11 向けの無料オープンソース アプリ. 余分な TslGame プロセスがメモリに残り、高性能な PC でもカクつきの原因になることがあります。このアプリが自動で終了します。

<p align="center">
  <img src="ja.png" width="820" alt="TslGameTrim">
</p>

期待できる効果:

- **入力遅延を軽減.** マウスの反応が良くなります。
- **カクつきを軽減.** ゲームが固まりにくく、FPS の低下も減ります。

PC によって異なります。アプリの動作中と一時停止中で比べてみてください。

## インストール

**[TslGameTrim.exe をダウンロード](https://github.com/Artyom1337/TslGameTrim/releases/latest/download/TslGameTrim.exe)**

ファイルを開き、Windows が管理者権限を求めたら **はい** を押してください。ファイルは 1 つだけで、解凍は不要です。

1. ブラウザーに「一般的にダウンロードされていません」と表示されたら、**保存** または **保持** を選んでください。
2. 青い画面「Windows によって PC が保護されました」: **詳細情報** を押し、続けて **実行** を押してください。有料のデジタル署名がないために表示されます。
3. 管理者権限の確認: **はい** を押してください。
4. アプリの画面で **完了** を押して、あとは遊ぶだけです。

このウィンドウは閉じてもかまいません。アプリは時計の横に残り、動作を続けます。

## 仕組み

1. **ゲームを見つける.** 最も大きい TslGame.exe プロセスです。アプリが勝手に終了することは決してありません。
2. **余分なプロセスを見分ける.** 小さく、ウィンドウがなく、同じファイルから起動し、サイズが変わりません。
3. **少し待ってから終了する.** タスク マネージャーと同じように、Windows にプロセスの終了を依頼します。
4. **ゲームが動いているか確認する.** 1 分以内にゲームが終了した場合、次回の待ち時間を長くします。

## 質問と回答

**ゲームが落ちる、または起動しないときは？**<br>
設定で「慎重」モードを選んでください。ゲームの読み込みが終わるまで 2 分間待ちます。直らない場合は「一時停止」を押してゲームを起動してください。それでも起きるなら、原因はこのアプリではありません。

**これで BAN されることはありますか？**<br>
このプロセスの終了による BAN の事例は把握していません。ただし判断するのはゲームの開発元なので、保証はできません。

**誰がプロセスを終了したか、ゲームにわかりますか？**<br>
プロセスを終了するのは、タスク マネージャーの場合と同じく Windows です。ただし、アンチチートは TslGameTrim を含め、どのプログラムが動作し何をしているかを見ることができます。このアプリは自身を隠さず、ゲームのメモリやファイルにも触れません。

## プロジェクトを支援

<a href="https://app.lava.top/products/9632184a-2d1f-4216-9f99-16419bec3c95/51a44e8b-2345-4471-9d82-011fc63f6ef1?currency=USD"><img src="../cat.gif" width="90" alt="猫にごはんをあげる"></a>

[猫にごはんをあげる](https://app.lava.top/products/9632184a-2d1f-4216-9f99-16419bec3c95/51a44e8b-2345-4471-9d82-011fc63f6ef1?currency=USD)

---

設定、自分でビルドする方法などの詳細は[英語のページ](../../README.md)にあります。翻訳の間違いを見つけたら[お知らせください](https://github.com/Artyom1337/TslGameTrim/issues)。

これは非公式のアプリです。KRAFTON および PUBG Studios とは関係がなく、承認も受けていません。PUBG: BATTLEGROUNDS は KRAFTON, Inc. の商標です。アプリのライセンス: MIT。
