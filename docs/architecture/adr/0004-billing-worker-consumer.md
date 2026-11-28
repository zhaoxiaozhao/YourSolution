# ADR 0004：将订单事件消费者从 Billing.Api 抽到独立 Billing.Worker

- 状态：已接受
- 日期：2026-11-28
- 决策者：架构组
- 前置：ADR 0003（Orders/Billing 拆为两个可部署服务）

## 背景

ADR 0003 起步时把 `BillingEventConsumer` 作为 `BackgroundService` 挂在 `Billing.Api` 进程内（co-located consumer）。这对小规模是合理的，但会让 HTTP 与消息消费共用生命周期与资源：扩 API 副本会同时扩消费者、消费积压可能影响 API 延迟、发布节奏耦合，且 `/health` 无法反映消费者状态。

## 决策

1. 新增第三个宿主 `src/Services/Billing.Worker`（.NET Worker Service，无 HTTP），只负责消费订单事件并开票。
2. `BillingEventConsumer` 从 `Billing.Api/Consumers` 迁到 `Billing.Worker/Consumers`；`Billing.Api` 不再注册任何 `IHostedService` 消费者。
3. Worker 复用同一套模块：`AddBillingModule` + `AddRabbitMqMessaging`，连接同一个 `yoursolution_billing` 库、订阅同一个队列 `billing.order-submitted`。
4. 暴露 `BillingWorkerHost.Build(args, overrides)`，让 e2e 能在进程内启动与生产完全一致的 Worker 装配（注入 Testcontainers 的连接串与 RabbitMQ 端口）。
5. 运维：`docker-compose` 新增 `billing-worker`（无端口）；新增 `docker/billing-worker.Dockerfile`（基于 `dotnet/runtime`）。
6. 架构测试新增：Worker 只可依赖 Billing 模块 + Orders.Contracts，禁止引用 Orders 内部；Infrastructure/BuildingBlocks 不得反向依赖 Worker。

## 备选方案

| 方案 | 放弃原因 |
|---|---|
| 消费者继续留在 Billing.Api | HTTP 与消费耦合伸缩/发布/资源，故障隔离差 |
| 按副本分角色（部分副本只消费） | 依赖 `Messaging:ConsumerEnabled` 编排，不如独立进程清晰 |
| Sidecar / KEDA 平台化 | 需要 Kubernetes，超出当前模板范围 |
| Serverless 队列触发 | 本地调试与冷启动成本高，与模板自托管目标不符 |

## 影响

- 正面：API 与消费可独立伸缩与发布；`billing-api` 保持无状态；Worker 可单独观测/重启；e2e 仍验证真实的两进程消费链路。
- 负面：部署单元由 3 增至 4（含 postgres/rabbitmq 之外）；本地跑全链路需额外启动 Worker。
- 保留：`Messaging:ConsumerEnabled` 运行时开关仍有效，Worker 可用它快速停用消费。
- 需同步维护：`.trae/rules/project_rules.md`、`docs/architecture/overview.md`、`docker-compose.yml`、架构与 e2e 测试、`ddd-verify` 技能。

## 相关

- ADR 0003：多服务拆分与 RabbitMQ/Outbox。
