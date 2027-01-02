#import <GameKit/GameKit.h>
#import <UIKit/UIKit.h>

extern UIViewController* UnityGetGLViewController(void);

// Everything here runs on the main thread, which is also Unity's thread on iOS.
static BOOL gSignedIn = NO;
static BOOL gKnowsCompleted = NO;
static NSMutableSet<NSString*>* gCompleted = nil;

@interface CBGameCenterCloser : NSObject <GKGameCenterControllerDelegate>
@end

@implementation CBGameCenterCloser
- (void)gameCenterViewControllerDidFinish:(GKGameCenterViewController*)controller
{
    [controller dismissViewControllerAnimated:YES completion:nil];
}
@end

static CBGameCenterCloser* gCloser = nil;

extern "C"
{
    void _CB_GameCenterStart(void)
    {
        GKLocalPlayer.localPlayer.authenticateHandler = ^(UIViewController* signInWindow, NSError* error) {
            gSignedIn = NO;
            if (signInWindow != nil)
            {
                [UnityGetGLViewController() presentViewController:signInWindow animated:YES completion:nil];
                return;
            }
            if (!GKLocalPlayer.localPlayer.isAuthenticated) return;

            // Game Center shows the banner again for an achievement that is reported twice, so learn what the player has.
            [GKAchievement loadAchievementsWithCompletionHandler:^(NSArray<GKAchievement*>* achievements, NSError* loadError) {
                dispatch_async(dispatch_get_main_queue(), ^{
                    gCompleted = [NSMutableSet set];
                    for (GKAchievement* achievement in achievements)
                        if (achievement.completed) [gCompleted addObject:achievement.identifier];
                    gKnowsCompleted = loadError == nil;
                    gSignedIn = GKLocalPlayer.localPlayer.isAuthenticated;
                });
            }];
        };
    }

    bool _CB_GameCenterSignedIn(void)
    {
        return gSignedIn;
    }

    void _CB_GameCenterSubmit(const char* leaderboardId, long long score)
    {
        [GKLeaderboard submitScore:(NSInteger)score
                           context:0
                            player:GKLocalPlayer.localPlayer
                    leaderboardIDs:@[ [NSString stringWithUTF8String:leaderboardId] ]
                 completionHandler:^(NSError* error) {
                     if (error != nil) NSLog(@"[CatBalls] Game Center score: %@", error.localizedDescription);
                 }];
    }

    void _CB_GameCenterUnlock(const char* achievementId)
    {
        NSString* identifier = [NSString stringWithUTF8String:achievementId];
        if ([gCompleted containsObject:identifier]) return;
        [gCompleted addObject:identifier];

        GKAchievement* achievement = [[GKAchievement alloc] initWithIdentifier:identifier];
        achievement.percentComplete = 100.0;
        achievement.showsCompletionBanner = gKnowsCompleted;
        [GKAchievement reportAchievements:@[ achievement ]
                    withCompletionHandler:^(NSError* error) {
                        if (error != nil) NSLog(@"[CatBalls] Game Center achievement: %@", error.localizedDescription);
                    }];
    }

    void _CB_GameCenterShowAchievements(void)
    {
        if (gCloser == nil) gCloser = [CBGameCenterCloser new];
        GKGameCenterViewController* controller =
            [[GKGameCenterViewController alloc] initWithState:GKGameCenterViewControllerStateAchievements];
        controller.gameCenterDelegate = gCloser;
        [UnityGetGLViewController() presentViewController:controller animated:YES completion:nil];
    }
}
