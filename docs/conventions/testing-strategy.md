# 测试策略

## 1. 分层与比例

| 层级 | 占比目标 | 关注点 | 是否依赖 IO |
|---|---|---|---|
| 领域单测 | ~50% | 不变式、值对象、状态迁移 | 否 |
| 应用单测 | ~25% | Handler 编排、分支、异常 | 否（测试替身） |
| 架构测试 | ~10% | 依赖方向、框架隔离 | 否 |
| 接口功能测试 | ~15% | 路由、序列化、状态码、端到端链路 | InMemory |

## 2. 命名与结构

- 方法名：`被测方法_条件_期望`，如 `Submit_Twice_ThrowsDomainException`。
- 一个测试只断言一个行为；多断言应属于同一行为的不同侧面。
- 使用 `[Fact]`；仅参数化同一逻辑时用 `[Theory]`。
- 断言统一 Shouldly：`ShouldBe`、`ShouldThrow`、`ShouldBeOfType`。

## 3. 测试替身

- 手写替身放 `tests/YourSolution.Application.UnitTests/Fakes/`，不引入 Moq（保持零额外依赖）。
- 只验证交互结果（保存次数、事件分发数量），不对实现细节做过度断言。
- 禁止 mock 领域对象。

## 4. 接口测试

- 使用 `ApiFactory : WebApplicationFactory<Program>`。
- 替换数据库时必须同时移除 Npgsql 的 EF 服务，否则会注册两个 Provider（见 `ApiFactory.RemoveEfCoreServices`）。
- InMemory 的限制：不校验关系约束、并发令牌、PG 特有类型。涉及这些特性时新增 Testcontainers 测试项目，不要放宽断言。

## 5. 必测清单

- 每条聚合不变式：一个正例、一个反例。
- 每个 Handler：成功、目标不存在、领域冲突（如适用）。
- 每个端点：主链路 + 至少一个错误码。
- 架构：四条依赖规则。

## 6. 覆盖率

- 不追求数字指标；以“不变式与错误分支是否覆盖”为准。
- 领域层与 Handler 的关键分支必须有测试，端点 Happy Path 必须有功能测试。

## 7. 门禁

```powershell
dotnet test YourSolution.slnx
```

- 全部通过；失败必须给出最小复现并定位归属层。
- 禁止跳过测试、禁止 `Thread.Sleep`、禁止为通过而放宽生产校验。
