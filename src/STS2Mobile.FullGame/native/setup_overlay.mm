// A plain UIKit screen over the engine, for the end of setup.
//
// The shader warmup makes the phone's GPU report faults (gpuEvent reports: "MMU interrupt", with a compute slot active), after
// which nothing the engine submits reaches the screen until the app is started again, though its main loop and the warmup carry on.
// UIKit draws through the system, not through the engine's queue, so progress drawn here keeps moving and the button keeps working
// whatever state the GPU is in. The screen stays until the app closes: the next launch starts the engine clean.
//
// The managed host (STS2Mobile.Platform/SetupOverlay.cs) looks the sts2_overlay_* functions up in the app by name, on the main thread.
#include <stdio.h>
#include <unistd.h>
#import <UIKit/UIKit.h>

// The launcher's canvas units and sizes (LauncherTheme.cs, LauncherView.cs, ClimbRail.cs), so nothing changes size when this
// screen takes over from it. An iPhone's canvas is 1080 units across; an iPad's has a fixed number of units in a point
// (LauncherOrientation.PadUnitsPerPoint).
static const CGFloat STS2CanvasWidth = 1080.0, STS2PadUnitsPerPoint = 2.55;
static const CGFloat STS2MaxContentWidth = 1760.0, STS2PhoneContentWidth = 1040.0, STS2WideContentWidth = 1500.0;
static const CGFloat STS2LargeTitleSize = 88.0, STS2TitleSize = 44.0, STS2BodySize = 40.0, STS2CaptionSize = 34.0;
static const CGFloat STS2Side = 48.0, STS2TopInset = 12.0, STS2BottomInset = 28.0, STS2NavHeight = 128.0, STS2Gap = 40.0;
static const CGFloat STS2CardRadius = 56.0, STS2BarHeight = 12.0, STS2ButtonHeight = 140.0, STS2DockGap = 24.0;
static const CGFloat STS2CardPadding = 40.0, STS2FooterGap = 18.0, STS2EdgeFade = 64.0;
static const CGFloat STS2StepHeight = 76.0, STS2NodeSize = 42.0, STS2NodeGap = 5.0, STS2RailX = 24.0, STS2RailWidth = 4.0,
					 STS2LabelX = 76.0;

extern "C" int sts2_appearance_override(void);

static UIUserInterfaceStyle STS2OverlayStyleForMode(int mode) {
	if (mode == 1) {
		return UIUserInterfaceStyleLight;
	}
	if (mode == 2) {
		return UIUserInterfaceStyleDark;
	}
	return UIUserInterfaceStyleUnspecified;
}

static BOOL STS2IsPad(void) {
	return UIDevice.currentDevice.userInterfaceIdiom == UIUserInterfaceIdiomPad;
}

// The name under the app's icon, which whoever signs the app can change.
static NSString *STS2AppName(void) {
	for (NSString *key in @[ @"CFBundleDisplayName", @"CFBundleName" ]) {
		id name = [NSBundle.mainBundle objectForInfoDictionaryKey:key];
		if ([name isKindOfClass:NSString.class] && [name length] > 0) {
			return name;
		}
	}
	return @"STS2 Mobile";
}

static UILabel *STS2Label(CGFloat size, UIFontWeight weight, UIColor *color) {
	UILabel *label = [[UILabel alloc] init];
	label.font = [UIFont systemFontOfSize:size weight:weight];
	label.textColor = color;
	label.numberOfLines = 0;
	return label;
}

static UIView *STS2Card(CGFloat unit) {
	UIView *card = [[UIView alloc] init];
	card.backgroundColor = UIColor.secondarySystemGroupedBackgroundColor;
	card.layer.cornerRadius = STS2CardRadius * unit;
	card.layer.cornerCurve = kCACornerCurveContinuous;
	return card;
}

