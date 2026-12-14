// Used by ExitToStart.cs: reloads the web page so the "Jugar" (Play) screen appears again.
mergeInto(LibraryManager.library, {
  GuardianesReloadPage: function () {
    window.location.reload();
  }
});
