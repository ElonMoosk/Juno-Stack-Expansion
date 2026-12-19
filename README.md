# 栈扩容 · Stack Expansion

<img alt="栈扩容 Stack Expansion" src="cover.png" width="420">

![Windows utility](preview.png)

Windows x64 · Juno: New Origins / SimpleRockets 2 · Unofficial community tool

[下载一键工具 / Download JunoStackPatch.exe](https://github.com/ElonMoosk/Juno-Stack-Expansion/releases/latest/download/JunoStackPatch.exe)

## 使用

1. 完全退出游戏。运行 JunoStackPatch.exe，核对自动识别的 Steam 路径。也可以点“浏览”选择 SimpleRockets2.exe。
2. 建议从 16 MiB 开始。可选 16、32、64、128、256、512、1024、2048 MiB。已有受支持的设置会自动选中。点击“备份并应用”，等待回读验证。
3. 重新启动，加载同一载具，拖动视角、缩放并反复进入设计器。更大的预留值不保证更高帧率或固定零件上限。

首次安装在游戏目录创建 SimpleRockets2.exe.juno-stack.bak，后续保留它。“还原备份”恢复首次安装前的状态。如果此前已手动扩容，备份也会保留当时的设置。请勿与游戏更新或文件验证同时运行。

Steam 更新或验证游戏文件可能重置设置。若报告备份不匹配，先确认 Steam 已完成更新并验证游戏文件，再把旧备份移到其他目录，重新安装。切勿用旧版程序覆盖新版。目录需有写权限。安装器未签名，可审查源码后自行构建。

## 适用场景

在一次大型载具案例中，首次异常 0xC00000FD 的原生栈显示 PhysX 的 IncrementalAABBTree::releaseNode 连续出现 19,455 层。将主程序栈预留从 1 MiB 调至 16 MiB 后，29,664 件的完整载具通过加载测试。这个案例没有确定通用零件上限。仅有 StackOverflowException 日志不能证明是同一原因。无限递归、其他线程或其他类型的崩溃可能无法通过这个工具解决。

只修改 PE32+ 的 SizeOfStackReserve，保留 SizeOfStackCommit。预留虚拟地址空间，内存按需提交。工具检查文件格式、签名目录、校验和与同版本备份，用同目录临时文件替换后逐字节核对。不会修改 XML、模组或 UnityPlayer.dll。仅支持无嵌入签名、PE 校验和为零的兼容 Windows x64 游戏程序。

## English

Exit Juno, run the installer, verify the Steam path or browse to SimpleRockets2.exe, choose a stack reserve (16 to 2048 MiB, start with 16 MiB), click Back up & apply and restart the game. Restore returns to the first backup, including any pre-existing changes. After a game update, verify the installation in Steam and archive a mismatched old backup before patching again. Never restore an older game build over a newer one.

This offline tool raises the Windows executable stack reserve for deep, finite recursion such as a confirmed PhysX scene-query tree teardown overflow. It cannot correct infinite recursion or guarantee a part limit. It only supports compatible unsigned Windows x64 builds with zero PE checksum. No game files are distributed.

## Build & test

Windows x64 with .NET Framework 4.x and its C# compiler. Run Build.cmd to compile the unsigned GUI. No Python or BepInEx required. With Juno closed, compile the tests and pass the path to an original compatible executable. Tests operate on a temporary copy.

    "%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /codepage:65001 /main:Tests /out:Tests.exe JunoStackPatch.cs Glass.cs Tests.cs
    Tests.exe "path\to\SimpleRockets2.exe"

