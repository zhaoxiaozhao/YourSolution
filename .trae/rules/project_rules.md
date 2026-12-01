# DDD 多服务项目规则（常驻上下文）

> 权威顺序：可执行测试 > 本文件 > `.trae/skills/*` > `docs/*`。流程细节见 skills，硬约束以本文件与测试为准。

## 1. 项目定位与技术栈

- 架构：两个**独立可部署服务** `Orders.Api`、`Billing.Api`；每个服务内保持经典 DDD 四层 + 轻量 CQRS；服务间只用 `Contracts` 集成事件协作。
- 框架：net10.0（`global.json` 锁定 SDK 10.0.400-preview），`nullable` 开启，`TreatWarningsAsErrors=true`。
- 进程内消息：`Mediator` 3.0.2（MIT，源生成）；**禁止** MediatR（≥12 商业许可）。
- 跨服务消息：RabbitMQ（`RabbitMQ.Client` 7.x），topic exchange + 持久化 + publisher confirm + 手动 ack + 死信队列。
- 校验：FluentValidation 12.x；映射：手写/`Select` 投影；**禁止** AutoMapper（≥15 商业许可）。
- 持久化：EF Core 10 + Npgsql，Code First；**每个服务独立 database、独立 DbContext、独立 schema、独立迁移历史表**。
- 测试：xUnit + Shouldly + NetArchTest + WebApplicationFactory + Testcontainers；**禁止** FluentAssertions（≥8 商业许可）。
- 包版本统一在 `Directory.Packages.props`，项目文件内**不得**写 `Version`。

## 2. 分层与服务边界（架构测试强制）

```
src/BuildingBlocks/YourSolution.BuildingBlocks.Domain         # 无业务技术基座
src/BuildingBlocks/YourSolution.BuildingBlocks.Application    # 异常、ValidationBehavior、IIntegrationEventHandler
src/BuildingBlocks/YourSolution.BuildingBlocks.Api            # 全局异常 → ProblemDetails
src/BuildingBlocks/YourSolution.BuildingBlocks.Messaging      # RabbitMQ 发布/消费基类

src/Modules/Orders/{Domain,Application,Infrastructure,Contracts}
src/Modules/Billing/{Domain,Application,Infrastructure,Contracts}
src/Modules/FoodOrdering/{Domain,Application,Infrastructure}   # 订餐上下文；本期无跨服务事件，故无 Contracts

src/Services/Orders.Api        # 宿主 A：只组合 Orders
src/Services/Billing.Api       # 宿主 B：只组合 Billing（HTTP）
src/Services/Billing.Worker    # 宿主 C：只消费 Billing 事件（无 HTTP）
src/Services/FoodOrdering.Api  # 宿主 D：只组合 FoodOrdering（下单/本人查询）
```

- 模块内：`Domain ← Application ← Infrastructure`；宿主引用本模块 Application/Infrastructure。
- 模块间/服务间：**只允许引用对方的 `Contracts`**；禁止引用对方的 Domain/Application/Infrastructure。
- `Orders.Api` **不得**引用 `Billing` 任一层；`Billing.Api` / `Billing.Worker` 只可引用 `Orders.Contracts`（消费事件）。
- `FoodOrdering` 为独立上下文：`FoodOrdering.Api` 只组合本模块；`FoodOrdering` 与 `Orders`/`Billing` 互不引用（本期无 Contracts）。
- `BuildingBlocks` 不得依赖任何模块；模块 Domain 不得依赖 EF/Mediator/FluentValidation/RabbitMQ。
- 任何违反都会导致 `tests/YourSolution.ArchitectureTests` 失败；不得通过修改测试来绕过。

## 3. 目录约定

```
Modules/<Name>/Domain/{聚合,实体,值对象,事件,仓储接口}
Modules/<Name>/Application/{Commands,Queries,Dtos,Abstractions,EventHandlers}
Modules/<Name>/Infrastructure/Persistence/{Configurations,Repositories,Migrations,Outbox}
Modules/<Name>/Contracts/{集成事件,对外 DTO}          # 纯 record，无框架依赖
Services/<Name>.Api/{Endpoints,Contracts,Consumers,Program.cs,appsettings.json,ApiMarker.cs}
```

- 一个用例一个文件夹：`Orders/Commands/CreateOrder/{Command,Validator,Handler}.cs`。
- 命名空间与物理路径一一对应：`YourSolution.Orders.Application.Orders.Commands.CreateOrder`。

## 4. 领域建模规则

