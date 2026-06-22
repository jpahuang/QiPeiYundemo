# 汽配云 SaaS 学习平台 - 使用教程

> 基于 ASP.NET Core MVC + EF Core 的汽车配件管理 SaaS 演示平台 V1.0
> .NET 10 + C# 12 + ASP.NET Core MVC 8.0 + EF Core 8.0 + SQLite + Tabler UI + Identity

---

## 第一次开（完整 4 步 / 30 秒）

双击 `install.bat` —— 会自动：

1. **检查 .NET 10 SDK**（必须）
2. **杀掉占用 5099 的进程 + 启动 ASP.NET Core**
3. **SQLite 自动建表 + seed demo 数据**（首次启动自动，~30 个真实品牌配件 / 10 供应商 / 15 客户 / 24 销售单）
4. **Identity 自动 seed 3 个角色账号**（Admin / Manager / Staff）

启动完成后窗口会显示 `HTTP 200` 和链接。

> **服务在后台运行**：关闭窗口不影响 dotnet 进程（用了 `[System.Diagnostics.Process]::Start(UseShellExecute=true)` 而非 PowerShell `Start-Process`）。

---

## 打开平台

浏览器访问：

```
http://127.0.0.1:5099/
```

**测试账号**（3 角色，Identity 自动 seed）：

| 邮箱 | 密码 | 角色 | 权限 |
|------|------|------|------|
| `admin@parts.com` | `Admin123` | Admin | 全部功能（CRUD + AI + 用户管理 + 导入） |
| `manager@parts.com` | `Manager123` | Manager | CRUD + AI + 导入（无用户管理） |
| `staff@parts.com` | `Staff123` | Staff | 只读 |

> 密码规则简化（演示项目）：只要求 3 字符以上。
> 实习汇报时可以强调生产改用 ASP.NET Core Identity 默认强密码策略（`options.Password.RequiredLength=8` + 大小写 + 数字 + 符号）。

---

## 13 个功能页面

| 页面 | URL | 主要功能 |
|------|-----|----------|
| 业务总览 Dashboard | `/Home/Index` | 4 块 KPI（销售额/毛利/毛利率/库存周转）+ 销售趋势 Chart.js + 分类饼图 + 低库存表 + AI 异常 widget |
| 配件列表 | `/Parts` | 35 个真实品牌配件 + 搜索/筛选/分页 + 图片上传 |
| 配件详情 | `/Parts/Details/{id}` | 完整字段 + 适配车型 + AI 描述按钮（modal 弹窗） |
| VIN 找配件 | `/Vin` | 输入 17 位 VIN → 自动匹配适配配件（WMI+VDS 段匹配，12 车系 64 条规则） |
| 销售订单 | `/Sales` | 多行明细 + VIP/Gold 自动折扣 + 退货流程（库存回滚） |
| 采购订单 | `/Purchase` | 多行明细 + 入库流程（库存 +N）+ 退货流程（库存 -N） |
| 客户 | `/Customer` | 15 个真实汽配店/修理厂/4S 集团 + 客户详情 + AI 交叉销售推荐 |
| 供应商 | `/Supplier` | 10 个真实代理商（博世/电装/法雷奥/海拉/盖茨/...） |
| 智能报价 | `/Quotation` | 数量折扣 + VIP/Gold/Regular 分层定价 + VIN 适配检测 |
| AI 智能中心 | `/AI/Index` | 8 张入口卡片：销量预测 / 采购建议 / 描述生成 / 交叉销售 / **智能定价 / 异常检测 / 流失预警 / 预测分解** |
| 审计日志 | `/Audit` | Middleware 自动记录所有 POST/PUT/DELETE（用户/IP/路径/时间/状态码） |
| 批量导入 | `/Import` | CSV 文件上传 → dryRun 预览 → 确认入库（配件/客户/供应商 3 类） |
| 财务报表 | Dashboard 内嵌 | 销售额 / 毛利 / 毛利率 / 库存周转率（SQL 直查真实数据） |

---

## 8 个 AI 功能（基于规则引擎 + 时间序列算法）