static void STS2Fill(UIView *card, UIView *content, CGFloat padX, CGFloat padY) {
	content.translatesAutoresizingMaskIntoConstraints = NO;
	[card addSubview:content];
	[NSLayoutConstraint activateConstraints:@[
		[content.topAnchor constraintEqualToAnchor:card.topAnchor constant:padY],
		[content.bottomAnchor constraintEqualToAnchor:card.bottomAnchor constant:-padY],
		[content.leadingAnchor constraintEqualToAnchor:card.leadingAnchor constant:padX],
		[content.trailingAnchor constraintEqualToAnchor:card.trailingAnchor constant:-padX],
	]];
}

// The page fading out over the dock, as LauncherView.DrawEdgeFade. A tinted mask, so it follows a change between Light and Dark by itself.
static UIImageView *STS2EdgeFadeView(void) {
	UIGraphicsImageRenderer *renderer = [[UIGraphicsImageRenderer alloc] initWithSize:CGSizeMake(1.0, STS2EdgeFade)];
	UIImage *mask = [renderer imageWithActions:^(UIGraphicsImageRendererContext *context) {
		CGColorSpaceRef space = CGColorSpaceCreateDeviceRGB();
		NSArray *colors = @[ (id)[UIColor colorWithWhite:0.0 alpha:0.0].CGColor, (id)UIColor.blackColor.CGColor ];
		CGGradientRef gradient = CGGradientCreateWithColors(space, (CFArrayRef)colors, NULL);
		CGContextDrawLinearGradient(context.CGContext, gradient, CGPointZero, CGPointMake(0.0, STS2EdgeFade), 0);
		CGGradientRelease(gradient);
		CGColorSpaceRelease(space);
	}];
	UIImageView *view = [[UIImageView alloc] initWithImage:[mask imageWithRenderingMode:UIImageRenderingModeAlwaysTemplate]];
	view.tintColor = UIColor.systemGroupedBackgroundColor;
	return view;
}

// The node of a step, the same SF Symbols as ClimbRail's. The state is 0 done, 1 current, 2 waiting.
static UIImageView *STS2StepNode(NSInteger state, CGFloat unit) {
	NSString *name = state == 0 ? @"checkmark.circle.fill" : (state == 1 ? @"circle.inset.filled" : @"circle");
	UIImageSymbolConfiguration *look = [UIImageSymbolConfiguration configurationWithPointSize:STS2NodeSize * 0.8 * unit
																					   weight:UIImageSymbolWeightMedium];
	NSArray<UIColor *> *colors = state == 0 ? @[ UIColor.whiteColor, UIColor.systemGreenColor ]
											: @[ state == 1 ? UIColor.systemBlueColor : UIColor.separatorColor ];
	look = [look configurationByApplyingConfiguration:[UIImageSymbolConfiguration configurationWithPaletteColors:colors]];
	UIImageView *node = [[UIImageView alloc] initWithImage:[UIImage systemImageNamed:name withConfiguration:look]];
	node.contentMode = UIViewContentModeCenter;
	return node;
}

// Primary action button using UIKit's dynamic systemBlueColor in both Light and Dark Mode.
@interface STS2PrimaryButton : UIButton
@end

@implementation STS2PrimaryButton

- (void)setHighlighted:(BOOL)highlighted {
	[super setHighlighted:highlighted];
	self.backgroundColor = highlighted ? [UIColor.systemBlueColor colorWithAlphaComponent:0.82] : UIColor.systemBlueColor;
}

@end

