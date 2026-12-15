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

// Month grid: the "+N more" button opens a popover with every event of that day.
(function () {
  document.querySelectorAll('[data-vc-more]').forEach(function (button) {
    var source = button.parentElement.querySelector('.vc-day-all');
    if (!source || !window.bootstrap) { return; }

    var content = source.cloneNode(true);
    content.classList.remove('d-none', 'vc-day-all');
    content.classList.add('d-flex', 'flex-column', 'gap-1');

    new bootstrap.Popover(button, {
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

  // Close open popovers on a click elsewhere or Escape.
  var hideAll = function () {
    document.querySelectorAll('[data-vc-more]').forEach(function (b) {
      var instance = window.bootstrap && bootstrap.Popover.getInstance(b);
      if (instance) { instance.hide(); }
    });
  };
  document.addEventListener('click', function (e) {
    if (!e.target.closest('.popover, [data-vc-more]')) { hideAll(); }
  });
  document.addEventListener('keydown', function (e) {
    if (e.key === 'Escape') { hideAll(); }
  });
})();
