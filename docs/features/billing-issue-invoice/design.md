# 订单开票 设计（跨模块样例）

## 目标与非目标

- 目标：订单提交后自动开具发票；发票可作废；重复事件不重复开票。
- 非目标：退票、红冲、税额计算、与外部财务系统对接。

## 限界上下文与聚合

- 上下文：Billing。
- 聚合根：`Invoice`（Id、OrderId、CustomerName、Amount、Status、IssuedAt、VoidedAt）。
- 值对象：`InvoiceAmount`（金额 + 三位币种）——与 Orders 的 `Money` 各自定义，业务类型不跨模块共享。

不变式：

1. `OrderId` 非空 → `DomainException("订单标识不能为空。")`。
2. 客户名非空。
3. 金额非负、币种三位。
4. 同一 `OrderId` 只能有一张发票（数据库唯一索引兜底）。
5. 已作废发票不能重复作废 → 409。

## 事件与协作

| 方向 | 契约 | 说明 |
|---|---|---|
| 消费 | `OrderSubmittedIntegrationEvent`（Orders.Contracts） | 经 Outbox 投递，至少一次 |
| 幂等 | 按 `OrderId` 查重 + `ux_invoices_order_id` | 重复事件直接跳过 |

Billing 不调用 Orders 的任何内部接口，也不查询 `orders` schema。

## 命令 / 查询

| 名称 | 入参 | 出参 | 校验 |
|---|---|---|---|
| `VoidInvoiceCommand` | InvoiceId | bool | 非空；发票存在 |
| `GetInvoiceQuery` | InvoiceId | `InvoiceSummary?` | — |
| `GetInvoiceByOrderQuery` | OrderId | `InvoiceSummary?` | — |
| `OrderSubmittedIntegrationEventHandler` | 集成事件 | — | 幂等 |

## API

| 方法 | 路由 | 成功 | 失败 |
|---|---|---|---|
| GET | `/api/invoices/{id}` | 200 | 404 |
| GET | `/api/invoices/by-order/{orderId}` | 200 | 404（尚未开票） |
| POST | `/api/invoices/{id}/void` | 204 | 404 / 409 |

## 持久化影响

- 新 schema：`billing`；表：`invoices`；唯一索引 `ux_invoices_order_id`。
- 迁移历史表：`billing.__ef_migrations_history`。
- 不新增跨 schema 外键。

## 风险与待确认项

- 事件重复导致的开票竞争：唯一索引会抛 `DbUpdateException`，当前由 Outbox 重试消化；需在日志中区分“幂等跳过”和“唯一冲突”。
- Outbox 单实例轮询：多副本部署后需 `SKIP LOCKED` 抢占。
- 发票金额依赖订单事件快照，订单后续修改不会回写发票（业务上接受）。
