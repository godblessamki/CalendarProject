// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.

// Color pickers: show the chosen hex value next to the swatch.
document.querySelectorAll('input[type="color"]').forEach(function (input) {
  var label = document.createElement('span');
  label.className = 'vc-color-hex ms-2';
  label.setAttribute('aria-hidden', 'true');
  var update = function () { label.textContent = input.value.toUpperCase(); };
  input.insertAdjacentElement('afterend', label);
  input.addEventListener('input', update);
  update();
});

// Calendar views: calendar visibility filter, month cells ("+N more" popover) and the timeline scroll position.
(function () {
  var STORAGE_KEY = 'calendarapp.hiddenCalendars';
  var lg = window.matchMedia('(min-width: 992px)');
  var hidden = [];
  try { hidden = JSON.parse(localStorage.getItem(STORAGE_KEY) || '[]'); } catch (e) { hidden = []; }

  function isHidden(el) { return el.hasAttribute('data-calendar-hidden'); }

  function applyFilter() {
    document.querySelectorAll('.vc-chip[data-calendar-id], .vc-block[data-calendar-id]').forEach(function (el) {
      if (hidden.indexOf(el.getAttribute('data-calendar-id')) >= 0) {
        el.setAttribute('data-calendar-hidden', '');
      } else {
        el.removeAttribute('data-calendar-hidden');
      }
    });
    layoutMonth();
  }

  // Month: show at most 3 chips per cell (2 below lg); the rest goes behind "+N" and into a popover.
  function layoutMonth() {
    var limit = lg.matches ? 3 : 2;
    document.querySelectorAll('.vc-day-events').forEach(function (cell) {
      var slots = Array.prototype.slice.call(cell.querySelectorAll(':scope > .vc-slot'));
      if (!slots.length) { return; }
      var visible = slots.filter(function (slot) { return !isHidden(slot.firstElementChild || slot); });
      var more = cell.querySelector('[data-vc-more]');
      var source = cell.querySelector('.vc-day-all');

      slots.forEach(function (slot) { slot.hidden = true; });
      visible.forEach(function (slot, index) { slot.hidden = visible.length > limit ? index >= limit : false; });

      if (!more) { return; }
      var instance = window.bootstrap && bootstrap.Popover.getInstance(more);
      if (instance) { instance.dispose(); }

      if (visible.length <= limit) { more.hidden = true; return; }
      more.hidden = false;
      more.textContent = '+' + (visible.length - limit) + ' ďalšie';

      if (!source || !window.bootstrap) { return; }
      var content = document.createElement('div');
      content.className = 'd-flex flex-column gap-1';
      Array.prototype.forEach.call(source.querySelectorAll('.vc-chip'), function (chip) {
        if (!isHidden(chip)) { content.appendChild(chip.cloneNode(true)); }
      });
      new bootstrap.Popover(more, {
        container: 'body',
        html: true,
        sanitize: false,
        title: source.getAttribute('data-vc-title'),
        content: content,
        customClass: 'vc-popover',
        placement: 'auto',
        trigger: 'click'
      });
    });
  }

  // Sidebar toggles
  var list = document.querySelector('[data-vc-calendar-filter]');
  if (list) {
    list.querySelectorAll('input[data-calendar-id]').forEach(function (input) {
      var id = input.getAttribute('data-calendar-id');
      input.checked = hidden.indexOf(id) < 0;
      input.addEventListener('change', function () {
        hidden = hidden.filter(function (x) { return x !== id; });
        if (!input.checked) { hidden.push(id); }
        try { localStorage.setItem(STORAGE_KEY, JSON.stringify(hidden)); } catch (e) { /* private mode */ }
        applyFilter();
      });
    });
  }

  // Close open popovers on a click elsewhere or Escape.
  function hideAllPopovers() {
    document.querySelectorAll('[data-vc-more]').forEach(function (b) {
      var instance = window.bootstrap && bootstrap.Popover.getInstance(b);
      if (instance) { instance.hide(); }
    });
  }
  document.addEventListener('click', function (e) {
    if (!e.target.closest('.popover, [data-vc-more]')) { hideAllPopovers(); }
  });
  document.addEventListener('keydown', function (e) {
    if (e.key === 'Escape') { hideAllPopovers(); }
  });

  // Week/day: scroll to the morning, or to just before the current time on today's view.
  var scroller = document.querySelector('[data-vc-scroll]');
  if (scroller) {
    var now = parseFloat(scroller.getAttribute('data-vc-now'));
    var target = isNaN(now) ? (7 / 24) : Math.max(0, now / 100 - 1.5 / 24);
    scroller.scrollTop = target * scroller.scrollHeight;
  }

  lg.addEventListener('change', layoutMonth);
  applyFilter();
})();
