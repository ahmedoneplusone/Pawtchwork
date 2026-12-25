// Nyatto: the share sheet for the share card (Share.cs). Works with or without ARC.
#import <UIKit/UIKit.h>

extern "C" UIViewController* UnityGetGLViewController();

extern "C" void _PawShare(const char* path, const char* text)
{
    NSString* p = path ? [NSString stringWithUTF8String:path] : nil;
    NSString* t = text ? [NSString stringWithUTF8String:text] : @"";
    NSMutableArray* items = [NSMutableArray array];
    UIImage* img = p ? [UIImage imageWithContentsOfFile:p] : nil;
    if (img != nil) [items addObject:img];
    if (t.length > 0) [items addObject:t];
    if (items.count == 0) return;
    UIViewController* root = UnityGetGLViewController();
    if (root == nil) return;
    UIActivityViewController* vc = [[UIActivityViewController alloc] initWithActivityItems:items applicationActivities:nil];
    // iPad shows the sheet as a popover: anchor it to the middle of the screen
    UIPopoverPresentationController* pop = vc.popoverPresentationController;
    if (pop != nil)
    {
        pop.sourceView = root.view;
        pop.sourceRect = CGRectMake(root.view.bounds.size.width * 0.5, root.view.bounds.size.height * 0.5, 1, 1);
        pop.permittedArrowDirections = 0;
    }
    [root presentViewController:vc animated:YES completion:nil];
#if !__has_feature(objc_arc)
    [vc release];
#endif
}
