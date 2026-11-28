# 创建订单 测试报告（模板样例）

## 覆盖范围

| 编号 | 场景 | 层级 | 结果 |
|---|---|---|---|
| TC-01 | 合法两行明细创建，总额 498.90 | Domain | 通过 |
| TC-02 | 空明细创建 | Domain | 通过（DomainException） |
| TC-03 | 客户名为空 | Domain | 通过（DomainException） |
| TC-04 | 数量为 0 | Domain | 通过（DomainException） |
| TC-05 | 提交后状态与事件 | Domain | 通过 |
| TC-06 | 重复提交 | Domain | 通过（DomainException） |
| TC-07 | 币种不同相加 | Domain | 通过（DomainException） |
| TC-08 | 负数金额、非法币种 | Domain | 通过 |
| TC-09 | 四位银行家舍入 | Domain | 通过 |
| TC-10 | Handler 持久化/保存/事件分发 | Application | 通过 |
| TC-11 | Validator 正常与多错误 | Application | 通过 |
| TC-12 | 提交不存在订单 | Application | 通过（NotFoundException） |
| TC-13 | 创建→查询→提交全链路 | Functional | 通过 |
| TC-14 | 非法载荷 400 | Functional | 通过 |
| TC-15 | 提交不存在 404 | Functional | 通过 |
| TC-16 | 重复提交 409 | Functional | 通过 |
| TC-17 | EF 映射存取 | Functional | 通过 |
| TC-18 | 四条依赖规则 | Architecture | 通过 |

## 执行结果

```text
dotnet test YourSolution.slnx
Domain.UnitTests        12/12
Application.UnitTests    6/6
ArchitectureTests        5/5
Api.FunctionalTests      5/5
```

## 缺陷

| 编号 | 严重度 | 复现步骤 | 期望 | 实际 | 归属层 |
|---|---|---|---|---|---|
| BUG-01 | 高 | 功能测试替换为 InMemory 后调用 POST | 201 | 500 | Infrastructure（测试装配） |

根因：仅移除 `DbContextOptions` 未移除 Npgsql 提供程序，容器内注册了两个数据库 Provider。
修复：`ApiFactory.RemoveEfCoreServices` 同时移除 `Microsoft.EntityFrameworkCore` 与 `Npgsql.EntityFrameworkCore` 前缀的服务。

## 回归清单

- [x] 创建订单金额计算
- [x] 重复提交冲突
- [x] 不存在资源 404
- [x] 中文内容 UTF-8 落库（`encode(convert_to(...,'UTF8'),'hex')` 校验）
