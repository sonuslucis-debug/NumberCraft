(function () {
  'use strict';

  var MAX_HISTORY = 25;
  var STORAGE = {
    theme: 'numbercraft.theme',
    options: 'numbercraft.options',
    history: 'numbercraft.history',
    customRadix: 'numbercraft.customRadix'
  };

  var BASE_NAMES = {
    2: 'Binary',
    3: 'Ternary',
    4: 'Quaternary',
    5: 'Quinary',
    6: 'Senary',
    7: 'Septenary',
    8: 'Octal',
    10: 'Decimal',
    12: 'Duodecimal',
    16: 'Hexadecimal',
    20: 'Vigesimal',
    32: 'Base 32',
    36: 'Base 36'
  };

  var GROUP_SIZES = { 2: 4, 3: 3, 8: 3, 10: 3, 16: 4 };
  var PREFIXES = { 2: '0b', 8: '0o', 16: '0x' };
  var REFERENCE_BASES = [10, 2, 8, 16, 3, 4, 5, 6, 7, 12, 20, 32, 36];

  var state = {
    bridge: null,
    requestId: 0,
    latestId: 0,
    pendingTimer: null,
    pending: null,
    source: { radix: 10, text: '' },
    lastSource: null,
    last: null,
    customRadix: 3,
    options: { prefix: true, group: true, upper: true },
    history: [],
    historyTimer: null,
    statusTimer: null,
    theme: 'light'
  };

  var el = {};

  /* ---------------------------------------------------------------------- */
  /* Initialisation                                                          */
  /* ---------------------------------------------------------------------- */

  function init() {
    cacheElements();
    loadPrefs();
    buildCustomSelect();
    buildReference();
    bindEvents();
    connectBridge();
    initTheme();
    updateOptionButtons();
    renderHistory();
    resetAnalysis();
    setCopyEnabled(false);

    if (!state.bridge) {
      el.converterMeta.textContent = 'Desktop engine not connected';
      setStatus('Preview mode — run the desktop app to convert', 'error');
    } else {
      setStatus('Ready');
    }
  }

  function cacheElements() {
    el.workspace = document.querySelector('.workspace');
    el.viewConverter = document.getElementById('view-converter');
    el.viewReference = document.getElementById('view-reference');
    el.converterMeta = document.getElementById('converter-meta');
    el.inlineStatus = document.getElementById('inline-status');
    el.converterError = document.getElementById('converter-error');
    el.bases = document.querySelector('.nc-bases');
    el.moreBases = document.querySelector('.nc-more');
    el.base10 = document.getElementById('base-10');
    el.base2 = document.getElementById('base-2');
    el.base8 = document.getElementById('base-8');
    el.base16 = document.getElementById('base-16');
    el.baseCustom = document.getElementById('base-custom');
    el.customRadix = document.getElementById('custom-radix');
    el.customLabel = document.getElementById('custom-label');
    el.widthGrid = document.getElementById('width-grid');
    el.encodingList = document.getElementById('encoding-list');
    el.properties = document.getElementById('properties');
    el.propsMeta = document.getElementById('props-meta');
    el.historyList = document.getElementById('history-list');
    el.historyMeta = document.getElementById('history-meta');
    el.historyClear = document.getElementById('history-clear');
    el.status = document.getElementById('status');
    el.themeToggle = document.getElementById('theme-toggle');
    el.aboutBackdrop = document.getElementById('about-backdrop');
    el.aboutOpen = document.getElementById('about-open');
    el.aboutClose = document.getElementById('about-close');
    el.aboutOk = document.getElementById('about-ok');
    el.repoLink = document.getElementById('repo-link');
    el.siteLink = document.getElementById('site-link');
    el.referenceBody = document.getElementById('reference-body');
    el.clearAll = document.getElementById('clear-all');
    el.copyDecimal = document.getElementById('copy-decimal');
  }

  function bindEvents() {
    allInputs().forEach(function (input) {
      input.addEventListener('input', onInput);
      input.addEventListener('blur', onBlur);
      input.addEventListener('keydown', onInputKeyDown);
    });

    el.customRadix.addEventListener('change', onCustomRadixChange);

    document.querySelectorAll('[data-option]').forEach(function (button) {
      button.addEventListener('click', function () {
        toggleOption(button.dataset.option);
      });
    });

    document.querySelectorAll('[data-copy]').forEach(function (button) {
      button.addEventListener('click', function () {
        copyBase(button.dataset.copy);
      });
    });

    el.copyDecimal.addEventListener('click', copyDecimalValue);
    el.clearAll.addEventListener('click', clearAll);
    el.historyClear.addEventListener('click', clearHistory);

    document.querySelectorAll('.nav-tab').forEach(function (tab) {
      tab.addEventListener('click', function () {
        showView(tab.dataset.view);
      });
    });

    el.themeToggle.addEventListener('click', function () {
      applyTheme(state.theme === 'dark' ? 'light' : 'dark', true);
    });

    el.aboutOpen.addEventListener('click', openAbout);
    el.aboutClose.addEventListener('click', closeAbout);
    el.aboutOk.addEventListener('click', closeAbout);

    el.aboutBackdrop.addEventListener('click', function (event) {
      if (event.target === el.aboutBackdrop) {
        closeAbout();
      }
    });

    el.repoLink.addEventListener('click', function (event) {
      event.preventDefault();
      openExternal(el.repoLink.href);
    });

    el.siteLink.addEventListener('click', function (event) {
      event.preventDefault();
      openExternal(el.siteLink.href);
    });

    document.addEventListener('keydown', onGlobalKeyDown);

    setInterval(function () {
      if (state.history.length > 0) {
        renderHistory();
      }
    }, 60000);
  }

  /* ---------------------------------------------------------------------- */
  /* Bridge                                                                  */
  /* ---------------------------------------------------------------------- */

  function connectBridge() {
    var external = window.external;

    if (external &&
        typeof external.receiveMessage === 'function' &&
        typeof external.sendMessage === 'function') {
      state.bridge = external;
      external.receiveMessage(onBridgeMessage);
    }
  }

  function sendConvert(radix, text) {
    if (!state.bridge) {
      setStatus('Conversion engine unavailable', 'error');
      return;
    }

    var id = ++state.requestId;
    state.latestId = id;
    state.pending = { id: id, radix: radix, text: text };

    try {
      state.bridge.sendMessage(JSON.stringify({
        id: id,
        op: 'convert',
        radix: radix,
        text: text,
        customRadix: state.customRadix,
        prefix: state.options.prefix,
        group: state.options.group,
        upper: state.options.upper
      }));
    } catch (error) {
      setStatus('Could not reach the conversion engine', 'error');
    }
  }

  function onBridgeMessage(message) {
    var response;

    try {
      response = JSON.parse(message);
    } catch (error) {
      return;
    }

    if (!response || typeof response.id !== 'number') {
      return;
    }

    if (response.id !== state.latestId) {
      return;
    }

    applyResponse(response);
  }

  function applyResponse(response) {
    if (response.empty) {
      state.last = null;
      state.lastSource = state.pending ? { radix: state.pending.radix, text: state.pending.text } : null;
      clearAllFields(false);
      resetAnalysis();
      setCopyEnabled(false);
      el.converterMeta.textContent = 'Type in any field';
      setInlineStatus('Ready');
      setStatus('Ready');
      clearError();
      return;
    }

    if (!response.ok) {
      showError(response.error || 'That value is not valid.');
      return;
    }

    clearError();
    state.last = response;
    state.lastSource = state.pending ? { radix: state.pending.radix, text: state.pending.text } : null;

    var active = document.activeElement;
    var values = response.values || {};

    Object.keys(values).forEach(function (key) {
      inputsForRadix(Number(key)).forEach(function (input) {
        if (input === active) {
          return;
        }

        input.value = values[key];
      });
    });

    updateCounts(values);
    renderAnalysis(response.analysis);
    setCopyEnabled(true);

    var radix = state.lastSource ? state.lastSource.radix : state.source.radix;
    var sourceValue = values[String(radix)] || '';
    var digits = countDigits(sourceValue);
    var digitWord = digits === 1 ? 'digit' : 'digits';

    el.converterMeta.textContent =
      baseName(radix) + ' · base ' + radix + ' · ' + digits.toLocaleString('en-US') + ' ' + digitWord;

    if (response.analysis) {
      setInlineStatus(
        preview(response.analysis.decimal, 26) + ' decimal · ' +
        formatInteger(response.analysis.bitLength) + ' bits');
      scheduleHistory(response.analysis.decimal, radix);
    }

    setStatus('Ready');
  }

  /* ---------------------------------------------------------------------- */
  /* Input handling                                                          */
  /* ---------------------------------------------------------------------- */

  function allInputs() {
    return Array.prototype.slice.call(document.querySelectorAll('input[data-radix]'));
  }

  function resolveRadix(input) {
    return input.dataset.radix === 'custom' ? state.customRadix : Number(input.dataset.radix);
  }

  function inputsForRadix(radix) {
    return allInputs().filter(function (input) {
      return resolveRadix(input) === radix;
    });
  }

  function onInput(event) {
    var input = event.target;
    var radix = resolveRadix(input);

    state.source = { radix: radix, text: input.value };
    clearError();
    scheduleConvert(radix, input.value);
  }

  function onInputKeyDown(event) {
    if (event.key === 'Enter') {
      event.preventDefault();
      event.target.blur();
    }
  }

  function onBlur(event) {
    var input = event.target;

    if (!state.last || !state.last.values || !state.lastSource) {
      return;
    }

    if (input.classList.contains('is-invalid')) {
      return;
    }

    var radix = resolveRadix(input);

    if (state.lastSource.radix !== radix || state.lastSource.text !== input.value) {
      return;
    }

    var formatted = state.last.values[String(radix)];

    if (formatted) {
      input.value = formatted;
    }
  }

  function scheduleConvert(radix, text) {
    clearTimeout(state.pendingTimer);

    if (text.trim() === '') {
      sendConvert(radix, text);
      return;
    }

    state.pendingTimer = setTimeout(function () {
      sendConvert(radix, text);
    }, 20);
  }

  function clearAll() {
    clearTimeout(state.pendingTimer);
    clearAllFields(false);
    state.last = null;
    state.lastSource = null;
    state.source = { radix: 10, text: '' };
    clearError();
    resetAnalysis();
    setCopyEnabled(false);
    el.converterMeta.textContent = 'Type in any field';
    setInlineStatus('Ready');
    setStatus('Cleared');
    el.base10.focus();
  }

  function clearAllFields(focus) {
    allInputs().forEach(function (input) {
      input.value = '';
    });

    document.querySelectorAll('[data-count]').forEach(function (span) {
      span.textContent = '';
    });

    if (focus) {
      el.base10.focus();
    }
  }

  function updateCounts(values) {
    document.querySelectorAll('[data-count]').forEach(function (span) {
      var radix = Number(span.dataset.count);
      var value = values[String(radix)];

      if (!value) {
        span.textContent = '';
        return;
      }

      var digits = countDigits(value);
      span.textContent = digits.toLocaleString('en-US') + (digits === 1 ? ' digit' : ' digits');
    });
  }

  /* ---------------------------------------------------------------------- */
  /* Display options                                                         */
  /* ---------------------------------------------------------------------- */

  function toggleOption(name) {
    if (!Object.prototype.hasOwnProperty.call(state.options, name)) {
      return;
    }

    state.options[name] = !state.options[name];
    updateOptionButtons();
    save(STORAGE.options, JSON.stringify(state.options));

    if (state.source.text.trim() !== '') {
      sendConvert(state.source.radix, state.source.text);
    }
  }

  function updateOptionButtons() {
    document.querySelectorAll('[data-option]').forEach(function (button) {
      var enabled = !!state.options[button.dataset.option];
      button.classList.toggle('is-active', enabled);
      button.setAttribute('aria-pressed', String(enabled));
    });
  }

  function buildCustomSelect() {
    for (var radix = 2; radix <= 36; radix++) {
      var option = document.createElement('option');
      option.value = String(radix);
      option.textContent = String(radix);
      el.customRadix.appendChild(option);
    }

    el.customRadix.value = String(state.customRadix);
    el.customLabel.textContent = String(state.customRadix);
  }

  function onCustomRadixChange() {
    var previous = state.customRadix;
    var radix = Number(el.customRadix.value);

    if (radix < 2 || radix > 36) {
      return;
    }

    state.customRadix = radix;
    el.customLabel.textContent = String(radix);
    save(STORAGE.customRadix, String(radix));

    // Only reinterpret the custom field when it was the field being edited.
    // Otherwise changing the selector would silently change the number.
    if (state.source.radix === previous && el.baseCustom.value.trim() !== '') {
      state.source = { radix: radix, text: el.baseCustom.value };
      sendConvert(radix, el.baseCustom.value);
    } else if (state.source.text.trim() !== '') {
      sendConvert(state.source.radix, state.source.text);
    }
  }

  /* ---------------------------------------------------------------------- */
  /* Analysis rendering                                                      */
  /* ---------------------------------------------------------------------- */

  function renderAnalysis(analysis) {
    if (!analysis) {
      resetAnalysis();
      return;
    }

    el.propsMeta.textContent = analysis.sign + ' · ' + (analysis.isEven ? 'even' : 'odd');

    var rows = [
      ['Sign', analysis.sign, ''],
      ['Bit length', formatInteger(analysis.bitLength), ''],
      ['Bytes', formatInteger(analysis.byteLength), ''],
      ['Decimal digits', formatInteger(analysis.decimalDigits), ''],
      ['Parity', analysis.isEven ? 'Even' : 'Odd', ''],
      ['Power of two', analysis.isPowerOfTwo ? 'Yes' : 'No', analysis.isPowerOfTwo ? 'is-good' : 'is-dim']
    ];

    var fragment = document.createDocumentFragment();

    rows.forEach(function (row) {
      var dt = document.createElement('dt');
      dt.textContent = row[0];

      var dd = document.createElement('dd');
      dd.textContent = row[1];

      if (row[2]) {
        dd.className = row[2];
      }

      fragment.appendChild(dt);
      fragment.appendChild(dd);
    });

    el.properties.replaceChildren(fragment);
    renderWidths(analysis.widths || []);
    renderEncodings(analysis.encodings || {});
  }

  function renderWidths(widths) {
    el.widthGrid.replaceChildren();

    if (!widths.length) {
      var empty = document.createElement('div');
      empty.className = 'nc-empty';
      empty.textContent = 'Enter a number to see the 8, 16, 32 and 64-bit patterns.';
      el.widthGrid.appendChild(empty);
      return;
    }

    widths.forEach(function (width) {
      var fits = width.fitsSigned || width.fitsUnsigned;
      var badge = width.fitsSigned ? 'Fits signed' : (width.fitsUnsigned ? 'Fits unsigned' : 'Overflow');
      var badgeClass = fits ? 'badge--success' : 'badge--danger';

      var card = document.createElement('div');
      card.className = 'nc-width';

      card.innerHTML =
        '<div class="nc-width__head">' +
          '<span class="nc-width__name">' + escapeHtml(width.width) + '-bit</span>' +
          '<span class="badge ' + badgeClass + '">' + badge + '</span>' +
        '</div>' +
        '<div class="nc-width__binary">' + escapeHtml(width.binary) + '</div>' +
        '<div class="nc-width__meta">' +
          '<span><span class="tag">Hex</span><span class="val">' + escapeHtml(width.hex) + '</span></span>' +
          '<span><span class="tag">Unsigned</span><span class="val">' + escapeHtml(width.unsignedValue) + '</span></span>' +
          '<span><span class="tag">Signed</span><span class="val">' + escapeHtml(width.signedValue) + '</span></span>' +
        '</div>';

      el.widthGrid.appendChild(card);
    });
  }

  function renderEncodings(encodings) {
    el.encodingList.replaceChildren();

    addEncodingRow('Roman', encodings.roman || '—', {
      copyValue: encodings.roman,
      dim: !encodings.roman
    });

    if (encodings.codePoint) {
      var printable = encodings.isPrintable && encodings.character && encodings.character !== ' ';
      var glyph = printable ? encodings.character : (encodings.asciiName || '·');
      var glyphClass = printable ? 'nc-enc__char' : 'nc-enc__char nc-enc__char--name';
      var subtitle = [encodings.codePoint, encodings.block, encodings.category].filter(Boolean).join(' · ');

      addEncodingRow('Unicode', null, {
        html: '<span class="' + glyphClass + '">' + escapeHtml(glyph) + '</span>' +
              '<span class="nc-enc__sub">' + escapeHtml(subtitle) + '</span>',
        copyValue: encodings.character || encodings.codePoint
      });
    } else {
      addEncodingRow('Unicode', '—', { dim: true });
    }

    addEncodingRow('UTF-8', encodings.utf8 || '—', {
      mono: true,
      copyValue: encodings.utf8,
      dim: !encodings.utf8
    });

    addEncodingRow('UTF-16', encodings.utf16 || '—', {
      mono: true,
      copyValue: encodings.utf16,
      dim: !encodings.utf16
    });

    addEncodingRow('UTF-32', encodings.utf32 || '—', {
      mono: true,
      copyValue: encodings.utf32,
      dim: !encodings.utf32
    });

    addEncodingRow('Base64', encodings.base64 || '—', {
      mono: true,
      copyValue: encodings.base64,
      dim: !encodings.base64
    });

    addEncodingRow('HTML', encodings.htmlEntity || '—', {
      mono: true,
      copyValue: encodings.htmlEntity,
      dim: !encodings.htmlEntity
    });

    addEncodingRow('IPv4', encodings.ipv4 || '—', {
      mono: true,
      copyValue: encodings.ipv4,
      dim: !encodings.ipv4
    });

    addEncodingRow('IPv6', encodings.ipv6 || '—', {
      mono: true,
      copyValue: encodings.ipv6,
      dim: !encodings.ipv6
    });

    if (encodings.cssColor) {
      addEncodingRow('CSS colour', null, {
        html: '<span class="nc-swatch" style="background:' + escapeHtml(encodings.cssColor) + '"></span>' +
              escapeHtml(encodings.cssColor) + ' · ' + escapeHtml(encodings.cssRgb || ''),
        copyValue: encodings.cssColor
      });
    } else {
      addEncodingRow('CSS colour', '—', { dim: true });
    }
  }

  function addEncodingRow(label, text, options) {
    options = options || {};

    var row = document.createElement('div');
    row.className = 'nc-enc__row';

    var labelEl = document.createElement('span');
    labelEl.className = 'nc-enc__label';
    labelEl.textContent = label;

    var valueEl = document.createElement('div');
    valueEl.className = 'nc-enc__value' +
      (options.mono ? ' nc-enc__value--mono' : '') +
      (options.dim ? ' nc-enc__value--dim' : '');

    if (options.html) {
      valueEl.innerHTML = options.html;
    } else {
      valueEl.textContent = text == null ? '—' : text;
    }

    var copy = document.createElement('button');
    copy.type = 'button';
    copy.className = 'btn btn--ghost btn--sm nc-enc__copy';
    copy.textContent = 'Copy';
    copy.disabled = !options.copyValue;
    copy.addEventListener('click', function () {
      copyText(options.copyValue, label);
    });

    row.appendChild(labelEl);
    row.appendChild(valueEl);
    row.appendChild(copy);
    el.encodingList.appendChild(row);
  }

  function resetAnalysis() {
    el.propsMeta.textContent = '—';
    el.properties.innerHTML = '<dt>Value</dt><dd class="is-dim">Enter a number</dd>';
    el.widthGrid.innerHTML = '<div class="nc-empty">Enter a number to see the 8, 16, 32 and 64-bit patterns.</div>';
    el.encodingList.innerHTML = '<div class="nc-empty">Roman, Unicode, network and colour forms appear here.</div>';
  }

  /* ---------------------------------------------------------------------- */
  /* Errors and status                                                       */
  /* ---------------------------------------------------------------------- */

  function showError(message) {
    clearTimeout(state.statusTimer);
    el.converterError.textContent = message;
    el.converterError.hidden = false;

    var active = document.activeElement;

    if (active && active.matches && active.matches('input[data-radix]')) {
      active.classList.add('is-invalid');
    }

    el.bases.classList.add('is-stale');

    if (el.moreBases) {
      el.moreBases.classList.add('is-stale');
    }

    // The counts describe the previous valid values, so hide them until the
    // input is valid again.
    document.querySelectorAll('[data-count]').forEach(function (span) {
      span.textContent = '';
    });

    setInlineStatus('Check the highlighted field');
    resetAnalysis();
    setCopyEnabled(false);
    setStatus(message, 'error');
  }

  function revertToLastValid() {
    var hadError = !el.converterError.hidden;

    clearError();

    if (!hadError) {
      setStatus('Ready');
      return;
    }

    if (!state.last || !state.last.values || !state.last.analysis) {
      clearAllFields(false);
      setInlineStatus('Ready');
      setStatus('Ready');
      return;
    }

    var values = state.last.values;

    allInputs().forEach(function (input) {
      var value = values[String(resolveRadix(input))];

      if (value) {
        input.value = value;
      }
    });

    updateCounts(values);
    renderAnalysis(state.last.analysis);
    setCopyEnabled(true);

    state.source = state.lastSource
      ? { radix: state.lastSource.radix, text: state.lastSource.text }
      : state.source;

    setInlineStatus(
      preview(state.last.analysis.decimal, 26) + ' decimal · ' +
      formatInteger(state.last.analysis.bitLength) + ' bits');

    setStatus('Reverted to the last valid value');
  }

  function clearError() {
    el.converterError.hidden = true;
    el.converterError.textContent = '';
    el.bases.classList.remove('is-stale');

    if (el.moreBases) {
      el.moreBases.classList.remove('is-stale');
    }

    allInputs().forEach(function (input) {
      input.classList.remove('is-invalid');
    });
  }

  function setStatus(message, kind) {
    el.status.textContent = message;
    el.status.classList.remove('status-line--success', 'status-line--error');

    if (kind === 'success') {
      el.status.classList.add('status-line--success');
    } else if (kind === 'error') {
      el.status.classList.add('status-line--error');
    }

    clearTimeout(state.statusTimer);

    if (kind === 'success') {
      state.statusTimer = setTimeout(function () {
        setStatus('Ready');
      }, 2500);
    }
  }

  function setCopyEnabled(enabled) {
    document.querySelectorAll('[data-copy], #copy-decimal').forEach(function (button) {
      button.disabled = !enabled;
    });
  }

  /* ---------------------------------------------------------------------- */
  /* Clipboard                                                               */
  /* ---------------------------------------------------------------------- */

  function copyBase(key) {
    var radix = key === 'custom' ? state.customRadix : Number(key);
    var value = state.last && state.last.values ? state.last.values[String(radix)] : '';

    if (!value) {
      setStatus('Nothing to copy yet');
      return;
    }

    copyText(value, radix === 10 ? 'decimal' : 'base ' + radix);
  }

  function copyDecimalValue() {
    var value = state.last && state.last.analysis
      ? state.last.analysis.decimal
      : el.base10.value.trim();

    if (!value) {
      setStatus('Nothing to copy yet');
      return;
    }

    copyText(value, 'decimal');
  }

  function copyText(text, label) {
    if (!text) {
      return;
    }

    var done = function () {
      setStatus('Copied ' + label + ' · ' + preview(text, 36), 'success');
    };

    if (navigator.clipboard && navigator.clipboard.writeText) {
      navigator.clipboard.writeText(text).then(done).catch(function () {
        fallbackCopy(text);
        done();
      });
    } else {
      fallbackCopy(text);
      done();
    }
  }

  function fallbackCopy(text) {
    var area = document.createElement('textarea');
    area.value = text;
    area.setAttribute('readonly', '');
    area.style.position = 'fixed';
    area.style.top = '-1000px';
    area.style.opacity = '0';
    document.body.appendChild(area);
    area.select();

    try {
      document.execCommand('copy');
    } catch (error) {
      /* Nothing else to try. */
    }

    document.body.removeChild(area);
  }

  /* ---------------------------------------------------------------------- */
  /* History                                                                 */
  /* ---------------------------------------------------------------------- */

  function scheduleHistory(decimal, radix) {
    clearTimeout(state.historyTimer);
    state.historyTimer = setTimeout(function () {
      pushHistory(decimal, radix);
    }, 900);
  }

  function pushHistory(decimal, radix) {
    if (!decimal) {
      return;
    }

    if (state.history.length > 0 && state.history[0].decimal === decimal) {
      return;
    }

    state.history.unshift({ decimal: decimal, radix: radix, at: Date.now() });

    if (state.history.length > MAX_HISTORY) {
      state.history.length = MAX_HISTORY;
    }

    save(STORAGE.history, JSON.stringify(state.history));
    renderHistory();
  }

  function renderHistory() {
    el.historyList.replaceChildren();

    if (state.history.length === 0) {
      var empty = document.createElement('div');
      empty.className = 'nc-empty';
      empty.textContent = 'Conversions you make will appear here.';
      el.historyList.appendChild(empty);
    } else {
      state.history.forEach(function (entry) {
        var item = document.createElement('button');
        item.type = 'button';
        item.className = 'nc-history__item';
        item.title = 'Restore ' + entry.decimal;

        var value = document.createElement('span');
        value.className = 'nc-history__value';
        value.textContent = entry.decimal;

        var meta = document.createElement('span');
        meta.className = 'nc-history__meta';
        meta.textContent = 'base ' + entry.radix + ' · ' + relativeTime(entry.at);

        item.appendChild(value);
        item.appendChild(meta);
        item.addEventListener('click', function () {
          restoreHistory(entry);
        });
        el.historyList.appendChild(item);
      });
    }

    el.historyMeta.textContent = state.history.length +
      (state.history.length === 1 ? ' entry' : ' entries');
    el.historyClear.disabled = state.history.length === 0;
  }

  function restoreHistory(entry) {
    el.base10.value = entry.decimal;
    el.base10.focus();
    el.base10.setSelectionRange(entry.decimal.length, entry.decimal.length);
    state.source = { radix: 10, text: entry.decimal };
    sendConvert(10, entry.decimal);
    setStatus('Restored ' + preview(entry.decimal, 36));
  }

  function clearHistory() {
    state.history = [];
    save(STORAGE.history, '[]');
    renderHistory();
    setStatus('History cleared');
  }

  /* ---------------------------------------------------------------------- */
  /* Theme                                                                   */
  /* ---------------------------------------------------------------------- */

  function initTheme() {
    var stored = null;

    try {
      stored = localStorage.getItem(STORAGE.theme);
    } catch (error) {
      /* Storage unavailable. */
    }

    var prefersDark = window.matchMedia && window.matchMedia('(prefers-color-scheme: dark)').matches;
    var theme = stored === 'dark' || stored === 'light' ? stored : (prefersDark ? 'dark' : 'light');

    applyTheme(theme, false);

    if (window.matchMedia) {
      var media = window.matchMedia('(prefers-color-scheme: dark)');
      var onChange = function (event) {
        var current = null;

        try {
          current = localStorage.getItem(STORAGE.theme);
        } catch (error) {
          /* Storage unavailable. */
        }

        if (current !== 'dark' && current !== 'light') {
          applyTheme(event.matches ? 'dark' : 'light', false);
        }
      };

      if (media.addEventListener) {
        media.addEventListener('change', onChange);
      } else if (media.addListener) {
        media.addListener(onChange);
      }
    }
  }

  function applyTheme(theme, persist) {
    state.theme = theme === 'dark' ? 'dark' : 'light';

    var dark = state.theme === 'dark';
    document.documentElement.dataset.theme = state.theme;
    document.getElementById('theme-light').disabled = dark;
    document.getElementById('theme-dark').disabled = !dark;

    el.themeToggle.textContent = dark ? 'Light' : 'Dark';
    el.themeToggle.setAttribute('aria-label', dark ? 'Switch to the light theme' : 'Switch to the dark theme');

    if (persist) {
      save(STORAGE.theme, state.theme);
    }
  }

  /* ---------------------------------------------------------------------- */
  /* Views and dialogs                                                       */
  /* ---------------------------------------------------------------------- */

  function showView(name) {
    var converter = name !== 'reference';

    el.viewConverter.hidden = !converter;
    el.viewReference.hidden = converter;

    document.querySelectorAll('.nav-tab').forEach(function (tab) {
      var active = tab.dataset.view === name;
      tab.classList.toggle('is-active', active);
      tab.setAttribute('aria-selected', String(active));
    });

    el.workspace.scrollTop = 0;
  }

  function openAbout() {
    el.aboutBackdrop.hidden = false;
    el.aboutClose.focus();
  }

  function closeAbout() {
    el.aboutBackdrop.hidden = true;
    el.aboutOpen.focus();
  }

  function openExternal(url) {
    if (state.bridge) {
      state.bridge.sendMessage(JSON.stringify({
        id: ++state.requestId,
        op: 'openUrl',
        url: url
      }));
    } else {
      window.open(url, '_blank', 'noopener');
    }
  }

  function onGlobalKeyDown(event) {
    if (event.key === 'F1') {
      event.preventDefault();
      openAbout();
      return;
    }

    if (event.key === 'Escape') {
      if (!el.aboutBackdrop.hidden) {
        closeAbout();
      } else {
        revertToLastValid();
      }

      return;
    }

    var modifier = event.ctrlKey || event.metaKey;

    if (modifier && event.shiftKey && event.key.toLowerCase() === 'c') {
      event.preventDefault();
      copyDecimalValue();
      return;
    }

    if (modifier && !event.shiftKey && !event.altKey) {
      var targets = {
        '1': el.base10,
        '2': el.base2,
        '3': el.base8,
        '4': el.base16,
        '5': el.baseCustom
      };

      var target = targets[event.key];

      if (target) {
        event.preventDefault();
        target.focus();
        target.select();
      }
    }
  }

  /* ---------------------------------------------------------------------- */
  /* Reference                                                               */
  /* ---------------------------------------------------------------------- */

  function buildReference() {
    REFERENCE_BASES.forEach(function (radix) {
      var row = document.createElement('tr');
      var example = formatBigIntBase(255n, radix);

      row.innerHTML =
        '<td class="cell-num">' + radix + '</td>' +
        '<td><span class="cell-name">' + escapeHtml(baseName(radix)) + '</span></td>' +
        '<td class="nc-mono">' + escapeHtml(digitRange(radix)) + '</td>' +
        '<td class="nc-prefix">' + escapeHtml(PREFIXES[radix] || '—') + '</td>' +
        '<td>' + (GROUP_SIZES[radix] || 4) + '</td>' +
        '<td class="is-right nc-mono">' + escapeHtml(example) + '</td>';

      el.referenceBody.appendChild(row);
    });
  }

  /* ---------------------------------------------------------------------- */
  /* Preferences                                                             */
  /* ---------------------------------------------------------------------- */

  function loadPrefs() {
    try {
      var options = JSON.parse(localStorage.getItem(STORAGE.options) || 'null');

      if (options && typeof options === 'object') {
        ['prefix', 'group', 'upper'].forEach(function (key) {
          if (typeof options[key] === 'boolean') {
            state.options[key] = options[key];
          }
        });
      }
    } catch (error) {
      /* Keep defaults. */
    }

    try {
      var radix = Number(localStorage.getItem(STORAGE.customRadix));

      if (radix >= 2 && radix <= 36) {
        state.customRadix = radix;
      }
    } catch (error) {
      /* Keep the default. */
    }

    try {
      var history = JSON.parse(localStorage.getItem(STORAGE.history) || '[]');

      if (Array.isArray(history)) {
        state.history = history
          .filter(function (entry) {
            return entry &&
              typeof entry.decimal === 'string' &&
              typeof entry.radix === 'number' &&
              typeof entry.at === 'number';
          })
          .slice(0, MAX_HISTORY);
      }
    } catch (error) {
      state.history = [];
    }
  }

  function save(key, value) {
    try {
      localStorage.setItem(key, value);
    } catch (error) {
      /* Storage unavailable. */
    }
  }

  /* ---------------------------------------------------------------------- */
  /* Helpers                                                                 */
  /* ---------------------------------------------------------------------- */

  function setInlineStatus(text) {
    if (el.inlineStatus) {
      el.inlineStatus.textContent = text;
    }
  }

  function baseName(radix) {
    return BASE_NAMES[radix] || ('Base ' + radix);
  }

  function digitRange(radix) {
    if (radix <= 10) {
      return '0–' + (radix - 1);
    }

    return '0–9, A–' + String.fromCharCode(65 + radix - 11);
  }

  function formatBigIntBase(value, radix) {
    var digits = '0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ';
    var base = BigInt(radix);
    var number = value < 0n ? -value : value;
    var output = '';

    do {
      output = digits[Number(number % base)] + output;
      number /= base;
    } while (number > 0n);

    return (value < 0n ? '-' : '') + output;
  }

  function countDigits(value) {
    return String(value)
      .replace(/^[-+]?/, '')
      .replace(/^0[bxo]/i, '')
      .replace(/[\s_',]/g, '')
      .length;
  }

  function formatInteger(value) {
    return Number(value).toLocaleString('en-US');
  }

  function preview(text, max) {
    var string = String(text);
    var limit = max || 40;

    if (string.length <= limit) {
      return string;
    }

    return string.slice(0, limit - 1) + '…';
  }

  function relativeTime(timestamp) {
    var seconds = Math.max(0, Math.round((Date.now() - timestamp) / 1000));

    if (seconds < 10) {
      return 'just now';
    }

    if (seconds < 60) {
      return seconds + 's ago';
    }

    var minutes = Math.round(seconds / 60);

    if (minutes < 60) {
      return minutes + 'm ago';
    }

    var hours = Math.round(minutes / 60);

    if (hours < 24) {
      return hours + 'h ago';
    }

    var days = Math.round(hours / 24);

    if (days < 7) {
      return days + 'd ago';
    }

    return new Date(timestamp).toLocaleDateString();
  }

  function escapeHtml(value) {
    return String(value).replace(/[&<>"']/g, function (character) {
      return {
        '&': '&amp;',
        '<': '&lt;',
        '>': '&gt;',
        '"': '&quot;',
        "'": '&#39;'
      }[character];
    });
  }

  /* ---------------------------------------------------------------------- */

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', init);
  } else {
    init();
  }
})();