| # | 功能 | 算法 | 数据来源 |
|---|------|------|---------|
| 1 | **销量预测** | 线性回归 + 指数平滑 + 周末加权 | 90 天 Shipped 订单 |
| 2 | **采购建议** | 预测需求量 + 安全库存 - 当前库存 | 销量 + 库存 |
| 3 | **描述生成** | Category 模板 + Name 关键词特性识别 | 配件属性 |
| 4 | **交叉销售** | 协同过滤（同分类 +50 / 热销 +30 / 未购过 +20 / 有库存 +10 分） | 客户历史订单 |
| 5 | **智能定价** | 成本 + 库存压力 + 客户等级分层（VIP 9折 / Gold 95折） | 单个配件 |
| 6 | **异常检测** | 缺货 / 积压 / 死库存 / 亏损订单 / 沉睡客户 — 5 大类分级 | 全表扫描 |
| 7 | **流失预警** | RFM 模型（R 40% + F 30% + M 30% 权重） | 客户交易历史 |
| 8 | **预测分解** | Top 10 配件 + Top 10 客户 + 每日趋势三维交叉 | 销售 + 客户 + 时间 |

**预留 `IAIProvider` 接口**：当前规则引擎 + 时间序列，生产可无缝接入 MiniMax / OpenAI / DeepSeek 真实大模型替换。代码层只改 1 个类，业务逻辑 0 改动。

---

## 导出 / 导入能力

| 格式 | 用途 | 库 |
|------|------|-----|
| **Excel (.xlsx)** | 采购单 / 销售单导出（表头染色 + 合计行） | ClosedXML 0.105.0 |
| **PDF** | 采购单 / 销售单 PDF 报表（用系统字体 Microsoft YaHei UI） | PdfSharpCore 1.3.67 |
| **CSV 导出** | 批量导入模板下载（UTF-8 BOM, Excel 双击不乱码） | CsvHelper 33.0.1 |

---

## 推荐测试路径（5 分钟）

1. `/Account/Login` 用 `admin@parts.com / Admin123` 登录
2. `/Home/Index` 看 4 块 KPI + 销售趋势图 + AI 异常 widget（顶部红色 alert）
3. `/Parts` 看 35 个真实品牌配件 → 点任一条进 `/Parts/Details/{id}`
4. `/Parts/Details/1` 点「🤖 AI 描述」按钮 → 弹窗显示 Markdown 描述
5. `/Parts/Edit/1` 改价格 + 上传图片 → 保存 → 跳回详情看新图
6. `/Vin` 输入 `LSGBH52H45`（别克凯越） → 看适配的 4 个配件
7. `/AI/Anomalies` → 看 8 个异常（5 中 + 3 低）+ 处置建议
8. `/AI/Churn` → 看 VIP 客户流失风险（RFM 评分 + 流失率）
9. `/Import` 选"配件" tab → 下载 CSV 模板 → 改改再上传 → 看 dryRun 预览
10. `/Audit` → 看你刚才所有操作的审计日志（POST/PUT/DELETE 自动记录）

---

## 架构（4 层）

```
浏览器 (Razor View)
    │ HTTP
    ▼
┌─────────────────────┐
│ Controller 层       │  路由 + 表单接收 + 鉴权 + 视图返回
└──────────┬──────────┘
           │ DI 注入调用
┌──────────▼──────────┐
│ Service 层(业务规则)│  库存扣减、折扣计算、工作流、AI 算法
└──────────┬──────────┘
           │
┌──────────▼──────────┐
│ Repository 层       │  数据访问抽象
└──────────┬──────────┘
           │ EF Core ORM
┌──────────▼──────────┐
│ SQLite / SQL Server │  持久化
└─────────────────────┘
```

**为什么这么分层**：Controller 不写业务逻辑，Service 不碰 EF Core。**换数据库只改 Repository + DI 一行**，换前端只改 View，业务逻辑 0 改动。

---

## 关键设计决策（讲给导师的亮点）

