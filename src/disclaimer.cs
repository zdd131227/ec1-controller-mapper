using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// ------------------------------------------------------------------
//  启动时的免责声明（中英双语，必须勾选同意才能进入）
// ------------------------------------------------------------------
class DisclaimerForm : Form
{
    [StructLayout(LayoutKind.Sequential)]
    struct SCROLLINFO
    {
        public uint cbSize;
        public uint fMask;
        public int nMin;
        public int nMax;
        public uint nPage;
        public int nPos;
        public int nTrackPos;
    }
    const int SB_VERT = 1;
    const uint SIF_RANGE = 0x1, SIF_PAGE = 0x2, SIF_POS = 0x4;

    [DllImport("user32.dll")]
    static extern bool GetScrollInfo(IntPtr hWnd, int nBar, ref SCROLLINFO si);

    bool AtBottom()
    {
        if (body == null || body.Handle == IntPtr.Zero) return true;
        SCROLLINFO si = new SCROLLINFO();
        si.cbSize = (uint)Marshal.SizeOf(typeof(SCROLLINFO));
        si.fMask = SIF_RANGE | SIF_PAGE | SIF_POS;
        if (!GetScrollInfo(body.Handle, SB_VERT, ref si)) return true;   // 没有滚动条 = 内容已全部可见
        if (si.nPage == 0) return true;
        return si.nPos >= (si.nMax - (int)si.nPage);
    }
    const string Text_CN =
"（本窗口含中・繁・英・日四语条款，向下滚动可阅读其它版本 / Scroll down for other languages.）\r\n" +
"\r\n" +
"【中文】\r\n" +
"本程序（EC-1 Mapper，以下简称\"本程序\"）是由个人开发的非官方、非商业性质的爱好者工具。\r\n" +
"\r\n" +
"一、与权利人的关系\r\n" +
"本程序与 KATO 品牌及其权利人（Kato Precision Railroad Models；日本法人 関水金属株式会社，Sekisui Kinzoku Co., Ltd.，即 KATO 品牌的运营公司）、\"RUNNING TRAIN｜走ル列車\"（以下简称\"该游戏\"）及其开发商、发行商，以及 Steam / Valve 均无任何关联、合作、赞助、认可或授权关系。文中出现的公司名称、产品名称、游戏名称及其标识，均为其各自权利人的商标或注册商标，仅用于客观描述兼容对象，不构成任何权利主张。\r\n" +
"\r\n" +
"二、不涉及的内容\r\n" +
"本程序不包含、不分发、不修改、不破解上述权利人的任何代码、素材、固件或文件，不绕过任何技术保护措施。\r\n" +
"\r\n" +
"三、本程序做什么\r\n" +
"本程序仅读取您本机已连接设备（KATO EC-1）通过 HID 上报的输入数据，并将其转换为键盘输入事件发送给操作系统。所有数据均在本机处理，不联网、不上传、不收集任何信息。\r\n" +
"\r\n" +
"四、免责\r\n" +
"本程序按\"现状\"提供，不附带任何明示或暗示的担保，包括但不限于适销性与特定用途适用性。使用本程序的全部风险由您自行承担。对于因使用或无法使用本程序而产生的任何直接或间接损失——包括但不限于设备损坏、数据丢失、账号或游戏内资产损失、第三方索赔——作者不承担任何责任。\r\n" +
"\r\n" +
"五、合规责任\r\n" +
"使用本程序可能违反某些游戏或平台的服务条款，也可能影响他人的游戏体验。是否使用、以及由此产生的一切后果，由您自行判断并承担全部责任。请勿将本程序用于商业用途、转售或任何违法用途。\r\n" +
"\r\n" +
"六、权利主张\r\n" +
"若任何权利人认为本程序侵犯其合法权益，请与作者联系，作者将在核实后及时删除或修改相关内容。\r\n" +
"点击\"同意并继续\"即表示您已阅读、理解并同意上述全部内容。\r\n" +
"\r\n" +
"\r\n" +
"────────────────────────────\r\n" +
"\r\n" +
"【繁體中文】\r\n" +
"本程式（EC-1 Mapper，以下簡稱「本程式」）是由個人開發的非官方、非商業性質愛好者工具。\r\n" +
"\r\n" +
"一、與權利人的關係\r\n" +
"本程式與 KATO 品牌及其權利人（Kato Precision Railroad Models；日本法人 關水金屬股份有限公司，Sekisui Kinzoku Co., Ltd.，即 KATO 品牌的營運公司）、「RUNNING TRAIN｜走ル列車」（以下簡稱「該遊戲」）及其開發商、發行商，以及 Steam / Valve 均無任何關聯、合作、贊助、認可或授權關係。文中出現的公司名稱、產品名稱、遊戲名稱及其標識，均為其各自權利人的商標或註冊商標，僅用於客觀描述相容對象，不構成任何權利主張。\r\n" +
"\r\n" +
"二、不涉及的內容\r\n" +
"本程式不包含、不分發、不修改、不破解上述權利人的任何程式碼、素材、韌體或檔案，不繞過任何技術保護措施。\r\n" +
"\r\n" +
"三、本程式做什麼\r\n" +
"本程式僅讀取您本機已連接裝置（KATO EC-1）透過 HID 上報的輸入資料，並將其轉換為鍵盤輸入事件傳送給作業系統。所有資料均在本機處理，不連網、不上傳、不收集任何資訊。\r\n" +
"\r\n" +
"四、免責\r\n" +
"本程式按「現狀」提供，不附帶任何明示或暗示的擔保，包括但不限於適銷性與特定用途適用性。使用本程式的全部風險由您自行承擔。對於因使用或無法使用本程式而產生的任何直接或間接損失——包括但不限於裝置損壞、資料遺失、帳號或遊戲內資產損失、第三方索賠——作者不承擔任何責任。\r\n" +
"\r\n" +
"五、合規責任\r\n" +
"使用本程式可能違反某些遊戲或平台的服務條款，也可能影響他人的遊戲體驗。是否使用、以及由此產生的一切後果，由您自行判斷並承擔全部責任。請勿將本程式用於商業用途、轉售或任何違法用途。\r\n" +
"\r\n" +
"六、權利主張\r\n" +
"若任何權利人認為本程式侵犯其合法權益，請與作者聯繫，作者將在核實後及時刪除或修改相關內容。\r\n" +
"點擊「同意並繼續」即表示您已閱讀、理解並同意上述全部內容。\r\n" +
"\r\n" +
"\r\n" +
"────────────────────────────\r\n" +
"\r\n" +
"【English】\r\n" +
"EC-1 Mapper (\"the Software\") is an unofficial, non-commercial fan-made tool developed by an individual.\r\n" +
"\r\n" +
"1. No affiliation. The Software is not affiliated with, endorsed by, sponsored by, or authorised by KATO (Kato Precision Railroad Models; Sekisui Kinzoku Co., Ltd., the company operating the KATO brand), \"RUNNING TRAIN\" (the \"Game\"), its developers or publishers, or Valve Corporation / Steam. All company names, product names and game titles mentioned are trademarks or registered trademarks of their respective owners, used solely to describe compatibility. No claim of any kind is made by this project.\r\n" +
"\r\n" +
"2. No copyrighted material. The Software does not contain, distribute, modify, patch, or reverse-engineer any code, assets, firmware or files belonging to those parties, and does not circumvent any technical protection measure.\r\n" +
"\r\n" +
"3. What it does. The Software only reads HID input reports from a locally connected device (KATO EC-1) and converts them into keyboard input events for the operating system. Everything is processed locally; it does not connect to the network, upload, or collect any data.\r\n" +
"\r\n" +
"4. No warranty; limitation of liability. The Software is provided \"AS IS\", without warranty of any kind, express or implied, including but not limited to merchantability or fitness for a particular purpose. You use it entirely at your own risk. The author shall not be liable for any direct or indirect damages arising from the use of, or inability to use, the Software, including but not limited to hardware damage, data loss, account or in-game asset loss, or third-party claims.\r\n" +
"\r\n" +
"5. Your responsibility. Using the Software may violate the Terms of Service of certain games or platforms and may affect other players' experience. You are solely responsible for deciding whether to use it and for all consequences. Do not use it commercially, resell it, or use it for any unlawful purpose.\r\n" +
"\r\n" +
"6. Takedown. If any rights holder believes this project infringes their rights, please contact the author; the relevant content will be removed or amended promptly after verification.\r\n" +
"By clicking \"Agree and Continue\" you confirm that you have read, understood and accepted all of the above.\r\n" +
"\r\n" +
"\r\n" +
"────────────────────────────\r\n" +
"\r\n" +
"【日本語】\r\n" +
"本ソフトウェア（EC-1 Mapper、以下「本ソフトウェア」）は、個人が開発した非公式・非営利のファンメイドツールです。\r\n" +
"\r\n" +
"一、権利者との関係\r\n" +
"本ソフトウェアは、KATO ブランドおよびその権利者（Kato Precision Railroad Models／日本法人 関水金属株式会社（Sekisui Kinzoku Co., Ltd.）、すなわち KATO ブランドの運営会社）、「RUNNING TRAIN｜走ル列車」（以下「本ゲーム」）とその開発元・販売元、ならびに Steam / Valve Corporation のいずれとも、提携・協力・スポンサー提供・承認・許諾の関係にありません。本文中に登場する会社名・製品名・ゲーム名およびそのロゴ等は、それぞれの権利者の商標または登録商標であり、互換性の対象を客観的に説明する目的でのみ用いており、いかなる権利主張も行うものではありません。\r\n" +
"\r\n" +
"二、含まれないもの\r\n" +
"本ソフトウェアは、上記権利者のコード・アセット・ファームウェア・ファイル等を一切含まず、これらを配布・改変・リバースエンジニアリング・クラックするものでもなく、技術的保護手段を回避するものでもありません。\r\n" +
"\r\n" +
"三、本ソフトウェアの動作\r\n" +
"本ソフトウェアは、お使いのコンピュータに接続されたデバイス（KATO EC-1）が HID として報告する入力データを読み取り、それをキーボード入力イベントに変換して OS に送信するだけのものです。すべての処理はローカルで行われ、ネットワーク接続・アップロード・情報収集は一切行いません。\r\n" +
"\r\n" +
"四、免責\r\n" +
"本ソフトウェアは「現状のまま（AS IS）」提供され、明示・黙示を問わずいかなる保証も行いません（商品性および特定目的への適合性を含みますが、これらに限りません）。本ソフトウェアの使用に伴うすべてのリスクは利用者が負うものとします。本ソフトウェアの使用または使用不能に起因する直接的・間接的な損害（機器の破損、データの消失、アカウントやゲーム内資産の喪失、第三者からの請求等を含みますが、これらに限りません）について、作者は一切の責任を負いません。\r\n" +
"\r\n" +
"五、遵守事項\r\n" +
"本ソフトウェアの使用は、一部のゲームやプラットフォームの利用規約に違反する可能性があり、他のプレイヤーの体験に影響を与えるおそれがあります。使用するか否か、およびその結果生じるすべての事柄は、利用者ご自身の判断と責任において行ってください。営利目的での使用、転売、その他法令に違反する用途には使用しないでください。\r\n" +
"\r\n" +
"六、権利侵害の申し立て\r\n" +
"権利者が本ソフトウェアにより権利を侵害されたとお考えの場合は、作者までご連絡ください。確認のうえ、速やかに関連する内容を削除または修正いたします。\r\n" +
"「同意して続行」をクリックした時点で、利用者は上記のすべてを読み、理解し、同意したものとみなされます。\r\n" +
"\r\n";

