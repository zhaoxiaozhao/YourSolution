# DDD 建模准则

## 1. 聚合

- 聚合是**事务边界**：一次 `SaveChanges` 只改一个聚合实例。
- 聚合应尽量小：优先用值对象替代子实体；子实体超过 3 个通常意味着边界过宽。
- 外部只能通过聚合根访问内部实体，且只暴露 `IReadOnlyCollection`。
- 聚合不持有其他聚合实例，只用 Id 引用；需要跨聚合一致性时用领域事件 + 最终一致。

## 2. 不变式

- 每条不变式必须在聚合方法内校验，失败抛 `DomainException`，消息写明“哪个规则、当前值、期望”。
- Handler/Endpoint 不重复校验业务规则；那里只做输入格式校验（Validator）。
- 允许构造出合法对象：工厂方法负责组装并保证初始状态合法。

```csharp
// 正确：规则在聚合内
public void Submit()
{
    if (Status != OrderStatus.Pending)
        throw new DomainException($"仅待提交订单可以提交，当前状态为 {Status}。");
    Status = OrderStatus.Submitted;
    RaiseDomainEvent(new OrderSubmittedDomainEvent(Id, Total.Amount, Currency));
}
```

## 3. 值对象

- 不可变；所有校验在构造函数完成。
- 相等性由全部组成属性决定（`GetEqualityComponents`）。
- 金额、货币、地址、区间等优先建值对象，禁止用裸 `decimal` + `string` 组合在层间传递。
- 值对象可以包含行为（如 `Money.operator +`），但不得依赖外部服务。

## 4. 领域事件

- 命名用过去式：`OrderCreatedDomainEvent`。
- 只能由聚合 `RaiseDomainEvent` 登记，禁止在 Handler 里手工 new。
- 分发时机：`SaveChangesAsync` 成功之后；通过 `DomainEventDispatcher` 映射为应用层通知。
- 订阅者必须是幂等的；失败不应回滚已提交事务（需要时改 Outbox）。

## 5. 仓储

- 一个聚合一个仓储，接口在 Domain，实现在 Infrastructure。
- 只提供聚合粒度方法：`GetByIdAsync`、`AddAsync`（必要时 `Remove`）。
- 禁止返回 `IQueryable`、禁止在仓储里做业务判断。
- 列表/报表/复杂筛选走查询侧 `I<Aggregate>ReadRepository`，直出 DTO。

## 6. 应用服务与 CQRS

| 关注点 | 命令 | 查询 |
|---|---|---|
| 是否加载聚合 | 是 | 否 |
| 是否写库 | 是 | 否 |
| 返回 | 结果标识或状态 | DTO / 分页结果 |
| 校验 | Validator | Validator |
| 事务 | 显式 `IUnitOfWork` | 无 |

Handler 的职责只有：取聚合 → 调领域方法 → 提交 → 分发事件。出现 `if` 业务分支说明规则放错了层。

## 7. 防腐层

- 外部系统（支付、消息、第三方 API）通过 Infrastructure 的适配器实现 Application 定义的接口。
- 外部 DTO 不得进入 Domain；转换在适配器或 Application 映射中完成。
- 外部失败转换为应用异常（`NotFoundException` 或自定义），由 API 层统一映射。

## 8. 反模式清单

| 反模式 | 替代做法 |
|---|---|
| 贫血模型 + Service 层堆业务 | 规则下沉到聚合方法 |
| 泛型仓储 `IRepository<T>` | 每个聚合独立接口 |
| 聚合间对象导航 | 使用 Id + 领域事件 |
| Handler 里写 SQL/LINQ 查询 | 查询侧 ReadRepository |
| 用领域事件做同步强一致 | 同一聚合内直接调用 |
