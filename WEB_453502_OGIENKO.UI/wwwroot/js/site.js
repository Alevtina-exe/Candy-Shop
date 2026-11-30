$(function () {
    $(document).on('click', '#candy-list-container .page-link', function (e) {
        var href = $(this).attr('href');
        if (!href || href === '#') return;
        e.preventDefault();
        $('#candy-list-container').load(href);
    });
});