@interface STS2SetupOverlay : UIView <UIScrollViewDelegate>
@property(strong, nonatomic) UIView *shell;
@property(strong, nonatomic) UIScrollView *scroll;
@property(strong, nonatomic) UIView *stepsCard;
@property(strong, nonatomic) UIStackView *steps;
@property(strong, nonatomic) UILabel *title;
@property(strong, nonatomic) UILabel *status;
@property(strong, nonatomic) UILabel *note;
@property(strong, nonatomic) UIView *footer;
@property(strong, nonatomic) UILabel *percent;
@property(strong, nonatomic) UIActivityIndicatorView *spinner;
@property(strong, nonatomic) UIProgressView *bar;
@property(strong, nonatomic) UIView *dock;
@property(strong, nonatomic) UIView *dockFade;
@property(strong, nonatomic) UIButton *button;
// What the views were built for, so a turn or a resized window builds them again only when that changed.
@property(nonatomic) CGFloat unit;
@property(nonatomic) BOOL wide;
@property(copy, nonatomic) NSString *shownSteps;
// What is on the screen, for building it again.
@property(copy, nonatomic) NSString *stepLine;
@property(copy, nonatomic) NSString *titleText;
@property(copy, nonatomic) NSString *statusText;
@property(copy, nonatomic) NSString *buttonText;
@property(nonatomic) float fraction;
@end

static STS2SetupOverlay *gOverlay = nil;

static UIWindow *STS2KeyWindow(void) {
	for (UIScene *scene in UIApplication.sharedApplication.connectedScenes) {
		if (![scene isKindOfClass:UIWindowScene.class]) {
			continue;
		}
		for (UIWindow *window in ((UIWindowScene *)scene).windows) {
			if (window.isKeyWindow) {
				return window;
			}
		}
	}
	return nil;
}

@implementation STS2SetupOverlay

- (instancetype)initWithFrame:(CGRect)frame {
	self = [super initWithFrame:frame];
	if (!self) {
		return nil;
	}
	self.overrideUserInterfaceStyle = STS2OverlayStyleForMode(sts2_appearance_override());
	self.backgroundColor = UIColor.systemGroupedBackgroundColor;
	self.autoresizingMask = UIViewAutoresizingFlexibleWidth | UIViewAutoresizingFlexibleHeight;
	_fraction = -1;
	[self buildIfNeeded];
	return self;
}

- (void)layoutSubviews {
	[self buildIfNeeded];
	[super layoutSubviews];
	[self.shell layoutIfNeeded];
	[self updateDockFade];
}

- (void)safeAreaInsetsDidChange {
	[super safeAreaInsetsDidChange];
	[self setNeedsLayout];
}

- (void)scrollViewDidScroll:(UIScrollView *)scrollView {
	[self updateDockFade];
}

// As in the launcher, the page fades over the dock only while it goes on under it.
- (void)updateDockFade {
	CGFloat below = _scroll.contentSize.height - _scroll.contentOffset.y - _scroll.bounds.size.height;
	_dockFade.alpha = MAX(0.0, MIN(1.0, below / (STS2EdgeFade * _unit)));
}

- (void)buildIfNeeded {
	CGSize size = self.bounds.size;
	if (size.width <= 0 || size.height <= 0) {
		return;
	}
	// On an iPhone the narrow side, so a landscape screen (a failure after the game turned) keeps the same sizes.
	CGFloat unit = STS2IsPad() ? 1.0 / STS2PadUnitsPerPoint : MIN(size.width, size.height) / STS2CanvasWidth;
	CGFloat maxWidth = (STS2IsPad() ? STS2MaxContentWidth : STS2PhoneContentWidth) * unit;
	CGFloat usable = size.width - self.safeAreaInsets.left - self.safeAreaInsets.right - 2.0 * STS2Side * unit;
	BOOL wide = MIN(usable, maxWidth) >= STS2WideContentWidth * unit;
	if (_shell && fabs(unit - _unit) < 0.0001 && wide == _wide) {
		return;
	}
	_unit = unit;
	_wide = wide;
	[self buildWithMaxWidth:maxWidth];
	[self apply];
}

