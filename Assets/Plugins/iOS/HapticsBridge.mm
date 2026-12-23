#import <UIKit/UIKit.h>

extern "C" {
    void _SR_TriggerImpact(int style) {
        dispatch_async(dispatch_get_main_queue(), ^{
            UIImpactFeedbackStyle feedbackStyle = UIImpactFeedbackStyleLight;
            if (style == 1) {
                feedbackStyle = UIImpactFeedbackStyleMedium;
            } else if (style >= 2) {
                feedbackStyle = UIImpactFeedbackStyleHeavy;
            }
            UIImpactFeedbackGenerator *generator = [[UIImpactFeedbackGenerator alloc] initWithStyle:feedbackStyle];
            [generator prepare];
            [generator impactOccurred];
        });
    }

    void _SR_TriggerNotification(int type) {
        dispatch_async(dispatch_get_main_queue(), ^{
            UINotificationFeedbackType notifType = UINotificationFeedbackTypeSuccess;
            if (type == 1) {
                notifType = UINotificationFeedbackTypeWarning;
            } else if (type >= 2) {
                notifType = UINotificationFeedbackTypeError;
            }
            UINotificationFeedbackGenerator *generator = [[UINotificationFeedbackGenerator alloc] initWithStyle:notifType];
            [generator prepare];
            [generator notificationOccurred:notifType];
        });
    }
}
