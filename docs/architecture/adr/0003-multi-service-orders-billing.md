# ADR 0003：将 Orders/Billing 从模块化单体拆为两个可部署服务

- 状态：已接受
- 日期：2026-11-28
- 决策者：架构组
- 前置：ADR 0002（模块化单体承载 Orders 与 Billing）

## 背景

ADR 0002 的模块化单体已验证：模块边界靠编译期 + 架构测试保证，数据按 schema 隔离，跨模块事件走 Outbox。现在需要把部署形态推进到**独立服务**，验证「可分布式部署」下的跨服务协作，同时不改变领域代码的分层与依赖方向。

## 决策

1. 新增两个宿主服务：`src/Services/Orders.Api`、`src/Services/Billing.Api`，各自只组合本领域模块；删除旧的单宿主 `YourSolution.Api`。
2. 数据库隔离到**独立 database**：`yoursolution_orders`、`yoursolution_billing`；连接串名 `OrdersDb`、`BillingDb`，各自独立 DbContext / schema / 迁移历史表。
3. 引入 `BuildingBlocks.Messaging`（RabbitMQ.Client 7.x）：topic exchange `yoursolution.events`、持久化消息、publisher confirm、手动 ack、死信队列、自动重连。
4. `Contracts` **去框架化**：`IntegrationEvent` 与事件子类型改为纯 record（仅 `System.Text.Json`），不再实现 Mediator 的 `INotification`，也不再依赖 `Mediator.Abstractions`。
5. 发布端：`OutboxDispatcher` 从「进程内 Mediator 通知」改为「`IEventBus.PublishAsync` 发到 RabbitMQ」，**confirm 成功后才** `MarkProcessed()`。
6. 消费端：各服务继承 `RabbitMqEventConsumerBase`，按 routing key 绑定队列（`billing.order-submitted`），反序列化后分派给 `BuildingBlocks.Application.Messaging.IIntegrationEventHandler<TEvent>`；失败 `nack(requeue:false)` 入死信。
7. 新增运行时开关 `Messaging:ConsumerEnabled`，由消费者启动时读取（而非宿主注册期读取），保证配置覆盖生效。
8. 传统 CQRS 的 `AddMediator` 仍按服务各自注册，只含本服务 Application 程序集；因 Contract 去框架化，不再需要列入 Contracts。
9. 验证方式：新增 `tests/YourSolution.EndToEndTests`，用 Testcontainers 起 **2×PostgreSQL + RabbitMQ**，真实跑通「下单 → Outbox → RabbitMQ → 开票」。

## 备选方案

| 方案 | 放弃原因 |
|---|---|
| 保持模块化单体（ADR 0002） | 无法验证跨进程消息、独立库、独立伸缩与故障隔离 |
| 现在引入 API 网关 / 服务发现 / 分布式追踪 | 与当前演示规模不匹配，先聚焦核心链路 |
| Contracts 继续依赖 Mediator | 会把消息框架泄漏进跨服务契约，消费端被迫引入同一框架 |
| 用 Kafka 替代 RabbitMQ | 需要额外的分区/偏移管理；RabbitMQ 的 confirm + DLQ 更贴合当前需求 |

## 影响

- 正面：服务可独立部署/伸缩；数据库物理隔离；消息可靠性由 confirm + DLQ + 幂等共同保证；业务代码几乎不变（多数改动在 Infrastructure/宿主）。
- 负面：从「进程内最终一致」变为「跨进程至少一次投递」，必须依赖消费端幂等；本地联调需要 RabbitMQ；多出两个宿主与一个 Messaging 基座项目。
- 已知坑（复用前必看）：
  1. RabbitMQ `guest` 仅允许 loopback，容器/跨主机连接会被 `ACCESS_REFUSED`，必须使用专用用户（本项目 `yoursolution/yoursolution`）。
  2. `AddDbContext` 必须在 options 委托内延迟读取 `IConfiguration`，否则测试/环境覆盖的连接串不生效。
  3. `Messaging:ConsumerEnabled` 必须在消费者运行时读取，宿主注册期读取会错过 WebApplicationFactory 的配置覆盖。
- 需同步维护：`.trae/rules/project_rules.md`、`docs/architecture/overview.md`、`.trae/skills/{ef-migration,ddd-verify}`、架构与 e2e 测试、`docker-compose.yml`。

## 相关

- ADR 0001：经典 DDD 四层 + CQRS 基线。
- ADR 0002：模块化单体与 Outbox 初版。
