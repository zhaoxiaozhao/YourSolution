# 代码审查：FoodOrdering 下单领域（YCB-001）

## 结论：通过

审查范围：`feature/food-ordering` 分支未提交改动（新增 FoodOrdering 模块/宿主/测试 + 架构门禁 + 部署/文档）。

证据（本机实际执行）：

- `dotnet build YourSolution.slnx` → 0 警告 0 错误
- `dotnet test YourSolution.slnx` → **118 通过 0 失败**（新增 Domain 34 / Application 19 / Api.Functional 8；ArchitectureTests 12 → 13）
- `dotnet ef migrations has-pending-model-changes` ×3（Orders / Billing / FoodOrdering）→ 均 No changes
- `dotnet run --project src/Services/FoodOrdering.Api`（真实 PostgreSQL）→ POST 201（orderNo 20 位 UTC、总额 29.00、`PENDING_PAYMENT`）、GET 本人 200、他人 404、`/health` 200
- `docker compose config --quiet` → 通过

## 阻断项（必须修）

无。

## 建议项（可后续）

1. `src/Modules/FoodOrdering/YourSolution.FoodOrdering.Domain/Orders/Order.cs:158` — `ApplyDiscounts` 与 `OrderDiscount` 目前仅测试使用，生产无调用方（设计明确为折扣扩展点）。建议在活动上下文落地时同步补充集成用例；若评审认为 YAGNI，可先移除、届时再加。
2. `src/Modules/FoodOrdering/YourSolution.FoodOrdering.Application/Orders/Queries/GetOrder/GetOrderQueryHandler.cs:26` — 「订单不存在」与「越权」统一 `LogWarning`，正常 404 会产生告警噪声。建议后续区分：不存在用 `LogInformation`，归属不匹配用 `LogWarning`（需读模型返回 UserId 后再判断，当前已具备）。
3. `src/Modules/FoodOrdering/YourSolution.FoodOrdering.Application/Orders/Commands/CreateOrder/CreateOrderCommandHandler.cs:74` — 订单号采用「生成 → 查重 → 插入」，存在 TOCTOU；已由唯一索引 + 409 兜底，属于可接受取舍，建议在注释中显式说明（当前设计文档已记录）。
4. `src/Services/FoodOrdering.Api/Contracts/FoodOrderContracts.cs:60` — 请求 `Delivery` 为 null 时映射为空字符串以触发 400，可读性一般；后续可改为命令参数可空 + Validator `NotNull`，语义更直接。

## 已确认良好

- 分层方向正确：Domain 无框架依赖；Application 只用本模块 Domain + BuildingBlocks；Infrastructure 只实现本模块端口；宿主只组合本模块。
- 聚合边界清晰：单聚合 `Order` 承载订单/明细/折扣一致性，跨聚合无事务；金额公式 `ItemsTotal + PackingFee + DeliveryFee − DiscountTotal` 由计算属性保证。
- 不变式完整且有失败语义：I1–I10 均有 Domain 反例单测；单价 > 0、单商家、备注 ≤200、币种仅 CNY、折扣不超过应付。
- 订单号规则合规：`TimeProvider` + UTC + 6 位随机数（20 位），唯一索引 `ux_orders_order_no`；未使用 `DateTime.Now/UtcNow`（`PlatformSeamTests` 通过）。
- 查询归属：不存在与越权统一 404，不暴露他人订单存在性；功能测试覆盖他人/不存在。
- 架构门禁已扩展：`LayerDependencyTests` 覆盖 FoodOrdering 分层/宿主/模块隔离，`PlatformSeamTests` 纳入新程序集；未删改既有断言。
- 部署与文档同步：compose/init/Dockerfile/Prometheus/overview/platform-roadmap/ADR 0006 均已更新；规则 §2/§7/§8/§9/§10 已登记新上下文。
- 迁移与映射一致：`foodordering.orders` / `order_items`、金额 `numeric(18,2)`、状态存编码、FK cascade、`discount_total` 默认 0。
