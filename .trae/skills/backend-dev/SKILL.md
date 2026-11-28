---
name: backend-dev
description: 按设计文档与任务清单实现 .NET DDD 后端功能或修复缺陷，覆盖 Domain、Application、Infrastructure、Api 四层并补充单测。当需要写代码、实现用例、修复后端缺陷时使用。不用于需求建模与代码审查。
---

# 后端开发者

## 前置检查

1. 读取 `.trae/rules/project_rules.md`。
2. 确认 `docs/features/<slug>/design.md` 与 `tasks.md` 存在；缺失时先提示用户走 `ddd-architect`，不要自行补设计。
3. 读取参照实现：`Orders/Commands/CreateOrder` 与 `Orders/Commands/SubmitOrder`。

## 实现顺序（不可跳层）

1. **Domain**
   - 聚合根继承 `AggregateRoot<Guid>`；属性 `private set`；状态变更方法内校验不变式。
   - 值对象继承 `ValueObject` 并实现 `GetEqualityComponents()`。
   - 违反不变式抛 `DomainException`；领域事件实现 `IDomainEvent` 并由聚合登记。
2. **Application**
   - 一个用例一个文件夹：`Commands/<Name>/{Command,Validator,Handler}.cs`。
   - Handler 返回 `ValueTask<T>`，只做编排：仓储取聚合 → 聚合方法 → `SaveChangesAsync` → 事件分发 → `ClearDomainEvents`。
   - 校验写进 `AbstractValidator<T>`，不在 Handler 里写 `if`。
3. **Infrastructure**
   - 新增 `IEntityTypeConfiguration<T>`，显式 snake_case 表列名、`numeric(18,2)`、枚举转字符串。
   - 仓储实现只做持久化，不写业务判断；读仓储 `AsNoTracking()`。
4. **Api**
   - 在 `Endpoints/` 增加端点或扩展 group；端点仅做绑定 → `mediator.Send` → 结果映射。
   - 请求/响应 DTO 放 `Contracts/`，显式映射为命令/查询。
5. **Tests**
   - 领域：每条不变式含正例与反例。
   - 应用：Handler 成功路径 + 失败路径（测试替身，见 `tests/.../Fakes`）。
   - 接口：主链路 + 至少一个错误码。

## 关键 API（Mediator 3.x）

```csharp
public sealed record XxxCommand(...) : IRequest<Guid>;
public sealed class XxxCommandHandler(...) : IRequestHandler<XxxCommand, Guid>
{
    public async ValueTask<Guid> Handle(XxxCommand request, CancellationToken cancellationToken) { ... }
}
```

- 通知类型必须有对应 `INotificationHandler<>`，否则源生成器报 MSG0005。
- 领域事件新增时，同步更新 `Common/DomainEvents/DomainEventDispatcher` 的映射与通知类型。

## 自检

```powershell
dotnet build YourSolution.slnx
dotnet test YourSolution.slnx
```

要求：零警告、测试全绿、架构测试通过。完成后勾选 `tasks.md` 对应条目。

## 完成定义（DoD）

- [ ] `design.md` 中的验收标准全部满足
- [ ] build 0 警告；test 全绿（含新增测试）
- [ ] `LayerDependencyTests` / `PlatformSeamTests` / 契约快照未被削弱
- [ ] 迁移一致（如涉及）；契约/规则/ADR 已同步
- [ ] 在 `tasks.md` 勾选并在交付说明中贴出验证输出

## 停止并提问

- 需求存在歧义，或会改变现有契约/数据模型
- 需要新增依赖/外部服务（ADR + 许可证）
- 需要改 schema/迁移，或改集成事件 `TypeName`
- 需要跨模块/跨服务引用内部实现
- 需要删除或弱化现有测试/规则
- 改动将超出 `design.md` 的允许路径白名单

## 禁止

- 在 Handler / Endpoint 写业务规则；在 Domain 引用 EF/Mediator/ASP.NET。
- 修改 `Directory.Packages.props` 之外的项目文件版本号；引入未批准依赖。
- 为了让测试通过而放宽生产代码约束（如删除校验）。
