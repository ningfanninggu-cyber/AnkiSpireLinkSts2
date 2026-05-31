# Anki Spire Link 2

这是一个给《杀戮尖塔 2》用的 Anki 联动 mod。

核心玩法很简单：你在单人战斗里打出攻击牌、技能牌或能力牌前，mod 可以把你带到 Anki 做一张真实复习卡；答完后回到游戏，根据 Again / Hard / Good / Easy 给对应奖励。也可以切到“仅奖励模式”，不打开 Anki，只把它当成一个战斗奖励玩法 mod。

当前版本目标是“单人优先、稳定优先”：先把出牌触发、真实 Anki 答题、奖励发放、仅奖励模式、中文设置菜单、Windows 一键安装、诊断报告这些核心体验做好。

## 下载和安装

Windows 用户推荐直接下载 GitHub Releases 里的：

```text
AnkiSpireLinkSts2-Windows-OneClick-With-BaseLib.zip
```

这个包里包含：

- `Install-AnkiSpireLinkSts2.bat`：一键安装脚本
- `Check-AnkiSpireLinkSts2.bat`：安装后体检脚本
- `导出诊断报告.bat`：遇到问题时一键打包诊断信息
- `00-先看这个-安装步骤.txt`：中文安装顺序说明
- `使用说明-中文.txt`：中文简明说明
- `mods/AnkiSpireLinkSts2`：本 mod
- `mods/BaseLib`：随包带的 BaseLib 依赖

Windows 安装顺序：

1. 安装《Slay the Spire 2》Steam 版。
2. 如果要使用 Anki 答题模式，安装 Anki 桌面版和 AnkiConnect 插件。
3. 解压 `AnkiSpireLinkSts2-Windows-OneClick-With-BaseLib.zip`。
4. 先打开 `00-先看这个-安装步骤.txt` 看一遍。
5. 双击 `Install-AnkiSpireLinkSts2.bat`。
6. 安装后可以双击 `Check-AnkiSpireLinkSts2.bat` 做体检。
7. 启动游戏，在主菜单打开 Mod 配置，选择 `Anki Spire Link 2`。

macOS 手动安装位置通常是：

```text
~/Library/Application Support/Steam/steamapps/common/Slay the Spire 2/SlayTheSpire2.app/Contents/MacOS/mods/AnkiSpireLinkSts2
```

Windows 手动安装位置通常是：

```text
C:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\AnkiSpireLinkSts2
```

安装后的 mod 文件夹里应该有：

```text
AnkiSpireLinkSts2.json
AnkiSpireLinkSts2.dll
AnkiSpireLinkSts2.config
```

## 两种玩法模式

游戏内设置里最重要的是“玩法模式”。

| 模式 | 效果 | 适合谁 |
| --- | --- | --- |
| Anki 答题模式 | 打牌前等待一次真实 Anki 复习，根据 Again / Hard / Good / Easy 给奖励 | 想边玩边背卡的人 |
| 仅奖励模式 | 不打开 Anki，不等待 AnkiConnect，直接按选择的奖励玩法给奖励 | 只想使用奖励机制的人 |

`SwitchFocusToAnki` 只控制“是否自动切到 Anki 窗口”。它不是跳过答题。  
如果你想完全不答 Anki，请把玩法模式改成“仅奖励模式”。

## Anki 答题模式

Anki 答题模式的流程：

1. 玩家在战斗中尝试打出一张合法的攻击牌、技能牌或能力牌。
2. mod 检查当前是否启用、是否达到每场/每回合触发限制、牌是否能正常打出。
3. 如果设置允许，窗口焦点切到 Anki。
4. 如果 `DeckName` 为空，mod 等待你自己在 Anki 里选择牌组并答当前卡。
5. 如果 `DeckName` 写了固定牌组，mod 会通过 AnkiConnect 打开这个牌组。
6. mod 等待你真实按下 Again / Hard / Good / Easy。
7. 答完后回到游戏，原本那张牌继续打出。
8. 根据评分给固定奖励和随机奖励。

技术上，主出牌 hook 是 `NCardPlay.TryPlayCard`，用于覆盖拖拽/释放卡牌的常规 UI 出牌流程；同时也 patch `CardModel.TryManualPlay` 作为非 UI 手动出牌路径的兜底。

默认 `DeckName` 是空字符串：

```json
{
  "DeckName": ""
}
```

也就是说，你不需要每次为了换 Anki 牌组去改配置。打牌触发后自己在 Anki 里选牌组即可。

## 仅奖励模式

仅奖励模式不使用 Again / Hard / Good / Easy，因为它不答 Anki。

它有这些玩法：

