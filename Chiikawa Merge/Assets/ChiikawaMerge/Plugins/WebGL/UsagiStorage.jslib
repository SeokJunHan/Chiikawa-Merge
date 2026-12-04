mergeInto(LibraryManager.library, {
  // itch.io changes the page path on every upload, which moves PlayerPrefs; localStorage is keyed by origin only.
  // html-classic.itch.zone is shared by every itch game, so keys are namespaced to this game.
  UsagiStorageGet: function (key) {
    var value;
    try { value = window.localStorage.getItem('chiikawa-merge/' + UTF8ToString(key)); }
    catch (e) { return 0; }
    if (value === null) return 0;
    var length = lengthBytesUTF8(value) + 1;
    var buffer = _malloc(length);
    stringToUTF8(value, buffer, length);
    return buffer;
  },

  UsagiStorageSet: function (key, value) {
    try { window.localStorage.setItem('chiikawa-merge/' + UTF8ToString(key), UTF8ToString(value)); }
    catch (e) { }
  },

  UsagiStorageDelete: function (key) {
    try { window.localStorage.removeItem('chiikawa-merge/' + UTF8ToString(key)); }
    catch (e) { }
  }
});
