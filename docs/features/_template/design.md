# 设计：<任务名>

> 非平凡任务开工前必须先填完本文件；模板位于 `docs/features/_template/`。

## 1. 目标

- <1-3 句，描述要达成的业务行为>

## 2. 非目标（明确不做）

- <本次不做的范围，防止顺手重构/扩大爆炸半径>

## 3. 验收标准（可测）

- [ ] <可观测、可断言的行为 1>
- [ ] <可观测、可断言的行为 2>

## 4. 允许改动路径（白名单）

- src/Modules/<...>
- src/Services/<...>
- tests/<...>
- docs/features/<slug>/

> 白名单外文件禁止改动；确需改动时先在任务中增加路径并说明原因。

## 5. 必须运行的验证

- [ ] `dotnet build YourSolution.slnx`（0 警告）
- [ ] `dotnet test YourSolution.slnx`（全绿，含 e2e）
- [ ] `dotnet ef migrations has-pending-model-changes` ×2（涉及持久化时）
- [ ] 在交付说明/PR 中贴出以上命令的实际输出

## 6. 停止并提问的触发条件

- 需求存在歧义，或会改变现有契约/数据模型
- 需要新增 NuGet 或外部服务（ADR + 许可证检查）
- 需要改 schema/迁移，或改集成事件 `TypeName`
- 需要跨模块/跨服务引用内部实现
- 需要删除或弱化现有测试/规则
- 规则与代码出现冲突

## 7. 决策与 ADR

- 是否需要 ADR：是 / 否
- ADR 链接：<docs/architecture/adr/...>
