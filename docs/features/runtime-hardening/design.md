# 设计：运行时加固（Outbox 抢占 + 消费端幂等 ack）

> 非平凡任务开工前必须先填完本文件；模板位于 `docs/features/_template/`。

## 1. 目标

- 多副本部署时，`OutboxDispatcher` 用 `FOR UPDATE SKIP LOCKED` 抢占批次，同一消息只被一个副本领取投递。
- 消费端遇到数据库唯一键冲突（同一订单重复开票）时，按幂等成功处理并 ack，不再进死信队列。

## 2. 非目标（明确不做）

- 不引入 Redis / 分布式锁组件，不改消息中间件。
- 不改数据库 schema、不新增迁移、不改集成事件契约与 `TypeName`。
- 不改 API 行为与错误码；不重构 Outbox 的重试/死信语义。

## 3. 验收标准（可测）

- [ ] PostgreSQL 下 Outbox 抢占 SQL 包含 `FOR UPDATE SKIP LOCKED`（`ToQueryString()` 可断言）。
- [ ] 抢占、发布、`MarkProcessed()` 在同一显式事务内提交；非关系型提供程序（InMemory 测试）退化为普通查询且不加事务。
- [ ] 消费端仅在唯一索引 `ux_invoices_order_id` 冲突时翻译为 `DuplicateInvoiceException`，其它唯一冲突/非 Postgres 异常不被吞掉。
- [ ] `OrderSubmittedIntegrationEventHandler` 捕获 `DuplicateInvoiceException` 时正常返回（不抛、不重复写），消息被 ack。
- [ ] `dotnet build` 0 警告、`dotnet test` 全绿（含 e2e）、两个 DbContext 迁移无变化。

## 4. 允许改动路径（白名单）

- src/Modules/Orders/YourSolution.Orders.Infrastructure/Persistence/Outbox/
- src/Modules/Billing/YourSolution.Billing.Application/Exceptions/
- src/Modules/Billing/YourSolution.Billing.Application/EventHandlers/
- src/Modules/Billing/YourSolution.Billing.Infrastructure/Persistence/
- tests/YourSolution.Orders.Api.FunctionalTests/
- tests/YourSolution.Billing.Application.UnitTests/
- tests/YourSolution.Billing.Api.FunctionalTests/
- docs/features/runtime-hardening/
- docs/architecture/platform-roadmap.md
- .trae/rules/project_rules.md（仅 §6 措辞同步）

> 白名单外文件禁止改动；确需改动时先在任务中增加路径并说明原因。

## 5. 必须运行的验证

- [ ] `dotnet build YourSolution.slnx`（0 警告）
- [ ] `dotnet test YourSolution.slnx`（全绿，含 e2e）
- [ ] `dotnet ef migrations has-pending-model-changes` ×2（Orders / Billing，预期 No changes）
- [ ] 在交付说明/PR 中贴出以上命令的实际输出

## 6. 停止并提问的触发条件

- 需求存在歧义，或会改变现有契约/数据模型
- 需要新增 NuGet 或外部服务（ADR + 许可证检查）
- 需要改 schema/迁移，或改集成事件 `TypeName`
- 需要跨模块/跨服务引用内部实现
- 需要删除或弱化现有测试/规则
- 规则与代码出现冲突

## 7. 决策与 ADR

- 是否需要 ADR：否
- 依据：`docs/architecture/platform-roadmap.md` 第 5 项已固化「Postgres `FOR UPDATE SKIP LOCKED` / advisory lock」与「唯一键冲突视为幂等成功」，本次只是把约定落到代码与测试。
