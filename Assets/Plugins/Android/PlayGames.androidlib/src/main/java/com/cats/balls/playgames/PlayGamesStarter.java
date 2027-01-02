package com.cats.balls.playgames;

import android.content.ContentProvider;
import android.content.ContentValues;
import android.database.Cursor;
import android.net.Uri;

import com.google.android.gms.games.PlayGamesSdk;

/** Starts the SDK together with the app. It holds no data. */
public final class PlayGamesStarter extends ContentProvider {
    @Override
    public boolean onCreate() {
        if (PlayGamesBridge.isConfigured(getContext())) PlayGamesSdk.initialize(getContext());
        return true;
    }

    @Override
    public Cursor query(Uri uri, String[] projection, String selection, String[] args, String order) {
        return null;
    }

    @Override
    public String getType(Uri uri) {
        return null;
    }

    @Override
    public Uri insert(Uri uri, ContentValues values) {
        return null;
    }

    @Override
    public int delete(Uri uri, String selection, String[] args) {
        return 0;
    }

    @Override
    public int update(Uri uri, ContentValues values, String selection, String[] args) {
        return 0;
    }
}
