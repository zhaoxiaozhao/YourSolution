# 任务清单：<任务名>

> 对应设计：`docs/features/<slug>/design.md`。逐个任务完成即跑 `dotnet build`；全部完成后跑 `ddd-verify`。

- [ ] T1 <任务> — 验证：<命令 / 测试名>
- [ ] T2 <任务> — 验证：<命令 / 测试名>
- [ ] T3 文档/规则同步（如涉及契约或平台变更）— 验证：更新 `platform-roadmap.md`

## 完成定义（DoD）

- [ ] `design.md` 中的验收标准全部满足
- [ ] `dotnet build YourSolution.slnx` 零警告
- [ ] `dotnet test YourSolution.slnx` 全绿（含新增测试与 e2e）
- [ ] 两个 DbContext 迁移一致（如涉及持久化）
- [ ] 规则/契约/ADR 已同步
- [ ] 交付说明或 PR 中已贴出验证证据
