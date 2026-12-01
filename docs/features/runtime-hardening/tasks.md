# 任务清单：运行时加固（Outbox 抢占 + 消费端幂等 ack）

> 对应设计：`docs/features/runtime-hardening/design.md`。逐个任务完成即跑 `dotnet build`；全部完成后跑 `ddd-verify`。

- [x] T1 新增 `OutboxClaimQuery`：Npgsql 走 `FOR UPDATE SKIP LOCKED`，其它提供程序退化为 LINQ — 验证：`OutboxClaimQueryTests`
- [x] T2 `OutboxDispatcher` 用显式事务包住抢占 + 发布 + 标记，避免多副本重复投递 — 验证：`OrderEndpointsTests` + e2e
- [x] T3 `InvoiceUniqueConstraint` 识别 `ux_invoices_order_id` 冲突，`BillingDbContext` 翻译为 `DuplicateInvoiceException` — 验证：`InvoiceUniqueConstraintTests`
- [x] T4 `OrderSubmittedIntegrationEventHandler` 捕获 `DuplicateInvoiceException` 按幂等成功返回 — 验证：`OrderSubmittedIntegrationEventHandlerTests`
- [x] T5 文档/规则同步（§6 措辞、platform-roadmap 第 5 项）— 验证：更新 `platform-roadmap.md`

## 完成定义（DoD）

- [x] `design.md` 中的验收标准全部满足
- [x] `dotnet build YourSolution.slnx` 零警告（0 警告 0 错误）
- [x] `dotnet test YourSolution.slnx` 全绿（56 通过，含新增测试与 e2e）
- [x] 两个 DbContext 迁移一致（均 `No changes`）
- [x] 规则/契约/ADR 已同步
- [x] 交付说明或 PR 中已贴出验证证据
