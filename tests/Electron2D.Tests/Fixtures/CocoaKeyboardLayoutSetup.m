#import <Carbon/Carbon.h>
#import <Foundation/Foundation.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

extern char *CopyInputSources(void);
extern int RestoreInputSource(const char *identifier);

static int inspect(void)
{
    char *sources = CopyInputSources();
    if (!sources) {
        fputs("TIS returned no input-source snapshot.\n", stderr);
        return 1;
    }
    puts(sources);
    free(sources);
    return 0;
}

static int configureGerman(bool enabled)
{
    NSArray *installed = CFBridgingRelease(TISCreateInputSourceList(NULL, true));
    for (id entry in installed) {
        TISInputSourceRef source = (__bridge TISInputSourceRef)entry;
        NSString *identifier = (__bridge NSString *)TISGetInputSourceProperty(source, kTISPropertyInputSourceID);
        if (![identifier isEqualToString:@"com.apple.keylayout.German"]) {
            continue;
        }

        NSNumber *state = (__bridge NSNumber *)TISGetInputSourceProperty(source, kTISPropertyInputSourceIsEnabled);
        OSStatus status = noErr;
        if (state.boolValue != enabled) {
            status = enabled ? TISEnableInputSource(source) : TISDisableInputSource(source);
        }
        printf("German input source: %s (OSStatus %d)\n", enabled ? "enable" : "disable", (int)status);
        return status == noErr ? 0 : 1;
    }

    fputs("Installed TIS source not found: com.apple.keylayout.German\n", stderr);
    return 1;
}

int main(int argc, const char *argv[])
{
    @autoreleasepool {
        if (argc == 2 && strcmp(argv[1], "inspect") == 0) {
            return inspect();
        }
        if (argc == 2 && strcmp(argv[1], "enable-german") == 0) {
            return configureGerman(true);
        }
        if (argc == 4 && strcmp(argv[1], "restore") == 0) {
            int status = RestoreInputSource(argv[2]);
            printf("Restore original source %s: OSStatus %d\n", argv[2], status);
            int german = configureGerman(strcmp(argv[3], "true") == 0);
            return status == noErr && german == 0 ? 0 : 1;
        }
        fputs("Expected inspect, enable-german or restore.\n", stderr);
        return 2;
    }
}