| 仅奖励玩法 | 固定奖励 | 说明 |
| --- | --- | --- |
| 轻量练习 | 格挡 +3，抽 1 | 奖励轻，比较不破坏平衡 |
| 稳定资源 | 能量 +1，抽 1，治疗 3 | 让普通战斗更顺 |
| 牌效爆发 | 本张牌额外结算一次，临时力量 +1 | 更爽，适合想强化卡牌效果 |
| 掉宝冲刺 | 金币 +10，抽 1 | 更偏掉宝反馈 |
| 自定义 | 使用你自己设置的奖励数值 | 适合自己调平衡 |

每个仅奖励玩法都有独立遗物概率，范围都是 0% 到 100%。

配置里这个模式对应 `RewardOnly`，它和 Anki 评分档是两套奖励系统，不会再用旧版 `RewardOnlyEase` 去伪装成 Good/Hard。

## 奖励和自定义

Anki 答题模式默认奖励：

| Anki 评分 | 牌效强化 | 固定奖励 |
| --- | --- | --- |
| Again | 无 | 最大生命 +1 |
| Hard | 无 | 能量 +1，格挡 +3 |
| Good | 有 | 抽 1，临时力量 +1 |
| Easy | 有 | 能量 +1，抽 1，临时力量 +1，临时敏捷 +1 |

如果启用“自定义 Anki 答题奖励”，Again / Hard / Good / Easy 四档都可以分别保存自己的奖励，不会互相覆盖。

可自定义的奖励项包括：

- 额外结算次数
- 格挡
- 最大生命
- 能量
- 抽牌
- 临时力量
- 临时敏捷
- 治疗
- 金币
- 遗物概率

仅奖励模式也有自定义玩法，可以设置同样类型的奖励。

## 牌效强化方式

当前推荐的牌效强化方式是“额外结算一次”。

它走的是《杀戮尖塔 2》自己的 `ModifyCardPlayCount` 方向，更接近游戏里的回响效果：原牌正常支付费用，然后同一张牌在同一次出牌流程里额外结算。它不会真的在手牌里创建一张 0 费复制牌，也不要求你手里还有第二张同名牌。

配置里的 `Multiplier` 表示总结算次数：

| `Multiplier` | 实际效果 |
| --- | --- |
| 1 | 正常打出，不额外结算 |
| 2 | 原本结算 1 次，再额外结算 1 次 |
| 3 | 原本结算 1 次，再额外结算 2 次 |
| 4 | 原本结算 1 次，再额外结算 3 次 |

旧的“直接改伤害/格挡/X 值倍率”的路线已经不再作为主路线使用，因为它更容易漏掉特殊牌、能力牌和复杂效果。

## 遗物奖励

遗物奖励使用《杀戮尖塔 2》的遗物池，不使用一代 Java API，也不使用一代遗物 ID。

可以设置：

- Anki Again / Hard / Good / Easy 各自的遗物概率
- 仅奖励五种玩法各自的遗物概率
- 遗物奖励关闭 / 按稀有度权重随机 / 强制普通 / 强制罕见 / 强制稀有
- 金币/遗物领取时机：战斗中立即获得，或进入战斗结束奖励界面领取
- 普通、罕见、稀有权重
- 强制遗物 ID
- 遗物白名单
- 遗物黑名单

编辑具体遗物 ID 前，建议先在游戏内点击“导出遗物 ID 清单”。它会把当前游戏版本可识别的 STS2 遗物 ID 导出到配置旁边的 `AnkiSpireLinkSts2-relic-ids.txt`，避免写错 ID。

## 游戏内设置菜单

设置菜单已经整理成偏玩家使用的中文分区，而不是一整页开发者参数。

主要分区：

- 总开关与玩法模式
- Anki 答题
- 学习节奏
- 仅奖励玩法
- 奖励强度
- 遗物奖励
- 遗物池高级
- 显示与提示
- 高级诊断

常用设置基本在前几组里。遗物 ID、窗口进程名、诊断状态这类项目放在后面的高级区域。

菜单里的常用按钮包括：测试 AnkiConnect、打开日志目录、打开配置文件、重置为推荐设置、导出遗物 ID 清单、刷新自检状态。

## 默认关键配置

默认配置文件在已安装 mod 文件夹旁边，文件名是：

```text
AnkiSpireLinkSts2.config
```

关键默认值大概是：

