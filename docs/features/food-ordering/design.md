# 要吃饱订餐系统 · 下单领域（FoodOrdering）设计

> 状态：**设计稿 v3（已实现，含实现偏差说明）**。本文件只做建模与拆解，不包含实现代码。
> 输入需求：YCB-001（需求 1.1 创建基本订单 / 1.2 基本价格计算 / 1.3 订单数据完整性）。
> 参考实现：`src/Modules/Orders`（通用订单示例）、`src/Modules/Billing`（跨服务事件消费示例）。
>
> v2 变更（依据评审反馈）：① 订单号时间部分改用 **UTC**；② 引入**折扣/活动扩展点**（公式与字段预留，本期不计算折扣）；③ 餐品单价改为**必须大于 0（非 0 校验）**；④ 币种**默认 CNY**；⑤ 新增**查询订单**，并校验查询人与下单用户一致。
>
> v3 实现偏差（实现时确认，均有代码/测试支撑）：① 模块只建 Domain/Application/Infrastructure 三个项目，**不建 Contracts**（本期无跨服务事件，空程序集无意义）；② 聚合的 `OrderNo` 以 **string 存储**（由 `OrderNo` 值对象校验格式），便于唯一索引与 EF 查询翻译；③ 订单号冲突策略改为「生成前查重最多 3 次 + 唯一索引兜底，冲突返回 409」（同一 DbContext 内无法安全重试 SaveChanges）；④ `OrderDiscount` 集合由 EF `Ignore`，仅持久化 `discount_total` 快照列。

## 1. 目标与非目标

### 目标

- 新建独立限界上下文 **FoodOrdering**：模块 + 独立服务 `FoodOrdering.Api` + 独立数据库 `yoursolution_foodordering`。
- 实现「已登录用户创建订单」闭环：唯一订单 ID / 订单号、状态 `PENDING_PAYMENT`、金额计算（餐品总价 + 打包费 1.00 + 配送费 3.00 − 折扣）。
- 订单数据完整性：用户、商家、餐品快照（含单价与数量）、配送信息、备注、创建时间、两项固定费用落库。
- 提供**按订单 ID 查询**，且只有下单用户本人可查（越权统一返回 404，不暴露订单存在性）。
- 为后续折扣/活动留扩展位：总价公式与持久化字段已包含折扣项，本期折扣恒为 0。

### 非目标（本期明确不做）

- 不做商家 / 餐品（Catalog）领域：不校验餐品真实价格与上下架，订单保存客户端提交的餐品快照。
- 不做折扣计算、优惠券、活动规则与折扣明细：只保留公式与 `discount_total` 列，**不建活动/券表**。
- 不做支付、取消、商家接单、配送履约与状态流转（只有 `PENDING_PAYMENT` 一个状态）。
- 不发布跨服务集成事件（无消费方）；不建 Outbox 表。
- 不做认证授权（userId 作为入参接缝，见待确认项 A3）。
- 不修改现有 `Orders` / `Billing` 模块与宿主；仅新增并补边界测试。

## 2. 业务分析与限界上下文划分

| 上下文 | 职责 | 本期 |
|---|---|---|
| **FoodOrdering（本设计）** | 下单、订单号、计价（打包费/配送费/折扣项）、订单快照、本人查询 | ✅ 新建 |
| Catalog（商家/餐品/价格） | 商家、餐品、服务端定价、上下架 | ❌ 后续 |
| Promotion（活动/折扣） | 券、满减、活动规则、折扣明细 | ❌ 后续（仅留扩展点） |
| Payment（支付） | 支付单、回调、`PENDING_PAYMENT → PAID` | ❌ 后续 |
| Fulfillment（履约/配送） | 接单、出餐、配送 | ❌ 后续 |

**上下文关系**：FoodOrdering 只依赖本模块 Domain；对 Catalog 的依赖本期降级为「客户端餐品快照」，后续通过业务校验或 `Contracts` 查询替换（见 A1/A2）。现有 `Orders` 是模板示例，与 FoodOrdering 无代码依赖，仅作为写法参考。

**聚合划分自检**：只有 `Order` 一个聚合根；`OrderItem` 是聚合内实体（生命周期随订单），`OrderDiscount` 以只读集合挂在聚合内（本期为空），无跨聚合事务；`Money` / `OrderNo` / `DeliveryInfo` 为本模块私有值对象（不跨模块共享）。

## 3. 聚合与不变式

### 3.1 聚合根 `Order`（`YourSolution.FoodOrdering.Domain.Orders`）

