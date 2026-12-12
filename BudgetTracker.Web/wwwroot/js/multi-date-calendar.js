// Each root owns its own selection and form fields, so the component can be reused on any create form.
document.querySelectorAll('[data-multi-date-calendar]').forEach(root => {
    const calendar = root.querySelector('[data-calendar-picker]');
    const fallback = root.querySelector('[data-calendar-fallback]');
    const primary = fallback.querySelector('input');
    const additional = root.querySelector('[data-calendar-additional]');
    const selectedList = root.querySelector('[data-calendar-selected]');
    const days = root.querySelector('[data-calendar-days]');
    const monthLabel = root.querySelector('[data-calendar-month]');
    const previous = root.querySelector('[data-calendar-previous]');
    const next = root.querySelector('[data-calendar-next]');
    const error = root.querySelector('[data-calendar-error]');
    const form = primary.form;

    /**
     * Parse as a local calendar date rather than UTC, avoiding day shifts across time zones.
     * @param {string} value - The date string in YYYY-MM-DD format.
     * @returns {Date} The parsed date object.
     */
    function parseDate(value) {
        const parts = value.split('-').map(Number);
        const date = new Date(0);
        date.setFullYear(parts[0], parts[1] - 1, parts[2]);
        date.setHours(0, 0, 0, 0);
        return date;
    }

    function isValidDate(value) {
        if (!/^\d{4}-\d{2}-\d{2}$/.test(value)) return false;
        const parts = value.split('-').map(Number);
        const date = parseDate(value);
        return parts[0] > 0 && date.getFullYear() === parts[0] && date.getMonth() === parts[1] - 1 && date.getDate() === parts[2];
    }

    const selected = new Set([primary.value, ...Array.from(additional.querySelectorAll('input'), input => input.value)].filter(isValidDate));
    const initial = isValidDate(primary.value) ? parseDate(primary.value) : new Date();
    let year = initial.getFullYear();
    let month = initial.getMonth();
    const dateFormatter = new Intl.DateTimeFormat(undefined, { year: 'numeric', month: 'long', day: 'numeric' });
    const monthFormatter = new Intl.DateTimeFormat(undefined, { year: 'numeric', month: 'long' });

    /**
     * Generates a date value string for a given day in the current month and year.
     * @param {number} day - The day of the month.
     * @returns {string} The date value string in YYYY-MM-DD format.
     */
    function dateValue(day) {
        return `${String(year).padStart(4, '0')}-${String(month + 1).padStart(2, '0')}-${String(day).padStart(2, '0')}`;
    }

    /**
     * Synchronizes the selected dates with the form fields, ensuring that the primary date field contains the earliest selected date and additional dates are posted as hidden inputs.
     */
    function syncFields() {
        const dates = Array.from(selected).sort();

        // The primary date field should contain the earliest selected date, while additional dates are posted as hidden inputs.
        primary.value = dates[0] || '';
        additional.replaceChildren();

        // Create hidden input fields for each additional selected date beyond the primary date.
        dates.slice(1).forEach(value => {
            const input = document.createElement('input');
            input.type = 'hidden';
            input.name = 'additionalDates';
            input.value = value;
            additional.append(input);
        });
        if (dates.length) error.hidden = true;
    }

    function render() {
        const first = parseDate(dateValue(1));

        // Set the last day of the month by moving to the next month and setting the date to 0, which gives the last day of the previous month.
        const last = new Date(first);
        last.setMonth(month + 1, 0);

        monthLabel.textContent = monthFormatter.format(first);

        // Disable navigation buttons at the limits of the calendar range.
        previous.disabled = year === 1 && month === 0;
        next.disabled = year === 9999 && month === 11;

        days.replaceChildren();
        let row;

        // We need to render empty cells for the days before the first of the month, so we add first.getDay() to the total number of cells to render.
        // The first day of the week is Sunday (0) and the last day is Saturday (6).
        // GetDate returns the last day of the month, so we can use that to determine how many cells to render.
        for (let cell = 0; cell < first.getDay() + last.getDate(); cell++) {
            if (cell % 7 === 0) {
                row = document.createElement('tr');
                days.append(row);
            }
            const td = document.createElement('td');
            // Only render a button for valid days of the month.
            const day = cell - first.getDay() + 1;
            if (day > 0) {
                const value = dateValue(day);
                const button = document.createElement('button');
                button.type = 'button';
                button.className = selected.has(value) ? 'btn date-button active' : 'btn date-button';
                button.textContent = day;
                button.setAttribute('aria-label', dateFormatter.format(parseDate(value)));
                button.setAttribute('aria-pressed', String(selected.has(value)));
                button.addEventListener('click', () => {
                    if (selected.has(value)) selected.delete(value);
                    else selected.add(value);
                    // After updating the selection, synchronize the form fields and re-render the calendar to reflect the changes.
                    syncFields();
                    // After re-rendering, focus the button corresponding to the clicked date to maintain accessibility and user context.
                    render();
                    const replacement = days.querySelector(`[aria-label="${button.getAttribute('aria-label')}"]`);
                    if (replacement) replacement.focus();
                });
                td.append(button);
            }
            row.append(td);
        }

        // Render the list of selected dates below the calendar, allowing users to remove dates from their selection.
        selectedList.replaceChildren();
        Array.from(selected).sort().forEach(value => {
            const button = document.createElement('button');
            button.type = 'button';
            button.className = 'btn btn-outline-primary btn-sm me-1 mb-1';
            const formatted = dateFormatter.format(parseDate(value));
            button.textContent = `${formatted} ×`;
            button.setAttribute('aria-label', `Remove ${formatted}`);
            button.addEventListener('click', () => {
                selected.delete(value);
                // After removing a date from the selection, synchronize the form fields and re-render the calendar to reflect the changes.
                syncFields();
                // After re-rendering, focus the month label to maintain accessibility and user context.
                render();
                monthLabel.focus();
            });
            selectedList.append(button);
        });
    }

    previous.addEventListener('click', () => {
        if (month === 0) { year--; month = 11; }
        else month--;
        render();
    });
    next.addEventListener('click', () => {
        if (month === 11) { year++; month = 0; }
        else month++;
        render();
    });
    form.addEventListener('submit', event => {
        if (selected.size === 0) {
            event.preventDefault();
            error.hidden = false;
            previous.focus();
        }
    });

    // Set the tabIndex of the month label to -1 to remove it from the tab order, allowing users to navigate through the calendar using the keyboard without focusing on the month label.
    monthLabel.tabIndex = -1;
    // Set the required attribute of the primary date input field to false, allowing users to submit the form without selecting a date if JavaScript is enabled and the calendar is used for date selection.
    primary.required = false;
    // Hide the fallback input field to prevent it from being displayed before JavaScript has initialized the calendar. Once the script runs, the fallback input is hidden, and the calendar is made visible.
    fallback.hidden = true;
    // The calendar is initially hidden to prevent it from being displayed before JavaScript has initialized it. Once the script runs, the calendar is made visible, and the form fields are synchronized with the selected dates.
    calendar.hidden = false;
    syncFields();
    render();
});