```json
{
  "ConfigSchemaVersion": 4,
  "Enabled": true,
  "TriggerMode": "AnkiReview",
  "RewardOnlyMode": "LightPractice",
  "RewardDeliveryTiming": "Immediate",
  "DeckName": "",
  "SwitchFocusToAnki": true,
  "AnkiProcessName": "anki",
  "GameProcessName": "SlayTheSpire2",
  "AnkiConnectStartupTimeoutSeconds": 60,
  "InitialCardWaitTimeoutSeconds": 0,
  "ShowRewardMessages": true,
  "ShowStatusMessages": true,
  "ShowRewardStatusPower": true,
  "RewardMessageSeconds": 6,
  "StatusMessageSeconds": 3,
  "RewardDisplayPauseMilliseconds": 1800,
  "AnkiReviewRelicChancePercent": 8,
  "AnkiAgainRelicChancePercent": 8,
  "AnkiHardRelicChancePercent": 8,
  "AnkiGoodRelicChancePercent": 8,
  "AnkiEasyRelicChancePercent": 8,
  "RewardOnlyLightPracticeRelicChancePercent": 8,
  "RewardOnlyStableResourcesRelicChancePercent": 8,
  "RewardOnlyCardBurstRelicChancePercent": 8,
  "RewardOnlyTreasureRushRelicChancePercent": 8,
  "RewardOnlyCustomRelicChancePercent": 8,
  "RelicRewardMode": "WeightedRandom",
  "ForcedRelicIds": "",
  "AllowedRelicIds": "",
  "BlockedRelicIds": "",
  "MaxAnkiReviewsPerCombat": 0,
  "LimitAnkiToOncePerTurn": false
}
```

`InitialCardWaitTimeoutSeconds: 0` 表示不限时：只要 mod 已经看到当前 Anki 卡片，就会继续等你真实答完，不会因为你一张错题做了很久就中断。

## 学习节奏

可以控制一场战斗里触发 Anki 的频率：

| 设置 | 说明 |
| --- | --- |
| 每场战斗最多触发 N 次 | `0` 表示不限；`1` 表示每场只做一张 Anki 卡 |
| 每回合最多触发一次 | 开启后，每回合只有第一张合法牌触发 Anki |

这两个设置只影响 Anki 答题触发节奏，不会影响仅奖励模式本身的奖励配置。

## 显示与反馈

mod 支持多种游戏内反馈：

- 奖励气泡：显示本次固定奖励和随机奖励
- 状态气泡：显示 Anki 连接、跳过原因、失败原因
- 角色状态栏记录：显示本场战斗累计获得的 Anki 奖励记录
- 最近奖励历史：记录最近五次奖励，方便判断奖励是否触发，避免随机奖励没触发时看起来像静默失败
- 奖励展示停顿：给你一点时间看清楚奖励内容

临时力量和临时敏捷使用游戏内原生临时状态逻辑，战斗/回合处理更贴近原版。

## 诊断和排错

Windows 包里有两个排错脚本：

```text
Check-AnkiSpireLinkSts2.bat
导出诊断报告.bat
```

体检脚本会检查：

- 是否找到《杀戮尖塔 2》安装目录
- BaseLib 是否安装完整
- AnkiSpireLinkSts2 是否安装完整
- 配置文件是否能读取
- AnkiConnect 是否响应
- 最新游戏日志里是否出现 hook 加载标记

诊断报告脚本会把这些信息打成 zip，方便反馈“没弹 Anki / 没奖励 / hook 没挂上”等问题。

游戏日志位置：

```text
# macOS
~/Library/Application Support/SlayTheSpire2/logs/godot.log

# Windows
%APPDATA%\SlayTheSpire2\logs\godot.log
```

关键日志通常包括：

```text
Loaded mod manifest AnkiSpireLinkSts2
Manual card play patch prefixes installed: TryManualPlay=1, NCardPlay.TryPlayCard=1.
Waiting for Anki review before playing ...
Anki review accepted as ...
```

如果 `TryManualPlay` 或 `NCardPlay.TryPlayCard` 是 0，说明当前游戏版本的出牌 hook 可能需要更新。

## 开发和打包

本仓库使用 .NET 9。

常用验证命令：

```bash
./.tools/dotnet/dotnet format --verify-no-changes
./.tools/dotnet/dotnet build -warnaserror
./.tools/dotnet/dotnet test
```

生成 Windows 一键包：

```bash
tools/build-windows-one-click-package.sh
```

生成结果：

```text
dist/AnkiSpireLinkSts2-Windows-OneClick-With-BaseLib.zip
dist/AnkiSpireLinkSts2-windows-manual-install.zip
```

`BaseLib` 默认从本机 Steam 游戏目录读取；如果你的 BaseLib 在别的位置，可以这样指定：

```bash
BASELIB_SOURCE="/path/to/BaseLib" tools/build-windows-one-click-package.sh
```

## 安全边界

`src/AnkiSpireLinkSts2.Core` 是不依赖 STS2 的核心逻辑，方便测试。

`src/AnkiSpireLinkSts2.Mod` 是 STS2 侧代码，包含 mod manifest、出牌 patch、窗口切换、战斗奖励发放和游戏内 UI 设置。

测试会扫描源码，防止误引入《杀戮尖塔 1》的 Java API 或旧 modding 名称，避免把一代的类、遗物 ID、接口错误地调用到二代 mod 里。
