---
name: ef-migration
description: 生成、审查、应用或回滚 EF Core 数据库迁移。当实体/映射变更后需要同步数据库结构，或需要排查迁移失败时使用。本项目有两个服务、两个独立数据库与两个 DbContext，必须显式指定 --context 与对应 --startup-project。
---

# EF Core 迁移（多服务、双独立库）

## 上下文与项目

| 服务 | DbContext | database | Infrastructure 项目 | startup-project | schema |
|---|---|---|---|---|---|
| Orders | `OrdersDbContext` | `yoursolution_orders` | `src/Modules/Orders/YourSolution.Orders.Infrastructure` | `src/Services/Orders.Api` | `orders` |
| Billing | `BillingDbContext` | `yoursolution_billing` | `src/Modules/Billing/YourSolution.Billing.Infrastructure` | `src/Services/Billing.Api` | `billing` |

- 两个库物理隔离，各自独立迁移历史表：`orders.__ef_migrations_history`、`billing.__ef_migrations_history`。
- 设计时工厂 `OrdersDbContextFactory` / `BillingDbContextFactory` 提供默认连接串；因此 `dotnet ef` 不依赖启动 API。
- `dotnet-ef` 为本地工具（`dotnet-tools.json` 10.0.15），首次使用先 `dotnet tool restore`。

## 生成

```powershell
# Orders（yoursolution_orders）
dotnet ef migrations add <PascalCaseName> --project src/Modules/Orders/YourSolution.Orders.Infrastructure --startup-project src/Services/Orders.Api --context OrdersDbContext --output-dir Persistence/Migrations

# Billing（yoursolution_billing）
dotnet ef migrations add <PascalCaseName> --project src/Modules/Billing/YourSolution.Billing.Infrastructure --startup-project src/Services/Billing.Api --context BillingDbContext --output-dir Persistence/Migrations
```

命名表达意图：`AddOrderRemark`、`AddInvoiceDueDate`。

## 审查（必做）

- [ ] 表列名 snake_case，且位于正确 schema（订单相关在 `orders`，发票在 `billing`）。
- [ ] 未出现跨库/跨 schema 外键或引用其他服务表。
- [ ] 金额 `numeric(18,2)`；枚举列有长度限制。
- [ ] 聚合内集合 Cascade，跨服务禁止外键。
- [ ] 新增非空列提供 `defaultValue` 或分两步。
- [ ] 幂等键（如 `ux_invoices_order_id`）未被删除。
- [ ] `Down()` 可回滚；重命名请手改为 `RenameColumn`。

## 应用与回滚

```powershell
docker compose up -d   # postgres 5433，init 脚本已创建 yoursolution_orders / yoursolution_billing

dotnet ef database update --project src/Modules/Orders/YourSolution.Orders.Infrastructure --startup-project src/Services/Orders.Api --context OrdersDbContext
dotnet ef database update --project src/Modules/Billing/YourSolution.Billing.Infrastructure --startup-project src/Services/Billing.Api --context BillingDbContext

dotnet ef migrations remove --project <模块 Infrastructure 路径> --startup-project <对应服务项目> --context <DbContext>
```

- 默认连接串：`Host=localhost;Port=5433;Database=yoursolution_orders|yoursolution_billing;Username=postgres;Password=postgres`。
- 覆盖连接串：环境变量 `YOURSOLUTION_DB`（一次只影响一个上下文，按需切换目标库）。
- 迁移历史表按 schema 隔离（`orders.__ef_migrations_history`、`billing.__ef_migrations_history`）。
- 两库独立演进：改 Orders 只加 Orders 迁移，不要在两库间建外键。
- 已发布到共享环境的迁移禁止 `migrations remove`，改为新增修正迁移。

## 故障排查

| 现象 | 排查 |
|---|---|
| 提示多个 DbContext | 漏了 `--context` |
| 连到错误数据库 | 检查 `--startup-project` 是否为对应服务；确认未误设 `YOURSOLUTION_DB` |
| schema 不存在 | 确认迁移中生成 `EnsureSchema`，必要时手工执行 `CREATE SCHEMA` |
| 库不存在 | 确认 compose 的 init 脚本已建库，或手工 `CREATE DATABASE` |
| 表已存在 | 检查对应 schema 的迁移历史表 |
| 模型与快照冲突 | 删除未应用的迁移后重新生成，勿手改快照 |

## 验收

- 两个独立库均可从零应用各自迁移。
- 至少一次 `database update` 验证。
- `dotnet build` 零警告。