- (void)buildWithMaxWidth:(CGFloat)maxWidth {
	CGFloat unit = _unit;
	[_shell removeFromSuperview];
	_shownSteps = nil;

	UILabel *wordmark = STS2Label(STS2TitleSize * unit, UIFontWeightSemibold, UIColor.labelColor);
	wordmark.text = STS2AppName();
	wordmark.numberOfLines = 1;
	wordmark.textAlignment = NSTextAlignmentCenter;

	_title = STS2Label(STS2LargeTitleSize * unit, UIFontWeightBold, UIColor.labelColor);
	_title.accessibilityTraits = UIAccessibilityTraitHeader;

	_stepsCard = STS2Card(unit);
	_steps = [[UIStackView alloc] init];
	_steps.axis = UILayoutConstraintAxisVertical;
	STS2Fill(_stepsCard, _steps, 36.0 * unit, 26.0 * unit);

	// What is happening now and how far it is, and under the card what to know about it: the launcher's progress card and its footer.
	_status = STS2Label(STS2BodySize * unit, UIFontWeightRegular, UIColor.labelColor);
	_note = STS2Label(STS2CaptionSize * unit, UIFontWeightRegular, UIColor.secondaryLabelColor);
	_footer = [[UIView alloc] init];
	STS2Fill(_footer, _note, STS2CardPadding * unit, 0.0);

	_percent = STS2Label(STS2BodySize * unit, UIFontWeightRegular, UIColor.secondaryLabelColor);
	_percent.font = [UIFont monospacedDigitSystemFontOfSize:STS2BodySize * unit weight:UIFontWeightRegular];
	_percent.textAlignment = NSTextAlignmentRight;
	_percent.numberOfLines = 1;
	[_percent setContentCompressionResistancePriority:UILayoutPriorityRequired forAxis:UILayoutConstraintAxisHorizontal];
	[_percent setContentHuggingPriority:UILayoutPriorityRequired forAxis:UILayoutConstraintAxisHorizontal];

	_spinner = [[UIActivityIndicatorView alloc] initWithActivityIndicatorStyle:UIActivityIndicatorViewStyleMedium];
	[_spinner setContentHuggingPriority:UILayoutPriorityRequired forAxis:UILayoutConstraintAxisHorizontal];

	UIStackView *header = [[UIStackView alloc] initWithArrangedSubviews:@[ _spinner, _status, _percent ]];
	header.alignment = UIStackViewAlignmentTop;
	header.spacing = 24.0 * unit;

	_bar = [[UIProgressView alloc] initWithProgressViewStyle:UIProgressViewStyleDefault];
	_bar.progressTintColor = UIColor.systemBlueColor;
	_bar.trackTintColor = UIColor.systemFillColor;
	_bar.layer.cornerRadius = STS2BarHeight / 2.0 * unit;
	_bar.clipsToBounds = YES;

	UIStackView *progress = [[UIStackView alloc] initWithArrangedSubviews:@[ header, _bar ]];
	progress.axis = UILayoutConstraintAxisVertical;
	progress.spacing = 30.0 * unit;
	UIView *progressCard = STS2Card(unit);
	STS2Fill(progressCard, progress, STS2CardPadding * unit, 36.0 * unit);

	// The page scrolls over the button's dock, so nothing long runs under the button.
	_scroll = [[UIScrollView alloc] init];
	_scroll.delegate = self;
	_scroll.alwaysBounceVertical = NO;
	_scroll.contentInsetAdjustmentBehavior = UIScrollViewContentInsetAdjustmentNever;

	UIStackView *column = [[UIStackView alloc] initWithArrangedSubviews:@[ _title, _stepsCard, progressCard, _footer ]];
	column.axis = UILayoutConstraintAxisVertical;
	column.spacing = STS2Gap * unit;
	[column setCustomSpacing:STS2FooterGap * unit afterView:progressCard];
	column.translatesAutoresizingMaskIntoConstraints = NO;
	[_scroll addSubview:column];

	_dock = [[UIView alloc] init];
	_dockFade = STS2EdgeFadeView();
	_dockFade.translatesAutoresizingMaskIntoConstraints = NO;
	[_dock addSubview:_dockFade];

	_button = [STS2PrimaryButton buttonWithType:UIButtonTypeCustom];
	_button.backgroundColor = UIColor.systemBlueColor;
	_button.layer.cornerRadius = STS2ButtonHeight / 2.0 * unit;
	_button.titleLabel.font = [UIFont systemFontOfSize:STS2TitleSize * unit weight:UIFontWeightSemibold];
	[_button setTitleColor:UIColor.whiteColor forState:UIControlStateNormal];
	[_button addTarget:self action:@selector(close) forControlEvents:UIControlEventTouchUpInside];
	_button.translatesAutoresizingMaskIntoConstraints = NO;
	[_dock addSubview:_button];

	UIStackView *shell = [[UIStackView alloc] initWithArrangedSubviews:@[ wordmark, _scroll, _dock ]];
	shell.axis = UILayoutConstraintAxisVertical;
	shell.translatesAutoresizingMaskIntoConstraints = NO;
	[self addSubview:shell];
	_shell = shell;

	UILayoutGuide *safe = self.safeAreaLayoutGuide;
	UILayoutGuide *content = _scroll.contentLayoutGuide;
	UILayoutGuide *frameGuide = _scroll.frameLayoutGuide;
	NSLayoutConstraint *columnFill = [column.widthAnchor constraintEqualToAnchor:frameGuide.widthAnchor constant:-2.0 * STS2Side * unit];
	columnFill.priority = UILayoutPriorityDefaultHigh;
	// A lone button on a wide page is half its width (LauncherView.LayOutDock).
	NSLayoutConstraint *buttonWidth = _wide
			? [_button.widthAnchor constraintEqualToAnchor:column.widthAnchor multiplier:0.5 constant:-(STS2DockGap / 2.0 + 1.0) * unit]
			: [_button.widthAnchor constraintEqualToAnchor:column.widthAnchor];

	[NSLayoutConstraint activateConstraints:@[
		[shell.topAnchor constraintEqualToAnchor:safe.topAnchor constant:STS2TopInset * unit],
		[shell.leadingAnchor constraintEqualToAnchor:safe.leadingAnchor],
		[shell.trailingAnchor constraintEqualToAnchor:safe.trailingAnchor],
		[shell.bottomAnchor constraintEqualToAnchor:self.bottomAnchor],
		[wordmark.heightAnchor constraintEqualToConstant:STS2NavHeight * unit],

		[content.widthAnchor constraintEqualToAnchor:frameGuide.widthAnchor],
		[column.topAnchor constraintEqualToAnchor:content.topAnchor constant:18.0 * unit],
		[column.bottomAnchor constraintEqualToAnchor:content.bottomAnchor constant:-36.0 * unit],
		[column.centerXAnchor constraintEqualToAnchor:content.centerXAnchor],
		columnFill,
		[column.widthAnchor constraintLessThanOrEqualToConstant:maxWidth],
		[_bar.heightAnchor constraintEqualToConstant:STS2BarHeight * unit],

		[_dockFade.bottomAnchor constraintEqualToAnchor:_dock.topAnchor],
		[_dockFade.leadingAnchor constraintEqualToAnchor:_dock.leadingAnchor],
		[_dockFade.trailingAnchor constraintEqualToAnchor:_dock.trailingAnchor],
		[_dockFade.heightAnchor constraintEqualToConstant:STS2EdgeFade * unit],
		[_button.topAnchor constraintEqualToAnchor:_dock.topAnchor constant:26.0 * unit],
		[_button.bottomAnchor constraintEqualToAnchor:safe.bottomAnchor constant:-STS2BottomInset * unit],
		[_button.centerXAnchor constraintEqualToAnchor:_dock.centerXAnchor],
		buttonWidth,
		[_button.heightAnchor constraintEqualToConstant:STS2ButtonHeight * unit],
		[_dock.bottomAnchor constraintEqualToAnchor:_button.bottomAnchor constant:STS2BottomInset * unit],
	]];
}

