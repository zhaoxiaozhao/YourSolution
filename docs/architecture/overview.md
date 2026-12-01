# 架构总览（多服务：Orders + Billing + FoodOrdering）

## 1. 目标

用**独立可部署服务**演示跨服务协作与多上下文隔离：

- Orders / Billing：Orders 负责订单、Billing 负责开票；不共享数据库、不进程内直调，只通过 `Contracts` 集成事件经 RabbitMQ 异步协作，事件发布用 Outbox 保证「业务落库」与「消息投递」的一致性。
- FoodOrdering（要吃饱订餐）：独立限界上下文，负责下单、计价（打包费/配送费/折扣项）与本人查询；本期无跨服务事件，不依赖 RabbitMQ。

## 2. 结构

```
src/BuildingBlocks/YourSolution.BuildingBlocks.Domain         # Entity/ValueObject/AggregateRoot/IDomainEvent/DomainException
src/BuildingBlocks/YourSolution.BuildingBlocks.Application    # 应用异常、ValidationBehavior、IIntegrationEventHandler
src/BuildingBlocks/YourSolution.BuildingBlocks.Api            # 全局异常 → ProblemDetails
src/BuildingBlocks/YourSolution.BuildingBlocks.Messaging      # RabbitMQ 发布端 / 消费基类 / MessagingOptions
src/BuildingBlocks/YourSolution.BuildingBlocks.Observability  # OpenTelemetry trace/metrics + JSON 日志

src/Modules/Orders/{Domain,Application,Infrastructure,Contracts}
src/Modules/Billing/{Domain,Application,Infrastructure,Contracts}
src/Modules/FoodOrdering/{Domain,Application,Infrastructure}   # 本期无 Contracts：无跨服务事件

src/Services/Orders.Api        # 宿主 A：组合 Orders，发布订单事件
src/Services/Billing.Api       # 宿主 B：组合 Billing，提供发票查询/作废 HTTP 接口
src/Services/Billing.Worker    # 宿主 C：消费订单事件并开票（无 HTTP）
src/Services/FoodOrdering.Api  # 宿主 D：组合 FoodOrdering，提供下单/本人查询
```

## 3. 依赖矩阵

| 程序集 | 可依赖 | 禁止依赖 |
|---|---|---|
| BuildingBlocks.Domain | 无 | 任何业务模块 |
| BuildingBlocks.Application | 无业务依赖 | 任何业务模块 |
| BuildingBlocks.Api | Domain/Application（技术） | 业务模块 |
| BuildingBlocks.Messaging | 无业务依赖 | 业务模块 |
| BuildingBlocks.Observability | OpenTelemetry（技术） | 业务模块 |
| `<M>.Domain` | BuildingBlocks.Domain | 本模块 Application/Infrastructure、其他模块、EF、Mediator、RabbitMQ |
| `<M>.Application` | 本模块 Domain/Contracts、BuildingBlocks、对方 Contracts | 本模块 Infrastructure、其他模块内部、EF |
| `<M>.Infrastructure` | 本模块 Application/Contracts、EF、Messaging | 宿主、其他模块内部 |
| `<M>.Contracts` | 仅纯 record / System.Text.Json | 任何框架（Mediator/EF/RabbitMQ）、任何模块内部 |
| `Orders.Api` | Orders 全部、BuildingBlocks | Billing 任一层 |
| `Billing.Api` | Billing 全部、Orders.Contracts、BuildingBlocks | Orders 的 Domain/Application/Infrastructure |
| `FoodOrdering.Api` | FoodOrdering 全部、BuildingBlocks | Orders/Billing 任一层 |
| `FoodOrdering.*` | 本模块内部、BuildingBlocks | 其他模块任一层（本期无 Contracts） |

以上由 `tests/YourSolution.ArchitectureTests` 逐条断言，违反即失败。

## 4. 请求与事件链路

