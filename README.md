# 键盘宏工具

一个 Windows 键盘连按工具。将源按键映射到目标按键，按住或按下源按键时，按设定的时间间隔不停触发目标按键。纯绿色单文件 EXE，无需安装任何依赖。

## 功能

- **按键映射**：将任意键盘按键或鼠标侧键/中键映射到另一个按键
- **连续触发**：按下源按键开始循环触发目标按键，再次按下停止
- **无缝切换**：循环运行中按下另一个映射的源按键，自动切换
- **全局热键**：一键开关监听状态，不影响正常使用
- **托盘运行**：关闭窗口时选择隐藏到系统托盘，后台持续运行
- **提示音反馈**：监听开/关、连按开始/结束/切换均有不同声音提示

## 使用方法

1. 双击 `KeyboardTool.exe` 启动
2. 设置**开关按键**（默认 F8）—— 用于开启/关闭按键监听
3. 点击 **+ 添加映射**，设置源按键和目标按键
4. 点击源/目标输入框，直接按下键盘按键或鼠标按键完成设置
5. 调整间隔时间（毫秒）
6. 按开关按键进入监听状态，然后按源按键开始连按

## 按键设置

点击输入框（变黄），然后按下想要设置的按键即可：

- **键盘**：支持所有按键，包括字母、数字、F 键、修饰键等
- **鼠标**：支持中键（滚轮按下）、侧键 4、侧键 5

设置成功后输入框变绿并显示按键名称。

## 配置文件

程序在同目录下自动生成 `config.json`，也可通过界面上的"保存配置"/"加载配置"按钮管理。

```json
{
  "ToggleKey": "F8",
  "Mappings": [
    { "SourceKey": "A", "TargetKey": "B", "IntervalMs": 100 },
    { "SourceKey": "C", "TargetKey": "D", "IntervalMs": 50 }
  ]
}
```

## 系统要求

- Windows 10 / 11 64 位
- 无需安装 .NET Runtime 或任何其他依赖

## 开发构建

```bash
# 开发编译
dotnet build -c Release

# 发布单文件 EXE 到 release 目录
dotnet publish -c Release -r win-x64 --self-contained true \
  -p:PublishSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:EnableCompressionInSingleFile=true \
  -o release
```
