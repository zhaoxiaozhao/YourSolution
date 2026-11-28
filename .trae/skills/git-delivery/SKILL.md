---
name: git-delivery
description: 按仓库的 PR-only 流程交付变更：从 main 拉分支、提交、推送、创建 PR、等待 CI、squash 合并。当用户要求提交、推送、开 PR 或合并时使用。禁止直接推 main 与 force push。
---

# Git 交付（PR-only）

## 前置检查

1. 本地 `ddd-verify` 已通过：build 0 警告、测试全绿、迁移一致。
2. 工作区只含本次任务改动，且不超出 `docs/features/<slug>/design.md` 的允许路径。
3. 已在结果中保留 build/test/迁移的实际输出，用于填 PR。

## 步骤

### 1. 拉特性分支

```powershell
git fetch origin
git switch -c feature/<slug> origin/main
```

已在特性分支则跳过；`main` 受保护，不能直接提交。

### 2. 提交（只加明确文件）

```powershell
git add <file1> <file2>
git commit -m "feat: <一句话说明>"
```

- 禁止 `git add -A` / `git add .`（避免误提交敏感文件或无关改动）。
- 提交前缀：`feat` / `fix` / `refactor` / `test` / `docs` / `chore`。

### 3. 推送

```powershell
git push -u origin feature/<slug>
```

### 4. 创建 PR

```powershell
gh pr create --base main --title "<type>: <summary>" --body "<按 .github/PULL_REQUEST_TEMPLATE.md 填写的内容>"
```

PR 正文必须包含：变更范围、非目标、影响面自检、验证证据（实际输出）。

### 5. 等待 CI

```powershell
gh pr checks --watch
```

期望 `build-test` 与 `design-gate` 通过。改动 `src/` 时必须已更新 `docs/features/<slug>/design.md`（确属小修可加 `no-design` 标签豁免）。失败则在分支修复并再次推送，**不得**改 workflow 或 force push 绕过。

### 6. 合并（squash）

```powershell
gh pr merge --squash --delete-branch
```

## 停止并提问

- 工作区存在不属于本次任务的改动
- 需要 force push 或直推 `main`
- CI 失败且根因不属于本次改动
- 出现无法安全解决的合并冲突
- 需要修改 `.github/workflows/` 或 ruleset

## 禁止

- 直推 `main`、force push、跳过 CI
- CI 红灯时合并，或用 `--no-verify` 绕过
- `git add -A` / `git add .`

## 完成定义

- PR 已 squash 合并，`main` 上 `build-test` 通过，远程特性分支已删除
- 交付说明中包含变更范围与验证证据