    TextBox body;
    CheckBox chkAgree;
    Label lblScrollTip;
    System.Windows.Forms.Timer scrollTimer;
    bool atBottom;
    bool reverting;
    Button btnAgree, btnExit;

    public DisclaimerForm()
    {
        Text = "使用声明 / Disclaimer";
        ClientSize = new Size(700, 620);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = true;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(246, 247, 249);

        TableLayoutPanel root = new TableLayoutPanel();
        root.Dock = DockStyle.Fill;
        root.ColumnCount = 1;
        root.RowCount = 3;
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 104));
        root.Margin = new Padding(0);
        Controls.Add(root);

        Label title = new Label();
        title.Text = "使用前请阅读 / Please read before use";
        title.Dock = DockStyle.Fill;
        title.Margin = new Padding(14, 10, 14, 0);
        title.Font = new Font("Microsoft YaHei", 11, FontStyle.Bold);
        title.ForeColor = Color.FromArgb(40, 60, 90);
        title.TextAlign = ContentAlignment.MiddleLeft;
        root.Controls.Add(title, 0, 0);

        body = new TextBox();
        TextBox box = body;
        box.Multiline = true;
        box.ReadOnly = true;
        box.ScrollBars = ScrollBars.Vertical;
        box.WordWrap = true;
        box.Dock = DockStyle.Fill;
        box.Margin = new Padding(14, 0, 14, 8);
        box.Font = new Font("Microsoft YaHei", 8.5f);
        box.BackColor = Color.White;
        box.Text = Text_CN;
        box.SelectionStart = 0;
        box.SelectionLength = 0;
        root.Controls.Add(box, 0, 1);

        Panel bottom = new Panel();
        bottom.Dock = DockStyle.Fill;
        bottom.Margin = new Padding(0);
        root.Controls.Add(bottom, 0, 2);

        chkAgree = new CheckBox();
        chkAgree.Text = "我已阅读并同意上述全部条款   /   I have read and agree to all of the above";
        chkAgree.SetBounds(16, 4, 660, 24);
        chkAgree.CheckedChanged += new EventHandler(OnAgreeChanged);
        bottom.Controls.Add(chkAgree);

        btnAgree = new Button();
        btnAgree.Text = "同意并继续 / Agree and Continue";
        btnAgree.SetBounds(16, 34, 230, 32);
        btnAgree.Enabled = false;
        btnAgree.Click += delegate { DialogResult = DialogResult.OK; Close(); };
        bottom.Controls.Add(btnAgree);

        btnExit = new Button();
        btnExit.Text = "退出 / Exit";
        btnExit.SetBounds(258, 34, 130, 32);
        btnExit.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
        bottom.Controls.Add(btnExit);

        Label tip = new Label();
        lblScrollTip = tip;
        tip.Text = "请滚到最底部再勾选 / Scroll to the bottom first";
        tip.AutoSize = false;
        tip.SetBounds(16, 74, 660, 24);
        tip.Font = new Font("Microsoft YaHei", 9f);
        tip.ForeColor = Color.Gray;
        bottom.Controls.Add(tip);
    }

    public void ScrollToEnd()
    {
        if (body == null) return;
        body.SelectionStart = body.Text.Length;
        body.SelectionLength = 0;
        body.ScrollToCaret();
        body.Update();
    }

    public void ScrollToMarker(string marker)
    {
        if (body == null) return;
        int i = body.Text.IndexOf(marker);
        if (i < 0) i = body.Text.Length;
        body.SelectionStart = i;
        body.SelectionLength = 0;
        body.ScrollToCaret();
        body.Update();
    }
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        atBottom = AtBottom();
        UpdateScrollUi();
        scrollTimer = new System.Windows.Forms.Timer();
        scrollTimer.Interval = 150;
        scrollTimer.Tick += new EventHandler(OnScrollTick);
        scrollTimer.Start();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        if (scrollTimer != null) { scrollTimer.Stop(); scrollTimer.Dispose(); scrollTimer = null; }
        base.OnFormClosed(e);
    }

    void OnAgreeChanged(object sender, EventArgs e)
    {
        if (reverting) return;

        if (chkAgree.Checked && !AtBottom())
        {
            reverting = true;
            chkAgree.Checked = false;
            reverting = false;
            MessageBox.Show(this,
                "请阅读所有条款。\r\n请先把右侧滚动条拉到最下方，再勾选同意。\r\n\r\n" +
                "Please read all the terms first.\r\nScroll the text to the very bottom before agreeing.",
                "请阅读所有条款 / Please read all terms",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        btnAgree.Enabled = chkAgree.Checked;
    }

    void OnScrollTick(object sender, EventArgs e)
    {
        bool now = AtBottom();
        if (now == atBottom) return;
        atBottom = now;
        UpdateScrollUi();
    }

    void UpdateScrollUi()
    {
        if (chkAgree == null) return;
        chkAgree.ForeColor = atBottom ? Color.FromArgb(30, 30, 30) : Color.FromArgb(170, 170, 170);
        if (lblScrollTip != null)
            lblScrollTip.Text = atBottom
                ? "请勾选同意以继续 / Tick the box to continue"
                : "请滚到最底部再勾选 / Scroll to the bottom first";
        if (lblScrollTip != null)
            lblScrollTip.ForeColor = atBottom ? Color.Gray : Color.FromArgb(190, 120, 40);
    }
}