// Puts what the screen says into the views.
- (void)apply {
	if (!_shell) {
		return;
	}
	[self showSteps:_stepLine ?: @""];
	_title.text = _titleText;
	BOOL measured = _fraction >= 0, hasButton = _buttonText.length > 0;
	// The first line is what is happening now, and the rest is what to know about it. On a screen that waits for its button the rest is
	// what to do, so it stays in the card.
	NSRange end = [_statusText rangeOfString:@"\n"];
	BOOL split = _statusText && !hasButton && end.location != NSNotFound;
	_status.text = split ? [_statusText substringToIndex:end.location] : _statusText;
	_note.text = split ? [_statusText substringFromIndex:NSMaxRange(end)] : nil;
	_footer.hidden = !split;

	_bar.hidden = _percent.hidden = !measured;
	if (measured) {
		float fraction = MIN(_fraction, 1.0f);
		_bar.progress = fraction;
		_percent.text = [NSString stringWithFormat:@"%d%%", (int)lroundf(fraction * 100)];
	}
	// Nothing is under way on a screen that waits for its button.
	_spinner.hidden = measured || hasButton;
	if (_spinner.hidden) {
		[_spinner stopAnimating];
	} else {
		[_spinner startAnimating];
	}
	_dock.hidden = !hasButton;
	[_button setTitle:_buttonText forState:UIControlStateNormal];
	[self setNeedsLayout];
}

