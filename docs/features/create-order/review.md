# 创建订单 代码审查（模板样例）

## 结论：通过

## 阻断项（必须修）

无。

## 建议项（可后续）

1. `Persisted/order` 并发：`orders` 表缺少并发控制，两个并发提交可能都通过状态机校验。建议引入 PostgreSQL `xmin` 并发令牌并在 API 映射 409。
2. 领域事件可靠性：`DomainEventDispatcher` 在事务提交后同步分发，进程崩溃会丢失通知。高价值事件建议改为 Outbox + 后台投递。
3. `Order.Total` 每次遍历明细计算，当前规模可接受；若明细数量增大，可在查询侧 SQL 聚合而不是加载实体。
4. `appsettings.json` 含本地开发密码，生产环境应改用环境变量/密钥管理。

## 已确认良好

- 依赖方向由架构测试强制，Domain 无框架依赖。
- 不变式集中在聚合，Handler 仅编排，无业务 `if`。
- 校验统一在 `ValidationBehavior`，错误消息为可读中文。
- 读仓储 `AsNoTracking()`，未泄漏 `IQueryable`。
- 迁移表列名与映射一致，金额精度正确。
- 中文 UTF-8 存储经实际数据库验证。

## 引用条款

- `.trae/rules/project_rules.md` §2 分层与依赖铁律、§4 领域建模、§6 持久化、§7 API 约定。
