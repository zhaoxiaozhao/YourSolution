# 任务清单：可观测性最小闭环

> 对应设计：`docs/features/observability/design.md`。逐个任务完成即跑 `dotnet build`；全部完成后跑 `ddd-verify`。

- [x] T1 新增 `BuildingBlocks.Observability` 项目与包（OTel/Jaeger/Prometheus）— 验证：`dotnet build`
- [x] T2 Messaging 注入/提取 W3C `traceparent`，发布与消费各建 span — 验证：`dotnet build` + e2e
- [x] T3 Outbox 增加 `trace_parent`/`trace_state`（可空）+ 迁移；投递时续接 trace — 验证：`has-pending-model-changes`
- [x] T4 两个 API 暴露 `/metrics`；三个宿主启用 JSON 日志 — 验证：`/metrics` 200、日志含 TraceId
- [x] T5 compose 增加 Jaeger + Prometheus，服务注入 OTLP 端点 — 验证：`docker compose up -d`
- [x] T6 测试：trace 上下文字段单测 + 现有回归（测试中关闭 OTel 避免网络噪声）— 验证：`dotnet test`
- [x] T7 文档/ADR/路线图同步 — 验证：`docs/architecture/platform-roadmap.md` 状态更新

## 完成定义（DoD）

- [ ] `design.md` 中的验收标准全部满足（Jaeger 手动联调待确认）
- [x] `dotnet build YourSolution.slnx` 零警告
- [x] `dotnet test YourSolution.slnx` 全绿（含新增测试与 e2e）
- [x] 两个 DbContext 迁移一致（如涉及持久化）
- [x] 规则/契约/ADR 已同步
- [ ] 交付说明或 PR 中已贴出验证证据
