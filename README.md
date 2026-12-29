# Satin Bloom · 绿色版

Unity 6000.3.30f1 竖屏四格配对游戏。主线共 12 章、288 关，支持中文和英文。轻触可取的牌或直接滑向另一张同图案的牌，凑齐两张即消除。四格储存框可以暂存单牌。提示、撤销和洗牌都保留，洗牌只重排桌上的牌。

此版本保留原有角色、服装动画与当前 60 张额外立绘。首通按关卡发放已有内容，部分关卡只发碎片或回顾已获得的立绘。

## 角色与奖励

- 海盐贝母首页以 360 × 754 HTML 原稿为基准，采用椭圆场景窗和弧形关卡栏。未获得角色显示动态剪影，已获得角色显示彩色动画。图鉴里的未获得角色使用「压花书签」动态剪影预览，每位角色都有专属地点。
- 初次相遇使用「谢幕花束」。后续卡片使用「月白留影」。首通卡片翻转闪光，右上角折页显示碎片奖励。同一关的多张卡片可以左右切换，重玩不会重复领取。
- 牌桌按海盐贝母原稿排布。背景上方明亮柔焦，牌区渐暗。控件轻按回弹，声音、动效和震动独立开关。
- 每成功配对三次，角色会出声并显示台词。思考时间和暂存不会打断鼓励，快速连消还会增加星光和短触感。
- 点主题样本即可预览首页，切换预览不扣碎片。默认使用海盐贝母，三个可选主题为奶油软糖、原野剪纸和雪滴白瓷。
- 点击视频标记即可请求激励。完整观看后按入口发放扩槽、洗牌、提示、撤销等，超时还可以续时 30 秒。有库存时图标显示实际数量。仓库已实现激励入口和回调，尚未接入广告平台。离线时不发奖，玩家仍能正常闯关和重试。

## 工程入口

请使用 Git LFS 克隆，并确保已执行 `git lfs pull`。场景为 `Assets/SatinBloom.unity`，主流程在 `Assets/Scripts/BloomGame.cs`。玩法、画册和关卡奖励清单依次为 `Assets/Resources/FourSlots.json`、`Portraits.json` 和 `AlbumRewards.json`。具体规则见 [GAME_DESIGN.md](GAME_DESIGN.md)。

Android 应用标识为 `studio.bloomshift.satinunity`。工程不含签名私钥和签名口令。正式发行由受控构建环境提供签名材料。

团队仓库的 [自动检查](https://github.com/taothoaimai-ai/satin-bloom-unity-green/actions) 覆盖资源清单、关卡、屏幕安全区、激励发奖和重复操作。


## 绿色版画面

| 首页 | 关卡 | 主题工坊 |
|---|---|---|
| ![Marina](Preview/map-marina.png) | ![海盐贝母牌局](Preview/stage-marina.png) | ![海盐贝母工坊](Preview/pearl-shop.png) |

| 海盐贝母首页 | 关卡 | 连续推理 | 满槽提示 |
|---|---|---|---|
| ![弧形选关](Preview/map-color.png) | ![一体底托](Preview/deal.png) | ![推理奖励](Preview/chain.png) | ![乌云](Preview/rescue-offer.png) |

| 图鉴预览 | 首次获得 | 留影卡 | 扩槽 |
|---|---|---|---|
| ![压花书签](Preview/album-locked.png) | ![谢幕花束](Preview/win.png) | ![月白留影](Preview/moon.png) | ![六格](Preview/six.png) |

画面来自绿色版 Unity 独立播放器。涉及视频的截图使用模拟回调，正式版未接广告网络。

| 未获得时 | 第 36 关 | 主题工坊 |
|---|---|---|
| ![剪影](Preview/map.png) | ![选关](Preview/map-36.png) | ![工坊](Preview/themes.png) |
