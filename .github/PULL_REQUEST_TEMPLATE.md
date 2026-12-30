<!-- 提交前请确认以下门槛全部满足（来自 AGENTS.md「合并门槛」） -->

## 变更说明

<!-- 一句话说清做了什么、为什么 -->

## 合并门槛（Definition of Done）

- [ ] `dotnet build ElPlus.sln`：0 error / 0 warning
- [ ] `dotnet test`：全部测试工程通过（WPF / WinForms 双 TFM / DiaryDemo / MCP）；Qt 改动另跑 Qt Python 与 QtCpp 测试/守卫
- [ ] 新 / 改控件：模板装载测试 + 行为测试 + Demo 示例 + 截图确认（深浅两套主题）
- [ ] 无 `TODO` / 调试输出 / 注释掉的死代码残留
- [ ] 公共 API 变更同步 XML 文档；破坏性变更已登记 `docs/STANDARDS.md` 变更记录
- [ ] 相关清单文档（BACKLOG / IMPROVEMENT-CHECKLIST / PARITY-AUDIT）已同步状态

## 对照清单文档

<!-- 如果本 PR 解决了 docs/IMPROVEMENT-CHECKLIST.md 或 BACKLOG 的某项，请写编号，如：P0-1 -->
