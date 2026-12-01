# ADR 0005：可观测性最小闭环（OpenTelemetry + Jaeger + Prometheus）

- 状态：已采纳
- 日期：2026-11-28

## 背景

拆成 `Orders.Api` / `Billing.Api` / `Billing.Worker` 后，一条业务链路横跨 HTTP、Outbox 后台投递、RabbitMQ 与 Worker。出问题时只能靠零散日志拼接，无法定位「下单后为什么没开票」。同时 Outbox 投递发生在请求之外，如果不显式持久化 trace 上下文，链路会在 Outbox 处断开。

## 决策

1. 新增 `BuildingBlocks.Observability`，统一接入 OpenTelemetry：
   - ASP.NET Core / HttpClient / EF Core 自动埋点；
   - 业务自定义 `ActivitySource`：`YourSolution.Messaging`；
   - OTLP 导出 trace/metrics 到 Jaeger；
   - API 暴露 Prometheus 文本端点 `/metrics`；
   - 日志改为 JSON 控制台，并启用 `ActivityTrackingOptions`（TraceId/SpanId/ParentId）。
2. 在 `orders.outbox_messages` 增加可空 `trace_parent` / `trace_state`：
   - 入队时记录 `Activity.Current`；
   - 投递时以该上下文为 parent 创建 span，再发布到 RabbitMQ。
3. Messaging 统一注入/提取 W3C `traceparent`：
   - 发布端 `ActivityKind.Producer`；
   - 消费端 `ActivityKind.Consumer`。
4. 测试通过 `Observability:Enabled=false` 关闭，避免无谓的网络导出与日志噪声。

## 备选方案

| 方案 | 未选择原因 |
|---|---|
| 只用日志 correlation id | 无法表达跨进程的层级与耗时，排障仍靠猜 |
| 商业 APM（Application Insights/Datadog） | 商业许可/成本，模板不适合默认绑定 |
| 立即引入 OTel Collector 集群 | 当前规模不需要；先直连 Jaeger，后续可无痛替换为 Collector |

## 影响

- 新增依赖：OpenTelemetry 1.21.0（Apache-2.0）、Jaeger 1.62.0（Apache-2.0）、Prometheus 2.55.1（Apache-2.0）。
- `orders.outbox_messages` 增加两个可空列（向后兼容）。
- 日志格式从文本变为 JSON；本地排障需按字段检索。
- 测试中关闭 OTel，生产/联调默认开启。
- Jaeger/Prometheus 只用于本地与联调；生产可替换为 Collector + Tempo/Grafana/Mimir，业务代码不变。

## 后续

- 采样策略（tail sampling）与告警规则由部署层决定。
- 如需日志聚合，可在 OTel Collector 中接入 Loki/ELK，不改业务代码。
- Outbox 多副本投递仍需 `FOR UPDATE SKIP LOCKED`（独立事项）。