| 成员 | 类型 | 说明 |
|---|---|---|
| `Id` | `Guid` | 订单 ID，`Guid.NewGuid()` |
| `OrderNo` | `string` | `yyyyMMddHHmmss`（**UTC**）+ 6 位随机数，共 20 位；创建时经 `OrderNo` 值对象校验格式 |
| `UserId` | `Guid` | 下单用户（本期由请求传入，见 A3） |
| `MerchantId` | `Guid` | 商户 ID |
| `Status` | `OrderStatus`（枚举） | 初始且本期唯一值 `PendingPayment` |
| `Note` | `string?` | 备注，≤200 |
| `Delivery` | `DeliveryInfo`（值对象） | 收货人姓名 / 手机号 / 收货地址 |
| `Items` | `IReadOnlyCollection<OrderItem>` | 至少 1 条（字段私有集合 + 只读暴露） |
| `Discounts` | `IReadOnlyCollection<OrderDiscount>` | **本期恒为空**，为活动扩展预留 |
| `PackingFee` | `Money` | 固定 `1.00 CNY`，落库 |
| `DeliveryFee` | `Money` | 固定 `3.00 CNY`，落库 |
| `Currency` | `string` | 本期固定 `CNY`（见 A7） |
| `ItemsTotal` | 计算属性 `Money` | Σ（单价 × 数量），`Ignore` 不落库 |
| `DiscountTotal` | 计算属性 `Money` | Σ 折扣金额（本期为 0），落库快照列 `discount_total` |
| `TotalAmount` | 计算属性 `Money` | `ItemsTotal + PackingFee + DeliveryFee − DiscountTotal`，`Ignore` 不落库 |
| `CreatedAt` | `DateTimeOffset` | 创建时间（UTC 存储） |

`OrderItem`（聚合内实体）：`Id`、`MerchantId`（见 A1）、`ProductId`、`ProductName`、`UnitPrice`（`Money`）、`Quantity`、计算属性 `LineTotal`（`Ignore`）。

`OrderDiscount`（聚合内值对象，本期不产生实例）：`Code`（活动/券标识）、`Description`、`Amount`（`Money`）。

### 3.2 值对象

- `Money`：不可变，`decimal` 金额 + 3 位币种；拒绝负数；金额统一保留 2 位（舍入规则见 A5）。与 `Orders` 模块的同名类型各定义一份（业务值对象不共享）。
- `OrderNo`：不可变，校验 `^\d{20}$`；空值/格式错误抛 `DomainException`。
- `DeliveryInfo`：收货人姓名（非空 ≤50）、手机号（非空，格式见 A8）、地址（非空 ≤200）。
- `OrderDiscount`：折扣金额非负、`Code` 非空 ≤50、`Description` ≤200。

### 3.3 不变式与失败语义

| # | 不变式 | 违反时 |
|---|---|---|
| I1 | `UserId`、`MerchantId` 不能为 `Guid.Empty` | `DomainException("用户/商家标识不能为空。")` |
| I2 | 餐品列表至少 1 条 | `DomainException("订单至少需要一条餐品。")` |
| I3 | 每条餐品：`ProductId` 非空、名称非空 ≤100、**单价 > 0（非 0 校验）**、数量 > 0 | `DomainException`（按字段给出可读信息） |
| I4 | 一个订单只能包含一个商家的餐品：所有条目 `MerchantId` 必须等于订单 `MerchantId` | `DomainException("一个订单只能包含一个商家的餐品。")` |
| I5 | 备注 ≤200 字符（空白视为无备注） | `DomainException("备注长度不能超过 200 个字符。")` |
| I6 | 所有金额非负、保留 2 位小数 | `DomainException`（由 `Money` 保证） |
| I7 | 创建即 `PendingPayment`，无公开 setter | 状态只由聚合方法变更 |
| I8 | 订单号格式（20 位数字）与唯一性 | 格式由 `OrderNo` 保证；唯一性由 DB 唯一索引兜底（见 3.4） |
| I9 | 折扣金额非负；且 `DiscountTotal ≤ ItemsTotal + PackingFee + DeliveryFee`（`TotalAmount ≥ 0`） | `DomainException("折扣金额不能超过订单应付金额。")` |
| I10 | 币种仅支持 `CNY` | `DomainException("当前仅支持人民币（CNY）。")` |

### 3.4 订单号生成与唯一性

