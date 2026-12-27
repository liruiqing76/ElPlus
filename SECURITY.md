# 安全策略（SECURITY）

## 报告漏洞

如果你发现了安全漏洞，请**不要**在公开 Issue 里披露细节：

1. 使用 GitHub 的「Private vulnerability reporting」（仓库页 → Security → Report a vulnerability）私下报告；
2. 或通过仓库所有者的 GitHub 账号（@liruiqing76）私信联系。

请在报告中包含：受影响版本 / commit、复现步骤、影响评估、可能的修复思路。

## 响应约定

- 确认收到：3 个工作日内
- 初步评估与修复计划：14 个工作日内
- 修复发布后会同步在 Release 说明中致谢报告者（除非你希望匿名）

## 支持版本

| 版本 | 是否接收安全更新 |
|---|---|
| 1.x | 是 |
| 1.0 之前 | 否 |

## 范围说明

ElPlus 是纯客户端 UI 组件库，不处理网络协议或凭据存储。与安全相关的关注点主要是：

- 主题 JSON 导入导出（`ElThemeSerializer`）：主题 JSON 视为**可信输入**，其中 `styles` 会作为 WPF XAML 资源字典加载；`Deserialize` 已拒绝非相对 / 非 `pack://` URI，但请勿导入不可信来源的主题 JSON。
- 主题 / 令牌校验的原子性与异常契约。
- `OverlayManager` 与原生窗口模块的窗口生命周期管理。

欢迎就以上方面提供建议。