// The steps as the launcher draws them: "label=state" joined by tabs, first step at the bottom, so the list climbs.
- (void)showSteps:(NSString *)steps {
	// Progress comes many times a second during the warmup, with the same steps.
	if ([steps isEqualToString:_shownSteps]) {
		return;
	}
	_shownSteps = [steps copy];
	for (UIView *view in _steps.arrangedSubviews) {
		[view removeFromSuperview];
	}
	NSArray<NSString *> *entries = [[steps componentsSeparatedByString:@"\t"] reverseObjectEnumerator].allObjects;
	NSMutableArray<NSArray<NSString *> *> *known = [NSMutableArray array];
	for (NSString *entry in entries) {
		NSArray<NSString *> *parts = [entry componentsSeparatedByString:@"="];
		if (parts.count == 2) {
			[known addObject:parts];
		}
	}
	for (NSUInteger i = 0; i < known.count; i++) {
		NSInteger state = MIN(known[i][1].integerValue, 2);
		// The rail under a node belongs to the step below it: solid once that one is done.
		NSInteger below = i + 1 < known.count ? MIN(known[i + 1][1].integerValue, 2) : -1;
		[_steps addArrangedSubview:[self stepRow:known[i][0] state:state below:below]];
	}
	_stepsCard.hidden = known.count == 0;
}

