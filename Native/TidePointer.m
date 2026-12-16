#import <AppKit/AppKit.h>

static id monitor;
static NSPoint last;
static BOOL valid;

void TidePointerEnable(void) {
    if (monitor) return;
    NSEventMask mask = NSEventMaskMouseMoved | NSEventMaskLeftMouseDown | NSEventMaskLeftMouseUp |
        NSEventMaskRightMouseDown | NSEventMaskRightMouseUp | NSEventMaskOtherMouseDown |
        NSEventMaskOtherMouseUp | NSEventMaskLeftMouseDragged | NSEventMaskRightMouseDragged |
        NSEventMaskOtherMouseDragged | NSEventMaskScrollWheel;
    monitor = [NSEvent addLocalMonitorForEventsMatchingMask:mask handler:^NSEvent *(NSEvent *event) {
        NSWindow *window = event.window;
        NSView *view = window.contentView;
        valid = NO;
        if (window && window == NSApp.keyWindow && view) {
            NSPoint p = [view convertPoint:event.locationInWindow fromView:nil];
            NSRect bounds = view.bounds;
            if (NSPointInRect(p, bounds)) {
                last.x = (p.x - NSMinX(bounds)) / NSWidth(bounds);
                last.y = (p.y - NSMinY(bounds)) / NSHeight(bounds);
                if (view.isFlipped) last.y = 1 - last.y;
                valid = YES;
            }
        }
        return event;
    }];
}

int TidePointerRead(float *x, float *y) {
    if (!valid) return 0;
    *x = last.x;
    *y = last.y;
    return 1;
}

void TidePointerDisable(void) {
    if (monitor) [NSEvent removeMonitor:monitor];
    monitor = nil;
    valid = NO;
}
