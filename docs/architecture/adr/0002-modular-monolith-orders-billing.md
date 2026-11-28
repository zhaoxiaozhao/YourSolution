# ADR 0002：采用模块化单体承载 Orders 与 Billing 双领域

- 状态：已接受
- 日期：2026-11-28
- 决策者：架构组

## 背景

单领域模板已稳定，需要验证「多领域」时的边界方案，并为将来可能的拆进程留出低成本路径。核心矛盾是：既不想现在承担微服务的运维成本，也不想回到无边界的大单体。

## 决策

1. 物理拆分为 `Modules/Orders` 与 `Modules/Billing`，每模块四项目：Domain / Application / Infrastructure / Contracts。
2. 模块间只允许依赖对方 `Contracts`，由 NetArchTest 强制。
3. 每模块独立 DbContext 与 schema（`orders` / `billing`），迁移历史表隔离。
4. 跨模块异步协作走集成事件 + Outbox：事件与业务变更同事务写入 `orders.outbox_messages`，后台投递。
5. Billing 只消费订单事件，不反向依赖 Orders；幂等由 `invoices.order_id` 唯一索引兜底。
6. 共享层限定为 `BuildingBlocks.{Domain,Application}`，只含技术基类与异常，不含业务类型。

## 备选方案

| 方案 | 放弃原因 |
|---|---|
| 逻辑分模块（单项目） | 编译器无法阻止跨模块引用，只能事后靠测试发现 |
| 现在直接拆两个可部署服务 | 需要网关、消息中间件、分布式追踪，收益不匹配当前规模 |
| 共享业务模型包 | 会导致 Billing 依赖 Orders 内部模型，边界腐化 |

## 影响

- 正面：模块边界可编译期 + 测试双重保证；数据为拆分预留；事件链路可观测（Outbox 表）。
- 负面：每模块多出 4 个项目；跨模块一致性变为最终一致；进程内投递需在拆进程前升级为消息中间件。
- 需要同步维护：`.trae/rules/project_rules.md`、`docs/architecture/overview.md`、架构测试。

## 后续与拆分触发条件

同时满足两条再拆进程：
1. Orders 与 Billing 的发布频率或资源画像差异明显；
2. 团队按模块分队，且需要独立伸缩或故障隔离。

拆分步骤：新增 Host → 复用 `IModule` → Outbox 换消息中间件 → 连接串指向独立库。

## 相关

- ADR 0001：经典 DDD 四层 + CQRS 基线。
