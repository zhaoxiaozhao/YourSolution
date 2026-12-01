# 任务清单：FoodOrdering 下单领域（YCB-001）

> 对应设计：`docs/features/food-ordering/design.md` v3（含实现偏差说明）。
> 执行顺序：T0 → T1 → T2 → T3 → T4 → T5 → T6 → T7 → T8 → T9 → T10（均已完成）。
> 每个任务完成即跑 `dotnet build YourSolution.slnx`；全部完成后跑 `ddd-verify`。

## 阶段 0：评审与准备

- [x] T0 设计评审（G1）：A1 取「餐品带 merchantId」、A3 取「请求传 userId」、A5 取「AwayFromZero」、A8 取「手机号 `^1[3-9]\d{9}$` / 姓名 ≤50 / 地址 ≤200」— 验收：结论记录在「评审记录」
  - 已确认：A4 订单号用 UTC；A7 币种默认且仅支持 CNY；折扣仅留公式与 `discount_total` 字段；餐品单价必须 > 0；查询需校验归属。

## 阶段 1：Domain（无框架依赖）

- [x] T1 `YourSolution.FoodOrdering.Domain`：`Money`、`OrderNo`、`DeliveryInfo`、`OrderItem`、`OrderItemDraft`、`OrderDiscount`、`OrderStatus(+Codes)`、`Order`、`OrderCreatedDomainEvent`、`IOrderRepository` — 验收：Domain 单测覆盖 I1–I10 反例
- [x] T2 Domain 单测：金额公式、单价 0/负数、数量 0、多商家、空明细、备注 201、订单号 20 位、初始状态、币种、折扣上下界 — 验收：`dotnet test` 该工程 34 项全绿

## 阶段 2：Application（只编排）

- [x] T3 `YourSolution.FoodOrdering.Application`：`CreateOrderCommand/Validator/Handler`、`GetOrderQuery/Validator/Handler`、`IOrderNoGenerator`、`IUnitOfWork`、DTO、领域事件分发与通知 Handler、DI 注册 — 验收：Validator 正反例；Handler 编排；查询归属返回 null
- [x] T4 Application 单测：生成器调用与订单号查重重试、`AddAsync`/`SaveChanges`、事件派发并清空、查询本人/他人/不存在 — 验收：`YourSolution.FoodOrdering.Application.UnitTests` 19 项全绿

## 阶段 3：Infrastructure（持久化与外部实现）

- [x] T5 `YourSolution.FoodOrdering.Infrastructure`：`FoodOrderingDbContext`（schema `foodordering`，唯一订单号冲突翻译为 409）、`OrderConfiguration`（`ux_orders_order_no`、`discount_total`、FK cascade、`OrderDiscount` Ignore）、`OrderRepository`、`OrderReadRepository`、`OrderNoGenerator`（`TimeProvider` UTC + 6 位随机数）、`DependencyInjection`（延迟读取 `FoodOrderingDb`） — 验收：生成器单测与迁移结构一致
- [x] T6 初始迁移 `InitialCreate`（`20261201071437_InitialCreate`）— 验收：应用到 `yoursolution_foodordering`；`has-pending-model-changes` 为 No changes

## 阶段 4：Api（宿主）

- [x] T7 `src/Services/FoodOrdering.Api`：`Program.cs`、`FoodOrderEndpoints`（`POST /api/food-orders`、`GET /api/food-orders/{id}?userId=`）、Contracts、`appsettings.json`（5111 / `FoodOrderingDb`） — 验收：POST 201、GET 本人 200 / 他人 404、`/health` 200
- [x] T8 API 功能测试：201 主链路与金额/状态、缺配送 400、单价 0 400、币种非 CNY 400、多商家 409、查询本人 200 / 他人与不存在 404 — 验收：`YourSolution.FoodOrdering.Api.FunctionalTests` 8 项全绿

## 阶段 5：边界与部署

- [x] T9 架构门禁：`YourSolution.slnx` 增加新项目；`LayerDependencyTests` 增加 FoodOrdering 分层/宿主/模块互不引用断言；`PlatformSeamTests` 纳入新程序集 — 验收：`ArchitectureTests` 13 项全绿
- [x] T10 部署与文档：`docker-compose.yml` 增加 `foodordering-api`（5111）；`docker/postgres/init` 建库；`docker/foodordering-api.Dockerfile`；Prometheus target；`overview.md` / `platform-roadmap.md` 登记；ADR 0006 — 验收：compose 配置有效

## 完成定义（DoD）

- [x] `design.md` 已确认的验收标准全部满足（A1–A3、A5、A8 结论落地）
- [x] `dotnet build YourSolution.slnx` 零警告
- [x] `dotnet test YourSolution.slnx` 全绿（含原 56 项回归 + 新增 61 项）
- [x] `dotnet ef migrations has-pending-model-changes` ×3 均为 No changes
- [x] `ArchitectureTests` 覆盖新宿主与模块边界
- [x] 文档/ADR/路线图已同步，PR 中贴出真实输出

## 评审记录

| 日期 | 结论 | 待办 |
|---|---|---|
| 2026-12-01 | v1 评审：需补订单号时区、折扣扩展、非 0 校验、币种、查询归属 | 已按反馈修订为 v2 |
| 2026-12-01 | v2 评审通过：按推荐默认值执行（A1 餐品带 merchantId、A5 AwayFromZero、A8 手机号规则、越权 404） | 进入实现 |
| 2026-12-01 | 实现完成（v3）：3 个项目无 Contracts、OrderNo 存 string、冲突返回 409、Discounts 由 EF Ignore | 代码审查 + PR |
