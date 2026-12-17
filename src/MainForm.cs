using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Windows.Forms;

namespace AgencyFee
{
    internal sealed class PackageRow
    {
        public string Name;
        public decimal AmountWan;
        public decimal FeeYuan;
        public decimal EffectiveRate;
        public FeeResult Result;
    }

    internal sealed class MainForm : Form
    {
        private HeaderPanel _header;
        private Panel _sidebar;
        private Panel _footer;
        private Panel _contentHost;
        private NavButton[] _navs;

        private Panel _singlePage;
        private CardPanel _inputCard;
        private GradientCard _resultCard;
        private CardPanel _detailCard;

        private InputShell _amountInput;
        private ComboBox _unitBox;
        private AccentButton _calcButton;
        private Label _inputHint;
        private ChipButton[] _chips;
        private AccentButton _clearSingleButton;

        private Label _resultAmount;
        private Label _resultUpper;
        private Label _resultMeta;
        private LinkLabel _copyLink;

        private DataGridView _detailGrid;
        private Label _detailEmpty;
        private Panel _totalPanel;
        private Label _totalLabel;
        private Label _totalExactLabel;

        private Timer _debounce;
        private Timer _copyTimer;
        private FeeResult _lastResult;

        private Panel _multiPage;
        private CardPanel _multiToolbar;
        private CardPanel _multiGridCard;
        private GradientCard _multiSummary;
        private InputShell _pkgNameInput;
        private InputShell _pkgAmountInput;
        private ComboBox _pkgUnitBox;
        private AccentButton _addButton;
        private AccentButton _deleteButton;
        private AccentButton _clearButton;
        private AccentButton _exportButton;
        private Label[] _multiLabels;
        private DataGridView _multiGrid;
        private Label _multiEmpty;
        private Label _multiStatus;
        private Label _multiCount;
        private Label _multiTotal;
        private Label _multiTotalUpper;
        private Timer _statusTimer;
        private readonly List<PackageRow> _packages = new List<PackageRow>();

        private Panel _ratesPage;
        private CardPanel _rateCard;
        private CardPanel _ruleCard;
        private DataGridView _rateGrid;
        private Label[] _ruleLines;

        private bool _suppressInput;
        private int _currentPage;

        public MainForm()
        {
            Text = "招标代理服务费计算器";
            Font = Theme.F(9f);
            BackColor = Theme.Bg;
            ClientSize = new Size(1180, 800);
            MinimumSize = new Size(1080, 760);
            StartPosition = FormStartPosition.CenterScreen;
            DoubleBuffered = true;
            KeyPreview = true;
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96f, 96f);
            Icon = LoadAppIcon();

            BuildShell();
            BuildSinglePage();
            BuildMultiPage();
            BuildRatesPage();
            BuildTimers();

            ShowPage(0);
            Resize += delegate { LayoutShell(); };
            KeyDown += MainForm_KeyDown;
            Shown += delegate { _amountInput.FocusInput(); };
        }

