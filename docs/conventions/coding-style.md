# C# 编码规范

## 1. 基础

- `file-scoped namespace`；`using` 置于文件顶部，`System.*` 在前。
- 所有类型默认 `sealed`，除非明确需要继承。
- 可空引用类型必须正确标注；禁止用 `!` 掩盖真实的空风险（EF 物化字段除外，并注明原因）。
- 一个文件一个公开类型；文件名与类型名一致。
- 禁止 `#region`；用文件夹与命名表达结构。

## 2. 命名

| 元素 | 规则 | 示例 |
|---|---|---|
| 类型/方法/属性 | PascalCase | `CreateOrderCommandHandler` |
| 参数/局部变量 | camelCase | `orderId` |
| 私有字段 | `_camelCase` | `_lines` |
| 异步方法 | 后缀 `Async` | `GetByIdAsync` |
| 接口 | `I` 前缀 | `IOrderRepository` |
| 命令/查询 | 动词 + 名词 + `Command/Query` | `SubmitOrderCommand` |
| 领域事件 | 过去式 + `DomainEvent` | `OrderCreatedDomainEvent` |
| 通知 | 过去式 + `Notification` | `OrderCreatedNotification` |
| 测试 | `Method_Condition_Expected` | `Submit_Twice_ThrowsDomainException` |

## 3. 方法设计

- 单个方法不超过约 30 行；超过时先考虑是否职责过多。
- 参数超过 4 个时用具名 record 承载。
- 禁止返回 `null` 表示失败：用异常（领域/应用）或 `Result`（当前模板使用异常）。
- 异步方法一律 `async` + `await`，禁止 `.Result` / `.Wait()`。
- 所有公开异步方法接受 `CancellationToken` 并向下传递。

## 4. 构造函数与依赖

- 使用主构造函数注入依赖（C# 12），字段保持 `private readonly` 语义。
- 禁止服务定位器（`IServiceProvider.GetService`）与静态可变状态。
- Handler/Endpoint 不 `new` 领域对象以外的服务。

## 5. 注释

- 只注释“为什么”，不注释“是什么”。
- 领域规则、非显然的取舍（如 `PropertyAccessMode.Field`）、第三方兼容处理必须写注释。
- 公开 API 用中文 XML 注释；内部实现尽量用命名表达意图。

## 6. 异常

- 领域层：`DomainException`，仅表达业务规则冲突。
- 应用层：`NotFoundException`、`RequestValidationException`。
- 技术异常不包装、不吞掉，交给 `GlobalExceptionHandler` 统一处理与记录。
- 禁止为空 `catch {}`。

## 7. 格式与静态检查

- 由 `.editorconfig` 约束；`dotnet build` 零警告是准入条件。
- 提交前执行 `dotnet format --verify-no-changes`（可选，CI 可开启）。
