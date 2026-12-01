# 设计：可观测性最小闭环（OpenTelemetry）

> 非平凡任务开工前必须先填完本文件；模板位于 `docs/features/_template/`。

## 1. 目标

- 用 OpenTelemetry 打通「下单 → Outbox → RabbitMQ → Billing.Worker 开票」一条完整 trace。
- 两个 API 暴露 `/metrics`（Prometheus 文本），日志改为结构化 JSON 并自动携带 TraceId/SpanId。
- 本地 `docker compose` 提供 Jaeger（trace）与 Prometheus（metrics），不引入日志聚合平台。

## 2. 非目标（明确不做）

- 不引入 Kafka、OTel Collector 集群、Loki/ELK、告警规则、采样策略调优。
- 不做认证/授权，不改任何业务契约与事件 `TypeName`。
- 不改 Billing 数据库结构；仅给 Orders 的 `outbox_messages` 增加可空 trace 字段。

## 3. 验收标准（可测）

- [x] `dotnet build YourSolution.slnx` 0 警告 0 错误。
- [x] `dotnet test YourSolution.slnx` 全绿（含 Testcontainers e2e）。
- [x] Orders 库迁移新增 `trace_parent` / `trace_state` 可空列，两个 DbContext `has-pending-model-changes` 均为空。
- [x] `docker compose up -d` 后，Jaeger `http://localhost:16686` 能看到一条 trace：`orders-api` 请求 → Outbox 投递 → `billing-worker` 消费（已验证：单条 trace 8 个 span，覆盖 `POST /api/orders/{orderId}/submit` → `dispatch` → `publish` → `process`）。
- [x] `GET http://localhost:5101/metrics`、`GET http://localhost:5102/metrics` 返回 200 且包含 HTTP 请求指标。
- [x] 服务控制台日志为 JSON，包含 `TraceId`、`SpanId` 字段。

## 4. 允许改动路径（白名单）

- `Directory.Packages.props`
- `YourSolution.slnx`
- `src/BuildingBlocks/YourSolution.BuildingBlocks.Observability/**`（新增）
- `src/BuildingBlocks/YourSolution.BuildingBlocks.Messaging/**`
- `src/Modules/Orders/YourSolution.Orders.Infrastructure/**`（Outbox + 迁移）
- `src/Services/Orders.Api/**`、`src/Services/Billing.Api/**`、`src/Services/Billing.Worker/**`
- `tests/YourSolution.ArchitectureTests/**`、`tests/YourSolution.Orders.Api.FunctionalTests/**`、`tests/YourSolution.Billing.Api.FunctionalTests/**`、`tests/YourSolution.EndToEndTests/**`
- `docker-compose.yml`、`docker/prometheus/**`
- `docs/features/observability/**`、`docs/architecture/**`

## 5. 必须运行的验证

- [ ] `dotnet build YourSolution.slnx`（0 警告）
- [ ] `dotnet test YourSolution.slnx`（全绿，含 e2e）
- [ ] `dotnet ef migrations has-pending-model-changes` ×2（涉及持久化）
- [ ] 在交付说明/PR 中贴出以上命令的实际输出

## 6. 停止并提问的触发条件

- 需求存在歧义，或会改变现有契约/数据模型
- 需要新增 NuGet 或外部服务（ADR + 许可证检查）
- 需要改 schema/迁移，或改集成事件 `TypeName`
- 需要跨模块/跨服务引用内部实现
- 需要删除或弱化现有测试/规则
- 规则与代码出现冲突

## 7. 决策与 ADR

- 是否需要 ADR：是（新增 OpenTelemetry 依赖与 Jaeger/Prometheus 本地栈）
- ADR 链接：`docs/architecture/adr/0005-observability-opentelemetry.md`