        private static Icon LoadAppIcon()
        {
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                using (Stream stream = asm.GetManifestResourceStream("app.ico"))
                {
                    if (stream != null) return new Icon(stream);
                }
            }
            catch { }
            return SystemIcons.Application;
        }

        private void BuildTimers()
        {
            _debounce = new Timer();
            _debounce.Interval = 220;
            _debounce.Tick += delegate
            {
                _debounce.Stop();
                CalculateSingle(false);
            };

            _copyTimer = new Timer();
            _copyTimer.Interval = 1800;
            _copyTimer.Tick += delegate
            {
                _copyTimer.Stop();
                if (_copyLink != null) _copyLink.Text = "复制计算结果";
            };

            _statusTimer = new Timer();
            _statusTimer.Interval = 4200;
            _statusTimer.Tick += delegate
            {
                _statusTimer.Stop();
                if (_multiStatus != null) _multiStatus.Text = "";
            };
        }

        private void BuildShell()
        {
            _contentHost = new Panel();
            _contentHost.BackColor = Theme.Bg;
            _contentHost.Padding = new Padding(22, 18, 22, 20);
            Controls.Add(_contentHost);

            _sidebar = new Panel();
            _sidebar.BackColor = Theme.Sidebar;
            _sidebar.Paint += Sidebar_Paint;
            Controls.Add(_sidebar);

            _footer = new Panel();
            _footer.BackColor = Color.White;
            _footer.Paint += Footer_Paint;
            Controls.Add(_footer);

            _header = new HeaderPanel();
            Controls.Add(_header);

            LogoBadge logo = new LogoBadge();
            logo.SetBounds(28, 27, 46, 46);
            _header.Controls.Add(logo);

            Label title = Theme.Label("招标代理服务费计算器", 19f, Color.FromArgb(27, 58, 87), FontStyle.Bold);
            title.SetBounds(88, 17, 520, 36);
            _header.Controls.Add(title);

            Label subtitle = Theme.Label("差额定率累进法  ·  以包为单位  ·  计算结果保留至元", 9f, Color.FromArgb(95, 116, 136));
            subtitle.SetBounds(90, 55, 620, 22);
            _header.Controls.Add(subtitle);

            Label headerRight1 = Theme.Label("本项目招标文件费率标准", 8.5f, Color.FromArgb(77, 108, 133));
            headerRight1.Name = "headerRight1";
            headerRight1.TextAlign = ContentAlignment.MiddleRight;
            headerRight1.SetBounds(800, 29, 330, 20);
            headerRight1.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _header.Controls.Add(headerRight1);

            Label headerRight2 = Theme.Label("离线运行  ·  v1.0", 8.5f, Color.FromArgb(118, 145, 166));
            headerRight2.Name = "headerRight2";
            headerRight2.TextAlign = ContentAlignment.MiddleRight;
            headerRight2.SetBounds(850, 52, 280, 20);
            headerRight2.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _header.Controls.Add(headerRight2);

            Label navTitle = Theme.Label("功能导航", 8f, Color.FromArgb(138, 163, 181));
            navTitle.SetBounds(22, 16, 120, 18);
            _sidebar.Controls.Add(navTitle);

            _navs = new NavButton[3];
            string[] navText = { "单包计算", "多包汇总", "费率说明" };
            NavIcon[] navIcons = { NavIcon.Calculator, NavIcon.Layers, NavIcon.Table };
            for (int i = 0; i < 3; i++)
            {
                NavButton nav = new NavButton();
                nav.Text = navText[i];
                nav.IconKind = navIcons[i];
                nav.SetBounds(10, 42 + i * 52, 180, 48);
                int index = i;
                nav.Click += delegate { ShowPage(index); };
                _sidebar.Controls.Add(nav);
                _navs[i] = nav;
            }

            Panel divider = new Panel();
            divider.BackColor = Color.FromArgb(225, 238, 248);
            divider.SetBounds(22, 214, 156, 1);
            _sidebar.Controls.Add(divider);

            Label ruleTitle = Theme.Label("计费口径", 8f, Color.FromArgb(138, 163, 181));
            ruleTitle.SetBounds(22, 232, 120, 18);
            _sidebar.Controls.Add(ruleTitle);

            Label ruleBody = Theme.Label("以包为单位\r\n差额定率累进\r\n四舍五入至元", 8.5f, Color.FromArgb(92, 121, 141));
            ruleBody.SetBounds(22, 256, 156, 72);
            _sidebar.Controls.Add(ruleBody);

            Label version = Theme.Label("v1.0  ·  仅供测算", 8f, Color.FromArgb(154, 176, 193));
            version.Name = "sidebarVersion";
            version.SetBounds(22, 600, 156, 18);
            version.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
            _sidebar.Controls.Add(version);

            Label footerLeft = Theme.Label("计算规则：差额定率累进  ·  按包计费  ·  尾数保留至元", 8.5f, Theme.Muted);
            footerLeft.Name = "footerLeft";
            footerLeft.SetBounds(22, 7, 560, 20);
            _footer.Controls.Add(footerLeft);

            Label footerRight = Theme.Label("本工具仅供费用测算，实际缴费以招标代理机构通知为准", 8.5f, Theme.Subtle);
            footerRight.Name = "footerRight";
            footerRight.TextAlign = ContentAlignment.MiddleRight;
            footerRight.SetBounds(700, 7, 458, 20);
            footerRight.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _footer.Controls.Add(footerRight);

            LayoutShell();
        }

        private void Footer_Paint(object sender, PaintEventArgs e)
        {
            using (Pen pen = new Pen(Theme.Border, 1f))
            {
                e.Graphics.DrawLine(pen, 0, 0, _footer.Width, 0);
            }
        }

        private void Sidebar_Paint(object sender, PaintEventArgs e)
        {
            using (Pen pen = new Pen(Theme.Border, 1f))
            {
                e.Graphics.DrawLine(pen, _sidebar.Width - 1, 0, _sidebar.Width - 1, _sidebar.Height);
            }
        }

        private void LayoutShell()
        {
            if (_header == null) return;
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            _header.SetBounds(0, 0, w, 104);
            _footer.SetBounds(0, h - 34, w, 34);
            _sidebar.SetBounds(0, 104, 200, h - 138);
            _contentHost.SetBounds(200, 104, w - 200, h - 138);

            Control[] rights = _header.Controls.Find("headerRight1", false);
            if (rights.Length > 0) rights[0].SetBounds(w - 340, 29, 310, 20);
            rights = _header.Controls.Find("headerRight2", false);
            if (rights.Length > 0) rights[0].SetBounds(w - 340, 52, 310, 20);

            Control[] version = _sidebar.Controls.Find("sidebarVersion", false);
            if (version.Length > 0) version[0].SetBounds(22, _sidebar.Height - 30, 156, 18);

            Control[] fr = _footer.Controls.Find("footerRight", false);
            if (fr.Length > 0) fr[0].SetBounds(w - 520, 7, 498, 20);

            LayoutSinglePage();
            LayoutMultiPage();
            LayoutRatesPage();
        }

        private Panel CreatePage(string title, string description)
        {
            Panel page = new Panel();
            page.Dock = DockStyle.Fill;
            page.BackColor = Theme.Bg;

            Label titleLabel = Theme.Label(title, 17f, Theme.Text, FontStyle.Bold);
            titleLabel.SetBounds(0, 0, 400, 30);
            page.Controls.Add(titleLabel);

            Label descLabel = Theme.Label(description, 9f, Theme.Muted);
            descLabel.SetBounds(1, 32, 760, 20);
            page.Controls.Add(descLabel);

            _contentHost.Controls.Add(page);
            return page;
        }

        // ------------------------------------------------------------------
        // 单包计算
        // ------------------------------------------------------------------
        private void BuildSinglePage()
        {
            _singlePage = CreatePage("单包计算", "输入一个包的中标金额，系统按差额定率累进法逐档计算应缴服务费。");
            _singlePage.Resize += delegate { LayoutSinglePage(); };

            _inputCard = new CardPanel();
            _singlePage.Controls.Add(_inputCard);

            Label cap = Theme.Label("中标金额", 10f, Theme.Text, FontStyle.Bold);
            cap.SetBounds(18, 14, 72, 22);
            _inputCard.Controls.Add(cap);

            Label capHint = Theme.Label("按包填写", 8.5f, Theme.Subtle);
            capHint.SetBounds(92, 15, 100, 20);
            _inputCard.Controls.Add(capHint);

            _amountInput = new InputShell("输入金额", 20f, 52);
            _amountInput.SetBounds(18, 40, 280, 52);
            _amountInput.ValueChanged += delegate
            {
                if (_suppressInput) return;
                _amountInput.Error = false;
                SetSingleHint("支持小数与千分位；结果四舍五入至元。", false);
                _debounce.Stop();
                _debounce.Start();
            };
            _amountInput.Box.KeyDown += SingleInput_KeyDown;
            _inputCard.Controls.Add(_amountInput);

            _unitBox = new ComboBox();
            _unitBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _unitBox.FlatStyle = FlatStyle.Flat;
            _unitBox.Font = Theme.F(10f);
            _unitBox.BackColor = Color.White;
            _unitBox.Items.Add("万元");
            _unitBox.Items.Add("元");
            _unitBox.SelectedIndex = 0;
            _unitBox.SelectedIndexChanged += delegate
            {
                _amountInput.FocusInput();
                CalculateSingle(false);
            };
            _inputCard.Controls.Add(_unitBox);

            _calcButton = new AccentButton();
            _calcButton.Text = "计算";
            _calcButton.Kind = ButtonKind.Primary;
            _calcButton.Click += delegate { CalculateSingle(true); };
            _inputCard.Controls.Add(_calcButton);

            _inputHint = Theme.Label("支持小数与千分位；结果四舍五入至元。", 8.5f, Theme.Muted);
            _inputHint.SetBounds(18, 102, 440, 18);
            _inputCard.Controls.Add(_inputHint);

            _chips = new ChipButton[3];
            string[] chipText = { "1,000 万", "5,000 万", "10,000 万" };
            decimal[] chipValue = { 1000m, 5000m, 10000m };
            for (int i = 0; i < _chips.Length; i++)
            {
                ChipButton chip = new ChipButton(chipText[i]);
                decimal value = chipValue[i];
                chip.Click += delegate
                {
                    _suppressInput = true;
                    _unitBox.SelectedIndex = 0;
                    _amountInput.Value = value.ToString(CultureInfo.InvariantCulture);
                    _suppressInput = false;
                    CalculateSingle(true);
                    _amountInput.FocusInput();
                };
                _inputCard.Controls.Add(chip);
                _chips[i] = chip;
            }

            _clearSingleButton = new AccentButton();
            _clearSingleButton.Text = "清空";
            _clearSingleButton.Kind = ButtonKind.Ghost;
            _clearSingleButton.Font = Theme.F(8.5f, FontStyle.Regular);
            _clearSingleButton.Click += delegate { ClearSingle(); };
            _inputCard.Controls.Add(_clearSingleButton);

            _resultCard = new GradientCard();
            _singlePage.Controls.Add(_resultCard);

            Label resultCap = Theme.Label("应缴招标代理服务费", 9.5f, Color.FromArgb(53, 97, 127));
            resultCap.SetBounds(18, 12, 300, 20);
            _resultCard.Controls.Add(resultCap);

            _resultAmount = Theme.Label("¥ —", 29f, Color.FromArgb(22, 74, 112), FontStyle.Bold);
            _resultAmount.Font = Theme.Number(29f, FontStyle.Bold);
            _resultAmount.SetBounds(16, 30, 360, 54);
            _resultCard.Controls.Add(_resultAmount);

            _resultUpper = Theme.Label("输入金额后自动计算", 8.5f, Color.FromArgb(74, 112, 139));
            _resultUpper.SetBounds(18, 84, 360, 20);
            _resultCard.Controls.Add(_resultUpper);

            _resultMeta = Theme.Label("", 8.5f, Color.FromArgb(88, 121, 143));
            _resultMeta.SetBounds(18, 106, 380, 20);
            _resultCard.Controls.Add(_resultMeta);

            _copyLink = new LinkLabel();
            _copyLink.Text = "复制计算结果";
            _copyLink.Font = Theme.F(8.5f);
            _copyLink.LinkColor = Theme.TealDark;
            _copyLink.ActiveLinkColor = Theme.Gold;
            _copyLink.VisitedLinkColor = Theme.TealDark;
            _copyLink.LinkBehavior = LinkBehavior.HoverUnderline;
            _copyLink.BackColor = Color.Transparent;
            _copyLink.TextAlign = ContentAlignment.MiddleRight;
            _copyLink.Enabled = false;
            _copyLink.Cursor = Cursors.Hand;
            _copyLink.SetBounds(250, 136, 112, 20);
            _copyLink.LinkClicked += delegate { CopyResult(); };
            _resultCard.Controls.Add(_copyLink);

            _detailCard = new CardPanel();
            _singlePage.Controls.Add(_detailCard);

            Label detailTitle = Theme.Label("费用计算明细", 10.5f, Theme.Text, FontStyle.Bold);
            detailTitle.SetBounds(18, 12, 150, 22);
            _detailCard.Controls.Add(detailTitle);

            Label detailSub = Theme.Label("各档金额分别计费后累加", 8.5f, Theme.Subtle);
            detailSub.SetBounds(168, 15, 260, 18);
            _detailCard.Controls.Add(detailSub);

            _detailGrid = Theme.Grid();
            _detailGrid.SetBounds(18, 42, 880, 200);
            _detailGrid.Columns.Add(MakeColumn("idx", "档次", 12, false));
            _detailGrid.Columns.Add(MakeColumn("range", "计费区间（万元）", 33, false));
            _detailGrid.Columns.Add(MakeColumn("rate", "费率", 18, false));
            _detailGrid.Columns.Add(MakeColumn("amount", "本段金额（万元）", 20, true));
            _detailGrid.Columns.Add(MakeColumn("fee", "本段服务费（元）", 22, true));
            _detailGrid.Columns[0].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            _detailGrid.Columns[0].Width = 56;
            _detailGrid.SelectionChanged += delegate
            {
                // 明细表只用于查看/复制，不希望它抢走焦点时仍显示整行高亮。
                if (!_detailGrid.Focused && _detailGrid.SelectedRows.Count > 0)
                {
                    _detailGrid.ClearSelection();
                }
            };
            _detailCard.Controls.Add(_detailGrid);

            _detailEmpty = Theme.Label("输入中标金额后，这里将显示逐档计费过程", 9f, Theme.Subtle);
            _detailEmpty.TextAlign = ContentAlignment.MiddleCenter;
            _detailEmpty.BackColor = Color.White;
            _detailCard.Controls.Add(_detailEmpty);
            _detailEmpty.BringToFront();

            _totalPanel = new Panel();
            _totalPanel.BackColor = Color.FromArgb(247, 251, 255);
            _totalPanel.Paint += TotalPanel_Paint;
            _detailCard.Controls.Add(_totalPanel);

            Label totalCap = Theme.Label("合计服务费", 9f, Theme.Text, FontStyle.Bold);
            totalCap.SetBounds(18, 7, 120, 20);
            _totalPanel.Controls.Add(totalCap);

            _totalExactLabel = Theme.Label("计算值 0.00 元", 8f, Theme.Muted);
            _totalExactLabel.SetBounds(18, 28, 400, 18);
            _totalPanel.Controls.Add(_totalExactLabel);

            _totalLabel = Theme.Label("¥ 0", 22f, Theme.Teal, FontStyle.Bold);
            _totalLabel.Font = Theme.Number(22f, FontStyle.Bold);
            _totalLabel.TextAlign = ContentAlignment.MiddleRight;
            _totalLabel.SetBounds(450, 10, 380, 36);
            _totalLabel.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _totalPanel.Controls.Add(_totalLabel);

            Label detailNote = Theme.Label("依据本项目招标文件费率表  ·  合同执行金额与中标金额不一致时，服务费不作调整", 8f, Theme.Subtle);
            detailNote.SetBounds(18, 344, 800, 18);
            detailNote.Name = "detailNote";
            detailNote.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
            _detailCard.Controls.Add(detailNote);

            ResetSingle();
            LayoutSinglePage();
        }

        private static DataGridViewTextBoxColumn MakeColumn(string name, string header, int weight, bool right)
        {
            DataGridViewTextBoxColumn col = new DataGridViewTextBoxColumn();
            col.Name = name;
            Theme.ConfigureGridColumn(col, header, weight, right);
            return col;
        }

        private void TotalPanel_Paint(object sender, PaintEventArgs e)
        {
            using (Pen pen = new Pen(Theme.Border, 1f))
            {
                e.Graphics.DrawLine(pen, 0, 0, _totalPanel.Width, 0);
            }
        }

        private void LayoutSinglePage()
        {
            if (_singlePage == null || _inputCard == null) return;
            int w = _singlePage.ClientSize.Width;
            int h = _singlePage.ClientSize.Height;
            if (w < 100 || h < 100) return;

            int top = 56;
            int topH = 170;
            int gap = 14;
            int leftW = (int)(w * 0.56);
            if (leftW < 448) leftW = 448;
            if (leftW > w - 330) leftW = w - 330;

            _inputCard.SetBounds(0, top, leftW, topH);
            _resultCard.SetBounds(leftW + gap, top, w - leftW - gap, topH);
            _detailCard.SetBounds(0, top + topH + gap, w, h - (top + topH + gap));

            int calcW = 76;
            int calcX = leftW - 18 - calcW;
            _calcButton.SetBounds(calcX, 44, calcW, 44);

            int unitW = 72;
            int unitX = calcX - 8 - unitW;
            _unitBox.SetBounds(unitX, 51, unitW, 28);

            int amountW = unitX - 8 - 18;
            _amountInput.SetBounds(18, 40, amountW, 52);
            _inputHint.SetBounds(18, 101, leftW - 36, 18);

            int chipX = 18;
            for (int i = 0; i < _chips.Length; i++)
            {
                _chips[i].SetBounds(chipX, 124, _chips[i].Width, 26);
                chipX += _chips[i].Width + 7;
            }
            _clearSingleButton.SetBounds(leftW - 18 - 54, 123, 54, 28);

            int rw = _resultCard.Width;
            _resultAmount.SetBounds(16, 30, rw - 32, 54);
            _resultUpper.SetBounds(18, 84, rw - 36, 20);
            _resultMeta.SetBounds(18, 106, rw - 36, 20);
            _copyLink.SetBounds(rw - 18 - 112, 136, 112, 20);

            int cw = _detailCard.Width;
            int ch = _detailCard.Height;
            int totalY = ch - 80;
            _totalPanel.SetBounds(1, totalY, cw - 2, 58);
            _totalLabel.SetBounds(cw - 18 - 360, 10, 360, 36);
            _detailGrid.SetBounds(18, 42, cw - 36, totalY - 42 - 6);
            _detailEmpty.SetBounds(18, 42, cw - 36, totalY - 42 - 6);

            Control[] note = _detailCard.Controls.Find("detailNote", false);
            if (note.Length > 0) note[0].SetBounds(18, ch - 21, cw - 36, 18);
        }

        private void SingleInput_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                _debounce.Stop();
                CalculateSingle(true);
            }
        }

        private void SetSingleHint(string text, bool error)
        {
            _inputHint.Text = text;
            _inputHint.ForeColor = error ? Theme.Danger : Theme.Muted;
        }

        private void ClearSingle()
        {
            _suppressInput = true;
            _amountInput.Value = "";
            _unitBox.SelectedIndex = 0;
            _suppressInput = false;
            _amountInput.Error = false;
            SetSingleHint("支持小数与千分位；结果四舍五入至元。", false);
            ResetSingle();
            _amountInput.FocusInput();
        }

        private void ResetSingle()
        {
            _lastResult = null;
            _resultAmount.Text = "¥ —";
            _resultUpper.Text = "输入金额后自动计算";
            _resultMeta.Text = "";
            _copyLink.Enabled = false;
            _copyLink.Text = "复制计算结果";
            _detailGrid.Rows.Clear();
            _detailGrid.Visible = false;
            _detailEmpty.Visible = true;
            _totalLabel.Text = "¥ 0";
            _totalExactLabel.Text = "计算值 0.00 元";
        }

        private void CalculateSingle(bool fromButton)
        {
            string error;
            decimal amountWan;
            if (!FeeCalculator.TryParseAmount(_amountInput.Value, _unitBox.SelectedItem as string, out amountWan, out error))
            {
                if (string.IsNullOrEmpty(_amountInput.Value.Trim()))
                {
                    _amountInput.Error = false;
                    SetSingleHint("支持小数与千分位；结果四舍五入至元。", false);
                    ResetSingle();
                    return;
                }

                _amountInput.Error = true;
                SetSingleHint(error, true);
                ResetSingle();
                if (fromButton) _amountInput.FocusInput();
                return;
            }

            _amountInput.Error = false;
            SetSingleHint("支持小数与千分位；结果四舍五入至元。", false);

            FeeResult result = FeeCalculator.Calculate(amountWan);
            _lastResult = result;

            string feeText = "¥ " + FeeCalculator.FormatYuanInteger(result.FeeYuan);
            _resultAmount.Text = feeText;
            float size = 29f;
            if (feeText.Length > 13) size = 21f;
            else if (feeText.Length > 10) size = 24f;
            else if (feeText.Length > 8) size = 27f;
            _resultAmount.Font = Theme.Number(size, FontStyle.Bold);

            _resultUpper.Text = ChineseMoney.ToChineseYuan(result.FeeYuan);
            _resultMeta.Text = "计算值 " + FeeCalculator.FormatYuan(result.FeeYuanExact) + " 元   ·   综合费率 " +
                               result.EffectiveRate.ToString("0.####", CultureInfo.InvariantCulture) + "%";
            _copyLink.Enabled = true;
            _copyLink.Text = "复制计算结果";

            _totalLabel.Text = "¥ " + FeeCalculator.FormatYuanInteger(result.FeeYuan);
            _totalExactLabel.Text = "计算值 " + FeeCalculator.FormatYuan(result.FeeYuanExact) + " 元" +
                (result.FeeYuan != result.FeeYuanExact ? "  ·  四舍五入至元" : "");

            _detailGrid.Rows.Clear();
            for (int i = 0; i < result.Segments.Count; i++)
            {
                FeeSegment seg = result.Segments[i];
                _detailGrid.Rows.Add(
                    (i + 1).ToString(CultureInfo.InvariantCulture),
                    seg.Bracket.RangeText,
                    seg.Bracket.RateText,
                    FeeCalculator.FormatWan(seg.AmountWan),
                    FeeCalculator.FormatYuan(seg.FeeYuanExact));
            }

            bool hasRows = result.Segments.Count > 0;
            _detailGrid.Visible = hasRows;
            _detailEmpty.Visible = !hasRows;
            if (hasRows)
            {
                _detailGrid.ClearSelection();
                _detailGrid.CurrentCell = null;
            }
            else
            {
                _detailEmpty.Text = "请输入大于 0 的中标金额";
            }
        }

        private void CopyResult()
        {
            if (_lastResult == null) return;
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("招标代理服务费计算");
                sb.AppendLine("中标金额：" + FeeCalculator.FormatWan(_lastResult.AmountWan) + " 万元（" +
                              FeeCalculator.FormatYuan(_lastResult.AmountYuan) + " 元）");
                sb.AppendLine("应缴服务费：¥ " + FeeCalculator.FormatYuanInteger(_lastResult.FeeYuan) + " 元");
                sb.AppendLine(ChineseMoney.ToChineseYuan(_lastResult.FeeYuan));
                sb.AppendLine("计算值：" + FeeCalculator.FormatYuan(_lastResult.FeeYuanExact) + " 元（四舍五入至元）");
                sb.AppendLine("综合费率：" + _lastResult.EffectiveRate.ToString("0.####", CultureInfo.InvariantCulture) + "%");
                sb.AppendLine("计费明细：");
                for (int i = 0; i < _lastResult.Segments.Count; i++)
                {
                    FeeSegment seg = _lastResult.Segments[i];
                    sb.AppendLine("  " + (i + 1) + ". " + seg.Bracket.RangeText + "  " +
                                  FeeCalculator.FormatWan(seg.AmountWan) + " 万元 × " + seg.Bracket.RateText +
                                  " = " + FeeCalculator.FormatYuan(seg.FeeYuanExact) + " 元");
                }
                sb.AppendLine("计费方式：按包计费，差额定率累进法。");
                Clipboard.SetText(sb.ToString());
                _copyLink.Text = "已复制";
                _copyTimer.Stop();
                _copyTimer.Start();
            }
            catch
            {
                MessageBox.Show(this, "复制失败，请稍后重试。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        // ------------------------------------------------------------------
        // 多包汇总
        // ------------------------------------------------------------------
        private void BuildMultiPage()
        {
            _multiPage = CreatePage("多包汇总", "按包分别录入中标金额，逐包计算后汇总；适用于一次投标含多个包的场景。");
            _multiPage.Resize += delegate { LayoutMultiPage(); };

            _multiToolbar = new CardPanel();
            _multiPage.Controls.Add(_multiToolbar);

            _multiLabels = new Label[3];
            string[] labels = { "包号 / 名称", "中标金额", "单位" };
            for (int i = 0; i < labels.Length; i++)
            {
                Label label = Theme.Label(labels[i], 8.5f, Theme.Muted);
                label.SetBounds(18, 8, 120, 18);
                _multiToolbar.Controls.Add(label);
                _multiLabels[i] = label;
            }

            _pkgNameInput = new InputShell("如：包 1 / 电缆包", 10.5f, 36);
            _multiToolbar.Controls.Add(_pkgNameInput);

            _pkgAmountInput = new InputShell("中标金额", 10.5f, 36);
            _pkgAmountInput.ValueChanged += delegate { _pkgAmountInput.Error = false; };
            _pkgAmountInput.Box.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    AddPackage();
                }
            };
            _multiToolbar.Controls.Add(_pkgAmountInput);

            _pkgUnitBox = new ComboBox();
            _pkgUnitBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _pkgUnitBox.FlatStyle = FlatStyle.Flat;
            _pkgUnitBox.Font = Theme.F(9.5f);
            _pkgUnitBox.Items.Add("万元");
            _pkgUnitBox.Items.Add("元");
            _pkgUnitBox.SelectedIndex = 0;
            _multiToolbar.Controls.Add(_pkgUnitBox);

            _addButton = new AccentButton();
            _addButton.Text = "添加";
            _addButton.Kind = ButtonKind.Primary;
            _addButton.Click += delegate { AddPackage(); };
            _multiToolbar.Controls.Add(_addButton);

            _deleteButton = new AccentButton();
            _deleteButton.Text = "删除";
            _deleteButton.Kind = ButtonKind.Outline;
            _deleteButton.Click += delegate { DeleteSelectedPackage(); };
            _multiToolbar.Controls.Add(_deleteButton);

            _clearButton = new AccentButton();
            _clearButton.Text = "清空";
            _clearButton.Kind = ButtonKind.Ghost;
            _clearButton.Click += delegate { ClearPackages(); };
            _multiToolbar.Controls.Add(_clearButton);

            _exportButton = new AccentButton();
            _exportButton.Text = "导出 CSV";
            _exportButton.Kind = ButtonKind.Outline;
            _exportButton.Click += delegate { ExportCsv(); };
            _multiToolbar.Controls.Add(_exportButton);

            _multiGridCard = new CardPanel();
            _multiPage.Controls.Add(_multiGridCard);

            Label gridTitle = Theme.Label("包件汇总", 10.5f, Theme.Text, FontStyle.Bold);
            gridTitle.SetBounds(18, 12, 120, 22);
            _multiGridCard.Controls.Add(gridTitle);

            _multiStatus = Theme.Label("", 8.5f, Theme.Success);
            _multiStatus.TextAlign = ContentAlignment.MiddleRight;
            _multiStatus.SetBounds(500, 13, 380, 20);
            _multiStatus.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _multiGridCard.Controls.Add(_multiStatus);

            _multiGrid = Theme.Grid();
            _multiGrid.SetBounds(18, 42, 880, 200);
            _multiGrid.Columns.Add(MakeColumn("no", "序号", 10, false));
            _multiGrid.Columns.Add(MakeColumn("name", "包号 / 名称", 38, false));
            _multiGrid.Columns.Add(MakeColumn("amount", "中标金额（万元）", 22, true));
            _multiGrid.Columns.Add(MakeColumn("rate", "综合费率", 16, true));
            _multiGrid.Columns.Add(MakeColumn("fee", "服务费（元）", 22, true));
            _multiGrid.Columns[0].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            _multiGrid.Columns[0].Width = 50;
            _multiGrid.SelectionChanged += delegate { _deleteButton.Enabled = _multiGrid.SelectedRows.Count > 0; };
            _multiGridCard.Controls.Add(_multiGrid);

            _multiEmpty = Theme.Label("尚未添加包件。填写包号和金额后，点击“添加”。", 9f, Theme.Subtle);
            _multiEmpty.TextAlign = ContentAlignment.MiddleCenter;
            _multiEmpty.BackColor = Color.White;
            _multiGridCard.Controls.Add(_multiEmpty);
            _multiEmpty.BringToFront();

            _multiSummary = new GradientCard();
            _multiPage.Controls.Add(_multiSummary);

            _multiCount = Theme.Label("共 0 个包", 10f, Color.FromArgb(27, 74, 107), FontStyle.Bold);
            _multiCount.SetBounds(18, 12, 260, 22);
            _multiSummary.Controls.Add(_multiCount);

            _multiTotalUpper = Theme.Label("按包分别计算并四舍五入后合计", 8.5f, Color.FromArgb(88, 121, 143));
            _multiTotalUpper.SetBounds(18, 38, 420, 20);
            _multiSummary.Controls.Add(_multiTotalUpper);

            Label totalCap = Theme.Label("合计服务费（元 · 按包四舍五入）", 8.5f, Color.FromArgb(53, 97, 127));
            totalCap.TextAlign = ContentAlignment.MiddleRight;
            totalCap.SetBounds(520, 7, 390, 18);
            totalCap.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _multiSummary.Controls.Add(totalCap);

            _multiTotal = Theme.Label("¥ 0", 25f, Color.FromArgb(22, 74, 112), FontStyle.Bold);
            _multiTotal.Font = Theme.Number(25f, FontStyle.Bold);
            _multiTotal.TextAlign = ContentAlignment.MiddleRight;
            _multiTotal.SetBounds(430, 25, 480, 44);
            _multiTotal.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _multiSummary.Controls.Add(_multiTotal);

            _deleteButton.Enabled = false;
            UpdateMultiSummary();
            LayoutMultiPage();
        }

        private void LayoutMultiPage()
        {
            if (_multiPage == null || _multiToolbar == null) return;
            int w = _multiPage.ClientSize.Width;
            int h = _multiPage.ClientSize.Height;
            if (w < 100 || h < 100) return;

            _multiToolbar.SetBounds(0, 56, w, 84);

            int pad = 18;
            int gap = 8;
            int exportW = 100;
            int clearW = 56;
            int deleteW = 72;
            int addW = 74;
            int unitW = 64;
            int amountW = 150;

            int exportX = w - pad - exportW;
            int clearX = exportX - gap - clearW;
            int deleteX = clearX - gap - deleteW;
            int addX = deleteX - gap - addW;
            int unitX = addX - gap - unitW;
            int amountX = unitX - gap - amountW;
            int nameX = pad;
            int nameW = amountX - gap - nameX;

            _multiLabels[0].SetBounds(nameX, 7, nameW, 18);
            _multiLabels[1].SetBounds(amountX, 7, amountW, 18);
            _multiLabels[2].SetBounds(unitX, 7, unitW, 18);

            _pkgNameInput.SetBounds(nameX, 28, nameW, 36);
            _pkgAmountInput.SetBounds(amountX, 28, amountW, 36);
            _pkgUnitBox.SetBounds(unitX, 35, unitW, 26);
            _addButton.SetBounds(addX, 28, addW, 36);
            _deleteButton.SetBounds(deleteX, 28, deleteW, 36);
            _clearButton.SetBounds(clearX, 28, clearW, 36);
            _exportButton.SetBounds(exportX, 28, exportW, 36);

            int summaryH = 82;
            int summaryY = h - summaryH;
            _multiSummary.SetBounds(0, summaryY, w, summaryH);
            _multiGridCard.SetBounds(0, 154, w, summaryY - 14 - 154);

            int cw = _multiGridCard.Width;
            int ch = _multiGridCard.Height;
            _multiGrid.SetBounds(18, 42, cw - 36, ch - 52);
            _multiEmpty.SetBounds(18, 42, cw - 36, ch - 52);
            _multiStatus.SetBounds(cw - 18 - 380, 13, 380, 20);

            int sw = _multiSummary.Width;
            _multiTotal.SetBounds(sw - 18 - 480, 25, 480, 44);
            Label totalCap = null;
            foreach (Control c in _multiSummary.Controls)
            {
                if (c is Label && c.Text.StartsWith("合计服务费", StringComparison.Ordinal)) totalCap = (Label)c;
            }
            if (totalCap != null) totalCap.SetBounds(sw - 18 - 390, 7, 390, 18);
        }

        private void AddPackage()
        {
            string name = _pkgNameInput.Value.Trim();
            if (name.Length == 0)
            {
                name = "包 " + (_packages.Count + 1).ToString(CultureInfo.InvariantCulture);
            }

            string error;
            decimal amountWan;
            if (!FeeCalculator.TryParseAmount(_pkgAmountInput.Value, _pkgUnitBox.SelectedItem as string, out amountWan, out error))
            {
                _pkgAmountInput.Error = true;
                ShowMultiStatus(error, true);
                _pkgAmountInput.FocusInput();
                return;
            }

            _pkgAmountInput.Error = false;
            FeeResult result = FeeCalculator.Calculate(amountWan);
            PackageRow row = new PackageRow();
            row.Name = name;
            row.AmountWan = amountWan;
            row.FeeYuan = result.FeeYuan;
            row.EffectiveRate = result.EffectiveRate;
            row.Result = result;
            _packages.Add(row);

            int index = _multiGrid.Rows.Add(
                _packages.Count.ToString(CultureInfo.InvariantCulture),
                name,
                FeeCalculator.FormatWan(amountWan),
                result.EffectiveRate.ToString("0.####", CultureInfo.InvariantCulture) + "%",
                FeeCalculator.FormatYuanInteger(result.FeeYuan));
            _multiGrid.Rows[index].Tag = row;
            _multiGrid.ClearSelection();
            _multiGrid.Rows[index].Selected = true;

            _pkgNameInput.Value = "";
            _pkgAmountInput.Value = "";
            _pkgNameInput.Error = false;
            _pkgAmountInput.Error = false;
            _pkgNameInput.FocusInput();
            ShowMultiStatus("已添加：" + name, false);
            UpdateMultiSummary();
        }

        private void DeleteSelectedPackage()
        {
            if (_multiGrid.SelectedRows.Count == 0)
            {
                ShowMultiStatus("请先选择要删除的包件", true);
                return;
            }

            PackageRow row = _multiGrid.SelectedRows[0].Tag as PackageRow;
            if (row == null) return;
            _packages.Remove(row);
            _multiGrid.Rows.Remove(_multiGrid.SelectedRows[0]);
            ReindexPackages();
            UpdateMultiSummary();
            ShowMultiStatus("已删除：" + row.Name, false);
        }

        private void ReindexPackages()
        {
            for (int i = 0; i < _multiGrid.Rows.Count; i++)
            {
                _multiGrid.Rows[i].Cells[0].Value = (i + 1).ToString(CultureInfo.InvariantCulture);
            }
        }

        private void ClearPackages()
        {
            if (_packages.Count == 0) return;
            DialogResult answer = MessageBox.Show(this, "确定清空全部包件吗？", "清空确认",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (answer != DialogResult.Yes) return;

            _packages.Clear();
            _multiGrid.Rows.Clear();
            UpdateMultiSummary();
            ShowMultiStatus("已清空全部包件", false);
        }

        private void UpdateMultiSummary()
        {
            decimal total = 0m;
            for (int i = 0; i < _packages.Count; i++)
            {
                total += _packages[i].FeeYuan;
            }

            _multiCount.Text = "共 " + _packages.Count.ToString(CultureInfo.InvariantCulture) + " 个包";
            _multiTotal.Text = "¥ " + FeeCalculator.FormatYuanInteger(total);
            _multiTotalUpper.Text = total > 0m
                ? ChineseMoney.ToChineseYuan(total)
                : "按包分别计算并四舍五入后合计";

            float size = 25f;
            if (_multiTotal.Text.Length > 14) size = 20f;
            else if (_multiTotal.Text.Length > 11) size = 22f;
            _multiTotal.Font = Theme.Number(size, FontStyle.Bold);

            bool empty = _packages.Count == 0;
            _multiGrid.Visible = !empty;
            _multiEmpty.Visible = empty;
            _deleteButton.Enabled = _multiGrid.SelectedRows.Count > 0;
            _exportButton.Enabled = !empty;
        }

        private void ShowMultiStatus(string text, bool error)
        {
            _multiStatus.Text = text;
            _multiStatus.ForeColor = error ? Theme.Danger : Theme.Success;
            _statusTimer.Stop();
            _statusTimer.Start();
        }

        private void ExportCsv()
        {
            if (_packages.Count == 0)
            {
                ShowMultiStatus("没有可导出的包件", true);
                return;
            }

            SaveFileDialog dialog = new SaveFileDialog();
            dialog.Title = "导出招标代理服务费汇总";
            dialog.Filter = "CSV 文件 (*.csv)|*.csv";
            dialog.FileName = "招标代理服务费汇总_" + DateTime.Now.ToString("yyyyMMdd_HHmm", CultureInfo.InvariantCulture) + ".csv";
            if (dialog.ShowDialog(this) != DialogResult.OK) return;

            try
            {
                File.WriteAllText(dialog.FileName, BuildCsvText(), new UTF8Encoding(true));
                ShowMultiStatus("已导出：" + Path.GetFileName(dialog.FileName), false);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "导出失败：" + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        internal string BuildCsvText()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("序号,包号/名称,中标金额（万元）,中标金额（元）,综合费率,服务费（元）");
            decimal total = 0m;
            for (int i = 0; i < _packages.Count; i++)
            {
                PackageRow row = _packages[i];
                total += row.FeeYuan;
                sb.AppendLine(string.Join(",", new string[]
                {
                    (i + 1).ToString(CultureInfo.InvariantCulture),
                    EscapeCsv(row.Name),
                    row.AmountWan.ToString("0.######", CultureInfo.InvariantCulture),
                    (row.AmountWan * 10000m).ToString("0.00", CultureInfo.InvariantCulture),
                    row.EffectiveRate.ToString("0.####", CultureInfo.InvariantCulture) + "%",
                    row.FeeYuan.ToString("0", CultureInfo.InvariantCulture)
                }));
            }
            sb.AppendLine("合计,,,,," + total.ToString("0", CultureInfo.InvariantCulture));
            sb.AppendLine("说明：按包计费，差额定率累进法；服务费四舍五入保留至元。");
            return sb.ToString();
        }

        private static string EscapeCsv(string value)
        {
            if (value == null) return "";
            if (value.IndexOfAny(new char[] { ',', '"', '\r', '\n' }) >= 0)
            {
                return "\"" + value.Replace("\"", "\"\"") + "\"";
            }
            return value;
        }

        // ------------------------------------------------------------------
        // 费率说明
        // ------------------------------------------------------------------
        private void BuildRatesPage()
        {
            _ratesPage = CreatePage("费率说明", "本项目招标文件规定的招标代理服务费费率，按差额定率累进法分档计算。");
            _ratesPage.Resize += delegate { LayoutRatesPage(); };

            _rateCard = new CardPanel();
            _ratesPage.Controls.Add(_rateCard);

            Label tableTitle = Theme.Label("费率表", 10.5f, Theme.Text, FontStyle.Bold);
            tableTitle.SetBounds(18, 12, 120, 22);
            _rateCard.Controls.Add(tableTitle);

            Label unitLabel = Theme.Label("金额单位：万元", 8.5f, Theme.Subtle);
            unitLabel.TextAlign = ContentAlignment.MiddleRight;
            unitLabel.SetBounds(600, 15, 300, 18);
            unitLabel.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _rateCard.Controls.Add(unitLabel);

            _rateGrid = Theme.Grid();
            _rateGrid.RowTemplate.Height = 26;
            _rateGrid.SetBounds(18, 42, 880, 302);
            _rateGrid.Columns.Add(MakeColumn("no", "档次", 12, false));
            _rateGrid.Columns.Add(MakeColumn("range", "中标金额（万元）", 58, false));
            _rateGrid.Columns.Add(MakeColumn("rate", "费率", 30, true));
            _rateGrid.Columns[0].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            _rateGrid.Columns[0].Width = 56;
            _rateCard.Controls.Add(_rateGrid);

            for (int i = 0; i < FeeCalculator.Brackets.Length; i++)
            {
                FeeBracket bracket = FeeCalculator.Brackets[i];
                _rateGrid.Rows.Add(
                    (i + 1).ToString(CultureInfo.InvariantCulture),
                    bracket.RangeText,
                    bracket.RateText);
            }
            _rateGrid.ClearSelection();

            _ruleCard = new CardPanel();
            _ratesPage.Controls.Add(_ruleCard);

            Label ruleTitle = Theme.Label("计费规则与示例", 10.5f, Theme.Text, FontStyle.Bold);
            ruleTitle.SetBounds(18, 10, 180, 22);
            _ruleCard.Controls.Add(ruleTitle);

            _ruleLines = new Label[5];
            string[] lines =
            {
                "计费基数：以包为单位，按该包中标金额计算；合同执行金额大于或小于中标金额时，服务费不作调整。",
                "计算方法：各档金额分别乘以对应费率后累加，即差额定率累进法。",
                "尾数处理：计算结果四舍五入，保留至元。",
                "示    例：中标金额 1,000 万元 → 100×1.5% + 400×1.1% + 500×0.8% = 9.9 万元（99,000 元）。",
                "依    据：本项目招标文件《招标代理服务费》章节；本工具仅供测算，实际缴费以招标代理机构通知为准。"
            };
            for (int i = 0; i < lines.Length; i++)
            {
                Label line = Theme.Label(lines[i], 8.5f, i == 4 ? Theme.Subtle : Theme.Muted);
                line.SetBounds(18, 38 + i * 21, 900, 20);
                _ruleCard.Controls.Add(line);
                _ruleLines[i] = line;
            }
            LayoutRatesPage();
        }

        private void LayoutRatesPage()
        {
            if (_ratesPage == null || _rateCard == null) return;
            int w = _ratesPage.ClientSize.Width;
            int h = _ratesPage.ClientSize.Height;
            if (w < 100 || h < 100) return;

            _rateCard.SetBounds(0, 56, w, 356);
            int cw = _rateCard.Width;
            _rateGrid.SetBounds(18, 42, cw - 36, 302);

            int ruleY = 56 + 356 + 14;
            int ruleH = h - ruleY;
            if (ruleH < 90) ruleH = 90;
            _ruleCard.SetBounds(0, ruleY, w, ruleH);

            for (int i = 0; i < _ruleLines.Length; i++)
            {
                _ruleLines[i].SetBounds(18, 38 + i * 21, w - 36, 20);
            }
        }

        // ------------------------------------------------------------------
        // 导航与快捷键
        // ------------------------------------------------------------------
        private void ShowPage(int index)
        {
            if (index < 0 || index > 2) return;
            _currentPage = index;
            Panel[] pages = { _singlePage, _multiPage, _ratesPage };
            for (int i = 0; i < pages.Length; i++)
            {
                if (pages[i] != null) pages[i].Visible = (i == index);
                if (_navs[i] != null) _navs[i].Selected = (i == index);
            }

            if (index == 0 && _amountInput != null && _amountInput.Value.Length == 0)
            {
                _amountInput.FocusInput();
            }
            else if (index == 1 && _pkgNameInput != null && _pkgNameInput.Value.Length == 0)
            {
                _pkgNameInput.FocusInput();
            }
        }

        private void MainForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.D1) { ShowPage(0); e.SuppressKeyPress = true; }
            else if (e.Control && e.KeyCode == Keys.D2) { ShowPage(1); e.SuppressKeyPress = true; }
            else if (e.Control && e.KeyCode == Keys.D3) { ShowPage(2); e.SuppressKeyPress = true; }
            else if (e.KeyCode == Keys.Delete && _currentPage == 1 && !_pkgAmountInput.Box.Focused && !_pkgNameInput.Box.Focused)
            {
                DeleteSelectedPackage();
                e.SuppressKeyPress = true;
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_debounce != null) _debounce.Stop();
            if (_copyTimer != null) _copyTimer.Stop();
            if (_statusTimer != null) _statusTimer.Stop();
            base.OnFormClosing(e);
        }

        // 以下方法仅用于生成界面预览，不影响正常使用。
        internal void DemoSetAmount(decimal amountWan)
        {
            _suppressInput = true;
            _unitBox.SelectedIndex = 0;
            _amountInput.Value = amountWan.ToString(CultureInfo.InvariantCulture);
            _suppressInput = false;
            CalculateSingle(true);
        }

        internal void DemoShowPage(int index)
        {
            ShowPage(index);
        }

        internal void DemoAddPackages()
        {
            string[] names = { "包 1 · 35kV 电力电缆", "包 2 · 电缆附件", "包 3 · 接地装置" };
            decimal[] amounts = { 1234.5678m, 860m, 5200m };
            for (int i = 0; i < names.Length; i++)
            {
                _pkgNameInput.Value = names[i];
                _pkgUnitBox.SelectedIndex = 0;
                _pkgAmountInput.Value = amounts[i].ToString(CultureInfo.InvariantCulture);
                AddPackage();
            }
        }
    }
}
