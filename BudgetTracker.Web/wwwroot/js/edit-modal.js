// Edit forms are injected into the modal after page load, so validation and submission are delegated.
$(document).on('submit', '[data-edit-form]', function (event) {
    event.preventDefault();

    const form = $(this);
    // Find the container element that will hold the form content. The container is expected to have an ID ending with "Container".
    const container = form.closest('.modal-body').find('[id$="Container"]');

    // Validate the form using jQuery Validation and Unobtrusive Validation if available
    // This ensures that the form is valid before making the AJAX request
    // If jQuery Validation is not available, the form will be submitted without validation
    if ($.validator && $.validator.unobtrusive) {
        // Parse the form for unobtrusive validation attributes
        $.validator.unobtrusive.parse(form);
        if (!form.valid()) return;
    }

    $.ajax({
        url: form.attr('action'),
        type: form.attr('method') || 'POST',
        data: form.serialize(),
        success: function (result, status, xhr) {
            // Check the content type of the response to determine if it's JSON
            const contentType = xhr.getResponseHeader('content-type') || '';

            // If the response is JSON and indicates success, hide the modal and reload the page
            if (contentType.includes('application/json') && result.success) {
                bootstrap.Modal.getInstance(form.closest('.modal')[0]).hide();
                window.location.reload();
                return;
            }

            // If the response is not JSON or indicates failure, replace the form content with the returned HTML
            container.html(result);
        },
        error: function () {
            form.prepend('<div class="alert alert-danger" role="alert">Unable to save changes. Please try again.</div>');
        }
    });
});
