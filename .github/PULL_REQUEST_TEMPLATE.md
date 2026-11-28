## 变更范围

- 关联设计/任务：`docs/features/<slug>/design.md`
- 目标：
- 非目标（明确不做）：

## 变更类型（勾选）

- [ ] 功能
- [ ] 缺陷修复
- [ ] 重构（无行为变化）
- [ ] 文档 / 规则 / CI
- [ ] 契约变更（事件 / DTO）
- [ ] 数据库迁移

## 影响面自检

- [ ] 改动仅限 `design.md` 声明的允许路径白名单
- [ ] 改动 `src/` 时已更新 `docs/features/<slug>/design.md`（或本 PR 标记 `no-design`）
- [ ] 未删改/弱化现有测试断言（如修改，请说明原因）
- [ ] 未放宽 `TreatWarningsAsErrors`、未移除中央包管理、未在项目文件写 `Version`
- [ ] 新增外部依赖：无 / 有（ADR 链接：______，许可证：______）
- [ ] 集成事件为加法变更；如有破坏性变更，已升级版本并保留旧绑定

## 验证证据（必须贴实际输出，不接受口头声明）

- [ ] `dotnet build YourSolution.slnx` → 期望 0 警告 0 错误
- [ ] `dotnet test YourSolution.slnx` → 期望全绿（含 Testcontainers e2e）
- [ ] `dotnet ef migrations has-pending-model-changes` ×2 → 期望 No changes（如涉及持久化）

```text
（粘贴命令与实际输出）
```