- **.NET 10 + EF Core 8.0 + Identity**：全部主流稳定版，生产级
- **本地化资源**（`wwwroot/lib/`）：Tabler / Chart.js 全部本地，断网也能用
- **种子数据幂等**：`AnyAsync()` 检查 + `static _seeded` 守护，重启不重复 seed
- **业务状态保护**：采购/销售单只有 Draft 可编辑/删除，Shipped/Received 只能走业务流转
- **AI 功能预留 `IAIProvider` 接口**：当前是规则引擎 + 时间序列，生产可无缝换 MiniMax/OpenAI
- **CSV 导入幂等**：件号/客户/供应商名重复自动跳过，不抛错
- **Find-then-SetValues 模式**：Repository 层 EF Core InMemory 兼容（避免 Update 新 entity 报错）
- **UseShellExecute 启动**：用 .NET Process.Start 而非 PowerShell Start-Process，父进程退出不影响子进程

---

## 关闭服务

```powershell
# 杀 5099 端口占用的 dotnet 进程
Get-NetTCPConnection -LocalPort 5099 -State Listen -ErrorAction SilentlyContinue | ForEach-Object { wmic process where "ProcessId=$($_.OwningProcess)" delete }
```

或用任务管理器搜 `PartsMgmt` 杀掉。

---

## 重启电脑后

**SQLite 自动持久化**（数据在 `data/parts.db` 文件里，重启不丢）。
**ASP.NET Core 不会自启** —— 需要再跑 `install.bat`，或者用下面的"开机自启"方法。

---

## 开机自启（可选，推荐）

把 `install.bat` 的快捷方式扔进：

```
shell:startup
```

Win+R 输 `shell:startup` 回车，把 `install.bat` 拖进去。
下次开机就会自动跑脚本（等 6 秒后服务在 5099 端口）。

---

## 生产部署路径（一句话版本）

```csharp
// Program.cs 改一行：SQLite → SQL Server
options.UseSqlite(...)  →  options.UseSqlServer(connStr)
// 然后：dotnet ef migrations add Init  +  dotnet ef database update
```

部署方式 3 选 1：
- **IIS**（Windows 传统，加 `web.config`）
- **Docker**（`Dockerfile` 多阶段构建，丢到任何云）
- **Linux + systemd**（`dotnet PartsMgmt.dll` + `systemctl` 服务）

---

## 故障排查