- 聚合根是事务与一致性边界：跨聚合只靠 Id 引用，跨模块/服务靠事件。
- 聚合字段 `private set`，状态变更只能通过表达业务意图的方法。
- 不变式在聚合内校验，抛 `DomainException`；不得把规则放到 Handler/Endpoint。
- 值对象继承 `BuildingBlocks.Domain.ValueObject`；**业务值对象不跨模块共享**（`Money` 与 `InvoiceAmount` 各自定义）。
- 领域事件实现 `IDomainEvent`，只能由聚合 `RaiseDomainEvent` 登记。
- 仓储接口定义在本模块 Domain，只暴露聚合粒度操作。

## 5. CQRS 与进程内消息（Mediator 3.x）

- 命令：`record XxxCommand(...) : IRequest<T>` + `IRequestHandler<,>`，`Handle` 返回 `ValueTask<T>`。
- 查询：`record XxxQuery(...) : IRequest<Dto?>`，读仓储直出 DTO。
- 校验：每个消息必须有 `AbstractValidator<T>`，由 `ValidationBehavior` 统一执行。
- Handler 只编排：取聚合 → 领域方法 → 提交 → 入队 Outbox 事件。
- **通知必须有 Handler**，否则源生成器报 MSG0005。
- 每个宿主各自在 `Program.cs` 调用 `AddMediator`，`ServiceLifetime=Scoped`，`options.Assemblies` **只含本服务的 Application 程序集**。
- `Contracts` 已去框架化（不实现 `INotification`、不引用 `Mediator.Abstractions`），因此**不再**需要把 Contracts 列入 `options.Assemblies`。

## 6. 跨服务协作：Outbox + RabbitMQ

- 跨服务只能通过 `Contracts` 集成事件协作，禁止进程内直接调用或跨库查询。
- `IntegrationEvent` 基类含 `MessageId`、`OccurredAt`、`[JsonIgnore] EventType`；事件是纯 record，序列化只用 `System.Text.Json`。
- 发布必须走 Outbox：`IIntegrationEventOutbox.Enqueue(...)` 与业务变更在**同一 DbContext/事务**内提交。
- `OutboxDispatcher` 在**显式事务**内用 `FOR UPDATE SKIP LOCKED` 抢占本库 `outbox_messages` 批次（多副本各自领取不同批次），经 `IEventBus.PublishAsync(message.Type, payload)` 发到 topic exchange；**publisher confirm 成功后才** `MarkProcessed()`，失败累加 `retry_count`（上限 5），同一事务内提交。
- 消费在独立 Worker（`Billing.Worker`）中继承 `RabbitMqEventConsumerBase`，声明队列与 `<queue>.dlq`，`prefetch=10`，成功 ack / 失败 nack(requeue:false) 进死信，断线 5s 重连；队列名形如 `billing.order-submitted`，按 routing key（= `EventType`）绑定；`Billing.Api` **不得**再注册消费者。
- 消费分派给 `IIntegrationEventHandler<TEvent>`（在模块 Application 的 DI 注册），**必须**按业务唯一键幂等，并由数据库唯一索引兜底（`ux_invoices_order_id`）；唯一键冲突翻译为幂等成功（消息 ack，不进死信）。
- 新增事件的同步点：
  1) `Contracts` 定义事件（继承 `IntegrationEvent`，含 `TypeName` 常量与 `EventType`）；
  2) 消费 Worker 的 `RabbitMqEventConsumerBase` 子类在 `DispatchAsync` 增加反序列化与分派；
  3) 模块 Application 实现并注册 `IIntegrationEventHandler<TEvent>`。
- 运行时开关：`Messaging:ConsumerEnabled=false` 时消费者启动即跳过（不再连接 broker）。

## 7. 持久化规则

- 每个服务独立 database：`yoursolution_orders`、`yoursolution_billing`、`yoursolution_foodordering`；连接串名分别为 `OrdersDb`、`BillingDb`、`FoodOrderingDb`。
- 每模块一个 DbContext 与一个 schema：`orders`（Order/OrderLine/Outbox）、`billing`（Invoice）、`foodordering`（Order/OrderItem）。
- 迁移历史表：`orders.__ef_migrations_history`、`billing.__ef_migrations_history`、`foodordering.__ef_migrations_history`。
- `AddDbContext` 必须在 options 委托内用 `serviceProvider.GetRequiredService<IConfiguration>()` **延迟**读取连接串，保证测试/环境覆盖生效。
- 映射在独立 `IEntityTypeConfiguration<T>`；表列名 `snake_case`；金额 `numeric(18,2)`；枚举存字符串。
- 计算属性必须 `Ignore`；读查询 `AsNoTracking()`；写操作禁止。
- 禁止跨 schema/跨库外键与 join；跨服务数据通过事件或查询契约获取。

## 8. API 约定

