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
  <b>简体中文</b> ·
  <a href="ja.md">日本語</a> ·
  <a href="vi.md">Tiếng Việt</a>
</p>

# TslGameTrim: PUBG 优化

适用于 Windows 10 和 11 的免费开源程序. 内存中会残留一个多余的 TslGame 进程，即使是高配电脑也可能因此卡顿。本程序会自动将其关闭。

<p align="center">
  <img src="zh.png" width="820" alt="TslGameTrim">
</p>

可能带来的改善:

- **降低输入延迟.** 鼠标响应更灵敏。
- **减少卡顿.** 游戏更少卡住，掉帧更少。

这取决于您的电脑。请对比程序运行时和暂停时的游戏表现。

## 安装

**[下载 TslGameTrim.exe](https://github.com/Artyom1337/TslGameTrim/releases/latest/download/TslGameTrim.exe)**

打开文件，在 Windows 请求管理员权限时点击**是**。只有一个文件，无需解压。

1. 浏览器可能提示此文件不常下载：请选择**保留**。
2. 蓝色窗口“Windows 已保护你的电脑”：点击**更多信息**，然后点击**仍要运行**。出现此窗口是因为程序没有付费的数字签名。
3. 请求管理员权限：点击**是**。
4. 在程序窗口中点击**完成**，然后开始游戏即可。

可以关闭此窗口。程序会随游戏自动启动，完成后自行退出。

## 工作原理

1. **找到游戏.** 即占用内存最大的 TslGame.exe 进程。程序绝不会自行关闭它。
2. **识别多余进程.** 它很小，没有窗口，来自同一个文件，并且大小保持不变。
3. **等待片刻后将其关闭.** 程序请求 Windows 结束该进程，与任务管理器的做法相同。
4. **确认游戏仍在运行.** 如果游戏在一分钟内退出，下次的等待时间会更长。

## 问题与解答

**游戏崩溃或无法启动怎么办？**<br>
打开设置并选择“谨慎”模式：程序会等待 2 分钟，让游戏加载完成。仍然不行？请点击“暂停”后启动游戏：如果错误依旧，原因就不在本程序。

**这样做会被封号吗？**<br>
我们没有听说过因关闭此进程而被封号的情况。但最终由游戏开发商决定，因此无法保证。

**游戏能看出是谁关闭了进程吗？**<br>
进程由 Windows 结束，与任务管理器相同。但反作弊系统可以看到哪些程序正在运行以及它们在做什么，TslGameTrim 也不例外。本程序不会隐藏自己，也不会触碰游戏的内存和文件。

## 支持本项目

<a href="https://app.lava.top/products/9632184a-2d1f-4216-9f99-16419bec3c95/51a44e8b-2345-4471-9d82-011fc63f6ef1?currency=USD"><img src="../cat.gif" width="90" alt="喂喂我的猫"></a>

[喂喂我的猫](https://app.lava.top/products/9632184a-2d1f-4216-9f99-16419bec3c95/51a44e8b-2345-4471-9d82-011fc63f6ef1?currency=USD)

---

设置、自行编译及其他详情请看[英文页面](../../README.md)。发现翻译错误？[请告诉我们](https://github.com/Artyom1337/TslGameTrim/issues)。

这是非官方程序，与 KRAFTON 及 PUBG Studios 无关，也未获得其认可。PUBG: BATTLEGROUNDS 是 KRAFTON, Inc. 的商标。程序许可证：MIT。
