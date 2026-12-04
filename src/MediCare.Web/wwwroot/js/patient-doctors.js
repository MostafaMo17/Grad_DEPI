(function () {
    var grid = document.getElementById('mc-doctor-grid');
    var search = document.getElementById('doctor-search');
    if (!grid || !search) return;

    var cards = Array.prototype.slice.call(grid.querySelectorAll('[data-doctor-card]'));
    var specialtyButtons = Array.prototype.slice.call(document.querySelectorAll('.mc-specialty-filter'));
    var viewButtons = Array.prototype.slice.call(document.querySelectorAll('.mc-view-button'));
    var sort = document.getElementById('mc-doctor-sort');
    var count = document.getElementById('mc-visible-doctor-count');
    var empty = document.getElementById('mc-directory-filter-empty');
    var reset = document.getElementById('mc-reset-doctor-filters');
    var selectedSpecialty = 'all';
    var activeSort = 'recommended';

    cards.forEach(function (card, index) {
        card.dataset.originalIndex = String(index);
    });

    function normalized(value) {
        return (value || '').trim().toLocaleLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g, '');
    }

    function update() {
        var query = normalized(search.value);
        var visibleCount = 0;

        cards.forEach(function (card) {
            var matchesQuery = normalized(card.dataset.name + ' ' + card.dataset.specialty).indexOf(query) !== -1;
            var matchesSpecialty = selectedSpecialty === 'all'
                || normalized(card.dataset.specialty) === normalized(selectedSpecialty);
            var visible = matchesQuery && matchesSpecialty;
            card.hidden = !visible;
            if (visible) visibleCount += 1;
        });

        if (count) count.textContent = String(visibleCount);
        if (empty) empty.hidden = visibleCount !== 0;
        grid.hidden = visibleCount === 0;

        var ordered = cards.slice().sort(function (left, right) {
            if (activeSort === 'name') return left.dataset.name.localeCompare(right.dataset.name);
            if (activeSort === 'fee-low') return Number(left.dataset.fee) - Number(right.dataset.fee);
            if (activeSort === 'fee-high') return Number(right.dataset.fee) - Number(left.dataset.fee);
            return Number(left.dataset.originalIndex) - Number(right.dataset.originalIndex);
        });
        ordered.forEach(function (card) { grid.appendChild(card); });
    }

    specialtyButtons.forEach(function (button) {
        button.addEventListener('click', function () {
            selectedSpecialty = button.dataset.specialty || 'all';
            specialtyButtons.forEach(function (item) {
                var active = item === button;
                item.classList.toggle('is-active', active);
                item.setAttribute('aria-pressed', String(active));
            });
            update();
        });
    });

    viewButtons.forEach(function (button) {
        button.addEventListener('click', function () {
            var view = button.dataset.view === 'list' ? 'list' : 'grid';
            grid.dataset.view = view;
            grid.classList.toggle('is-list', view === 'list');
            viewButtons.forEach(function (item) {
                var active = item === button;
                item.classList.toggle('is-active', active);
                item.setAttribute('aria-pressed', String(active));
            });
            try { window.localStorage.setItem('mc-doctor-directory-view', view); } catch (_) { }
        });
    });

    if (sort) {
        sort.addEventListener('change', function () {
            activeSort = sort.value;
            update();
        });
    }

    search.addEventListener('input', update);
    if (reset) {
        reset.addEventListener('click', function () {
            search.value = '';
            selectedSpecialty = 'all';
            specialtyButtons.forEach(function (button, index) {
                var active = index === 0;
                button.classList.toggle('is-active', active);
                button.setAttribute('aria-pressed', String(active));
            });
            if (sort) sort.value = 'recommended';
            activeSort = 'recommended';
            update();
            search.focus();
        });
    }

    try {
        if (window.localStorage.getItem('mc-doctor-directory-view') === 'list') {
            var listButton = document.querySelector('.mc-view-button[data-view="list"]');
            if (listButton) listButton.click();
        }
    } catch (_) { }

    update();
})();
