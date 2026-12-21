# WeMask

**分享聊天截图前，先把头像、昵称和联系方式遮起来。** Windows 单文件工具，截图在本机处理，无需登录。

[下载 Windows x64 版](https://github.com/Formxlity/WeMask/releases/latest/download/WeMask.exe) · [版本说明与校验值](https://github.com/Formxlity/WeMask/releases) · [English](README.en.md)

![WeMask 编辑界面，左边是群聊示例，右边可选择需要遮挡的内容](docs/preview.png)

## 先试一张

打开 WeMask.exe 就能看到一张虚构的群聊。按住空格可查看原图，松开恢复遮挡。试试关闭「电子邮箱」再打开，看看右侧计数与画面的变化。

| 模拟群聊原图 | 本机导出的 PNG |
| :--: | :--: |
| ![模拟群聊原图](docs/sample.png) | ![头像、昵称、群名、号码和邮箱已遮挡](docs/masked.png) |

## 处理自己的截图

1. 按 **Ctrl + V** 粘贴截图，或拖入一张 PNG、JPG、BMP 图片。
2. 核对头像、昵称与群名、长号码、邮箱四类遮挡。点击底部百分比可以查看原始大小。
3. 在漏掉的位置拖动鼠标补码。右键点击色块可以移除它。**Ctrl + Z / Y** 可撤销或重做框选、移除操作。
4. **检查所有敏感信息**，再按 **Ctrl + C** 复制结果，或 **Ctrl + S** 另存为 PNG。切换图片会丢弃当前编辑。

## 使用边界

- 这是一个独立的截图编辑器，不连接微信，不读取聊天数据库，不后台监听剪贴板。只有主动粘贴才读取剪贴板图片。
- 使用 Windows OCR 识别文字，根据两侧的近方形区域、文字位置和颜色分布推测头像与昵称。建议先裁出纯聊天区域。
- **自动识别可能漏掉或误遮内容**，尤其是长截图、复杂壁纸、低清文字、转发卡片和非标准布局。地址、人脸、二维码等请手动检查。未安装可用 OCR 语言时仍可手动框选。
- 导出时用完全不透明的斜纹色块覆盖选区，生成新的图片。原始文件、系统剪贴板历史和其他应用留存的副本仍可能包含原图。
- 当前一次处理一张静态图片，限制为 2400 万像素、单边不超过 20000 像素。透明文件在预览时会合成到背景上，建议输入普通不透明截图。
- 试用版面向 Windows 10/11 x64、.NET Framework 4.8 和系统 OCR，推荐安装简体中文文字识别组件。发行程序未做代码签名。

## 从源码构建

在仓库根目录打开 64 位 PowerShell，运行以下命令。构建脚本使用 Windows 自带的 .NET Framework C# 编译器和系统 WinMetadata。

```powershell
.\build.ps1
.\build.ps1 -Test
```

生成的程序位于 `bin\WeMask.exe`。测试会重新生成 `docs/` 下的演示图，使用合成截图检查不同尺寸、反色、敏感字段的位置、导出尺寸与遮挡像素。测试基准使用简体中文 OCR，结果可能随系统组件版本变化。

| 文件 | 功能 |
| --- | --- |
| [Detector.cs](src/Detector.cs) | 推测头像和昵称的位置，匹配号码与邮箱，绘制遮挡 |
| [ReadText.cs](src/ReadText.cs) | 调用 Windows 本地 OCR |
| [App.cs](src/App.cs) 和 [Window.xaml](src/Window.xaml) | 编辑器界面、快捷键、剪贴板与导出 |
| [Sample.cs](src/Sample.cs) 和 [Tests.cs](tests/Tests.cs) | 生成模拟群聊并验证结果 |

欢迎在 [Issues](https://github.com/Formxlity/WeMask/issues) 反馈误识别。请使用虚构内容复现，避免上传私人聊天记录。
