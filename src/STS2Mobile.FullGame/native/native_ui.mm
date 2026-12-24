// Native iOS UI helpers for the launcher: renders Apple SF Symbols to RGBA8 buffers and resolves
// the system San Francisco font path via CoreText. Exported by name for STS2Mobile.Platform/NativeUi.cs.
#import <CoreGraphics/CoreGraphics.h>
#import <CoreText/CoreText.h>
#import <UIKit/UIKit.h>
#include <stdint.h>
#include <string.h>

static UIImageSymbolWeight STS2SymbolWeight(int weight) {
	switch (weight) {
	case 0:
		return UIImageSymbolWeightRegular;
	case 2:
		return UIImageSymbolWeightSemibold;
	case 3:
		return UIImageSymbolWeightBold;
	default:
		return UIImageSymbolWeightMedium;
	}
}

extern "C" __attribute__((visibility("default"))) int sts2_ui_render_sf_symbol(
	const char *symbolName, float pointSize, int weight, uint8_t *outRgba, int width, int height) {
	if (!symbolName || !outRgba || width <= 0 || height <= 0 || width > 512 || height > 512 || pointSize <= 0.0f) {
		return 0;
	}
	@autoreleasepool {
		NSString *name = [NSString stringWithUTF8String:symbolName];
		if (!name || name.length == 0) {
			return 0;
		}
		UIImageSymbolConfiguration *config = [UIImageSymbolConfiguration configurationWithPointSize:pointSize
																						   weight:STS2SymbolWeight(weight)
																							scale:UIImageSymbolScaleMedium];
		UIImage *symbol = [UIImage systemImageNamed:name withConfiguration:config];
		if (!symbol) {
			return 0;
		}
		UIImage *whiteSymbol = [symbol imageWithTintColor:UIColor.whiteColor renderingMode:UIImageRenderingModeAlwaysOriginal];
		CGSize imgSize = whiteSymbol.size;
		if (imgSize.width <= 0.0 || imgSize.height <= 0.0) {
			return 0;
		}
		memset(outRgba, 0, (size_t)width * (size_t)height * 4);
		CGColorSpaceRef colorSpace = CGColorSpaceCreateDeviceRGB();
		if (!colorSpace) {
			return 0;
		}
		CGContextRef ctx = CGBitmapContextCreate(
			outRgba, (size_t)width, (size_t)height, 8, (size_t)width * 4, colorSpace,
			kCGImageAlphaPremultipliedLast | kCGBitmapByteOrder32Big);
		CGColorSpaceRelease(colorSpace);
		if (!ctx) {
			return 0;
		}
		CGContextSetInterpolationQuality(ctx, kCGInterpolationHigh);
		// Flip to UIKit top-left coordinates so UIImage drawInRect renders right-side up.
		CGContextTranslateCTM(ctx, 0.0, (CGFloat)height);
		CGContextScaleCTM(ctx, 1.0, -1.0);

		CGFloat inset = MIN(width, height) * 0.08;
		CGFloat availW = (CGFloat)width - inset * 2.0;
		CGFloat availH = (CGFloat)height - inset * 2.0;
		CGFloat scale = MIN(availW / imgSize.width, availH / imgSize.height);
		CGFloat drawW = imgSize.width * scale;
		CGFloat drawH = imgSize.height * scale;
		CGRect drawRect = CGRectMake(((CGFloat)width - drawW) * 0.5, ((CGFloat)height - drawH) * 0.5, drawW, drawH);

		UIGraphicsPushContext(ctx);
		[whiteSymbol drawInRect:drawRect];
		UIGraphicsPopContext();
		CGContextRelease(ctx);

		// Convert premultiplied white mask to straight RGBA8 so Godot Modulate tints without dark fringes.
		size_t pixelCount = (size_t)width * (size_t)height;
		for (size_t i = 0; i < pixelCount; i++) {
			uint8_t *px = outRgba + i * 4;
			if (px[3] > 0) {
				px[0] = 255;
				px[1] = 255;
				px[2] = 255;
			} else {
				px[0] = 0;
				px[1] = 0;
				px[2] = 0;
			}
		}
		return 1;
	}
}

