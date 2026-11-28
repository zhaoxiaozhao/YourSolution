---
name: ddd-verify
description: 一键执行本项目的质量校验：构建零警告、全部测试（含 Testcontainers 跨服务 e2e）、模块与服务边界、双库迁移一致性，并在需要时启动双服务 + Billing.Worker + RabbitMQ 做真实冒烟。当用户要求验证、跑测试、检查是否可合并时使用。
---

# 项目校验（多服务）

## 快速校验（默认）

```powershell
dotnet build YourSolution.slnx
dotnet test YourSolution.slnx
```

判定标准：

- build `0 个警告、0 个错误`（警告即失败）。
- 八个测试项目全绿（当前基线 48 个）：
  - Orders.Domain 12 / Orders.Application 7
  - Billing.Domain 5 / Billing.Application 4
  - Orders.Api.Functional 4 / Billing.Api.Functional 3
  - Architecture 12（含服务宿主互不引用对方内部 + 平台接缝/契约门禁）
  - EndToEnd 1（Testcontainers：2×PostgreSQL + RabbitMQ）
- 架构测试失败＝服务/模块边界被破坏，必须修代码，不得改测试。
- e2e 需要本机 Docker（Testcontainers 自起容器）。

## 双库迁移一致性

```powershell
dotnet ef migrations has-pending-model-changes --project src/Modules/Orders/YourSolution.Orders.Infrastructure --startup-project src/Services/Orders.Api --context OrdersDbContext
dotnet ef migrations has-pending-model-changes --project src/Modules/Billing/YourSolution.Billing.Infrastructure --startup-project src/Services/Billing.Api --context BillingDbContext
```

两者都输出 `No changes have been detected` 才算通过。

## 真实冒烟（可选，需 Docker）

```powershell
docker compose up -d   # postgres(5433, 双库) + rabbitmq(5672) + orders-api(5101) + billing-api(5102) + billing-worker

# 或本地直跑（先只起 postgres/rabbitmq）
# dotnet run --project src/Services/Orders.Api  --urls http://localhost:5101
# dotnet run --project src/Services/Billing.Api --urls http://localhost:5102
# dotnet run --project src/Services/Billing.Worker
```

```powershell
$body = '{"customerName":"冒烟测试","currency":"CNY","lines":[{"productName":"商品A","unitPrice":10.00,"quantity":2}]}'
$created = Invoke-RestMethod -Uri "http://localhost:5101/api/orders" -Method Post `
  -ContentType "application/json; charset=utf-8" `
  -Body ([System.Text.Encoding]::UTF8.GetBytes($body))
Invoke-WebRequest "http://localhost:5101/api/orders/$($created.id)/submit" -Method Post

Start-Sleep -Seconds 3
$invoice = Invoke-RestMethod "http://localhost:5102/api/invoices/by-order/$($created.id)"
$invoice.status   # 期望 Issued，amount = 20.00

Invoke-WebRequest "http://localhost:5102/api/invoices/$($invoice.id)/void" -Method Post
(Invoke-RestMethod "http://localhost:5102/api/invoices/$($invoice.id)").status  # 期望 Voided
```

注意：

- PowerShell 5.1 传字符串会以非 UTF-8 发送导致中文变 `?`，必须显式 `UTF8.GetBytes`。
- RabbitMQ 必须可用；用户为 `yoursolution/yoursolution`（`guest` 仅 loopback，容器连接会被拒）。
- 消费在 `Billing.Worker` 进程；未启动 Worker 时订单不会开票（`Billing.Api` 不注册消费者）。
- 两个 API 的 Swagger：`http://localhost:5101/swagger`、`http://localhost:5102/swagger`。
- 若发票迟迟不出现：先看 `yoursolution_orders.outbox_messages`（`processed_at` / `retry_count` / `error`），再看 Worker 日志与 `billing.order-submitted.dlq`。

## 报告格式

```markdown
## 校验结果
| 项目 | 命令 | 结果 |
|---|---|---|
| 构建 | dotnet build YourSolution.slnx | 通过（0 警告） |
| 单测 | dotnet test YourSolution.slnx | 48/48（含 e2e） |
| 迁移 | has-pending-model-changes ×2 | 一致 |
| 冒烟 | 下单(5101)→Outbox→RabbitMQ→Billing.Worker 开票→查询(5102)→作废 | 通过 |
## 阻塞项
```

## 禁止

- 用 `--no-build`、跳过测试、降低 `TreatWarningsAsErrors` 让校验“通过”。
- 校验失败只报“失败”而不给出错误摘要与归属服务/模块。
