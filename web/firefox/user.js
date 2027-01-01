// Onyx for Firefox: lets Firefox read the two files in the folder "chrome", puts Windows' glass behind its window, and paints its menus itself so they match the rest.
user_pref("toolkit.legacyUserProfileCustomizations.stylesheets", true);
user_pref("widget.windows.mica", true);
user_pref("widget.windows.mica.toplevel-backdrop", 2);
user_pref("widget.windows.mica.popups", 0);