| 现象 | 原因 | 解决 |
|------|------|------|
| `install.bat` 闪退 | .NET SDK 没装或版本不对 | 装 .NET 10 SDK 到 `D:\dotnet\` |
| `install.bat` 提示 `dotnet not in PATH` | PATH 没配 | `D:\dotnet\` 加到系统 PATH |
| `dotnet build` 失败 | NuGet 依赖没还原 | 跑 `dotnet restore` 或重新打开项目 |
| 5099 启动失败 "Port already in use" | 之前的 dotnet 没杀干净 | 任务管理器搜 `PartsMgmt` 杀掉，再跑 install.bat |
| 浏览器打开是空白页 | 5099 没起或还在启动 | 等 6 秒再刷；或访问 `/Home/Error` 看堆栈 |
| Dashboard 全是 0 | 第一次启动但种子没灌进 | 删 `data/parts.db` 重启，EnsureCreated + EnsureSeedDataAsync 自动跑 |
| 上传配件图片 500 | Repository UpdateAsync 用 `_context.Parts.Update(newPart)` | 已修：`FindAsync(id)` + `CurrentValues.SetValues(part)` |
| 中文 POST 302 但数据没存 | View 漏 `@Html.AntiForgeryToken()` 或 Controller 漏 `[ValidateAntiForgeryToken]` | 加上 token + attribute 即可 |
| AI 异常 widget 显示但页面空白 | EnsureSeedDataAsync 没跑完就被打断 | 看 dotnet 控制台堆栈 |
| CSV 导入 500 | CSV 编码不是 UTF-8 | Excel 另存为 CSV UTF-8 |
| Razor 视图报错 "malformed 'form' tag helper" | `<form>` 标签嵌套或闭合错 | 看错误行号，检查 form 配对 |
| 浏览器看到中文乱码 | PowerShell 控制台 GBK 渲染问题 | **数据是好的**（SQLite UTF-8 字节正确），浏览器看正常 |
| 同学能 ping IP 但访问 5099 失败 | 防火墙没开 | 跑 `New-NetFirewallRule -DisplayName "PartsMgmt SaaS" -Direction Inbound -LocalPort 5099 -Protocol TCP -Action Allow` |
| SQLite db 文件被锁 | 多次启动 dotnet 没杀干净 | 跑杀进程命令后重启；或 `mavis-trash` parts.db + wal + shm 三个一起删 |

---

## 关键路径速查

```
项目根        D:\mavis_temp\dotnet_erp_practice\01_aspnet_parts_mgmt\PartsMgmt\
├─ Program.cs                启动入口
├─ PartsMgmt.csproj          NuGet 依赖
├─ appsettings.json          配置
├─ Controllers\              13 个 Controller
│  ├─ PartsController.cs     CRUD + 图片上传
│  ├─ SalesController.cs     销售单 + 退货
│  ├─ PurchaseController.cs  采购单 + 入库 + 退货
│  ├─ AIController.cs        8 个 AI endpoint
│  ├─ ImportController.cs    CSV 批量导入
│  └─ AccountController.cs   Identity 登录
├─ Services\                 业务层
│  ├─ PartService.cs         配件业务 + seed 32 个真实品牌
│  ├─ AIService.cs           8 个 AI 算法
│  ├─ PdfExportService.cs    PDF 导出
│  ├─ ExcelExportService.cs  Excel 导出
│  ├─ AuditLogService.cs     审计日志
│  └─ FinanceReportService.cs  财务报表
├─ Repositories\             数据访问
├─ Models\                   EF Core 实体
├─ DTOs\                     数据传输对象
├─ Views\                    Razor 模板
│  ├─ Parts\  Sales\  Purchase\  AI\  Import\  ...
│  └─ Shared\_Layout.cshtml  侧栏菜单
├─ Middleware\
│  └─ AuditLogMiddleware.cs  POST/PUT/DELETE 自动审计
├─ wwwroot\                  静态资源
│  ├─ lib\                   Tabler / Chart.js 本地化
│  └─ uploads\parts\         上传图片
├─ data\
│  └─ parts.db               SQLite(自动建 + 自动 seed)
├─ bin\Debug\net10.0\        编译产物
├─ install.bat               一键启动
├─ qidong.txt                开机清单 + 故障排查
└─ README.md                 本文件
```

---

## 13 个 Controller 一览

```
GET    /Home/Index                           Dashboard
GET    /Account/Login                         登录
POST   /Account/Login                         登录提交
POST   /Account/Logout                        退出
POST   /Account/Register                      注册

GET    /Parts                                 配件列表(搜索/分页)
GET    /Parts/Details/{id}                    配件详情
GET    /Parts/Create                          新增表单
POST   /Parts/Create                          新增提交
GET    /Parts/Edit/{id}                       编辑表单(含 AI 定价按钮)
POST   /Parts/Edit/{id}                       编辑提交
GET    /Parts/Delete/{id}                     删除
POST   /Parts/UploadImage/{id}                上传图片
GET    /Parts/GenerateDescription/{id}        AJAX AI 描述生成
GET    /Parts/RecommendParts/{id}             AJAX AI 交叉销售

GET    /Sales                                 销售单列表
GET    /Sales/Details/{id}                    销售单详情
GET    /Sales/Create                          新建销售单(选客户 + 多配件)
POST   /Sales/Create                          提交(事务 + 库存 -N)
POST   /Sales/Edit/{id}                       编辑草稿
POST   /Sales/Delete/{id}                     删除草稿
POST   /Sales/Ship/{id}                       出库(库存 -N)
POST   /Sales/Return/{id}                     退货(库存 +N 回滚)
GET    /Sales/Export                          Excel 导出

GET    /Purchase                              采购单列表
GET    /Purchase/Details/{id}                 详情
GET    /Purchase/Create                       新建(选供应商 + 多配件)
POST   /Purchase/Create                       提交
POST   /Purchase/Edit/{id}                    编辑草稿
POST   /Purchase/Delete/{id}                  删除草稿
POST   /Purchase/Receive/{id}                 入库(库存 +N,事务)
POST   /Purchase/Return/{id}                  退货(库存 -N)
GET    /Purchase/Export                       Excel 导出

