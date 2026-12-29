using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace wumgr
{
    public partial class WuMgr
    {
        private int modernResizeGrip = 7;
        private static readonly Color UiBackground = Color.FromArgb(24, 24, 24);
        private static readonly Color UiSurface = Color.FromArgb(32, 32, 32);
        private static readonly Color UiSidebar = Color.FromArgb(17, 17, 17);
        private static readonly Color UiSidebarHover = Color.FromArgb(43, 43, 43);
        private static readonly Color UiAccent = Color.FromArgb(224, 226, 230);
        private static readonly Color UiAccentHover = Color.FromArgb(246, 247, 249);
        private static readonly Color UiText = Color.FromArgb(246, 246, 246);
        private static readonly Color UiMuted = Color.FromArgb(163, 163, 163);
        private static readonly Color UiBorder = Color.FromArgb(58, 58, 58);
        private static readonly Color UiSuccess = Color.FromArgb(207, 211, 217);
        private static readonly Color UiDanger = Color.FromArgb(226, 126, 132);
        private static readonly Color UiInput = Color.FromArgb(40, 40, 40);
        private static readonly Color UiHover = Color.FromArgb(49, 49, 49);

        private Label modernPageTitle;
        private Label modernPageSubtitle;
        private Label modernSelectionSummary;
        private Label modernEditionLabel;
        private Label modernActionHint;
        private TableLayoutPanel modernSelectionGrid;
        private TableLayoutPanel modernUpdatePageLayout;
        private TableLayoutPanel modernUpdateToolsLayout;
        private Control modernUpdateToolsSurface;
        private Control modernFilterSurface;
        private Button modernCategoryFilterButton;
        private Button modernSearchToggleButton;
        private ToolStripDropDown modernCategoryFilterMenu;
        private readonly Dictionary<Button, string> modernCategoryFilterButtons =
            new Dictionary<Button, string>();
        private DateTime modernCategoryFilterClosedAt = DateTime.MinValue;
        private const int ModernCategoryFilterMenuHeight = 232;
        private string modernCategoryFilter = string.Empty;
        private bool modernSearchToolsVisible;
        private Button modernLogButton;
        private Panel modernOptionsPage;
        private Panel modernControlPage;
        private Panel modernUpdatePage;
        private Panel modernSettingsPage;
        private CheckBox modernSettingsButton;
        private Button modernMaximizeButton;
        private ModernProgressBar modernProgress;
        private Button modernRebootButton;
        private ModernUpdateList modernUpdateList;
        private readonly List<DarkComboBoxRenderer> modernComboRenderers = new List<DarkComboBoxRenderer>();
        private readonly Dictionary<Button, ActionButtonVisualStyle> actionButtonStyles =
            new Dictionary<Button, ActionButtonVisualStyle>();
        private Timer actionButtonHoverTimer;
        private Timer modernListToolTipTimer;
        private string modernListToolTipCell = string.Empty;
        private string modernListToolTipText = string.Empty;
        private Point modernListToolTipPoint;
        private bool modernLogVisible;
        private bool modernSettingsVisible;
        private int modernSortColumn = -1;
        private bool modernSortDescending;

        private enum CaptionButtonIcon
        {
            Minimize,
            Maximize,
            Close
        }

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hWnd, string pszSubAppName, string pszSubIdList);

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hWnd, int dwAttribute, ref int pvAttribute, int cbAttribute);

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll", EntryPoint = "SendMessage")]
        private static extern IntPtr SendWindowMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", EntryPoint = "SendMessage", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendTextMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        private void InitializeModernUi()
        {
            SuspendLayout();
            otaFeatureAvailable = HasOtaManifestRegistration();

            Text = "WinSlim Update";
            BackColor = UiBackground;
            Font = UiFonts.Create(9.5F, FontStyle.Regular, GraphicsUnit.Point);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.None;
            MinimumSize = new Size(1040, 680);
            ClientSize = new Size(1180, 760);
            AutoScaleMode = AutoScaleMode.Dpi;

            tableLayoutPanel1.Controls.Remove(tableLayoutPanel2);
            tableLayoutPanel1.Controls.Remove(panelList);
            tableLayoutPanel2.Controls.Remove(tabs);

            Controls.Clear();

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.Margin = Padding.Empty;
            root.Padding = new Padding(1);
            root.BackColor = UiBorder;
            root.ColumnCount = 1;
            root.RowCount = 2;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            TableLayoutPanel shell = new TableLayoutPanel();
            shell.Name = "modernShell";
            shell.Dock = DockStyle.Fill;
            shell.Margin = Padding.Empty;
            shell.Padding = Padding.Empty;
            shell.BackColor = UiBackground;
            shell.ColumnCount = 2;
            shell.RowCount = 1;
            shell.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 234F));
            shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            shell.Controls.Add(BuildSidebar(), 0, 0);
            shell.Controls.Add(BuildMainArea(), 1, 0);
            root.Controls.Add(BuildTitleBar(), 0, 0);
            root.Controls.Add(shell, 0, 1);
            Controls.Add(root);
            UiFonts.Apply(this);
            WindowResizeFilter resizeFilter = new WindowResizeFilter(this);
            Application.AddMessageFilter(resizeFilter);
            Disposed += delegate { Application.RemoveMessageFilter(resizeFilter); };
            LocationChanged += delegate
            {
                if (WindowState == FormWindowState.Normal && IsHandleCreated)
                    MaximizedBounds = Screen.FromHandle(Handle).WorkingArea;
            };

            Resize += delegate
            {
                UpdateWindowButton();
                UpdateWindowCorners();
            };
            HandleCreated += delegate { UpdateWindowCorners(); };

            ConfigureModernToolTips();
            ApplyExplorerTheme();
            UpdateModernPage();
            UpdateModernSelectionSummary();
            UpdateModernEmptyState();

            if (Program.TestArg("-preview-progress"))
            {
                progTotal.Style = ProgressBarStyle.Marquee;
                lblStatus.Text = "Buscando actualizaciones...";
                btnCancel.Visible = true;
                SyncModernProgress(true);
            }
            if (Program.TestArg("-preview-reboot"))
            {
                rebootPending = true;
                UpdateState();
            }
            if (Program.TestArg("-preview-history"))
                PopulateHistoryPreview();
            else if (Program.TestArg("-preview-list") || Program.TestArg("-preview-scroll"))
                PopulateListPreview();
            if (Program.TestArg("-preview-packages"))
                ShowPackageUpdatesPage();
            if (Program.TestArg("-preview-otas"))
                ShowOtaUpdatesPage();
            if (Program.TestArg("-preview-settings"))
            {
                if (dlSource.Items.Count == 0)
                {
                    dlSource.Items.AddRange(new object[] { "Windows Update", "Microsoft Update", "Catálogo offline" });
                    dlSource.SelectedIndex = 0;
                }
                dlSource.Enabled = true;
                dlAutoCheck.Enabled = true;
                ShowSettingsPage();
            }
            if (Program.TestArg("-preview-tooltip"))
            {
                BeginInvoke(new MethodInvoker(delegate
                {
                    string previewText = "Actualización de inteligencia de seguridad para Microsoft Defender Antivirus";
                    toolTip.SetToolTip(modernUpdateList, previewText);
                    toolTip.Show(previewText, modernUpdateList, new Point(180, 105), 6000);
                }));
            }
            if (Program.TestArg("-preview-about"))
            {
                Timer previewAboutTimer = new Timer();
                previewAboutTimer.Interval = 450;
                previewAboutTimer.Tick += delegate
                {
                    previewAboutTimer.Stop();
                    previewAboutTimer.Dispose();
                    menuAbout_Click(null, null);
                };
                previewAboutTimer.Start();
            }

            ResumeLayout(true);
        }

        private Control BuildTitleBar()
        {
            TableLayoutPanel titleBar = new TableLayoutPanel();
            titleBar.Dock = DockStyle.Fill;
            titleBar.Margin = Padding.Empty;
            titleBar.Padding = Padding.Empty;
            titleBar.BackColor = Color.FromArgb(14, 14, 14);
            titleBar.ColumnCount = 3;
            titleBar.RowCount = 1;
            titleBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 234F));
            titleBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            titleBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 138F));
            titleBar.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            Panel identity = new Panel();
            identity.Dock = DockStyle.Fill;
            identity.Margin = Padding.Empty;
            identity.BackColor = titleBar.BackColor;
            Label title = CreateLabel("◆  WinSlim Update", 10.5F, FontStyle.Bold, UiText);
            title.Dock = DockStyle.Fill;
            title.Padding = new Padding(4, 0, 0, 0);
            title.TextAlign = ContentAlignment.MiddleLeft;
            Button appMenu = CreateWindowButton("☰");
            appMenu.Dock = DockStyle.Left;
            appMenu.Width = 40;
            appMenu.Font = UiFonts.Create(11F, FontStyle.Regular);
            appMenu.Click += delegate
            {
                if (notifyIcon.ContextMenu != null)
                    notifyIcon.ContextMenu.Show(appMenu, new Point(0, appMenu.Height));
            };
            identity.Controls.Add(title);
            identity.Controls.Add(appMenu);

            Panel dragArea = new Panel();
            dragArea.Dock = DockStyle.Fill;
            dragArea.Margin = Padding.Empty;
            dragArea.BackColor = titleBar.BackColor;

            FlowLayoutPanel controls = new FlowLayoutPanel();
            controls.Dock = DockStyle.Fill;
            controls.Margin = Padding.Empty;
            controls.Padding = Padding.Empty;
            controls.FlowDirection = FlowDirection.LeftToRight;
            controls.WrapContents = false;
            controls.BackColor = titleBar.BackColor;

            Button minimize = CreateCaptionButton(CaptionButtonIcon.Minimize);
            modernMaximizeButton = CreateCaptionButton(CaptionButtonIcon.Maximize);
            Button close = CreateCaptionButton(CaptionButtonIcon.Close);
            close.FlatAppearance.MouseOverBackColor = Color.FromArgb(196, 43, 28);
            minimize.Click += delegate { WindowState = FormWindowState.Minimized; };
            modernMaximizeButton.Click += delegate { ToggleMaximize(); };
            close.Click += delegate { Close(); };
            controls.Controls.Add(minimize);
            controls.Controls.Add(modernMaximizeButton);
            controls.Controls.Add(close);

            titleBar.MouseDown += titleBar_MouseDown;
            identity.MouseDown += titleBar_MouseDown;
            title.MouseDown += titleBar_MouseDown;
            dragArea.MouseDown += titleBar_MouseDown;
            titleBar.DoubleClick += delegate { ToggleMaximize(); };
            identity.DoubleClick += delegate { ToggleMaximize(); };
            title.DoubleClick += delegate { ToggleMaximize(); };
            dragArea.DoubleClick += delegate { ToggleMaximize(); };

            titleBar.Controls.Add(identity, 0, 0);
            titleBar.Controls.Add(dragArea, 1, 0);
            titleBar.Controls.Add(controls, 2, 0);
            return titleBar;
        }

        private Button CreateWindowButton(string text)
        {
            Button button = new Button();
            button.Text = text;
            button.Size = new Size(46, 40);
            button.Margin = Padding.Empty;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = UiHover;
            button.BackColor = Color.FromArgb(14, 14, 14);
            button.ForeColor = UiText;
            button.Font = UiFonts.Create(10F, FontStyle.Regular);
            button.UseVisualStyleBackColor = false;
            return button;
        }

        private Button CreateCaptionButton(CaptionButtonIcon icon)
        {
            Button button = CreateWindowButton(string.Empty);
            button.Tag = icon;
            button.Paint += captionButton_Paint;
            return button;
        }

        private void captionButton_Paint(object sender, PaintEventArgs e)
        {
            Button button = sender as Button;
            if (button == null || !(button.Tag is CaptionButtonIcon))
                return;

            CaptionButtonIcon icon = (CaptionButtonIcon)button.Tag;
            float centerX = button.ClientRectangle.Width / 2F;
            float centerY = button.ClientRectangle.Height / 2F;
            e.Graphics.SmoothingMode = icon == CaptionButtonIcon.Close
                ? SmoothingMode.AntiAlias : SmoothingMode.None;

            using (Pen pen = new Pen(UiText, 1F))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;

                if (icon == CaptionButtonIcon.Minimize)
                {
                    e.Graphics.DrawLine(pen, centerX - 5F, centerY + 3F, centerX + 5F, centerY + 3F);
                }
                else if (icon == CaptionButtonIcon.Close)
                {
                    e.Graphics.DrawLine(pen, centerX - 4F, centerY - 4F, centerX + 4F, centerY + 4F);
                    e.Graphics.DrawLine(pen, centerX + 4F, centerY - 4F, centerX - 4F, centerY + 4F);
                }
                else if (WindowState == FormWindowState.Maximized)
                {
                    e.Graphics.DrawRectangle(pen, centerX - 3F, centerY - 5F, 8F, 8F);
                    e.Graphics.DrawRectangle(pen, centerX - 5F, centerY - 3F, 8F, 8F);
                }
                else
                {
                    e.Graphics.DrawRectangle(pen, centerX - 5F, centerY - 5F, 10F, 10F);
                }
            }
        }

        private void titleBar_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
                return;
            ReleaseCapture();
            SendWindowMessage(Handle, 0x00A1, new IntPtr(2), IntPtr.Zero);
        }

        private void ToggleMaximize()
        {
            if (WindowState == FormWindowState.Normal)
                MaximizedBounds = Screen.FromHandle(Handle).WorkingArea;
            WindowState = WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized;
            UpdateWindowButton();
            UpdateWindowCorners();
        }

        private void UpdateWindowButton()
        {
            if (modernMaximizeButton != null)
                modernMaximizeButton.Invalidate();
        }

        private void UpdateWindowCorners()
        {
            if (!IsHandleCreated || Width <= 0 || Height <= 0)
                return;

            int cornerPreference = WindowState == FormWindowState.Normal ? 2 : 1;
            try
            {
                DwmSetWindowAttribute(Handle, 33, ref cornerPreference, sizeof(int));
            }
            catch
            {
                // Windows anteriores a 11 no reconocen la preferencia DWM.
            }

            Region previousRegion = Region;
            if (WindowState == FormWindowState.Normal)
            {
                using (GraphicsPath path = CreateRoundedPath(new Rectangle(0, 0, Width, Height), 11))
                    Region = new Region(path);
            }
            else
                Region = null;
            if (previousRegion != null)
                previousRegion.Dispose();
        }

        private Control BuildSidebar()
        {
            Panel sidebar = new Panel();
            sidebar.Dock = DockStyle.Fill;
            sidebar.BackColor = UiSidebar;
            sidebar.Padding = new Padding(14, 18, 14, 16);

            Panel brand = new Panel();
            brand.Dock = DockStyle.Top;
            brand.Height = 118;
            brand.BackColor = UiSidebar;

            UpdateLogoMark mark = new UpdateLogoMark();
            mark.Location = new Point(2, 5);
            mark.Size = new Size(36, 36);

            Label product = CreateLabel("WinSlim Update", 11F, FontStyle.Bold, UiText);
            product.Location = new Point(48, 3);
            product.AutoSize = true;

            Label caption = CreateLabel("ACTUALIZACIONES", 7F, FontStyle.Bold, UiMuted);
            caption.Location = new Point(49, 29);
            caption.AutoSize = true;

            modernEditionLabel = CreateLabel("ACTUALIZACIONES DE LA BASE WINDOWS", 9.5F, FontStyle.Bold, UiText);
            modernEditionLabel.Location = new Point(8, 72);
            modernEditionLabel.AutoSize = false;
            modernEditionLabel.Size = new Size(190, 36);
            modernEditionLabel.TextAlign = ContentAlignment.MiddleLeft;
            modernEditionLabel.Paint += sidebarSection_Paint;

            brand.Controls.Add(mark);
            brand.Controls.Add(product);
            brand.Controls.Add(caption);
            brand.Controls.Add(modernEditionLabel);

            FlowLayoutPanel navigation = new FlowLayoutPanel();
            navigation.Dock = DockStyle.Top;
            navigation.Height = 500;
            navigation.Padding = new Padding(0, 2, 0, 0);
            navigation.Margin = Padding.Empty;
            navigation.BackColor = UiSidebar;
            navigation.FlowDirection = FlowDirection.TopDown;
            navigation.WrapContents = false;
            navigation.AutoScroll = false;

            StyleNavigationButton(btnWinUpd);
            StyleNavigationButton(btnInstalled);
            StyleNavigationButton(btnHidden);
            StyleNavigationButton(btnHistory);
            Label packagesCaption = CreateLabel("APLICACIONES", 9.5F, FontStyle.Bold, UiText);
            packagesCaption.AutoSize = false;
            packagesCaption.Size = new Size(190, 32);
            packagesCaption.Margin = new Padding(8, 12, 8, 4);
            packagesCaption.TextAlign = ContentAlignment.MiddleLeft;
            packagesCaption.Paint += sidebarSection_Paint;
            modernPackageUpdatesButton = new CheckBox();
            modernPackageUpdatesButton.Name = "modernPackageUpdatesButton";
            modernPackageUpdatesButton.Text = "Actualizaciones de\r\npaquetes";
            StyleNavigationButton(modernPackageUpdatesButton);
            modernPackageUpdatesButton.Size = new Size(190, 50);
            modernPackageUpdatesButton.Font = UiFonts.Create(9.6F, FontStyle.Regular);
            Label otaCaption = null;
            if (otaFeatureAvailable)
            {
                otaCaption = CreateLabel("WINSLIM OTAS", 9.5F, FontStyle.Bold, UiText);
                otaCaption.AutoSize = false;
                otaCaption.Size = new Size(190, 32);
                otaCaption.Margin = new Padding(8, 12, 8, 4);
                otaCaption.TextAlign = ContentAlignment.MiddleLeft;
                otaCaption.Paint += sidebarSection_Paint;
                modernOtaUpdatesButton = new CheckBox();
                modernOtaUpdatesButton.Name = "modernOtaUpdatesButton";
                modernOtaUpdatesButton.Text = "Actualizaciones de\r\nWinSlim";
                StyleNavigationButton(modernOtaUpdatesButton);
                modernOtaUpdatesButton.Size = new Size(190, 50);
                modernOtaUpdatesButton.Font = UiFonts.Create(9.6F, FontStyle.Regular);
            }
            modernSettingsButton = new CheckBox();
            modernSettingsButton.Name = "modernSettingsButton";
            modernSettingsButton.Text = "Configuración";
            StyleNavigationButton(modernSettingsButton);
            modernSettingsButton.Click += delegate { ShowSettingsPage(); };
            modernSettingsButton.Visible = false;
            modernSettingsButton.TabStop = false;
            navigation.Controls.Add(btnWinUpd);
            navigation.Controls.Add(btnInstalled);
            navigation.Controls.Add(btnHidden);
            navigation.Controls.Add(btnHistory);
            navigation.Controls.Add(packagesCaption);
            navigation.Controls.Add(modernPackageUpdatesButton);
            if (otaFeatureAvailable)
            {
                navigation.Controls.Add(otaCaption);
                navigation.Controls.Add(modernOtaUpdatesButton);
            }
            navigation.Controls.Add(modernSettingsButton);
            Panel footer = new Panel();
            footer.Dock = DockStyle.Bottom;
            footer.Height = 48;
            footer.BackColor = UiSidebar;
            Label footerTitle = CreateLabel("WinSlim Update", 10.5F, FontStyle.Bold, UiText);
            footerTitle.Location = new Point(4, 7);
            footerTitle.AutoSize = true;
            Label footerVersion = CreateLabel("Versión " + Program.mVersion, 9.2F, FontStyle.Regular, UiMuted);
            footerVersion.Location = new Point(4, 28);
            footerVersion.AutoSize = true;
            footer.Controls.Add(footerTitle);
            footer.Controls.Add(footerVersion);

            sidebar.Controls.Add(footer);
            sidebar.Controls.Add(navigation);
            sidebar.Controls.Add(brand);
            return sidebar;
        }

        private Control BuildMainArea()
        {
            TableLayoutPanel main = new TableLayoutPanel();
            main.Dock = DockStyle.Fill;
            main.Margin = Padding.Empty;
            main.Padding = Padding.Empty;
            main.BackColor = UiBackground;
            main.ColumnCount = 1;
            main.RowCount = 2;
            main.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            main.RowStyles.Add(new RowStyle(SizeType.Absolute, 104F));
            main.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            Panel contentHost = new Panel();
            contentHost.Dock = DockStyle.Fill;
            contentHost.Margin = Padding.Empty;
            contentHost.BackColor = UiBackground;

            modernUpdatePage = BuildUpdatesPage();
            modernSettingsPage = BuildSettingsPage();
            modernPackageUpdatesPage = BuildPackageUpdatesPage();
            if (otaFeatureAvailable)
                modernOtaUpdatesPage = BuildOtaUpdatesPage();
            contentHost.Controls.Add(modernSettingsPage);
            if (modernOtaUpdatesPage != null)
                contentHost.Controls.Add(modernOtaUpdatesPage);
            contentHost.Controls.Add(modernPackageUpdatesPage);
            contentHost.Controls.Add(modernUpdatePage);

            main.Controls.Add(BuildHeader(), 0, 0);
            main.Controls.Add(contentHost, 0, 1);
            return main;
        }

        private Panel BuildUpdatesPage()
        {
            TableLayoutPanel page = new TableLayoutPanel();
            modernUpdatePageLayout = page;
            page.Dock = DockStyle.Fill;
            page.Margin = Padding.Empty;
            page.Padding = Padding.Empty;
            page.BackColor = UiBackground;
            page.ColumnCount = 1;
            page.RowCount = 4;
            page.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            page.RowStyles.Add(new RowStyle(SizeType.Absolute, 62F));
            page.RowStyles.Add(new RowStyle(SizeType.Absolute, 0F));
            page.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            page.RowStyles.Add(new RowStyle(SizeType.Absolute, 76F));
            page.Controls.Add(BuildActionBar(), 0, 0);
            page.Controls.Add(BuildSelectionBar(), 0, 1);
            page.Controls.Add(BuildUpdateSurface(), 0, 2);
            page.Controls.Add(BuildStatusBar(), 0, 3);
            return page;
        }

        private Control BuildHeader()
        {
            Panel header = new Panel();
            header.Dock = DockStyle.Fill;
            header.Margin = Padding.Empty;
            header.Padding = new Padding(28, 18, 28, 8);
            header.BackColor = UiBackground;

            Panel titles = new Panel();
            titles.BackColor = UiBackground;

            modernPageTitle = CreateLabel("Actualizaciones", 22.5F, FontStyle.Bold, UiText);
            modernPageTitle.Location = new Point(0, 1);
            modernPageTitle.AutoSize = true;

            modernPageSubtitle = CreateLabel("Revisa y administra las actualizaciones de tu equipo.", 10F, FontStyle.Regular, UiMuted);
            modernPageSubtitle.Location = new Point(2, 53);
            modernPageSubtitle.AutoSize = false;
            modernPageSubtitle.AutoEllipsis = true;
            modernPageSubtitle.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            modernPageSubtitle.Size = new Size(500, 22);

            titles.Controls.Add(modernPageTitle);
            titles.Controls.Add(modernPageSubtitle);

            titles.Dock = DockStyle.Fill;
            header.Controls.Add(titles);
            return header;
        }

        private Control BuildActionBar()
        {
            RoundedPanel actionSurface = new RoundedPanel();
            actionSurface.Dock = DockStyle.Fill;
            actionSurface.Margin = new Padding(28, 0, 28, 10);
            actionSurface.Padding = new Padding(12, 8, 12, 8);
            actionSurface.BackColor = UiSurface;
            actionSurface.BorderColor = UiBorder;
            actionSurface.CornerRadius = 10;

            flowLayoutPanel1.Dock = DockStyle.Fill;
            flowLayoutPanel1.AutoSize = false;
            flowLayoutPanel1.WrapContents = false;
            flowLayoutPanel1.FlowDirection = FlowDirection.LeftToRight;
            flowLayoutPanel1.Padding = Padding.Empty;
            flowLayoutPanel1.Margin = Padding.Empty;
            flowLayoutPanel1.BackColor = UiSurface;

            StyleActionButton(btnSearch, "Buscar", UiAccent, Color.FromArgb(24, 24, 24), 110);
            btnSearch.Height = 36;
            btnSearch.Margin = new Padding(0, 0, 8, 0);
            StyleSecondaryActionButton(btnInstall, "Instalar", UiAccent);
            btnInstall.Width = 132;
            StyleSecondaryActionButton(btnDownload, "Descargar", UiText);
            btnDownload.Width = 148;
            StyleSecondaryActionButton(btnHide, "Ocultar", UiText);
            btnHide.Width = 126;
            StyleSecondaryActionButton(btnUnInstall, "Desinstalar", UiDanger);
            btnUnInstall.Width = 145;
            StyleSecondaryActionButton(btnGetLink, "", UiText);
            btnGetLink.Width = 48;

            flowLayoutPanel1.Controls.SetChildIndex(btnSearch, 0);
            flowLayoutPanel1.Controls.SetChildIndex(btnInstall, 1);
            flowLayoutPanel1.Controls.SetChildIndex(btnDownload, 2);
            flowLayoutPanel1.Controls.SetChildIndex(btnHide, 3);
            flowLayoutPanel1.Controls.SetChildIndex(btnUnInstall, 4);
            flowLayoutPanel1.Controls.SetChildIndex(btnGetLink, 5);

            actionSurface.Controls.Add(flowLayoutPanel1);
            ConfigureResponsiveActions(actionSurface, flowLayoutPanel1);

            modernActionHint = CreateLabel("Esta sección es sólo de consulta.", 9.5F, FontStyle.Regular, UiMuted);
            modernActionHint.Dock = DockStyle.Fill;
            modernActionHint.TextAlign = ContentAlignment.MiddleLeft;
            modernActionHint.Padding = new Padding(8, 0, 0, 0);
            modernActionHint.Visible = false;
            actionSurface.Controls.Add(modernActionHint);
            return actionSurface;
        }

        private Control BuildSelectionBar()
        {
            RoundedPanel surface = new RoundedPanel();
            modernUpdateToolsSurface = surface;
            surface.Dock = DockStyle.Fill;
            surface.Margin = new Padding(28, 0, 28, 8);
            surface.Padding = new Padding(10, 7, 10, 7);
            surface.BackColor = UiSurface;
            surface.BorderColor = UiBorder;
            surface.CornerRadius = 10;
            surface.Visible = false;

            TableLayoutPanel selection = new TableLayoutPanel();
            modernUpdateToolsLayout = selection;
            modernSelectionGrid = null;
            selection.Dock = DockStyle.Fill;
            selection.Margin = Padding.Empty;
            selection.Padding = Padding.Empty;
            selection.BackColor = UiSurface;
            selection.ColumnCount = 1;
            selection.RowCount = 3;
            selection.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            selection.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            selection.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            selection.RowStyles.Add(new RowStyle(SizeType.Absolute, 0F));

            FlowLayoutPanel primaryTools = CreateUpdateToolsRow();
            modernCategoryFilterButton = CreateUpdateToolButton("\uE71C", 42);
            modernCategoryFilterButton.Font = new Font("Segoe Fluent Icons", 12F, FontStyle.Regular);
            toolTip.SetToolTip(modernCategoryFilterButton, "Filtrar actualizaciones");
            modernCategoryFilterButton.Click += delegate { ShowUpdateCategoryFilterMenu(); };
            Button selectAllButton = CreateUpdateToolButton("Marcar todo", 112);
            selectAllButton.Click += delegate { SelectPendingUpdatesByCategory(null); };
            Button downloadAllButton = CreateUpdateToolButton("Aplicar todas las actualizaciones", 224);
            downloadAllButton.Click += delegate { ApplyAllPendingUpdates(); };
            modernSearchToggleButton = CreateUpdateToolButton("\uE721", 42);
            modernSearchToggleButton.Font = new Font("Segoe Fluent Icons", 12F, FontStyle.Regular);
            toolTip.SetToolTip(modernSearchToggleButton, "Buscar entre las actualizaciones encontradas");
            modernSearchToggleButton.Click += delegate { ToggleModernUpdateSearch(); };
            primaryTools.Controls.Add(modernCategoryFilterButton);
            primaryTools.Controls.Add(selectAllButton);
            primaryTools.Controls.Add(downloadAllButton);
            primaryTools.Controls.Add(modernSearchToggleButton);

            FlowLayoutPanel categoryTools = CreateUpdateToolsRow();
            Button driversButton = CreateUpdateToolButton("Solo controladores", 146);
            driversButton.Click += delegate { SelectPendingUpdatesByCategory("Controladores"); };
            Button componentsButton = CreateUpdateToolButton("Solo componentes y .NET", 180);
            componentsButton.Click += delegate { SelectPendingUpdatesByCategory(".NET y componentes"); };
            Button definitionsButton = CreateUpdateToolButton("Solo definiciones", 140);
            definitionsButton.Click += delegate { SelectPendingUpdatesByCategory("Definiciones de seguridad"); };
            Button windowsSecurityButton = CreateUpdateToolButton("Solo seguridad de Windows", 184);
            windowsSecurityButton.Click += delegate { SelectPendingUpdatesByCategory("Seguridad de Windows"); };
            categoryTools.Controls.Add(driversButton);
            categoryTools.Controls.Add(componentsButton);
            categoryTools.Controls.Add(definitionsButton);
            categoryTools.Controls.Add(windowsSecurityButton);

            txtFilter.Dock = DockStyle.None;
            txtFilter.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            txtFilter.Margin = new Padding(12, 0, 4, 0);
            txtFilter.AutoSize = false;
            txtFilter.Height = 22;
            txtFilter.BorderStyle = BorderStyle.None;
            txtFilter.Font = UiFonts.Create(10F);
            txtFilter.BackColor = UiInput;
            txtFilter.ForeColor = UiText;
            txtFilter.HandleCreated += delegate
            {
                SendTextMessage(txtFilter.Handle, 0x1501, new IntPtr(1), "Buscar actualización encontrada");
            };

            RoundedPanel filterSurface = new RoundedPanel();
            modernFilterSurface = filterSurface;
            filterSurface.Dock = DockStyle.Fill;
            filterSurface.Margin = new Padding(8, 1, 8, 1);
            filterSurface.Padding = new Padding(2);
            filterSurface.BackColor = UiInput;
            filterSurface.BorderColor = UiBorder;
            filterSurface.CornerRadius = 10;

            TableLayoutPanel filterLayout = new TableLayoutPanel();
            filterLayout.Dock = DockStyle.Fill;
            filterLayout.Margin = Padding.Empty;
            filterLayout.Padding = Padding.Empty;
            filterLayout.BackColor = UiInput;
            filterLayout.ColumnCount = 2;
            filterLayout.RowCount = 1;
            filterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            filterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 30F));
            filterLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            Label filterIcon = CreateLabel("\uE721", 11F, FontStyle.Regular, UiMuted);
            filterIcon.Font = new Font("Segoe Fluent Icons", 11F, FontStyle.Regular);
            filterIcon.Dock = DockStyle.Fill;
            filterIcon.TextAlign = ContentAlignment.MiddleCenter;
            filterLayout.Controls.Add(txtFilter, 0, 0);
            filterLayout.Controls.Add(filterIcon, 1, 0);
            filterSurface.Controls.Add(filterLayout);
            filterSurface.Margin = new Padding(2, 2, 2, 1);
            filterSurface.Visible = false;

            btnSearchOff.Visible = false;
            chkAll.Visible = false;
            chkGrupe.Visible = false;

            modernSelectionSummary = CreateLabel(string.Empty, 9F, FontStyle.Regular, UiMuted);
            modernSelectionSummary.Visible = false;

            BuildUpdateCategoryFilterMenu();
            selection.Controls.Add(primaryTools, 0, 0);
            selection.Controls.Add(categoryTools, 0, 1);
            selection.Controls.Add(filterSurface, 0, 2);
            surface.Controls.Add(selection);
            return surface;
        }

        private FlowLayoutPanel CreateUpdateToolsRow()
        {
            FlowLayoutPanel row = new FlowLayoutPanel();
            row.Dock = DockStyle.Fill;
            row.Margin = Padding.Empty;
            row.Padding = Padding.Empty;
            row.WrapContents = false;
            row.FlowDirection = FlowDirection.LeftToRight;
            row.BackColor = UiSurface;
            return row;
        }

        private static void ConfigureResponsiveActions(Control surface, FlowLayoutPanel actions)
        {
            actions.WrapContents = true;
            bool updating = false;
            Action update = delegate
            {
                TableLayoutPanel page = surface.Parent as TableLayoutPanel;
                if (updating || page == null || !surface.Visible || actions.ClientSize.Width <= 0)
                    return;
                int usedWidth = 0;
                int rowsHeight = actions.Padding.Vertical;
                int rowHeight = 0;
                int availableWidth = Math.Max(1, page.ClientSize.Width - page.Padding.Horizontal -
                    surface.Margin.Horizontal - surface.Padding.Horizontal - actions.Padding.Horizontal);
                foreach (Control control in actions.Controls)
                    if (control.Visible)
                    {
                        int width = control.Width + control.Margin.Horizontal;
                        if (usedWidth > 0 && usedWidth + width > availableWidth)
                        {
                            rowsHeight += rowHeight;
                            usedWidth = 0;
                            rowHeight = 0;
                        }
                        usedWidth += width;
                        rowHeight = Math.Max(rowHeight, control.Height + control.Margin.Vertical);
                    }
                if (rowHeight == 0)
                    foreach (Control control in actions.Controls)
                        rowHeight = Math.Max(rowHeight, control.Height + control.Margin.Vertical);
                int bottom = rowsHeight + rowHeight;
                int row = page.GetRow(surface);
                if (row < 0 || row >= page.RowStyles.Count || bottom == 0)
                    return;
                int height = bottom + surface.Padding.Vertical + surface.Margin.Vertical;
                if (Math.Abs(page.RowStyles[row].Height - height) < 1)
                    return;
                updating = true;
                try { page.RowStyles[row].Height = height; }
                finally { updating = false; }
            };
            bool scheduled = false;
            Action schedule = delegate
            {
                if (scheduled || actions.IsDisposed || !actions.IsHandleCreated)
                    return;
                scheduled = true;
                actions.BeginInvoke(new Action(() =>
                {
                    scheduled = false;
                    if (!actions.IsDisposed && !surface.IsDisposed)
                        update();
                }));
            };
            actions.Layout += delegate { schedule(); };
            actions.SizeChanged += delegate { schedule(); };
            actions.HandleCreated += delegate { schedule(); };
            surface.SizeChanged += delegate { schedule(); };
            surface.ParentChanged += delegate { schedule(); };
            surface.VisibleChanged += delegate { schedule(); };
        }

        private static int ResizeHitTest(Size size, Point point, int grip)
        {
            if (point.X < 0 || point.Y < 0 || point.X >= size.Width || point.Y >= size.Height)
                return 0;
            bool left = point.X < grip, right = point.X >= size.Width - grip;
            bool top = point.Y < grip, bottom = point.Y >= size.Height - grip;
            if (left && top) return 13;
            if (right && top) return 14;
            if (left && bottom) return 16;
            if (right && bottom) return 17;
            if (left) return 10;
            if (right) return 11;
            if (top) return 12;
            if (bottom) return 15;
            return 0;
        }

        private sealed class WindowResizeFilter : IMessageFilter
        {
            private readonly WuMgr window;
            private readonly int grip;

            public WindowResizeFilter(WuMgr window)
            {
                this.window = window;
                using (Graphics graphics = window.CreateGraphics())
                    grip = Math.Max(7, (int)Math.Round(7 * graphics.DpiX / 96F));
                window.modernResizeGrip = grip;
            }

            public bool PreFilterMessage(ref Message message)
            {
                if ((message.Msg != 0x0200 && message.Msg != 0x0201) || window.IsDisposed ||
                    window.WindowState != FormWindowState.Normal || window.FormBorderStyle != FormBorderStyle.None)
                    return false;
                Control target = Control.FromChildHandle(message.HWnd);
                if (target == null || target.FindForm() != window)
                    return false;
                int hit = ResizeHitTest(window.ClientSize, window.PointToClient(Cursor.Position), grip);
                if (hit == 0)
                    return false;
                if (message.Msg == 0x0200)
                {
                    Cursor.Current = hit == 13 || hit == 17 ? Cursors.SizeNWSE :
                        hit == 14 || hit == 16 ? Cursors.SizeNESW :
                        hit == 10 || hit == 11 ? Cursors.SizeWE : Cursors.SizeNS;
                    return true;
                }
                ReleaseCapture();
                Point screen = Cursor.Position;
                IntPtr position = new IntPtr(unchecked((screen.Y << 16) | (screen.X & 0xFFFF)));
                SendWindowMessage(window.Handle, 0x00A1, new IntPtr(hit), position);
                return true;
            }
        }

        private Button CreateUpdateToolButton(string text, int width)
        {
            Button button = new Button();
            StyleSecondaryActionButton(button, text, UiText);
            button.Width = width;
            button.Height = 32;
            button.Margin = new Padding(0, 0, 7, 4);
            button.Font = UiFonts.Create(8.6F, FontStyle.Bold);
            return button;
        }

        private void BuildUpdateCategoryFilterMenu()
        {
            modernCategoryFilterMenu = new ToolStripDropDown();
            modernCategoryFilterMenu.AutoSize = false;
            modernCategoryFilterMenu.Padding = Padding.Empty;
            modernCategoryFilterMenu.Margin = Padding.Empty;
            modernCategoryFilterMenu.BackColor = Color.Transparent;
            modernCategoryFilterMenu.DropShadowEnabled = true;

            RoundedPanel menuSurface = new RoundedPanel();
            menuSurface.Size = new Size(252, ModernCategoryFilterMenuHeight);
            menuSurface.Padding = new Padding(8);
            menuSurface.BackColor = UiSurface;
            menuSurface.BorderColor = UiBorder;
            menuSurface.CornerRadius = 12;

            FlowLayoutPanel menuItems = new FlowLayoutPanel();
            menuItems.Dock = DockStyle.Fill;
            menuItems.Margin = Padding.Empty;
            menuItems.Padding = Padding.Empty;
            menuItems.FlowDirection = FlowDirection.TopDown;
            menuItems.WrapContents = false;
            menuItems.BackColor = UiSurface;
            AddUpdateCategoryFilterItem(menuItems, "Todas las actualizaciones", string.Empty);
            AddUpdateCategoryFilterItem(menuItems, "Solo controladores", "Controladores");
            AddUpdateCategoryFilterItem(menuItems, "Actualizaciones de seguridad", "Actualizaciones de seguridad");
            AddUpdateCategoryFilterItem(menuItems, "Componentes y .NET", ".NET y componentes");
            AddUpdateCategoryFilterItem(menuItems, "Definiciones de seguridad", "Definiciones de seguridad");
            AddUpdateCategoryFilterItem(menuItems, "Seguridad de Windows", "Seguridad de Windows");
            menuSurface.Controls.Add(menuItems);

            ToolStripControlHost host = new ToolStripControlHost(menuSurface);
            host.AutoSize = false;
            host.Size = menuSurface.Size;
            host.Margin = Padding.Empty;
            host.Padding = Padding.Empty;
            modernCategoryFilterMenu.Items.Add(host);
            modernCategoryFilterMenu.Closed += delegate
            {
                modernCategoryFilterClosedAt = DateTime.UtcNow;
            };
        }

        private void AddUpdateCategoryFilterItem(Control parent, string text, string category)
        {
            Button item = CreateUpdateToolButton(text, 232);
            item.Height = 32;
            item.Margin = new Padding(0, 0, 0, 4);
            item.TextAlign = ContentAlignment.MiddleLeft;
            item.Padding = new Padding(12, 0, 8, 0);
            item.Click += updateCategoryFilterItem_Click;
            modernCategoryFilterButtons[item] = category;
            parent.Controls.Add(item);
        }

        private void updateCategoryFilterItem_Click(object sender, EventArgs e)
        {
            Button item = sender as Button;
            string category;
            if (item == null || !modernCategoryFilterButtons.TryGetValue(item, out category))
                return;
            modernCategoryFilter = category;
            modernCategoryFilterMenu.Close();
            LoadList(agent.mPendingUpdates);
        }

        private void ShowUpdateCategoryFilterMenu()
        {
            if (modernCategoryFilterMenu == null || modernCategoryFilterButton == null)
                return;

            if (modernCategoryFilterMenu.Visible)
            {
                modernCategoryFilterMenu.Close();
                return;
            }

            if ((DateTime.UtcNow - modernCategoryFilterClosedAt).TotalMilliseconds < 180)
                return;

            foreach (KeyValuePair<Button, string> entry in modernCategoryFilterButtons)
                entry.Key.Text = string.Equals(entry.Value, modernCategoryFilter, StringComparison.OrdinalIgnoreCase)
                    ? "✓  " + GetUpdateCategoryFilterLabel(entry.Value)
                    : GetUpdateCategoryFilterLabel(entry.Value);

            modernCategoryFilterMenu.Size = new Size(252, ModernCategoryFilterMenuHeight);
            modernCategoryFilterMenu.Show(modernCategoryFilterButton, new Point(0, modernCategoryFilterButton.Height));
            SetCategoryFilterMenuRegion();
        }

        private static string GetUpdateCategoryFilterLabel(string category)
        {
            if (string.IsNullOrEmpty(category)) return "Todas las actualizaciones";
            if (category == "Controladores") return "Solo controladores";
            if (category == ".NET y componentes") return "Componentes y .NET";
            return category;
        }

        private void SetCategoryFilterMenuRegion()
        {
            Region previous = modernCategoryFilterMenu.Region;
            using (GraphicsPath path = CreateRoundedPath(
                new Rectangle(0, 0, modernCategoryFilterMenu.Width, modernCategoryFilterMenu.Height), 12))
                modernCategoryFilterMenu.Region = new Region(path);
            if (previous != null)
                previous.Dispose();
        }

        private void ToggleModernUpdateSearch()
        {
            modernSearchToolsVisible = !modernSearchToolsVisible;
            if (modernFilterSurface != null)
                modernFilterSurface.Visible = modernSearchToolsVisible;
            if (modernUpdateToolsLayout != null)
                modernUpdateToolsLayout.RowStyles[2].Height = modernSearchToolsVisible ? 34F : 0F;
            if (modernUpdatePageLayout != null)
                modernUpdatePageLayout.RowStyles[1].Height = modernSearchToolsVisible ? 136F : 102F;
            toolTip.SetToolTip(modernSearchToggleButton, modernSearchToolsVisible
                ? "Ocultar búsqueda"
                : "Buscar entre las actualizaciones encontradas");
            if (modernSearchToolsVisible)
            {
                txtFilter.Focus();
                txtFilter.SelectAll();
            }
            else
            {
                txtFilter.Text = string.Empty;
                mSearchFilter = null;
                bUpdateList = false;
                LoadList(agent.mPendingUpdates);
            }
        }

        private void SelectPendingUpdatesByCategory(string category)
        {
            ResetModernPendingFilters();
            foreach (ListViewItem item in updateItems)
            {
                MsUpdate update = item.Tag as MsUpdate;
                item.Checked = update != null && (category == null || UpdateMatchesModernCategory(update, category));
            }
            SyncModernUpdateList();
            UpdateState();
        }

        private void ApplyAllPendingUpdates()
        {
            SelectPendingUpdatesByCategory(null);
            if (GetCheckedItemCount() > 0)
                btnInstall.PerformClick();
        }

        private void ResetModernPendingFilters()
        {
            modernCategoryFilter = string.Empty;
            txtFilter.Text = string.Empty;
            mSearchFilter = null;
            bUpdateList = false;
            LoadList(agent.mPendingUpdates);
        }

        private static bool UpdateMatchesModernCategory(MsUpdate update, string category)
        {
            string displayCategory = GetDisplayCategory(update);
            if (string.Equals(displayCategory, category, StringComparison.CurrentCultureIgnoreCase))
                return true;
            if (string.Equals(category, ".NET y componentes", StringComparison.OrdinalIgnoreCase))
            {
                string combined = (update.Title ?? string.Empty) + " " + (update.Category ?? string.Empty);
                return combined.IndexOf(".NET", StringComparison.OrdinalIgnoreCase) >= 0
                    || combined.IndexOf("componente", StringComparison.CurrentCultureIgnoreCase) >= 0
                    || combined.IndexOf("component", StringComparison.OrdinalIgnoreCase) >= 0;
            }
            return false;
        }

        private void UpdateModernUpdateToolsVisibility()
        {
            if (modernUpdateToolsSurface == null || modernUpdatePageLayout == null)
                return;
            // Con un filtro activo se mantiene la barra: es la forma de quitarlo.
            bool visible = CurrentList == UpdateLists.PendingUpdates && agent != null && agent.mPendingUpdates.Count > 0 &&
                (agent.AvailableCount > 0 || !string.IsNullOrEmpty(modernCategoryFilter) || mSearchFilter != null);
            modernUpdateToolsSurface.Visible = visible;
            modernUpdatePageLayout.RowStyles[1].Height = visible
                ? (modernSearchToolsVisible ? 136F : 102F)
                : 0F;
        }

        private Control BuildUpdateSurface()
        {
            tableLayoutPanel7.Controls.Clear();
            tableLayoutPanel3.Controls.Clear();
            // El listado clásico ya no se crea ni participa en el árbol visual.

            panelList.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            panelList.Dock = DockStyle.Fill;
            panelList.Margin = Padding.Empty;
            panelList.Padding = Padding.Empty;
            panelList.BackColor = UiSurface;
            panelList.RowStyles[0] = new RowStyle(SizeType.Absolute, 0F);
            panelList.RowStyles[1] = new RowStyle(SizeType.Percent, 100F);
            panelList.RowStyles[2] = new RowStyle(SizeType.Absolute, 0F);
            panelList.RowStyles[3] = new RowStyle(SizeType.Absolute, 0F);

            logBox.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            logBox.Dock = DockStyle.Fill;
            logBox.Margin = new Padding(0, 8, 0, 0);
            logBox.BorderStyle = BorderStyle.None;
            logBox.BackColor = Color.FromArgb(18, 18, 18);
            logBox.ForeColor = Color.FromArgb(205, 205, 205);
            logBox.Font = UiFonts.Create(8.8F);

            modernUpdateList = new ModernUpdateList();
            modernUpdateList.Name = "modernUpdateList";
            modernUpdateList.AccessibleName = "Lista de actualizaciones";
            modernUpdateList.AccessibleRole = AccessibleRole.List;
            modernUpdateList.Dock = DockStyle.Fill;
            modernUpdateList.Margin = Padding.Empty;
            modernUpdateList.ItemCheckedChanged += modernUpdateList_ItemCheckedChanged;
            modernUpdateList.SelectedItemChanged += modernUpdateList_SelectedItemChanged;
            modernUpdateList.ColumnClicked += modernUpdateList_ColumnClicked;
            modernUpdateList.MouseMove += modernUpdateList_ToolTipMouseMove;
            modernUpdateList.MouseLeave += modernUpdateList_ToolTipMouseLeave;
            panelList.Controls.Add(modernUpdateList, 0, 1);
            SyncModernUpdateList();

            RoundedPanel card = new RoundedPanel();
            card.Dock = DockStyle.Fill;
            card.Margin = new Padding(28, 0, 28, 0);
            card.Padding = new Padding(1);
            card.BackColor = UiSurface;
            card.BorderColor = UiBorder;
            card.CornerRadius = 12;

            card.Controls.Add(panelList);
            return card;
        }

        private Control BuildStatusBar()
        {
            RoundedPanel surface = new RoundedPanel();
            surface.Dock = DockStyle.Fill;
            surface.Margin = new Padding(28, 8, 28, 12);
            surface.Padding = new Padding(10, 5, 10, 5);
            surface.BackColor = UiSurface;
            surface.BorderColor = UiBorder;
            surface.CornerRadius = 10;

            TableLayoutPanel status = new TableLayoutPanel();
            status.Dock = DockStyle.Fill;
            status.Margin = Padding.Empty;
            status.Padding = Padding.Empty;
            status.BackColor = UiSurface;
            status.ColumnCount = 6;
            status.RowCount = 1;
            status.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220F));
            status.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            status.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 112F));
            status.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 132F));
            status.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            status.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 132F));
            status.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            lblStatus.Dock = DockStyle.Fill;
            lblStatus.Margin = new Padding(0, 0, 8, 0);
            lblStatus.TextAlign = ContentAlignment.MiddleLeft;
            lblStatus.ForeColor = UiText;
            lblStatus.Font = UiFonts.Create(10F);
            lblStatus.AutoEllipsis = true;
            lblStatus.Visible = true;
            if (string.IsNullOrWhiteSpace(lblStatus.Text))
                lblStatus.Text = "Listo";

            modernProgress = new ModernProgressBar();
            modernProgress.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            modernProgress.Height = 14;
            modernProgress.Margin = new Padding(0, 0, 12, 0);
            modernProgress.Visible = false;

            StyleSecondaryActionButton(btnCancel, "Cancelar", UiDanger);
            btnCancel.Dock = DockStyle.None;
            btnCancel.Anchor = AnchorStyles.None;
            btnCancel.Size = new Size(96, 32);
            btnCancel.MinimumSize = new Size(96, 32);
            btnCancel.MaximumSize = new Size(96, 32);
            btnCancel.Margin = new Padding(2, 0, 8, 0);
            btnCancel.Image = null;
            btnCancel.Padding = Padding.Empty;
            btnCancel.TextImageRelation = TextImageRelation.Overlay;

            // Columna AutoSize: no ocupa sitio mientras el botón está oculto.
            modernRebootButton = new Button();
            StyleSecondaryActionButton(modernRebootButton, "Reiniciar", UiAccent);
            modernRebootButton.Anchor = AnchorStyles.None;
            modernRebootButton.Size = new Size(96, 32);
            modernRebootButton.Margin = new Padding(2, 0, 8, 0);
            modernRebootButton.Visible = false;
            modernRebootButton.Click += delegate
            {
                OfferReboot("Windows necesita reiniciarse para terminar de instalar las actualizaciones.", MessageBoxIcon.Question);
            };

            modernLogButton = new Button();
            StyleSecondaryActionButton(modernLogButton, "Ver actividad", UiText);
            ActionButtonVisualStyle logButtonStyle;
            if (actionButtonStyles.TryGetValue(modernLogButton, out logButtonStyle))
            {
                logButtonStyle.Background = UiSurface;
                logButtonStyle.Outline = true;
            }
            modernLogButton.Dock = DockStyle.None;
            modernLogButton.Anchor = AnchorStyles.None;
            modernLogButton.Size = new Size(124, 32);
            modernLogButton.MinimumSize = new Size(124, 32);
            modernLogButton.MaximumSize = new Size(124, 32);
            modernLogButton.Margin = new Padding(2, 0, 0, 0);
            modernLogButton.Font = UiFonts.Create(8.8F, FontStyle.Bold);
            modernLogButton.Click += modernLogButton_Click;

            lblSupport.Dock = DockStyle.Fill;
            lblSupport.Margin = new Padding(8, 0, 6, 0);
            lblSupport.TextAlign = ContentAlignment.MiddleCenter;
            lblSupport.LinkColor = UiAccent;
            lblSupport.ActiveLinkColor = UiAccentHover;

            status.Controls.Add(lblStatus, 0, 0);
            status.Controls.Add(modernProgress, 1, 0);
            status.Controls.Add(btnCancel, 2, 0);
            status.Controls.Add(modernRebootButton, 4, 0);
            status.Controls.Add(lblSupport, 3, 0);
            status.Controls.Add(modernLogButton, 5, 0);
            surface.Controls.Add(status);
            return surface;
        }

        private void SyncModernProgress(bool busy)
        {
            if (modernProgress == null)
                return;
            modernProgress.Visible = busy;
            // En reposo el texto usa también las celdas del progreso, de Cancelar y del enlace de soporte si no se ve.
            TableLayoutPanel status = (TableLayoutPanel)lblStatus.Parent;
            status.SetColumnSpan(lblStatus, busy ? 1 : 3);
            status.ColumnStyles[3].SizeType = busy ? SizeType.Absolute : SizeType.AutoSize;
            modernRebootButton.Visible = rebootPending && !busy;
            modernProgress.ProgressValue = progTotal.Value;
            modernProgress.IsMarquee = progTotal.Style == ProgressBarStyle.Marquee;
        }

        private void ConfigureSettingsTabs()
        {
            tabOptions.Text = "General";
            tabAU.Text = "Control";
            tabOptions.BackColor = UiSurface;
            tabAU.BackColor = UiSurface;
            tabOptions.AutoScroll = true;
            tabAU.AutoScroll = true;
            tabOptions.ForeColor = UiText;
            tabAU.ForeColor = UiText;

            StyleSettingsControl(dlSource, 14, 14, 222);
            StyleSettingsControl(chkOffline, 16, 50, 220);
            StyleSettingsControl(chkDownload, 16, 78, 220);
            StyleSettingsControl(chkManual, 16, 106, 220);
            StyleSettingsControl(chkOld, 16, 134, 220);
            StyleSettingsControl(chkMsUpd, 16, 162, 220);

            gbStartup.Location = new Point(12, 196);
            gbStartup.Size = new Size(228, 126);
            gbStartup.ForeColor = UiText;
            gbStartup.Font = UiFonts.Create(8.5F, FontStyle.Bold);
            StyleSettingsControl(chkAutoRun, 10, 24, 208);
            StyleSettingsControl(dlAutoCheck, 10, 51, 208);
            StyleSettingsControl(chkNoUAC, 10, 83, 208);

            StyleSettingsControl(chkBlockMS, 14, 12, 224);
            StyleSettingsControl(radDisable, 14, 42, 224);
            StyleSettingsControl(chkDisableAU, 34, 69, 204);
            StyleSettingsControl(radNotify, 14, 99, 224);
            StyleSettingsControl(radDownload, 14, 127, 224);
            StyleSettingsControl(radSchedule, 14, 155, 224);
            StyleSettingsControl(dlShDay, 34, 183, 118);
            StyleSettingsControl(dlShTime, 158, 183, 72);
            StyleSettingsControl(radDefault, 14, 217, 224);
            label1.Location = new Point(14, 249);
            label1.Size = new Size(216, 1);
            label1.BackColor = UiBorder;
            StyleSettingsControl(chkHideWU, 14, 263, 224);
            StyleSettingsControl(chkStore, 14, 291, 224);
            StyleSettingsControl(chkDrivers, 14, 319, 224);

            chkOffline.Text = "Usar catálogo sin conexión";
            chkDownload.Text = "Actualizar catálogo offline";
            chkManual.Text = "Usar modo manual";
            chkOld.Text = "Incluir reemplazadas";
            chkMsUpd.Text = "Incluir Microsoft Update";
            gbStartup.Text = "Inicio y comprobaciones";
            chkAutoRun.Text = "Ejecutar en segundo plano";
            chkNoUAC.Text = "Ejecutar como administrador";

            chkBlockMS.Text = "Bloquear servidores de Microsoft";
            radDisable.Text = "Desactivar actualización automática";
            chkDisableAU.Text = "Desactivar servicios auxiliares";
            radNotify.Text = "Sólo avisar";
            radDownload.Text = "Descargar, sin instalar";
            radSchedule.Text = "Instalación programada";
            radDefault.Text = "Comportamiento automático de Windows";
            chkHideWU.Text = "Ocultar la página de Windows Update";
            chkStore.Text = "Desactivar actualizaciones de Store";
            chkDrivers.Text = "Incluir controladores";

            if (dlShDay.Items.Count >= 8)
            {
                dlShDay.Items.Clear();
                dlShDay.Items.AddRange(new object[] { "Cada día", "Domingo", "Lunes", "Martes", "Miércoles", "Jueves", "Viernes", "Sábado" });
            }
        }

        private Panel BuildSettingsPage()
        {
            ConfigureSettingsTabs();

            tabs.TabPages.Remove(tabOptions);
            tabs.TabPages.Remove(tabAU);

            Panel page = new Panel();
            page.Dock = DockStyle.Fill;
            page.Margin = Padding.Empty;
            page.BackColor = UiBackground;
            page.Enabled = tabs.Enabled;

            TableLayoutPanel cards = new TableLayoutPanel();
            cards.Dock = DockStyle.Fill;
            cards.Margin = Padding.Empty;
            cards.Padding = new Padding(28, 0, 28, 24);
            cards.BackColor = UiBackground;
            cards.ColumnCount = 2;
            cards.RowCount = 1;
            cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            cards.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            RoundedPanel generalCard = BuildSettingsCard("General", "Origen, búsqueda y comportamiento de inicio", tabOptions, false);
            RoundedPanel controlCard = BuildSettingsCard("Control de Windows Update", "Automatización, servicios y directivas", tabAU, true);
            generalCard.Margin = new Padding(0, 0, 9, 0);
            controlCard.Margin = new Padding(9, 0, 0, 0);
            cards.Controls.Add(generalCard, 0, 0);
            cards.Controls.Add(controlCard, 1, 0);
            page.Controls.Add(cards);
            return page;
        }

        private RoundedPanel BuildSettingsCard(string title, string subtitle, TabPage source, bool controlSettings)
        {
            RoundedPanel card = new RoundedPanel();
            card.Dock = DockStyle.Fill;
            card.BackColor = UiSurface;
            card.BorderColor = UiBorder;
            card.CornerRadius = 12;
            card.Padding = new Padding(18, 70, 18, 16);

            Label heading = CreateLabel(title, 13.5F, FontStyle.Bold, UiText);
            heading.Location = new Point(20, 16);
            heading.AutoSize = true;
            Label caption = CreateLabel(subtitle, 8.6F, FontStyle.Regular, UiMuted);
            caption.Location = new Point(21, 43);
            caption.AutoSize = true;

            Panel content = new Panel();
            content.Dock = DockStyle.Fill;
            content.Margin = Padding.Empty;
            content.Padding = Padding.Empty;
            content.BackColor = UiSurface;
            content.AutoScroll = true;
            while (source.Controls.Count > 0)
                content.Controls.Add(source.Controls[0]);

            card.Controls.Add(content);
            card.Controls.Add(heading);
            card.Controls.Add(caption);
            heading.BringToFront();
            caption.BringToFront();

            if (controlSettings)
            {
                modernControlPage = content;
                content.Resize += delegate { LayoutControlSettings(); };
                LayoutControlSettings();
            }
            else
            {
                modernOptionsPage = content;
                content.Resize += delegate { LayoutGeneralSettings(); };
                LayoutGeneralSettings();
            }
            return card;
        }

        private void LayoutGeneralSettings()
        {
            int contentWidth = modernOptionsPage != null && modernOptionsPage.ClientSize.Width > 80
                ? modernOptionsPage.ClientSize.Width
                : 332;
            int rootWidth = Math.Max(190, contentWidth - 16);

            PositionSetting(dlSource, 4, 2, rootWidth);
            PositionSetting(chkOffline, 4, 42, rootWidth);
            PositionSetting(chkDownload, 4, 72, rootWidth);
            PositionSetting(chkManual, 4, 102, rootWidth);
            PositionSetting(chkOld, 4, 132, rootWidth);
            PositionSetting(chkMsUpd, 4, 162, rootWidth);
            gbStartup.Location = new Point(4, 204);
            gbStartup.Size = new Size(rootWidth, 132);
            gbStartup.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            gbStartup.BackColor = UiSurface;
            int startupWidth = Math.Max(160, gbStartup.ClientSize.Width - 20);
            PositionSetting(chkAutoRun, 10, 24, startupWidth);
            PositionSetting(dlAutoCheck, 10, 52, startupWidth);
            PositionSetting(chkNoUAC, 10, 84, startupWidth);
            chkNoUAC.AutoEllipsis = false;
        }

        private void LayoutControlSettings()
        {
            int contentWidth = modernControlPage != null && modernControlPage.ClientSize.Width > 80
                ? modernControlPage.ClientSize.Width
                : 342;
            int rootWidth = Math.Max(200, contentWidth - 16);

            PositionSetting(chkBlockMS, 4, 2, rootWidth);
            PositionSetting(radDisable, 4, 42, rootWidth);
            PositionSetting(chkDisableAU, 24, 72, Math.Max(160, rootWidth - 20));
            PositionSetting(radNotify, 4, 110, rootWidth);
            PositionSetting(radDownload, 4, 142, rootWidth);
            PositionSetting(radSchedule, 4, 174, rootWidth);

            int timeWidth = 88;
            int scheduleRight = 4 + rootWidth;
            int timeLeft = Math.Max(122, scheduleRight - timeWidth);
            int dayWidth = Math.Max(88, timeLeft - 24 - 8);
            PositionSetting(dlShDay, 24, 206, dayWidth);
            PositionSetting(dlShTime, timeLeft, 206, timeWidth);
            PositionSetting(radDefault, 4, 246, rootWidth);
            label1.Location = new Point(4, 286);
            label1.Size = new Size(rootWidth, 1);
            label1.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            PositionSetting(chkHideWU, 4, 300, rootWidth);
            PositionSetting(chkStore, 4, 334, rootWidth);
            PositionSetting(chkDrivers, 4, 368, rootWidth);
        }

        private void PositionSetting(Control control, int x, int y, int width)
        {
            control.Location = new Point(x, y);
            control.Width = width;
            control.Anchor = AnchorStyles.Top | AnchorStyles.Left;
        }

        private Panel CreateSettingsPage(TabPage source)
        {
            Panel page = new Panel();
            page.Dock = DockStyle.Fill;
            page.Margin = Padding.Empty;
            page.Padding = Padding.Empty;
            page.BackColor = Color.FromArgb(13, 20, 32);
            page.AutoScroll = true;

            while (source.Controls.Count > 0)
                page.Controls.Add(source.Controls[0]);

            return page;
        }

        private Button CreateSettingsSelector(string text)
        {
            Button button = new Button();
            button.Text = text;
            button.Dock = DockStyle.Fill;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.Font = UiFonts.Create(9F, FontStyle.Bold);
            button.Cursor = Cursors.Hand;
            button.UseVisualStyleBackColor = false;
            return button;
        }

        private void SelectSettingsPage(Button selected, Button other, Control visiblePage, Control hiddenPage)
        {
            selected.BackColor = UiAccent;
            selected.ForeColor = Color.White;
            selected.FlatAppearance.MouseOverBackColor = UiAccentHover;
            other.BackColor = UiSidebar;
            other.ForeColor = UiMuted;
            other.FlatAppearance.MouseOverBackColor = UiSidebarHover;
            visiblePage.Visible = true;
            visiblePage.BringToFront();
            hiddenPage.Visible = false;
        }

        private void StyleNavigationButton(CheckBox button)
        {
            button.Appearance = Appearance.Button;
            button.AutoSize = false;
            button.Dock = DockStyle.None;
            button.Size = new Size(190, 42);
            button.Margin = new Padding(8, 0, 8, 6);
            button.Padding = new Padding(18, 0, 8, 0);
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.CheckedBackColor = UiSidebarHover;
            button.FlatAppearance.MouseOverBackColor = UiSidebarHover;
            button.BackColor = UiSidebar;
            button.ForeColor = UiText;
            button.Font = UiFonts.Create(10F, FontStyle.Regular);
            button.TextAlign = ContentAlignment.MiddleLeft;
            button.Cursor = Cursors.Hand;
            button.UseVisualStyleBackColor = false;
            button.Paint += navigationButton_Paint;
            button.Click += modernNavigationButton_Click;
            ApplyRoundedRegion(button, 9);
        }

        private void navigationButton_Paint(object sender, PaintEventArgs e)
        {
            CheckBox button = sender as CheckBox;
            if (button == null)
                return;
            bool hovered = button.Enabled && button.ClientRectangle.Contains(button.PointToClient(Cursor.Position));
            bool windowsItem = button == btnWinUpd || button == btnInstalled || button == btnHidden || button == btnHistory;
            bool selected = button.Checked && (!windowsItem || (!modernSettingsVisible && !packageUpdatesVisible && !otaUpdatesVisible));
            e.Graphics.Clear(UiSidebar);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle bounds = new Rectangle(1, 1, button.Width - 3, button.Height - 3);
            using (GraphicsPath path = CreateRoundedPath(bounds, 8))
            using (SolidBrush fill = new SolidBrush(selected ? UiSidebarHover : hovered ? UiSurface : UiSidebar))
            {
                e.Graphics.FillPath(fill, path);
                if (selected)
                    using (Pen outline = new Pen(UiBorder))
                        e.Graphics.DrawPath(outline, path);
            }
            if (selected)
                using (GraphicsPath indicator = CreateRoundedPath(new Rectangle(4, button.Height / 2 - 9, 2, 18), 1))
                using (SolidBrush brush = new SolidBrush(UiAccent))
                    e.Graphics.FillPath(brush, indicator);
            Color foreground = button.Enabled ? (selected ? UiText : UiAccent) : UiMuted;
            DrawSidebarIcon(e.Graphics, button, new Rectangle(13, button.Height / 2 - 9, 18, 18),
                button.Enabled ? (selected || hovered ? UiText : UiAccent) : UiMuted);
            string label = button.Text ?? string.Empty;
            int badgeWidth = 0;
            int countStart = windowsItem ? label.LastIndexOf(" (", StringComparison.Ordinal) : -1;
            if (countStart >= 0 && label.EndsWith(")", StringComparison.Ordinal))
            {
                string count = label.Substring(countStart + 2, label.Length - countStart - 3);
                badgeWidth = Math.Max(24, TextRenderer.MeasureText(e.Graphics, count, button.Font, Size.Empty,
                    TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width + 12);
                Rectangle badge = new Rectangle(button.Width - badgeWidth - 10, button.Height / 2 - 9, badgeWidth, 18);
                bool emptyCount = count == "0";
                using (GraphicsPath badgePath = CreateRoundedPath(badge, 5))
                using (SolidBrush fill = new SolidBrush(selected ? UiBorder : emptyCount ? UiSurface : UiInput))
                    e.Graphics.FillPath(fill, badgePath);
                TextRenderer.DrawText(e.Graphics, count, button.Font, badge, selected || !emptyCount ? UiAccent : UiMuted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
                label = label.Substring(0, countStart);
            }
            TextRenderer.DrawText(e.Graphics, label, button.Font,
                new Rectangle(40, 0, Math.Max(0, button.Width - 50 - (badgeWidth > 0 ? badgeWidth + 6 : 0)), button.Height), foreground,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis);
            if (button.Focused && ShowFocusCues)
                ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(bounds, -3, -3), UiMuted, UiSidebarHover);
            e.Graphics.SmoothingMode = SmoothingMode.Default;
        }

        private void sidebarSection_Paint(object sender, PaintEventArgs e)
        {
            Label label = (Label)sender;
            // The two-line Windows heading already uses the full label height.
            if (label == modernEditionLabel)
                return;
            e.Graphics.Clear(UiSidebar);
            TextRenderer.DrawText(e.Graphics, label.Text, label.Font,
                new Rectangle(0, 0, label.Width, label.Height), label.ForeColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }

        private void DrawSidebarIcon(Graphics graphics, CheckBox button, Rectangle bounds, Color color)
        {
            GraphicsState state = graphics.Save();
            graphics.TranslateTransform(bounds.Left, bounds.Top);
            graphics.ScaleTransform(bounds.Width / 16F, bounds.Height / 16F);
            using (Pen pen = new Pen(color, 1.5F))
            {
                pen.StartCap = pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                if (button == btnWinUpd)
                {
                    graphics.DrawLine(pen, 8, 2, 8, 10);
                    graphics.DrawLines(pen, new[] { new Point(5, 7), new Point(8, 10), new Point(11, 7) });
                    graphics.DrawLines(pen, new[] { new Point(2, 10), new Point(2, 14), new Point(14, 14), new Point(14, 10) });
                }
                else if (button == btnInstalled)
                {
                    graphics.DrawEllipse(pen, 1.5F, 1.5F, 13F, 13F);
                    graphics.DrawLines(pen, new[] { new Point(4, 8), new Point(7, 11), new Point(12, 5) });
                }
                else if (button == btnHidden)
                {
                    graphics.DrawBezier(pen, 1, 8, 5, 1, 11, 1, 15, 8);
                    graphics.DrawBezier(pen, 1, 8, 5, 15, 11, 15, 15, 8);
                    graphics.DrawEllipse(pen, 6, 6, 4, 4);
                    graphics.DrawLine(pen, 2, 14, 14, 2);
                }
                else if (button == btnHistory)
                {
                    graphics.DrawArc(pen, 2, 2, 12, 12, 210, 300);
                    graphics.DrawLines(pen, new[] { new Point(1, 2), new Point(1, 6), new Point(5, 6) });
                    graphics.DrawLines(pen, new[] { new Point(8, 4), new Point(8, 8), new Point(11, 10) });
                }
                else if (button == modernPackageUpdatesButton)
                {
                    graphics.DrawPolygon(pen, new[] { new Point(8, 1), new Point(14, 4), new Point(14, 12), new Point(8, 15), new Point(2, 12), new Point(2, 4) });
                    graphics.DrawLines(pen, new[] { new Point(2, 4), new Point(8, 7), new Point(14, 4) });
                    graphics.DrawLine(pen, 8, 7, 8, 15);
                    graphics.DrawLine(pen, 5, 2.5F, 11, 5.5F);
                }
                else if (button == modernOtaUpdatesButton)
                {
                    graphics.DrawArc(pen, 2, 2, 12, 12, 35, 285);
                    graphics.DrawLines(pen, new[] { new Point(10, 1), new Point(14, 3), new Point(13, 7) });
                    graphics.DrawLine(pen, 8, 11, 8, 5);
                    graphics.DrawLines(pen, new[] { new Point(5, 8), new Point(8, 5), new Point(11, 8) });
                }
                else
                {
                    graphics.DrawEllipse(pen, 3, 3, 10, 10);
                    graphics.DrawEllipse(pen, 6, 6, 4, 4);
                    for (int i = 0; i < 8; i++)
                    {
                        double angle = i * Math.PI / 4;
                        graphics.DrawLine(pen, 8 + (float)Math.Cos(angle) * 5, 8 + (float)Math.Sin(angle) * 5,
                            8 + (float)Math.Cos(angle) * 7, 8 + (float)Math.Sin(angle) * 7);
                    }
                }
            }
            graphics.Restore(state);
        }

        private void modernNavigationButton_Click(object sender, EventArgs e)
        {
            if (sender == modernPackageUpdatesButton)
                ShowPackageUpdatesPage();
            else if (sender == modernOtaUpdatesButton)
                ShowOtaUpdatesPage();
            else if (sender != modernSettingsButton)
                ShowUpdatesPage();
        }

        private void StyleActionButton(Button button, string text, Color background, Color foreground, int width)
        {
            button.Text = text;
            button.AutoSize = false;
            button.Width = width;
            button.Height = 42;
            button.Padding = new Padding(8, 0, 8, 0);
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = background == UiAccent ? UiAccentHover : background;
            button.BackColor = background;
            button.ForeColor = foreground;
            button.Font = UiFonts.Create(9.5F, FontStyle.Bold);
            button.TextImageRelation = TextImageRelation.ImageBeforeText;
            button.ImageAlign = ContentAlignment.MiddleLeft;
            button.TextAlign = ContentAlignment.MiddleCenter;
            button.Cursor = Cursors.Hand;
            button.UseVisualStyleBackColor = false;
            RegisterActionButtonPainting(button, background, foreground, false);
            ApplyRoundedRegion(button, 9);
        }

        private void StyleSecondaryActionButton(Button button, string text, Color foreground)
        {
            button.Text = text;
            button.AutoSize = false;
            button.Height = 36;
            button.Width = text.Length > 11 ? 116 : 100;
            button.Margin = new Padding(0, 0, 8, 0);
            button.Padding = new Padding(8, 0, 8, 0);
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = UiHover;
            button.FlatAppearance.MouseDownBackColor = Color.FromArgb(57, 57, 57);
            button.BackColor = UiInput;
            button.ForeColor = foreground;
            button.Font = UiFonts.Create(9F, FontStyle.Bold);
            button.TextImageRelation = TextImageRelation.ImageBeforeText;
            button.ImageAlign = ContentAlignment.MiddleLeft;
            button.TextAlign = ContentAlignment.MiddleCenter;
            button.Cursor = Cursors.Hand;
            button.UseVisualStyleBackColor = false;
            RegisterActionButtonPainting(button, UiInput, foreground, true);
            ApplyRoundedRegion(button, 9);
        }

        private void RegisterActionButtonPainting(Button button, Color background, Color foreground, bool secondary)
        {
            actionButtonStyles[button] = new ActionButtonVisualStyle
            {
                Background = background,
                Foreground = foreground,
                Secondary = secondary
            };
            button.Paint -= actionButton_Paint;
            button.Paint += actionButton_Paint;
            button.MouseEnter -= actionButton_MouseEnter;
            button.MouseEnter += actionButton_MouseEnter;
            button.MouseLeave -= actionButton_MouseLeave;
            button.MouseLeave += actionButton_MouseLeave;
            button.MouseDown += actionButton_StateChanged;
            button.MouseUp += actionButton_StateChanged;
            button.MouseCaptureChanged += actionButton_StateChanged;
            button.EnabledChanged += actionButton_StateChanged;
            button.GotFocus += actionButton_StateChanged;
            button.LostFocus += actionButton_StateChanged;
        }

        private void actionButton_MouseEnter(object sender, EventArgs e)
        {
            Button button = sender as Button;
            ActionButtonVisualStyle style;
            if (button == null || !actionButtonStyles.TryGetValue(button, out style))
                return;

            style.Hovered = button.Enabled;
            button.Invalidate();

            if (actionButtonHoverTimer == null)
            {
                actionButtonHoverTimer = new Timer();
                actionButtonHoverTimer.Interval = 80;
                actionButtonHoverTimer.Tick += actionButtonHoverTimer_Tick;
            }
            actionButtonHoverTimer.Start();
        }

        private void actionButton_MouseLeave(object sender, EventArgs e)
        {
            Button button = sender as Button;
            ActionButtonVisualStyle style;
            if (button != null && actionButtonStyles.TryGetValue(button, out style))
            {
                style.Hovered = false;
                button.Invalidate();
            }
        }

        private void actionButtonHoverTimer_Tick(object sender, EventArgs e)
        {
            bool anyHovered = false;
            foreach (KeyValuePair<Button, ActionButtonVisualStyle> pair in actionButtonStyles)
            {
                Button button = pair.Key;
                ActionButtonVisualStyle style = pair.Value;
                bool pointerInside = button.Enabled && button.Visible &&
                    button.ClientRectangle.Contains(button.PointToClient(Cursor.Position));
                if (style.Hovered != pointerInside)
                {
                    style.Hovered = pointerInside;
                    button.Invalidate();
                }
                anyHovered |= pointerInside;
            }

            if (!anyHovered && actionButtonHoverTimer != null)
                actionButtonHoverTimer.Stop();
        }

        private void actionButton_StateChanged(object sender, EventArgs e)
        {
            Control control = sender as Control;
            if (control != null)
                control.Invalidate();
        }

        private void actionButton_Paint(object sender, PaintEventArgs e)
        {
            Button button = sender as Button;
            ActionButtonVisualStyle style;
            if (button == null || !actionButtonStyles.TryGetValue(button, out style))
                return;

            bool pointerInside = button.Enabled && style.Hovered;
            bool pressed = pointerInside && (Control.MouseButtons & MouseButtons.Left) == MouseButtons.Left;
            Color background = button.Enabled
                ? (pressed ? BlendUiColor(style.Background, Color.White, style.Secondary ? 0.13F : 0.07F)
                    : pointerInside ? BlendUiColor(style.Background, Color.White, style.Secondary ? 0.08F : 0.04F)
                    : style.Background)
                : Color.FromArgb(38, 38, 38);
            Color foreground = button.Enabled ? style.Foreground : Color.FromArgb(126, 126, 126);

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.Clear(button.Parent == null ? UiSurface : button.Parent.BackColor);
            Rectangle bounds = new Rectangle(0, 0, Math.Max(1, button.Width - 1), Math.Max(1, button.Height - 1));
            using (GraphicsPath path = CreateRoundedPath(bounds, 9))
            using (SolidBrush brush = new SolidBrush(background))
                e.Graphics.FillPath(brush, path);

            if (style.Outline)
            {
                Rectangle outlineBounds = new Rectangle(1, 1,
                    Math.Max(1, button.Width - 3), Math.Max(1, button.Height - 3));
                using (GraphicsPath outlinePath = CreateRoundedPath(outlineBounds, 8))
                using (Pen outlinePen = new Pen(pointerInside ? UiMuted : UiBorder, 1F))
                    e.Graphics.DrawPath(outlinePen, outlinePath);
            }

            DrawActionButtonContents(e.Graphics, button, bounds, foreground);
            if (button.Enabled && button.Focused && ShowFocusCues)
            {
                Rectangle focusBounds = Rectangle.Inflate(bounds, -4, -4);
                if (focusBounds.Width > 0 && focusBounds.Height > 0)
                    using (GraphicsPath focusPath = CreateRoundedPath(focusBounds, 5))
                    using (Pen focusPen = new Pen(foreground, 1F))
                    {
                        focusPen.DashStyle = DashStyle.Dot;
                        e.Graphics.DrawPath(focusPen, focusPath);
                    }
            }
            e.Graphics.SmoothingMode = SmoothingMode.Default;
        }

        private static void DrawActionButtonContents(Graphics graphics, Button button, Rectangle bounds, Color foreground)
        {
            string text = button.Text ?? string.Empty;
            Size textSize = string.IsNullOrEmpty(text)
                ? Size.Empty
                : TextRenderer.MeasureText(graphics, text, button.Font, Size.Empty,
                    TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            int spacing = button.Image != null && textSize.Width > 0 ? 7 : 0;
            int imageWidth = button.Image == null ? 0 : button.Image.Width;
            int contentWidth = imageWidth + spacing + textSize.Width;
            bool alignLeft = button.TextAlign == ContentAlignment.MiddleLeft;
            int contentLeft = alignLeft
                ? bounds.Left + Math.Max(8, button.Padding.Left)
                : bounds.Left + Math.Max(0, (bounds.Width - contentWidth) / 2);

            if (button.Image != null)
            {
                Rectangle imageBounds = new Rectangle(contentLeft,
                    bounds.Top + (bounds.Height - button.Image.Height) / 2,
                    button.Image.Width, button.Image.Height);
                DrawTintedImage(graphics, button.Image, imageBounds, foreground);
                contentLeft += imageWidth + spacing;
            }

            if (textSize.Width > 0)
            {
                Rectangle textBounds = new Rectangle(contentLeft, bounds.Top,
                    Math.Max(0, bounds.Right - contentLeft), bounds.Height);
                TextRenderer.DrawText(graphics, text, button.Font, textBounds, foreground,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis |
                    TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            }
        }

        private static void DrawTintedImage(Graphics graphics, Image image, Rectangle bounds, Color color)
        {
            float red = color.R / 255F;
            float green = color.G / 255F;
            float blue = color.B / 255F;
            ColorMatrix matrix = new ColorMatrix(new[]
            {
                new[] { 0F, 0F, 0F, 0F, 0F },
                new[] { 0F, 0F, 0F, 0F, 0F },
                new[] { 0F, 0F, 0F, 0F, 0F },
                new[] { 0F, 0F, 0F, 1F, 0F },
                new[] { red, green, blue, 0F, 1F }
            });
            using (ImageAttributes attributes = new ImageAttributes())
            {
                attributes.SetColorMatrix(matrix);
                graphics.DrawImage(image, bounds, 0, 0, image.Width, image.Height, GraphicsUnit.Pixel, attributes);
            }
        }

        private static Color BlendUiColor(Color source, Color target, float amount)
        {
            amount = Math.Max(0F, Math.Min(1F, amount));
            return Color.FromArgb(
                source.A,
                (int)(source.R + (target.R - source.R) * amount),
                (int)(source.G + (target.G - source.G) * amount),
                (int)(source.B + (target.B - source.B) * amount));
        }

        private void StyleCompactCheckBox(CheckBox checkBox)
        {
            checkBox.Dock = DockStyle.Fill;
            checkBox.AutoSize = false;
            checkBox.Margin = new Padding(2, 0, 2, 0);
            checkBox.ForeColor = UiText;
            checkBox.Font = UiFonts.Create(8.8F);
            checkBox.BackColor = UiSurface;
            checkBox.UseVisualStyleBackColor = false;
            RegisterChoicePainting(checkBox);
        }

        private void RegisterChoicePainting(Control control)
        {
            control.Paint -= choiceControl_Paint;
            control.Paint += choiceControl_Paint;
            control.MouseEnter += actionButton_StateChanged;
            control.MouseLeave += actionButton_StateChanged;
            control.GotFocus += actionButton_StateChanged;
            control.LostFocus += actionButton_StateChanged;
            control.EnabledChanged += actionButton_StateChanged;
        }

        private void choiceControl_Paint(object sender, PaintEventArgs e)
        {
            Control control = (Control)sender;
            CheckBox checkBox = control as CheckBox;
            RadioButton radio = control as RadioButton;
            if (checkBox != null && checkBox.Appearance != Appearance.Normal)
                return;
            bool selected = checkBox != null ? checkBox.Checked : radio != null && radio.Checked;
            bool hovered = control.Enabled && control.ClientRectangle.Contains(control.PointToClient(Cursor.Position));
            Color foreground = control.Enabled ? control.ForeColor : UiMuted;
            e.Graphics.Clear(control.BackColor);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            int size = Math.Max(12, (int)Math.Round(14F * e.Graphics.DpiX / 96F));
            size = Math.Min(size, Math.Max(2, control.Height - 4));
            Rectangle glyph = new Rectangle(1, (control.Height - size) / 2, size, size);
            using (SolidBrush fill = new SolidBrush(selected && control.Enabled ? UiAccent : UiInput))
            using (Pen outline = new Pen(hovered ? UiMuted : UiBorder))
            {
                if (radio != null)
                {
                    e.Graphics.FillEllipse(fill, glyph);
                    e.Graphics.DrawEllipse(outline, glyph);
                    if (selected)
                        using (SolidBrush dot = new SolidBrush(control.Enabled ? UiSidebar : UiMuted))
                            e.Graphics.FillEllipse(dot, Rectangle.Inflate(glyph, -size / 3, -size / 3));
                }
                else
                {
                    using (GraphicsPath path = CreateRoundedPath(glyph, 3))
                    {
                        e.Graphics.FillPath(fill, path);
                        e.Graphics.DrawPath(outline, path);
                    }
                    if (selected)
                        using (Pen mark = new Pen(control.Enabled ? UiSidebar : UiMuted, 1.6F))
                        {
                            mark.StartCap = mark.EndCap = LineCap.Round;
                            mark.LineJoin = LineJoin.Round;
                            if (checkBox.CheckState == CheckState.Indeterminate)
                                e.Graphics.DrawLine(mark, glyph.Left + size * .25F, glyph.Top + size * .5F,
                                    glyph.Left + size * .75F, glyph.Top + size * .5F);
                            else
                                e.Graphics.DrawLines(mark, new[] {
                                    new PointF(glyph.Left + size * .22F, glyph.Top + size * .52F),
                                    new PointF(glyph.Left + size * .43F, glyph.Top + size * .72F),
                                    new PointF(glyph.Left + size * .78F, glyph.Top + size * .28F) });
                        }
                }
            }
            Rectangle textBounds = new Rectangle(glyph.Right + 6, 0, Math.Max(0, control.Width - glyph.Right - 6), control.Height);
            TextRenderer.DrawText(e.Graphics, control.Text, control.Font, textBounds, foreground,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            if (control.Focused && ShowFocusCues)
                ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(textBounds, -1, -3), foreground, control.BackColor);
        }

        private void ConfigureModernToolTips()
        {
            toolTip.OwnerDraw = true;
            toolTip.BackColor = UiInput;
            toolTip.ForeColor = UiText;
            toolTip.InitialDelay = 500;
            toolTip.ReshowDelay = 100;
            toolTip.AutoPopDelay = 7000;
            toolTip.Popup += modernToolTip_Popup;
            toolTip.Draw += modernToolTip_Draw;

            modernListToolTipTimer = new Timer(components);
            modernListToolTipTimer.Interval = 520;
            modernListToolTipTimer.Tick += modernListToolTipTimer_Tick;
        }

        private void modernToolTip_Popup(object sender, PopupEventArgs e)
        {
            string text = toolTip.GetToolTip(e.AssociatedControl) ?? string.Empty;
            using (Font font = UiFonts.Create(9F, FontStyle.Regular))
            {
                Size measured = TextRenderer.MeasureText(text, font, new Size(560, 0),
                    TextFormatFlags.Left | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                e.ToolTipSize = new Size(Math.Max(80, measured.Width + 18), Math.Max(30, measured.Height + 12));
            }
        }

        private void modernToolTip_Draw(object sender, DrawToolTipEventArgs e)
        {
            e.Graphics.Clear(UiInput);
            using (Pen border = new Pen(UiBorder))
                e.Graphics.DrawRectangle(border, 0, 0, Math.Max(0, e.Bounds.Width - 1), Math.Max(0, e.Bounds.Height - 1));
            Rectangle textBounds = Rectangle.Inflate(e.Bounds, -9, -6);
            using (Font font = UiFonts.Create(9F))
                TextRenderer.DrawText(e.Graphics, e.ToolTipText, font, textBounds, UiText,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak |
                    TextFormatFlags.NoPrefix);
        }

        private void modernUpdateList_ToolTipMouseMove(object sender, MouseEventArgs e)
        {
            if (modernUpdateList == null)
                return;
            string truncatedText = modernUpdateList.GetTruncatedText(e.Location);
            if (string.IsNullOrWhiteSpace(truncatedText))
            {
                HideModernListToolTip();
                return;
            }
            if (string.Equals(modernListToolTipCell, truncatedText, StringComparison.Ordinal))
                return;

            toolTip.Hide(modernUpdateList);
            modernListToolTipTimer.Stop();
            modernListToolTipCell = truncatedText;
            modernListToolTipText = truncatedText;
            modernListToolTipPoint = new Point(Math.Min(modernUpdateList.ClientSize.Width - 24, e.X + 14), e.Y + 20);
            modernListToolTipTimer.Start();
        }

        private void modernUpdateList_ToolTipMouseLeave(object sender, EventArgs e)
        {
            HideModernListToolTip();
        }

        private void modernListToolTipTimer_Tick(object sender, EventArgs e)
        {
            modernListToolTipTimer.Stop();
            if (string.IsNullOrEmpty(modernListToolTipCell) || string.IsNullOrWhiteSpace(modernListToolTipText))
                return;

            toolTip.SetToolTip(modernUpdateList, modernListToolTipText);
            toolTip.Show(modernListToolTipText, modernUpdateList, modernListToolTipPoint, 6500);
        }

        private void HideModernListToolTip()
        {
            if (modernListToolTipTimer != null)
                modernListToolTipTimer.Stop();
            if (!string.IsNullOrEmpty(modernListToolTipCell) && modernUpdateList != null)
                toolTip.Hide(modernUpdateList);
            modernListToolTipCell = string.Empty;
            modernListToolTipText = string.Empty;
            if (modernUpdateList != null)
                toolTip.SetToolTip(modernUpdateList, string.Empty);
        }

        private void StyleSettingsControl(Control control, int x, int y, int width)
        {
            control.Location = new Point(x, y);
            control.Width = width;
            control.ForeColor = UiText;
            control.BackColor = UiSurface;
            control.Font = UiFonts.Create(8.6F, FontStyle.Regular);

            CheckBox checkBox = control as CheckBox;
            if (checkBox != null)
            {
                checkBox.AutoSize = false;
                checkBox.Height = 24;
                checkBox.UseVisualStyleBackColor = false;
                RegisterChoicePainting(checkBox);
            }

            RadioButton radioButton = control as RadioButton;
            if (radioButton != null)
            {
                radioButton.AutoSize = false;
                radioButton.Height = 24;
                radioButton.UseVisualStyleBackColor = false;
                RegisterChoicePainting(radioButton);
            }

            ComboBox comboBox = control as ComboBox;
            if (comboBox != null)
            {
                comboBox.ItemHeight = 22;
                comboBox.DropDownHeight = 154;
                comboBox.FlatStyle = FlatStyle.Flat;
                comboBox.BackColor = UiInput;
                comboBox.ForeColor = UiText;
                comboBox.DrawMode = DrawMode.OwnerDrawFixed;
                comboBox.DrawItem += darkComboBox_DrawItem;
                comboBox.DropDown += delegate { comboBox.Invalidate(); };
                comboBox.DropDownClosed += delegate { comboBox.Invalidate(); };
                modernComboRenderers.Add(new DarkComboBoxRenderer(comboBox, UiInput, UiBorder, UiMuted));
            }
        }

        private void darkComboBox_DrawItem(object sender, DrawItemEventArgs e)
        {
            ComboBox comboBox = sender as ComboBox;
            if (comboBox == null || e.Index < 0)
                return;

            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            Color itemBackground = selected ? Color.FromArgb(58, 58, 58) : UiInput;
            using (SolidBrush brush = new SolidBrush(itemBackground))
                e.Graphics.FillRectangle(brush, e.Bounds);

            if (selected && comboBox.DroppedDown)
            {
                using (SolidBrush accent = new SolidBrush(UiAccent))
                    e.Graphics.FillRectangle(accent, e.Bounds.Left, e.Bounds.Top + 3, 3,
                        Math.Max(0, e.Bounds.Height - 6));
            }

            string itemText = comboBox.GetItemText(comboBox.Items[e.Index]);
            Rectangle textBounds = new Rectangle(e.Bounds.Left + 8, e.Bounds.Top, Math.Max(0, e.Bounds.Width - 13), e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, itemText, comboBox.Font, textBounds, UiText,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        private sealed class ActionButtonVisualStyle
        {
            public Color Background;
            public Color Foreground;
            public bool Secondary;
            public bool Outline;
            public bool Hovered;
        }

        private void PopulateHistoryPreview()
        {
            string[] titles =
            {
                "2026-07 Actualización acumulativa para Windows 10 Version 21H2 para sistemas x64",
                "Intel Corporation - Display - 31.0.101.4502",
                "Intel Corporation - Extension - 31.0.101.4502",
                "Realtek Semiconductor Corp. - Extension - 6.0.9626.1",
                "Realtek Semiconductor Corp. - MEDIA - 6.0.9626.1",
                "Intel - SoftwareComponent - 2303.4.2.0",
                "Intel - SoftwareComponent - 1.42.2023.102",
                "Intel - SoftwareComponent - 2252.71.74.0"
            };

            agent.mUpdateHistory.Clear();
            for (int index = 0; index < titles.Length; index++)
            {
                agent.mUpdateHistory.Add(new MsUpdate
                {
                    Title = titles[index],
                    Category = "",
                    ApplicationID = index == 0 ? "UpdateAgentLCU" : "WinSlim Update",
                    Date = new DateTime(2026, 8, 1).AddMinutes(-index * 8),
                    State = MsUpdate.UpdateState.History,
                    ResultCode = (int)WUApiLib.OperationResultCode.orcSucceeded,
                    HResult = 0
                });
            }

            CurrentList = UpdateLists.UpdateHistory;
            suspendChange = true;
            btnWinUpd.Checked = false;
            btnInstalled.Checked = false;
            btnHidden.Checked = false;
            btnHistory.Checked = true;
            suspendChange = false;
            btnHistory.Text = "Historial (8)";
            modernSettingsVisible = false;
            LoadList();
            UpdateModernPage();
            UpdateModernSelectionSummary();
            UpdateModernEmptyState();
        }

        private void PopulateListPreview()
        {
            updateItems.Clear();
            updateListCheckBoxes = true;
            updateListShowGroups = true;

            mSuspendUpdate = true;
            chkGrupe.Checked = true;
            mSuspendUpdate = false;

            ListViewGroup security = CreateModernGroup("Seguridad", "Seguridad de Windows");
            ListViewGroup quality = CreateModernGroup("Calidad", "Actualizaciones de calidad");
            ListViewGroup framework = CreateModernGroup("Framework", ".NET y componentes del sistema");

            AddListPreviewRow(security,
                "Actualización de inteligencia de seguridad para Microsoft Defender Antivirus",
                "Seguridad", "KB2267602", "30/07/2026", "1,2 MB", "Instalada", new DateTime(2026, 7, 30), 1258291M);
            AddListPreviewRow(security,
                "Actualización de la plataforma de seguridad de Windows",
                "Seguridad", "KB5007651", "29/07/2026", "44,0 MB", "Instalada", new DateTime(2026, 7, 29), 46137344M);
            AddListPreviewRow(quality,
                "Actualización acumulativa para Windows 11, versión 25H2",
                "Calidad", "KB5071123", "28/07/2026", "728 MB", "Instalada", new DateTime(2026, 7, 28), 763363328M);
            AddListPreviewRow(quality,
                "Actualización de la pila de mantenimiento de Windows 11",
                "Calidad", "KB5070890", "28/07/2026", "15,8 MB", "Instalada", new DateTime(2026, 7, 28), 16567501M);
            AddListPreviewRow(framework,
                "Actualización acumulativa de .NET Framework 3.5 y 4.8.1",
                ".NET", "KB5101762", "14/07/2026", "150 MB", "Instalada", new DateTime(2026, 7, 14), 157286400M);
            AddListPreviewRow(framework,
                "Herramienta de eliminación de software malintencionado de Windows",
                "Sistema", "KB890830", "09/07/2026", "90,6 MB", "Instalada", new DateTime(2026, 7, 9), 95000985M);

            if (Program.TestArg("-preview-scroll"))
            {
                ListViewGroup drivers = CreateModernGroup("Controladores", "Controladores");
                for (int index = 0; index < 18; index++)
                {
                    AddListPreviewRow(drivers,
                        "Intel Corporation - SoftwareComponent - 2252.71." + (74 + index) + ".0",
                        "Controladores", "KBUnknown", (8 + index).ToString("00") + "/07/2026",
                        (12 + index) + ",4 MB", "Instalada", new DateTime(2026, 7, 8).AddDays(index),
                        (12 + index) * 1048576M);
                }
            }

            SyncModernUpdateList();

            CurrentList = UpdateLists.InstaledUpdates;
            suspendChange = true;
            btnWinUpd.Checked = false;
            btnInstalled.Checked = true;
            btnHidden.Checked = false;
            btnHistory.Checked = false;
            suspendChange = false;
            btnInstalled.Text = "Instaladas (" + updateItems.Count + ")";
            modernSettingsVisible = false;
            UpdateModernPage();
            UpdateModernSelectionSummary();
            UpdateModernEmptyState();

            if (updateItems.Count > 1 && modernUpdateList != null)
                modernUpdateList.SelectItem(updateItems[1]);
        }

        private static ListViewGroup CreateModernGroup(string name, string title)
        {
            ListViewGroup group = new ListViewGroup(title, HorizontalAlignment.Left);
            group.Name = name;
            return group;
        }

        private void AddListPreviewRow(ListViewGroup group, string title, string category, string kb,
            string dateText, string sizeText, string state, DateTime date, decimal size)
        {
            string[] values = { title, category, kb, dateText, sizeText, state + " · No desinstalable" };
            ListViewItem item = new ListViewItem(values);
            item.Group = group;
            item.SubItems[3].Tag = date;
            item.SubItems[4].Tag = size;
            item.Tag = new MsUpdate
            {
                Title = title,
                Category = category,
                KB = kb,
                Date = date,
                Size = size,
                State = MsUpdate.UpdateState.Installed,
                Attributes = (int)MsUpdate.UpdateAttr.Installed
            };
            updateItems.Add(item);
        }

        private void SyncModernUpdateList()
        {
            if (modernUpdateList == null)
                return;

            modernUpdateList.SetHeaders(
                updateListHeaders[0],
                updateListHeaders[1],
                updateListHeaders[2],
                updateListHeaders[3],
                updateListHeaders[4],
                updateListHeaders[5]);
            modernUpdateList.SetItems(updateItems, updateListShowGroups, updateListCheckBoxes);
        }

        private int GetCheckedItemCount()
        {
            return GetUpdates().Count;
        }

        private void modernUpdateList_ItemCheckedChanged(object sender, ModernUpdateList.ItemEventArgs e)
        {
            ignoreChecks = true;
            int checkedCount = GetCheckedItemCount();
            if (checkedCount == 0)
                chkAll.CheckState = CheckState.Unchecked;
            else if (checkedCount == updateItems.Count)
                chkAll.CheckState = CheckState.Checked;
            else
                chkAll.CheckState = CheckState.Indeterminate;
            ignoreChecks = false;
            checkChecks = true;
            UpdateState();
        }

        private void modernUpdateList_SelectedItemChanged(object sender, ModernUpdateList.ItemEventArgs e)
        {
            UpdateSelectedItemDetails(e.Item);
        }

        private void modernUpdateList_ColumnClicked(object sender, ModernUpdateList.ColumnEventArgs e)
        {
            if (modernSortColumn == e.Column)
                modernSortDescending = !modernSortDescending;
            else
            {
                modernSortColumn = e.Column;
                modernSortDescending = false;
            }
            modernUpdateList.SortByColumn(e.Column, modernSortDescending);
        }

        private static Label CreateLabel(string text, float size, FontStyle style, Color color)
        {
            Label label = new Label();
            label.Text = text;
            label.Font = UiFonts.Create(size, style, GraphicsUnit.Point);
            label.ForeColor = color;
            label.BackColor = Color.Transparent;
            return label;
        }

        private static void ApplyRoundedRegion(Control control, int radius)
        {
            Action updateRegion = delegate
            {
                if (control.Width <= 0 || control.Height <= 0)
                    return;
                Region previous = control.Region;
                using (GraphicsPath path = CreateRoundedPath(new Rectangle(0, 0, control.Width, control.Height), radius))
                    control.Region = new Region(path);
                if (previous != null)
                    previous.Dispose();
            };
            control.Resize += delegate { updateRegion(); };
            updateRegion();
        }

        private static GraphicsPath CreateRoundedPath(Rectangle bounds, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            if (bounds.Width <= 0 || bounds.Height <= 0)
                return path;
            int diameter = Math.Min(Math.Min(bounds.Width, bounds.Height), Math.Max(2, radius * 2));
            Rectangle arc = new Rectangle(bounds.Left, bounds.Top, diameter, diameter);
            path.AddArc(arc, 180, 90);
            arc.X = bounds.Right - diameter;
            path.AddArc(arc, 270, 90);
            arc.Y = bounds.Bottom - diameter;
            path.AddArc(arc, 0, 90);
            arc.X = bounds.Left;
            path.AddArc(arc, 90, 90);
            path.CloseFigure();
            return path;
        }

        private void ApplyExplorerTheme()
        {
            try
            {
                int darkMode = 1;
                if (DwmSetWindowAttribute(Handle, 20, ref darkMode, sizeof(int)) != 0)
                    DwmSetWindowAttribute(Handle, 19, ref darkMode, sizeof(int));
                UpdateWindowCorners();

                SetWindowTheme(txtFilter.Handle, "DarkMode_Explorer", null);
                SetWindowTheme(logBox.Handle, "DarkMode_Explorer", null);
                SetWindowTheme(progTotal.Handle, "DarkMode_Explorer", null);
                if (modernOptionsPage != null)
                    SetWindowTheme(modernOptionsPage.Handle, "DarkMode_Explorer", null);
                if (modernControlPage != null)
                    SetWindowTheme(modernControlPage.Handle, "DarkMode_Explorer", null);

                ApplyDarkNativeTheme(this);
            }
            catch
            {
                // El aspecto nativo sigue siendo funcional si el tema no está disponible.
            }
        }

        private void ApplyDarkNativeTheme(Control parent)
        {
            foreach (Control child in parent.Controls)
            {
                if (child is ComboBox)
                    SetWindowTheme(child.Handle, "", "");
                else if (child is CheckBox || child is RadioButton || child is ProgressBar)
                    SetWindowTheme(child.Handle, "DarkMode_Explorer", null);
                if (child.HasChildren)
                    ApplyDarkNativeTheme(child);
            }
        }

        private sealed class EmptyStatePanel : Control
        {
            private string titleText = "Todo está al día";
            private string subtitleText = "No se encontraron actualizaciones pendientes.";

            public string TitleText
            {
                get { return titleText; }
                set { titleText = value ?? string.Empty; Invalidate(); }
            }

            public string SubtitleText
            {
                get { return subtitleText; }
                set { subtitleText = value ?? string.Empty; Invalidate(); }
            }

            public EmptyStatePanel()
            {
                DoubleBuffered = true;
                ResizeRedraw = true;
                BackColor = UiSurface;
                TabStop = false;
                SetStyle(ControlStyles.Selectable, false);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                e.Graphics.Clear(UiSurface);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

                int centerX = Width / 2;
                int centerY = Math.Max(90, Height / 2 - 30);
                Rectangle iconBounds = new Rectangle(centerX - 30, centerY - 68, 60, 60);
                using (SolidBrush iconFill = new SolidBrush(UiInput))
                    e.Graphics.FillEllipse(iconFill, iconBounds);
                using (Pen iconBorder = new Pen(Color.FromArgb(78, 78, 78), 1.2F))
                    e.Graphics.DrawEllipse(iconBorder, iconBounds);

                Point[] checkPoints =
                {
                    new Point(centerX - 13, centerY - 38),
                    new Point(centerX - 3, centerY - 28),
                    new Point(centerX + 16, centerY - 49)
                };
                using (Pen check = new Pen(UiAccent, 3.2F))
                {
                    check.StartCap = LineCap.Round;
                    check.EndCap = LineCap.Round;
                    check.LineJoin = LineJoin.Round;
                    e.Graphics.DrawLines(check, checkPoints);
                }

                Rectangle titleBounds = new Rectangle(24, centerY + 4, Math.Max(0, Width - 48), 36);
                using (Font titleFont = UiFonts.Create(16F, FontStyle.Bold))
                    TextRenderer.DrawText(e.Graphics, titleText, titleFont, titleBounds, UiText,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

                Rectangle subtitleBounds = new Rectangle(24, centerY + 39, Math.Max(0, Width - 48), 28);
                using (Font subtitleFont = UiFonts.Create(9.2F, FontStyle.Regular))
                    TextRenderer.DrawText(e.Graphics, subtitleText, subtitleFont, subtitleBounds, UiMuted,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

                e.Graphics.SmoothingMode = SmoothingMode.Default;
            }
        }

        private sealed class ModernListScrollBar : Control
        {
            private const int SbHorz = 0;
            private const int SbVert = 1;
            private const int SifAll = 0x17;
            private const int LvmFirst = 0x1000;
            private const int LvmScroll = LvmFirst + 20;
            private const int WmHScroll = 0x0114;
            private const int WmVScroll = 0x0115;
            private const int SbThumbPosition = 4;

            [StructLayout(LayoutKind.Sequential)]
            private struct ScrollInfo
            {
                public uint cbSize;
                public uint fMask;
                public int nMin;
                public int nMax;
                public uint nPage;
                public int nPos;
                public int nTrackPos;
            }

            [DllImport("user32.dll")]
            private static extern bool GetScrollInfo(IntPtr hWnd, int nBar, ref ScrollInfo info);

            [DllImport("user32.dll")]
            private static extern bool ShowScrollBar(IntPtr hWnd, int wBar, bool show);

            [DllImport("user32.dll", EntryPoint = "SendMessage")]
            private static extern IntPtr SendListMessage(IntPtr hWnd, int message, IntPtr wParam, IntPtr lParam);

            private readonly ListView target;
            private readonly bool vertical;
            private readonly Timer syncTimer;
            private int minimum;
            private int maximum;
            private int value;
            private uint pageSize;
            private bool dragging;
            private bool hovered;
            private int dragOffset;
            private int observedItemCount = -1;
            private Rectangle trackBounds;
            private Rectangle thumbBounds;

            public ModernListScrollBar(ListView targetList, bool isVertical)
            {
                target = targetList;
                vertical = isVertical;
                DoubleBuffered = true;
                ResizeRedraw = true;
                Cursor = Cursors.Hand;
                BackColor = UiSurface;
                TabStop = false;
                SetStyle(ControlStyles.Selectable, false);

                syncTimer = new Timer();
                syncTimer.Interval = 60;
                syncTimer.Tick += delegate { RefreshMetrics(); };
                syncTimer.Start();

                target.HandleCreated += target_HandleCreated;
                target.Resize += target_LayoutChanged;
                target.ColumnWidthChanged += target_ColumnWidthChanged;
                target.MouseWheel += target_MouseWheel;
                target.KeyUp += target_KeyUp;
            }

            private void RefreshMetrics()
            {
                if (target == null || target.IsDisposed || !target.IsHandleCreated)
                    return;

                if (vertical)
                {
                    RefreshVerticalMetrics();
                    HideNativeScrollBar();
                    return;
                }

                ScrollInfo info = new ScrollInfo();
                info.cbSize = (uint)Marshal.SizeOf(typeof(ScrollInfo));
                info.fMask = SifAll;
                int scrollBar = vertical ? SbVert : SbHorz;
                if (GetScrollInfo(target.Handle, scrollBar, ref info))
                {
                    int newMaximum = Math.Max(info.nMin, info.nMax - (int)info.nPage + 1);
                    bool changed = minimum != info.nMin || maximum != newMaximum || value != info.nPos || pageSize != info.nPage;
                    minimum = info.nMin;
                    maximum = newMaximum;
                    value = Math.Max(minimum, Math.Min(maximum, info.nPos));
                    pageSize = info.nPage;
                    if (changed)
                        Invalidate();
                }

                HideNativeScrollBar();
            }

            private void RefreshVerticalMetrics()
            {
                int itemCount = target.Items.Count;
                int rowHeight = 34;
                if (itemCount > 0 && target.Items[0].Bounds.Height > 0)
                    rowHeight = target.Items[0].Bounds.Height;

                int groupHeaderCount = 0;
                if (target.ShowGroups)
                {
                    foreach (ListViewGroup group in target.Groups)
                    {
                        if (group.Items.Count > 0)
                            groupHeaderCount++;
                    }
                }

                int availableHeight = Math.Max(rowHeight,
                    target.ClientSize.Height - 28 - (groupHeaderCount * 28));
                int visibleRows = Math.Max(1, availableHeight / Math.Max(1, rowHeight));
                int newMaximum = Math.Max(0, itemCount - visibleRows);
                if (observedItemCount != itemCount)
                {
                    observedItemCount = itemCount;
                    value = 0;
                }
                int newValue = Math.Max(0, Math.Min(newMaximum, value));
                bool changed = minimum != 0 || maximum != newMaximum ||
                    value != newValue || pageSize != (uint)visibleRows;
                minimum = 0;
                maximum = newMaximum;
                value = newValue;
                pageSize = (uint)visibleRows;
                if (changed)
                    Invalidate();
            }

            private void HideNativeScrollBar()
            {
                if (target != null && !target.IsDisposed && target.IsHandleCreated)
                    ShowScrollBar(target.Handle, vertical ? SbVert : SbHorz, false);
            }

            private void target_HandleCreated(object sender, EventArgs e)
            {
                RefreshMetrics();
            }

            private void target_LayoutChanged(object sender, EventArgs e)
            {
                RefreshMetrics();
            }

            private void target_ColumnWidthChanged(object sender, ColumnWidthChangedEventArgs e)
            {
                RefreshMetrics();
            }

            private void target_MouseWheel(object sender, MouseEventArgs e)
            {
                if (!vertical)
                    return;

                HandledMouseEventArgs handled = e as HandledMouseEventArgs;
                if (handled != null)
                    handled.Handled = true;

                RefreshVerticalMetrics();
                int lines = SystemInformation.MouseWheelScrollLines;
                if (lines <= 0)
                    lines = 3;
                int notches = e.Delta / Math.Max(1, SystemInformation.MouseWheelScrollDelta);
                ScrollVerticalTo(value - (notches * lines));
            }

            private void target_KeyUp(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Up || e.KeyCode == Keys.Down || e.KeyCode == Keys.PageUp ||
                    e.KeyCode == Keys.PageDown || e.KeyCode == Keys.Home || e.KeyCode == Keys.End)
                    RefreshAfterNativeScroll();
            }

            private void RefreshAfterNativeScroll()
            {
                HideNativeScrollBar();
                if (target == null || target.IsDisposed || !target.IsHandleCreated)
                    return;
                try
                {
                    target.BeginInvoke(new MethodInvoker(delegate
                    {
                        HideNativeScrollBar();
                        RefreshMetrics();
                    }));
                }
                catch
                {
                    // La ventana puede estar cerrándose mientras llega el último evento de rueda.
                }
            }

            private void UpdateGeometry()
            {
                int trackThickness = hovered || dragging ? 8 : 6;
                trackBounds = vertical
                    ? new Rectangle(Math.Max(0, (Width - trackThickness) / 2), 0, trackThickness, Math.Max(1, Height - 1))
                    : new Rectangle(0, Math.Max(0, (Height - trackThickness) / 2), Math.Max(1, Width - 1), trackThickness);

                if (maximum <= minimum)
                {
                    thumbBounds = trackBounds;
                    return;
                }

                int range = Math.Max(1, maximum - minimum + (int)Math.Max(1U, pageSize));
                int trackLength = vertical ? trackBounds.Height : trackBounds.Width;
                int thumbLength = Math.Max(46, (int)(trackLength * (pageSize / (double)range)));
                thumbLength = Math.Min(trackLength, thumbLength);
                int travel = Math.Max(0, trackLength - thumbLength);
                double ratio = (value - minimum) / (double)Math.Max(1, maximum - minimum);
                int position = (int)Math.Round(travel * ratio);
                thumbBounds = vertical
                    ? new Rectangle(trackBounds.Left, trackBounds.Top + position, trackBounds.Width, thumbLength)
                    : new Rectangle(trackBounds.Left + position, trackBounds.Top, thumbLength, trackBounds.Height);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                RefreshMetrics();
                UpdateGeometry();
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

                using (GraphicsPath trackPath = CreateRoundedPath(trackBounds,
                    Math.Max(2, Math.Min(trackBounds.Width, trackBounds.Height) / 2)))
                using (SolidBrush track = new SolidBrush(Color.FromArgb(45, 45, 45)))
                    e.Graphics.FillPath(track, trackPath);

                Color thumbColor = maximum <= minimum
                    ? Color.FromArgb(78, 78, 78)
                    : (hovered || dragging ? Color.FromArgb(196, 198, 202) : Color.FromArgb(137, 139, 143));
                using (GraphicsPath thumbPath = CreateRoundedPath(thumbBounds,
                    Math.Max(2, Math.Min(thumbBounds.Width, thumbBounds.Height) / 2)))
                using (SolidBrush thumb = new SolidBrush(thumbColor))
                    e.Graphics.FillPath(thumb, thumbPath);

                e.Graphics.SmoothingMode = SmoothingMode.Default;
            }

            protected override void OnMouseEnter(EventArgs e)
            {
                base.OnMouseEnter(e);
                hovered = true;
                Invalidate();
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                base.OnMouseLeave(e);
                if (!dragging)
                {
                    hovered = false;
                    Invalidate();
                }
            }

            protected override void OnMouseDown(MouseEventArgs e)
            {
                base.OnMouseDown(e);
                if (e.Button != MouseButtons.Left)
                    return;

                RefreshMetrics();
                UpdateGeometry();
                if (maximum <= minimum)
                    return;

                if (thumbBounds.Contains(e.Location))
                    dragOffset = vertical ? e.Y - thumbBounds.Top : e.X - thumbBounds.Left;
                else
                {
                    dragOffset = vertical ? thumbBounds.Height / 2 : thumbBounds.Width / 2;
                    ScrollFromPointer(vertical ? e.Y : e.X);
                }

                dragging = true;
                Capture = true;
                Invalidate();
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e);
                if (dragging)
                    ScrollFromPointer(vertical ? e.Y : e.X);
            }

            protected override void OnMouseUp(MouseEventArgs e)
            {
                base.OnMouseUp(e);
                if (e.Button != MouseButtons.Left)
                    return;
                dragging = false;
                Capture = false;
                hovered = ClientRectangle.Contains(e.Location);
                HideNativeScrollBar();
                RefreshAfterNativeScroll();
                Invalidate();
            }

            protected override void OnMouseWheel(MouseEventArgs e)
            {
                base.OnMouseWheel(e);
                if (!vertical || maximum <= minimum)
                    return;

                int lines = SystemInformation.MouseWheelScrollLines;
                if (lines <= 0)
                    lines = 3;
                int notches = e.Delta / Math.Max(1, SystemInformation.MouseWheelScrollDelta);
                ScrollVerticalTo(value - (notches * lines));
            }

            private void ScrollFromPointer(int pointerPosition)
            {
                UpdateGeometry();
                int trackStart = vertical ? trackBounds.Top : trackBounds.Left;
                int trackEnd = vertical ? trackBounds.Bottom : trackBounds.Right;
                int thumbLength = vertical ? thumbBounds.Height : thumbBounds.Width;
                int travel = Math.Max(1, (vertical ? trackBounds.Height : trackBounds.Width) - thumbLength);
                int thumbPosition = Math.Max(trackStart, Math.Min(trackEnd - thumbLength, pointerPosition - dragOffset));
                double ratio = (thumbPosition - trackStart) / (double)travel;
                int targetValue = minimum + (int)Math.Round((maximum - minimum) * ratio);
                int delta = targetValue - value;
                if (delta == 0)
                    return;

                if (vertical)
                {
                    ScrollVerticalTo(targetValue);
                    return;
                }

                SendListMessage(target.Handle, LvmScroll,
                    new IntPtr(delta), IntPtr.Zero);

                ScrollInfo verification = new ScrollInfo();
                verification.cbSize = (uint)Marshal.SizeOf(typeof(ScrollInfo));
                verification.fMask = SifAll;
                int scrollBar = SbHorz;
                if (GetScrollInfo(target.Handle, scrollBar, ref verification) && verification.nPos == value)
                {
                    int packedPosition = ((targetValue & 0xFFFF) << 16) | SbThumbPosition;
                    SendListMessage(target.Handle, WmHScroll, new IntPtr(packedPosition), IntPtr.Zero);
                }
                value = targetValue;
                HideNativeScrollBar();
                RefreshAfterNativeScroll();
                Invalidate();
            }

            private void ScrollVerticalTo(int targetValue)
            {
                if (target.Items.Count == 0)
                    return;

                int clampedValue = Math.Max(minimum, Math.Min(maximum, targetValue));
                int itemIndex = Math.Max(0, Math.Min(target.Items.Count - 1, clampedValue));
                try
                {
                    target.TopItem = target.Items[itemIndex];
                }
                catch
                {
                    int rowHeight = target.Items[0].Bounds.Height > 0 ? target.Items[0].Bounds.Height : 34;
                    int delta = (clampedValue - value) * rowHeight;
                    SendListMessage(target.Handle, LvmScroll, IntPtr.Zero, new IntPtr(delta));
                }

                value = clampedValue;
                HideNativeScrollBar();
                target.Invalidate();
                RefreshAfterNativeScroll();
                Invalidate();
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    syncTimer.Dispose();
                    if (target != null)
                    {
                        target.HandleCreated -= target_HandleCreated;
                        target.Resize -= target_LayoutChanged;
                        target.ColumnWidthChanged -= target_ColumnWidthChanged;
                        target.MouseWheel -= target_MouseWheel;
                        target.KeyUp -= target_KeyUp;
                    }
                }
                base.Dispose(disposing);
            }
        }

        private sealed class ModernProgressBar : Control
        {
            private readonly Timer animationTimer;
            private int progressValue;
            private int animationOffset;
            private bool isMarquee;

            public int ProgressValue
            {
                get { return progressValue; }
                set
                {
                    progressValue = Math.Max(0, Math.Min(100, value));
                    Invalidate();
                }
            }

            public bool IsMarquee
            {
                get { return isMarquee; }
                set
                {
                    isMarquee = value;
                    animationOffset = 0;
                    UpdateAnimation();
                    Invalidate();
                }
            }

            public ModernProgressBar()
            {
                DoubleBuffered = true;
                ResizeRedraw = true;
                BackColor = UiSurface;
                animationTimer = new Timer();
                animationTimer.Interval = 28;
                animationTimer.Tick += delegate
                {
                    animationOffset += 5;
                    Invalidate();
                };
                VisibleChanged += delegate { UpdateAnimation(); };
            }

            private void UpdateAnimation()
            {
                animationTimer.Enabled = Visible && isMarquee;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                if (Width <= 1 || Height <= 1)
                    return;

                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle bounds = new Rectangle(1, 1, Width - 3, Height - 3);
                using (GraphicsPath path = CreateRoundedPath(bounds, Math.Min(6, Height / 2)))
                using (SolidBrush background = new SolidBrush(UiBorder))
                using (Pen border = new Pen(UiMuted))
                {
                    e.Graphics.FillPath(background, path);
                    e.Graphics.DrawPath(border, path);
                    GraphicsState oldClip = e.Graphics.Save();
                    e.Graphics.SetClip(path);
                    using (SolidBrush fill = new SolidBrush(UiAccent))
                    {
                        if (isMarquee)
                        {
                            int segment = Math.Max(28, Width / 4);
                            int x = animationOffset % (Width + segment) - segment;
                            Rectangle segmentBounds = new Rectangle(x, 3, segment, Math.Max(1, Height - 6));
                            using (GraphicsPath segmentPath = CreateRoundedPath(segmentBounds,
                                Math.Max(2, segmentBounds.Height / 2)))
                                e.Graphics.FillPath(fill, segmentPath);
                        }
                        else
                        {
                            int fillWidth = (int)((Width - 6) * (progressValue / 100.0));
                            if (fillWidth > 0)
                            {
                                Rectangle fillBounds = new Rectangle(3, 3, fillWidth, Math.Max(1, Height - 6));
                                using (GraphicsPath fillPath = CreateRoundedPath(fillBounds,
                                    Math.Max(2, fillBounds.Height / 2)))
                                    e.Graphics.FillPath(fill, fillPath);
                            }
                        }
                    }
                    e.Graphics.Restore(oldClip);
                }
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                    animationTimer.Dispose();
                base.Dispose(disposing);
            }
        }

        private sealed class RoundedPanel : Panel
        {
            public Color BorderColor { get; set; }
            public int CornerRadius { get; set; }

            public RoundedPanel()
            {
                BorderColor = Color.Transparent;
                CornerRadius = 10;
                DoubleBuffered = true;
                ResizeRedraw = true;
            }

            protected override void OnResize(EventArgs eventargs)
            {
                base.OnResize(eventargs);
                if (Width <= 0 || Height <= 0)
                    return;
                Region previous = Region;
                using (GraphicsPath path = CreateRoundedPath(new Rectangle(0, 0, Width, Height), CornerRadius))
                    Region = new Region(path);
                if (previous != null)
                    previous.Dispose();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                if (BorderColor == Color.Transparent || Width <= 1 || Height <= 1)
                    return;
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath path = CreateRoundedPath(new Rectangle(1, 1, Width - 3, Height - 3), Math.Max(1, CornerRadius - 1)))
                using (Pen pen = new Pen(BorderColor))
                    e.Graphics.DrawPath(pen, path);
            }
        }

        private sealed class UpdateLogoMark : Control
        {
            public UpdateLogoMark()
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                    ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                    ControlStyles.SupportsTransparentBackColor, true);
                BackColor = Color.Transparent;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                if (Width < 8 || Height < 8)
                    return;

                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle tile = new Rectangle(0, 0, Width - 1, Height - 1);
                using (GraphicsPath tilePath = CreateRoundedPath(tile, 9))
                using (LinearGradientBrush tileFill = new LinearGradientBrush(tile,
                    Color.FromArgb(248, 249, 250), Color.FromArgb(190, 194, 200),
                    LinearGradientMode.Vertical))
                using (Pen tileBorder = new Pen(Color.FromArgb(238, 240, 243)))
                {
                    e.Graphics.FillPath(tileFill, tilePath);
                    e.Graphics.DrawPath(tileBorder, tilePath);
                }

                float scale = Math.Min(Width, Height) / 36F;
                RectangleF ring = new RectangleF(7.5F * scale, 7.5F * scale,
                    20F * scale, 20F * scale);
                using (Pen arrow = new Pen(Color.FromArgb(27, 29, 32), Math.Max(1.7F, 2.05F * scale)))
                {
                    arrow.StartCap = LineCap.Round;
                    arrow.EndCap = LineCap.Round;
                    arrow.LineJoin = LineJoin.Round;
                    DrawArcArrow(e.Graphics, arrow, ring, 205F, 125F, scale);
                    DrawArcArrow(e.Graphics, arrow, ring, 25F, 125F, scale);
                }

                PointF[] checkPoints =
                {
                    new PointF(13F * scale, 18F * scale),
                    new PointF(16.3F * scale, 21.2F * scale),
                    new PointF(22.8F * scale, 13.9F * scale)
                };
                using (Pen check = new Pen(Color.FromArgb(27, 29, 32), Math.Max(1.5F, 1.75F * scale)))
                {
                    check.StartCap = LineCap.Round;
                    check.EndCap = LineCap.Round;
                    check.LineJoin = LineJoin.Round;
                    e.Graphics.DrawLines(check, checkPoints);
                }
            }

            private static void DrawArcArrow(Graphics graphics, Pen pen, RectangleF bounds,
                float startAngle, float sweepAngle, float scale)
            {
                graphics.DrawArc(pen, bounds, startAngle, sweepAngle);
                double radians = (startAngle + sweepAngle) * Math.PI / 180.0;
                float tipX = bounds.Left + bounds.Width / 2F + bounds.Width / 2F * (float)Math.Cos(radians);
                float tipY = bounds.Top + bounds.Height / 2F + bounds.Height / 2F * (float)Math.Sin(radians);
                float directionX = -(float)Math.Sin(radians);
                float directionY = (float)Math.Cos(radians);
                if (sweepAngle < 0F)
                {
                    directionX = -directionX;
                    directionY = -directionY;
                }
                float length = 4.2F * scale;
                float halfWidth = 2.2F * scale;
                float baseX = tipX - directionX * length;
                float baseY = tipY - directionY * length;
                float normalX = -directionY;
                float normalY = directionX;
                graphics.DrawLine(pen, tipX, tipY,
                    baseX + normalX * halfWidth, baseY + normalY * halfWidth);
                graphics.DrawLine(pen, tipX, tipY,
                    baseX - normalX * halfWidth, baseY - normalY * halfWidth);
            }
        }

        private sealed class DarkComboBoxRenderer : NativeWindow
        {
            private const int WM_PAINT = 0x000F;
            private const int WM_NCPAINT = 0x0085;
            private readonly ComboBox comboBox;
            private readonly Color background;
            private readonly Color border;
            private readonly Color arrow;

            public DarkComboBoxRenderer(ComboBox comboBox, Color background, Color border, Color arrow)
            {
                this.comboBox = comboBox;
                this.background = background;
                this.border = border;
                this.arrow = arrow;
                comboBox.HandleCreated += comboBox_HandleCreated;
                comboBox.HandleDestroyed += comboBox_HandleDestroyed;
                comboBox.EnabledChanged += comboBox_StateChanged;
                comboBox.GotFocus += comboBox_StateChanged;
                comboBox.LostFocus += comboBox_StateChanged;
                comboBox.MouseEnter += comboBox_StateChanged;
                comboBox.MouseLeave += comboBox_StateChanged;
                if (comboBox.IsHandleCreated)
                {
                    AssignHandle(comboBox.Handle);
                    SetWindowTheme(comboBox.Handle, "", "");
                }
            }

            private void comboBox_HandleCreated(object sender, EventArgs e)
            {
                AssignHandle(comboBox.Handle);
                SetWindowTheme(comboBox.Handle, "", "");
            }

            private void comboBox_HandleDestroyed(object sender, EventArgs e)
            {
                ReleaseHandle();
            }

            private void comboBox_StateChanged(object sender, EventArgs e)
            {
                comboBox.Invalidate();
            }

            protected override void WndProc(ref Message m)
            {
                base.WndProc(ref m);
                if (m.Msg == WM_PAINT || m.Msg == WM_NCPAINT)
                    DrawArrowArea();
            }

            private void DrawArrowArea()
            {
                if (Handle == IntPtr.Zero || comboBox.Width <= 0 || comboBox.Height <= 0)
                    return;

                int arrowWidth = Math.Min(22, comboBox.Width);
                Rectangle area = new Rectangle(comboBox.Width - arrowWidth, 1, arrowWidth - 1, comboBox.Height - 2);
                using (Graphics graphics = Graphics.FromHwnd(Handle))
                using (SolidBrush fill = new SolidBrush(background))
                using (Pen borderPen = new Pen(comboBox.Enabled && (comboBox.Focused || comboBox.DroppedDown ||
                    comboBox.ClientRectangle.Contains(comboBox.PointToClient(Cursor.Position))) ? arrow : border))
                using (SolidBrush arrowBrush = new SolidBrush(comboBox.Enabled ? arrow : Color.FromArgb(86, 98, 119)))
                {
                    graphics.FillRectangle(fill, area);
                    graphics.DrawRectangle(borderPen, 0, 0,
                        Math.Max(0, comboBox.Width - 1), Math.Max(0, comboBox.Height - 1));
                    graphics.DrawLine(borderPen, area.Left, area.Top, area.Left, area.Bottom);
                    Point center = new Point(area.Left + area.Width / 2, area.Top + area.Height / 2 + 1);
                    Point[] points = new Point[]
                    {
                        new Point(center.X - 4, center.Y - 2),
                        new Point(center.X + 4, center.Y - 2),
                        new Point(center.X, center.Y + 2)
                    };
                    graphics.FillPolygon(arrowBrush, points);
                }
            }
        }

        private void modernLogButton_Click(object sender, EventArgs e)
        {
            modernLogVisible = !modernLogVisible;
            panelList.RowStyles[3].Height = modernLogVisible ? 132F : 0F;
            modernLogButton.Text = modernLogVisible ? "Ocultar actividad" : "Ver actividad";
            UpdateModernEmptyState();
        }

        private void ShowSettingsPage()
        {
            modernSettingsVisible = true;
            packageUpdatesVisible = false;
            otaUpdatesVisible = false;
            suspendChange = true;
            btnWinUpd.Checked = false;
            btnInstalled.Checked = false;
            btnHidden.Checked = false;
            btnHistory.Checked = false;
            suspendChange = false;
            if (modernSettingsButton != null)
                modernSettingsButton.Checked = true;
            if (modernPackageUpdatesButton != null)
                modernPackageUpdatesButton.Checked = false;
            if (modernOtaUpdatesButton != null)
                modernOtaUpdatesButton.Checked = false;
            UpdateModernPage();
            UpdateModernEmptyState();
        }

        private void ShowUpdatesPage()
        {
            modernSettingsVisible = false;
            packageUpdatesVisible = false;
            otaUpdatesVisible = false;
            if (modernSettingsButton != null)
                modernSettingsButton.Checked = false;
            if (modernPackageUpdatesButton != null)
                modernPackageUpdatesButton.Checked = false;
            if (modernOtaUpdatesButton != null)
                modernOtaUpdatesButton.Checked = false;
            UpdateModernPage();
            UpdateModernEmptyState();
        }

        private void UpdateModernPage()
        {
            foreach (CheckBox navigation in new[] { btnWinUpd, btnInstalled, btnHidden, btnHistory,
                modernPackageUpdatesButton, modernOtaUpdatesButton, modernSettingsButton })
                if (navigation != null)
                    navigation.Invalidate();
            if (modernPageTitle == null)
                return;

            if (modernSettingsVisible)
            {
                modernPageTitle.Text = "Configuración";
                modernPageSubtitle.Text = "Ajusta cómo WinSlim busca actualizaciones y controla el comportamiento de Windows Update.";
                if (modernUpdatePage != null)
                    modernUpdatePage.Visible = false;
                if (modernSettingsPage != null)
                {
                    modernSettingsPage.Visible = true;
                    modernSettingsPage.BringToFront();
                }
                if (modernPackageUpdatesPage != null)
                    modernPackageUpdatesPage.Visible = false;
                if (modernOtaUpdatesPage != null)
                    modernOtaUpdatesPage.Visible = false;
                return;
            }

            if (otaUpdatesVisible)
            {
                modernPageTitle.Text = "Actualizaciones de WinSlim (OTAs)";
                modernPageSubtitle.Text = "Consulta las OTAs publicadas en GitHub posteriores a la versión instalada.";
                if (modernUpdatePage != null) modernUpdatePage.Visible = false;
                if (modernSettingsPage != null) modernSettingsPage.Visible = false;
                if (modernPackageUpdatesPage != null) modernPackageUpdatesPage.Visible = false;
                if (modernOtaUpdatesPage != null) { modernOtaUpdatesPage.Visible = true; modernOtaUpdatesPage.BringToFront(); }
                return;
            }

            if (packageUpdatesVisible)
            {
                modernPageTitle.Text = "Actualizaciones de paquetes";
                modernPageSubtitle.Text = "Detecta y actualiza aplicaciones instaladas con WinGet, de forma independiente a Windows Update.";
                if (modernUpdatePage != null)
                    modernUpdatePage.Visible = false;
                if (modernSettingsPage != null)
                    modernSettingsPage.Visible = false;
                if (modernPackageUpdatesPage != null)
                {
                    modernPackageUpdatesPage.Visible = true;
                    modernPackageUpdatesPage.BringToFront();
                }
                if (modernOtaUpdatesPage != null)
                    modernOtaUpdatesPage.Visible = false;
                return;
            }

            if (modernSettingsPage != null)
                modernSettingsPage.Visible = false;
            if (modernPackageUpdatesPage != null)
                modernPackageUpdatesPage.Visible = false;
            if (modernOtaUpdatesPage != null)
                modernOtaUpdatesPage.Visible = false;
            if (modernUpdatePage != null)
            {
                modernUpdatePage.Visible = true;
                modernUpdatePage.BringToFront();
            }

            bool pending = CurrentList == UpdateLists.PendingUpdates;
            bool installed = CurrentList == UpdateLists.InstaledUpdates;
            bool hidden = CurrentList == UpdateLists.HiddenUpdates;

            if (pending)
            {
                modernPageTitle.Text = "Actualizaciones disponibles";
                modernPageSubtitle.Text = "Elige qué actualizaciones y controladores instalar. En WinSlim no instalamos nada sin tu permiso.";
            }
            else if (installed)
            {
                modernPageTitle.Text = "Actualizaciones instaladas";
                modernPageSubtitle.Text = "Consulta lo que ya está instalado y desinstala una actualización si fuera necesario.";
            }
            else if (hidden)
            {
                modernPageTitle.Text = "Actualizaciones ocultas";
                modernPageSubtitle.Text = "Estas actualizaciones no se instalarán. Puedes volver a mostrarlas cuando quieras.";
            }
            else
            {
                modernPageTitle.Text = "Historial de actualizaciones";
                modernPageSubtitle.Text = "Revisa el resultado de las instalaciones anteriores.";
            }

            btnInstall.Visible = pending;
            btnDownload.Visible = pending;
            btnHide.Visible = pending || hidden;
            btnHide.Text = hidden ? "Volver a mostrar" : "Ocultar";
            btnHide.Width = hidden ? 170 : 126;
            btnUnInstall.Visible = installed;
            btnGetLink.Visible = CurrentList != UpdateLists.UpdateHistory;
            chkAll.Visible = CurrentList != UpdateLists.UpdateHistory;
            modernActionHint.Visible = false;
            flowLayoutPanel1.Visible = true;
            btnSearch.Visible = true;

            if (modernSelectionGrid != null)
            {
                modernSelectionGrid.SetCellPosition(chkGrupe,
                    new TableLayoutPanelCellPosition(CurrentList == UpdateLists.UpdateHistory ? 0 : 1, 0));
                modernSelectionGrid.SetCellPosition(modernFilterSurface,
                    new TableLayoutPanelCellPosition(CurrentList == UpdateLists.UpdateHistory ? 1 : 2, 0));
                modernSelectionGrid.SetColumnSpan(modernFilterSurface, CurrentList == UpdateLists.UpdateHistory ? 2 : 1);
            }
            UpdateModernUpdateToolsVisibility();
        }

        private void UpdateModernSelectionSummary()
        {
            if (modernSelectionSummary == null)
                return;

            int count = GetCheckedItemCount();
            if (CurrentList == UpdateLists.UpdateHistory)
                modernSelectionSummary.Text = updateItems.Count + " registros";
            else if (count == 1)
                modernSelectionSummary.Text = "1 seleccionada";
            else
                modernSelectionSummary.Text = count + " seleccionadas";

            modernSelectionSummary.ForeColor = count > 0 ? UiSuccess : UiMuted;
        }

        private void UpdateModernEmptyState()
        {
            if (modernUpdateList == null)
                return;

            bool empty = updateItems.Count == 0 && !modernLogVisible
                && !modernSettingsVisible && !packageUpdatesVisible;
            if (!empty)
            {
                modernUpdateList.Invalidate();
                return;
            }

            switch (CurrentList)
            {
                case UpdateLists.PendingUpdates:
                    modernUpdateList.SetEmptyMessage("Todo está al día", "No se encontraron actualizaciones pendientes.");
                    break;
                case UpdateLists.InstaledUpdates:
                    modernUpdateList.SetEmptyMessage("No hay actualizaciones instaladas", "Las actualizaciones instaladas aparecerán aquí.");
                    break;
                case UpdateLists.HiddenUpdates:
                    modernUpdateList.SetEmptyMessage("No hay actualizaciones ocultas", "Las actualizaciones que ocultes aparecerán aquí.");
                    break;
                default:
                    modernUpdateList.SetEmptyMessage("El historial está vacío", "Todavía no hay actividad que mostrar.");
                    break;
            }
        }
    }
}
