# 创建订单 设计（模板样例）

> 本文件是流程样例：展示 `ddd-architect` 的产出格式，内容对应仓库中已实现的 Order 链路。

## 目标与非目标

- 目标：客户可提交包含多条明细的订单，系统计算总额、登记创建事件、支持后续提交。
- 非目标：支付、库存扣减、优惠券、订单取消（后续独立用例）。

## 限界上下文与聚合

- 上下文：Orders。
- 聚合根：`Order : AggregateRoot<Guid>`。
- 内部实体：`OrderLine`（商品名、单价、数量、行小计）。
- 值对象：`Money`（金额 + 三位币种，两位小数）。

不变式：

1. 客户名称非空，长度 ≤ 200 → `DomainException("客户名称不能为空。")`。
2. 至少一条明细 → `DomainException("订单至少需要一条明细。")`。
3. 单价 > 0、数量 > 0 → 由 `Money` / `OrderLine` 校验。
4. 仅 `Pending` 可提交 → `DomainException("仅待提交订单可以提交…")`。

## 领域事件

| 事件 | 触发时机 | 消费方 |
|---|---|---|
| `OrderCreatedDomainEvent` | 聚合创建成功 | `OrderCreatedNotificationHandler`（日志） |
| `OrderSubmittedDomainEvent` | 提交成功 | `OrderSubmittedNotificationHandler`（日志） |

## 命令 / 查询

| 名称 | 入参 | 出参 | 校验规则 |
|---|---|---|---|
| `CreateOrderCommand` | CustomerName、Currency、Lines[] | `Guid` | 名称非空、币种三位、明细非空、单价/数量 > 0 |
| `SubmitOrderCommand` | OrderId | `bool` | OrderId 非空；订单必须存在 |
| `GetOrderQuery` | OrderId | `OrderDto?` | — |

## API

| 方法 | 路由 | 成功 | 失败 |
|---|---|---|---|
| POST | `/api/orders` | 201 + Location | 400 |
| POST | `/api/orders/{id}/submit` | 204 | 404 / 409 |
| GET | `/api/orders/{id}` | 200 | 404 |

## 持久化影响

- 新表：`orders`、`order_lines`。
- 金额 `numeric(18,2)`；`status` 以字符串存储；`created_at` 为 `timestamptz`。
- 迁移：`20261128081814_InitialCreate`。

## 风险与待确认项

- 多币种混合明细：当前以订单币种统一换算，未支持逐行币种。
- 并发提交：暂无乐观并发令牌，重复提交由状态机拦截（409）；高并发场景需增加 `xmin` 并发控制。
- 领域事件为进程内通知，进程崩溃会丢失；需要可靠投递时引入 Outbox。
