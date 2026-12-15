# DFJK_Rhythm

> Unity 下落式音乐节奏游戏（含内置可视化制谱编辑器） · 个人独立项目

**求职意向：** Unity 客户端开发工程师  
**作者：** 夏钰杭 · 814947442@qq.com

---

## 项目简介

校内实训阶段自主立项，独立完成一款支持「游玩 + 制谱」双端的 4 轨下落式音乐节奏游戏。目标是在约 8 周内从零做出判定精准、支持延迟校准的游玩体验，并配套一套可高效量产谱面的可视化制谱器。

- **引擎版本：** Unity 2022.3.34f1c1（UGUI + TextMeshPro）
- **开发周期：** 2026.03 – 2026.04
- **开发方式：** 独立开发（玩法、制谱器、UI、关卡内容）
- **交付内容：** 4 个完整关卡（曲目 + JSON 谱面）、可运行版本

## 玩法与功能

- **4 轨下落式玩法**：Tap / Hold 两类音符，四档判定（Perfect / Good / Bad / Miss）
- **百万分制计分**：按权重计算 `score = 当前权重 × 1,000,000 / 总权重`
- **音画延迟校准**：全局延迟（PlayerPrefs 持久化）+ 单谱面延迟（谱面内 offset），统一通过 `GameSetting.Offset` 提供给判定逻辑
- **游玩设置**：音符流速 0.5×–3.5×、BGM / Tap 音量、AutoPlay 自动演示
- **多场景流程**：开始界面 → 选曲界面 → 游玩界面，并可进入制谱器场景
- **内置曲目**：4 首完整曲目，曲目音频与谱面位于 `Assets/StreamingAssets/Charts/`

### 可视化制谱编辑器

- 以 **BPM 节拍线**为基准的时间轴编辑，支持滚动 / 跳转定位
- 在时间轴上放置 Tap、Hold 与轨道事件（TrackEvent）
- **多选编辑**：框选多个音符 / 事件后批量操作
- **复制粘贴**：`Ctrl+C` 复制、`Ctrl+V` 粘贴到鼠标位置、`Ctrl+B` **镜像粘贴**（Note 轨道镜像，事件数值取反）
- **实时预览**：制谱器内直接试玩与暂停 / 继续
- **JSON 谱面存取**：保存与读取谱面数据
- **性能优化**：音符与轨道事件使用对象池（`GameObjectPool`）复用

## 代码导览

| 路径 | 说明 |
| --- | --- |
| `Assets/Scripts/Main/GamePlayingMain.cs` | 游玩主循环：音符生成、判定、计分、暂停与退出 |
| `Assets/Scripts/Main/Chart.cs` | 谱面数据结构（BPM、offset、轨道数据等） |
| `Assets/Scripts/Main/Note.cs` | 音符数据模型、类型与判定信息 |
| `Assets/Scripts/Main/Track.cs` | 单轨道逻辑与输入判定 |
| `Assets/Scripts/Main/TrackEvent.cs` | 轨道事件（变速等）数据与逻辑 |
| `Assets/Scripts/EditorScene/ChartEditorMain.cs` | 制谱器主逻辑：时间轴、内容生成与保存 |
| `Assets/Scripts/EditorScene/EditorLines.cs` | 节拍线绘制、多选、复制 / 粘贴 / 镜像粘贴 |
| `Assets/Scripts/EditorScene/Prefab/` | 制谱器内 Tap / Hold / Event 预制体控制脚本 |
| `Assets/Scripts/GameSetting.cs` | 全局与单谱面延迟、流速、音量、AutoPlay 设置 |
| `Assets/Scripts/Tool/GameObjectPool.cs` | 通用对象池 |
| `Assets/Scripts/Tool/Easing.cs` | 缓动函数 |
| `Assets/Scenes/` | `StartScene` / `ChooseLevelScene` / `GamePlayScene` / `ChartEditorScene` |

## 如何运行

1. 点击仓库页面 `Code → Download ZIP`，或 `git clone` 到本地。
2. 使用 **Unity Hub** 安装并打开 **Unity 2022.3.34f1c1**，选择项目根目录（包含 `Assets/`、`Packages/`、`ProjectSettings/` 的目录）。
3. 打开 `Assets/Scenes/StartScene.unity` 点击 Play 即可游玩；制谱器请打开 `Assets/Scenes/ChartEditorScene.unity`。

> 说明：仓库未提交 `Library/`、`Temp/` 等 Unity 缓存目录，首次打开需要等待 Unity 重新导入资源。  
> 曲目音频与谱面仅用于学习与作品展示，相关音乐版权归原作者所有。
