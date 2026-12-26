#import <Foundation/Foundation.h>
#import <UserNotifications/UserNotifications.h>

// A gentle daily reminder, only when the player asks for one in Settings (Notify.cs). Local: nothing leaves the phone.
extern "C" {

// 0 not asked yet, 1 allowed, 2 refused
static int pawNotifyState = 0;

void _PawNotifySet(const char* title, const char* text, int hour, int minute)
{
    NSString* t = title ? [NSString stringWithUTF8String:title] : @"";
    NSString* b = text ? [NSString stringWithUTF8String:text] : @"";
    UNUserNotificationCenter* center = [UNUserNotificationCenter currentNotificationCenter];
    [center requestAuthorizationWithOptions:(UNAuthorizationOptionAlert | UNAuthorizationOptionSound)
                          completionHandler:^(BOOL granted, NSError* _Nullable error)
    {
        pawNotifyState = granted ? 1 : 2;
        if (!granted) return;
        UNMutableNotificationContent* content = [[UNMutableNotificationContent alloc] init];
        content.title = t;
        content.body = b;
        content.sound = [UNNotificationSound defaultSound];
        NSDateComponents* at = [[NSDateComponents alloc] init];
        at.hour = hour;
        at.minute = minute;
        UNCalendarNotificationTrigger* trigger = [UNCalendarNotificationTrigger triggerWithDateMatchingComponents:at repeats:YES];
        UNNotificationRequest* request = [UNNotificationRequest requestWithIdentifier:@"nyatto.daily" content:content trigger:trigger];
        [center removePendingNotificationRequestsWithIdentifiers:@[ @"nyatto.daily" ]];
        [center addNotificationRequest:request withCompletionHandler:nil];
    }];
}

void _PawNotifyClear()
{
    [[UNUserNotificationCenter currentNotificationCenter] removePendingNotificationRequestsWithIdentifiers:@[ @"nyatto.daily" ]];
}

int _PawNotifyState() { return pawNotifyState; }

}