```
POST http://localhost:5101/api/orders/{id}/submit
  └─ Mediator.Send(SubmitOrderCommand)
       ├─ ValidationBehavior
       ├─ SubmitOrderCommandHandler
       │    ├─ Order.Submit()                                  领域不变式
       │    ├─ outbox.Enqueue(OrderSubmittedIntegrationEvent)  同事务
       │    └─ OrdersDbContext.SaveChanges()
       └─ 进程内领域通知（日志）

OutboxDispatcher（Orders 服务后台，1s 轮询）
  └─ 读取 yoursolution_orders.outbox_messages
       └─ IEventBus.PublishAsync(eventType, payload)           topic exchange: yoursolution.events
            └─ publisher confirm 成功 → MarkProcessed()

RabbitMQ（exchange=yoursolution.events, routing=orders.order-submitted）
  └─ queue: billing.order-submitted
       └─ BillingEventConsumer（Billing.Worker 进程）
            └─ JsonSerializer.Deserialize<OrderSubmittedIntegrationEvent>
                 └─ IIntegrationEventHandler<OrderSubmittedIntegrationEvent>
                      ├─ 按 OrderId 查重（幂等）
                      ├─ Invoice.Issue(...)
                      └─ BillingDbContext.SaveChanges()
```

查询侧：`GET http://localhost:5102/api/invoices/by-order/{orderId}` 直接读 `billing.invoices`，不访问 Orders 数据。

FoodOrdering 下单链路（本期无消息中间件）：

```
POST http://localhost:5111/api/food-orders
  └─ Mediator.Send(CreateOrderCommand)
       ├─ ValidationBehavior（必填、单价>0、币种 CNY、手机号等）
       ├─ CreateOrderCommandHandler
       │    ├─ IOrderNoGenerator.Next()                         UTC + 6 位随机数
       │    ├─ Order.Create(...)                                不变式：单商家/金额/备注
       │    └─ FoodOrderingDbContext.SaveChanges()              订单 + 明细同事务
       └─ 进程内领域通知（日志）

GET http://localhost:5111/api/food-orders/{id}?userId=...
  └─ GetOrderQueryHandler：订单不存在或不属于该用户 → 404（不暴露存在性）
```

整条链路通过 W3C `traceparent` 串联：下单请求 → Outbox（持久化 `trace_parent`）→ 投递（Producer）→ 消费（Consumer）。在 Jaeger 中可看到同一条 trace 跨越三个服务。

## 5. 数据隔离

| 服务 | database | DbContext | schema | 迁移历史表 |
|---|---|---|---|---|
| Orders | `yoursolution_orders` | `OrdersDbContext` | `orders` | `orders.__ef_migrations_history` |
| Billing | `yoursolution_billing` | `BillingDbContext` | `billing` | `billing.__ef_migrations_history` |
| FoodOrdering | `yoursolution_foodordering` | `FoodOrderingDbContext` | `foodordering` | `foodordering.__ef_migrations_history` |

- 每个服务一个 database、一个 schema；连接串名 `OrdersDb` / `BillingDb` / `FoodOrderingDb`。
- `AddDbContext` 在 options 委托内延迟读取 `IConfiguration`，保证环境/测试覆盖的连接串生效。
- 禁止跨库外键与 join；跨服务数据只能来自契约事件或对方查询契约。
- Orders 的 `orders.outbox_messages` 与业务表同库，保证同事务写入。
- `outbox_messages` 额外保存 `trace_parent` / `trace_state`（可空），用于投递时续接原始链路。

## 6. 幂等与一致性

- 消费端幂等：`billing.invoices.order_id` 唯一索引 + 处理前查重。
- 投递失败：`retry_count` 累加，达到 5 次停止自动重试并保留 `error`；成功以 publisher confirm 为准。
- 消费失败：`nack(requeue:false)` 转入 `<queue>.dlq` 死信队列，人工/补偿处理。
- 语义为「至少一次」；消费端必须幂等。
- 运行时可用 `Messaging:ConsumerEnabled=false` 关闭消费（消费者启动即跳过，不连接 broker）。

## 7. 技术选型与许可

