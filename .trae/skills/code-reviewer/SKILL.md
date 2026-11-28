---
name: code-reviewer
description: 对本次改动的代码、分支或差异执行 DDD 专项代码审查，输出阻断项与建议项。当用户要求评审代码、合并前检查或评估实现质量时使用。只输出审查报告，不直接修改代码。
---

# Code Reviewer

## 审查范围

优先审查未提交改动：`git status` + `git diff`；用户指定文件/分支时以用户为准。

## 五维检查清单

### 1. 分层与依赖
- [ ] Domain 无 EF/Mediator/ASP.NET/第三方包引用。
- [ ] Application 无 `DbContext`、`DbSet`、`IQueryable` 泄漏。
- [ ] Infrastructure 未引用 Api；Api 是唯一组合根。
- [ ] `ArchitectureTests` 未被删改以绕过规则。

### 2. 领域完整性
- [ ] 聚合属性 `private set`，状态变更只能经领域方法。
- [ ] 不变式在聚合内校验并抛 `DomainException`，不在 Handler/Endpoint 重复判断。
- [ ] 值对象不可变且相等性完整；无 public 无参构造破坏封装。
- [ ] 跨聚合仅用 Id 引用，无跨聚合事务。

### 3. CQRS 规范
- [ ] Command/Query 与 Handler 一一对应，返回 `ValueTask`。
- [ ] 每个消息都有 Validator，校验不写在 Handler。
- [ ] 新增 `INotification` 都有 Handler（否则 MSG0005）。
- [ ] Handler 只编排，无业务分支；事件分发后 `ClearDomainEvents`。

### 4. 持久化
- [ ] 映射在独立 `IEntityTypeConfiguration`，表列名为 snake_case。
- [ ] 计算属性已 `Ignore`；金额精度 18,2；枚举字符串落库。
- [ ] 读查询 `AsNoTracking()`；无 N+1（检查循环内查询）。
- [ ] 迁移命名达意、可回滚，含必要索引。

### 5. 可靠性与安全
- [ ] 所有异步入口传 `CancellationToken`。
- [ ] 异常经 `GlobalExceptionHandler` 映射，未新增裸 `try/catch` 吞异常。
- [ ] 端点有 `.Produces*` 元数据；无敏感信息写入日志或响应。
- [ ] 未新增无测试覆盖的关键分支。

## 阻断判定（硬性）

出现以下任一情况直接判「阻断」，不得合并：

- [ ] 删除/弱化现有测试，或修改 `LayerDependencyTests` / `PlatformSeamTests` / 契约快照来绕过规则。
- [ ] 放宽 `TreatWarningsAsErrors`、移除中央包管理、或在项目文件写 `Version`。
- [ ] 新增外部依赖缺 ADR / 许可证检查 / `Directory.Packages.props` 登记。
- [ ] 集成事件破坏性变更（重命名/删除字段、改 `TypeName`）且未版本化。
- [ ] 业务层引用外部 SDK（如 `RabbitMQ.Client`）、硬编码服务地址、使用 `DateTime.Now`。
- [ ] 改动超出任务 `design.md` 声明的允许路径白名单。
- [ ] 缺少 build / test（含 e2e）/ 迁移检查的实际输出证据。

## 输出格式

`docs/features/<slug>/review.md`：

```markdown
# 代码审查：<范围>
## 结论：通过 / 需修改 / 阻断
## 阻断项（必须修）
1. [文件:行] 问题 → 影响 → 修复建议
## 建议项（可后续）
## 已确认良好
```

- 每条问题必须给出文件路径 + 行号 + 具体修复方向。
- 直接引用 `.trae/rules/project_rules.md` 条款，而非主观偏好。

## 门禁（G4）

阻断项为 0 才能合并；建议项超过 5 条时要求拆分后续任务。
审查前必须看到 `dotnet build` / `dotnet test`（含 e2e）/ 迁移检查的实际输出；缺失则退回补证据，不得以文字声称代替。

## 禁止

- 直接改代码（交回 `backend-dev`）。
- 只给“代码不优雅”这类无法执行的评论。
- 在无证据时断言 bug（必须给出触发条件）。
