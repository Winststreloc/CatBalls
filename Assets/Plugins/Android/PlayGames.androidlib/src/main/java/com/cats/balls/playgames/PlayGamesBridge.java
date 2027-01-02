package com.cats.balls.playgames;

import android.app.Activity;
import android.content.Context;
import android.util.Log;

import com.google.android.gms.games.AuthenticationResult;
import com.google.android.gms.games.PlayGames;
import com.google.android.gms.tasks.Task;

/** Called from PlayGamesBackend in C#. The names are the ones in games-ids.xml. */
public final class PlayGamesBridge {
    private static final String TAG = "CatBalls";
    private static final int REQUEST_ACHIEVEMENTS = 9101;
    private static volatile boolean signedIn;

    private PlayGamesBridge() {}

    public static boolean isConfigured(Context context) {
        return !"0".equals(context.getString(R.string.app_id).trim());
    }

    public static boolean isSignedIn() {
        return signedIn;
    }

    /** Reads the result of the sign-in that the SDK does by itself at launch. */
    public static void checkSignIn(Activity activity) {
        activity.runOnUiThread(() ->
                PlayGames.getGamesSignInClient(activity).isAuthenticated().addOnCompleteListener(PlayGamesBridge::remember));
    }

    public static void signIn(Activity activity) {
        activity.runOnUiThread(() ->
                PlayGames.getGamesSignInClient(activity).signIn().addOnCompleteListener(PlayGamesBridge::remember));
    }

    public static void submitScore(Activity activity, String name, long score) {
        String id = find(activity, name);
        if (id == null) return;
        activity.runOnUiThread(() -> PlayGames.getLeaderboardsClient(activity).submitScore(id, score));
    }

    public static void unlock(Activity activity, String name) {
        String id = find(activity, name);
        if (id == null) return;
        activity.runOnUiThread(() -> PlayGames.getAchievementsClient(activity).unlock(id));
    }

    public static void showAchievements(Activity activity) {
        activity.runOnUiThread(() -> PlayGames.getAchievementsClient(activity).getAchievementsIntent()
                .addOnSuccessListener(intent -> activity.startActivityForResult(intent, REQUEST_ACHIEVEMENTS))
                .addOnFailureListener(error -> Log.w(TAG, "Play Games achievements", error)));
    }

    private static void remember(Task<AuthenticationResult> task) {
        signedIn = task.isSuccessful() && task.getResult().isAuthenticated();
        if (!task.isSuccessful()) Log.w(TAG, "Play Games sign-in", task.getException());
    }

    private static String find(Context context, String name) {
        int resource = context.getResources().getIdentifier(name, "string", context.getPackageName());
        if (resource != 0) return context.getString(resource);
        Log.w(TAG, name + " is missing in games-ids.xml");
        return null;
    }
}
