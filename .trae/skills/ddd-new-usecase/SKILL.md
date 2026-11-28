---
name: ddd-new-usecase
description: 在现有 DDD 模板中新增一个完整用例（Command 或 Query + Validator + Handler + API 端点 + 测试），保持与现有 Order 用例一致的分层与写法。当用户要新增业务操作或查询接口时使用。
---

# 新增用例

## 前置

- 已确定用例名称、入参、出参与失败语义（未确定时先向用户确认）。
- 参照实现：`Application/Orders/Commands/CreateOrder`、`Orders/Queries/GetOrder`。

## 命令用例（写操作）

### 1. Command

`src/Modules/Orders/YourSolution.Orders.Application/<上下文>/Commands/<Name>/<Name>Command.cs`

```csharp
public sealed record XxxCommand(Guid AggregateId, ...) : IRequest<TResult>;
```

### 2. Validator

`<Name>CommandValidator.cs`：所有入参都要有规则，错误消息使用中文完整句子。

```csharp
public sealed class XxxCommandValidator : AbstractValidator<XxxCommand>
{
    public XxxCommandValidator()
    {
        RuleFor(command => command.AggregateId).NotEmpty().WithMessage("标识不能为空。");
    }
}
```

### 3. Handler

```csharp
public sealed class XxxCommandHandler(
    I<Aggregate>Repository repository,
    IUnitOfWork unitOfWork,
    IDomainEventDispatcher domainEventDispatcher)
    : IRequestHandler<XxxCommand, TResult>
{
    public async ValueTask<TResult> Handle(XxxCommand request, CancellationToken cancellationToken)
    {
        var aggregate = await repository.GetByIdAsync(request.AggregateId, cancellationToken)
                        ?? throw new NotFoundException("<资源>", request.AggregateId);

        aggregate.<DomainMethod>();

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await domainEventDispatcher.DispatchAsync(aggregate.DomainEvents, cancellationToken);
        aggregate.ClearDomainEvents();

        return ...;
    }
}
```

- 业务判断必须下沉到聚合方法，Handler 不做 `if (status == ...)`。
- 新增领域事件时同步补：通知类型、`INotificationHandler<>`、Dispatcher 映射。

## 查询用例（读操作）

1. `<Name>Query : IRequest<Dto?>` + Handler 注入 `I<Aggregate>ReadRepository`，一行委派。
2. 读仓储在 `Infrastructure/Persistence/Repositories` 内用 `AsNoTracking()` 查询并投影为 DTO。
3. 禁止在 Application 暴露 `IQueryable` 或 EF 类型。

## API 端点

在 `src/Services/<Module>.Api/Endpoints/` 对应 group 增加（Orders → `Orders.Api`，Billing → `Billing.Api`）：

```csharp
group.MapPost("/{id:guid}/<action>", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
{
    await mediator.Send(new XxxCommand(id), cancellationToken);
    return Results.NoContent();
})
.WithName("Xxx")
.Produces(StatusCodes.Status204NoContent)
.ProducesProblem(StatusCodes.Status404NotFound)
.ProducesProblem(StatusCodes.Status409Conflict);
```

请求体 DTO 放 `src/Services/<Module>.Api/Contracts`，并提供显式 `ToCommand()` 映射扩展。

## 测试

- `Application.UnitTests`：成功路径 + 未找到 + 领域冲突。
- `Api.FunctionalTests`：主链路 + 至少一个错误码。
- 领域规则已变更时，同步更新 `Domain.UnitTests`。

## 验收

```powershell
dotnet build YourSolution.slnx; dotnet test YourSolution.slnx
```

## 禁止

- 端点内写业务逻辑；Handler 内 `try/catch` 吞异常。
- 一个 Command 同时承担多个业务意图（应拆成多个用例）。
- 忘记注册通知处理器导致 MSG0005。
