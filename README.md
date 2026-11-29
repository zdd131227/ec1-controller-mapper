# EC-1 Mapper

把 **KATO EC-1**（22-053 单手柄驾驶台形控制器）当作 PC 输入设备使用的小工具：读取手柄的档位，翻译成键盘按键，喂给需要键盘的火车模拟类游戏。

**默认预设就是为 [RUNNING TRAIN | 走ル列車！](https://store.steampowered.com/app/4630570/) 调的**，打开即用；换别的游戏才需要手动改键位和发送范围。

![界面截图](images/screenshot.png)

> 注：这张截图是在手柄未连接的情况下拍的，所以界面显示「未找到 EC-1」。插上手柄后会显示「已连接  EC-1」。全仓库截图均为本软件界面本身，不含任何游戏画面或厂商官方图片。

---

## 默认预设：RUNNING TRAIN

程序启动即加载这套配置，不需要额外设置：

| 手柄动作 | 默认按键 | 说明 |
|---|---|---|
| 制动增加（往 B8 / 非常方向） | `.` | 往制动方向推一档，发一次 |
| 制动减少（往中立方向） | `,` | |
| 牵引增加（往 P5 方向） | `Z` | |
| 牵引减少（往中立方向） | `A` | |
| 紧急制动（进入非常） | `/` | |
| 到达中立：第一键 | `Q` | 与第二键间隔 50ms |
| 到达中立：第二键 | `M` | 让动力和制动都切回中立 |

- **发送范围**：默认「全局」——不用选进程，任何程序在前台都会发键，开箱即用
- **稳定判定**：80ms（手柄快速跨档时过滤机械触点毛刺）

### 想让按键只对游戏生效

点「发送范围」按钮切到「仅目标窗口」，再点「刷新」→ 在「目标进程」里选 RUNNING TRAIN 的进程。

### 换别的游戏要改什么

1. **键位**：点右上角 7 个输入框，按键盘重新录入（支持组合键）
2. **发送范围**：建议切到「仅目标窗口」并选好进程，避免误触
3. **中立宏**：若游戏没有「一键回中立」的设定，可把 `Q`/`M` 改成游戏里对应的两个动作，或直接清空

---

## 这个项目解决什么问题

KATO EC-1 本身是 N/HO 比例的模拟控制器，但它的 USB 口在 Windows 里会被识别成一个 **HID 游戏手柄**。问题是：

1. **它不是「一个档位一个按钮」**。手柄位置由按键 7/8/9/10 的**组合**编码，是一个 4 位二进制数：

   | 码 | 档位 | 按下的键 | 码 | 档位 | 按下的键 |
   |---|---|---|---|---|---|
   | 1 | 非常 | 10 | 9 | B1 | 7,10 |
   | 2 | B8 | 9 | 10 | 中立 | 7,9 |
   | 3 | B7 | 9,10 | 11 | P1 | 7,9,10 |
   | 4 | B6 | 8 | 12 | P2 | 7,8 |
   | 5 | B5 | 8,10 | 13 | P3 | 7,8,10 |
   | 6 | B4 | 8,9 | 14 | P4 | 7,8,9 |
   | 7 | B3 | 8,9,10 | 15 | P5 | 7,8,9,10 |
   | 8 | B2 | 7 | 0 | — | 无 |

   换算公式：**码 = 键10×1 + 键9×2 + 键8×4 + 键7×8**。所以 JoyToKey 那类「一个按钮映射一个键」的软件做不了这个活。

2. **很多游戏会把「检测到手柄」当成切换到手柄模式**，导致键盘输入失效或提示错乱。

本工具的做法：

- 自己解码档位，按**手柄实际走过的每一档**换算成键盘动作（跨几档就按几次）
- 配合 **HidHide** 把手柄对游戏隐藏、只对本程序可见，游戏就只收到键盘

---

## 功能

- **后台常驻**：不需要窗口在前台，认准目标进程即可
- **逐档换算**：P1→P3 按两下「牵引增加」，B8→B7 按一下「制动减少」
- **中立宏**：到达中立位时先发 `Q`、间隔 50ms 再发 `M`
- **键位可视化录入**：点进输入框直接按键盘即可，支持组合键（如 `Ctrl+W`）
- **发送范围可切换**：仅目标窗口 / 全局（不挑窗口）
- **稳定判定**：新档位需稳定 80ms 才认，过滤快速跨档的毛刺
- **实时动作日志**：每走一档都记一行，方便核对
- **配置持久化**：`ec1_mapper.cfg` 与程序同目录

---

## 运行环境

- Windows 10 / 11
- .NET Framework 4.x（系统自带，**无需安装**）
- 单文件 exe，免安装

---

## 使用

1. 运行 `EC-1 Mapper.exe`，首次启动会弹出**中英文免责声明**，必须勾选「我已阅读并同意」才能进入
2. 左边显示「已连接  EC-1」、档位与实际手柄位置一致即正常
3. 需要改键就在右上角对应框里点一下，直接按键盘录入
4. 拉动手柄即可；`Ctrl+Alt+M` 随时暂停/恢复映射
5. 改完点「保存配置」

---

## 让游戏「看不见」手柄（可选，但推荐）

程序只负责发键盘，**不会**阻止游戏同时看见这个手柄。要彻底让游戏只认键盘，需要把手柄对其它程序隐藏、只对本程序放行。推荐用 [HidHide](https://github.com/nefarius/HidHide)（免费，需安装驱动）：

1. 安装 HidHide
2. 找到它的 `HidHideCLI.exe`（在 `%ProgramFiles%\Nefarius Software Solutions\HidHide` 或其 `x64` 子目录）
3. 执行（把路径换成你自己的）：

```bat
HidHideCLI.exe ^
  --app-reg "D:\Tools\EC-1 Mapper.exe" ^
  --dev-hide "HID\VID_2E8A&PID_106D\<你的实例路径>" ^
  --cloak-on
```

设备实例路径可从设备管理器查看，或用 `HidHideCLI.exe --dev-gaming` 输出里的 `deviceInstancePath`。

> 隐藏后注意：**换 USB 口会导致实例路径变化**，需要重新执行一次；想恢复可见用 `--cloak-off`；程序被移动位置后也要用新路径重新 `--app-reg`。

---

## 编译

只有一个源文件，用系统自带的 C# 编译器即可，无需 Visual Studio：

```bat
csc.exe /target:winexe /optimize+ /out:"EC-1 Mapper.exe" ^
  /r:System.Windows.Forms.dll /r:System.Drawing.dll src\mapper.cs src\disclaimer.cs
```

`csc.exe` 一般位于 `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\`。

---

## 已知限制

- **换向手柄不参与映射**：实测该轴在前进/后进时数值相同，无法区分，故未接入
- 手柄的**非常停止按钮、两个旋钮**在 HID 报告中不上报，无法读取
- 按键通过 `SendInput` 发送，若目标程序以**管理员权限**运行，本程序也需以管理员启动
- 仅支持 Windows

---

## 免责声明 / Disclaimer

![免责声明](images/disclaimer.png)

繁体中文部分：

![繁体中文条款](images/disclaimer_tc.png)

日文部分：

![日文条款](images/disclaimer_jp.png)

程序启动时会强制显示以下**中・繁・英・日**四语条款。**必须把条款滚动到最下方**，勾选框才可勾选；未滑到底部时勾选会提示「请阅读所有条款」，且无法进入。

### 中文

本程序（EC-1 Mapper，以下简称"本程序"）是由个人开发的非官方、非商业性质的爱好者工具。

**一、与权利人的关系**
本程序与 KATO 品牌及其权利人（Kato Precision Railroad Models；日本法人 関水金属株式会社，Sekisui Kinzoku Co., Ltd.，即 KATO 品牌的运营公司）、"RUNNING TRAIN｜走ル列車"（以下简称"该游戏"）及其开发商、发行商，以及 Steam / Valve 均无任何关联、合作、赞助、认可或授权关系。文中出现的公司名称、产品名称、游戏名称及其标识，均为其各自权利人的商标或注册商标，仅用于客观描述兼容对象，不构成任何权利主张。

**二、不涉及的内容**
本程序不包含、不分发、不修改、不破解上述权利人的任何代码、素材、固件或文件，不绕过任何技术保护措施。

**三、本程序做什么**
本程序仅读取您本机已连接设备（KATO EC-1）通过 HID 上报的输入数据，并将其转换为键盘输入事件发送给操作系统。所有数据均在本机处理，不联网、不上传、不收集任何信息。

**四、免责**
本程序按"现状"提供，不附带任何明示或暗示的担保，包括但不限于适销性与特定用途适用性。使用本程序的全部风险由您自行承担。对于因使用或无法使用本程序而产生的任何直接或间接损失——包括但不限于设备损坏、数据丢失、账号或游戏内资产损失、第三方索赔——作者不承担任何责任。

**五、合规责任**
使用本程序可能违反某些游戏或平台的服务条款，也可能影响他人的游戏体验。是否使用、以及由此产生的一切后果，由您自行判断并承担全部责任。请勿将本程序用于商业用途、转售或任何违法用途。

**六、权利主张**
若任何权利人认为本程序侵犯其合法权益，请与作者联系，作者将在核实后及时删除或修改相关内容。

点击"同意并继续"即表示您已阅读、理解并同意上述全部内容。

### 繁體中文

本程式（EC-1 Mapper，以下簡稱「本程式」）是由個人開發的非官方、非商業性質愛好者工具。

**一、與權利人的關係**
本程式與 KATO 品牌及其權利人（Kato Precision Railroad Models；日本法人 關水金屬股份有限公司，Sekisui Kinzoku Co., Ltd.，即 KATO 品牌的營運公司）、「RUNNING TRAIN｜走ル列車」（以下簡稱「該遊戲」）及其開發商、發行商，以及 Steam / Valve 均無任何關聯、合作、贊助、認可或授權關係。文中出現的公司名稱、產品名稱、遊戲名稱及其標識，均為其各自權利人的商標或註冊商標，僅用於客觀描述相容對象，不構成任何權利主張。

**二、不涉及的內容**
本程式不包含、不分發、不修改、不破解上述權利人的任何程式碼、素材、韌體或檔案，不繞過任何技術保護措施。

**三、本程式做什麼**
本程式僅讀取您本機已連接裝置（KATO EC-1）透過 HID 上報的輸入資料，並將其轉換為鍵盤輸入事件傳送給作業系統。所有資料均在本機處理，不連網、不上傳、不收集任何資訊。

**四、免責**
本程式按「現狀」提供，不附帶任何明示或暗示的擔保，包括但不限於適銷性與特定用途適用性。使用本程式的全部風險由您自行承擔。對於因使用或無法使用本程式而產生的任何直接或間接損失——包括但不限於裝置損壞、資料遺失、帳號或遊戲內資產損失、第三方索賠——作者不承擔任何責任。

**五、合規責任**
使用本程式可能違反某些遊戲或平台的服務條款，也可能影響他人的遊戲體驗。是否使用、以及由此產生的一切後果，由您自行判斷並承擔全部責任。請勿將本程式用於商業用途、轉售或任何違法用途。

**六、權利主張**
若任何權利人認為本程式侵犯其合法權益，請與作者聯繫，作者將在核實後及時刪除或修改相關內容。
點擊「同意並繼續」即表示您已閱讀、理解並同意上述全部內容。

### English

EC-1 Mapper ("the Software") is an unofficial, non-commercial fan-made tool developed by an individual.

**1. No affiliation.** The Software is not affiliated with, endorsed by, sponsored by, or authorised by KATO (Kato Precision Railroad Models; Sekisui Kinzoku Co., Ltd., the company operating the KATO brand), "RUNNING TRAIN" (the "Game"), its developers or publishers, or Valve Corporation / Steam. All company names, product names and game titles mentioned are trademarks or registered trademarks of their respective owners, used solely to describe compatibility. No claim of any kind is made by this project.

**2. No copyrighted material.** The Software does not contain, distribute, modify, patch, or reverse-engineer any code, assets, firmware or files belonging to those parties, and does not circumvent any technical protection measure.

**3. What it does.** The Software only reads HID input reports from a locally connected device (KATO EC-1) and converts them into keyboard input events for the operating system. Everything is processed locally; it does not connect to the network, upload, or collect any data.

**4. No warranty; limitation of liability.** The Software is provided "AS IS", without warranty of any kind, express or implied, including but not limited to merchantability or fitness for a particular purpose. You use it entirely at your own risk. The author shall not be liable for any direct or indirect damages arising from the use of, or inability to use, the Software, including but not limited to hardware damage, data loss, account or in-game asset loss, or third-party claims.

**5. Your responsibility.** Using the Software may violate the Terms of Service of certain games or platforms and may affect other players' experience. You are solely responsible for deciding whether to use it and for all consequences. Do not use it commercially, resell it, or use it for any unlawful purpose.

**6. Takedown.** If any rights holder believes this project infringes their rights, please contact the author; the relevant content will be removed or amended promptly after verification.

By clicking "Agree and Continue" you confirm that you have read, understood and accepted all of the above.

### 日本語

本ソフトウェア（EC-1 Mapper、以下「本ソフトウェア」）は、個人が開発した非公式・非営利のファンメイドツールです。

**一、権利者との関係**
本ソフトウェアは、KATO ブランドおよびその権利者（Kato Precision Railroad Models／日本法人 関水金属株式会社（Sekisui Kinzoku Co., Ltd.）、すなわち KATO ブランドの運営会社）、「RUNNING TRAIN｜走ル列車」（以下「本ゲーム」）とその開発元・販売元、ならびに Steam / Valve Corporation のいずれとも、提携・協力・スポンサー提供・承認・許諾の関係にありません。本文中に登場する会社名・製品名・ゲーム名およびそのロゴ等は、それぞれの権利者の商標または登録商標であり、互換性の対象を客観的に説明する目的でのみ用いており、いかなる権利主張も行うものではありません。

**二、含まれないもの**
本ソフトウェアは、上記権利者のコード・アセット・ファームウェア・ファイル等を一切含まず、これらを配布・改変・リバースエンジニアリング・クラックするものでもなく、技術的保護手段を回避するものでもありません。

**三、本ソフトウェアの動作**
本ソフトウェアは、お使いのコンピュータに接続されたデバイス（KATO EC-1）が HID として報告する入力データを読み取り、それをキーボード入力イベントに変換して OS に送信するだけのものです。すべての処理はローカルで行われ、ネットワーク接続・アップロード・情報収集は一切行いません。

**四、免責**
本ソフトウェアは「現状のまま（AS IS）」提供され、明示・黙示を問わずいかなる保証も行いません（商品性および特定目的への適合性を含みますが、これらに限りません）。本ソフトウェアの使用に伴うすべてのリスクは利用者が負うものとします。本ソフトウェアの使用または使用不能に起因する直接的・間接的な損害（機器の破損、データの消失、アカウントやゲーム内資産の喪失、第三者からの請求等を含みますが、これらに限りません）について、作者は一切の責任を負いません。

**五、遵守事項**
本ソフトウェアの使用は、一部のゲームやプラットフォームの利用規約に違反する可能性があり、他のプレイヤーの体験に影響を与えるおそれがあります。使用するか否か、およびその結果生じるすべての事柄は、利用者ご自身の判断と責任において行ってください。営利目的での使用、転売、その他法令に違反する用途には使用しないでください。

**六、権利侵害の申し立て**
権利者が本ソフトウェアにより権利を侵害されたとお考えの場合は、作者までご連絡ください。確認のうえ、速やかに関連する内容を削除または修正いたします。
「同意して続行」をクリックした時点で、利用者は上記のすべてを読み、理解し、同意したものとみなされます。

---

## 版权


© 2026 zdd131227