extern "C" __attribute__((visibility("default"))) int sts2_ui_system_font_path(int style, char *outPath, int capacity) {
	if (!outPath || capacity <= 1) {
		return 0;
	}
	@autoreleasepool {
		UIFont *font = nil;
		switch (style) {
		case 1:
			font = [UIFont systemFontOfSize:17.0 weight:UIFontWeightSemibold];
			break;
		case 2:
			font = [UIFont systemFontOfSize:17.0 weight:UIFontWeightBold];
			break;
		case 3:
			font = [UIFont monospacedSystemFontOfSize:17.0 weight:UIFontWeightMedium];
			break;
		default:
			font = [UIFont systemFontOfSize:17.0 weight:UIFontWeightRegular];
			break;
		}
		if (!font) {
			return 0;
		}
		CTFontDescriptorRef desc = CTFontCopyFontDescriptor((__bridge CTFontRef)font);
		if (!desc) {
			return 0;
		}
		CFURLRef urlRef = (CFURLRef)CTFontDescriptorCopyAttribute(desc, kCTFontURLAttribute);
		CFRelease(desc);
		if (!urlRef) {
			return 0;
		}
		NSString *path = [(__bridge NSURL *)urlRef path];
		CFRelease(urlRef);
		if (!path || ![NSFileManager.defaultManager isReadableFileAtPath:path]) {
			return 0;
		}
		const char *utf8 = path.fileSystemRepresentation;
		size_t len = utf8 ? strlen(utf8) : 0;
		if (!utf8 || len == 0 || len + 1 > (size_t)capacity) {
			return 0;
		}
		memcpy(outPath, utf8, len + 1);
		return 1;
	}
}

extern "C" __attribute__((visibility("default"))) int sts2_ui_app_display_name(char *outName, int capacity) {
	if (!outName || capacity <= 1) {
		return 0;
	}
	@autoreleasepool {
		NSDictionary *info = NSBundle.mainBundle.infoDictionary;
		NSString *name = [info objectForKey:@"CFBundleDisplayName"];
		if (![name isKindOfClass:NSString.class] || name.length == 0) {
			name = [info objectForKey:@"CFBundleName"];
		}
		if (![name isKindOfClass:NSString.class] || name.length == 0) {
			return 0;
		}
		const char *utf8 = name.UTF8String;
		size_t len = utf8 ? strlen(utf8) : 0;
		if (!utf8 || len == 0 || len + 1 > (size_t)capacity) {
			return 0;
		}
		memcpy(outName, utf8, len + 1);
		return 1;
	}
}

extern "C" __attribute__((visibility("default"))) int sts2_ui_bundle_resource_path(
	const char *relativePath, char *outPath, int capacity) {
	if (!relativePath || !outPath || capacity <= 1) {
		return 0;
	}
	@autoreleasepool {
		NSString *rel = [NSString stringWithUTF8String:relativePath];
		if (!rel || rel.length == 0 || [rel hasPrefix:@"/"] || [rel containsString:@".."]) {
			return 0;
		}
		NSString *resDir = NSBundle.mainBundle.resourcePath;
		if (!resDir || resDir.length == 0) {
			return 0;
		}
		NSString *full = [resDir stringByAppendingPathComponent:rel];
		BOOL isDir = NO;
		if (![NSFileManager.defaultManager fileExistsAtPath:full isDirectory:&isDir] || isDir ||
			![NSFileManager.defaultManager isReadableFileAtPath:full]) {
			return 0;
		}
		const char *utf8 = full.fileSystemRepresentation;
		size_t len = utf8 ? strlen(utf8) : 0;
		if (!utf8 || len == 0 || len + 1 > (size_t)capacity) {
			return 0;
		}
		memcpy(outPath, utf8, len + 1);
		return 1;
	}
}

__attribute__((used)) static void *volatile gNativeUiExports[] = {
	(void *)&sts2_ui_render_sf_symbol, (void *)&sts2_ui_system_font_path,
	(void *)&sts2_ui_app_display_name, (void *)&sts2_ui_bundle_resource_path
};
