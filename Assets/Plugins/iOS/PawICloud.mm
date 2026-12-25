// iCloud key-value storage for Nyatto's cloud save (CloudSave.cs). Written so it is correct with or without ARC:
// nothing Objective-C is kept in a global, and strings handed to C# are malloc'ed (the IL2CPP marshaller frees them).
#import <Foundation/Foundation.h>
#include <string.h>
#include <stdlib.h>

extern "C" void UnitySendMessage(const char* obj, const char* method, const char* msg);

static char gPawListener[128] = { 0 };
static bool gPawObserving = false;

static NSString* PawNS(const char* s)
{
    return s != NULL ? [NSString stringWithUTF8String:s] : @"";
}

static char* PawDup(NSString* s)
{
    if (s == nil) return NULL;
    const char* u = [s UTF8String];
    if (u == NULL) return NULL;
    size_t n = strlen(u) + 1;
    char* r = (char*)malloc(n);
    memcpy(r, u, n);
    return r;
}

extern "C"
{
    // true when the player is signed in to iCloud on this device
    bool PawICloud_Available()
    {
        return [[NSFileManager defaultManager] ubiquityIdentityToken] != nil;
    }

    // starts listening for changes made on the player's other devices and asks for the latest values
    void PawICloud_Start(const char* listener)
    {
        strncpy(gPawListener, listener != NULL ? listener : "PawCloud", sizeof(gPawListener) - 1);
        if (!gPawObserving)
        {
            gPawObserving = true;
            [[NSNotificationCenter defaultCenter]
                addObserverForName:NSUbiquitousKeyValueStoreDidChangeExternallyNotification
                            object:[NSUbiquitousKeyValueStore defaultStore]
                             queue:[NSOperationQueue mainQueue]
                        usingBlock:^(NSNotification* note) {
                            NSNumber* reason = [[note userInfo] objectForKey:NSUbiquitousKeyValueStoreChangeReasonKey];
                            NSString* r = reason != nil ? [reason stringValue] : @"";
                            UnitySendMessage(gPawListener, "OnICloudChanged", [r UTF8String]);
                        }];
        }
        [[NSUbiquitousKeyValueStore defaultStore] synchronize];
    }

    char* PawICloud_Get(const char* key)
    {
        return PawDup([[NSUbiquitousKeyValueStore defaultStore] stringForKey:PawNS(key)]);
    }

    void PawICloud_Set(const char* key, const char* value)
    {
        NSUbiquitousKeyValueStore* store = [NSUbiquitousKeyValueStore defaultStore];
        [store setString:PawNS(value) forKey:PawNS(key)];
        [store synchronize];
    }
}
