# 创建订单 任务清单（模板样例）

- [x] T1 Domain：`Order`/`OrderLine`/`Money`/领域事件/`IOrderRepository`
  - 验收：`OrderTests`、`MoneyTests` 通过
- [x] T2 Application：`CreateOrderCommand` + Validator + Handler
  - 验收：`CreateOrderCommandHandlerTests`、`CreateOrderCommandValidatorTests` 通过
- [x] T3 Application：`SubmitOrderCommand`、`GetOrderQuery` 与通知处理器
  - 验收：`SubmitOrderCommandHandlerTests` 通过
- [x] T4 Infrastructure：`AppDbContext`、`OrderConfiguration`、读写仓储、DI
  - 验收：`PersistenceSmokeTests` 通过，迁移可应用
- [x] T5 Api：三个端点、契约映射、`GlobalExceptionHandler`
  - 验收：`OrderEndpointsTests` 主链路 + 400/404/409
- [x] T6 迁移：`InitialCreate` 生成并在 PostgreSQL 16 上应用
  - 验收：`dotnet ef database update` 成功
- [x] T7 架构测试：四条依赖规则
  - 验收：`ArchitectureTests` 全绿

## 后续可拆任务

- [ ] 订单取消用例（新增 `Cancel` 不变式与领域事件）
- [ ] 订单列表分页查询（`GetOrdersQuery` + 分页信封）
- [ ] 乐观并发（`xmin` 并发令牌 + 409 映射）