- 端点按资源分组：Orders `/api/orders`、Billing `/api/invoices`、FoodOrdering `/api/food-orders`，各由所属服务映射，`WithTags` 区分。
- 端点只做：绑定 → `mediator.Send` → 映射结果；不得内联业务逻辑。
- 错误统一 ProblemDetails：400 校验、404 不存在、409 领域冲突、500 未知。
- 每个服务暴露 `/health`（含本服务 DbContext 检查）。
- 两个 API 用 Swashbuckle 暴露 `/swagger`（UI）与 `/swagger/v1/swagger.json`（OpenAPI 文档）。
- 所有异步入口传 `CancellationToken`；新增端点声明 `.Produces*`。

## 9. 测试与门禁

| 层级 | 项目 | 要求 |
|---|---|---|
| 领域 | `Orders.Domain.UnitTests`、`Billing.Domain.UnitTests`、`FoodOrdering.Domain.UnitTests` | 每条不变式至少一个反例 |
| 应用 | `Orders.Application.UnitTests`、`Billing.Application.UnitTests`、`FoodOrdering.Application.UnitTests` | Handler 成功/失败路径；消费者覆盖幂等；查询覆盖归属 |
| 架构 | `ArchitectureTests` | 层方向 + 模块边界 + 服务宿主互不引用对方内部 + BuildingBlocks 隔离 |
| 接缝/契约 | `ArchitectureTests.PlatformSeamTests`、`Orders.Application.UnitTests/Contracts` | 外部 SDK 仅限接缝、禁止 `DateTime.Now`/硬编码地址、集成事件契约快照 |
| 服务接口 | `Orders.Api.FunctionalTests`、`Billing.Api.FunctionalTests`、`FoodOrdering.Api.FunctionalTests` | 各自主链路 + 错误码（InMemory + 录制式 IEventBus） |
| 跨服务 | `EndToEndTests` | Testcontainers 起 2×PostgreSQL + RabbitMQ，验证「下单 → Outbox → RabbitMQ → 开票」 |

- 命名：`Method_Condition_ExpectedBehavior`；断言用 Shouldly。
- 合并前必须：`dotnet build` 零警告 + `dotnet test` 全绿（含 e2e）+ 两个上下文迁移一致。

## 10. 常用命令

```powershell
dotnet build YourSolution.slnx
dotnet test YourSolution.slnx

# 本地双服务 + 消费 Worker（需先 docker compose up -d 启动 postgres/rabbitmq）
dotnet run --project src/Services/Orders.Api  --urls http://localhost:5101
dotnet run --project src/Services/Billing.Api --urls http://localhost:5102
dotnet run --project src/Services/Billing.Worker
dotnet run --project src/Services/FoodOrdering.Api --urls http://localhost:5111
docker compose up -d

# Orders 迁移（独立库 yoursolution_orders）
dotnet ef migrations add <Name> --project src/Modules/Orders/YourSolution.Orders.Infrastructure --startup-project src/Services/Orders.Api --context OrdersDbContext --output-dir Persistence/Migrations
dotnet ef database update --project src/Modules/Orders/YourSolution.Orders.Infrastructure --startup-project src/Services/Orders.Api --context OrdersDbContext

# Billing 迁移（独立库 yoursolution_billing）
dotnet ef migrations add <Name> --project src/Modules/Billing/YourSolution.Billing.Infrastructure --startup-project src/Services/Billing.Api --context BillingDbContext --output-dir Persistence/Migrations
dotnet ef database update --project src/Modules/Billing/YourSolution.Billing.Infrastructure --startup-project src/Services/Billing.Api --context BillingDbContext

# FoodOrdering 迁移（独立库 yoursolution_foodordering）
dotnet ef migrations add <Name> --project src/Modules/FoodOrdering/YourSolution.FoodOrdering.Infrastructure --startup-project src/Services/FoodOrdering.Api --context FoodOrderingDbContext --output-dir Persistence/Migrations
dotnet ef database update --project src/Modules/FoodOrdering/YourSolution.FoodOrdering.Infrastructure --startup-project src/Services/FoodOrdering.Api --context FoodOrderingDbContext
```

## 11. 多角色协作与命令路由

| 触发场景 | 角色 | 技能 |
|---|---|---|
| 需求澄清、聚合建模、任务拆解 | DDD 架构师 | `ddd-architect` |
| 按 tasks 实现功能、修缺陷 | 后端开发者 | `backend-dev` |
| 测试策略、用例、缺陷报告 | QA | `qa-engineer` |
| 代码审查、合并前检查 | Code Reviewer | `code-reviewer` |
| 新增聚合 / 用例 / 迁移 / 校验 | 任务技能 | `ddd-new-aggregate`、`ddd-new-usecase`、`ef-migration`、`ddd-verify` |

命令别名：`/ddd-design`、`/ddd-implement`、`/ddd-test`、`/ddd-review`、`/ddd-migrate`、`/ddd-verify`。
门禁：G1 设计 → G2 build+单测 → G3 用例全绿 → G4 无阻断项；产物落 `docs/features/<slug>/`。