| 组件 | 版本 | 许可 |
|---|---|---|
| .NET | 10.0 | MIT |
| Mediator | 3.0.2 | MIT |
| FluentValidation | 12.2.0 | Apache-2.0 |
| EF Core + Npgsql | 10.0.15 / 10.0.4 | MIT / PostgreSQL |
| RabbitMQ.Client | 7.3.0 | Apache-2.0 |
| OpenTelemetry / Jaeger / Prometheus | 1.21.0 / 1.62.0 / 2.55.1 | Apache-2.0 |
| xUnit + Shouldly + NetArchTest | 2.9.3 / 4.3.0 / 1.3.2 | Apache-2.0 / BSD / MIT |
| Testcontainers (PostgreSql/RabbitMq) | 4.17.0 | MIT |

## 8. 部署与本地联调

- `docker compose up -d` 启动：postgres（5433，初始化三个库）、rabbitmq（5672 / 15672）、orders-api（5101）、billing-api（5102）、billing-worker（无端口）、foodordering-api（5111）。
- 容器内服务**不自动迁移**：首次启动后需对三个上下文执行 `dotnet ef database update`（appsettings 连接串默认指向 `localhost:5433`）；`docker/postgres/init` 只在空数据卷首次初始化时执行，旧卷需手动 `CREATE DATABASE` 或 `docker compose down -v` 重建。
- `billing-worker` 使用 `aspnet:10.0` 运行时镜像：`BuildingBlocks.Observability` 的 ASP.NET Core 仪表化需要 ASP.NET Core 共享框架。
- 本地直跑：先起 postgres/rabbitmq，再分别 `dotnet run --project src/Services/Orders.Api --urls http://localhost:5101`、`src/Services/Billing.Api --urls http://localhost:5102`、`src/Services/Billing.Worker` 与 `src/Services/FoodOrdering.Api --urls http://localhost:5111`。
- 消费在 `Billing.Worker` 独立进程中运行，`Billing.Api` 已不再注册消费者；二者共享 `yoursolution_billing` 库与队列 `billing.order-submitted`。
- 三个 API 暴露 Swagger UI（Swashbuckle）：`http://localhost:5101/swagger`、`http://localhost:5102/swagger`、`http://localhost:5111/swagger`。
- RabbitMQ 使用专用用户 `yoursolution/yoursolution`（`guest` 仅限 loopback，容器/跨主机连接会被拒）。
- 每个服务暴露 `/health`（含本服务 DbContext 检查）。
- 可观测性：`docker compose` 额外启动 Jaeger（UI 16686，OTLP 4317）与 Prometheus（9090）；三个 API 暴露 `/metrics`；服务日志为 JSON（含 TraceId/SpanId）。测试与不需要导出的环境可用 `Observability:Enabled=false` 关闭。

## 9. 测试策略

| 层级 | 项目 | 说明 |
|---|---|---|
| 领域 | Orders/Billing/FoodOrdering Domain.UnitTests | 聚合不变式 |
| 应用 | Orders/Billing/FoodOrdering Application.UnitTests | Handler 与事件消费者幂等、查询归属 |
| 架构 | ArchitectureTests | 层方向、服务宿主互不引用对方内部、BuildingBlocks 隔离 |
| 平台门禁 | ArchitectureTests.PlatformSeamTests、事件契约快照 | 外部 SDK 仅限接缝、源码约定、事件兼容性 |
| 服务接口 | Orders/Billing/FoodOrdering Api.FunctionalTests | 各自主链路 + 错误码；InMemory + 录制式 `IEventBus` |
| 可观测性 | Orders.Api.FunctionalTests/OutboxTraceContextTests | Outbox 持久化 W3C trace 上下文 |
| 跨服务 | EndToEndTests | Testcontainers：2×PostgreSQL + RabbitMQ，真实验证下单→开票 |

## 10. 演进边界

- 新增服务：复制 `Services/<Name>.Api` 宿主壳 + 复用对应 Module，新增消费者（队列 `<service>.<event>`）。
- 换消息中间件：仅替换 `BuildingBlocks.Messaging` 的 `IEventBus` 与消费基类实现，业务代码不变。
- 同步查询：新增查询契约（HTTP 客户端）替代跨库读取。
- 当前未实现：认证（userId 为请求参数接缝）、OTel Collector/采样/告警、日志聚合、API 版本化、消息重放工具、折扣/活动计算（FoodOrdering 仅留公式与 `discount_total` 字段）。