- 生成位置：Application（`IOrderNoGenerator`），Domain 只接收 `OrderNo`，避免 Domain 依赖时间/随机源。
- 格式：`TimeProvider.GetUtcNow().ToString("yyyyMMddHHmmss")`（**UTC 时间**，已确认）+ `RandomNumberGenerator.GetInt32(0, 1_000_000)` 的 6 位零填充，总计 20 位。
- 已知取舍：订单号中的时间为 UTC，与中国本地日期可能相差 8 小时（例如本地 06:00 下单显示前一日）；按评审结论接受，若后续要展示业务时间，另用 `CreatedAt` 转换，不改订单号规则。
- 唯一性：`orders.order_no` 唯一索引 `ux_orders_order_no`；Application 生成后先查重，最多 3 次；并发撞车由唯一索引兜底，冲突返回 409（同一 DbContext 内不做 SaveChanges 重试）。
- 规则合规：不使用 `DateTime.Now/UtcNow`（`PlatformSeamTests` 强制），统一 `TimeProvider`。

## 4. 领域事件

| 事件 | 触发时机 | 消费方 |
|---|---|---|
| `OrderCreatedDomainEvent(OrderId, OrderNo, UserId, MerchantId, TotalAmount, Currency)` | `Order.Create` 成功后 `RaiseDomainEvent` | 本模块进程内通知（日志/后续扩展） |

- **本期不新增跨服务集成事件**：无消费方，避免空契约与版本负担；Payment 上下文落地时再引入 `food-ordering.order-placed`（Outbox + RabbitMQ）。
- 因此本期 **不建 `outbox_messages`**，模块内不注册 Outbox 写入器/投递器。

## 5. 命令 / 查询

| 名称 | 入参 | 出参 | 校验规则 |
|---|---|---|---|
| `CreateOrderCommand` | `UserId`、`MerchantId`、`Delivery(ReceiverName, Phone, Address)`、`Note?`、`Currency?`（默认 `CNY`）、`Items[{ MerchantId, ProductId, ProductName, UnitPrice, Quantity }]` | `CreateOrderResult(Id, OrderNo, Status, ItemsTotal, DiscountTotal, TotalAmount, Currency)` | 见下 |
| `GetOrderQuery` | `OrderId`、`UserId`（调用者身份） | `OrderDto?`（含 `Id/OrderNo/Status/Items/Delivery/Note/ItemsTotal/DiscountTotal/TotalAmount/Currency/CreatedAt`） | `OrderId`/`UserId` 非空 |

校验（FluentValidation，`ValidationBehavior` 统一执行）：

- `UserId` / `MerchantId`：`NotEmpty`
- `Currency`：为空时按 `CNY`；非空时必须等于 `CNY`（不符 → 400）
- `Note`：`MaximumLength(200)`
- `Delivery.ReceiverName`：`NotEmpty`、`MaximumLength(50)`
- `Delivery.Phone`：`NotEmpty`、手机号格式（A8）
- `Delivery.Address`：`NotEmpty`、`MaximumLength(200)`
- `Items`：`NotEmpty`；每项 `MerchantId/ProductId` 非空、`ProductName` 非空 ≤100、**`UnitPrice > 0`**、`Quantity > 0`
- 多商家、折扣/金额异常等业务冲突不写在 Validator 的「输入格式」层，交给聚合抛 `DomainException` → 409；币种不符属于输入校验 → 400（I10 仅作兜底）。

Handler 职责（只编排）：

- `CreateOrderCommandHandler`：生成订单号 → `Order.Create(...)` → 仓储 `AddAsync` → `IUnitOfWork.SaveChanges` → 派发领域事件并 `ClearDomainEvents` → 返回结果。
- `GetOrderQueryHandler`：按 ID 读取订单；**若订单不存在或 `order.UserId != query.UserId`，统一返回 `null`**（API 侧 404），并记录一条「越权/不存在」结构化日志（不记录订单内容）。

## 6. API

| 方法 | 路由 | 成功 | 失败 |
|---|---|---|---|
| `POST` | `/api/food-orders` | `201 Created` + `{ id, orderNo, status, itemsTotal, discountTotal, totalAmount, currency }`，`Location: /api/food-orders/{id}` | `400` 校验问题（含单价 ≤ 0、币种非 CNY）；`409` 领域冲突（多商家/金额异常）；`500` 未知 |
| `GET` | `/api/food-orders/{orderId}?userId={guid}` | `200` + 订单详情 | `400` 缺少/非法 `userId`；`404` 订单不存在**或不属于该用户**（不暴露存在性） |

- 路由使用 `/api/food-orders`，与示例 `Orders.Api` 的 `/api/orders` 显式区分；服务端口 `5111`。
- `userId` 作为查询参数是认证接缝的临时形态（A3）：接入 JwtBearer 后改为 `claims.sub`，并删除该参数。
- 端点只做绑定 → `mediator.Send` → 映射，不写业务逻辑；声明 `.Produces*`。
- 暴露 `/health`（含 `FoodOrderingDbContext` 检查）与 `/swagger`。

## 7. 持久化影响

