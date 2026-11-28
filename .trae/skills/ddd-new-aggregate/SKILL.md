---
name: ddd-new-aggregate
description: 在现有 DDD 模板中新增一个聚合（含实体、值对象、领域事件、仓储接口、EF 映射、迁移与领域单测）。当用户要求新建业务聚合、领域对象或新增一张业务表时使用。需求未建模时先走 ddd-architect。
---

# 新增聚合

## 前置

- 已确认聚合边界与不变式（无 `design.md` 时先请用户确认，不要臆造规则）。
- 阅读参照实现 `src/Modules/Orders/YourSolution.Orders.Domain/Orders/`。

## 步骤

### 1. Domain：`src/Modules/Orders/YourSolution.Orders.Domain/<上下文>/`

1. `<Aggregate> : AggregateRoot<Guid>`，私有无参构造（EF 用），静态 `Create(...)` 工厂。
2. 属性全部 `private set`；集合暴露为 `IReadOnlyCollection<T>`，字段 `private readonly List<T> _items = [];`。
3. 不变式在工厂/领域方法内校验，抛 `DomainException("可读的中文原因。")`。
4. 值对象继承 `ValueObject` 并实现 `GetEqualityComponents()`。
5. 领域事件放 `Events/`，`sealed record ... : IDomainEvent`，实现 `OccurredOn => DateTimeOffset.UtcNow`。
6. `I<Aggregate>Repository`：仅 `GetByIdAsync` + `AddAsync`。

### 2. Application：按需

- 新增通知类型与 `INotificationHandler<>`，并在 `Common/DomainEvents/DomainEventDispatcher` 增加 `switch` 分支。
- 用例实现交给 `ddd-new-usecase`。

### 3. Infrastructure：`Persistence/`

1. `Configurations/<Aggregate>Configuration.cs`：`ToTable("复数小写")`、`HasColumnName("snake_case")`、`ValueGeneratedNever()`、精度与长度。
2. 集合用 `OwnsMany`，值对象用 `OwnsOne`；计算属性 `builder.Ignore(...)`。
3. `Repositories/<Aggregate>Repository.cs` 实现领域仓储。
4. 在 `DependencyInjection.AddInfrastructure` 注册 `I<Aggregate>Repository`。

### 4. 迁移

```powershell
dotnet ef migrations add Add<Aggregate> --project src/Modules/Orders/YourSolution.Orders.Infrastructure --startup-project src/Services/Orders.Api --context OrdersDbContext --output-dir Persistence/Migrations
dotnet ef database update --project src/Modules/Orders/YourSolution.Orders.Infrastructure --startup-project src/Services/Orders.Api --context OrdersDbContext
```

检查生成的迁移：表名、列名、外键级联、`numeric(18,2)` 是否符合预期。

### 5. 测试

- `tests/YourSolution.Orders.Domain.UnitTests/<Aggregate>Tests.cs`：每条不变式一个正例 + 一个反例 + 一次状态迁移。
- 若新增表映射，补一条 `PersistenceSmokeTests` 风格的存取验证。

## 验收

```powershell
dotnet build YourSolution.slnx
dotnet test YourSolution.slnx
```

零警告、测试全绿、架构测试通过、迁移可应用。

## 禁止

- 聚合里注入仓储/服务/DbContext。
- 为“通用”而抽象泛型仓储或基类聚合（先在两个聚合出现重复后再抽象）。
- 跳过迁移直接改库。
