// Pawtchwork: tiny taptic bridge for iOS.
#import <UIKit/UIKit.h>

extern "C" void _PawHaptic(int style)
{
    if (@available(iOS 10.0, *))
    {
        if (style == 3)
        {
            UINotificationFeedbackGenerator *n = [[UINotificationFeedbackGenerator alloc] init];
            [n prepare];
            [n notificationOccurred:UINotificationFeedbackTypeSuccess];
            return;
        }
        UIImpactFeedbackStyle s = UIImpactFeedbackStyleLight;
        if (style == 1) s = UIImpactFeedbackStyleMedium;
        else if (style == 2) s = UIImpactFeedbackStyleHeavy;
        UIImpactFeedbackGenerator *g = [[UIImpactFeedbackGenerator alloc] initWithStyle:s];
        [g prepare];
        [g impactOccurred];
    }
}
