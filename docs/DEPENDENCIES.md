# 运行组件

基础版只需 Windows x64 与 .NET Framework 4.8，编译使用系统的 Framework64 编译器。界面使用 WPF 和 Windows 字体。基础构建不需要联网、Git、Python 或 Node。打包脚本另需 Git。

表中的变量可在启动 Folio 前设为本机绝对路径。更改后重启。只使用来自可信来源的程序和依赖目录。

| 功能 | 环境变量 | 设置与验证环境 |
| --- | --- | --- |
| Orca 工作区 | `FOLIO_ORCA` | Orca CLI 可执行文件，默认尝试当前用户 Programs 下的 Orca 安装。需要支持 worktree 与 agent 命令，并在 Orca 中完成代理授权 |
| Node 测试、HTML 组装 | `FOLIO_NODE` | node.exe，默认尝试 Program Files 下的 Node.js。验证使用 Node 24 |
| 网页验收、HTML 组装 | `FOLIO_BROWSER` | Chrome 或 Edge 可执行文件，默认尝试系统常用安装位置 |
| HTML 组装与浏览器测试 | `FOLIO_PLAYWRIGHT` | 指向已安装的 playwright 包目录，含 package.json。验证使用 Playwright 1.62.1 |
| 短文、演示文稿 | `FOLIO_PYTHON` | Python 3.12 解释器。依赖见下方。分别需要可用的桌面版 Word 或 PowerPoint，并完成首次启动与激活 |
| Word 渲染 | `FOLIO_PDFTOPPM` | Poppler 的 pdftoppm.exe。程序调用 Word 导出 PDF，再逐页核对 |
| 项目构建 | 无 | 传统项目使用 Framework MSBuild，SDK 项目与解决方案需安装 .NET SDK，提前还原依赖 |

## 可选工具示例

以下命令会从软件包仓库下载依赖。先在源码根目录打开 PowerShell，确认要使用的 Python 与 Node 安装。仅设置当前终端及其子进程的变量。

```powershell
npm.cmd install --prefix .\out\web --ignore-scripts --no-audit --no-fund playwright@1.62.1
$env:FOLIO_NODE = (Get-Command node.exe).Source
$env:FOLIO_PLAYWRIGHT = (Resolve-Path .\out\web\node_modules\playwright).Path

py -3.12 -m venv .\out\paper
$env:FOLIO_PYTHON = (Resolve-Path .\out\paper\Scripts\python.exe).Path
& $env:FOLIO_PYTHON -m pip install python-docx==1.2.0 pypdf==6.10.0 lxml==6.1.1 Pillow==12.3.0
$env:FOLIO_PDFTOPPM = (Get-Command pdftoppm.exe).Source
.\build.ps1 -Browser -Office
.\out\Folio.exe
```

Office 自动化需要交互式桌面与合适的中英文字体。Word 使用 Microsoft YaHei，核对图使用 Arial Bold。Office 弹窗可能导致超时。模型需要按约定提供结构化数据，图文复核接口还需支持 JPEG 数据 URL。支持范围为新建短文、3 至 8 页文字型 PPT 和部分独立 HTML 作品。

## 素材与分发

`tools/Celestial.py` 与 `tools/MakeIcon.py` 从几何形状和程序纹理生成图片。在空目录中运行，输出到当前目录。验证环境使用 Pillow 12.3.0 和 NumPy 2.3.5。构建直接使用 assets 下的素材。

外部工具由使用者另行安装，便携包不附带这些运行时。Node.js、python-docx 使用 MIT 许可，Playwright 使用 Apache-2.0，NumPy、pypdf、lxml 使用 BSD 系列许可，Pillow 使用 HPND，Poppler 使用 GPL 系列许可。各组件、字体、商业软件与服务以相应发行版的许可和服务条款为准。
