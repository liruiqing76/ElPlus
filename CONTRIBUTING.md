# 贡献指南（CONTRIBUTING）

感谢关注 ElPlus！在动手之前，请先读完本文件。

## 动手前必读

1. **[AGENTS.md](AGENTS.md)**：所有开发的最高约束入口（「铁律」清单，违反即返工）。
2. **[docs/STANDARDS.md](docs/STANDARDS.md)**：完整规范（令牌、控件、命名、C# / XAML 风格、测试、Demo、依赖）。
3. **[docs/IMPROVEMENT-CHECKLIST.md](docs/IMPROVEMENT-CHECKLIST.md)**：当前改进方向与待办；想认领某项请先在 Issue 里说一声，避免撞车。

## 开发环境

- Windows + .NET 9 SDK（`net9.0-windows`）
- 在仓库根目录开发（唯一开发目录），不要往别处复制代码

## 常用命令

```powershell
dotnet build ElPlus.sln                                   # 必须 0 错误 0 警告
dotnet test tests\ElPlus.Tests\ElPlus.Tests.csproj        # WPF / Core 测试
dotnet test tests\ElPlus.WinForms.Tests\ElPlus.WinForms.Tests.csproj  # WinForms 测试（net9.0-windows + net48）
dotnet test tests\ElPlus.DiaryDemo.Tests\ElPlus.DiaryDemo.Tests.csproj  # DiaryDemo 测试
dotnet test tests\ElPlus.Mcp.Tests\ElPlus.Mcp.Tests.csproj  # MCP Server 测试
python -X utf8 -m unittest discover -s tests/ElPlus.Qt.Tests -t tests/ElPlus.Qt.Tests  # Qt（PySide6）测试
dotnet run  --project tools\ElPlus.IconGen -- assets\icons src\ElPlus.Wpf\Icons\ElIcons.g.cs
src\ElPlus.Demo\bin\Debug\net9.0-windows\ElPlus.Demo.exe --screenshot artifacts\shots
```

## 合并门槛（Definition of Done）

- [ ] `dotnet build ElPlus.sln`：0 error / 0 warning
- [ ] `dotnet test`：全部测试工程全部通过（`ElPlus.Tests` / `ElPlus.WinForms.Tests` 双 TFM / `ElPlus.DiaryDemo.Tests` / `ElPlus.Mcp.Tests`；守卫测试会拦截硬编码颜色、静态令牌引用、未注册样式、未成套的控件）；Qt 改动另跑 `tests/ElPlus.Qt.Tests`、QtCpp ctest 与 `tools/elqt_cpp_guard.py`
- [ ] 新 / 改控件：模板装载测试 + 至少 1 个行为测试 + Demo 示例 + 截图确认（深浅两套主题都看）
- [ ] 无 `TODO` / 调试输出 / 注释掉的死代码残留
- [ ] 公共 API 变更同步 XML 文档；破坏性变更登记到 `docs/STANDARDS.md` 末尾「变更记录」

## 提交信息

使用 Conventional Commits 风格，描述用中文：

```
feat(winforms): 新增 ElXxx 控件
fix(wpf): 修复 ElYyy 在 Z 场景的崩溃
docs: 更新 PARITY-AUDIT 基线
```

## 提交 PR

- PR 模板已内置合并门槛 checklist，逐项确认后再提交。
- CI（GitHub Actions）会对每个 PR 跑构建 + 全部 .NET 测试工程 + Qt Python 测试 + QtCpp 构建/测试/守卫，红灯需修复后才能合并。
- 大改动（新控件、令牌体系调整、破坏性变更）建议先开 Issue 讨论方案。

## 行为准则

保持友善、就事论事。对事不对人，欢迎指正，谢绝人身攻击。
