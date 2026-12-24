using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using QRCoder;
using STS2Mobile.Launcher;
using STS2Mobile.Platform;

namespace STS2Mobile.FullGame;

/// <summary>
/// Presentation only: builds the launcher's controls, switches between screens and reports the player's actions.
/// Each screen has a navigation bar at the top, a scrolling page and an action dock at the bottom.
/// </summary>
public sealed partial class LauncherView
{
    private const int QrSize = 640;
    private const int WideQrSize = 860;
    private const int FormPadding = 32;
    private const int DockGap = 24;
    private const string CloseLabel = "Close app";
    private const float LogoHeight = 176;
    // The name under the app's icon, which whoever signs the app can change.
    private static readonly string AppName = NativeUi.AppDisplayName() ?? "STS2 Mobile";

    private readonly Control _root;
    private readonly ColorRect _backdrop;
    private readonly MarginContainer _frame;
    private readonly MarginContainer _navPad;
    private readonly MarginContainer _pagePad;
    private readonly MarginContainer _dockPad;
    private readonly Button _back;
    private readonly Label _backLabel;
    private readonly Control _backChevron;
    private readonly Label _navTitle;
    private readonly Button _navRight;
    private readonly Control _navRightIcon;
    private readonly ColorRect _navDivider;
    private readonly ColorRect _dockDivider;
    private readonly ScrollContainer _pageScroll;
    private readonly Control _scrollIndicator;
    private readonly VBoxContainer _page;
    private readonly Label _heading;
    private readonly PanelContainer _notice;
    private readonly Control _noticeIconHost;
    private readonly Label _noticeTitle;
    private readonly Label _noticeText;
    private readonly VBoxContainer _homeHero;
    private readonly ClimbRail _climb = new();
    private readonly PanelContainer _progressCard;
    private readonly Control _spinner;
    private readonly ProgressBar _bar;
    private readonly Label _percentLabel;
    private readonly Label _progressText;
    private readonly Label _progressNote;
    private readonly Label _status;
    private readonly PanelContainer _formCard;
    private readonly LauncherControls.LauncherField _accountField;
    private readonly LauncherControls.LauncherField _passwordField;
    private readonly LauncherControls.LauncherField _guardCodeField;
    private readonly LineEdit _account;
    private readonly LineEdit _password;
    private readonly LineEdit _guardCode;
    private readonly Label _formError;
    private readonly Button _formSubmit;
    private readonly PanelContainer _qrFrame;
    private readonly TextureRect _qr;
    private readonly VBoxContainer _rows;
    private readonly VBoxContainer _accountSection;
    private readonly VBoxContainer _dockWrap;
    private readonly HFlowContainer _dock;

    private readonly Button _useAccount;
    private readonly Button _useQr;
    private readonly Button _choiceFirst;
    private readonly Button _choiceSecond;
    private readonly Button _play;
    private readonly Button _playOnline;
    private readonly Button _signInAgain;
    private readonly Button _download;
    private readonly Button _chooseVersion;

    private readonly LauncherControls.LeadingIcon _choiceFirstLabel;
    private readonly LauncherControls.LeadingIcon _downloadLabel;
    private readonly LauncherControls.LeadingIcon[] _dockIcons;
    private readonly List<Button> _dynamicButtons = [];
    private readonly Control[] _switchable;
    private readonly EdgeSwipeDetector _edgeSwipe = new();
    private LauncherChoiceTone _choiceFirstTone = LauncherChoiceTone.Primary;
    private bool _hasLargeTitle;
    private bool _wide;
    private string _compactNavTitle = AppName;
    private string _restingNavTitle = AppName;
    private float _leftSafeInset;
    private int _bottomInset;
    private Tween? _indicatorFade;
    private (int Left, int Right, int Top, int Bottom, int Side)? _appliedMargins;
    private int _screenGeneration;
    private string? _lastLogged;
    private Notice? _currentNotice;
    private Action? _lastDynamicRebuild;
    private bool _refreshingTheme;
    private int? _themeRefreshScroll;
    private readonly Queue<string> _autoTap = new((OS.GetEnvironment("STS2_AUTO_TAP") ?? "").Split('|', StringSplitOptions.RemoveEmptyEntries));

    public event Action<string, string>? PasswordSignInRequested;
    public event Action? QrSignInRequested;
    public event Action<string>? GuardCodeSubmitted;
    public event Action? BackRequested;
    private event Action<bool>? ChoiceMade;
    public event Action? PlayRequested;
    public event Action? PlayOnlineRequested;
    public event Action? ManageRequested;
    public event Action? ModsToggleRequested;
    public event Action? DeleteRequested;
    public event Action? SignInAgainRequested;
    public event Action? AccountRequested;
    public event Action? TokenLockRequested;
#pragma warning disable CS0067 // Nothing raises it now that Play and Play Online make the choice; Launcher still listens.
    public event Action? SteamMultiplayerToggled;
#pragma warning restore CS0067
    public event Action? SignOutRequested;
    public event Action? CloudSavesRequested;
    public event Action? CloudGetRequested;
    public event Action<bool>? DownloadRequested;

    public SetupStep? Step { get; set; }

    public int ScrollPosition => _pageScroll.ScrollVertical;

    internal VBoxContainer PageContent => _page;

    public bool CanGoBack => _root.Visible && _back.Visible;