## 12. 禁止清单

- 跨服务/跨模块引用内部实现，或直接查询对方数据库/schema。
- 在 Handler/Endpoint 写业务规则，或在 Domain 引入框架依赖。
- `Contracts` 依赖 Mediator/EF/RabbitMQ 等框架；业务类型进共享层（`Money`、`OrderStatus` 等不得放进 BuildingBlocks）。
- 事件绕开 Outbox 直接发布；消费端无幂等键；发布未等 confirm 就标记 processed。
- 提交密码、Token；为未确认需求提前抽象。

## 13. 平台接缝与依赖门禁

**原则**：不可逆的架构约束在初始化时固化；可替换的平台产品藏在接缝之后，按触发条件引入。平台选型见 `docs/architecture/platform-roadmap.md`。

- 外部 SDK 只能出现在指定接缝：`RabbitMQ.Client` 仅限 `BuildingBlocks.Messaging`；业务模块与宿主只能依赖 `IEventBus` / `RabbitMqEventConsumerBase`（由 `PlatformSeamTests` 强制）。
- 时间统一 `DateTimeOffset.UtcNow`；禁止 `DateTime.Now` / `DateTime.UtcNow`（源码扫描测试强制）。
- 服务地址必须来自配置；禁止源码中出现 `http://localhost:<port>` 之类硬编码（源码扫描测试强制）。
- 通用能力先定义端口再实现（如 `IObjectStorage`、`INotificationSender`）；业务层不得直接引用云厂商 SDK。
- 消息契约只做加法变更；重命名/删除字段或改 `TypeName` 视为破坏性变更，需升级事件版本并保留旧版本绑定（契约快照测试 `OrderSubmittedIntegrationEventContractTests`）。
- 幂等：消费端以业务唯一键 + 数据库唯一索引兜底；唯一键冲突应视为“重复消息”成功处理，而非失败。
- 新增外部依赖必须：写 ADR → 版本加入 `Directory.Packages.props` → 许可证检查（禁止商业许可）→ 只经接缝接入。

## 14. 任务执行契约（防跑偏）

- 非平凡任务开工前必须先落 `docs/features/<slug>/design.md`（模板：`docs/features/_template/`），至少包含：目标、非目标、可测验收标准、允许改动路径白名单、必须运行的验证、停止并提问的触发条件。
- **停止并提问**（不得自行决定）：需求歧义；影响现有契约/数据模型；新增外部依赖或服务（需 ADR + 许可证）；改 schema/迁移/事件 `TypeName`；跨模块/跨服务引用内部实现；删除或弱化现有测试/规则；规则与代码冲突。
- **只改白名单内文件**；范围外改动必须先更新任务并在评审中说明。
- **证据化完成**：必须实际运行 `dotnet build` + `dotnet test`（含 e2e）与迁移检查，并贴出结果；未执行且未贴证据视为未完成。
- **测试所有权**：允许新增测试；禁止删除/弱化现有断言，或修改架构测试来“变绿”；确需修改现有测试必须在评审中显式说明理由。
- **交付物**：代码 + 测试 + 必要的文档/ADR/规则同步；契约或平台变更必须同时更新 `docs/architecture/platform-roadmap.md`。
- **跑偏即固化**：每次发现新的跑偏（硬编码地址、绕过接缝、契约漂移等），必须补一条可执行测试或规则，而不是只写进文档。
- 评审以 `code-reviewer` 技能作为强制第二遍，阻断项为 0 才可合并。

## 15. 日常协作与交付（Git / PR / CI）

- **禁止直接推送 `main`，禁止 force push**：仓库 ruleset `main-protection` 已启用且无 bypass，直推会被拒绝。
- 分支命名：`feature/<slug>`、`fix/<slug>`、`chore/<slug>`；`<slug>` 与 `docs/features/<slug>` 一致。
- 交付流程：本地 `ddd-verify` 通过 → 开分支 → 提交 → `git push -u origin <branch>` → 创建 PR → 等 `build-test` 绿灯 → squash 合并。
- PR 必须按 `.github/PULL_REQUEST_TEMPLATE.md` 填写，并粘贴 build/test/迁移的实际输出。
- CI 红灯不得绕过：禁止改 workflow 关闭检查、禁止 force push、禁止直推 `main`；只能在分支修复后重跑。
- 必需检查：`build-test` 与 `design-gate`。改动 `src/` 的 PR 必须更新 `docs/features/<slug>/design.md`；确属小修可加 `no-design` 标签豁免。
- 合并统一 squash，保持 `main` 线性历史。
- 具体命令与完成定义见技能 `git-delivery`。