GET    /Customer                              客户列表
GET    /Customer/Details/{id}                 详情(含 AI 交叉销售模块)
GET    /Customer/Create                       新建
POST   /Customer/Create                       提交
GET    /Customer/Edit/{id}                    编辑
POST   /Customer/Edit/{id}                    提交
GET    /Customer/Delete/{id}                  删除
GET    /Customer/RecommendParts/{id}          AJAX AI 推荐

GET    /Supplier                              供应商列表
GET    /Supplier/Create / Edit / Delete       CRUD

GET    /Vin                                   VIN 查询表单
POST   /Vin                                   查询提交 → 适配配件列表

GET    /Quotation                             智能报价(数量折扣 + 分层价)
POST   /Quotation                             报价提交

GET    /AI/Index                              AI 智能中心主页(8 卡片)
GET    /AI/SalesForecast                      AI 销量预测
GET    /AI/PurchaseSuggestion                 AI 采购建议
GET    /AI/Pricing?partId=N                   AI 智能定价
GET    /AI/Anomalies                          AI 异常检测
GET    /AI/Churn                              AI 客户流失预警
GET    /AI/ForecastDecompose                  AI 预测分解
GET    /AI/CustomerRecommend?customerId=N     AJAX AI 客户推荐

GET    /Import                                批量导入主页(3 tabs)
GET    /Import/TemplateParts                  配件 CSV 模板下载
GET    /Import/TemplateCustomers              客户 CSV 模板下载
GET    /Import/TemplateSuppliers              供应商 CSV 模板下载
POST   /Import/ImportParts                    上传配件 CSV(dryRun 参数)
POST   /Import/ImportCustomers                上传客户 CSV
POST   /Import/ImportSuppliers                上传供应商 CSV

GET    /Audit                                 审计日志列表
```

---

## 服务端口

| 端口 | 服务 |
|------|------|
| 5099 | PartsMgmt 平台（本系统） |
| 3306 | （生产）SQL Server（演示用 SQLite 不需要） |

---

## 打包发给同学

整个项目根 `D:\mavis_temp\dotnet_erp_practice\01_aspnet_parts_mgmt\PartsMgmt\` 打包成 zip（**不含** `bin\` 和 `obj\` 目录，太大且可重新生成）：

```powershell
# 排除 bin/obj(编译产物,接收方自己 build),保留源码和数据
Compress-Archive -Path "D:\mavis_temp\dotnet_erp_practice\01_aspnet_parts_mgmt\PartsMgmt\*" -DestinationPath "D:\mavis_temp\parts-mgmt-saas-v1.0.zip" -Exclude "bin\*", "obj\*", "data\parts.db*"
```

**接收方操作**：
1. 解压到任意目录
2. 装 .NET 10 SDK
3. 双击 `install.bat`（自动 build + 启动）
4. 浏览器打开 `http://localhost:5099/`
5. 默认账号 `admin@parts.com / Admin123`

---

## vs 实习公司 SaaS 生产环境的差距（坦白说）

| 维度 | 本演示平台 | 生产 SaaS |
|------|-----------|----------|
| 数据库 | SQLite(单文件) | SQL Server + 主从 + 读写分离 |
| 认证 | Identity + 本地账户 | Identity + 微信/钉钉/SSO OAuth |
| 日志 | Debug 输出 | Serilog + ELK / 阿里云 SLS |
| 监控 | 无 | Application Insights / Prometheus |
| 部署 | dotnet run | Docker + K8s / 阿里云 ACK |
| CI/CD | 无 | GitLab CI / GitHub Actions |
| 缓存 | 无 | Redis(分布式 Session + 热数据) |
| 消息队列 | 无 | RabbitMQ / Kafka(异步任务) |
| AI | 规则引擎 + 时间序列 | MiniMax / OpenAI / 通义千问 |

> **演示重点**：架构分层合理 + 业务闭环完整 + 代码可读性强 + 关键模块(AI / 导入导出 / 工作流)有亮点，**生产化改造路径清晰**。

---

**写于 2026-06-22 · 19:30**