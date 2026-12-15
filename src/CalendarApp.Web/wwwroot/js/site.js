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