    public LauncherView(Control root)
    {
        _root = root;
        MeasureScreen();
        root.Theme = LauncherTheme.Create();
        _backdrop = new ColorRect { Color = LauncherTheme.Canvas, AnchorRight = 1, AnchorBottom = 1, MouseFilter = Control.MouseFilterEnum.Ignore };
        root.AddChild(_backdrop);

        _frame = new MarginContainer { AnchorRight = 1, AnchorBottom = 1 };
        root.AddChild(_frame);

        var shell = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        shell.AddThemeConstantOverride("separation", 0);
        _frame.AddChild(shell);

        var navBar = new HBoxContainer { CustomMinimumSize = new Vector2(0, LauncherTheme.MinTouchTarget), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        navBar.AddThemeConstantOverride("separation", 12);
        var leftSlot = new Control { CustomMinimumSize = new Vector2(220, LauncherTheme.MinTouchTarget), MouseFilter = Control.MouseFilterEnum.Pass };
        leftSlot.AddChild(LauncherControls.MakeBackButton(() => BackRequested?.Invoke(), out _back, out _backLabel, out _backChevron));
        navBar.AddChild(leftSlot);

        _navTitle = LauncherTheme.Text(AppName, LauncherTheme.BodyStrong, LauncherTheme.NavTitleSize, LauncherTheme.Ink);
        _navTitle.HorizontalAlignment = HorizontalAlignment.Center;
        _navTitle.VerticalAlignment = VerticalAlignment.Center;
        _navTitle.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _navTitle.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        navBar.AddChild(_navTitle);

        var rightSlot = new HBoxContainer { CustomMinimumSize = new Vector2(220, LauncherTheme.MinTouchTarget), Alignment = BoxContainer.AlignmentMode.End };
        _navRight = LauncherControls.MakeNavIconButton("About", LauncherIconKind.About, () => AboutRequested?.Invoke(), out _navRightIcon);
        _navRight.Visible = false;
        rightSlot.AddChild(_navRight);
        navBar.AddChild(rightSlot);

        // Each part of the page centers its own content, so the page scrolls from the screen's edges and the dividers reach them.
        _navPad = new MarginContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _navPad.AddChild(navBar);
        shell.AddChild(_navPad);
        _navDivider = new ColorRect { Color = Colors.Transparent, CustomMinimumSize = new Vector2(0, 2), MouseFilter = Control.MouseFilterEnum.Ignore };
        shell.AddChild(_navDivider);

        // Scrolls on every screen, so content is not cut off on shorter iPhones.
        _pageScroll = new ScrollContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            VerticalScrollMode = ScrollContainer.ScrollMode.ShowNever,
            ScrollDeadzone = 24,
        };
        _pageScroll.ScrollStarted += CancelPressedScrollButtons;
        var pageArea = new MarginContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        pageArea.AddChild(_pageScroll);
        _scrollIndicator = new Control { MouseFilter = Control.MouseFilterEnum.Ignore, Modulate = Colors.Transparent };
        _scrollIndicator.Draw += DrawScrollIndicator;
        pageArea.AddChild(_scrollIndicator);
        shell.AddChild(pageArea);

        _pagePad = new MarginContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Pass };
        _pagePad.AddThemeConstantOverride("margin_top", 16);
        _pageScroll.AddChild(_pagePad);

        _page = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _page.AddThemeConstantOverride("separation", 40);
        _pagePad.AddChild(_page);

        _heading = LauncherTheme.Text("", LauncherTheme.Heading, LauncherTheme.LargeTitleSize, LauncherTheme.Ink);
        _heading.AutowrapMode = TextServer.AutowrapMode.WordSmart;