// One row of the climb: a node, the step's name, and the rail down to the next node.
- (UIView *)stepRow:(NSString *)label state:(NSInteger)state below:(NSInteger)below {
	CGFloat unit = _unit;
	UIView *row = [[UIView alloc] init];
	UIImageView *node = STS2StepNode(state, unit);
	UILabel *name = STS2Label(STS2BodySize * unit, state == 1 ? UIFontWeightSemibold : UIFontWeightRegular,
							  state == 1 ? UIColor.labelColor : (state == 0 ? UIColor.secondaryLabelColor : UIColor.tertiaryLabelColor));
	name.text = label;
	for (UIView *view in @[ node, name ]) {
		view.translatesAutoresizingMaskIntoConstraints = NO;
		[row addSubview:view];
	}
	[NSLayoutConstraint activateConstraints:@[
		[row.heightAnchor constraintEqualToConstant:STS2StepHeight * unit],
		[node.centerXAnchor constraintEqualToAnchor:row.leadingAnchor constant:STS2RailX * unit],
		[node.centerYAnchor constraintEqualToAnchor:row.centerYAnchor],
		[name.leadingAnchor constraintEqualToAnchor:row.leadingAnchor constant:STS2LabelX * unit],
		[name.trailingAnchor constraintLessThanOrEqualToAnchor:row.trailingAnchor],
		[name.centerYAnchor constraintEqualToAnchor:row.centerYAnchor],
	]];
	if (below < 0) {
		return row;
	}
	CGFloat length = STS2StepHeight - STS2NodeSize - 2.0 * STS2NodeGap, start = STS2NodeSize / 2.0 + STS2NodeGap;
	// Solid, or two dashes with a gap of the same length.
	NSArray<NSNumber *> *starts = below == 0 ? @[ @(start) ] : @[ @(start), @(start + length * 2.0 / 3.0) ];
	for (NSNumber *at in starts) {
		UIView *rail = [[UIView alloc] init];
		rail.backgroundColor = below == 0 ? UIColor.systemGreenColor : UIColor.separatorColor;
		rail.layer.cornerRadius = STS2RailWidth / 2.0 * unit;
		rail.translatesAutoresizingMaskIntoConstraints = NO;
		[row addSubview:rail];
		[NSLayoutConstraint activateConstraints:@[
			[rail.widthAnchor constraintEqualToConstant:STS2RailWidth * unit],
			[rail.heightAnchor constraintEqualToConstant:(below == 0 ? length : length / 3.0) * unit],
			[rail.centerXAnchor constraintEqualToAnchor:node.centerXAnchor],
			[rail.topAnchor constraintEqualToAnchor:row.centerYAnchor constant:at.doubleValue * unit],
		]];
	}
	return row;
}

- (void)close {
	// Nothing in the app is open at this point of setup. iOS has no call for this; the player opens the app from the Home Screen.
	NSLog(@"Closing the app from the setup screen.");
	// exit(0) runs the engine's static destructors with its threads still going, and one can end in std::terminate.
	fflush(NULL);
	_exit(0);
}

@end

static NSString *STS2Text(const char *text) {
	return text ? [NSString stringWithUTF8String:text] : @"";
}

// Updates the overlay's overrideUserInterfaceStyle when native/appearance.mm applies a preference change.
extern "C" void sts2_overlay_set_appearance(int mode) {
	if (gOverlay) {
		gOverlay.overrideUserInterfaceStyle = STS2OverlayStyleForMode(mode);
	}
}

// Shows the screen, or updates it. A negative fraction hides the bar, and no button text hides the button.
extern "C" __attribute__((visibility("default"))) void sts2_overlay_show(const char *steps, const char *title, const char *status, float fraction, const char *button) {
	if (!gOverlay) {
		UIWindow *window = STS2KeyWindow();
		if (!window) {
			return;
		}
		gOverlay = [[STS2SetupOverlay alloc] initWithFrame:window.bounds];
		[window addSubview:gOverlay];
	}
	gOverlay.overrideUserInterfaceStyle = STS2OverlayStyleForMode(sts2_appearance_override());
	gOverlay.stepLine = STS2Text(steps);
	gOverlay.titleText = STS2Text(title);
	gOverlay.statusText = STS2Text(status);
	gOverlay.fraction = fraction;
	gOverlay.buttonText = STS2Text(button);
	[gOverlay apply];
}

// Presses the button, for a run with nobody there (STS2_AUTO_TAP).
extern "C" __attribute__((visibility("default"))) void sts2_overlay_press(void) {
	[gOverlay.button sendActionsForControlEvents:UIControlEventTouchUpInside];
}

// 1 while the screen is up. native/gpu_watch.mm asks before showing "The picture stopped", so it never takes over the
// setup screen, whose warmup carries on through a stopped picture and has its own way out. Main thread only.
extern "C" __attribute__((visibility("default"))) int sts2_overlay_shown(void) {
	return gOverlay != nil;
}

// Holding the functions here keeps the linker from removing them: nothing in the app calls them
// directly, the managed host finds them by name.
__attribute__((used)) static void *volatile gOverlayExports[] = {
	(void *)&sts2_overlay_show, (void *)&sts2_overlay_press, (void *)&sts2_overlay_shown
};
