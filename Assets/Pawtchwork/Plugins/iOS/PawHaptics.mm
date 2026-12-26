// Pawtchwork: tiny taptic bridge for iOS.
// style 0 light, 1 medium, 2 heavy, 3 success, 4 purr (a very soft tick, fired on every beat while a cat is petted)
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
        if (style == 4)
        {
            if (@available(iOS 13.0, *))
            {
                // kept for the whole run (fired many times a second while petting)
                static UIImpactFeedbackGenerator *soft = nil;
                if (soft == nil) soft = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleSoft];
                [soft impactOccurredWithIntensity:0.75];
                [soft prepare];         // the engine stays awake for the next beat
                return;
            }
            style = 0;
        }
        UIImpactFeedbackStyle s = UIImpactFeedbackStyleLight;
        if (style == 1) s = UIImpactFeedbackStyleMedium;
        else if (style == 2) s = UIImpactFeedbackStyleHeavy;
        UIImpactFeedbackGenerator *g = [[UIImpactFeedbackGenerator alloc] initWithStyle:s];
        [g prepare];
        [g impactOccurred];
    }
}