        _notice = new PanelContainer { Visible = false, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Pass };
        var noticeRow = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        noticeRow.AddThemeConstantOverride("separation", 24);
        _noticeIconHost = new MarginContainer { SizeFlagsVertical = Control.SizeFlags.ShrinkBegin, MouseFilter = Control.MouseFilterEnum.Ignore };
        noticeRow.AddChild(_noticeIconHost);
        var noticeLines = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore };
        noticeLines.AddThemeConstantOverride("separation", 6);
        _noticeTitle = LauncherTheme.Text("", LauncherTheme.BodyStrong, LauncherTheme.RowTitleSize, LauncherTheme.Ink);
        _noticeTitle.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _noticeText = LauncherTheme.Text("", LauncherTheme.Body, LauncherTheme.SmallSize, LauncherTheme.InkSecondary);
        _noticeText.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _noticeText.AddThemeConstantOverride("line_spacing", 6);
        noticeLines.AddChild(_noticeTitle);
        noticeLines.AddChild(_noticeText);
        noticeRow.AddChild(noticeLines);
        _notice.AddChild(noticeRow);

        _homeHero = new VBoxContainer { Visible = false, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _homeHero.AddThemeConstantOverride("separation", 12);

        var progressBox = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        progressBox.AddThemeConstantOverride("separation", 30);
        var progressHeader = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        progressHeader.AddThemeConstantOverride("separation", 24);
        _spinner = LauncherControls.MakeSpinner(64);
        progressHeader.AddChild(_spinner);
        _progressText = LauncherTheme.Text("", LauncherTheme.Body, LauncherTheme.BodySize, LauncherTheme.Ink);
        _progressText.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _progressText.AddThemeConstantOverride("line_spacing", 8);
        _progressNote = LauncherTheme.Text("", LauncherTheme.Body, LauncherTheme.SmallSize, LauncherTheme.InkSecondary);
        _progressNote.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _progressNote.AddThemeConstantOverride("line_spacing", 6);
        var progressLines = new VBoxContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        progressLines.AddThemeConstantOverride("separation", 6);
        progressLines.AddChild(_progressText);
        progressLines.AddChild(_progressNote);
        progressHeader.AddChild(progressLines);
        _percentLabel = LauncherTheme.Text("", LauncherTheme.Figures, LauncherTheme.BodySize, LauncherTheme.InkSecondary);
        _percentLabel.CustomMinimumSize = new Vector2(140f, 0f);
        _percentLabel.HorizontalAlignment = HorizontalAlignment.Right;
        _percentLabel.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
        progressHeader.AddChild(_percentLabel);
        progressBox.AddChild(progressHeader);
        _bar = new ProgressBar { MaxValue = 1, Step = 0.001, ShowPercentage = false, CustomMinimumSize = new Vector2(0, LauncherTheme.ProgressBarHeight), MouseFilter = Control.MouseFilterEnum.Ignore };
        progressBox.AddChild(_bar);
        _progressCard = LauncherControls.Card(progressBox);
        _progressCard.Visible = false;

        _status = LauncherTheme.Text("", LauncherTheme.Body, LauncherTheme.BodySize, LauncherTheme.InkSecondary);
        _status.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _status.AddThemeConstantOverride("line_spacing", 10);

        _accountField = new LauncherControls.LauncherField("Steam account name", LineEdit.VirtualKeyboardTypeEnum.Default, secret: false, () => LauncherTheme.SubSurface);
        _passwordField = new LauncherControls.LauncherField("Password", LineEdit.VirtualKeyboardTypeEnum.Password, secret: true, () => LauncherTheme.SubSurface, trimOnPaste: false);
        _guardCodeField = new LauncherControls.LauncherField("Steam Guard code", LineEdit.VirtualKeyboardTypeEnum.Default, secret: false, () => LauncherTheme.SubSurface);
        _account = _accountField.Input;
        _password = _passwordField.Input;
        _guardCode = _guardCodeField.Input;
        _accountField.Changed += OnFormInputChanged;
        _passwordField.Changed += OnFormInputChanged;
        _guardCodeField.Changed += OnFormInputChanged;
        _formError = LauncherTheme.Text("", LauncherTheme.Body, LauncherTheme.CaptionSize, LauncherTheme.DestructiveText);
        _formError.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _formError.Visible = false;
        _formSubmit = LauncherTheme.MakeButton("", LauncherTheme.PrimaryButton, () =>
        {
            if (_guardCodeField.Root.Visible) SubmitGuardCode();
            else SubmitCredentials();
        });
        _account.TextSubmitted += _ => _password.GrabFocus();
        _password.TextSubmitted += _ => SubmitCredentials();
        _guardCode.TextSubmitted += _ => SubmitGuardCode();

        var formBox = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        formBox.AddThemeConstantOverride("separation", 20);
        formBox.AddChild(_accountField.Root);
        formBox.AddChild(_passwordField.Root);
        formBox.AddChild(_guardCodeField.Root);
        formBox.AddChild(_formError);
        formBox.AddChild(_formSubmit);
        _formCard = LauncherControls.Card(formBox, FormPadding, FormPadding);
        _formCard.Visible = false;

        _qr = new TextureRect
        {
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        // Scanners need the light margin around the code to find it, which the image brings.
        _qrFrame = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter, Visible = false, MouseFilter = Control.MouseFilterEnum.Pass };
        _qrFrame.AddThemeStyleboxOverride("panel", LauncherTheme.Box(Colors.White, Colors.Transparent, 0, LauncherTheme.CardRadius, 20, 20));
        _qrFrame.AddChild(_qr);

        _rows = new VBoxContainer { Visible = false, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _rows.AddThemeConstantOverride("separation", LauncherTheme.SectionGap);

        _accountSection = new VBoxContainer { Visible = false, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _accountSection.AddThemeConstantOverride("separation", LauncherTheme.SectionGap);

        _dockWrap = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _dockWrap.AddThemeConstantOverride("separation", 0);
        _dockDivider = new ColorRect { Color = Colors.Transparent, CustomMinimumSize = new Vector2(0, 2), MouseFilter = Control.MouseFilterEnum.Ignore };
        _dockWrap.AddChild(_dockDivider);
        _dockPad = new MarginContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _dockPad.AddThemeConstantOverride("margin_top", 24);
        // Two buttons to a row where the page is wide, one where it is not (LayOutDock).
        _dock = new HFlowContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, Alignment = FlowContainer.AlignmentMode.Center };
        _dock.AddThemeConstantOverride("h_separation", DockGap);
        _dock.AddThemeConstantOverride("v_separation", 18);
        _dockPad.AddChild(_dock);
        _dockWrap.AddChild(_dockPad);
        shell.AddChild(_dockWrap);

        _play = MakePrimaryAction("Play", () => PlayRequested?.Invoke());
        _playOnline = MakeSecondaryAction("Play Online", () => PlayOnlineRequested?.Invoke());
        _playOnline.ThemeTypeVariation = LauncherTheme.TintedButton;
        _download = MakePrimaryAction("", () => DownloadRequested?.Invoke(true));
        _useAccount = MakePrimaryAction("Sign in with Steam", () => ShowCredentials());
        _useQr = MakeSecondaryAction("Scan QR code", () => QrSignInRequested?.Invoke());
        _choiceFirst = LauncherTheme.MakeButton("", LauncherTheme.PrimaryButton, () =>
        {
            if (_choiceFirstTone == LauncherChoiceTone.Primary) DeviceHaptics.PrimaryTap();
            else DeviceHaptics.Warning();
            ChoiceMade?.Invoke(true);
        });
        _choiceSecond = MakeSecondaryAction("", () => ChoiceMade?.Invoke(false));
        _chooseVersion = MakeSecondaryAction("Choose a version", () => DownloadRequested?.Invoke(false));
        _signInAgain = MakeSecondaryAction("Sign in again", () => SignInAgainRequested?.Invoke());
        _choiceFirstLabel = new(_choiceFirst, null, () => LauncherTheme.OnAccent);
        _downloadLabel = new(_download, null, () => LauncherTheme.OnAccent);
        _dockIcons =
        [
            new(_play, LauncherIconKind.Play, () => LauncherTheme.OnAccent),
            new(_playOnline, LauncherIconKind.Multiplayer, () => LauncherTheme.Accent),
            new(_useAccount, LauncherIconKind.Account, () => LauncherTheme.OnAccent),
            new(_useQr, LauncherIconKind.QrCode, () => LauncherTheme.Ink),
            _choiceFirstLabel, _downloadLabel,
        ];

        foreach (Button button in new[] { _play, _playOnline, _download, _useAccount, _useQr, _choiceFirst, _choiceSecond, _chooseVersion, _signInAgain })
        {
            button.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            _dock.AddChild(button);
        }

        foreach (Control control in new Control[] { _heading, _notice, _homeHero, _climb.Control, _progressCard, _status, _formCard, _qrFrame, _rows, _accountSection })
            _page.AddChild(control);

        Control[] choice = CreateChoiceControls(_page);
        Control[] version = CreateVersionControls(_page, _dock);
        Control[] mods = CreateModControls(_page, _dock);
        Control[] workshop = CreateWorkshopControls(_page, _dock);
        Control[] settings = CreateSettingsControls(_page);
        Control[] tools = CreateToolsControls(_page, _dock);
        Control[] cloud = CreateCloudControls(_page);
        Control[] backups = CreateBackupControls(_page, _dock);

        _switchable =
        [
            _back, _navRight, _heading, _homeHero, _progressCard, _formCard, _accountField.Root, _passwordField.Root, _guardCodeField.Root, _formSubmit,
            _qrFrame, _rows, _accountSection, _play, _playOnline, _download, _useAccount, _useQr, _choiceFirst, _choiceSecond,
            _chooseVersion, _signInAgain,
            .. choice, .. version, .. mods, .. workshop, .. settings, .. tools, .. cloud, .. backups,
        ];

        // The bars read each other, so they listen once all are here.
        var scrollBar = _pageScroll.GetVScrollBar();
        scrollBar.ValueChanged += _ =>
        {
            UpdateNavChrome();
            FlashScrollIndicator();
        };
        scrollBar.Changed += UpdateNavChrome;
        root.GetViewport().SizeChanged += FitToScreen;
        FitToScreen();
        Callable.From(FitToScreen).CallDeferred();
    }

    public void ShowEntry(EntryScreen screen, bool canGoBack = false)
    {
        var visible = new List<Control>();
        _dynamicButtons.Clear();
        switch (screen.Kind)
        {
            case EntryKind.SignIn:
                visible.AddRange([_useAccount, _useQr, _navRight]);
                break;
            case EntryKind.GetGame:
                _downloadLabel.Show(screen.PrimaryAction, LauncherIconKind.OfflineReady);
                visible.AddRange([_download, _navRight]);
                break;
            default:
                BuildHomeHero(screen);
                BuildHomeSections(screen.Rows);
                visible.Add(_homeHero);
                visible.Add(_rows);
                visible.Add(_play);
                if (screen.SteamMultiplayer.HasValue) visible.Add(_playOnline);
                break;
        }
        if (screen.Kind == EntryKind.GetGame && screen.OfferGameVersion) visible.Add(_chooseVersion);
        if (screen.OfferSignInAgain) visible.Add(_signInAgain);
        if (canGoBack) visible.Add(_back);

        // Home's own title carries the name and the readiness line, so neither the navigation bar nor the status repeats them.
        bool isHome = screen.Kind == EntryKind.Home;
        string statusText = isHome && !screen.OfferSignInAgain ? "" : screen.Status;
        Show(isHome ? null : screen.Heading, statusText, form: false, navTitle: screen.Heading, visible: visible.ToArray(), home: isHome);
        if (isHome) _lastDynamicRebuild = () => ShowEntry(screen, canGoBack);
    }

    public void RefreshTheme(bool rebuildCurrentScreen = true)
    {
        _root.Theme = LauncherTheme.Create();
        _backdrop.Color = LauncherTheme.Canvas;
        UpdateNavChrome();
        _navTitle.AddThemeColorOverride("font_color", LauncherTheme.Ink);
        _backLabel.AddThemeColorOverride("font_color", LauncherTheme.Accent);
        _backChevron.QueueRedraw();
        _heading.AddThemeColorOverride("font_color", LauncherTheme.Ink);
        _progressCard.AddThemeStyleboxOverride("panel", LauncherTheme.CardBox());
        _progressText.AddThemeColorOverride("font_color", LauncherTheme.Ink);
        _progressNote.AddThemeColorOverride("font_color", LauncherTheme.InkSecondary);
        _percentLabel.AddThemeColorOverride("font_color", LauncherTheme.InkSecondary);
        _spinner.QueueRedraw();
        _status.AddThemeColorOverride("font_color", LauncherTheme.InkSecondary);
        _formCard.AddThemeStyleboxOverride("panel", LauncherTheme.CardBox(FormPadding, FormPadding));
        _formError.AddThemeColorOverride("font_color", LauncherTheme.DestructiveText);
        _accountField.ApplyTheme();
        _passwordField.ApplyTheme();
        _guardCodeField.ApplyTheme();
        _workshopField.ApplyTheme();
        _cloudTable.AddThemeStyleboxOverride("panel", LauncherTheme.CardBox());
        _cloudSame.AddThemeColorOverride("font_color", LauncherTheme.InkSecondary);
        _navRightIcon.QueueRedraw();
        foreach (var icon in _dockIcons) icon.ApplyTheme();
        _climb.ApplyTheme();
        ApplyNoticeStyle(_currentNotice);
        if (!rebuildCurrentScreen || _lastDynamicRebuild is not { } rebuild) return;
        _refreshingTheme = true;
        _themeRefreshScroll = ScrollPosition;
        try
        {
            rebuild();
        }
        finally
        {
            _refreshingTheme = false;
            _themeRefreshScroll = null;
        }
    }

    public void ShowStart(string status, bool canGoBack = false)
    {
        _dynamicButtons.Clear();
        if (canGoBack) Show("Sign in to Steam", status, form: false, navTitle: "Sign in", visible: [_useAccount, _useQr, _back]);
        else Show("Sign in to Steam", status, form: false, navTitle: AppName, visible: [_useAccount, _useQr, _navRight]);
    }

    public void ShowAccount(string account, bool lockToken, bool tokenLocked)
    {
        _dynamicButtons.Clear();
        ClearChildren(_accountSection);
        string device = LauncherTheme.DeviceNoun();

        var identity = LauncherControls.Section(null, out var idRows,
            $"Your sign-in is kept encrypted under a key in this {device}'s Keychain. Your password is not saved.");
        var idPad = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        foreach (string side in new[] { "margin_left", "margin_top", "margin_right", "margin_bottom" })
            idPad.AddThemeConstantOverride(side, LauncherTheme.CardPadding);
        var idRow = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        idRow.AddThemeConstantOverride("separation", 30);
        idRow.AddChild(LauncherIcons.Make(LauncherIconKind.Account, 128, LauncherTheme.InkTertiary));
        var name = LauncherTheme.Text(account, LauncherTheme.BodyStrong, LauncherTheme.CardTitleSize, LauncherTheme.Ink);
        name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        idRow.AddChild(name);
        idPad.AddChild(idRow);
        idRows.AddChild(idPad);
        _accountSection.AddChild(identity);

        var security = LauncherControls.Section(null, out var secRows, SteamAccount.Describe(lockToken, tokenLocked, device));
        secRows.AddChild(LauncherControls.MakeToggleRow(
            SteamAccount.LockButton(lockToken),
            "Face ID or passcode lock",
            lockToken && !tokenLocked ? $"No passcode set on this {device}" : null,
            lockToken && tokenLocked,
            LauncherIconKind.FaceId,
            () => TokenLockRequested?.Invoke(),
            out var lockBtn));
        _dynamicButtons.Add(lockBtn);
        _accountSection.AddChild(security);

        var actionsGroup = LauncherControls.Section(null, out var actRows,
            $"Switching accounts keeps the game, and each account's saves stay separate. Signing out revokes this {device}'s Steam token.");
        actRows.AddChild(LauncherControls.MakeGroupedRow(
            "Sign in again", "Switch Steam account", null, null, null,
            LauncherIconKind.Refresh, null, disclosure: true, destructive: false,
            () => SignInAgainRequested?.Invoke(),
            out var switchBtn));
        actRows.AddChild(LauncherControls.InsetDivider(LauncherControls.IconTextInset));
        actRows.AddChild(LauncherControls.MakeGroupedRow(
            SignOut.ButtonLabel, "Sign out", null, null, null,
            LauncherIconKind.SignOut, null, disclosure: false, destructive: true,
            () => SignOutRequested?.Invoke(),
            out var signOutBtn));
        _dynamicButtons.Add(switchBtn);
        _dynamicButtons.Add(signOutBtn);
        _accountSection.AddChild(actionsGroup);

        Show(null, "", form: false, navTitle: SignOut.Heading, visible: [_accountSection, _back]);
        _lastDynamicRebuild = () => ShowAccount(account, lockToken, tokenLocked);
    }

    public void ShowProgress(string status, double fraction, bool canGoBack = false)
    {
        _dynamicButtons.Clear();
        bool measured = fraction >= 0;
        // The first line is what is happening now, and the rest is what to know about it.
        string[] lines = status.Split('\n', 2);
        _progressText.Text = lines[0];
        _progressNote.Text = lines.Length > 1 ? lines[1] : "";
        _progressNote.Visible = lines.Length > 1;
        _spinner.Visible = !measured;
        _bar.Visible = measured;
        _percentLabel.Visible = measured;
        if (measured)
        {
            double clamped = Math.Clamp(fraction, 0.0, 1.0);
            _bar.Indeterminate = false;
            _bar.Value = clamped;
            _percentLabel.Text = $"{(int)Math.Round(clamped * 100)}%";
        }
        var visible = new List<Control> { _progressCard };
        if (canGoBack) visible.Add(_back);
        string? heading = StepHeading();
        Show(heading, "", form: false, navTitle: heading ?? AppName, visible: visible.ToArray(), logOverride: status);
    }

    public void ShowOverEngine(string status, double fraction)
    {
        ShowProgress(status, fraction);
        SetupOverlay.Show(StepLine(), StepHeading() ?? AppName, status, (float)fraction, null);
    }

    public void ShowReopen(string status)
    {
        string heading = StepHeading() ?? "Reopen the app";
        _dynamicButtons.Clear();
        SetNotice(null);
        Show(heading, status, form: false, navTitle: heading);
        SetupOverlay.Show(StepLine(), heading, status, -1, CloseLabel);
        if (_autoTap.Count == 0 || _autoTap.Peek() != CloseLabel) return;
        GD.Print("Auto tap: ", _autoTap.Dequeue());
        SetupOverlay.Press();
    }

    public void ShowCredentials(string status = "Your password is sent only to Steam, encrypted. It is not stored.")
    {
        _dynamicButtons.Clear();
        _formSubmit.Text = "Sign in";
        ClearFormError();
        _passwordField.ResetSecret();
        _passwordField.SetText("");
        _accountField.SyncAccessories();
        Show("Sign in to Steam", status, form: true, navTitle: "Sign in", visible: [_formCard, _accountField.Root, _passwordField.Root, _formSubmit, _back]);
        SyncFormSubmit();
        (_account.Text.Length == 0 ? _account : _password).GrabFocus();
    }

    public void ShowWorking(string status, bool canGoBack = false) => ShowProgress(status, -1, canGoBack);

    public void ShowGuardCode(string status)
    {
        _dynamicButtons.Clear();
        _formSubmit.Text = "Continue";
        ClearFormError();
        _guardCodeField.SetText("");
        Show("Steam Guard", status, form: true, navTitle: "Steam Guard", visible: [_formCard, _guardCodeField.Root, _formSubmit, _back]);
        SyncFormSubmit();
        _guardCode.GrabFocus();
    }

    public void ShowQr(Image code, string status)
    {
        _dynamicButtons.Clear();
        _qr.Texture = ImageTexture.CreateFromImage(code);
        // Every square of the code covers the same whole number of pixels, so its edges stay sharp.
        float side = _wide ? WideQrSize : QrSize, pixels = LauncherIcons.PixelsPerUnit;
        side = MathF.Max(1, MathF.Floor(side * pixels / code.GetWidth())) * code.GetWidth() / pixels;
        _qr.CustomMinimumSize = new Vector2(side, side);
        Show("Scan with Steam", status, form: false, navTitle: "QR sign-in", visible: [_qrFrame, _back]);
    }

    public void ShowFatal(string status)
    {
        _dynamicButtons.Clear();
        Show(StepHeading(), status, form: false, navTitle: StepHeading() ?? AppName);
    }

    public void Hide()
    {
        ReleaseKeyboard();
        _root.Visible = false;
    }

    public static Image RenderChallenge(string challenge)
    {
        using var data = QRCodeGenerator.GenerateQrCode(challenge, QRCodeGenerator.ECCLevel.M);
        int size = data.ModuleMatrix.Count;
        var image = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                image.SetPixel(x, y, data.ModuleMatrix[y][x] ? Colors.Black : Colors.White);
        return image;
    }

    public void SetNotice(Notice? notice)
    {
        _currentNotice = notice;
        ApplyNoticeStyle(notice);
        if (notice == null) return;
        if (notice.Succeeded) DeviceHaptics.Success();
        else DeviceHaptics.Error();
        GD.Print($"Notice ({(notice.Succeeded ? "done" : "failed")}): {notice.Title}: {notice.Text.ReplaceLineEndings(" ")}");
    }

    private void ApplyNoticeStyle(Notice? notice)
    {
        _notice.Visible = notice != null;
        if (notice == null) return;
        _notice.AddThemeStyleboxOverride("panel", LauncherTheme.CardBox(padY: 32));
        ClearChildren(_noticeIconHost);
        _noticeIconHost.AddChild(LauncherIcons.Make(notice.Succeeded ? LauncherIconKind.Check : LauncherIconKind.Error, 58,
            notice.Succeeded ? LauncherTheme.Success : LauncherTheme.Destructive, stroke: 4.5f));
        _noticeTitle.Text = notice.Title;
        _noticeTitle.AddThemeColorOverride("font_color", LauncherTheme.Ink);
        _noticeText.Text = notice.Text;
        _noticeText.AddThemeColorOverride("font_color", LauncherTheme.InkSecondary);
    }

    public void HandleEdgeSwipe(InputEvent @event)
    {
        if (!CanGoBack)
        {
            _edgeSwipe.Reset();
            return;
        }
        if (@event is InputEventScreenTouch touch)
        {
            if (touch.Pressed)
            {
                _edgeSwipe.OnTouchDown(touch.Index, touch.Position.X, touch.Position.Y, _leftSafeInset);
            }
            else if (_edgeSwipe.OnTouchUp(touch.Index, touch.Position.X, touch.Position.Y))
            {
                DeviceHaptics.LightTap();
                BackRequested?.Invoke();
                _root.GetViewport().SetInputAsHandled();
            }
        }
        else if (@event is InputEventScreenDrag drag)
        {
            _edgeSwipe.OnDrag(drag.Index, drag.Position.X, drag.Position.Y);
        }
    }

    private void Show(string? heading, string status, bool form, string? navTitle = null, Control[]? visible = null, string? logOverride = null, int? preserveScroll = null,
        bool home = false)
    {
        visible ??= [];
        _lastDynamicRebuild = null;
        int generation = ++_screenGeneration;
        if (!_refreshingTheme)
        {
            _edgeSwipe.Reset();
            ReleaseKeyboard();
        }
        _heading.Text = heading ?? "";
        _status.Text = status;
        foreach (Control control in _switchable) control.Visible = Array.IndexOf(visible, control) >= 0;

        _heading.Visible = !string.IsNullOrEmpty(heading);
        _hasLargeTitle = home || _heading.Visible;
        _compactNavTitle = navTitle ?? AppName;
        // At rest the title is on the page itself, so the bar names the app only before sign-in and a game, where nothing else does.
        _restingNavTitle = home || _back.Visible ? "" : AppName;
        _status.Visible = status.Length > 0;
        if (!_qrFrame.Visible) _qr.Texture = null;
        // The code is all there is on its screen, so it sits in the middle with its words over it.
        var centred = _qrFrame.Visible ? HorizontalAlignment.Center : HorizontalAlignment.Left;
        _heading.HorizontalAlignment = _status.HorizontalAlignment = centred;
        _page.Alignment = _qrFrame.Visible ? BoxContainer.AlignmentMode.Center : BoxContainer.AlignmentMode.Begin;

        // A form keeps its submit button in _formCard, so the dock stays hidden there.
        bool anyDock = false;
        foreach (Node child in _dock.GetChildren())
            if (child is Control ctrl && ctrl.Visible) { anyDock = true; break; }
        _dockWrap.Visible = !form && anyDock;
        PadPageBottom();

        int effectiveScroll = _themeRefreshScroll ?? preserveScroll ?? 0;
        int targetScroll = effectiveScroll > 0 ? effectiveScroll : 0;
        _pageScroll.ScrollVertical = targetScroll;
        UpdateNavChrome();
        if (targetScroll > 0)
        {
            Callable.From(() =>
            {
                if (_screenGeneration != generation) return;
                _pageScroll.ScrollVertical = targetScroll;
                UpdateNavChrome();
            }).CallDeferred();
        }
        DrawSteps(!form && !_qrFrame.Visible ? Step : null);

        if (_refreshingTheme) return;
        var buttons = new List<Button>();
        buttons.AddRange(_dynamicButtons);
        buttons.AddRange(visible.OfType<Button>());
        string logged = logOverride ?? status;
        if ((!_bar.Visible || _bar.Indeterminate) && logged != _lastLogged)
            GD.Print($"Screen [{Step?.ToString() ?? "-"}]: {logged.ReplaceLineEndings(" ")} | {string.Join(", ", buttons.Select(button => button.Text))}");
        _lastLogged = logged;
        PressAutoTap(buttons);
    }

    private void UpdateNavChrome()
    {
        var bar = _pageScroll.GetVScrollBar();
        _navDivider.Color = bar.Value > 4 ? LauncherTheme.Separator : Colors.Transparent;
        _dockDivider.Color = bar.Value + bar.Page < bar.MaxValue - 4 ? LauncherTheme.Separator : Colors.Transparent;
        _navTitle.Text = _hasLargeTitle && _pageScroll.ScrollVertical <= 96 ? _restingNavTitle : _compactNavTitle;
    }

    /// <summary>Shows the scroll position at the screen's edge while the page moves, as iOS does.</summary>
    private void FlashScrollIndicator()
    {
        if (!_scrollIndicator.IsInsideTree()) return;
        _indicatorFade?.Kill();
        _scrollIndicator.Modulate = Colors.White;
        _scrollIndicator.QueueRedraw();
        _indicatorFade = _scrollIndicator.CreateTween();
        _indicatorFade.TweenInterval(0.7);
        _indicatorFade.TweenProperty(_scrollIndicator, "modulate", Colors.Transparent, 0.25);
    }

    private void DrawScrollIndicator()
    {
        const float width = 8, edge = 10;
        var bar = _pageScroll.GetVScrollBar();
        if (bar.MaxValue <= bar.Page) return;
        float track = _scrollIndicator.Size.Y - edge * 2;
        float length = MathF.Max(80, track * (float)(bar.Page / bar.MaxValue));
        float top = edge + (track - length) * (float)Math.Clamp(bar.Value / (bar.MaxValue - bar.Page), 0, 1);
        _scrollIndicator.DrawStyleBox(LauncherTheme.Box(LauncherTheme.InkTertiary, Colors.Transparent, 0, (int)(width / 2), 0, 0),
            new Rect2(_scrollIndicator.Size.X - edge - width, top, width, length));
    }

    private void BuildHomeHero(EntryScreen screen)
    {
        ClearChildren(_homeHero);
        if (Logo.Value is { } logo)
        {
            _homeHero.AddChild(new TextureRect
            {
                Texture = logo,
                CustomMinimumSize = new Vector2(LogoHeight * logo.GetWidth() / logo.GetHeight(), LogoHeight),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
                SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin,
                MouseFilter = Control.MouseFilterEnum.Ignore,
                AccessibilityName = screen.Heading,
            });
        }
        else
        {
            var title = LauncherTheme.Text(screen.Heading, LauncherTheme.Heading, LauncherTheme.LargeTitleSize, LauncherTheme.Ink);
            title.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            _homeHero.AddChild(title);
        }

        var line = new HFlowContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        line.AddThemeConstantOverride("h_separation", 28);
        line.AddThemeConstantOverride("v_separation", 0);
        _homeHero.AddChild(line);

        bool offline = screen.Status.Contains("offline", StringComparison.OrdinalIgnoreCase);
        var ready = new HBoxContainer { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, MouseFilter = Control.MouseFilterEnum.Ignore };
        ready.AddThemeConstantOverride("separation", 12);
        ready.AddChild(LauncherIcons.Make(offline ? LauncherIconKind.OfflineReady : LauncherIconKind.Check, 48, LauncherTheme.InkSecondary));
        ready.AddChild(LauncherTheme.Text(offline ? "Offline ready" : "Installed", LauncherTheme.Body, LauncherTheme.SmallSize, LauncherTheme.InkSecondary));
        line.AddChild(ready);

        // A pill only for what the player can act on, and it opens the screen for it.
        void AddPill(string row, Func<string, string?> label)
        {
            if (screen.Rows.FirstOrDefault(r => r.Label == row) is not { } known || label(known.Value) is not { } text) return;
            line.AddChild(LauncherControls.MakeActionPillButton(text, text, LauncherTheme.AccentFill, LauncherTheme.Accent, icon: null, expandFill: false,
                () => OpenRow(row), out var button, slim: true));
            _dynamicButtons.Add(button);
        }
        AddPill(EntryScreen.GameVersionRow, value => value == UpdateAvailable ? value : null);
        AddPill(EntryScreen.ModsRow, value => ModsPending(value) ? "Mods pending" : null);
        AddPill(EntryScreen.ToolsRow, value => value.Length > 0 ? value : null);
    }

    /// <summary>
    /// A logo whoever signs the app put in it as <c>Branding/logo.png</c>, or null. This project has none, and the name is set in type instead.
    /// </summary>
    private static readonly Lazy<ImageTexture?> Logo = new(() =>
    {
        string? path = NativeUi.BundleResourcePath("Branding/logo.png");
        // For looking at the screen on a computer.
        if (path == null && !OperatingSystem.IsIOS() && OS.GetEnvironment("STS2_BRANDING_LOGO") is { Length: > 0 } local) path = local;
        if (path == null || Image.LoadFromFile(path) is not { } image || image.IsEmpty()) return null;
        image.GenerateMipmaps();
        return ImageTexture.CreateFromImage(image);
    });

    private const string UpdateAvailable = "Update available";

    private static bool ModsPending(string value) => value.StartsWith("Changes", StringComparison.Ordinal);

    private void BuildHomeSections(IReadOnlyList<HomeRow> rows)
    {
        ClearChildren(_rows);
        var byLabel = rows.ToDictionary(row => row.Label, StringComparer.Ordinal);
        AddHomeGroup([EntryScreen.GameVersionRow, EntryScreen.CloudSavesRow, EntryScreen.ModsRow], byLabel);
        AddHomeGroup([EntryScreen.SettingsRow, EntryScreen.AccountRow, EntryScreen.ToolsRow, EntryScreen.AboutRow], byLabel);
    }

    private void AddHomeGroup(string[] labels, Dictionary<string, HomeRow> byLabel)
    {
        var items = labels.Where(byLabel.ContainsKey).Select(label => byLabel[label]).ToList();
        if (items.Count == 0) return;
        var section = LauncherControls.Section(null, out var container);
        for (int i = 0; i < items.Count; i++)
        {
            if (i > 0) container.AddChild(LauncherControls.InsetDivider(LauncherControls.IconTextInset));
            var (label, value) = items[i];
            bool attention = value == UpdateAvailable || ModsPending(value) || (label == EntryScreen.ToolsRow && value.Length > 0);
            container.AddChild(LauncherControls.MakeGroupedRow(
                label, label, null, value, attention ? LauncherTheme.Accent : null, HomeRowIcon(label), attention ? LauncherTheme.Accent : null,
                disclosure: true, destructive: false, () => OpenRow(label), out var button));
            _dynamicButtons.Add(button);
        }
        _rows.AddChild(section);
    }

    private static LauncherIconKind HomeRowIcon(string label) => label switch
    {
        EntryScreen.GameVersionRow => LauncherIconKind.GameVersion,
        EntryScreen.CloudSavesRow => LauncherIconKind.Cloud,
        EntryScreen.ModsRow => LauncherIconKind.Mods,
        EntryScreen.AccountRow => LauncherIconKind.Account,
        EntryScreen.SettingsRow => LauncherIconKind.Settings,
        EntryScreen.ToolsRow => LauncherIconKind.Tools,
        _ => LauncherIconKind.About,
    };

    private void DrawSteps(SetupStep? current)
    {
        _climb.Control.Visible = current != null;
        if (current != null) _climb.Show(SetupSteps.For(current.Value));
    }

    private string? StepHeading() => Step switch
    {
        SetupStep.SignIn => "Sign in to Steam",
        SetupStep.Ownership => "Checking ownership",
        SetupStep.Download => "Get the game",
        SetupStep.Prepare => "Preparing the game",
        SetupStep.Effects => "Preparing effects",
        SetupStep.Reopen => "Reopen to play",
        SetupStep.Play => "Starting the game",
        _ => null,
    };

    private string StepLine() => Step is { } current
        ? string.Join('\t', SetupSteps.For(current).Select(step => step.Label + "=" + (int)step.State))
        : "";

    private void OpenRow(string label)
    {
        SetNotice(null);
        switch (label)
        {
            case EntryScreen.ModsRow: ModsRequested?.Invoke(); break;
            case EntryScreen.GameVersionRow: ManageRequested?.Invoke(); break;
            case EntryScreen.CloudSavesRow:
                if (CloudSavesRequested != null) CloudSavesRequested.Invoke();
                else ShowCloudSaves();
                break;
            case EntryScreen.AccountRow: AccountRequested?.Invoke(); break;
            case EntryScreen.SettingsRow: SettingsRequested?.Invoke(); break;
            case EntryScreen.ToolsRow: ToolsRequested?.Invoke(); break;
            case EntryScreen.AboutRow: AboutRequested?.Invoke(); break;
        }
    }

    public void RefreshSafeArea() => FitToScreen();

    private void FitToScreen()
    {
        if (!GodotObject.IsInstanceValid(_root) || !_root.Visible || LauncherOrientation.InGame) return;
        if (_root.GetWindow() is { } hostWindow)
            LauncherOrientation.ApplyLauncherScale(hostWindow);
        var (canvas, window, scale) = MeasureScreen();
        Rect2I safe = DisplayServer.GetDisplaySafeArea();
        bool known = safe.Size.X > 0 && safe.Size.Y > 0 && window.X > 0;
        float top = known ? safe.Position.Y * scale : 0, bottom = known ? (window.Y - safe.End.Y) * scale : 0;
        float left = known ? safe.Position.X * scale : 0, right = known ? (window.X - safe.End.X) * scale : 0;
        double topFraction = SafeAreaCanvas.TopInset();
        if (topFraction > 0 && canvas.Y > 0) top = MathF.Max(top, (float)(topFraction * canvas.Y));
        _leftSafeInset = MathF.Max(left, 0f);
        float usable = canvas.X - _leftSafeInset - Math.Max(right, 0f);
        float content = MathF.Min(usable - LauncherTheme.SidePadding * 2, LauncherTheme.MaxContentWidth);
        var margins = (
            Left: (int)_leftSafeInset,
            Right: (int)Math.Max(right, 0f),
            Top: (int)(Math.Max(top, 0) + 12),
            Bottom: (int)(Math.Max(bottom, 0) + 28),
            Side: (int)((usable - content) / 2));
        if (_appliedMargins == margins) return;
        _appliedMargins = margins;
        _frame.AddThemeConstantOverride("margin_left", margins.Left);
        _frame.AddThemeConstantOverride("margin_right", margins.Right);
        _frame.AddThemeConstantOverride("margin_top", margins.Top);
        foreach (MarginContainer pad in new[] { _navPad, _pagePad, _dockPad })
        {
            pad.AddThemeConstantOverride("margin_left", margins.Side);
            pad.AddThemeConstantOverride("margin_right", margins.Side);
        }
        _bottomInset = margins.Bottom;
        _dockPad.AddThemeConstantOverride("margin_bottom", _bottomInset);
        PadPageBottom();
        LayOutDock(content);
        string debug = SafeAreaCanvas.DebugState() is { } state ? $" | {state}" : "";
        GD.Print($"Launcher safe area: canvas={canvas.X:0}x{canvas.Y:0} window={window.X}x{window.Y} safe=({safe.Position.X},{safe.Position.Y},{safe.Size.X},{safe.Size.Y}) topInset={topFraction:0.####} margins=({margins.Left},{margins.Top},{margins.Right},{margins.Bottom}) side={margins.Side}{debug}");
    }

    /// <summary>The canvas, the window in pixels and the canvas units in one pixel, which the icons are drawn for.</summary>
    private (Vector2 Canvas, Vector2I Window, float Scale) MeasureScreen()
    {
        Vector2 canvas = _root.GetViewportRect().Size;
        Vector2I window = DisplayServer.WindowGetSize();
        if (window.X <= 0 || window.Y <= 0) window = DisplayServer.ScreenGetSize();
        float scale = window.X > 0 && canvas.X > 0 ? canvas.X / window.X : 1;
        LauncherIcons.PixelsPerUnit = 1 / scale;
        return (canvas, window, scale);
    }

    /// <summary>Two dock buttons to a row on a wide page, and a lone one at half its width in the middle; one full-width button to a row otherwise.</summary>
    private void LayOutDock(float content)
    {
        bool wide = _wide = content >= LauncherTheme.WideContentWidth;
        // Over half the page, so a second button never fits beside one that stretches.
        float width = MathF.Floor(wide ? (content - DockGap) / 2 - 1 : content * 0.6f);
        foreach (Node child in _dock.GetChildren())
        {
            if (child is not Button button) continue;
            button.CustomMinimumSize = new Vector2(width, LauncherTheme.TouchHeight);
            button.SizeFlagsHorizontal = wide ? Control.SizeFlags.Fill : Control.SizeFlags.ExpandFill;
        }
    }

    /// <summary>Without the dock the page runs to the screen's edge, so its end clears the home indicator itself.</summary>
    private void PadPageBottom() => _pagePad.AddThemeConstantOverride("margin_bottom", 36 + (_dockWrap.Visible ? 0 : _bottomInset));

    private void PressAutoTap(List<Button> visible)
    {
        if (_autoTap.Count == 0 || visible.FirstOrDefault(button => button.Text == _autoTap.Peek()) is not { } button) return;
        GD.Print("Auto tap: ", _autoTap.Dequeue());
        Callable.From(() => button.EmitSignal(BaseButton.SignalName.Pressed)).CallDeferred();
    }

    private void OnFormInputChanged()
    {
        ClearFormError();
        SyncFormSubmit();
    }

    private void SyncFormSubmit()
    {
        if (!_formSubmit.Visible) return;
        _formSubmit.Disabled = _guardCodeField.Root.Visible
            ? string.IsNullOrWhiteSpace(_guardCode.Text)
            : string.IsNullOrWhiteSpace(_account.Text) || _password.Text.Length == 0;
    }

    private void ShowFormError(string message)
    {
        _formError.Text = message;
        _formError.Visible = true;
    }

    private void ClearFormError()
    {
        _formError.Text = "";
        _formError.Visible = false;
    }

    private void SubmitCredentials()
    {
        string account = _account.Text.Trim(), password = _password.Text;
        if (account.Length == 0 || password.Length == 0)
        {
            DeviceHaptics.Warning();
            ShowFormError(account.Length == 0 ? "Enter your Steam account name." : "Enter your Steam password.");
            (account.Length == 0 ? _account : _password).GrabFocus();
            SyncFormSubmit();
            return;
        }
        DeviceHaptics.PrimaryTap();
        ClearFormError();
        _passwordField.SetText("");
        _passwordField.ResetSecret();
        PasswordSignInRequested?.Invoke(account, password);
    }

    private void SubmitGuardCode()
    {
        string code = _guardCode.Text.Trim().ToUpperInvariant();
        if (code.Length == 0)
        {
            DeviceHaptics.Warning();
            ShowFormError("Enter the Steam Guard code.");
            _guardCode.GrabFocus();
            SyncFormSubmit();
            return;
        }
        DeviceHaptics.PrimaryTap();
        ClearFormError();
        _guardCodeField.SetText("");
        GuardCodeSubmitted?.Invoke(code);
    }

    private void ReleaseKeyboard()
    {
        foreach (LineEdit field in new[] { _account, _password, _guardCode, _workshopQuery })
            if (field.HasFocus()) field.ReleaseFocus();
    }

    private static Button MakePrimaryAction(string text, Action pressed) =>
        LauncherTheme.MakeButton(text, LauncherTheme.PrimaryButton, () =>
        {
            DeviceHaptics.PrimaryTap();
            pressed();
        });

    private static Button MakeSecondaryAction(string text, Action pressed) =>
        LauncherTheme.MakeButton(text, "Button", () =>
        {
            DeviceHaptics.LightTap();
            pressed();
        });

    private static Button MakeDangerAction(string text, Action pressed) =>
        LauncherTheme.MakeButton(text, LauncherTheme.DangerButton, () =>
        {
            DeviceHaptics.Warning();
            pressed();
        });

    private void CancelPressedScrollButtons() => CancelPressedButtonsIn(_page);

    private static void CancelPressedButtonsIn(Node node)
    {
        if (node is BaseButton button && !button.Disabled && button.IsPressed())
        {
            button.Disabled = true;
            button.Disabled = false;
        }
        foreach (Node child in node.GetChildren())
            CancelPressedButtonsIn(child);
    }

    private static void ClearChildren(Node container)
    {
        foreach (Node child in container.GetChildren())
        {
            container.RemoveChild(child);
            child.QueueFree();
        }
    }
}
