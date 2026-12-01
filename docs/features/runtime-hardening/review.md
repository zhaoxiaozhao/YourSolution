# 代码审查：运行时加固（Outbox 抢占 + 消费端幂等 ack）

## 结论：通过

审查范围：`feature/runtime-hardening` 分支未提交改动（`git status` / `git diff`）。

证据：本机 `dotnet build YourSolution.slnx` 0 警告 0 错误；`dotnet test YourSolution.slnx` 56 通过（含 e2e）；两个 DbContext `has-pending-model-changes` 均为 `No changes`。

## 阻断项（必须修）

无。

## 建议项（可后续）

1. `src/Modules/Orders/YourSolution.Orders.Infrastructure/Persistence/Outbox/OutboxClaimQuery.cs:16` — `Claimable` 返回 `IQueryable`，若后续有人在其上追加 `.Take()`/`.Where()`，EF 会把 `FOR UPDATE SKIP LOCKED` 包进子查询导致 PostgreSQL 报错。建议改为直接物化的 `ClaimAsync(...)`（或在注释中明确“禁止再组合”），降低误用成本。
2. `src/Modules/Billing/YourSolution.Billing.Infrastructure/Persistence/BillingDbContext.cs:17` — “唯一键冲突 → `DuplicateInvoiceException`”的翻译只测了谓词 `InvoiceUniqueConstraint`，未覆盖翻译链本身。建议后续在 e2e（真实 PostgreSQL）补一条并发重复消息用例，断言只产生一张发票且无死信。

## 已确认良好

- 分层方向正确：`DuplicateInvoiceException` 定义在 Application，由 Infrastructure 翻译抛出，Handler 只做编排，无 `DbContext` 泄漏到 Application。
- Outbox 使用 `FromSql(FormattableString)` 参数化 `maxRetryCount` / `batchSize`，无拼接注入面；`FOR UPDATE SKIP LOCKED` 只在 Npgsql 下启用，InMemory 测试退化为普通查询。
- 抢占、发布、`MarkProcessed()` 同一显式事务提交，非关系型提供程序不加事务，行为与既有测试兼容。
- 唯一键冲突识别严格限定 `ux_invoices_order_id`，其它唯一冲突与非 Postgres 异常照常抛出，未扩大吞异常范围。
- 新增测试覆盖：抢占 SQL 生成、InMemory 退化、谓词三种分支、Handler 幂等 ack。
- 改动路径均落在 `docs/features/runtime-hardening/design.md` 白名单内；未删除或弱化任何既有测试与架构门禁。