- 新数据库 `yoursolution_foodordering`；连接串名 `FoodOrderingDb`；schema `foodordering`；迁移历史表 `foodordering.__ef_migrations_history`。
- 表 `orders`：`id`、`order_no`（unique `ux_orders_order_no`）、`user_id`、`merchant_id`、`status`（字符串）、`note`、`receiver_name`、`receiver_phone`、`receiver_address`、`packing_fee`、`delivery_fee`、`discount_total`（默认 0）、`currency`、`created_at`；金额 `numeric(18,2)`。
- 表 `order_items`：`id`、`order_id`（FK cascade）、`merchant_id`、`product_id`、`product_name`、`unit_price`、`unit_price_currency`、`quantity`。
- 折扣扩展：本期不建 `order_discounts` 明细表，只落 `discount_total` 快照列，保证「历史订单金额可复算」；`OrderDiscount` 集合由 EF `Ignore`，活动上下文落地时再加明细表（A10）。
- 与现有两库**零交叉**：无跨库外键、无跨 schema join。
- 初始迁移 `InitialCreate`（与示例同风格，迁移目录 `Persistence/Migrations`）。

## 8. 架构影响与门禁

- `YourSolution.slnx` 新增：模块 3 个项目（Domain/Application/Infrastructure，本期无 Contracts）+ `FoodOrdering.Api` + 3 个测试项目。
- `ArchitectureTests/LayerDependencyTests` 新增：FoodOrdering 分层与模块边界；`FoodOrdering.Api` 只组合本模块；不得引用 `Orders/Billing` 内部实现（若未来消费事件只允许引用对方 `Contracts`）。
- `docker-compose.yml`：新增 `foodordering-api`（5111）+ postgres init 脚本建库；Prometheus scrape 可选。
- `docs/architecture/overview.md` 与 `platform-roadmap.md` 登记新上下文；新增 ADR 0006（新限界上下文与独立服务、独立库、无集成事件、折扣扩展点）。

## 9. 风险与待确认项

| 编号 | 问题 | 影响 | 结论 / 建议 |
|---|---|---|---|
| A1 | 需求 AC1.1-5 要求「一个订单只能一个商家」，但餐品字段没有 `merchantId`，也没有 Catalog 可查 | 该验收标准当前无法校验 | ✅ 已确认：餐品入参与快照增加 `MerchantId`，聚合校验全部等于订单商家 |
| A2 | 单价由客户端提交，服务端不校验真实价格 | 可被篡改（如 0.01 元下单） | ✅ 已确认：本期接受并记录风险；下单接口仅在受信网关内暴露；Catalog 落地后改为服务端取价 |
| A3 | 无认证，`userId` 由请求传入 | 可伪造归属（含查询越权只需改参数） | ✅ 已确认：请求传 `userId` 作为认证接缝，接入 JwtBearer 后改为 `claims.sub` |
| A4 | 订单号时间口径 | 本地日期与订单号日期可能差 8 小时 | ✅ 已确认：**UTC**；展示业务时间用 `CreatedAt` |
| A5 | `Money` 舍入规则（示例用银行家舍入 `ToEven`） | 0.335 元等半值可能差 1 分 | ✅ 已确认：`AwayFromZero`（四舍五入），`MoneyTests` 固定行为 |
| A6 | 打包费/配送费「默认为 1/3 元」 | 后续可能按商家/距离浮动 | 本期常量 + 落库列；不建费率表 |
| A7 | 币种 | 多币种复杂度 | ✅ 已确认：默认且仅支持 `CNY`（I10 强制） |
| A8 | 手机号/姓名/地址规则未给出 | 校验过严或过松 | ✅ 已确认：手机号 `^1[3-9]\d{9}$`；姓名 ≤50；地址 ≤200 |
| A10 | 折扣明细持久化 | 后续活动需要明细与审计 | 本期只落 `discount_total`；活动上下文落地时新增 `order_discounts` 明细表 |

## 10. 设计评审（G1 自检）

- [x] 每条不变式都有失败语义（I1–I10：`DomainException` / 400 / 409 / 404）。
- [x] 每个命令、查询有校验规则；查询含归属校验语义（不存在与越权统一 404）。
- [x] 无跨聚合事务；单聚合 `Order` 承载一致性边界；折扣以聚合内只读集合预留。
- [x] 依赖方向合规：Domain 无框架依赖；Application 只用本模块 Domain/Contracts；Infrastructure 只实现本模块端口。
- [x] 任务可独立验收（见 `tasks.md`），顺序 Domain → Application → Infrastructure → Api → Tests → 部署/文档。
- [x] 折扣扩展点满足「只留公式与字段、不提前建活动域」的最小化原则。
