# ADR 0006：新增 FoodOrdering 限界上下文（独立服务 + 独立库）

## 状态

已接受（2026-12-01）

## 背景

「要吃饱」订餐系统 YCB-001 要求实现下单闭环：唯一订单号、`PENDING_PAYMENT` 状态、餐品总价 + 打包费 1.00 + 配送费 3.00、订单数据完整性，并要求后续可扩展折扣/活动。

现有 `Orders` / `Billing` 是模板示例，仅作为写法参考；把订餐语义塞进示例会污染模板，也难以独立演进。

## 决策

1. **新建独立限界上下文** `src/Modules/FoodOrdering/{Domain,Application,Infrastructure}` 与独立宿主 `src/Services/FoodOrdering.Api`（端口 5111）。
2. **独立数据库** `yoursolution_foodordering`，schema `foodordering`，迁移历史表 `foodordering.__ef_migrations_history`；连接串名 `FoodOrderingDb`。
3. **本期不建 `Contracts`、不发跨服务集成事件、不建 Outbox**：无消费方，避免空契约；支付/履约上下文落地时再引入 `food-ordering.order-placed` 与 Outbox。
4. **折扣扩展点最小化**：总价公式固定为 `餐品总价 + 打包费 + 配送费 − 折扣`；聚合内保留只读 `OrderDiscount` 集合（本期恒空，EF 不映射），只落库 `discount_total` 快照列；不建活动/券/明细表。
5. **订单号**：`TimeProvider.GetUtcNow()` 的 `yyyyMMddHHmmss` + 6 位随机数（20 位）；唯一索引 `ux_orders_order_no`，生成前查重最多 3 次，冲突返回 409。不使用 `DateTime.Now/UtcNow`（平台门禁）。
6. **金额与币种**：`Money` 值对象保留 2 位小数、四舍五入（`AwayFromZero`）；本期仅支持 `CNY`（请求可省略，默认 CNY）。
7. **餐品快照**：订单保存客户端提交的 `MerchantId/ProductId/名称/单价/数量`，聚合校验所有条目同属一个商家；服务端不校验真实价格（Catalog 后续引入）。
8. **查询归属**：`GET /api/food-orders/{id}?userId=`，订单不存在或不属于该用户统一 404，不暴露存在性。

## 备选方案

| 方案 | 结论 |
|---|---|
| 扩展示例 `Orders` 聚合 | 拒绝：污染模板示例，边界无法独立演进 |
| 与示例共用 `Orders.Api` 宿主 | 拒绝：无法独立部署，架构测试难以约束 |
| 本期同时建 Catalog 并校验价格 | 推迟：范围扩大；先以快照方式交付下单闭环 |
| 本期建活动/优惠券聚合与明细表 | 推迟：无活动需求；仅留公式与 `discount_total` 字段 |
| 订单号用 UTC 还是业务时区 | 采用 UTC（评审确认）；业务时间展示使用 `CreatedAt` |

## 影响

- `YourSolution.slnx`、`ArchitectureTests`（层方向、宿主互不引用、BuildingBlocks 隔离、RabbitMQ 接缝扫描）新增 FoodOrdering 断言。
- `docker-compose.yml` 新增 `foodordering-api`（5111）与建库脚本；Prometheus 增加 scrape target。
- `userId` 由请求传入，是认证接缝的临时形态；接入 JwtBearer 后改为 `claims.sub` 并删除该参数。
- 客户端单价可被篡改，属于已知风险；仅允许受信网关调用，Catalog 落地后改为服务端取价。
