# 栈扩容 · Stack Expansion

Windows 版 Juno: New Origins / SimpleRockets 2 的栈预留调整工具。适合在载入、切换或卸载复杂载具时反复遇到栈溢出的玩家。

[下载 JunoStackPatch.exe](https://github.com/ElonMoosk/Juno-Stack-Expansion/releases/latest/download/JunoStackPatch.exe) · [发布记录与校验值](https://github.com/ElonMoosk/Juno-Stack-Expansion/releases/latest)

<img src="cover.png" alt="栈扩容 · Stack Expansion" width="100%">

## 如何使用

1. 完全退出游戏，打开工具。在窗口下半部核对游戏路径，点击路径可单独查看，或点“浏览”选择安装目录中的 `SimpleRockets2.exe`。
2. 左边显示当前预留，右边显示目标值。若当前值低于 16 MiB，可以从 16 MiB 开始。已经调过的用户可按需要逐档增加。选择数值本身不会写入文件。当前值与目标相同时，“备份并应用”按钮会变灰。
3. 点击“备份并应用”，看到验证通过后重新启动游戏，再试一次之前导致崩溃的操作。

![当前值与目标值](preview.png)

支持 16、32、64、128、256、512、1024 和 2048 MiB。这个数值是虚拟地址空间预留量。增加预留并不能保证提高帧率、消除所有闪退或支持特定数量的零件。若只有设计器反复打不开，可以先了解[崩溃恢复守护](https://github.com/ElonMoosk/JunoStackOverflowGuard)。

## 还原与更新

首次应用时，工具会在游戏目录创建 `SimpleRockets2.exe.juno-stack.bak`。关闭游戏后点“还原备份”，即可回到该备份记录的状态。若首次使用前已改过栈大小，备份会保留当时的值。

Steam 更新或验证文件可能会重置预留。如果工具报告备份不匹配，先在 Steam 中确认游戏已完成更新并验证文件，再把旧备份移出游戏目录，重新打开工具。不要用旧版可执行文件覆盖新版本。

仅支持兼容的 Windows x64 游戏程序，需要游戏目录写入权限。工具检查 PE32+ 格式、签名目录和校验和，只修改 `SizeOfStackReserve`，保留 `SizeOfStackCommit`。写入后会逐字节核对。工具未签名，源码可自行构建。

## English

Stack Expansion adjusts the stack reserve for compatible Windows x64 builds of Juno. It may help when loading or unloading complex designs repeatedly triggers a stack overflow. It cannot resolve every crash or guarantee a particular part count.

1. Exit Juno and [download the utility](https://github.com/ElonMoosk/Juno-Stack-Expansion/releases/latest/download/JunoStackPatch.exe). Check the detected Steam path or browse to `SimpleRockets2.exe`.
   Click the path to view it in full in a separate window.
2. Compare the current and target reserve. Start with 16 MiB if the current value is lower. Increase gradually if needed, up to 2048 MiB. The apply button stays disabled when both values match.
3. Choose **Back up & apply**, wait for verification and restart Juno. To undo, exit the game and choose **Restore**.

The first backup preserves any pre-existing changes. After a Steam update, verify game files and move a mismatched backup out of the game directory before applying again. Never overwrite a newer game build with an older executable. The tool requires write access and rejects unsupported binaries, including those with an embedded signature or a nonzero PE checksum.

## Build and test

Run `Build.cmd` with the Windows .NET Framework 4.x compiler installed. To test using a temporary copy, close the game and run the following in Command Prompt with your own executable path.

```bat
"%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /codepage:65001 /main:Tests /out:Tests.exe JunoStackPatch.cs Glass.cs Tests.cs
Tests.exe "path\to\SimpleRockets2.exe"
```

Unofficial community utility. No game files are distributed.
