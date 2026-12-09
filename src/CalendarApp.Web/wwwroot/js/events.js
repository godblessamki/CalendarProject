// Event form: the recurrence end date is only relevant when the event repeats.
(function () {
    var recurrence = document.getElementById('Recurrence');
    var group = document.getElementById('recurrence-end-group');
    if (!recurrence || !group) {
        return;
    }

    function toggle() {
        group.hidden = recurrence.value === '0';
    }

    recurrence.addEventListener('change', toggle);
    toggle();
})();
