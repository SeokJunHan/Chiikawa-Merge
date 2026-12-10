mergeInto(LibraryManager.library, {
  UsagiNicknameOpen: function (value, limit) {
    var field = Module.usagiNickname;
    if (!field) {
      field = document.createElement('input');
      field.type = 'text';
      field.lang = 'ko';
      field.autocomplete = 'nickname';
      field.setAttribute('aria-label', '닉네임');
      field.style.cssText = 'position:fixed;z-index:10;box-sizing:border-box;margin:0;padding:0 .45em;border:1px solid #aa9078;border-radius:6px;background:#fffaf3;color:#44332e;font-family:system-ui,sans-serif;';
      // Native IME owns each keystroke, including Enter used to commit a syllable.
      ['keydown', 'keyup', 'keypress'].forEach(function (type) {
        field.addEventListener(type, function (event) { event.stopPropagation(); });
      });
      field.addEventListener('compositionstart', function () { field.usagiComposing = true; });
      var limitNickname = function () {
        if (field.usagiComposing || field.value.length <= limit) return;
        var chars = Array.from(field.value.normalize('NFC'));
        if (chars.length > limit) field.value = chars.slice(0, limit).join('');
      };
      field.addEventListener('input', limitNickname);
      field.addEventListener('compositionend', function () {
        field.usagiComposing = false;
        limitNickname();
      });
      Module.canvas.parentNode.appendChild(field);
      Module.usagiNickname = field;
    }
    field.value = UTF8ToString(value);
    field.readOnly = false;
    field.focus();
  },

  UsagiNicknameLayout: function (x, y, width, height) {
    var field = Module.usagiNickname;
    var canvas = Module.canvas.getBoundingClientRect();
    var bounds = [canvas.left + x * canvas.width, canvas.top + y * canvas.height,
                  width * canvas.width, height * canvas.height];
    var key = bounds.join(',');
    if (field.usagiBounds === key) return;
    field.usagiBounds = key;
    ['left', 'top', 'width', 'height'].forEach(function (property, i) {
      field.style[property] = bounds[i] + 'px';
    });
    field.style.fontSize = Math.max(16, Math.min(32, bounds[3] * .45)) + 'px';
  },

  UsagiNicknameRead: function () {
    var field = Module.usagiNickname;
    if (!field || field.usagiComposing) return 0;
    var value = field.value.normalize('NFC');
    var length = lengthBytesUTF8(value) + 1;
    var buffer = _malloc(length);
    stringToUTF8(value, buffer, length);
    return buffer;
  },

  UsagiNicknameReadOnly: function (locked) {
    Module.usagiNickname.readOnly = !!locked;
  },

  UsagiNicknameClose: function () {
    var field = Module.usagiNickname;
    if (field) field.remove();
    Module.usagiNickname = null;
    Module.canvas.focus();
  }
});
