# API 约定

## 1. 路由

- 统一前缀 `/api`，资源名小写复数：`/api/orders`。
- 子资源/动作：`POST /api/orders/{orderId:guid}/submit`。
- 查询参数：`?page=1&pageSize=20&status=Pending`，不把筛选条件塞进路径。
- 路由参数使用类型约束（`:guid`、`:int`）。

## 2. 方法与状态码

| 场景 | 方法 | 状态码 |
|---|---|---|
| 创建 | POST | 201 + `Location` |
| 查询单个 | GET | 200 / 404 |
| 查询列表 | GET | 200 + 分页信封 |
| 执行命令（无返回体） | POST | 204 |
| 参数校验失败 | 任意 | 400 + `ValidationProblemDetails` |
| 资源不存在 | 任意 | 404 + `ProblemDetails` |
| 违反领域规则 | 任意 | 409 + `ProblemDetails` |
| 未预期异常 | 任意 | 500（响应不含内部细节） |

新增端点必须声明 `.Produces*` 元数据，OpenAPI（`/openapi/v1.json`，仅 Development）才能完整。

## 3. 请求/响应契约

- 契约类型放 `Api/Contracts`，与 Application 的命令/查询显式映射（`ToCommand()` / `ToQuery()`）。
- 命名使用 camelCase JSON；枚举对外输出字符串。
- 金额字段以最小货币单位或 `decimal` + `currency` 成对出现，禁止裸数字无币种。
- 禁止直接把领域实体序列化返回。

## 4. 错误模型

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "请求参数校验失败",
  "status": 400,
  "detail": "请求参数校验失败。",
  "instance": "/api/orders",
  "errors": { "Lines": ["订单至少需要一条明细。"] }
}
```

- 所有异常路径由 `GlobalExceptionHandler` 输出，禁止端点内自定义错误结构。
- 500 响应不得返回堆栈或连接串；详细信息只写日志。

## 5. 版本与兼容

- 当前不做 URL 版本化；破坏性变更需新增 ADR 并同步前端。
- 新增可选字段视为兼容；删除/重命名字段为破坏性变更。
- 命令的幂等性由业务决定：重复提交返回 409，而不是静默成功。

## 6. 认证与租户（预留）

- 认证在 Api 层中间件完成，Application 只依赖用户上下文抽象。
- 多租户信息通过请求上下文注入，禁止在聚合内读取 `HttpContext`。

## 7. 分页（约定，按需实现）

```json
{ "items": [], "page": 1, "pageSize": 20, "total": 135 }
```

- `pageSize` 上限 100，默认 20；排序参数白名单校验。
