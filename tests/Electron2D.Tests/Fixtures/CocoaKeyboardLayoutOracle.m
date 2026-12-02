#import <Carbon/Carbon.h>
#import <Foundation/Foundation.h>
#include <stdlib.h>
#include <string.h>

static id property(TISInputSourceRef source, CFStringRef key)
{
    return source ? (__bridge id)TISGetInputSourceProperty(source, key) : nil;
}

static NSArray *sources(bool includeDisabled)
{
    return CFBridgingRelease(TISCreateInputSourceList(NULL, includeDisabled));
}

static int keyLabel(NSData *data, UInt16 position)
{
    if (!data) {
        return 0;
    }

    UInt32 dead = 0;
    UniCharCount length = 0;
    UniChar characters[8];
    OSStatus status = UCKeyTranslate(data.bytes, position, kUCKeyActionDown, 0, LMGetKbdType(),
                                    kUCKeyTranslateNoDeadKeysMask, &dead, 8, &length, characters);
    if (status != noErr || length != 1) {
        return 0;
    }
    NSString *upper = [[NSString stringWithCharacters:characters length:1] uppercaseString];
    return [upper characterAtIndex:0];
}

char *CopyInputSources(void)
{
    @autoreleasepool {
        NSArray *enabled = sources(false);
        if (!enabled) {
            return NULL;
        }

        NSMutableArray *rows = [NSMutableArray array];
        for (id entry in enabled) {
            TISInputSourceRef source = (__bridge TISInputSourceRef)entry;
            NSString *type = property(source, kTISPropertyInputSourceType);
            NSNumber *selectable = property(source, kTISPropertyInputSourceIsSelectCapable);
            if (selectable.boolValue &&
                ([type isEqual:(__bridge NSString *)kTISTypeKeyboardLayout] ||
                 [type isEqual:(__bridge NSString *)kTISTypeKeyboardInputMode])) {
                NSArray *languages = property(source, kTISPropertyInputSourceLanguages);
                [rows addObject:@{
                    @"ID": property(source, kTISPropertyInputSourceID) ?: @"",
                    @"Name": property(source, kTISPropertyLocalizedName) ?: @"",
                    @"Language": languages.firstObject ?: @""
                }];
            }
        }

        id current = CFBridgingRelease(TISCopyCurrentKeyboardInputSource());
        NSString *active = property((__bridge TISInputSourceRef)current, kTISPropertyInputSourceID);
        __attribute__((objc_precise_lifetime)) id layout =
            CFBridgingRelease(TISCopyCurrentKeyboardLayoutInputSource());
        NSData *data = property((__bridge TISInputSourceRef)layout, kTISPropertyUnicodeKeyLayoutData);
        UInt16 grave = KBGetLayoutType(LMGetKbdType()) == kKeyboardISO ? kVK_ISO_Section : kVK_ANSI_Grave;
        NSData *json = [NSJSONSerialization dataWithJSONObject:@{
            @"Sources": rows,
            @"Active": active ?: @"",
            @"PhysicalY": @(keyLabel(data, kVK_ANSI_Y)),
            @"PhysicalGrave": @(keyLabel(data, grave))
        } options:0 error:NULL];
        NSString *text = [[NSString alloc] initWithData:json encoding:NSUTF8StringEncoding];
        return text ? strdup(text.UTF8String) : NULL;
    }
}

void FreeInputSources(char *snapshot)
{
    free(snapshot);
}

int RefuseDisabledInputSource(void)
{
    @autoreleasepool {
        for (id entry in sources(true)) {
            TISInputSourceRef source = (__bridge TISInputSourceRef)entry;
            if ([property(source, kTISPropertyInputSourceType) isEqual:(__bridge NSString *)kTISTypeKeyboardLayout] &&
                ![property(source, kTISPropertyInputSourceIsEnabled) boolValue] &&
                [property(source, kTISPropertyInputSourceIsSelectCapable) boolValue]) {
                return TISSelectInputSource(source);
            }
        }

        return 0;
    }
}

int RestoreInputSource(const char *identifier)
{
    @autoreleasepool {
        NSString *expected = [NSString stringWithUTF8String:identifier];
        for (id entry in sources(false)) {
            TISInputSourceRef source = (__bridge TISInputSourceRef)entry;
            if ([property(source, kTISPropertyInputSourceID) isEqual:expected]) {
                return TISSelectInputSource(source);
            }
        }

        return paramErr;
    }
}
