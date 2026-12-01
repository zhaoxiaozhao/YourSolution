# 平台能力路线图（接缝先行，产品后置）

## 1. 原则

- **不可逆的架构约束在初始化时固化**：边界、依赖方向、数据归属、契约与事件版本规则、UoW/事务、幂等、追踪传播、错误模型。
- **可替换的平台产品藏在接缝之后**：先定端口与约定，再按真实需求引入具体产品；未到触发条件不提前安装。
- **分歧靠门禁消灭**：`ArchitectureTests`（含 `PlatformSeamTests`）、零警告、契约快照测试、ADR + 依赖审批。

> 本文件是平台选型的唯一裁决依据。新增平台能力时，先更新本表，再写 ADR，最后接入实现。

## 2. 业务上下文

| 上下文 | 宿主 | 数据库 / schema | 状态 |
|---|---|---|---|
| Orders（模板示例） | `Orders.Api` | `yoursolution_orders` / `orders` | 已实现 |
| Billing（模板示例） | `Billing.Api`、`Billing.Worker` | `yoursolution_billing` / `billing` | 已实现 |
| FoodOrdering（要吃饱订餐） | `FoodOrdering.Api` | `yoursolution_foodordering` / `foodordering` | 下单 + 本人查询已实现；无跨服务事件 |

## 3. 能力清单

| # | 能力 | 当前状态 | 接缝 / 已固化约束 | 引入触发条件 | 候选与许可注意 |
|---|---|---|---|---|---|
| 1 | 身份认证 OAuth2/OIDC | 未接入 | 预留 JwtBearer 接入点；claims 契约 `sub`/`tenant_id`/`roles`；401/403 走 ProblemDetails | 需要登录/鉴权/多租户 | Keycloak（Apache-2.0）、OpenIddict（Apache-2.0）；Duende 商业授权，避免 |
| 2 | 消息中间件 | RabbitMQ 已用 | `IEventBus` 端口；`RabbitMqEventConsumerBase`；事件只做加法变更；`TypeName` 稳定 | 需要回放、分区顺序、高吞吐（>数万/秒） | Kafka（Apache-2.0）、Pulsar（Apache-2.0）；Confluent Schema Registry 非 OSI，可用 Apicurio（Apache-2.0） |
| 3 | 配置中心 | appsettings + 环境变量 | `IConfiguration` 覆盖约定；Secret 不入库 | 多环境热更新、集中管控 | Nacos（Apache-2.0）、Consul（BSL-1.1）、K8s ConfigMap |
| 4 | 服务注册发现 | 无同步调用 | 禁止硬编码服务地址（源码扫描测试）；跨服务只用 Contracts 事件 | 出现服务间同步调用或动态扩缩容 | Consul（BSL-1.1）、Nacos（Apache-2.0）、K8s DNS |
| 5 | 分布式锁 / 幂等 | 幂等唯一索引 + Outbox `SKIP LOCKED` 已用 | 业务唯一键 + DB 唯一索引；唯一键冲突视为幂等成功并 ack；Outbox 用 `FOR UPDATE SKIP LOCKED` 抢占；锁优先 DB advisory lock | 定时任务等其它多副本竞争 | Postgres `FOR UPDATE SKIP LOCKED` / advisory lock；Redis 许可非 OSI（RSALv2/SSPL），不优先 |
| 6 | 文件存储 / 短信 / 推送 | 未接入 | 预留端口 `IObjectStorage`/`INotificationSender`；业务层禁止直连厂商 SDK | 出现真实上传/通知需求 | 独立服务或云服务；自建 MinIO（AGPL-3.0）需评估 |
| 7 | 分布式追踪 | 已接入（最小闭环） | `BuildingBlocks.Observability` 统一入口；`ActivitySource=YourSolution.Messaging`；**W3C `traceparent` 跨 Outbox/RabbitMQ 传播** | 已满足本地排障；需要采样/集中存储时再升级 | OpenTelemetry（Apache-2.0）+ Jaeger（Apache-2.0）；生产可换 Tempo（AGPL-3.0）或 Collector |
| 8 | 日志平台 | JSON 日志已启用 | 结构化 JSON；字段含 TraceId/SpanId/MessageId/OrderId；禁止 `Console.WriteLine` | 需要集中检索/告警 | Loki（AGPL-3.0）、ELK（Elastic License 2.0/SSPL）、OpenSearch（Apache-2.0） |
| 9 | 监控告警 | `/metrics` 已暴露 | Prometheus 端点；RED/USE 指标命名约定 | 需要 SLO/容量/告警 | Prometheus（Apache-2.0）+ Grafana（AGPL-3.0）+ Alertmanager（Apache-2.0） |
| 10 | 契约测试平台 | 事件快照测试已加 | 事件黄金 JSON + 只加字段；HTTP 契约用 PactNet | 出现服务间 HTTP 契约或团队数量上升 | Pact（MIT）、Pact Broker（MIT）、PactFlow（商业）；Spring Cloud Contract 为 JVM 生态，不适用 |

> 许可信息为撰写时常见状态，引入前必须复核；本项目禁止商业许可依赖。

## 4. 新增平台能力流程

1. 在本表登记：能力、接缝、触发条件、候选与许可。
2. 写 ADR（背景、决策、备选、影响），涉及外部依赖时附许可证结论。
3. 版本加入 `Directory.Packages.props`（项目文件不写 `Version`）。
4. 只经既有端口接入；若需新端口，先在 `BuildingBlocks` 定义纯抽象，再由 Infrastructure 实现。
5. 补测试：接缝的契约测试 / `PlatformSeamTests` 断言（如禁止业务层直连 SDK）。
6. 更新 `.trae/rules/project_rules.md` 与本表状态。

## 5. 已固化的门禁

- `ArchitectureTests/LayerDependencyTests`：分层、模块、服务宿主、BuildingBlocks 边界。
- `ArchitectureTests/PlatformSeamTests`：`RabbitMQ.Client` 仅限 Messaging；禁止 `DateTime.Now/UtcNow`；禁止硬编码 `http://localhost:<port>`。
- `Orders.Application.UnitTests/Contracts`：集成事件契约快照（字段、`EventType` 不入载荷、`TypeName` 稳定、往返序列化）。
- `Orders.Api.FunctionalTests/OutboxTraceContextTests`：Outbox 持久化 W3C trace 上下文。
- `Orders.Api.FunctionalTests/OutboxClaimQueryTests`：Outbox 抢占 SQL 含 `FOR UPDATE SKIP LOCKED`；InMemory 退化为普通查询。
- `Billing.Api.FunctionalTests/InvoiceUniqueConstraintTests`：仅 `ux_invoices_order_id` 冲突被识别为幂等；`Billing.Application.UnitTests` 覆盖唯一键冲突时 ack。
- `FoodOrdering.Domain.UnitTests`：下单不变式（单商家、单价 > 0、备注、币种 CNY、折扣不超过应付）。
- `FoodOrdering.Application.UnitTests` / `FoodOrdering.Api.FunctionalTests`：订单号 UTC 生成、查询归属（他人/不存在 404）、201/400/409 错误码。
- 构建：`TreatWarningsAsErrors` + 中央包管理。
